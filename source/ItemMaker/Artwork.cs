using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ItemMaker
{
    /// Something on top of a picture: words, a shape or another picture. X and Y are its middle, from 0 to 1 across the picture;
    /// all sizes are parts of the picture's height.
    public class Layer
    {
        public string Kind = "text";                   // text, box, round, circle, burst, bubble, barcode, picture
        public string Text = "", Font = FontFile.Title, Color = "#FFFFFF", Line = "#1A1018";
        public double X = .5, Y = .5, Size = .1, Wide = 1, LineWidth = .12, Angle, Spacing;
        public double W = .3, H = .15;                 // of shapes and pictures
        public bool Shadow, Columns;
        public int Align;                              // 0 middle, 1 left, 2 right
        public Pic Image;

        public bool IsText => Kind == "text";
        public Layer Copy() => (Layer)MemberwiseClone();
        public Lettering Letters => Lettering.Of(Text.Length > 0 ? Text : "Text", Font, Columns, Spacing, Align);
        /// Width and height as parts of the picture's height, without the outline.
        internal void Extent(out double w, out double h) { if (IsText) { Lettering l = Letters; w = l.Width * Size * Wide; h = l.Height * Size; } else { w = W; h = H; } }

        public static readonly string[,] Shapes = { { "box", "Box" }, { "round", "Rounded box" }, { "circle", "Circle" }, { "burst", "Burst" }, { "bubble", "Speech bubble" }, { "barcode", "Barcode" } };
        public string Label
        {
            get
            {
                if (IsText) return Text.Trim().Length > 0 ? Text.Replace("\n", " ").Trim() : "Text";
                if (Kind == "picture") return Text.Length > 0 ? Text : "Picture";
                for (int i = 0; i < Shapes.GetLength(0); i++) if (Shapes[i, 0] == Kind) return Shapes[i, 1];
                return Kind;
            }
        }

        internal static Color Paint(string s)
        {
            int v = int.TryParse((s ?? "").TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int n) ? n : 0;
            return System.Windows.Media.Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
        }
        internal static Brush Fill(string s) { var b = new SolidColorBrush(Paint(s)); b.Freeze(); return b; }
        private static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        /// The outline of a shape around the middle, in hundredths.
        private string Figure()
        {
            double w = W * 50, h = H * 50;
            switch (Kind)
            {
                case "round":
                {
                    double r = Math.Min(w, h) * .45; string a = " A" + N(r) + " " + N(r) + " 0 0 1 ";
                    return "F1 M" + N(-w + r) + " " + N(-h) + " L" + N(w - r) + " " + N(-h) + a + N(w) + " " + N(-h + r) + " L" + N(w) + " " + N(h - r) + a + N(w - r) + " " + N(h) + " L" + N(-w + r) + " " + N(h) + a + N(-w) + " " + N(h - r) + " L" + N(-w) + " " + N(-h + r) + a + N(-w + r) + " " + N(-h) + " Z";
                }
                case "circle": return Oval(w, h);
                case "burst":
                {
                    string s = "F1 M";
                    for (int i = 0; i < 32; i++) { double a = Math.PI * i / 16, k = i % 2 == 0 ? 1 : .78; s += (i > 0 ? " L" : "") + N(Math.Sin(a) * w * k) + " " + N(-Math.Cos(a) * h * k); }
                    return s + " Z";
                }
                case "bubble": return Oval(w, h * .86) + " M" + N(-w * .42) + " " + N(h * .6) + " L" + N(-w * .62) + " " + N(h * 1.12) + " L" + N(-w * .02) + " " + N(h * .78) + " Z";
                default: return "F1 M" + N(-w) + " " + N(-h) + " L" + N(w) + " " + N(-h) + " L" + N(w) + " " + N(h) + " L" + N(-w) + " " + N(h) + " Z";
            }
        }
        private static string Oval(double w, double h)
        {
            const double k = .5523; string s = "F1 M" + N(-w) + " 0";
            foreach (var c in new[] { (-w, -h * k, -w * k, -h, 0d, -h), (w * k, -h, w, -h * k, w, 0d), (w, h * k, w * k, h, 0d, h), (-w * k, h, -w, h * k, -w, 0d) }) s += " C" + N(c.Item1) + " " + N(c.Item2) + " " + N(c.Item3) + " " + N(c.Item4) + " " + N(c.Item5) + " " + N(c.Item6);
            return s + " Z";
        }
        /// Black lines like those on the back of a book; the words under them choose the pattern.
        private string Bars()
        {
            double w = W * 50, h = H * 50, x = -w * .9; string s = "F1"; uint seed = 7; foreach (char c in Text + "978") seed = seed * 31 + c;
            double unit = w * 1.8 / 95;
            for (int i = 0; x < w * .9 - unit; i++)
            {
                seed = seed * 1103515245 + 12345; int bar = 1 + (int)(seed >> 16) % 3, gap = 1 + (int)(seed >> 20) % 3; double end = Math.Min(w * .9, x + bar * unit);
                s += " M" + N(x) + " " + N(-h * .84) + " L" + N(end) + " " + N(-h * .84) + " L" + N(end) + " " + N(h * .5) + " L" + N(x) + " " + N(h * .5) + " Z"; x = end + gap * unit;
            }
            return s;
        }

        private static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();
        private static Geometry Shape(string path)
        {
            if (shapes.TryGetValue(path, out Geometry g)) return g;
            if (shapes.Count > 200) shapes.Clear();
            return shapes[path] = Geometry.Parse(path.Length > 2 ? path : "F1 M0 0 Z");
        }

        /// Draws it onto a picture that is w times h.
        internal void Draw(DrawingContext d, double w, double h, Func<Pic, BitmapSource> full)
        {
            d.PushTransform(new TranslateTransform(X * w, Y * h));
            d.PushTransform(new RotateTransform(Angle));
            if (Kind == "picture")
            {
                if (Image != null) d.DrawImage(full(Image), new Rect(-W * h / 2, -H * h / 2, W * h, H * h));
            }
            else
            {
                double k = (IsText ? Size : 1) * h / 100, line = Line.Length == 0 ? 0 : LineWidth * (IsText ? 100 : 12);
                Geometry g = Shape(IsText ? Letters.Path : Figure());
                void Ink(string fill, string edge)
                {
                    if (line > 0) d.DrawGeometry(null, new Pen(Fill(edge), line * 2) { LineJoin = PenLineJoin.Round }, g);
                    if (fill.Length > 0) d.DrawGeometry(Fill(fill), null, g);
                }
                if (Shadow)
                {
                    double by = IsText ? 6 + line * .5 : 1.2;
                    d.PushTransform(new TranslateTransform(by * k * .8, by * k)); d.PushTransform(new ScaleTransform(k * (IsText ? Wide : 1), k));
                    Ink("#1A1018", "#1A1018"); d.Pop(); d.Pop();
                }
                d.PushTransform(new ScaleTransform(k * (IsText ? Wide : 1), k));
                Ink(Color, Line);
                if (Kind == "barcode")
                {
                    d.DrawGeometry(Fill("#111111"), null, Shape(Bars()));
                    Lettering n = Lettering.Of(Text.Length > 0 ? Text : "9 780000 000000", FontFile.Plain, false, .02, 0);
                    double f = Math.Min(W * 100 * .85 / Math.Max(.1, n.Width), H * 100 * .16) / 100;
                    d.PushTransform(new TranslateTransform(0, H * 50 * .73)); d.PushTransform(new ScaleTransform(f, f)); d.DrawGeometry(Fill("#111111"), null, Shape(n.Path)); d.Pop(); d.Pop();
                }
                d.Pop();
            }
            d.Pop(); d.Pop();
        }

        // ---- kept next to the item

        public Dictionary<string, object> ToJson() => new Dictionary<string, object>
        {
            { "kind", Kind }, { "text", Text }, { "font", Font }, { "color", Color }, { "line", Line }, { "x", R(X) }, { "y", R(Y) }, { "size", R(Size) }, { "wide", R(Wide) }, { "line_width", R(LineWidth) }, { "angle", R(Angle) },
            { "spacing", R(Spacing) }, { "w", R(W) }, { "h", R(H) }, { "shadow", Shadow }, { "columns", Columns }, { "align", Align }
        };
        private static double R(double v) => Math.Round(v, 4);
        public static Layer FromJson(object o)
        {
            string S(string k, string d) => Json.At(o, k) as string ?? d;
            double V(string k, double d) => Json.Number(Json.At(o, k)) ? Convert.ToDouble(Json.At(o, k), CultureInfo.InvariantCulture) : d;
            bool B(string k) => Json.At(o, k) is bool b && b;
            return new Layer { Kind = S("kind", "text"), Text = S("text", ""), Font = S("font", FontFile.Title), Color = S("color", "#FFFFFF"), Line = S("line", ""), X = V("x", .5), Y = V("y", .5), Size = V("size", .1), Wide = V("wide", 1), LineWidth = V("line_width", .1),
                Angle = V("angle", 0), Spacing = V("spacing", 0), W = V("w", .3), H = V("h", .1), Shadow = B("shadow"), Columns = B("columns"), Align = (int)V("align", 0) };
        }
    }

    /// A picture with everything that was put on it, so that it can be changed again later.
    public class Artwork
    {
        public Pic Base;                               // null: only the paper
        public Pic Twin;                               // of pages: the picture with mosaics, which gets the same words
        public string Paper = "#FFFFFF";
        public double Aspect = .7, Zoom = 1, X = .5, Y = .5;   // which part of the picture shows
        public int Tall;                               // the height the game shows, 0 when any will do
        public List<Layer> Layers = new List<Layer>();

        /// The part of the picture that shows, in parts of the picture.
        internal Rect Frame() { Rect r = Place(Aspect, 1); return new Rect(-r.X / r.Width, -r.Y / r.Height, Aspect / r.Width, 1 / r.Height); }
        /// Puts the part's corner somewhere else; it never leaves the picture.
        internal void FrameTo(double x, double y) { Rect f = Frame(); if (f.Width < .9999) X = Math.Max(0, Math.Min(1, x / (1 - f.Width))); if (f.Height < .9999) Y = Math.Max(0, Math.Min(1, y / (1 - f.Height))); }
        /// A smaller or larger part around the same middle.
        internal void FrameZoom(double zoom) { Rect f = Frame(); double cx = f.X + f.Width / 2, cy = f.Y + f.Height / 2; Zoom = Math.Max(1, Math.Min(5, zoom)); Rect n = Frame(); FrameTo(cx - n.Width / 2, cy - n.Height / 2); }

        public Artwork Copy() { var a = (Artwork)MemberwiseClone(); a.Layers = Layers.Select(l => l.Copy()).ToList(); return a; }
        public bool Plain => Base != null && (Tall == 0 || Tall == Base.Full().PixelHeight) && Layers.Count == 0 && Zoom == 1 && Math.Abs(Aspect - (double)Base.Image.PixelWidth / Base.Image.PixelHeight) < .004;

        internal void Draw(DrawingContext d, double w, double h, Func<Pic, BitmapSource> full)
        {
            if (Base == null || Zoom < 1) { if (Paper.Length > 0) d.DrawRectangle(Layer.Fill(Paper), null, new Rect(0, 0, w, h)); }
            if (Base != null) d.DrawImage(full(Base), Place(w, h));
            foreach (Layer l in Layers) l.Draw(d, w, h, full);
        }
        /// Where the whole picture lies when the canvas is w times h.
        internal Rect Place(double w, double h)
        {
            double k = Math.Max(w / Base.Image.PixelWidth, h / Base.Image.PixelHeight) * Zoom, pw = Base.Image.PixelWidth * k, ph = Base.Image.PixelHeight * k;
            return new Rect((w - pw) * X, (h - ph) * Y, pw, ph);
        }

        /// The finished picture.
        public Pic Render()
        {
            if (Plain) { if (Twin != null) { Base.Mosaic = Twin.Bytes; Base.MosaicExt = Twin.Ext; } return Base; }
            var pictures = new Dictionary<Pic, BitmapSource>();
            BitmapSource Full(Pic p) => pictures.TryGetValue(p, out BitmapSource b) ? b : pictures[p] = p.Full();
            // as large as the picture is, but large enough for sharp letters
            double h = Base != null ? Math.Max(1600, Full(Base).PixelHeight) : 1600; h = Math.Min(h, 3000); if (h * Aspect > 3000) h = 3000 / Aspect;
            if (Aspect < .12) h = 2048;
            if (Layers.Count == 0 && Base != null) { Rect f = Frame(); h = Math.Max(64, Full(Base).PixelHeight * f.Height); }   // only cut, so its own pixels are enough
            if (Tall > 0) h = Tall;
            int w = Math.Max(8, (int)Math.Round(h * Aspect)), hh = (int)Math.Round(h);
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (DrawingContext d = v.RenderOpen()) Draw(d, w, hh, Full);
            var r = new RenderTargetBitmap(w, hh, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze();
            Pic made = Pic.Of(r); made.Edit = this;
            if (Twin != null) { Artwork t = Copy(); t.Base = Twin; t.Twin = null; Pic m = t.Render(); made.Mosaic = m.Bytes; made.MosaicExt = m.Ext; }
            return made;
        }

        // ---- kept in the item's folder "edit", so that the words can be changed later

        internal static void Keep(string folder, IEnumerable<KeyValuePair<string, Pic>> made)
        {
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in made)
            {
                Artwork a = kv.Value.Edit; string name = kv.Key; Directory.CreateDirectory(folder);
                void Put(string f, byte[] b) { files.Add(f); string to = Path.Combine(folder, f); if (!(File.Exists(to) && new FileInfo(to).Length == b.Length && File.ReadAllBytes(to).SequenceEqual(b))) File.WriteAllBytes(to, b); }
                string Give(string n, Pic p) { if (p == null) return null; Put(n + p.Ext, p.Bytes); return n + p.Ext; }
                var layers = new List<object>(); int i = 0;
                foreach (Layer l in a.Layers) { Dictionary<string, object> j = l.ToJson(); if (l.Image != null) j["image"] = Give(name + "-" + ++i, l.Image); layers.Add(j); }
                var o = new Dictionary<string, object> { { "made", Mark(kv.Value.Bytes) }, { "base", Give(name, a.Base) }, { "twin", Give(name + "-0", a.Twin) }, { "paper", a.Paper }, { "aspect", Math.Round(a.Aspect, 5) }, { "zoom", Math.Round(a.Zoom, 4) }, { "x", Math.Round(a.X, 4) }, { "y", Math.Round(a.Y, 4) }, { "layers", layers } };
                Put(name + ".json", new System.Text.UTF8Encoding(false).GetBytes(JsonText.Write(o)));
            }
            // what earlier edits left
            if (!Directory.Exists(folder)) return;
            foreach (string f in Directory.GetFiles(folder)) if (!files.Contains(Path.GetFileName(f)) && Regex.IsMatch(Path.GetFileName(f), "^(cover|back|spine|[np][0-9]+)(-[0-9]+)?\\.(png|jpe?g|json)$")) File.Delete(f);
            if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        }
        private static string Mark(byte[] b) { using (var h = System.Security.Cryptography.SHA1.Create()) return Convert.ToBase64String(h.ComputeHash(b)); }

        /// The parts of a picture, null when it was not made here or was replaced since.
        public static Artwork Read(string folder, string name, Pic made)
        {
            try
            {
                string f = Path.Combine(folder, name + ".json");
                if (!File.Exists(f)) return null;
                object o = Json.Read(File.ReadAllText(f));
                if (Json.At(o, "made") as string != Mark(made.Bytes)) return null;
                double V(string k, double d) => Json.Number(Json.At(o, k)) ? Convert.ToDouble(Json.At(o, k), CultureInfo.InvariantCulture) : d;
                Pic Load(object n) => n is string s && s.Length > 0 && s.IndexOfAny(new[] { '/', '\\', ':' }) < 0 ? Pic.Load(Path.Combine(folder, s)) : null;
                var a = new Artwork { Base = Load(Json.At(o, "base")), Twin = Load(Json.At(o, "twin")), Paper = Json.At(o, "paper") as string ?? "#FFFFFF", Aspect = V("aspect", .7), Zoom = V("zoom", 1), X = V("x", .5), Y = V("y", .5) };
                foreach (object l in Json.List(Json.At(o, "layers"))) { Layer x = Layer.FromJson(l); if (x.Kind == "picture") { x.Image = Load(Json.At(l, "image")); if (x.Image == null) continue; } a.Layers.Add(x); }
                return a;
            }
            catch (Exception) { return null; }
        }
    }

    /// One side of an item in the picture editor.
    public class ArtSide
    {
        public string Id, Name; public Artwork Art; public bool Touched, Free;   // Free: takes the shape of its picture
        public Action<Pic> Set;
    }

    /// What the picture editor does, for the window of the desktop program and the page in the game.
    /// One of the item's own pictures, ready to be put on another one.
    public class Sticker
    {
        public string Name; public bool Secret, Round, Card; public Item Item; public Entry Entry; public Pic Pic;
        private const double Side = 800, Edge = 18;

        /// Cut around the picture's edge, with a white rim like a real sticker. Badges are round, cards are whole cards.
        public Pic Make(bool rim)
        {
            BitmapSource img = Card ? Prints.Card(Item, Entry) : Pic.Image; double edge = rim ? Edge : 0;
            if (!rim && !Round) return Card ? Pic.Of(img) : Pic;
            double k = Side / Math.Max(img.PixelWidth, img.PixelHeight), w = img.PixelWidth * k, h = img.PixelHeight * k; if (Round) w = h = Side;
            var o = Round || Card ? CustomItems.Shared.Outline.Rect() : Pic.Outline;
            double left = Math.Min(1, Math.Max(0, o.X.Min())), top = Math.Min(1, Math.Max(0, o.Y.Min())), right = Math.Min(1, o.X.Max()), bottom = Math.Min(1, o.Y.Max());
            // Pieces apart from the largest one have no rim, but they stay on the sticker.
            if (!Round && !Card && o.X.Length != 4) { left = Math.Min(left, Seen(img, true, false)); right = Math.Max(right, Seen(img, true, true)); top = Math.Min(top, Seen(img, false, false)); bottom = Math.Max(bottom, Seen(img, false, true)); }
            double room = edge + 4, dx = room - left * w, dy = room - top * h; int pw = (int)Math.Ceiling((right - left) * w + room * 2), ph = (int)Math.Ceiling((bottom - top) * h + room * 2);
            var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
            using (DrawingContext d = v.RenderOpen())
            {
                if (Round)
                {
                    var at = new Point(room + w / 2, room + h / 2);
                    if (rim) d.DrawEllipse(Brushes.White, null, at, w / 2 + edge, h / 2 + edge);
                    d.DrawEllipse(Ui.Crop(img, 1), null, at, w / 2, h / 2);
                }
                else
                {
                    string N(double n) => n.ToString("0.##", CultureInfo.InvariantCulture);
                    string way = "F1 M" + string.Join(" L", o.X.Select((x, i) => N(x * w + dx) + " " + N(o.Y[i] * h + dy))) + " Z";
                    d.DrawGeometry(Brushes.White, new Pen(Brushes.White, edge * 2) { LineJoin = PenLineJoin.Round }, Geometry.Parse(way));
                    d.DrawImage(img, new Rect(dx, dy, w, h));
                }
            }
            var r = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze();
            return Pic.Of(r);
        }

        /// The first or last part of the picture that is not see-through, 0..1.
        private static double Seen(BitmapSource img, bool across, bool last)
        {
            double k = Math.Min(1, 200.0 / Math.Max(img.PixelWidth, img.PixelHeight));
            var s = new FormatConvertedBitmap(new TransformedBitmap(img, new ScaleTransform(k, k)), PixelFormats.Bgra32, null, 0); int w = s.PixelWidth, h = s.PixelHeight; var px = new byte[w * h * 4]; s.CopyPixels(px, w * 4, 0);
            int n = across ? w : h, m = across ? h : w;
            for (int i = 0; i < n; i++) { int a = last ? n - 1 - i : i; for (int b = 0; b < m; b++) if (px[(across ? b * w + a : a * w + b) * 4 + 3] > 40) return last ? (a + 1.0) / n : (double)a / n; }
            return last ? 1 : 0;
        }
    }

    public class ArtSession
    {
        public readonly List<ArtSide> Sides = new List<ArtSide>();
        public int At;
        public Layer Selected;
        public readonly Item Item;
        public ArtSide Side => Sides[At];
        public Artwork Art => Side.Art;
        public static readonly string[] Colors = { "#FFFFFF", "#1A1018", "#E02B2B", "#FF7A1A", "#FFD92E", "#37B24D", "#27B5E8", "#2B4CC8", "#8A3FD1", "#FF5C9A", "#FFC2D6", "#FFF3D6", "#8A8590", "#5A2E1C" };

        /// The sides of an item, or a single picture.
        public ArtSession(Item it, string side)
        {
            Item = it; Format f = it.Format;
            double usual = f.W / f.H; bool free = f.Decor != null || f.Id == CustomItems.Shared.Charm.Id || f.Id == "dakimakura" || f.Id == "figure_loose" || f.Id == "prop";
            if (f.IsSet) usual = PictureUse.Cover(it).Aspect; if (f.Id == "dakimakura") usual = 1000 / 2400.0;
            Add("cover", f.IsSet ? "Picture" : f.Back ? "Cover" : "Picture", it.Cover ?? (it.UsesShape && it.Shape != null ? Preview.Portrait(it) : null), usual, free, p => it.Cover = p);
            if (f.Spine) Add("spine", "Spine", it.Spine, f.D / f.H, false, p => it.Spine = p);
            if (f.Back) Add("back", "Back", it.Back, usual, false, p => it.Back = p);
            if (!free) Sides[0].Art.Tall = PictureUse.Cover(it).H;
            At = Math.Max(0, Sides.FindIndex(s => s.Id == side));
        }
        public ArtSession(Item it, string name, Pic pic, Action<Pic> set, PictureUse use = null) { Item = it; mine = pic; bool own = use == null || use.Cut; Add("one", name, pic, own ? .7 : use.Aspect, own, set); if (!own) Art.Tall = use.H; }
        /// A side can be cropped when it has a picture and a shape of its own.
        public bool CanCrop => Art.Base != null && !Side.Free;

        private void Add(string id, string name, Pic pic, double aspect, bool free, Action<Pic> set)
        {
            Artwork a = pic?.Edit?.Copy() ?? new Artwork { Base = pic, Twin = pic?.Mosaic != null ? new Pic { Bytes = pic.Mosaic, Ext = pic.MosaicExt, Image = pic.Image } : null };
            if (pic?.Edit == null) a.Aspect = free && pic != null ? (double)pic.Image.PixelWidth / pic.Image.PixelHeight : aspect; else if (!free) a.Aspect = aspect;
            if (pic == null && id != "cover" && id != "one") a.Paper = Layouts.Paper(Item);
            Sides.Add(new ArtSide { Id = id, Name = name, Art = a, Free = free, Set = set });
        }

        // ---- undo

        private class Moment { public int At, Selected; public List<Artwork> Art; public List<bool> Touched; }
        private readonly Stack<Moment> past = new Stack<Moment>(), future = new Stack<Moment>(); private string doing;
        private Moment Now() => new Moment { At = At, Selected = Art.Layers.IndexOf(Selected), Art = Sides.Select(s => s.Art.Copy()).ToList(), Touched = Sides.Select(s => s.Touched).ToList() };
        public bool CanUndo => past.Count > 0; public bool CanRedo => future.Count > 0; public bool Changed => Sides.Any(s => s.Touched);

        /// Call before a change. Changes of the same name in a row are undone together.
        public void Do(string what) { if (what != null && what == doing) return; doing = what; past.Push(Now()); future.Clear(); Side.Touched = true; }
        public void Rest() => doing = null;
        private void Go(Stack<Moment> from, Stack<Moment> to)
        {
            if (from.Count == 0) return;
            to.Push(Now()); Moment m = from.Pop(); doing = null; At = m.At;
            for (int i = 0; i < Sides.Count; i++) { Sides[i].Art = m.Art[i]; Sides[i].Touched = m.Touched[i]; }
            Selected = m.Selected >= 0 && m.Selected < Art.Layers.Count ? Art.Layers[m.Selected] : null;
        }
        public void Undo() => Go(past, future);
        public void Redo() => Go(future, past);

        // ---- things on the picture

        public void Turn(int side) { Rest(); At = side; Selected = null; }
        public Layer Put(Layer l) { Do(null); Art.Layers.Add(l); Selected = l; return l; }
        public Layer PutText()
        {
            bool spine = Side.Id == "spine";
            return Put(new Layer { Text = "Text", X = .5, Y = .5, Size = spine ? Art.Aspect * .7 : Math.Min(.12, Art.Aspect * .2), Angle = spine ? 90 : 0, LineWidth = spine ? 0 : .1, Line = spine ? "" : "#1A1018" });
        }
        public Layer PutShape(string kind) => Put(new Layer
        {
            Kind = kind, Color = kind == "burst" ? "#FFD92E" : "#FFFFFF", Line = kind == "barcode" ? "" : "#1A1018", LineWidth = .06, Text = kind == "barcode" ? "9 784000 " + (100000 + Math.Abs((Item.Title + "x").Aggregate(7, (a, c) => a * 31 + c)) % 900000) : "",
            W = Math.Min(Art.Aspect * .7, kind == "circle" || kind == "burst" ? .2 : .3), H = Math.Min(Art.Aspect * .7, kind == "barcode" ? .1 : .2)
        });
        public Layer PutPicture(Pic p) { double a = (double)p.Image.PixelWidth / p.Image.PixelHeight, w = Math.Min(Art.Aspect * .6, .5 * a); return Put(new Layer { Kind = "picture", Image = p, W = w, H = w / a, Line = "" }); }
        private readonly Pic mine;
        public static bool Rim = true;    // stickers get a white edge

        /// The item's other pictures: its prizes or cards, and its cover while another side is made.
        public List<Sticker> Stickers()
        {
            var l = Item.Entries.Where(e => e.Art != null && e.Art != mine).OrderBy(e => e.No).Select(e => new Sticker
            {
                Item = Item, Entry = e, Pic = e.Art, Secret = e.Secret, Card = Item.Format.Id == Sets.Cards, Round = Item.Format.Id == Sets.Gacha && Item.Kind == "badge",
                Name = e.Name.Length > 0 ? e.Name : e.NameJa.Length > 0 ? e.NameJa : (Item.Format.Id == Sets.Cards ? "Card " : "Prize ") + e.No
            }).ToList();
            if (Item.Cover != null && Side.Id != "cover" && Item.Cover != mine) l.Insert(0, new Sticker { Item = Item, Pic = Item.Cover, Name = Item.Format.IsSet ? "Picture" : "Cover" });
            return l;
        }
        public Layer PutSticker(Sticker s) { Pic p = s.Make(Rim); Layer l = PutPicture(p); l.Text = s.Name; return l; }
        /// Side by side over the whole width. Secret prizes stay secret.
        public void PutRow()
        {
            var all = Stickers().Where(s => s.Entry != null && !s.Secret).Take(8).Select(s => (s.Name, Pic: s.Make(Rim))).ToList(); if (all.Count == 0) return;
            Do(null); double wide = Art.Aspect * .96, tall = .84, sum = all.Sum(s => (double)s.Pic.Image.PixelWidth / s.Pic.Image.PixelHeight);
            // As tall as fits; a full row of anything but round badges overlaps a little, as on real posters.
            double h = Math.Min(tall, wide / sum * (all.Count > 3 && Item.Kind != "badge" ? 1.12 : .97)), used = sum * h, gap = all.Count > 1 ? Math.Min(h * .12, (wide - used) / (all.Count - 1)) : 0, x = (Art.Aspect - used - gap * (all.Count - 1)) / 2;
            foreach (var s in all) { double w = h * s.Pic.Image.PixelWidth / s.Pic.Image.PixelHeight; Art.Layers.Add(new Layer { Kind = "picture", Image = s.Pic, Text = s.Name, W = w, H = h, X = (x + w / 2) / Art.Aspect, Y = .5, Line = "" }); x += w + gap; }
            Selected = null;
        }
        public void Drop() { if (Selected == null) return; Do(null); Art.Layers.Remove(Selected); Selected = null; }
        public void Twin() { if (Selected == null) return; Do(null); Layer l = Selected.Copy(); l.X += .04; l.Y += .04; Art.Layers.Add(l); Selected = l; }
        public void Lift(int by) { int i = Art.Layers.IndexOf(Selected); if (i < 0 || i + by < 0 || i + by >= Art.Layers.Count) return; Do("lift"); Art.Layers.RemoveAt(i); Art.Layers.Insert(i + by, Selected); }
        public void Nudge(double x, double y) { if (Selected == null) return; Do("nudge"); Selected.X += x; Selected.Y += y; }
        /// Another picture under the same words.
        public void Under(Pic p) { Do(null); Art.Base = p; Art.Twin = null; Art.Zoom = 1; Art.X = Art.Y = .5; if (Side.Free && p != null) Art.Aspect = (double)p.Image.PixelWidth / p.Image.PixelHeight; }

        // ---- the mouse; everything in pixels of a canvas that is w times h

        private string grab; private double gx, gy, fx, fy, fs, fw, fh, fa;
        public bool SnapX, SnapY;
        /// The corners of the selected thing, then the point to turn it with.
        public double[][] Corners(double w, double h)
        {
            if (Selected == null) return null;
            Selected.Extent(out double ew, out double eh); double pad = Math.Max(4, (Selected.Line.Length > 0 && Selected.IsText ? Selected.LineWidth * Selected.Size * h : 0)), x = ew * h / 2 + pad, y = eh * h / 2 + pad, a = Selected.Angle * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
            return new[] { (-x, -y), (x, -y), (x, y), (-x, y), (0d, -y - 22) }.Select(p => new[] { Selected.X * w + p.Item1 * c - p.Item2 * s, Selected.Y * h + p.Item1 * s + p.Item2 * c }).ToArray();
        }
        private Layer Hit(double px, double py, double w, double h)
        {
            foreach (Layer l in Enumerable.Reverse(Art.Layers))
            {
                l.Extent(out double ew, out double eh); double a = -l.Angle * Math.PI / 180, dx = px - l.X * w, dy = py - l.Y * h, x = dx * Math.Cos(a) - dy * Math.Sin(a), y = dx * Math.Sin(a) + dy * Math.Cos(a);
                if (Math.Abs(x) <= Math.Max(8, ew * h / 2 + 3) && Math.Abs(y) <= Math.Max(8, eh * h / 2 + 3)) return l;
            }
            return null;
        }
        public void Down(double px, double py, double w, double h)
        {
            Rest(); grab = null; double[][] c = Corners(w, h);
            bool Near(double[] p) => Math.Abs(p[0] - px) < 11 && Math.Abs(p[1] - py) < 11;
            if (c != null && Near(c[4])) grab = "turn"; else if (c != null && c.Take(4).Any(Near)) grab = "size";
            else { Selected = Hit(px, py, w, h); grab = Selected != null ? "move" : Art.Base != null ? "picture" : null; }
            gx = px; gy = py; fx = Selected?.X ?? Art.X; fy = Selected?.Y ?? Art.Y;
            if (Selected != null) { fs = Selected.Size; fw = Selected.W; fh = Selected.H; fa = Selected.Angle; }
        }
        /// True when something changed.
        public bool Move(double px, double py, double w, double h)
        {
            SnapX = SnapY = false;
            if (grab == null || Math.Abs(px - gx) < 2 && Math.Abs(py - gy) < 2 && doing != "drag") return false;
            if (grab == "picture")
            {
                Rect r = Art.Place(w, h); double roomX = w - r.Width, roomY = h - r.Height; if (Math.Abs(roomX) < 1 && Math.Abs(roomY) < 1) return false;
                Do("drag"); if (Math.Abs(roomX) >= 1) Art.X = Math.Max(0, Math.Min(1, fx + (px - gx) / roomX)); if (Math.Abs(roomY) >= 1) Art.Y = Math.Max(0, Math.Min(1, fy + (py - gy) / roomY)); return true;
            }
            Do("drag"); double cx = fx * w, cy = fy * h;
            if (grab == "move")
            {
                Selected.X = Math.Max(-.1, Math.Min(1.1, fx + (px - gx) / w)); Selected.Y = Math.Max(-.1, Math.Min(1.1, fy + (py - gy) / h));
                if (Math.Abs(Selected.X - .5) * w < 5) { Selected.X = .5; SnapX = true; } if (Math.Abs(Selected.Y - .5) * h < 5) { Selected.Y = .5; SnapY = true; }
            }
            else if (grab == "turn") { double a = Math.Atan2(px - cx, cy - py) * 180 / Math.PI; double near = Math.Round(a / 45) * 45; Selected.Angle = Math.Abs(a - near) < 4 ? near : Math.Round(a); }
            else
            {
                double a = Math.Sqrt((gx - cx) * (gx - cx) + (gy - cy) * (gy - cy)), b = Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)), k = Math.Max(.05, b / Math.Max(4, a));
                Selected.Size = Math.Max(.008, Math.Min(1.5, fs * k)); Selected.W = Math.Max(.01, Math.Min(3, fw * k)); Selected.H = Math.Max(.01, Math.Min(3, fh * k));
            }
            return true;
        }
        public void Up() { grab = null; SnapX = SnapY = false; Rest(); }

        /// Gives every side that was changed its finished picture.
        public void Finish() { foreach (ArtSide s in Sides.Where(s => s.Touched)) s.Set(s.Art.Base == null && s.Art.Layers.Count == 0 && s.Id != "spine" && s.Id != "back" ? null : s.Art.Render()); }
    }

    /// Where a picture lies when it is looked at closely: scale 1 fits the window.
    public class Lens
    {
        public double Scale = 1, X, Y;      // X and Y: how far the middle is off, in pixels
        public void Reset() { Scale = 1; X = Y = 0; }
        /// Around a point, counted from the middle of the window.
        public void By(double k, double px, double py, double most) { double s = Math.Max(1, Math.Min(most, Scale * k)); k = s / Scale; Scale = s; X = px - (px - X) * k; Y = py - (py - Y) * k; if (Scale == 1) X = Y = 0; }
        /// Keeps some of the picture in sight. w and h: the picture at scale 1; vw and vh: the window.
        public void Hold(double w, double h, double vw, double vh) { double mx = Math.Max(0, (w * Scale - vw) / 2) + (Scale > 1 ? 40 : 0), my = Math.Max(0, (h * Scale - vh) / 2) + (Scale > 1 ? 40 : 0); X = Math.Max(-mx, Math.Min(mx, X)); Y = Math.Max(-my, Math.Min(my, Y)); }
        public static double Fit(double w, double h, double vw, double vh) => Math.Min(vw / w, vh / h);
    }

    /// Ready-made arrangements of title, number, author and price, like on real books.
    public static class Layouts
    {
        public static readonly string[] Names = { "Action manga", "Romance", "Comedy", "Dark tale", "Magazine", "Retro game", "Simple" };
        private class Style { public string Font, Fill, Line, Paper, Ink, Mark; public double Edge, Angle, Y = .15; public bool Shadow, Upright; }
        private static readonly Style[] Styles =
        {
            new Style { Font = "ReggaeOne-Regular.ttf", Fill = "#FFD92E", Line = "#1A1018", Edge = .13, Angle = -4, Shadow = true, Paper = "#E02B2B", Ink = "#FFFFFF", Mark = "#FFD92E" },
            new Style { Font = "KaiseiDecol-Bold.ttf", Fill = "#E8447F", Line = "#FFFFFF", Edge = .12, Y = .16, Paper = "#FFE3EC", Ink = "#B32E60", Mark = "#E8447F" },
            new Style { Font = "PottaOne-Regular.ttf", Fill = "#FF6A1A", Line = "#FFFFFF", Edge = .15, Angle = -2, Shadow = true, Paper = "#FFF3D6", Ink = "#C2410C", Mark = "#27B5E8" },
            new Style { Font = "YujiBoku-Regular.ttf", Fill = "#FFFFFF", Line = "#1A1018", Edge = .07, Upright = true, Paper = "#1A1018", Ink = "#FFFFFF", Mark = "#C01818" },
            new Style { Font = "DelaGothicOne-Regular.ttf", Fill = "#E02B2B", Line = "#FFFFFF", Edge = .07, Y = .085, Paper = "#FFFFFF", Ink = "#1A1018", Mark = "#E02B2B" },
            new Style { Font = "DotGothic16-Regular.ttf", Fill = "#8DF6FF", Line = "#151A4A", Edge = .12, Shadow = true, Paper = "#151A4A", Ink = "#8DF6FF", Mark = "#FFD92E" },
            new Style { Font = "RocknRollOne-Regular.ttf", Fill = "#FFFFFF", Line = "", Y = .86, Paper = "", Ink = "#FFFFFF", Mark = "#FFFFFF" },
        };

        /// A dark colour that goes with the cover.
        public static string Paper(Item it)
        {
            if (it.Cover == null) return "#3A2B4F";
            try { Color c = it.Cover.Tint; return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); } catch (Exception) { return "#3A2B4F"; }
        }

        /// The number of the volume at the end of a title.
        public static string Number(ref string title)
        {
            Match m = Regex.Match(title, @"^(.*?\S)[\s,:]*(?:vol(?:ume)?\.?|no\.?|#|第)?\s*([0-9]{1,3})\s*巻?$", RegexOptions.IgnoreCase);
            if (!m.Success) return "";
            title = m.Groups[1].Value; return m.Groups[2].Value;
        }

        /// Makes a text as large as fits, in more lines if that makes it larger.
        private static Layer Fit(Layer l, double w, double h, double most, bool wrap = true)
        {
            string whole = l.Text; double best = 0; string text = whole;
            void Try(string t) { Lettering s = Lettering.Of(t, l.Font, l.Columns, l.Spacing, l.Align); double k = Math.Min(most, Math.Min(w / Math.Max(.01, s.Width + l.LineWidth * 2), h / Math.Max(.01, s.Height + l.LineWidth * 2))); if (k > best * 1.12) { best = k; text = t; } }
            Try(whole);
            if (wrap && !l.Columns)
            {
                char[] cuts = { ' ', '　', '・', '～', '！', '、', 'の', 'と' }; var at = Enumerable.Range(1, Math.Max(0, whole.Length - 2)).Where(i => cuts.Contains(whole[i])).ToList();
                if (at.Count == 0 && whole.Length > 10 && whole.All(c => Lettering.Asian(c))) at.Add(whole.Length / 2 - 1);
                string Cut(params int[] p) { string t = ""; int from = 0; foreach (int i in p) { t += whole.Substring(from, i + 1 - from).TrimEnd(' ', '　') + "\n"; from = i + 1; } return t + whole.Substring(from).Trim(); }
                foreach (int i in at) { Try(Cut(i)); foreach (int j in at) if (j > i) Try(Cut(i, j)); }
            }
            l.Text = text; l.Size = best; return l;
        }

        /// Puts a style onto the open side, or onto all sides that belong together.
        public static void Apply(ArtSession s, int style, bool all)
        {
            s.Do(null); s.Selected = null;
            Style y = Styles[style]; Item it = s.Item; string paper = y.Paper.Length > 0 ? y.Paper : Paper(it);
            string title = it.TitleJa.Length > 0 ? it.TitleJa : it.Title.Length > 0 ? it.Title : "Title", other = it.TitleJa.Length > 0 && it.Title != it.TitleJa ? it.Title : "", by = it.Circle;
            string number = Number(ref title), skip = other.Length > 0 ? Number(ref other) : ""; if (number.Length == 0) number = skip;
            bool asian = title.Any(c => Lettering.Asian(c));
            foreach (ArtSide side in s.Sides)
            {
                if (!all && side != s.Side) continue;
                side.Touched = true; Artwork a = side.Art; List<Layer> l = a.Layers; l.Clear(); double A = a.Aspect;
                Layer Text(string t, double x, double yy, double w, double h, double most, string font, string fill, string line = "", double edge = 0, bool wrap = false, bool columns = false)
                { var q = new Layer { Text = t, X = x, Y = yy, Font = font, Color = fill, Line = line, LineWidth = edge, Columns = columns }; Fit(q, w, h, most, wrap); l.Add(q); return q; }
                if (side.Id == "spine")
                {
                    a.Base = null; a.Paper = paper; double room = A * .74;
                    l.Add(new Layer { Kind = "box", X = .5, Y = .035, W = A * 1.2, H = .07, Color = y.Mark, Line = "" });
                    if (number.Length > 0) Text(number, .5, .105, room, .05, .05, y.Font, y.Ink);
                    bool columns = asian;
                    Layer t = columns ? Text(title, .5, .4, room, .5, .2, y.Font, y.Ink, "", 0, false, true) : Spin(Text(title, .5, .4, .52, room, .2, y.Font, y.Ink));
                    // starts under the number and not in the middle of nowhere
                    t.Extent(out double tw, out double th); double len = columns ? th : tw; t.Y = .15 + len / 2;
                    if (by.Length > 0) { bool c = by.Any(x => Lettering.Asian(x)); Layer q = c ? Text(by, .5, .82, room * .7, .2, .05, FontFile.Plain, y.Ink, "", 0, false, true) : Spin(Text(by, .5, .82, .22, room * .62, .05, FontFile.Plain, y.Ink)); }
                    l.Add(new Layer { Kind = "circle", X = .5, Y = .96, W = Math.Min(.03, room), H = Math.Min(.03, room), Color = y.Mark, Line = "" });
                    continue;
                }
                if (side.Id == "back")
                {
                    a.Base = null; a.Paper = paper;
                    if (it.Cover != null)
                    {
                        Pic p = s.Sides[0].Art.Base ?? it.Cover; double pa = (double)p.Image.PixelWidth / p.Image.PixelHeight, ph = Math.Min(.42, A * .7 / pa);
                        l.Add(new Layer { Kind = "picture", Image = p, X = .5, Y = .47, H = ph, W = ph * pa, Line = "" });
                    }
                    Text(title + (number.Length > 0 ? " " + number : ""), .5, .14, A * .8, .12, .075, y.Font, y.Ink, "", 0, true);
                    if (by.Length > 0) Text(by, .5, .76, A * .7, .05, .03, FontFile.Plain, y.Ink);
                    int seed = Math.Abs(title.Aggregate(7, (q, c) => q * 31 + c)) % 900000 + 100000;
                    l.Add(new Layer { Kind = "barcode", Text = "9 784000 " + seed, X = 1 - (.03 + .115) / A, Y = .91, W = .23, H = .1, Color = "#FFFFFF", Line = "" });
                    Layer price = Text("\u00A5" + (it.Retail ?? it.Format.Retail(it.Heat)), 0, .935, A * .35, .05, .035, FontFile.Plain, y.Ink); price.Extent(out double pw, out _); price.X = (.04 + pw / 2) / A;
                    continue;
                }
                // the front
                bool magazine = style == 4, simple = style == 6;
                if (a.Base == null) a.Paper = paper;
                if (simple) { l.Add(new Layer { Kind = "box", X = .5, Y = .875, W = A * 1.1, H = .25, Color = paper, Line = "" }); }
                if (y.Upright && asian)
                {
                    Layer t = Text(title, 1 - .15, .4, A * .24, .68, .26, y.Font, y.Fill, y.Line, y.Edge, false, true); t.Extent(out double tw, out double th);
                    t.X = 1 - (.035 + tw / 2 + t.LineWidth * t.Size) / A; t.Y = .045 + th / 2 + t.LineWidth * t.Size;
                    if (number.Length > 0) { double d = .085; l.Add(new Layer { Kind = "circle", X = t.X, Y = Math.Min(.92, t.Y + th / 2 + d * .85), W = d, H = d, Color = y.Mark, Line = "" }); Text(number, t.X, Math.Min(.92, t.Y + th / 2 + d * .85), d * .6, d * .6, .06, y.Font, "#FFFFFF"); }
                }
                else
                {
                    Layer t = Text(title, .5, y.Y, A * (magazine ? .95 : .9), simple ? .13 : magazine ? .16 : .17, magazine ? .3 : .2, y.Font, y.Fill, y.Line, y.Edge, true); t.Angle = y.Angle; t.Shadow = y.Shadow; t.Extent(out _, out double th);
                    if (!simple) t.Y = .025 + th / 2 + t.LineWidth * t.Size + Math.Abs(t.Angle) * .007 * A;   // as high as it goes, off the faces
                    double under = t.Y + th / 2;
                    if (other.Length > 0) Text(other, .5, simple ? .775 : under + .045, A * .8, .035, .032, FontFile.Plain, simple ? y.Ink : "#FFFFFF", simple ? "" : "#1A1018", simple ? 0 : .12);
                    if (number.Length > 0)
                    {
                        double d = magazine ? .1 : .125, nx = magazine ? .12 / A : 1 - (d * .62) / A, ny = magazine ? .9 : simple ? (d * .75) : Math.Min(.8, under + d * .75);
                        l.Add(new Layer { Kind = style == 0 || style == 2 ? "burst" : "circle", X = nx, Y = ny, W = d, H = d, Color = style == 0 ? "#E02B2B" : y.Mark == "#FFFFFF" ? "#1A1018" : y.Mark, Line = "#FFFFFF", LineWidth = .05 }); Text(number, nx, ny, d * .55, d * .55, .08, y.Font, style == 5 ? "#151A4A" : "#FFFFFF");
                    }
                    if (magazine)
                    {
                        double yy = .3; int n = 0;
                        foreach (string g in it.Tags.Take(3)) { string cap = "All about " + g.Replace('_', ' '); Layer q = Text(cap, 0, yy, A * .5, .05, .036, n % 2 == 0 ? FontFile.Title : FontFile.Plain, n % 2 == 0 ? "#FFFFFF" : "#FFD92E", "#1A1018", .14); q.Extent(out double qw, out _); q.X = (.035 + qw / 2) / A; yy += .062; n++; }
                    }
                }
                if (by.Length > 0) Text(by, .5, simple ? .955 : .945, A * .7, .045, .036, FontFile.Plain, simple ? y.Ink : "#FFFFFF", simple ? "" : "#1A1018", simple ? 0 : .14);
            }
        }
        private static Layer Spin(Layer l) { l.Angle = 90; return l; }
    }
}
