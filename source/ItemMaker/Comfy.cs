using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace ItemMaker
{
    /// A look that every picture gets: words, and if wanted a LoRA.
    public class ComfyStyle
    {
        public string Name = "", Words = "", Lora = ""; public double Strength = .8;
        public ComfyStyle Copy() => (ComfyStyle)MemberwiseClone();
        public static readonly ComfyStyle[] Ready =
        {
            new ComfyStyle { Name = "Clean anime", Words = "anime coloring, clean lineart, cel shading, vibrant colors" },
            new ComfyStyle { Name = "Soft pastel", Words = "pastel colors, soft lighting, thin lineart, watercolor, gentle atmosphere" },
            new ComfyStyle { Name = "90s anime", Words = "1990s anime style, retro artstyle, muted colors, hand-drawn cel" },
            new ComfyStyle { Name = "Manga ink", Words = "monochrome, greyscale, manga style, ink lineart, screentones" },
            new ComfyStyle { Name = "Chibi mascot", Words = "chibi, mascot style, thick outlines, flat colors, cute" },
            new ComfyStyle { Name = "Painted", Words = "painterly, light novel illustration, detailed shading, rich colors, dramatic lighting" },
        };
    }

    /// What is remembered about making pictures. Shared by the desktop program and the app in the game.
    public class ComfySettings
    {
        public string Url = "", Model = "", Workflow = "";
        public string Always = Good, Never = Poor;
        public int Count = 2;
        public int? Steps; public double? Cfg;
        public const string Good = "masterpiece, best quality, safe", Poor = "worst quality, low quality, blurry, jpeg artifacts, bad anatomy, bad hands, nsfw, text, watermark, signature, logo";
        private string file;
        public string Style = "";                      // the name of the chosen one, empty for none
        public readonly List<ComfyStyle> Styles = new List<ComfyStyle>();   // the person's own
        public IEnumerable<ComfyStyle> AllStyles => Styles.Concat(ComfyStyle.Ready);
        public ComfyStyle Look => AllStyles.FirstOrDefault(s => s.Name == Style);
        public bool Own(ComfyStyle s) => Styles.Contains(s);

        /// Keeps a new style, or a changed one in place of the old, and chooses it.
        public void Keep(ComfyStyle s, ComfyStyle old)
        {
            s.Name = s.Name.Trim(); s.Words = s.Words.Trim();
            if (s.Name.Length == 0) throw new Exception("Give the style a name.");
            if (s.Words.Length == 0 && s.Lora.Length == 0) throw new Exception("Write what the style looks like, or choose a LoRA.");
            if (AllStyles.Any(x => x != old && string.Equals(x.Name, s.Name, StringComparison.OrdinalIgnoreCase))) throw new Exception("There is already a style with that name.");
            int at = Styles.IndexOf(old);
            if (at >= 0) Styles[at] = s; else Styles.Add(s);
            Style = s.Name; Save();
        }
        public void Drop(ComfyStyle s) { Styles.Remove(s); Style = ""; Save(); }

        /// BepInEx/config, so that a new version of the mod does not overwrite it.
        public static ComfySettings Load(string itemsDir)
        {
            string config = Path.GetFullPath(Path.Combine(itemsDir, "..", "..", "..", "config"));
            var s = new ComfySettings { file = Path.Combine(Directory.Exists(config) ? config : Path.GetFullPath(Path.Combine(itemsDir, "..")), "CustomItems.ComfyUI.json") };
            try
            {
                if (!File.Exists(s.file) || !(Json.Read(File.ReadAllText(s.file)) is IDictionary<string, object> j)) return s;
                string T(string k, string d) => j.TryGetValue(k, out object v) && v is string t ? t : d;
                double? N(string k) => j.TryGetValue(k, out object v) && v != null && !(v is string) ? (double?)Convert.ToDouble(v, CultureInfo.InvariantCulture) : null;
                s.Url = T("url", ""); s.Model = T("model", ""); s.Workflow = T("workflow", ""); s.Always = T("always", Good); s.Never = T("never", Poor);
                s.Count = Math.Max(1, Math.Min(8, (int)(N("count") ?? 2))); s.Steps = (int?)N("steps"); s.Cfg = N("cfg"); s.Style = T("style", "");
                foreach (object o in Json.List(Json.At(j, "styles")))
                    if (Json.At(o, "name") is string n && n.Length > 0)
                        s.Styles.Add(new ComfyStyle { Name = n, Words = Json.At(o, "words") as string ?? "", Lora = Json.At(o, "lora") as string ?? "", Strength = Json.Number(Json.At(o, "strength")) ? Convert.ToDouble(Json.At(o, "strength"), CultureInfo.InvariantCulture) : .8 });
            }
            catch (Exception) { }   // a broken file is written anew
            return s;
        }

        public void Save()
        {
            var j = new Dictionary<string, object> { { "url", Url }, { "model", Model }, { "workflow", Workflow }, { "always", Always }, { "never", Never }, { "count", Count }, { "steps", Steps }, { "cfg", Cfg }, { "style", Style },
                { "styles", Styles.Select(s => (object)new Dictionary<string, object> { { "name", s.Name }, { "words", s.Words }, { "lora", s.Lora }, { "strength", s.Strength } }).ToList() } };
            try { File.WriteAllText(file, Json.Write(j)); } catch (Exception) { }
        }
    }

    internal static class Json
    {
        public static object Read(string s) => new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 2000 }.DeserializeObject(s);
        public static IDictionary<string, object> Map(object o) => o as IDictionary<string, object>;
        public static object At(object o, params string[] path) { foreach (string p in path) { if (!(o is IDictionary<string, object> m) || !m.TryGetValue(p, out o)) return null; } return o; }
        public static List<object> List(object o) => o is IEnumerable e && !(o is string) && !(o is IDictionary) ? e.Cast<object>().ToList() : new List<object>();
        public static bool Number(object o) => o is int || o is long || o is double || o is decimal || o is float || o is ulong;

        public static string Write(object o)
        {
            var b = new StringBuilder(); Put(b, o); return b.ToString();
        }
        private static void Put(StringBuilder b, object o)
        {
            switch (o)
            {
                case null: b.Append("null"); break;
                case bool t: b.Append(t ? "true" : "false"); break;
                case string s:
                    b.Append('"');
                    foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c);
                    b.Append('"'); break;
                case IDictionary<string, object> m:
                    b.Append('{'); bool first = true;
                    foreach (var p in m) { if (!first) b.Append(','); first = false; Put(b, p.Key); b.Append(':'); Put(b, p.Value); }
                    b.Append('}'); break;
                case IEnumerable l:
                    b.Append('['); bool one = true;
                    foreach (object x in l) { if (!one) b.Append(','); one = false; Put(b, x); }
                    b.Append(']'); break;
                default: b.Append(Convert.ToString(o, CultureInfo.InvariantCulture)); break;
            }
        }
    }

    /// A model that can draw, with the settings that suit it.
    public class ComfyModel
    {
        public string File, Kind;          // Kind: sdxl, sd15, anima, or own for a workflow file
        public string Label => Kind == "own" ? "My own workflow: " + Path.GetFileNameWithoutExtension(File) : Path.GetFileNameWithoutExtension(File.Replace('/', '\\')).Replace('_', ' ');
        public bool Quick => new[] { "turbo", "lightning", "hyper", "lcm", "dmd", "4step", "8step" }.Any(File.ToLowerInvariant().Contains);
        public int Steps => Kind == "anima" ? (Quick ? 10 : 30) : Quick ? 8 : 28;
        public double Cfg => Kind == "anima" ? (Quick ? 1 : 4.5) : Quick ? 1.8 : Kind == "sd15" ? 7 : 5.5;
        public string Sampler => Kind == "anima" ? (Quick ? "euler" : "er_sde") : Quick ? "dpmpp_sde" : Kind == "sd15" ? "dpmpp_2m" : "euler_ancestral";
        public string Scheduler => Kind == "anima" ? "simple" : Quick || Kind == "sd15" ? "karras" : "normal";
        public double Area => Kind == "sd15" ? 600.0 * 600 : 1024.0 * 1024;

        /// A size of the wanted shape that the model draws well.
        public void Size(double aspect, out int w, out int h)
        {
            aspect = Math.Max(.4, Math.Min(2.5, aspect));
            double all = Area;
            w = Math.Max(256, (int)Math.Round(Math.Sqrt(all * aspect) / 64) * 64); h = Math.Max(256, (int)Math.Round(Math.Sqrt(all / aspect) / 64) * 64);
        }
    }

    /// What a picture is for: its shape, and what has to be said to the model about it.
    public class PictureUse
    {
        public string Key, Name, Side = "", Tip = ""; public int W, H; public double Aspect; public bool Cut; public string Extra = "";
        /// The size of the finished picture: what the game shows, or as large as the model draws in exactly this shape.
        public void Final(ComfyModel m, out int w, out int h)
        {
            if (W > 0) { w = W; h = H; return; }
            m.Size(Aspect, out w, out h); Fit(ref w, ref h);
        }
        public string SizeText(int w, int h) => Cut ? "Made for a " + Name + "." : "The finished picture is " + w + " x " + h + ", the exact shape of the " + Name + ".";
        private double Real => Side == "spine" ? Narrow : Aspect;
        public double Narrow;                          // the true shape of a spine
        private void Fit(ref int w, ref int h) { if ((double)w / h > Real) w = Math.Max(16, (int)Math.Round(h * Real)); else h = Math.Max(16, (int)Math.Round(w / Real)); }

        /// A drawn picture cut to exactly the shape and size it is for, around its middle. The whole picture is kept with it, so another part can be chosen.
        public Pic Crop(Pic whole)
        {
            if (Cut || W == 0 && Math.Abs((double)whole.Image.PixelWidth / whole.Image.PixelHeight - Real) < .002) return whole;
            return new Artwork { Base = whole, Aspect = Real, Tall = H }.Render();
        }
        /// So much is cut off that the person should see which part stays.
        public bool Narrower(Pic whole) { double a = (double)whole.Image.PixelWidth / whole.Image.PixelHeight; return !Cut && Math.Max(a / Real, Real / a) > 1.12; }

        private const string Whole = "full body, centered, simple background, grey background";

        public static PictureUse Cover(Item it)
        {
            Format f = it.Format;
            if (f.Id == Sets.Gacha) return new PictureUse { Key = "gacha-banner", W = 1024, H = 352, Name = "banner", Aspect = 1024 / 352.0 };
            if (f.Id == Sets.Cards) return new PictureUse { Key = "cards-pack", W = 832, H = 1324, Name = "pack picture", Aspect = 832 / 1324.0 };
            if (f.Id == CustomItems.Shared.Charm.Id) return new PictureUse { Key = "keychain", Name = "keychain", Aspect = .8, Cut = true, Extra = Whole };
            if (f.Id == "cutout") return new PictureUse { Key = "cutout", Name = "cutout", Aspect = .5, Cut = true, Extra = Whole + ", standing" };
            if (f.Id == "floor_sticker") return new PictureUse { Key = "floor_sticker", Name = "floor sticker", Aspect = 1, Cut = true, Extra = Whole };
            if (f.IsSurface) return new PictureUse { Key = f.Id, Name = f.Decor.Surface == "floor" ? "floor texture" : "wallpaper", Aspect = 1, Extra = f.Decor.Surface == "floor" ? "no humans, seamless texture, floor tiles, flat, from above, repeating pattern" : "no humans, seamless wallpaper pattern, flat, repeating pattern" };
            return new PictureUse { Key = f.Id + "-cover", W = f.Id == "dakimakura" ? 1000 : 0, H = f.Id == "dakimakura" ? 2400 : 0, Name = f.Decor != null ? f.Word : f.Word + " cover", Aspect = f.Id == "dakimakura" ? 1000 / 2400.0 : f.W / f.H };
        }
        public static PictureUse Pages(Item it) => it.Format.Pages == "Screenshots" ? new PictureUse { Key = it.Format.Id + "-screens", Name = "screenshots", Aspect = 1.5 } : new PictureUse { Key = it.Format.Id + "-pages", Name = "pages", Aspect = it.Format.W / it.Format.H };
        public static PictureUse Back(Item it) => new PictureUse { Key = it.Format.Id + "-back", Name = it.Format.Word + " back", Aspect = it.Format.W / it.Format.H };
        /// No model can draw anything as narrow as a spine, so a wider picture is drawn and a part of it is used.
        public static PictureUse Spine(Item it) => new PictureUse { Key = it.Format.Id + "-spine", Narrow = it.Format.D / it.Format.H, Name = it.Format.Word + " spine", Aspect = 1 / 3.0, Tip = "A spine is very narrow. A wider picture is drawn, and you choose which part of it shows." };
        /// All sides of an item that can have a picture.
        public static List<PictureUse> Sides(Item it)
        {
            var all = new List<PictureUse> { Cover(it) }; all[0].Side = "cover";
            if (it.Format.IsSet) return all;
            if (it.Format.Spine) { PictureUse s = Spine(it); s.Side = "spine"; all.Add(s); }
            if (it.Format.Back) { PictureUse b = Back(it); b.Side = "back"; all.Add(b); }
            return all;
        }
        public string SideName => Side == "cover" ? "Front cover" : Side == "spine" ? "Spine" : "Back";
        /// For the picture editor: something to lay on the picture, or the picture behind everything.
        public static PictureUse Sticker => new PictureUse { Key = "added", Name = "added picture", Aspect = .8, Cut = true, Extra = Whole };
        public static PictureUse Under(ArtSession s) => Sides(s.Item).FirstOrDefault(u => u.Side == s.Side.Id) ?? new PictureUse { Key = s.Item.Format.Id + "-inside", Name = "background", Aspect = Math.Max(1 / 3.0, Math.Min(3, s.Art.Aspect)) };
        public static PictureUse Entry(Item it)
        {
            if (it.Format.Id == Sets.Cards) return new PictureUse { Key = it.Finished ? "cards-full" : "cards-art", W = it.Finished ? 756 : 0, H = it.Finished ? 1056 : 0, Name = "cards", Aspect = it.Finished ? 756 / 1056.0 : .98 };
            if (it.Kind == "badge") return new PictureUse { Key = "badges", Name = "badges", Aspect = 1, Extra = "centered, close-up" };
            return new PictureUse { Key = "prizes", Name = "prizes", Aspect = .8, Cut = true, Extra = Whole };
        }
    }

    /// A model file that the program can fetch for people who have none.
    public class Starter
    {
        public string Folder, Name, Url, Sha; public long Size;
        private const string Hub = "https://huggingface.co/";
        public static readonly Starter[] Anime =
        {
            new Starter { Folder = "diffusion_models", Name = "anima-turbo-v1.2.safetensors", Size = 4182230656, Sha = "61399914175858db09b03f329a93193277a8e682077695b5ee006c12fb22be21", Url = Hub + "circlestone-labs/Anima/resolve/main/split_files/diffusion_models/anima-turbo-v1.2.safetensors" },
            new Starter { Folder = "text_encoders", Name = "qwen_3_06b_base.safetensors", Size = 1192135096, Sha = "cd2a512003e2f9f3cd3c32a9c3573f820bb28c940f73c57b1ddaa983d9223eba", Url = Hub + "circlestone-labs/Anima/resolve/main/split_files/text_encoders/qwen_3_06b_base.safetensors" },
            new Starter { Folder = "vae", Name = "qwen_image_vae.safetensors", Size = 253806246, Sha = "a70580f0213e67967ee9c95f05bb400e8fb08307e017a924bf3441223e023d1f", Url = Hub + "circlestone-labs/Anima/resolve/main/split_files/vae/qwen_image_vae.safetensors" },
        };
        public static readonly Starter[] Cutter =
        {
            new Starter { Folder = "background_removal", Name = "birefnet.safetensors", Size = 444473596, Sha = "9ab37426bf4de0567af6b5d21b16151357149139362e6e8992021b8ce356a154", Url = Hub + "Comfy-Org/BiRefNet/resolve/main/background_removal/birefnet.safetensors" },
        };
        public const string AnimePage = Hub + "circlestone-labs/Anima", CutterPage = Hub + "Comfy-Org/BiRefNet";
        public static string Gb(long size) => (size / 1e9).ToString(size < 1e9 ? "0.00" : "0.0", CultureInfo.InvariantCulture) + " GB";

        /// Fetches the file into ComfyUI's folder. Goes on where an earlier try stopped, and only keeps a file that is exactly the published one.
        public void Fetch(string folder, Action<long> done, Func<bool> stop)
        {
            Directory.CreateDirectory(folder);
            string to = Path.Combine(folder, Name), part = to + ".part";
            if (File.Exists(to)) return;
            long have = File.Exists(part) ? new FileInfo(part).Length : 0;
            if (have > Size) { File.Delete(part); have = 0; }
            long free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))).AvailableFreeSpace;
            if (free < Size - have + 500000000L) throw new Exception("There is not enough room on the drive with ComfyUI. " + Name + " needs " + Gb(Size) + ".");
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
            for (int tries = 0; have < Size; tries++)
            {
                try
                {
                    var r = (HttpWebRequest)WebRequest.Create(Url);
                    r.UserAgent = "CustomItemMaker"; r.Timeout = 30000; r.ReadWriteTimeout = 30000;
                    if (have > 0) r.AddRange(have);
                    using (var a = (HttpWebResponse)r.GetResponse())
                    using (Stream s = a.GetResponseStream())
                    using (var f = new FileStream(part, a.StatusCode == HttpStatusCode.PartialContent ? FileMode.Append : FileMode.Create))
                    {
                        if (a.StatusCode != HttpStatusCode.PartialContent) have = 0;
                        var b = new byte[1 << 18]; int n;
                        while ((n = s.Read(b, 0, b.Length)) > 0) { f.Write(b, 0, n); have += n; tries = 0; done(have); if (stop()) throw new OperationCanceledException(); }
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e) when (e is WebException || e is IOException) { if (tries >= 4) throw new Exception("The download of " + Name + " stopped: " + e.Message + " Press the button again to go on from here."); Thread.Sleep(1500); }
            }
            string sha;
            using (var f = File.OpenRead(part)) using (var h = SHA256.Create()) sha = string.Concat(h.ComputeHash(f).Select(x => x.ToString("x2")));
            if (sha != Sha) { File.Delete(part); throw new Exception(Name + " did not arrive in one piece and was thrown away. Try again."); }
            File.Move(part, to);
        }
    }

    /// Talks to a ComfyUI that is running, on this computer or another one.
    public class Comfy
    {
        public static readonly string[] Usual = { "http://127.0.0.1:8188", "http://127.0.0.1:8000" };   // ComfyUI, and ComfyUI Desktop
        public string Url { get; private set; }
        public List<ComfyModel> Models = new List<ComfyModel>();
        public List<string> Loras = new List<string>();
        public bool HasCutNode, Local; public string CutModel;
        private string encoder, vae;
        private IDictionary<string, object> folders;
        private readonly string client = Guid.NewGuid().ToString("N");

        public bool CanCut => HasCutNode && CutModel != null;

        /// Finds ComfyUI. Throws with a message for people when it is not there.
        public static Comfy Connect(string wanted, string workflow)
        {
            string w = (wanted ?? "").Trim().TrimEnd('/');
            if (w.Length > 0 && !w.Contains("://")) w = "http://" + w;
            foreach (string url in w.Length > 0 ? new[] { w } : Usual)
            {
                var c = new Comfy { Url = url };
                try { if (!(Json.At(c.Get("/system_stats", 4000), "system") is IDictionary<string, object>)) continue; }
                catch (Exception) { continue; }
                c.Refresh(workflow);
                return c;
            }
            throw new Exception(w.Length > 0 ? "ComfyUI does not answer at " + w + "." : "ComfyUI is not running.");
        }

        public void Refresh(string workflow)
        {
            Local = new Uri(Url).IsLoopback;
            try { folders = Json.Map(Get("/internal/folder_paths")); } catch (Exception) { folders = null; }
            Models.Clear();
            Loras = Files("loras");
            var sizes = new Dictionary<string, double>();
            try { foreach (object o in Json.List(Get("/experiment/models/checkpoints"))) if (Json.At(o, "name") is string n && Json.Number(Json.At(o, "size"))) sizes[n] = Convert.ToDouble(Json.At(o, "size")); } catch (Exception) { }
            foreach (string f in Files("checkpoints")) if (KindOf(f, sizes.TryGetValue(f, out double z) ? z : 0) is string k) Models.Add(new ComfyModel { File = f, Kind = k });
            encoder = Files("text_encoders").FirstOrDefault(f => Has(f, "qwen_3_06b")); vae = Files("vae").FirstOrDefault(f => Has(f, "qwen_image_vae"));
            if (encoder != null && vae != null) Models.InsertRange(0, Files("diffusion_models").Where(f => Has(f, "anima") && !Has(f, "animate")).OrderByDescending(f => Has(f, "turbo")).Select(f => new ComfyModel { File = f, Kind = "anima" }));
            if (!string.IsNullOrEmpty(workflow) && File.Exists(workflow)) Models.Add(new ComfyModel { File = workflow, Kind = "own" });
            try { HasCutNode = Json.At(Get("/object_info/RemoveBackground"), "RemoveBackground") != null; } catch (Exception) { HasCutNode = false; }
            List<string> cut = Files("background_removal");
            CutModel = cut.FirstOrDefault(f => Path.GetFileName(f) == "birefnet.safetensors") ?? cut.FirstOrDefault(f => Has(f, "birefnet")) ?? cut.FirstOrDefault(f => !Has(f, "ben3") && !Has(f, "rmbg"));
        }

        private static bool Has(string name, string part) => name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        private List<string> Files(string folder) { try { return Json.List(Get("/models/" + folder)).OfType<string>().ToList(); } catch (Exception) { return new List<string>(); } }

        /// Which family a checkpoint is of, null when it does not draw pictures. Its own list of parts says it best, its name and size have to do on another computer.
        private string KindOf(string file, double size)
        {
            if (Local && file.EndsWith(".safetensors", StringComparison.OrdinalIgnoreCase))
                foreach (string dir in Paths("checkpoints"))
                    try
                    {
                        string p = Path.Combine(dir, file);
                        if (!File.Exists(p)) continue;
                        using (var f = File.OpenRead(p))
                        {
                            var b = new byte[8]; f.Read(b, 0, 8); long n = BitConverter.ToInt64(b, 0);
                            if (n <= 0 || n > 40000000) break;
                            b = new byte[n]; for (int at = 0; at < n; ) { int got = f.Read(b, at, (int)n - at); if (got <= 0) break; at += got; }
                            string head = Encoding.UTF8.GetString(b);
                            return head.Contains("conditioner.embedders.1.") ? "sdxl" : head.Contains("cond_stage_model.transformer") ? "sd15" : null;
                        }
                    }
                    catch (Exception) { }
            if (new[] { "ace_", "music", "audio", "ltx", "video", "svd", "wan2", "flux", "sd3", "refiner", "inpaint", "hunyuan" }.Any(x => Has(file, x))) return null;
            if (new[] { "xl", "illustrious", "noob", "pony", "animagine" }.Any(x => Has(file, x))) return "sdxl";
            return Has(file, "sd15") || Has(file, "sd1.5") || size > 0 && size < 6e9 ? "sd15" : "sdxl";
        }

        private IEnumerable<string> Paths(string folder) => folders != null && folders.TryGetValue(folder, out object o) ? Json.List(o).OfType<string>() : new string[0];

        /// Where ComfyUI keeps files of a kind, null if that is not on this computer.
        public string FolderFor(string folder)
        {
            if (!Local) return null;
            List<string> all = Paths(folder).Where(p => { try { return Path.IsPathRooted(p) && Directory.Exists(Path.GetPathRoot(p)) && !Has(p, "\\output\\"); } catch (Exception) { return false; } }).ToList();
            return all.FirstOrDefault(p => Directory.Exists(p) && Path.GetFileName(p) == folder) ?? all.FirstOrDefault(Directory.Exists) ?? all.FirstOrDefault();
        }
        /// The files of a set that are not there yet.
        public List<Starter> Missing(Starter[] set) => set.Where(s => !Files(s.Folder).Any(f => Path.GetFileName(f.Replace('/', '\\')) == s.Name)).ToList();

        // ---- pictures

        /// Draws one picture and returns it as a PNG.
        public byte[] Draw(ComfyModel m, PictureUse use, string text, ComfySettings set, bool cut, Action<string> say, Func<bool> stop)
        {
            m.Size(use.Aspect, out int w, out int h);
            string Join(params string[] all) => string.Join(", ", all.Select(x => (x ?? "").Trim().Trim(',').Trim()).Where(x => x.Length > 0));
            string yes = Join(set.Always, text, set.Look?.Words, cut ? use.Extra : use.Cut ? "" : use.Extra), no = set.Never;
            long seed = Math.Abs(BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 0)) % 1000000000000L;
            if (m.Kind == "own")
            {
                byte[] raw = Run(Own(File.ReadAllText(m.File), yes, no, w, h, seed), say, stop);
                return cut ? Cut(raw, say, stop) : raw;
            }
            var g = new Dictionary<string, object>();
            object model, clip, decoder;
            if (m.Kind == "anima")
            {
                g["1"] = Node("UNETLoader", "unet_name", m.File, "weight_dtype", "default"); g["2"] = Node("CLIPLoader", "clip_name", encoder, "type", "stable_diffusion", "device", "default"); g["3"] = Node("VAELoader", "vae_name", vae);
                model = To("1", 0); clip = To("2", 0); decoder = To("3", 0);
            }
            else { g["1"] = Node("CheckpointLoaderSimple", "ckpt_name", m.File); model = To("1", 0); clip = To("1", 1); decoder = To("1", 2); }
            if (set.Look is ComfyStyle style && style.Lora.Length > 0)
            {
                if (!Loras.Contains(style.Lora)) throw new Exception("ComfyUI does not have the LoRA of the style \u201C" + style.Name + "\u201D: " + style.Lora + ".");
                g["9"] = Node("LoraLoader", "model", model, "clip", clip, "lora_name", style.Lora, "strength_model", style.Strength, "strength_clip", style.Strength);
                model = To("9", 0); clip = To("9", 1);
            }
            g["4"] = Node("CLIPTextEncode", "text", yes, "clip", clip); g["5"] = Node("CLIPTextEncode", "text", no, "clip", clip);
            g["6"] = Node("EmptyLatentImage", "width", w, "height", h, "batch_size", 1);
            g["7"] = Node("KSampler", "model", model, "positive", To("4", 0), "negative", To("5", 0), "latent_image", To("6", 0), "seed", seed, "steps", set.Steps ?? m.Steps, "cfg", set.Cfg ?? m.Cfg, "sampler_name", m.Sampler, "scheduler", m.Scheduler, "denoise", 1);
            g["8"] = Node("VAEDecode", "samples", To("7", 0), "vae", decoder);
            Finish(g, To("8", 0), cut);
            return Run(g, say, stop);
        }

        /// Takes the background out of a picture.
        public byte[] Cut(byte[] picture, Action<string> say, Func<bool> stop)
        {
            string name = "item_maker_" + Guid.NewGuid().ToString("N") + ".png", line = "----" + client;
            var body = new MemoryStream();
            void Put(string s) { byte[] b = Encoding.UTF8.GetBytes(s); body.Write(b, 0, b.Length); }
            Put("--" + line + "\r\nContent-Disposition: form-data; name=\"type\"\r\n\r\ntemp\r\n--" + line + "\r\nContent-Disposition: form-data; name=\"image\"; filename=\"" + name + "\"\r\nContent-Type: image/png\r\n\r\n");
            body.Write(picture, 0, picture.Length); Put("\r\n--" + line + "--\r\n");
            string at = Json.At(Json.Read(Encoding.UTF8.GetString(Send("/upload/image", body.ToArray(), "multipart/form-data; boundary=" + line, 60000))), "name") as string ?? name;
            var g = new Dictionary<string, object> { { "1", Node("LoadImage", "image", at + " [temp]") } };
            Finish(g, To("1", 0), true);
            return Run(g, say, stop);
        }

        private void Finish(Dictionary<string, object> g, object image, bool cut)
        {
            if (cut)
            {
                g["20"] = Node("LoadBackgroundRemovalModel", "bg_removal_name", CutModel);
                g["21"] = Node("RemoveBackground", "bg_removal_model", To("20", 0), "image", image);
                g["22"] = Node("InvertMask", "mask", To("21", 0));
                g["23"] = Node("JoinImageWithAlpha", "image", image, "alpha", To("22", 0));
                image = To("23", 0);
            }
            g["30"] = Node("PreviewImage", "images", image);   // a preview does not fill up ComfyUI's output folder
        }

        private static object[] To(string node, int slot) => new object[] { node, slot };
        private static Dictionary<string, object> Node(string type, params object[] inputs)
        {
            var i = new Dictionary<string, object>();
            for (int n = 0; n < inputs.Length; n += 2) i[(string)inputs[n]] = inputs[n + 1];
            return new Dictionary<string, object> { { "class_type", type }, { "inputs", i } };
        }

        /// Someone's own workflow, saved with "Export (API)". Fills in %prompt% and the like where they are written, otherwise the places that every workflow has.
        internal static IDictionary<string, object> Own(string json, string yes, string no, int w, int h, long seed)
        {
            IDictionary<string, object> g;
            try { g = Json.Map(Json.Read(json)); } catch (Exception) { g = null; }
            if (g == null) throw new Exception("That workflow file cannot be read.");
            if (g.ContainsKey("nodes")) throw new Exception("That workflow was saved the normal way. In ComfyUI, choose Export (API) and use that file.");
            bool written = json.Contains("%prompt%"), told = false;
            var texts = new Dictionary<string, string>();   // node -> what goes into it
            void Follow(object link, string text, int deep)
            {
                List<object> l = Json.List(link);
                if (l.Count != 2 || deep > 8 || !g.TryGetValue(Convert.ToString(l[0]), out object n) || !(Json.At(n, "inputs") is IDictionary<string, object> i)) return;
                foreach (string k in new[] { "text", "prompt", "text_g", "text_l", "clip_l", "t5xxl" }) if (i.TryGetValue(k, out object v) && v is string) { texts[Convert.ToString(l[0])] = text; return; }
                foreach (object v in i.Values.ToList()) Follow(v, text, deep + 1);
            }
            if (!written)
                foreach (object n in g.Values)
                    if (Json.At(n, "inputs") is IDictionary<string, object> i)
                    {
                        if (i.TryGetValue("negative", out object b)) Follow(b, no, 0);
                        if (i.TryGetValue("positive", out object a)) Follow(a, yes, 0);   // last, for workflows with one text for both
                        if (i.TryGetValue("conditioning", out object c) && Has(Convert.ToString(Json.At(n, "class_type")), "guider")) Follow(c, yes, 0);
                    }
            foreach (var p in g)
            {
                if (!(Json.At(p.Value, "inputs") is IDictionary<string, object> i)) continue;
                string type = Convert.ToString(Json.At(p.Value, "class_type"));
                foreach (string k in i.Keys.ToList())
                {
                    object v = i[k];
                    if (v is string s)
                    {
                        if (s == "%width%") i[k] = w; else if (s == "%height%") i[k] = h; else if (s == "%seed%") i[k] = seed;
                        else if (s.Contains("%prompt%") || s.Contains("%negative%")) { i[k] = s.Replace("%prompt%", yes).Replace("%negative%", no); told |= s.Contains("%prompt%"); }
                        else if (texts.TryGetValue(p.Key, out string t) && new[] { "text", "prompt", "text_g", "text_l", "clip_l", "t5xxl" }.Contains(k)) { i[k] = t; told |= t == yes; }
                    }
                    else if (!Json.Number(v)) continue;
                    else if (k == "seed" || k == "noise_seed") i[k] = seed;
                    else if (Has(type, "Empty") && Has(type, "Latent") && (k == "width" || k == "height")) i[k] = k == "width" ? w : h;
                }
            }
            if (!told) throw new Exception("The place for the description was not found in that workflow. Write %prompt% where it belongs, and export it again.");
            return g;
        }

        private byte[] Run(IDictionary<string, object> graph, Action<string> say, Func<bool> stop)
        {
            object sent;
            try { sent = Json.Read(Encoding.UTF8.GetString(Send("/prompt", Encoding.UTF8.GetBytes(Json.Write(new Dictionary<string, object> { { "prompt", graph }, { "client_id", client } })), "application/json", 30000))); }
            catch (WebException e) when (e.Response != null) { throw new Exception("ComfyUI refused the job: " + Refusal(e)); }
            string id = Json.At(sent, "prompt_id") as string ?? throw new Exception("ComfyUI did not take the job.");
            DateTime start = DateTime.Now; int lost = 0;
            while (true)
            {
                if (stop()) { Stop(id); throw new OperationCanceledException(); }
                object done = null; bool mine = true;
                try
                {
                    done = Json.At(Get("/history/" + id), id);
                    if (done == null) mine = Json.List(Json.At(Get("/queue"), "queue_running")).Any(q => Json.List(q).Contains(id));
                    lost = 0;
                }
                catch (WebException) { if (++lost > 8) throw new Exception("ComfyUI stopped answering. Look at its window for the reason."); }
                if (done != null)
                {
                    if (Json.At(done, "status", "status_str") as string == "error") throw new Exception(Failure(done));
                    var all = new List<object>();
                    foreach (var o in (Json.At(done, "outputs") as IDictionary<string, object> ?? new Dictionary<string, object>()).Values) all.AddRange(Json.List(Json.At(o, "images")));
                    // a saved picture is the result of a workflow, a preview may be a step on the way
                    object pic = all.LastOrDefault(x => Json.At(x, "type") as string == "output") ?? all.LastOrDefault() ?? throw new Exception("The workflow finished without a picture.");
                    string Q(string k) => k + "=" + Uri.EscapeDataString(Json.At(pic, k) as string ?? "");
                    return Fetch("/view?" + Q("filename") + "&" + Q("subfolder") + "&" + Q("type"), 60000);
                }
                int s = (int)(DateTime.Now - start).TotalSeconds;
                say((mine ? "Drawing" : "Waiting for ComfyUI") + (s > 1 ? ", " + s + " s" : ""));
                Thread.Sleep(400);
            }
        }

        private void Stop(string id)
        {
            void Post(string path, object o) { try { Send(path, Encoding.UTF8.GetBytes(Json.Write(o)), "application/json", 5000); } catch (Exception) { } }
            Post("/queue", new Dictionary<string, object> { { "delete", new[] { id } } });
            try { if (!Json.List(Json.At(Get("/queue"), "queue_running")).Any(q => Json.List(q).Contains(id))) return; } catch (Exception) { return; }
            Post("/interrupt", new Dictionary<string, object> { { "prompt_id", id } });   // only when it is ours that runs
        }

        private static string Refusal(WebException e)
        {
            try
            {
                using (var r = new StreamReader(e.Response.GetResponseStream()))
                {
                    object j = Json.Read(r.ReadToEnd());
                    foreach (object n in (Json.At(j, "node_errors") as IDictionary<string, object> ?? new Dictionary<string, object>()).Values)
                        foreach (object x in Json.List(Json.At(n, "errors"))) return Json.At(n, "class_type") + ": " + Json.At(x, "message") + ". " + Json.At(x, "details");
                    return Json.At(j, "error", "message") as string ?? Json.At(j, "error") as string ?? e.Message;
                }
            }
            catch (Exception) { return e.Message; }
        }

        private static string Failure(object done)
        {
            foreach (object m in Json.List(Json.At(done, "status", "messages")))
            {
                List<object> l = Json.List(m);
                if (l.Count < 2 || l[0] as string != "execution_error") continue;
                string why = Convert.ToString(Json.At(l[1], "exception_message")).Trim(), type = Convert.ToString(Json.At(l[1], "exception_type"));
                if (Has(type, "OutOfMemory") || Has(why, "out of memory")) return "The graphics card ran out of memory. Close other programs that use it, the game too, or choose a smaller model.";
                return "ComfyUI could not finish: " + (why.Length > 200 ? why.Substring(0, 200) + "\u2026" : why);
            }
            return "ComfyUI stopped before the picture was finished.";
        }

        // ---- the wire

        private object Get(string path, int wait = 15000) => Json.Read(Encoding.UTF8.GetString(Fetch(path, wait)));
        private byte[] Fetch(string path, int wait) => Answer(Ask(path, wait));
        private byte[] Send(string path, byte[] body, string type, int wait)
        {
            HttpWebRequest r = Ask(path, wait);
            r.Method = "POST"; r.ContentType = type; r.ContentLength = body.Length; r.ServicePoint.Expect100Continue = false;
            using (Stream s = r.GetRequestStream()) s.Write(body, 0, body.Length);
            return Answer(r);
        }
        private HttpWebRequest Ask(string path, int wait)
        {
            var r = (HttpWebRequest)WebRequest.Create(Url + path);
            r.Timeout = r.ReadWriteTimeout = wait;
            if (Local) r.Proxy = null;
            return r;
        }
        private static byte[] Answer(HttpWebRequest r)
        {
            using (WebResponse a = r.GetResponse()) using (Stream s = a.GetResponseStream()) { var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); }
        }
    }

    /// Everything that takes time, done on the side. The windows look at it a few times a second.
    public class PictureWork
    {
        public readonly ComfySettings Set;
        public Comfy Comfy { get; private set; }      // null until ComfyUI is found
        public string Status { get; private set; } = "";
        public string Error { get; private set; }     // what went wrong last, for people to read
        public bool Busy { get; private set; }
        public bool Fetching { get; private set; }
        public int Version { get; private set; }      // goes up with every change
        public readonly List<string> Done = new List<string>();   // the finished pictures, newest last
        private volatile bool stop;
        /// Where the pictures stay until somebody deletes them. The name of a file says what it was made for.
        public readonly string Folder;

        public PictureWork(ComfySettings set, string itemsDir)
        {
            Set = set; Folder = Path.GetFullPath(Path.Combine(itemsDir, "..", "Generated"));
            if (Directory.Exists(Folder)) Done.AddRange(Directory.GetFiles(Folder, "*.png").Where(f => KeyOf(f) != null).OrderBy(f => File.GetLastWriteTimeUtc(f)));
            // earlier versions left theirs among the temporary files
            string old = Path.Combine(Path.GetTempPath(), "CustomItemMaker");
            if (Directory.Exists(old)) foreach (string f in Directory.GetFiles(old, "img_*.png")) try { if (File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-2)) File.Delete(f); } catch (Exception) { }
        }
        private static string KeyOf(string file) { string n = Path.GetFileNameWithoutExtension(file); int i = n.LastIndexOf('_'); return i > 0 && n.Substring(i + 1).All(char.IsDigit) ? n.Substring(0, i) : null; }

        /// The pictures that were made for this, oldest first.
        public string[] For(PictureUse use) { lock (Done) return Done.Where(f => KeyOf(f) == use.Key).ToArray(); }

        /// Deletes pictures from the computer. Items that use one have their own copy.
        public void Delete(IEnumerable<string> files)
        {
            foreach (string f in files.ToArray())
            {
                if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(f)), Folder, StringComparison.OrdinalIgnoreCase)) continue;
                File.Delete(f); lock (Done) Done.Remove(f);
            }
        }

        private void Start(string status, Action act)
        {
            if (Busy) return;
            Busy = true; stop = false; Error = null; Status = status; Version++;
            new Thread(() =>
            {
                try { act(); }
                catch (OperationCanceledException) { }
                catch (WebException e) { Error = "ComfyUI stopped answering: " + e.Message; }
                catch (Exception e) { Error = e.Message; }
                Fetching = false; Status = ""; Busy = false; Version++;
            }) { IsBackground = true }.Start();
        }
        private void Say(string s) { if (s != Status) { Status = s; Version++; } }
        public void Stop() { stop = true; if (Busy) Say("Stopping"); }

        public void Connect() { if (!Busy) { Comfy = null; Start("Looking for ComfyUI", () => Comfy = Comfy.Connect(Set.Url, Set.Workflow)); } }

        /// Another workflow file of the person's own.
        public void Use(string workflow)
        {
            Start("Reading the workflow", () =>
            {
                Comfy.Own(File.ReadAllText(workflow), "a", "b", 64, 64, 1);   // says what is wrong with it
                Set.Workflow = workflow; Comfy.Refresh(workflow); Set.Model = workflow; Set.Save();
            });
        }

        public void Draw(ComfyModel model, PictureUse use, string text, bool cut)
        {
            int n = Set.Count;
            Start("Starting", () =>
            {
                for (int i = 0; i < n && !stop; i++)
                {
                    string head = n > 1 ? "Picture " + (i + 1) + " of " + n + ". " : "";
                    byte[] png = Comfy.Draw(model, use, text, Set, cut, s => { if (!stop) Say(head + s); }, () => stop); Keep(use, png);
                }
            });
        }

        public void Cut(PictureUse use, byte[] picture) => Start("Starting", () => Keep(use, Comfy.Cut(picture, s => { if (!stop) Say(s.Replace("Drawing", "Removing the background")); }, () => stop)));

        private void Keep(PictureUse use, byte[] png)
        {
            Directory.CreateDirectory(Folder);
            string f = Path.Combine(Folder, use.Key + "_" + DateTime.Now.ToString("yyMMddHHmmssfff") + ".png");
            File.WriteAllBytes(f, png);
            lock (Done) Done.Add(f);
            Version++;
        }

        /// Downloads the files of a set that are missing into ComfyUI's folders.
        public void Fetch(Starter[] set)
        {
            Start("Starting the download", () =>
            {
                Fetching = true;
                List<Starter> need = Comfy.Missing(set);
                long all = need.Sum(s => s.Size), before = 0;
                foreach (Starter s in need)
                {
                    string to = Comfy.FolderFor(s.Folder) ?? throw new Exception("The folder for this file was not found. Download it from its page and put it in ComfyUI's models/" + s.Folder + " folder.");
                    s.Fetch(to, n => { if (!stop) Say(n >= s.Size ? "Checking " + s.Name : "Downloaded " + Starter.Gb(before + n) + " of " + Starter.Gb(all)); }, () => stop);
                    before += s.Size;
                }
                Comfy.Refresh(Set.Workflow);
                if (Comfy.Missing(set).Count > 0) throw new Exception("The files are there, but ComfyUI does not list them yet. Restart ComfyUI, then try again.");
            });
        }
        public static long Left(Comfy c, Starter[] set) => c.Missing(set).Sum(s => s.Size);
    }
}
