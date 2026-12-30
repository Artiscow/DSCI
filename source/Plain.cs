using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BepInEx;
using UnityEngine;

namespace CustomItems
{
    /// The game reads PNG and JPG only. Pictures of items in other formats are kept as PNG too, in BepInEx/cache/CustomItems/pictures.
    /// The files in the item's folder stay as they are.
    internal static class Plain
    {
        private static string Folder => Path.Combine(Paths.CachePath, "CustomItems", "pictures");
        private static readonly Dictionary<string, string> origin = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // the PNG -> what it was made of
        private static readonly TimeSpan Fresh = TimeSpan.FromDays(7), Old = TimeSpan.FromDays(60);
        private static int warned;

        /// A file with this picture that the game can read: the same one, or the PNG that was made of it. Throws with a message for people.
        public static string File(string path)
        {
            if (Native(path)) return path;
            string to = Place(path); if (!Kept(to)) Write(to, Make(path, System.IO.File.ReadAllBytes(path)));
            if (!System.IO.File.Exists(to)) return path;
            origin[to] = path; return to;
        }

        /// The same, without the need for a file.
        public static byte[] Bytes(string path)
        {
            byte[] b = System.IO.File.ReadAllBytes(path); if (ItemMaker.Pic.Native(b)) return b;
            string to = Place(path); if (Kept(to)) return System.IO.File.ReadAllBytes(to);
            Write(to, b = Make(path, b)); return b;
        }

        /// The picture in an item's folder that a file was made of.
        public static string Origin(string path) => origin.TryGetValue(path, out string from) ? from : path;

        private static bool Native(string path)
        {
            var head = new byte[12]; using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) s.Read(head, 0, head.Length);
            return ItemMaker.Pic.Native(head);
        }
        private static byte[] Make(string path, byte[] b)
        {
            try { return ItemMaker.Pic.Plain(b, out _, out _); }
            catch (Exception e) { throw new Exception(Path.GetFileName(path) + " is not a picture that can be read (" + e.Message + ")"); }
        }

        /// Another file, or the same one after a change, has another name here. The part before the "-" is for its place.
        private static string Place(string path) { var i = new FileInfo(path); return Path.Combine(Folder, Hash(i.FullName) + "-" + Hash(i.Length + "|" + i.LastWriteTimeUtc.Ticks) + ".png"); }
        private static string Hash(string s) { using (var h = MD5.Create()) return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(s)).Select(b => b.ToString("x2"))); }
        /// What was made of the file that was in the same place before, such as a page before the item was saved again.
        private static void Replaced(string by)
        {
            string name = Path.GetFileName(by);
            try { foreach (string f in Directory.GetFiles(Folder, name.Substring(0, name.IndexOf('-') + 1) + "*.png")) if (!Path.GetFileName(f).Equals(name, StringComparison.OrdinalIgnoreCase)) System.IO.File.Delete(f); } catch (Exception) { }
        }
        private static bool Kept(string file)
        {
            var i = new FileInfo(file); if (!i.Exists) return false;
            if (DateTime.UtcNow - i.LastWriteTimeUtc > Fresh) try { System.IO.File.SetLastWriteTimeUtc(file, DateTime.UtcNow); } catch (Exception) { }   // still in use
            return true;
        }
        private static void Write(string to, byte[] b)
        {
            string tmp = to + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { Directory.CreateDirectory(Folder); System.IO.File.WriteAllBytes(tmp, b); if (!System.IO.File.Exists(to)) System.IO.File.Move(tmp, to); else System.IO.File.Delete(tmp); Replaced(to); }
            catch (Exception e)
            {
                try { System.IO.File.Delete(tmp); } catch (Exception) { }
                if (!System.IO.File.Exists(to) && Interlocked.Exchange(ref warned, 1) == 0) Plugin.Log.LogWarning("Pictures cannot be kept as PNG, so pages in other formats stay empty: " + e.Message);
            }
        }

        // ---- ahead of time

        private static readonly Queue<string> waiting = new Queue<string>(); private static bool busy;

        /// Pages that will need it, so that opening a book does not wait for them.
        public static void Ahead(IEnumerable<string> pages)
        {
            foreach (string p in pages) if (Array.IndexOf(ItemMaker.Pic.Types, Path.GetExtension(p).ToLowerInvariant()) > 2) waiting.Enqueue(p);
            if (waiting.Count > 0 && !busy) { busy = true; Plugin.Run(Working()); }
        }
        private static IEnumerator Working()
        {
            while (waiting.Count > 0)
            {
                yield return null;
                // The files are read here: an open file elsewhere would keep its folder from being moved or deleted.
                string path = waiting.Dequeue(), to = null; byte[] b = null;
                try { if (System.IO.File.Exists(path) && !Native(path) && !Kept(to = Place(path))) b = System.IO.File.ReadAllBytes(path); } catch (Exception) { }
                if (b == null) continue;
                Task work = Task.Run(() => Write(to, Make(path, b))); while (!work.IsCompleted) yield return null;
                if (work.Exception != null) Plugin.Log.LogWarning(Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path))) + ": page " + work.Exception.InnerException.Message);
            }
            busy = false;
        }

        /// Removes what nothing has used for a long time.
        public static void Tidy() => ThreadPool.QueueUserWorkItem(_ =>
        {
            try { if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder)) if (DateTime.UtcNow - System.IO.File.GetLastWriteTimeUtc(f) > Old) System.IO.File.Delete(f); }
            catch (Exception) { }
        });
    }
}
