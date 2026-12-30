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
        internal static readonly TimeSpan Fresh = TimeSpan.FromDays(7); private static readonly TimeSpan Old = TimeSpan.FromDays(60);
        private static int warned;

        /// A file with this picture that the game can read: the same one, or the PNG that was made of it. Throws with a message for people.
        public static string File(string path)
        {
            if (Native(path)) return path;
            string key = Key(path), to = Kept(key); if (to == null) { Keep(path, key, System.IO.File.ReadAllBytes(path)); to = Kept(key); }
            if (to == null) return path;
            origin[to] = path; return to;
        }

        /// The same, without the need for a file.
        public static byte[] Bytes(string path)
        {
            byte[] b = System.IO.File.ReadAllBytes(path); if (ItemMaker.Pic.Native(b)) return b;
            string key = Key(path), to = Kept(key); if (to != null) return System.IO.File.ReadAllBytes(to);
            byte[] made = Keep(path, key, b); Clean();
            return made ?? ((to = Kept(key)) != null ? System.IO.File.ReadAllBytes(to) : Make(path, b));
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

        // ---- the kept files: "<place>-<state>-<content>.png", all three of the file it was made of

        private static readonly object gate = new object();
        private static Dictionary<string, string> kept;                                                            // place and state -> content
        private static readonly Dictionary<string, string> places = new Dictionary<string, string>();              // place -> the file there
        private static readonly HashSet<string> changed = new HashSet<string>();                                   // places that got another PNG

        /// Another file, or the same one after a change, has another key.
        private static string Key(string path)
        {
            var i = new FileInfo(path); string place = Short(i.FullName); lock (gate) places[place] = path;
            return State(place, i);
        }
        private static string State(string place, FileInfo i) => place + "-" + Short(i.Length + "|" + i.LastWriteTimeUtc.Ticks);
        private static string PlaceOf(string key) => key.Substring(0, key.IndexOf('-'));
        private static string Name(string key, string content) => Path.Combine(Folder, key + "-" + content + ".png");
        private static string Short(string s) => Hash(Encoding.UTF8.GetBytes(s)).Substring(0, 16);   // Windows only takes short paths
        private static string Hash(byte[] b) { using (var h = MD5.Create()) return string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))); }

        /// Read once from the names of the files.
        private static Dictionary<string, string> All()
        {
            lock (gate)
            {
                if (kept != null) return kept;
                kept = new Dictionary<string, string>();
                try { if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder, "*.png")) { string[] n = Path.GetFileNameWithoutExtension(f).Split('-'); if (n.Length == 3) kept[n[0] + "-" + n[1]] = n[2]; } } catch (Exception) { }
                return kept;
            }
        }
        /// The PNG, or null.
        private static string Kept(string key)
        {
            lock (gate)
            {
                if (!All().TryGetValue(key, out string content)) return null;
                var i = new FileInfo(Name(key, content)); if (!i.Exists) { kept.Remove(key); return null; }
                if (DateTime.UtcNow - i.LastWriteTimeUtc > Fresh) try { System.IO.File.SetLastWriteTimeUtc(i.FullName, DateTime.UtcNow); } catch (Exception) { }   // still in use
                return i.FullName;
            }
        }
        /// Gives the new PNG, or null if there was one of the same picture.
        private static byte[] Keep(string path, string key, byte[] b)
        {
            string content = Hash(b); if (Take(key, content)) return null;
            b = Make(path, b); Write(key, content, b); return b;
        }
        /// The PNG of the same picture in another place goes along with it, such as when pages were moved. If the picture is still in that place too, each has its own.
        private static bool Take(string key, string content)
        {
            lock (gate)
            {
                if (Kept(key) != null) return true;
                string from = null; bool free = false;
                foreach (string k in All().Where(e => e.Value == content).Select(e => e.Key).ToList()) if (Kept(k) != null) { from = k; if (free = !Current(k)) break; }
                if (from == null) return false;
                string to = Name(key, content), tmp = Temporary();
                try
                {
                    if (free) { System.IO.File.Move(Name(from, content), to); kept.Remove(from); }
                    else { System.IO.File.Copy(Name(from, content), tmp); System.IO.File.Move(tmp, to); }
                }
                catch (Exception) { try { System.IO.File.Delete(tmp); } catch (Exception) { } return false; }
                kept[key] = content; changed.Add(PlaceOf(key)); return true;
            }
        }
        /// The file it was made of is still there and the same.
        private static bool Current(string key)
        {
            string place = PlaceOf(key); if (!places.TryGetValue(place, out string path)) return false;
            try { var i = new FileInfo(path); return i.Exists && State(place, i) == key; } catch (Exception) { return true; }
        }
        private static string Temporary() => Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".tmp");
        private static void Write(string key, string content, byte[] b)
        {
            string to = Name(key, content), tmp = Temporary();
            try
            {
                Directory.CreateDirectory(Folder); System.IO.File.WriteAllBytes(tmp, b);
                lock (gate) { if (!System.IO.File.Exists(to)) System.IO.File.Move(tmp, to); else System.IO.File.Delete(tmp); All()[key] = content; changed.Add(PlaceOf(key)); }
            }
            catch (Exception e)
            {
                try { System.IO.File.Delete(tmp); } catch (Exception) { }
                if (!System.IO.File.Exists(to) && Interlocked.Exchange(ref warned, 1) == 0) Plugin.Log.LogWarning("Pictures cannot be kept as PNG, so pages in other formats stay empty: " + e.Message);
            }
        }
        /// Deletes what was made of the files that were in the changed places before. Not while pages are waiting or an item is being saved: until then, another place may need it.
        private static void Clean()
        {
            lock (gate)
            {
                if (busy || Live.Bringing > 0) return;   // the next time, then
                foreach (string k in All().Keys.Where(k => changed.Contains(PlaceOf(k))).ToList())
                    if (!Current(k)) try { System.IO.File.Delete(Name(k, kept[k])); kept.Remove(k); } catch (Exception) { }
                changed.Clear();
            }
        }

        // ---- ahead of time

        private static readonly Queue<string> waiting = new Queue<string>(); private static volatile bool busy;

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
                string path = waiting.Dequeue(), key = null; byte[] b = null;
                try { if (System.IO.File.Exists(path) && !Native(path) && Kept(key = Key(path)) == null) b = System.IO.File.ReadAllBytes(path); } catch (Exception) { }
                if (b == null) continue;
                Task work = Task.Run(() => Keep(path, key, b)); while (!work.IsCompleted) yield return null;
                if (work.Exception != null) Plugin.Log.LogWarning(Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path))) + ": page " + work.Exception.InnerException.Message);
            }
            busy = false; Task.Run(Clean);
        }

        /// Removes what nothing has used for a long time, also of the small pictures in the Item Maker.
        public static void Tidy() => ThreadPool.QueueUserWorkItem(_ =>
        {
            foreach (string folder in new[] { Folder, Maker.Smalls.Folder })
                try { if (Directory.Exists(folder)) foreach (string f in Directory.GetFiles(folder)) if (DateTime.UtcNow - System.IO.File.GetLastWriteTimeUtc(f) > Old) System.IO.File.Delete(f); }
                catch (Exception) { }
        });
    }
}
