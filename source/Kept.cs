using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using BepInEx;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomItems
{
    /// The finished textures of one item from an earlier start, in a file of their own in BepInEx/cache/CustomItems.
    /// The file also says what they were made from. When any of that has changed, or the file is gone, they are made again.
    internal class Kept
    {
        private const int Mark = 0x4B495443;
        private const string End = ".textures";
        private static string Folder => Path.Combine(Paths.CachePath, "CustomItems");
        private static readonly object writing = new object();
        private static int warned;

        private class Part { public string Name; public int W, H, Format, Mips; public byte[] Data; }   // Data is empty for a texture that is not worth keeping

        private readonly string id, file, stamp;
        private readonly Dictionary<string, Texture2D> found = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> left = new HashSet<string>();
        private readonly List<Part> parts = new List<Part>();

        /// From: the files the textures are made of, null for one that is not there. Facts: everything else that shows on them.
        public Kept(string id, IEnumerable<string> from, params string[] facts)
        {
            this.id = id; file = Path.Combine(Folder, id + End);
            // Another version of the game can have other models, and another build of the mod can draw differently.
            var all = new List<string> { Application.buildGUID, typeof(Kept).Module.ModuleVersionId.ToString() };
            foreach (string f in from) { var i = f != null ? new FileInfo(f) : null; all.Add(i == null ? "-" : i.Name + "|" + i.Length + "|" + i.LastWriteTimeUtc.Ticks); }
            stamp = string.Join("\n", all.Concat(facts.Select(f => f ?? "-")));
        }

        /// Fetches what was kept. False when there is nothing, or nothing that still fits.
        public bool Read()
        {
            try
            {
                if (!File.Exists(file)) return false;
                using (var s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
                using (var r = new BinaryReader(s, Encoding.UTF8))
                {
                    if (r.ReadInt32() != Mark || r.ReadString() != stamp) return false;
                    for (int n = r.ReadInt32(); n > 0; n--)
                    {
                        string name = r.ReadString(); int w = r.ReadInt32(), h = r.ReadInt32(), format = r.ReadInt32(), mips = r.ReadInt32(), size = r.ReadInt32();
                        if (size == 0) { left.Add(name); continue; }
                        if (size < 0 || size > s.Length) throw new InvalidDataException("a texture of " + size + " bytes");
                        byte[] b = Room(size); for (int at = 0; at < size;) { int got = r.Read(b, at, size - at); if (got <= 0) throw new EndOfStreamException(); at += got; }
                        found[name] = new Texture2D(w, h, (TextureFormat)format, mips, false); found[name].LoadRawTextureData(b);
                    }
                }
                foreach (var t in found) { Art.Dress(t.Value, t.Key); t.Value.Apply(false, true); }
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug(id + ": its kept textures cannot be read. " + e.Message);
                foreach (Texture2D t in found.Values) Object.Destroy(t);
                found.Clear(); left.Clear();
                return false;
            }
        }

        private static byte[] room = new byte[0];
        /// Nearly all of them have the same size, so the memory is used again.
        private static byte[] Room(int size) { if (room.Length != size) room = new byte[size]; return room; }
        public static void Rest() => room = new byte[0];

        /// A texture from the last Read, null when it was not among them.
        public Texture2D Take(string name) => found.TryGetValue(name, out Texture2D t) ? t : null;
        /// It was made, but only its original is kept.
        public bool Skipped(string name) => left.Contains(name);

        /// Before its pixels go to the graphics card. One that could not be compressed takes more room than it saves time.
        public void Add(Texture2D t)
        {
            bool small = t.format == TextureFormat.DXT1 || t.format == TextureFormat.DXT5;
            parts.Add(new Part { Name = t.name, W = t.width, H = t.height, Format = (int)t.format, Mips = t.mipmapCount, Data = small ? t.GetRawTextureData() : new byte[0] });
        }

        /// Everything that was added, for the next start. The game does not wait for the disk.
        public void Write() => ThreadPool.QueueUserWorkItem(_ =>
        {
            string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            lock (writing)
                try
                {
                    Directory.CreateDirectory(Folder);
                    using (var w = new BinaryWriter(new FileStream(tmp, FileMode.Create), Encoding.UTF8))
                    {
                        w.Write(Mark); w.Write(stamp); w.Write(parts.Count);
                        foreach (Part p in parts) { w.Write(p.Name); w.Write(p.W); w.Write(p.H); w.Write(p.Format); w.Write(p.Mips); w.Write(p.Data.Length); w.Write(p.Data); }
                    }
                    if (File.Exists(file)) File.Delete(file);
                    File.Move(tmp, file);
                }
                catch (Exception e)
                {
                    if (Interlocked.Exchange(ref warned, 1) == 0) Plugin.Log.LogWarning("Finished textures cannot be kept, so the next start takes longer: " + e.Message);
                    try { File.Delete(tmp); } catch (Exception) { }
                }
                finally { parts.Clear(); }
        });

        /// Removes what belongs to items that are not there any more.
        public static void Tidy(IEnumerable<string> ids)
        {
            var known = new HashSet<string>(ids.Select(i => i + End), StringComparer.OrdinalIgnoreCase);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                lock (writing)
                    try { if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder)) if (!known.Contains(Path.GetFileName(f))) File.Delete(f); }
                    catch (Exception) { }
            });
        }
    }
}
