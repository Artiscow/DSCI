using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using HarmonyLib;
using Hshop.UI;
using ItemMaker;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomItems
{
    /// Screenshots of DVDs and PC games that move. The game draws the large picture and the small one below from the same texture, so both move when it changes.
    /// Only the screenshot that is open plays.
    internal static class Films
    {
        private static readonly Dictionary<Texture2D, string> known = new Dictionary<Texture2D, string>();   // pictures the game was given -> their files
        private static AccessTools.FieldRef<InspectScreen, bool> open; private static AccessTools.FieldRef<InspectScreen, Texture> shown;
        private static InspectScreen screen; private static bool on;
        private static Texture2D now; private static Player player;

        public static void Patch(Harmony h)
        {
            open = AccessTools.FieldRefAccess<InspectScreen, bool>("samplesOpen"); shown = AccessTools.FieldRefAccess<InspectScreen, Texture>("shownTex");
            h.Patch(AccessTools.Method(typeof(InspectScreen), "RefreshPage") ?? throw new Exception("InspectScreen.RefreshPage is missing"), null, new HarmonyMethod(typeof(Films), nameof(AfterRefresh)));
            on = true;
        }
        private static void AfterRefresh(InspectScreen __instance) => screen = __instance;

        private static void Stop() { player?.Stop(); player = null; now = null; screen = null; }

        /// The first picture of a file that moves, as a texture that can change later. Null for all other files.
        public static Texture2D Load(string path)
        {
            if (!on) return null;
            const int begin = 4_000_000; byte[] b = Read(path, 64); Texture2D t;
            if (Gif.Is(b)) { b = Read(path, begin); t = First(b); if (t == null && b.Length == begin) t = First(Read(path, int.MaxValue)); if (t == null) return null; }
            else if (Moves(b))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!t.LoadImage(File.ReadAllBytes(Plain.File(path)), false)) { Object.Destroy(t); return null; }
                if (Film.Order(t.format) == null) { Color32[] px = t.GetPixels32(); t.Reinitialize(t.width, t.height, TextureFormat.RGBA32, true); t.SetPixels32(px); t.Apply(true, false); }
                t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear;
            }
            else return null;
            t.name = Path.GetFileNameWithoutExtension(path);
            foreach (Texture2D gone in known.Keys.Where(k => k == null).ToList()) known.Remove(gone);
            known[t] = path; return t;
        }
        /// The same for a file that is in memory. Null when it stands still.
        public static Texture2D First(byte[] b)
        {
            int w, h; byte[] px;
            if (Gif.Is(b))
            {
                List<Part> all = Gif.Parts(b, out w, out h); if (all.Count < 2 || Math.Max(w, h) > Pic.MaxSide) return null;
                Film.Draw(px = new byte[w * h * 4], w, h, all[0], Gif.Read(b, all[0], new Room()));
            }
            else if (Moves(b)) { px = WebP.Read(b, out w, out h); if (Math.Max(w, h) > Pic.MaxSide) return null; }
            else return null;
            var chain = new byte[Film.Size(w, h)]; Film.Print(px, w, h, Film.Order(TextureFormat.BGRA32), chain);
            var t = new Texture2D(w, h, TextureFormat.BGRA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            t.LoadRawTextureData(chain); t.Apply(false, false); return t;
        }
        /// A WebP whose beginning says that it moves.
        private static bool Moves(byte[] b) => WebP.Is(b) && b[12] == 'V' && b[15] == 'X' && (b[20] & 2) != 0;
        /// The file is not kept open: that would keep its folder from being moved or deleted.
        internal static byte[] Read(string path, int most)
        {
            using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var b = new byte[Math.Min(most, s.Length)]; int at = 0; while (at < b.Length) { int n = s.Read(b, at, b.Length - at); if (n == 0) throw new EndOfStreamException(); at += n; }
                return b;
            }
        }

        public static void Tick()
        {
            if (screen == null) return;
            try
            {
                Texture2D there = open(screen) ? shown(screen) as Texture2D : null;   // null as well when the game has thrown it away
                if (there == null || there != now)
                {
                    InspectScreen at = screen; Stop(); if (there == null) return;
                    screen = at; now = there;
                    if (known.TryGetValue(now, out string path)) player = new Player(now, () => Read(path, int.MaxValue), Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path))) + ": the screenshot " + Path.GetFileName(path));
                }
                player?.Step();
            }
            catch (Exception e) { Stop(); Plugin.Log.LogError("Moving screenshots: " + e); }
        }
    }

    /// Shows a moving GIF or WebP on a texture that was made by Films, for as long as Step is called every frame.
    internal class Player
    {
        private readonly Texture2D to; private readonly Film film; private double due;

        /// The file is read on another thread. What: its name in the log when it cannot be played.
        public Player(Texture2D to, Func<byte[]> file, string what) { this.to = to; film = new Film(file, what, to.width, to.height, Film.Order(to.format)); Application.quitting += Stop; }   // threads that still wait would keep the game from ending
        public void Stop() { film.Stop(); Application.quitting -= Stop; }

        public void Step()
        {
            double time = Time.unscaledTimeAsDouble; byte[] px = null;
            while (time >= due && film.Take(out byte[] next, out int stays))
            {
                if (px != null) film.Done(px);   // too late for this one
                px = next; due = (due == 0 ? time : due) + stays / 1000.0;
            }
            if (time - due > .25) due = time;   // unpacking takes longer than the pictures stay, or the game stood still
            if (px == null) return;
            to.LoadRawTextureData(px); to.Apply(false, false); film.Done(px);
        }
    }

    /// Unpacks the pictures of a moving GIF or WebP one after another, again from the first after the last, on threads of its own.
    /// Only a few are in memory at a time. Every thread unpacks one picture, and then they take turns to lay them over each other.
    internal class Film
    {
        private const int Ahead = 3; private const long Most = 40_000_000;   // pixels that are unpacked at the same time, 4 bytes each
        private readonly Func<byte[]> from; private readonly string what; private readonly int w, h; private readonly int[] order;
        private readonly object gate = new object();
        private readonly Queue<KeyValuePair<byte[], int>> ready = new Queue<KeyValuePair<byte[], int>>(); private readonly Stack<byte[]> spare = new Stack<byte[]>();
        private byte[] file, canvas, saved; private List<Part> parts; private Part last; private bool gif;
        private long next, turn; private bool stopped;   // counted on through all rounds

        public Film(Func<byte[]> file, string what, int w, int h, int[] order) { from = file; this.what = what; this.w = w; this.h = h; this.order = order; Start(Open); }
        private static void Start(Action work) => new Thread(() => work()) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Moving screenshot" }.Start();

        public void Stop() { lock (gate) { stopped = true; ready.Clear(); spare.Clear(); Monitor.PulseAll(gate); } }
        /// The next picture as the texture wants it, and how many milliseconds it stays. False when it is not ready yet.
        public bool Take(out byte[] px, out int stays)
        {
            lock (gate)
            {
                px = null; stays = 0; if (ready.Count == 0) return false;
                KeyValuePair<byte[], int> p = ready.Dequeue(); px = p.Key; stays = p.Value; Monitor.PulseAll(gate); return true;
            }
        }
        /// The array is not needed any more and is used for another picture.
        public void Done(byte[] px) { lock (gate) if (!stopped) spare.Push(px); }

        private void Open() => Safely(() =>
        {
            byte[] b = from(); gif = Gif.Is(b); List<Part> all = gif ? Gif.Parts(b, out int fw, out int fh) : WebP.Parts(b, out fw, out fh);
            if (all.Count < 2) return;
            if (fw != w || fh != h) throw new InvalidDataException("it is too large to play");
            file = b; parts = all; canvas = new byte[w * h * 4];
            int threads = (int)Math.Max(1, Math.Min(Math.Min(6, Environment.ProcessorCount / 2), Most / ((long)w * h) - Ahead));
            for (int i = 1; i < threads; i++) Start(() => Safely(Work));
            Work();
        });
        private void Safely(Action work)
        {
            try { work(); }
            catch (Exception e)
            {
                bool first; lock (gate) { first = !stopped; stopped = true; Monitor.PulseAll(gate); }
                if (first) Plugin.Log.LogWarning(what + " stands still: " + e.Message);
            }
        }
        private void Work()
        {
            var room = new Room();
            while (true)
            {
                long n; lock (gate) { if (stopped) return; n = next++; }
                Part p = parts[(int)(n % parts.Count)]; byte[] px = gif ? Gif.Read(file, p, room) : WebP.Read(file, p, room), print = null;
                lock (gate)
                {
                    while (!stopped && (turn != n || ready.Count >= Ahead)) Monitor.Wait(gate);
                    if (stopped) return; if (spare.Count > 0) print = spare.Pop();
                }
                // only the thread whose turn it is comes here
                Lay(p, px, n % parts.Count == 0); Print(canvas, w, h, order, print ??= new byte[Size(w, h)]);
                lock (gate) { if (stopped) return; ready.Enqueue(new KeyValuePair<byte[], int>(print, p.Time <= 10 ? 100 : p.Time)); turn++; Monitor.PulseAll(gate); }   // web browsers do not play faster either
            }
        }

        /// The next picture over what is there.
        private void Lay(Part p, byte[] px, bool first)
        {
            if (first) Array.Clear(canvas, 0, canvas.Length);
            else if (last.After == 1) for (int y = last.Y; y < Math.Min(h, last.Y + last.H); y++) { if (last.X < w) Array.Clear(canvas, (y * w + last.X) * 4, Math.Min(last.W, w - last.X) * 4); }
            else if (last.After == 2) Buffer.BlockCopy(saved, 0, canvas, 0, canvas.Length);
            if (p.After == 2) Buffer.BlockCopy(canvas, 0, saved ??= new byte[canvas.Length], 0, canvas.Length);
            Draw(canvas, w, h, p, px); last = p;
        }
        internal static void Draw(byte[] canvas, int w, int h, Part p, byte[] px)
        {
            int wide = Math.Min(p.W, w - p.X);
            for (int y = 0; y < p.H && p.Y + y < h; y++)
            {
                int o = ((p.Y + y) * w + p.X) * 4, i = y * p.W * 4; if (!p.Over) { if (wide > 0) Buffer.BlockCopy(px, i, canvas, o, wide * 4); continue; }
                for (int x = 0; x < wide; x++, o += 4, i += 4)
                {
                    int a = px[i + 3]; if (a == 0) continue;
                    if (a == 255 || canvas[o + 3] == 0) { canvas[o] = px[i]; canvas[o + 1] = px[i + 1]; canvas[o + 2] = px[i + 2]; canvas[o + 3] = (byte)a; continue; }
                    int rest = (canvas[o + 3] * (255 - a) + 127) / 255, all = a + rest;
                    for (int k = 0; k < 3; k++) canvas[o + k] = (byte)((px[i + k] * a + canvas[o + k] * rest + all / 2) / all);
                    canvas[o + 3] = (byte)all;
                }
            }
        }

        // ---- as a texture wants it: rows from the bottom, and then the same picture at half the size, again and again

        /// Where blue, green, red and alpha are. Null for formats that are not used here.
        internal static int[] Order(TextureFormat f) => f == TextureFormat.BGRA32 ? new[] { 0, 1, 2, 3 } : f == TextureFormat.RGBA32 ? new[] { 2, 1, 0, 3 } : f == TextureFormat.ARGB32 ? new[] { 3, 2, 1, 0 } : null;
        internal static int Size(int w, int h) { int all = w * h; while (w > 1 || h > 1) { w = Math.Max(1, w / 2); h = Math.Max(1, h / 2); all += w * h; } return all * 4; }
        internal static void Print(byte[] px, int w, int h, int[] order, byte[] to)
        {
            int blue = order[0], green = order[1], red = order[2], alpha = order[3], o = 0;
            for (int y = h - 1; y >= 0; y--) for (int i = y * w * 4, end = i + w * 4; i < end; i += 4, o += 4) { to[o + blue] = px[i]; to[o + green] = px[i + 1]; to[o + red] = px[i + 2]; to[o + alpha] = px[i + 3]; }
            for (int from = 0; w > 1 || h > 1;)
            {
                int side = w > 1 ? 4 : 0, up = h > 1 ? w * 4 : 0, row = w * 4, begin = o; w = Math.Max(1, w / 2); h = Math.Max(1, h / 2);
                for (int y = 0; y < h; y++) for (int x = 0, i = from + y * 2 * row; x < w; x++, i += 8) for (int k = 0; k < 4; k++, o++) to[o] = (byte)(to[i + k] + to[i + k + side] + to[i + k + up] + to[i + k + side + up] + 2 >> 2);
                from = begin;
            }
        }
    }
}
