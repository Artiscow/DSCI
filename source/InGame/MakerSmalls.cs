using System;
using System.IO;
using System.Threading;
using System.Windows.Media.Imaging;
using BepInEx;

namespace CustomItems.Maker
{
    using ItemMaker;

    /// Small copies of pages, cards and prizes in BepInEx/cache/CustomItems/small, so that a picture is only unpacked the first time it is shown.
    /// Each is found by the content of its picture, so it stays right when pages are moved, replaced or saved again.
    internal static class Smalls
    {
        private const int High = 244;
        private const long Most = 100_000_000;   // pixels that are unpacked at the same time, 4 bytes each
        internal static readonly int AtOnce = Math.Max(3, Math.Min(8, Environment.ProcessorCount / 2));
        internal static string Folder => Path.Combine(Paths.CachePath, "CustomItems", "small");
        private static readonly object gate = new object();
        private static long unpacking; private static int warned;

        /// Works on any thread. Null when it is not a picture that can be read.
        public static BitmapImage Get(byte[] picture)
        {
            if (picture == null) return null;
            string file = Path.Combine(Folder, Name(picture));
            try
            {
                var i = new FileInfo(file);
                if (i.Exists && Faces.Unpack(File.ReadAllBytes(file), 0) is BitmapImage kept)
                {
                    if (DateTime.UtcNow - i.LastWriteTimeUtc > Plain.Fresh) try { File.SetLastWriteTimeUtc(file, DateTime.UtcNow); } catch (Exception) { }   // still in use
                    return kept;
                }
            }
            catch (Exception) { }
            BitmapImage made = Unpack(picture); if (made != null) Keep(file, made); return made;
        }

        /// Very large pictures wait for each other, to save memory.
        private static BitmapImage Unpack(byte[] picture)
        {
            Pic.Measure(picture, out int w, out int h); long size = (long)w * h;
            lock (gate) { while (unpacking > 0 && unpacking + size > Most) Monitor.Wait(gate); unpacking += size; }
            try { return Faces.Unpack(picture, High); }
            finally { lock (gate) { unpacking -= size; Monitor.PulseAll(gate); } }
        }

        private static void Keep(string file, BitmapImage b)
        {
            string tmp = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                var s = new MemoryStream();
                if (Clear(b)) { var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(b)); png.Save(s); }
                else { var jpg = new JpegBitmapEncoder { QualityLevel = 92 }; jpg.Frames.Add(BitmapFrame.Create(b)); jpg.Save(s); }
                Directory.CreateDirectory(Folder); File.WriteAllBytes(tmp, s.ToArray());
                lock (gate) { File.Delete(file); File.Move(tmp, file); }
            }
            catch (Exception e)
            {
                try { File.Delete(tmp); } catch (Exception) { }
                if (Interlocked.Exchange(ref warned, 1) == 0) Plugin.Log.LogWarning("The small pictures in the Item Maker cannot be kept, so they are made again each time: " + e.Message);
            }
        }
        /// Has see-through parts, which a JPG cannot keep.
        private static bool Clear(BitmapSource b)
        {
            var px = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(px, b.PixelWidth * 4, 0);
            for (int i = 3; i < px.Length; i += 4) if (px[i] < 255) return true;
            return false;
        }

        /// Made from every byte of the picture. Much faster than MD5, which would take longer than reading the small copy.
        private static string Name(byte[] b)
        {
            var part = new ulong[1024]; ulong x = 0xCBF29CE484222325, y = (ulong)b.Length;
            for (int at = 0; at < b.Length; at += part.Length * 8)
            {
                int n = Math.Min(part.Length * 8, b.Length - at); if (n < part.Length * 8) Array.Clear(part, 0, part.Length);
                Buffer.BlockCopy(b, at, part, 0, n);
                foreach (ulong u in part) { x = (x ^ u) * 0x9E3779B97F4A7C15; x ^= x >> 32; y = (y + u) * 0xC2B2AE3D27D4EB4F; y ^= y >> 29; }
            }
            return x.ToString("x16") + y.ToString("x16") + "-" + High;
        }
    }
}
