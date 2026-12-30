using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using UnityEngine;

namespace CustomItems.Maker
{
    /// The small pictures in the list of items. They are unpacked a few at a time beside the game, and kept for as long as their files stay the same.
    internal class Faces
    {
        private const int High = 100, AtOnce = 3;

        private class Face
        {
            public string File; public long Size; public DateTime Written;
            public bool Done, Used; public Texture2D Picture;       // done and no picture: the file cannot be read
            public byte[] Bytes; public Task<BitmapImage> Work; public Action<Texture2D> Then;
        }
        private readonly Dictionary<string, Face> all = new Dictionary<string, Face>();
        private readonly Queue<Face> waiting = new Queue<Face>(); private readonly List<Face> working = new List<Face>();

        /// The list is made anew: what the old one still waited for is not needed any more.
        public void Begin() { waiting.Clear(); foreach (Face f in all.Values) { f.Then = null; f.Used = false; } }

        /// Gives the picture to `then`, at once when it is there already, else as soon as it is its turn. Null when the file cannot be read.
        public void Get(string file, Action<Texture2D> then)
        {
            var i = new FileInfo(file); long size = i.Exists ? i.Length : 0; DateTime written = i.LastWriteTimeUtc;
            if (all.TryGetValue(file, out Face f) && (f.Size != size || f.Written != written)) { Drop(f); f = null; }
            if (f == null) all[file] = f = new Face { File = file, Size = size, Written = written };
            f.Used = true; if (f.Done) { then(f.Picture); return; }
            f.Then += then; if (f.Work == null) waiting.Enqueue(f);
        }

        /// The list is finished: pictures that are not in it any more go.
        public void End() { foreach (Face f in all.Values.Where(f => !f.Used).ToList()) Drop(f); }

        private void Drop(Face f) { all.Remove(f.File); f.Then = null; if (f.Picture != null) UnityEngine.Object.Destroy(f.Picture); f.Picture = null; }

        /// Every few moments.
        public void Next()
        {
            if (waiting.Count == 0 && working.Count == 0) return;
            float began = Time.realtimeSinceStartup;
            for (int n = working.Count - 1; n >= 0 && Time.realtimeSinceStartup - began < .008f; n--)
            {
                Face f = working[n]; if (!f.Work.IsCompleted) continue;
                working.RemoveAt(n); BitmapImage b = f.Work.Result; bool wanted = all.TryGetValue(f.File, out Face now) && now == f;
                try { if (wanted) { b = b ?? Unpack(f.Bytes); if (b != null) f.Picture = Picture(b); } else b?.Free(); } catch (Exception) { }   // what did not work beside the game gets a second try here
                f.Bytes = null; if (!wanted) continue;
                f.Done = true; Action<Texture2D> then = f.Then; f.Then = null; then?.Invoke(f.Picture);
            }
            // The files are read here: an open file elsewhere would keep its folder from being moved or deleted.
            while (waiting.Count > 0 && working.Count < AtOnce && Time.realtimeSinceStartup - began < .008f)
            {
                Face f = waiting.Dequeue(); if (f.Done || f.Work != null || f.Then == null) continue;
                try { f.Bytes = File.ReadAllBytes(f.File); } catch (Exception) { f.Bytes = new byte[0]; }
                byte[] from = f.Bytes; f.Work = Task.Run(() => Unpack(from)); working.Add(f);
            }
        }

        /// Works on any thread. A height of 0 keeps the size. Null when it is not a picture that can be read.
        internal static BitmapImage Unpack(byte[] file, int high = High) { try { var b = new BitmapImage(); b.BeginInit(); b.DecodePixelHeight = high; b.StreamSource = new MemoryStream(file); b.EndInit(); return b; } catch (Exception) { return null; } }
        internal static Texture2D Picture(BitmapImage b) { Texture2D t = b.Texture; BitmapSource.Textures.Remove(t); b.Free(); return t; }

        /// One small picture right away, for the caller to keep. Null when the file cannot be read.
        public static Texture2D Read(string file, int high) { try { BitmapImage b = Unpack(File.ReadAllBytes(file), high); return b != null ? Picture(b) : null; } catch (Exception) { return null; } }
    }
}
