using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ItemMaker
{
    /// Items packed into one zip for other people.
    public static class Export
    {
        private static readonly string[] Types = new[] { ".json", ".glb", ".gltf", ".vrm", ".obj", ".mtl", ".stl", ".bin" }.Concat(Pic.Types).ToArray();
        /// Only what an item is made of: never a program, whatever lies in the folder.
        internal static bool Belongs(string file) => Types.Contains(Path.GetExtension(file).ToLowerInvariant()) && !Path.GetFileName(file).StartsWith(".");

        /// The files of an item folder, as "pages/1.png".
        internal static List<string> Files(string dir)
        {
            string root = Path.GetFullPath(dir).TrimEnd('\\', '/');
            return Directory.GetFiles(root, "*", SearchOption.AllDirectories).Where(Belongs).Select(f => f.Substring(root.Length + 1).Replace('\\', '/')).Where(f => !f.Split('/').Any(p => p.StartsWith(".")) && !f.StartsWith("pages.new/", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.Ordinal).ToList();
        }

        public static string FileName(List<Item> items) => Import.CleanName(items.Count == 1 ? items[0].Name : Common(items) is string c && c.Length > 0 ? c.Split('/').Last() : "My items") + ".zip";
        private static string Common(List<Item> items)
        {
            string[] a = ItemFolders.Under(items[0].Dir).Split('/'); int n = a.Length;
            foreach (Item i in items) { string[] b = ItemFolders.Under(i.Dir).Split('/'); int k = 0; while (k < n && k < b.Length && a[k] == b[k]) k++; n = k; }
            return string.Join("/", a.Take(n));
        }

        public const string KeepWebP = "Keep WebP pictures: smaller, but the original mod cannot show them";

        public const string MovingNote = "Moving screenshots are packed as they are. The original mod and older versions of this one cannot show them.";
        public static bool HasMoving(Item i) { try { return i.Format.Moves && Moving(i, Files(i.Dir)).Count > 0; } catch (Exception) { return false; } }
        /// The screenshots that move, each with its "_mosaic" twin: the game only finds that in the same format. One beside a PNG or JPG with its name does not count.
        private static HashSet<string> Moving(Item i, List<string> files)
        {
            var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase); if (!i.Format.Moves) return all;
            string Stem(string f) => f.Substring(0, f.Length - Path.GetExtension(f).Length);
            bool Own(string f) => Regex.IsMatch(f, "\\.(png|jpe?g)$", RegexOptions.IgnoreCase);
            var own = new HashSet<string>(files.Where(Own).Select(Stem), StringComparer.OrdinalIgnoreCase);
            foreach (string f in files.Where(f => Regex.IsMatch(f, "^pages(_en)?/[^/]+$", RegexOptions.IgnoreCase) && Pic.IsPicture(f) && (Own(f) || !own.Contains(Stem(f)))))
            {
                if (!Pic.Moves(Path.Combine(i.Dir, f))) continue;
                string stem = Stem(f), twin = (stem.EndsWith("_mosaic", StringComparison.OrdinalIgnoreCase) ? stem.Substring(0, stem.Length - 7) : stem + "_mosaic") + Path.GetExtension(f);
                all.Add(f); if (!own.Contains(Stem(twin))) all.Add(twin);
            }
            return all;
        }

        /// WebP pictures go into the zip as PNG, for versions of the mod that cannot read them, unless they are to stay or are screenshots that move. The items' own folders are only read.
        /// Tell: hears what is going on, for people. All of it can run beside the window's own thread.
        public static void Write(List<Item> items, string to, bool editable, bool webp, Action<string> tell = null)
        {
            string tmp = to + ".tmp";
            try
            {
                using (var f = new FileStream(tmp, FileMode.Create)) using (var z = new ZipArchive(f, ZipArchiveMode.Create))
                {
                    void Put(string name, byte[] b, bool pack) { using (Stream s = z.CreateEntry(name, pack ? CompressionLevel.Optimal : CompressionLevel.NoCompression).Open()) s.Write(b, 0, b.Length); }
                    Put("How to add these items.txt", new UTF8Encoding(true).GetBytes("These are items for Doujin Shop Simulator with the Custom Items mod.\r\nGet the mod here: https://github.com/Rantark/doujin-shop-custom-items\r\n\r\nOpen the Item Maker, in the game or on the desktop, press Import and choose this zip file.\r\n\r\nItems: " + string.Join(", ", items.Select(i => i.Name)) + "\r\n"), true);
                    int skip = Common(items).Length;
                    var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    List<List<string>> files = items.Select(i => Files(i.Dir).Where(rel => editable || !rel.StartsWith("edit/", StringComparison.OrdinalIgnoreCase)).ToList()).ToList(); int all = files.Sum(l => l.Count), count = 0;
                    for (int at = 0; at < items.Count; at++)
                    {
                        Item i = items[at];
                        string under = ItemFolders.Under(i.Dir).Substring(skip).Trim('/');
                        string home = string.Join("/", (under + "/" + Path.GetFileName(i.Dir)).Split('/').Where(p => p.Length > 0).Select(p => p.TrimStart('_'))), free = home;
                        for (int n = 2; !used.Add(free); n++) free = home + "-" + n;
                        Dictionary<string, object> json = files[at].Contains("item.json") ? Json.Read(File.ReadAllText(Path.Combine(i.Dir, "item.json")).TrimStart('\uFEFF')) as Dictionary<string, object> ?? throw new Exception(i.Name + " has no readable item.json.") : null;
                        HashSet<string> moving = Moving(i, files[at]);
                        Dictionary<string, string> names = webp ? new Dictionary<string, string>() : AsPng(files[at], json, moving);
                        foreach (string rel in files[at])
                        {
                            tell?.Invoke("Packing file " + ++count + " of " + all + "\u2026");
                            if (!names.TryGetValue(rel, out string name)) name = rel; else if (name == null) continue;
                            byte[] b;
                            // With its id written down it stays the same item, whatever its folder is called later.
                            if (rel == "item.json") b = Import.WithId(json, ItemFolders.IdOf(i.Dir));
                            else
                            {
                                b = File.ReadAllBytes(Path.Combine(i.Dir, rel));
                                if (!webp && !moving.Contains(rel) && Pic.IsPicture(rel) && (name != rel || WebP.Is(b)))
                                    try { b = Pic.Plain(b, out _, out _); } catch (Exception e) { throw new Exception(i.Name + ": " + rel + " is not a picture that can be read (" + e.Message + "). Replace it or remove it, and try again."); }
                            }
                            Put(free + "/" + name, b, !Regex.IsMatch(name, "\\.(png|jpe?g|webp|gif)$", RegexOptions.IgnoreCase));
                        }
                    }
                }
                if (File.Exists(to)) File.Delete(to);
                File.Move(tmp, to);
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { } }
        }

        /// What the .webp files of an item, other than those that stay, are called as PNG, null for one that does not count because a PNG or JPG with its name is there.
        /// Cards and prizes that name such a file in item.json get the new name.
        private static Dictionary<string, string> AsPng(List<string> files, Dictionary<string, object> json, HashSet<string> stay)
        {
            bool Is(string f) => f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) && !stay.Contains(f);
            string Rel(Dictionary<string, object> d)
            {
                var parts = new List<string>();
                if (d.TryGetValue("picture", out object p) && p is string s) foreach (string x in s.Replace('\\', '/').Split('/')) if (x == ".." && parts.Count > 0) parts.RemoveAt(parts.Count - 1); else if (x.Length > 0 && x != ".") parts.Add(x);
                return string.Join("/", parts);
            }
            var naming = new[] { "cards", "prizes" }.SelectMany(k => json != null && json.TryGetValue(k, out object l) && l is object[] a ? a.OfType<Dictionary<string, object>>() : new Dictionary<string, object>[0]).Where(d => Is(Rel(d))).ToList();
            var taken = new HashSet<string>(files.Where(f => !Is(f)), StringComparer.OrdinalIgnoreCase); var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool Taken(string stem) => new[] { ".png", ".jpg", ".jpeg" }.Any(t => taken.Contains(stem + t));
            foreach (string f in files.Where(Is))
            {
                string stem = f.Substring(0, f.Length - 5), free = stem;
                if (!naming.Any(d => Rel(d).Equals(f, StringComparison.OrdinalIgnoreCase)) && Taken(stem)) { names[f] = null; continue; }
                for (int n = 2; Taken(free); n++) free = stem + "-" + n;
                taken.Add(names[f] = free + ".png");
            }
            foreach (var d in naming) if (names.TryGetValue(Rel(d), out string now) && now != null) d["picture"] = now;
            return names;
        }
    }

    public enum Known { Skip, Replace, Both }

    /// Finds items in a zip or in any folder, also ones that were not made with this program, and adds the chosen ones.
    public class Import : IDisposable
    {
        public class Found
        {
            public string Title, Type, Id, Note = "", Problem;
            public bool Take = true, Same;
            public string Have;                   // the folder of an item here with the same id
            public string Under = "", Folder;     // where it lies in what was chosen
            internal Dictionary<string, object> Data;
            internal readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // name in the item -> file
            public string Picture => new[] { "cover", "pack", "header" }.SelectMany(n => Pic.Types.Select(t => n + t)).Select(n => Files.TryGetValue(n, out string f) ? f : null).FirstOrDefault(f => f != null);
            public bool Can => Problem == null;
            internal string[] Loose;              // only pictures: these can also go into one item together
        }

        public readonly List<Found> Items = new List<Found>();
        public string Name = "";
        public bool Cut { get; private set; }     // there was more than it looks through
        private string temp, root, made; private int dirs;
        private const int MostDirs = 20000, MostItems = 2000; private const long MostBytes = 4000000000;
        public const string Filter = "Zip or comic file|*.zip;*.cbz";

        private Action<string> tell;

        /// Tell: hears what is going on, for people. All of it can run beside the window's own thread.
        public static Import Read(string path, Action<string> tell = null)
        {
            var i = new Import { tell = tell };
            try { i.Open(path); return i; } catch (Exception) { i.Dispose(); throw; }
        }

        private void Open(string path)
        {
            path = Path.GetFullPath(path);
            if (Directory.Exists(path))
            {
                root = path.TrimEnd('\\', '/'); Name = Path.GetFileName(root);
                string mine = Path.GetFullPath(ItemFolders.Root);
                if ((root + "\\").StartsWith(mine.TrimEnd('\\', '/') + "\\", StringComparison.OrdinalIgnoreCase)) throw new Exception("These items are in your game already.");
            }
            else
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".rar" || ext == ".7z" || ext == ".cbr" || ext == ".cb7") throw new Exception("Only zip files can be read. Unpack it first, then choose the folder.");
                Name = Path.GetFileNameWithoutExtension(path);
                root = temp = Path.Combine(Path.GetTempPath(), "CustomItems-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(temp);
                try { Unpack(path); } catch (InvalidDataException) { throw new Exception(Path.GetFileName(path) + " is not a zip file, or it is damaged."); }
            }
            if (StoryPack.Is(root)) throw new Exception("This is a series with characters, not items. Open it under Characters and series, with Open a series file.");
            Look(root, 0);
            if (Items.Count == 0) return;
            Dictionary<string, string> here = ItemFolders.ById(); int n = 0;
            foreach (Found f in Items) { tell?.Invoke("Comparing " + ++n + " of " + Items.Count + " with your items\u2026"); Compare(f, here); }
        }

        private void Unpack(string path)
        {
            using (ZipArchive z = ZipFile(path))
            {
                if (z.Entries.Count > 100000 || z.Entries.Sum(e => e.Length) > MostBytes) throw new Exception("This file is too large to be items for the game.");
                string home = Path.GetFullPath(temp) + Path.DirectorySeparatorChar; long all = 0; var part = new byte[81920]; int count = 0;
                foreach (ZipArchiveEntry e in z.Entries)
                {
                    tell?.Invoke("Unpacking " + ++count + " of " + z.Entries.Count + "\u2026");
                    string name = e.FullName.Replace('\\', '/');
                    if (name.EndsWith("/") || !Export.Belongs(name)) continue;
                    if (name.Contains(":") || name.Split('/').Any(p => p == ".." || p.Trim().Length == 0)) continue;   // never outside its folder
                    string to; try { to = Path.GetFullPath(Path.Combine(temp, name)); } catch (Exception) { continue; }
                    if (!to.StartsWith(home, StringComparison.OrdinalIgnoreCase)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    using (Stream s = e.Open()) using (var f = new FileStream(to, FileMode.Create))
                        for (int n; (n = s.Read(part, 0, part.Length)) > 0;) { all += n; if (all > MostBytes) throw new Exception("This file is too large to be items for the game."); f.Write(part, 0, n); }
                }
            }
        }
        private static ZipArchive ZipFile(string path) => new ZipArchive(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read), ZipArchiveMode.Read);

        // ---- finding

        private void Look(string dir, int depth)
        {
            if (++dirs > MostDirs || Items.Count >= MostItems) { Cut = true; return; }
            if (Items.Count > 0) tell?.Invoke("Looking for items, " + Items.Count + " found so far\u2026");
            string[] files, inside;
            try { files = Directory.GetFiles(dir); inside = Directory.GetDirectories(dir).Where(d => (File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0 && !Path.GetFileName(d).StartsWith(".") && !Path.GetFileName(d).StartsWith("$")).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch (Exception) { return; }
            files = files.Where(f => !Path.GetFileName(f).StartsWith(".")).ToArray();
            string own = files.FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant() == "item.json");
            if (own != null && Own(dir, own)) return;
            bool any = false;
            foreach (string f in files.Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)) any |= Foreign(dir, f, files);
            if (!any)
            {
                string[] pics = files.Where(Pic.IsPicture).ToArray();
                string front = Named(pics, "cover", "front");
                // A folder with a cover, or with nothing but one picture, is one item. Several loose pictures are one each.
                if (pics.Length > 0 && dir != root && (front != null || pics.Length == 1)) { Bare(dir, front ?? pics[0], pics, Path.GetFileName(dir)); any = true; if (inside.All(d => Path.GetFileName(d).ToLowerInvariant() == "pages")) return; }
                else foreach (string p in pics) if (Items.Count < MostItems) Bare(dir, p, new string[0], Path.GetFileNameWithoutExtension(p));
            }
            if (depth < 30) foreach (string d in inside) if (!(any && new[] { "pages", "images", "textures", "edit" }.Contains(Path.GetFileName(d).ToLowerInvariant()))) Look(d, depth + 1);
        }

        private Found New(string dir, string name)
        {
            string rel = dir.Length > root.Length ? dir.Substring(root.Length + 1).Replace('\\', '/') : "";
            return new Found { Under = rel, Folder = name };
        }

        /// A folder of this mod. False when its item.json is something else.
        private bool Own(string dir, string json)
        {
            Found f = New(dir, Path.GetFileName(dir)); f.Under = f.Under.Contains("/") ? f.Under.Substring(0, f.Under.LastIndexOf('/')) : "";
            if (dir == root) f.Folder = Name;
            Dictionary<string, object> d;
            try { d = Json.Read(File.ReadAllText(json).TrimStart('\uFEFF')) as Dictionary<string, object>; }
            catch (Exception) { f.Title = f.Folder; f.Type = ""; f.Problem = "Its item.json cannot be read."; f.Take = false; Items.Add(f); return true; }
            Item it = Item.Load(dir, false);
            if (d == null || it.Problem != null) return false;
            f.Data = d; f.Title = it.Name; f.Type = it.Format.Name;
            f.Id = Text(d, "id") is string id && ItemFolders.KeepId(id).Length > 0 ? ItemFolders.KeepId(id) : ItemFolders.CleanId(f.Folder.TrimStart('_'));
            foreach (string rel in Export.Files(dir)) if (!rel.Equals("item.json", StringComparison.OrdinalIgnoreCase)) f.Files[rel] = Path.Combine(dir, rel);
            if (f.Picture == null && !(it.Format.Id == "prop" && Shape3D.Find(dir) != null) && !it.Format.IsSet) { f.Problem = "It has no cover picture."; f.Take = false; }
            if (f.Folder.StartsWith("_") || f.Under.Split('/').Any(p => p.StartsWith("_"))) f.Take = false;
            Items.Add(f); return true;
        }

        private static readonly string[] Titles = { "title", "title_en", "titleEn", "name", "name_en", "nameEn", "displayName", "display_name", "productName", "product_name", "label" };

        /// The file of another program: one product, or a list of them.
        private bool Foreign(string dir, string json, string[] files)
        {
            object all;
            try { if (new FileInfo(json).Length > 50000000) return false; all = Json.Read(File.ReadAllText(json).TrimStart('\uFEFF')); } catch (Exception) { return false; }
            var list = new List<Dictionary<string, object>>(); bool one = false;
            if (all is Dictionary<string, object> d)
            {
                object inner = new[] { "items", "products", "catalogue", "catalog", "entries", "data" }.Select(k => Get(d, k)).FirstOrDefault(v => v is object[] || v is Dictionary<string, object>);
                if (inner is object[] a) list.AddRange(a.OfType<Dictionary<string, object>>());
                else if (inner is Dictionary<string, object> m && m.Values.All(v => v is Dictionary<string, object>)) foreach (var kv in m) { var v = (Dictionary<string, object>)kv.Value; if (Get(v, "id") == null) v["id"] = kv.Key; list.Add(v); }
                else { list.Add(d); one = true; }
            }
            else if (all is object[] a) list.AddRange(a.OfType<Dictionary<string, object>>());
            int before = Items.Count;
            foreach (var p in list) if (Items.Count < MostItems) Product(dir, json, files, p, one || list.Count == 1);
            return Items.Count > before;
        }

        private void Product(string dir, string json, string[] files, Dictionary<string, object> p, bool alone)
        {
            string title = Titles.Select(k => Text(p, k)).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));
            if (title == null) return;
            string id = Text(p, "id") ?? Text(p, "key") ?? Text(p, "sku"), stem = Path.GetFileNameWithoutExtension(json);
            string[] pics = files.Where(Pic.IsPicture).ToArray();
            string cover = Linked(dir, p, "cover", "coverImage", "cover_image", "coverPath", "front", "image", "imagePath", "image_path", "picture", "texture", "thumbnail", "art", "icon")
                ?? pics.FirstOrDefault(f => Same(f, id) || Same(f, title)) ?? (alone ? Named(pics, "cover", "front") ?? pics.FirstOrDefault(f => Same(f, stem)) ?? (pics.Length == 1 ? pics[0] : null) : null);
            string model = Linked(dir, p, "model", "modelPath", "model_path", "mesh") ?? (alone ? files.FirstOrDefault(Shape3D.IsModel) : null);
            if (model != null && !Shape3D.IsModel(model)) model = null;
            // Settings of programs also have a "name": without a picture or a model it is no product.
            if (cover == null && model == null) { if (!alone && (Get(p, "price") ?? Get(p, "retail") ?? Get(p, "format")) != null) Items.Add(new Found { Title = title, Type = "", Folder = title, Problem = "Its picture was not found.", Take = false, Id = ItemFolders.CleanId(id ?? title) }); return; }

            Found f = New(dir, alone && dir != root ? Path.GetFileName(dir) : title);
            if (alone && dir != root) f.Under = f.Under.Contains("/") ? f.Under.Substring(0, f.Under.LastIndexOf('/')) : "";
            string said = new[] { "format", "type", "category", "kind", "itemType", "item_type", "productType", "product_type" }.Select(k => Text(p, k)).FirstOrDefault(t => TypeOf(t) != null) ?? Text(p, "format") ?? Text(p, "type");
            Format type = TypeOf(said); var notes = new List<string>();
            if (type != null && type.IsSet) { f.Title = title; f.Type = type.Name; f.Id = ItemFolders.CleanId(id ?? title); f.Problem = "A whole series from another program cannot be read."; f.Take = false; Items.Add(f); return; }
            if (type == null) { type = Format.Get(cover == null ? "prop" : "manga"); notes.Add("Its type is not known, so it becomes: " + type.Name); }
            var o = new Dictionary<string, object> { ["title"] = title, ["format"] = type.Id };
            void Take(string to, params string[] from) { foreach (string k in from) if (Get(p, k) is object v && !(v is Dictionary<string, object>)) { o[to] = v; return; } }
            Take("title_ja", "title_ja", "titleJa", "title_jp", "name_ja", "nameJa"); Take("circle", "circle", "artist", "author", "brand", "maker", "publisher", "creator");
            Take("retail", "retail", "retail_price", "retailPrice", "price", "list_price", "listPrice", "msrp", "sellPrice"); Take("wholesale", "wholesale", "wholesale_price", "wholesalePrice", "cost", "buyPrice");
            Take("tags", "tags", "genres"); Take("hype", "hype", "popularity"); Take("quality", "quality"); Take("limited", "limited"); Take("series", "series"); Take("height", "height"); Take("from_day", "from_day"); foreach (string k in new[] { "rush", "rush_days", "sale_day", "sale_days", "sale_every", "sale_off" }) Take(k, k);
            foreach (string k in new[] { "retail", "wholesale", "hype", "quality", "height" }) if (o.TryGetValue(k, out object v) && !double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out _)) o.Remove(k);
            object heat = Get(p, "heat") ?? Get(p, "heat_tier") ?? Get(p, "tier");
            if (heat != null && double.TryParse(Convert.ToString(heat, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out double h)) o["heat"] = (int)Math.Max(0, Math.Min(5, h));
            else { o["heat"] = 0; notes.Add("It gives no rating, so it is set to all ages"); }
            Fill(f, cover, model, Linked(dir, p, "back", "backCover", "back_cover", "backImage") ?? (alone ? Named(pics, "back") : null), Linked(dir, p, "spine", "spineImage", "side") ?? (alone ? Named(pics, "spine", "side") : null));
            if (type.Pages != null) Pages(f, dir, Get(p, "pages") as object[] ?? Get(p, "screenshots") as object[], alone, type.Moves);
            if (f.Files.ContainsKey("cover.png") == false && f.Picture == null && type.Id != "prop") { o["format"] = "prop"; type = Format.Get("prop"); }
            if (cover == null) o["cover_auto"] = true;
            f.Data = o; f.Title = title; f.Type = type.Name; f.Id = ItemFolders.KeepId(id ?? ""); if (f.Id.Length == 0) f.Id = ItemFolders.CleanId(title); if (f.Id.Length == 0) f.Id = "item";
            if (cover == null) { f.Problem = "It has a 3D model but no picture. Add the model with New item."; f.Take = false; }
            f.Note = notes.Count > 0 ? string.Join(". ", notes) + "." : "";
            Items.Add(f);
        }

        private void Bare(string dir, string cover, string[] beside, string title)
        {
            title = Regex.Replace(title, "[_]+", " ").Trim(); if (title.Length == 0) return;
            Found f = New(dir, title); if (beside.Length > 0) f.Under = f.Under.Contains("/") ? f.Under.Substring(0, f.Under.LastIndexOf('/')) : "";
            Fill(f, cover, null, Named(beside, "back"), Named(beside, "spine", "side"));
            if (beside.Length > 0) Pages(f, dir, null, true);
            f.Title = title; f.Type = Format.Get("manga").Name; f.Take = false; f.Note = "Only a picture. It becomes a manga for all ages with this name.";
            f.Id = ItemFolders.CleanId(title); if (f.Id.Length == 0) f.Id = "item";
            f.Data = new Dictionary<string, object> { ["title"] = title, ["format"] = "manga", ["heat"] = 0 };
            string sub = Path.Combine(dir, "pages");
            f.Loose = beside.Length == 0 ? new[] { cover } : Item.Sorted(beside).Concat(Directory.Exists(sub) ? Item.PagesIn(sub) : new string[0]).ToArray();
            Items.Add(f);
        }

        private static void Fill(Found f, string cover, string model, string back, string spine)
        {
            void Put(string name, string file) { if (file != null) f.Files[name + Ext(file)] = file; }
            Put("cover", cover); Put("back", back); Put("spine", spine);
            if (model != null) f.Files["model" + Path.GetExtension(model).ToLowerInvariant()] = model;
        }
        private static string Ext(string file) { string e = Path.GetExtension(file).ToLowerInvariant(); return e == ".png" || e == ".jpg" || e == ".jpeg" ? e : ".png"; }   // the others are turned into PNG

        private void Pages(Found f, string dir, object[] named, bool alone, bool moves = false)
        {
            IEnumerable<string> pages = named != null ? named.OfType<string>().Select(n => At(dir, n)).Where(x => x != null && Pic.IsPicture(x)) : null;
            string sub = Path.Combine(dir, "pages");
            if (pages == null && alone && Directory.Exists(sub)) pages = Item.PagesIn(sub);
            int n2 = 0; if (pages != null) foreach (string x in pages) f.Files["pages/" + ++n2 + (moves && Pic.Moves(x) ? WebP.Is(Bytes.Read(x, 64)) ? ".webp" : ".gif" : Ext(x))] = x;
        }

        private static string Named(IEnumerable<string> pics, params string[] words) => words.SelectMany(w => pics.Where(p => Path.GetFileNameWithoutExtension(p).ToLowerInvariant() == w).Concat(pics.Where(p => Regex.IsMatch(Path.GetFileNameWithoutExtension(p), "(^|[^a-z])" + w + "([^a-z]|$)", RegexOptions.IgnoreCase)))).FirstOrDefault();
        private static bool Same(string file, string name) => !string.IsNullOrEmpty(name) && (string.Equals(Path.GetFileNameWithoutExtension(file), name, StringComparison.OrdinalIgnoreCase) || ItemFolders.CleanId(name).Length > 0 && ItemFolders.CleanId(Path.GetFileNameWithoutExtension(file)) == ItemFolders.CleanId(name));
        private static object Get(Dictionary<string, object> d, string key) { foreach (var kv in d) if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value; return null; }
        private static string Text(Dictionary<string, object> d, string key)
        {
            object v = Get(d, key); if (v is Dictionary<string, object> m) v = Get(m, "en") ?? Get(m, "ja");
            return v == null || v is object[] || v is Dictionary<string, object> || v is bool ? null : Convert.ToString(v, CultureInfo.InvariantCulture).Trim();
        }
        private string Linked(string dir, Dictionary<string, object> p, params string[] keys)
        {
            object images = Get(p, "images");
            foreach (string k in keys)
            {
                string s = Text(p, k) ?? (images is Dictionary<string, object> m ? Text(m, k) : null);
                if (s != null && At(dir, s) is string f && (Pic.IsPicture(f) || Shape3D.IsModel(f))) return f;
            }
            return keys[0] == "cover" && images is object[] a && a.OfType<string>().Select(x => At(dir, x)).FirstOrDefault(x => x != null && Pic.IsPicture(x)) is string first ? first : null;
        }
        /// A file that a product names, only when it lies inside what was chosen.
        private string At(string dir, string name)
        {
            foreach (string from in new[] { dir, root })
                try { string f = Path.GetFullPath(Path.Combine(from, name.Replace('/', Path.DirectorySeparatorChar))); if (f.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(f)) return f; } catch (Exception) { }
            return null;
        }

        private static readonly string[,] Words = { { "book", "manga" }, { "comic", "manga" }, { "comics", "manga" }, { "tankobon", "manga" }, { "mangas", "manga" }, { "zine", "doujin" }, { "cd", "dvd" }, { "movie", "dvd" }, { "anime", "dvd" }, { "pc game", "game" }, { "pcgame", "game" }, { "visual novel", "game" }, { "keyring", "keychain" }, { "charm", "keychain" }, { "acrylic", "keychain" },
            { "wallscroll", "tapestry" }, { "wall scroll", "tapestry" }, { "body pillow", "dakimakura" }, { "bodypillow", "dakimakura" }, { "pillow", "dakimakura" }, { "boxed figure", "figure" }, { "loose figure", "figure_loose" }, { "framed poster", "poster_framed" }, { "hanging poster", "poster_hanging" }, { "taped poster", "poster" }, { "standee", "cutout" }, { "standup", "cutout" }, { "sticker", "floor_sticker" }, { "flooring", "floor" }, { "floor texture", "floor" }, { "carpet", "floor" }, { "wall", "wallpaper" }, { "wall texture", "wallpaper" }, { "merch", "goods" }, { "plush", "goods" }, { "gachapon", "gacha" }, { "card set", "card_set" }, { "cards", "card_set" } };
        private static Format TypeOf(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = s.Trim().ToLowerInvariant();
            foreach (string t in new[] { s, s.Replace(' ', '_').Replace('-', '_'), s.TrimEnd('s') }) if (Format.Get(t) is Format f) return f;
            string plain = s.Replace('_', ' ').Replace('-', ' ');
            for (int i = 0; i < Words.GetLength(0); i++) if (Words[i, 0] == plain) return Format.Get(Words[i, 1]);
            return null;
        }

        // ---- one item from many pictures

        /// The loose pictures in their order: folder by folder, by file name in each. Empty when there are real items too.
        public List<string> Loose()
        {
            if (Items.Count == 0 || Items.Any(f => f.Loose == null)) return new List<string>();
            return Items.SelectMany(f => f.Loose).GroupBy(p => Path.GetDirectoryName(p)).OrderBy(g => Regex.Replace(g.Key, "[0-9]+", m => m.Value.PadLeft(8, '0')), StringComparer.OrdinalIgnoreCase).SelectMany(g => Item.Sorted(g)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// A picture by the role its file name gives it: "cover", "back" or "spine". Null when none has that name.
        public static string Role(IEnumerable<string> pictures, string role)
        {
            string name = role == "cover" ? "(front|cover|front[ _-]?cover|cover[ _-]?front)" : role == "back" ? "(back|back[ _-]?cover|cover[ _-]?back)" : "(spine|side)";
            return pictures.FirstOrDefault(p => Regex.IsMatch(Path.GetFileNameWithoutExtension(p), "^" + name + "$", RegexOptions.IgnoreCase));
        }

        // These work on several pictures at a time, and can run beside the window's own thread. Tell: hears how many are done, not always in order.
        private const int AtOnce = 4;   // unpacked, each takes about 10 MB
        private static void Several(int count, Action<int> act, Action<int> tell = null)
        {
            int done = 0; Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, i => { act(i); int n = Interlocked.Increment(ref done); tell?.Invoke(n); });
        }
        /// Reads pictures, each in its place. Null for one that cannot be read.
        public static Pic[] Pictures(List<string> files, Action<int> tell = null)
        {
            var read = new Pic[files.Count]; Several(read.Length, i => { try { read[i] = Pic.Later(files[i]); } catch (Exception) { } }, tell); return read;
        }
        /// Cover, back and spine by the names of the files. Without a cover, the first other picture is it. One that turns out to be damaged is taken out of what was read.
        public static Pic[] Sides(List<string> files, Pic[] read)
        {
            Pic Whole(int i) { if (i < 0 || read[i] == null) return null; try { return read[i] = Pic.Load(files[i]); } catch (Exception) { return read[i] = null; } }
            int[] at = new[] { "cover", "back", "spine" }.Select(r => files.IndexOf(Role(files, r))).ToArray(); Pic[] sides = at.Select(Whole).ToArray();
            for (int i = 0; i < files.Count && sides[0] == null; i++) if (!at.Contains(i)) sides[0] = Whole(i);
            return sides;
        }
        /// Unpacks what is about to be shown.
        public static void Unpack(List<Pic> pictures) => Several(pictures.Count, i => _ = pictures[i].Image);
        /// Turns every WebP into PNG that is not saved as it is: all but the pages. One that is damaged is named when the item is saved. Tell: how many are done, and of how many.
        public static void Finish(Item it, Action<int, int> tell = null)
        {
            List<Pic> all = it.Entries.Select(e => e.Art).Concat(new[] { it.Cover, it.Back, it.Spine }).Where(p => p != null && p.Raw).Distinct().ToList();
            Several(all.Count, i => { try { _ = all[i].Bytes; } catch (Exception) { } }, n => tell?.Invoke(n, all.Count));
        }

        /// The ID an item gets that was put together here: the one written for it, else one from its title.
        public static string IdFor(Item it)
        {
            string id = ItemFolders.KeepId(it.Id); if (id.Length == 0) id = ItemFolders.KeepId(it.Title);
            if (id.Length > 48 && it.Id.Length == 0) id = id.Substring(0, 48).Trim('-', '_'); return id.Length == 0 ? "item" : id;
        }

        /// Writes an item that was put together from the pictures beside the import, with everything the game needs, and looks it up among the items that are here already. One picture a step.
        public IEnumerable<int> Join(Item it, Found f)
        {
            if (made == null) made = Path.Combine(Path.GetTempPath(), "CustomItems-" + Guid.NewGuid().ToString("N"));
            string folder = Path.Combine(made, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
            Item copy = it.Twin(); foreach (int n in copy.Saving(folder)) yield return n;
            foreach (string file in Directory.GetFiles(copy.Dir, "*", SearchOption.AllDirectories)) f.Files[file.Substring(copy.Dir.Length + 1).Replace('\\', '/')] = file;
            f.Files.Remove("item.json"); f.Data = Json.Read(File.ReadAllText(Path.Combine(copy.Dir, "item.json"))) as Dictionary<string, object>;
            f.Title = f.Folder = it.Title; f.Type = it.Format.Name; f.Id = IdFor(it); Compare(f, ItemFolders.ById());
        }

        // ---- adding

        /// Is there an item with this id already, and is it the same? Here: the items by their ids.
        private static void Compare(Found f, Dictionary<string, string> here)
        {
            if (!f.Can) return;
            if (!here.TryGetValue(ItemFolders.Bare(f.Id), out f.Have)) return;
            try
            {
                Dictionary<string, object> a = new Dictionary<string, object>(f.Data), b = Json.Read(File.ReadAllText(Path.Combine(f.Have, "item.json")).TrimStart('\uFEFF')) as Dictionary<string, object>;
                a.Remove("id"); b.Remove("id");
                string Sorted(Dictionary<string, object> d) => JsonText.Write(d.OrderBy(k => k.Key, StringComparer.Ordinal).ToDictionary(k => k.Key, k => k.Value));
                // All sizes first: most changes show there already, without reading a picture.
                List<string[]> pairs = f.Files.Where(x => !x.Key.StartsWith("edit/")).Select(x => new[] { Path.Combine(f.Have, x.Key), x.Value }).ToList();
                f.Same = Sorted(a) == Sorted(b) && pairs.All(p => File.Exists(p[0]) && new FileInfo(p[0]).Length == new FileInfo(p[1]).Length) && pairs.All(p => Bytes.Same(p[0], p[1]));
            }
            catch (Exception) { }
            if (f.Same) f.Take = false;
        }

        internal static byte[] WithId(Dictionary<string, object> d, string id)
        {
            var o = new Dictionary<string, object> { ["id"] = id };
            foreach (var kv in d) if (kv.Key != "id") o[kv.Key] = kv.Value;
            return new UTF8Encoding(false).GetBytes(JsonText.Write(o));
        }

        internal static string CleanName(string s)
        {
            s = Regex.Replace(s ?? "", "[\\x00-\\x1f<>:\"/\\\\|?*]", " "); s = Regex.Replace(s, " +", " ").Trim().TrimStart('_', '.').TrimEnd('.', ' ');
            if (s.Length > 60) s = s.Substring(0, 60).Trim();
            return s.Length == 0 || Regex.IsMatch(s, "^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\\.|$)", RegexOptions.IgnoreCase) ? "Items" : s;
        }

        /// The folders of what was added. One that fails does not stop the others.
        public List<string> Add(Known known, out List<string> wrong)
        {
            var done = new List<string>(); wrong = new List<string>();
            foreach (int _ in Steps(known, done, wrong)) { }
            return done;
        }

        /// The same one item at a time, so that a window can stay awake in between. Gives how many it has been through.
        /// With `joined` only that one, made of the loose pictures.
        public IEnumerable<int> Steps(Known known, List<string> done, List<string> wrong, Found joined = null)
        {
            List<Found> all = (joined != null ? new List<Found> { joined } : Items).Where(f => f.Take && f.Can && !(f.Have != null && known == Known.Skip)).ToList(); int count = 0;
            if (all.Count == 0) yield break;
            // More than one: they stay together in a folder with the name of the pack.
            string home = ItemFolders.Root;
            if (all.Count > 1)
            {
                string name = CleanName(Name), free = name;
                for (int n = 2; File.Exists(Path.Combine(ItemFolders.Root, free, "item.json")) || Item.Find(Path.Combine(ItemFolders.Root, free), "cover") != null; n++) free = name + "-" + n;
                home = Path.Combine(ItemFolders.Root, free);
            }
            string[] common = all[0].Under.Split('/'); int same = common.Length;
            foreach (Found f in all) { string[] u = f.Under.Split('/'); int k = 0; while (k < same && k < u.Length && u[k] == common[k]) k++; same = k; }
            Dictionary<string, string> here = ItemFolders.ById();   // read once, what is added goes in below
            foreach (Found f in all)
            {
                string build = Path.Combine(ItemFolders.Root, ".import-" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(build);
                    foreach (var x in f.Files)
                    {
                        string to = Path.Combine(build, x.Key.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(to));
                        byte[] b = File.ReadAllBytes(x.Value);   // a file that keeps its name stays as it is
                        File.WriteAllBytes(to, Pic.IsPicture(x.Value) && !Path.GetExtension(x.Key).Equals(Path.GetExtension(x.Value), StringComparison.OrdinalIgnoreCase) && !Pic.Native(b) ? Converted(x.Value, b) : b);
                    }
                    string id = f.Id, target;
                    if (f.Have != null && known == Known.Replace && Directory.Exists(f.Have)) { id = ItemFolders.IdOf(f.Have); target = f.Have; }
                    else
                    {
                        if (here.ContainsKey(ItemFolders.Bare(id))) id = ItemFolders.FreeId(id, here.Keys);
                        string parent = home;
                        if (all.Count > 1) foreach (string p in f.Under.Split('/').Skip(same)) if (p.Length > 0) parent = Path.Combine(parent, CleanName(p));
                        for (string p = parent; p.Length > ItemFolders.Root.Length; p = Path.GetDirectoryName(p)) if (File.Exists(Path.Combine(p, "item.json"))) parent = Path.GetDirectoryName(p);   // never inside another item
                        Directory.CreateDirectory(parent); target = null;
                        string name = CleanName(f.Folder);
                        for (int n = 1; target == null || Directory.Exists(target); n++) target = Path.Combine(parent, n == 1 ? name : name + "-" + n);
                    }
                    File.WriteAllBytes(Path.Combine(build, "item.json"), WithId(f.Data, id));
                    Item check = Item.Load(build, false); if (check.Problem != null) throw new Exception(check.Problem);
                    if (Directory.Exists(target)) Item.Recycle(target, true);
                    Directory.Move(build, target); done.Add(target); here[ItemFolders.Bare(ItemFolders.IdOf(target))] = target;
                }
                catch (Exception e) { wrong.Add(f.Title + ": " + e.Message); try { if (Directory.Exists(build)) Directory.Delete(build, true); } catch (Exception) { } }
                yield return ++count;
            }
        }

        private static byte[] Converted(string file, byte[] b) { try { return Pic.Plain(b, out _, out _); } catch (Exception) { throw new Exception(Path.GetFileName(file) + " is not a picture this app can read. Save it as PNG or JPG and try again."); } }

        public void Dispose() { foreach (string d in new[] { temp, made }) try { if (d != null && Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception) { } }
    }

    /// Windows' own window for choosing a folder: the one for files, told to take folders.
    internal static class FolderDialog
    {
        [DllImport("ole32.dll")] private static extern int OleInitialize(IntPtr zero);
        [DllImport("ole32.dll")] private static extern void OleUninitialize();
        [DllImport("ole32.dll")] private static extern int CoCreateInstance(ref Guid what, IntPtr outer, uint where, ref Guid face, out IntPtr made);
        [DllImport("shell32.dll")] private static extern int SHCreateItemFromParsingName([MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr bind, ref Guid face, out IntPtr item);

        // The window is called by the place of each function in its table, which does not need Mono's own support for COM.
        private delegate int Pass(IntPtr on, IntPtr value);
        private delegate int Flags(IntPtr on, uint value);
        private delegate int Get(IntPtr on, out IntPtr value);
        private delegate int Name(IntPtr on, uint kind, out IntPtr value);
        private static T Call<T>(IntPtr on, int place) => (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(on), place * IntPtr.Size), typeof(T));
        private const int Open = 3, SetOptions = 9, SetFolder = 12, SetTitle = 17, SetButton = 18, SetLabel = 19, GetResult = 20, GetDisplayName = 5;

        /// Null when it was cancelled.
        public static string Show(IntPtr owner, string title)
        {
            int ole = OleInitialize(IntPtr.Zero);
            IntPtr text = Marshal.StringToHGlobalUni(title), button = Marshal.StringToHGlobalUni("Select Folder"), label = Marshal.StringToHGlobalUni("Folder:");
            IntPtr window = IntPtr.Zero, item = IntPtr.Zero, name = IntPtr.Zero;
            try
            {
                Guid kind = new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7"), face = new Guid("D57C7288-D4AD-4768-BE02-9D969532D960");
                Marshal.ThrowExceptionForHR(CoCreateInstance(ref kind, IntPtr.Zero, 1, ref face, out window));
                Marshal.ThrowExceptionForHR(Call<Flags>(window, SetOptions)(window, 0x20 | 0x40 | 0x800 | 0x8));   // folders, only real ones, that exist, and the game's own current folder stays
                Call<Pass>(window, SetTitle)(window, text);
                Call<Pass>(window, SetButton)(window, button); Call<Pass>(window, SetLabel)(window, label);   // without them Wine writes "Open" and "File name:"
                Start(window);
                int done = Call<Pass>(window, Open)(window, owner);
                if (done == unchecked((int)0x800704C7)) return null;
                Marshal.ThrowExceptionForHR(done);
                Marshal.ThrowExceptionForHR(Call<Get>(window, GetResult)(window, out item));
                Marshal.ThrowExceptionForHR(Call<Name>(item, GetDisplayName)(item, 0x80058000, out name));
                string path = Marshal.PtrToStringUni(name); Keep(Path.GetDirectoryName(path) ?? path); return path;
            }
            finally
            {
                if (name != IntPtr.Zero) Marshal.FreeCoTaskMem(name); if (item != IntPtr.Zero) Marshal.Release(item); if (window != IntPtr.Zero) Marshal.Release(window);
                Marshal.FreeHGlobal(text); Marshal.FreeHGlobal(button); Marshal.FreeHGlobal(label); if (ole >= 0) OleUninitialize();
            }
        }

        /// Opens where a folder was chosen last, or in the nearest folder around it that is still there.
        private static void Start(IntPtr window)
        {
            Guid face = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
            for (string at = Last(); !string.IsNullOrEmpty(at); at = Path.GetDirectoryName(at))
            {
                if (!Directory.Exists(at) || SHCreateItemFromParsingName(at, IntPtr.Zero, ref face, out IntPtr item) < 0) continue;
                Call<Pass>(window, SetFolder)(window, item); Marshal.Release(item); return;
            }
        }

        // Wine does not remember the place by itself, so it is kept with the other settings.
        private static string Kept { get { string config = Path.GetFullPath(Path.Combine(ItemFolders.Root, "..", "..", "..", "config")); return Path.Combine(Directory.Exists(config) ? config : Path.GetFullPath(Path.Combine(ItemFolders.Root, "..")), "CustomItems.LastFolder.json"); } }
        private static string Last() { try { return File.Exists(Kept) && Json.Read(File.ReadAllText(Kept)) is Dictionary<string, object> d && d.TryGetValue("folder", out object v) && v is string s && Path.IsPathRooted(s) ? s : null; } catch (Exception) { return null; } }
        private static void Keep(string folder) { try { File.WriteAllText(Kept, JsonText.Write(new Dictionary<string, object> { ["folder"] = folder })); } catch (Exception) { } }
    }
}
