using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ItemMaker
{
    /// Songs for the shop, in the folder "Music" next to the items.
    public static class Songs
    {
        public const string Filter = "Songs|*.mp3;*.ogg;*.wav", Note = "Your songs play in the shop, one after another in no fixed order. They stay on this PC and are never put into an exported pack.";
        public static string Folder => Path.Combine(Path.GetDirectoryName(ItemFolders.Root), "Music");
        private static string Notes => Path.Combine(Folder, "music.json");
        private static readonly string[] kinds = { ".mp3", ".ogg", ".wav" };

        public static List<string> All() => Directory.Exists(Folder) ? Directory.GetFiles(Folder).Where(f => kinds.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase).ToList() : new List<string>();
        public static string Name(string file) => Path.GetFileNameWithoutExtension(file);

        /// On: play them at all. Games: also the game's own songs. Off: single songs that wait.
        public class Settings { public bool On = true, Games = true; public double Volume = 1; public HashSet<string> Off = new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
        public static Settings Read()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(Notes)) return s; object o = Json.Read(File.ReadAllText(Notes));
                s.On = !(Json.At(o, "on") is bool a) || a; s.Games = !(Json.At(o, "game_songs") is bool b) || b; if (Json.Number(Json.At(o, "volume"))) s.Volume = Math.Max(0, Math.Min(1.5, Convert.ToDouble(Json.At(o, "volume"))));
                foreach (object f in Json.List(Json.At(o, "off"))) if (f is string n) s.Off.Add(n);
            }
            catch (Exception) { }
            return s;
        }
        public static void Write(Settings s)
        {
            Directory.CreateDirectory(Folder); var o = new Dictionary<string, object> { { "on", s.On }, { "game_songs", s.Games }, { "volume", Math.Round(s.Volume, 2) }, { "off", s.Off.Where(f => File.Exists(Path.Combine(Folder, f))).Select(f => (object)f).ToList() } };
            File.WriteAllText(Notes, Json.Write(o), new System.Text.UTF8Encoding(false));
        }

        /// Copies songs into the folder. Tells how many were new.
        public static int Add(IEnumerable<string> files)
        {
            int n = 0; Directory.CreateDirectory(Folder);
            foreach (string f in files)
            {
                string kind = Path.GetExtension(f).ToLowerInvariant(); if (!kinds.Contains(kind)) throw new Exception(Path.GetFileName(f) + " is not an MP3, OGG or WAV file.");
                if (string.Equals(Path.GetDirectoryName(Path.GetFullPath(f)), Path.GetFullPath(Folder), StringComparison.OrdinalIgnoreCase)) continue;
                string to = Path.Combine(Folder, Name(f) + kind);
                if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(f).Length) continue;   // the same song again
                for (int i = 2; File.Exists(to); i++) to = Path.Combine(Folder, Name(f) + " " + i + kind);
                File.Copy(f, to); n++;
            }
            return n;
        }
        public static void Remove(string file) { if (File.Exists(file)) Item.Recycle(file, false); }

        /// Changes whenever a song or a setting does.
        public static string Mark() { string m = ""; foreach (string f in All()) { var i = new FileInfo(f); m += i.Name + i.Length + "|"; } return m + (File.Exists(Notes) ? File.GetLastWriteTimeUtc(Notes).Ticks : 0); }
    }
}
