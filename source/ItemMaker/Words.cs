using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ItemMaker
{
    /// Words painted by a model: fire, ice, gold. Models misspell words, so the letters come from a font here, and the model is held to their shapes.
    public class PaintedWords
    {
        public static readonly string[,] Looks =
        {
            { "Fire", "bright orange and yellow fire, burning flames, molten, glowing" }, { "Ice", "blue ice crystals, frozen, frost" }, { "Candy", "glossy pink candy, sweets, sprinkles, cute, shiny" }, { "Gold", "polished gold metal, shiny, engraved, ornate" },
            { "Neon", "neon sign, glowing cyan and magenta tubes" }, { "Magical girl", "pink and gold gradient, glitter, stars, magical girl, shiny" }, { "Horror", "dripping blood red paint, cracked, scary, horror" }, { "Slime", "dripping green slime, glossy, bubbles" },
            { "Stone", "carved grey stone, cracks, moss" }, { "Steel", "brushed steel, chrome, rivets, blue reflections" }, { "Explosion", "comic explosion colours, orange and yellow, thick black outline, cracks" }, { "Flowers", "pink flowers and green leaves, cherry blossoms" }
        };

        /// The models keep much of the colour they start from, so it has to fit the look. The first word that names one counts.
        private static readonly string[] Colours =
        {
            "fire|flame|lava|orange|autumn|copper|amber EB7820", "ice|icy|frozen|blue|water|sapphire|ocean 5FB4E6", "cyan|turquoise|teal 3CC8D2", "pink|candy|cherry|rose FF82B4", "gold|golden|yellow|honey|lemon E6B432", "red|blood|bloody|ruby BE2323",
            "green|slime|leaves|leaf|moss|emerald|grass 5FBE46", "purple|violet|amethyst|magic 9B5AD2", "magenta|neon E646C8", "stone|steel|silver|metal|chrome|iron|grey|gray|concrete 969BA5", "brown|wood|wooden|chocolate|leather 965F37", "black|dark|shadow 3C3741", "white|snow|cloud|marble|bone C8CDD7"
        };
        private static byte[] Colour(string look, string own)
        {
            foreach (string word in new string((look ?? "").ToLowerInvariant().Select(c => char.IsLetter(c) ? c : ' ').ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                foreach (string c in Colours) { int at = c.LastIndexOf(' '); if (c.Substring(0, at).Split('|').Contains(word)) return Three(c.Substring(at + 1)); }
            byte[] o = own != null && own.Length == 7 ? Three(own.Substring(1)) : new byte[3]; return o.Max() - o.Min() > 60 ? o : new byte[] { 150, 150, 150 };
        }
        private static byte[] Three(string hex) { int v = Convert.ToInt32(hex, 16); return new[] { (byte)(v >> 16), (byte)(v >> 8), (byte)v }; }

        public readonly int W, H; private readonly byte[] letters, colour; private readonly double low;

        /// Where the words stand on the picture that is painted, and how large. The same for every picture of that size.
        private static double Scale(Layer l, int w, int h) { Plain(l).Extent(out double ew, out double eh); return Math.Min(w * (ew < eh ? .6 : .84) / ew, h * (ew < eh ? .84 : .6) / eh); }
        private static Layer Plain(Layer l) { Layer p = l.Copy(); p.Kind = "text"; p.Image = null; p.Size = 1; p.Angle = 0; p.X = p.Y = .5; p.Line = ""; p.LineWidth = 0; p.Shadow = false; return p; }

        public PaintedWords(Layer l, string look, ComfyModel m)
        {
            colour = Colour(look, l.Color);
            if (l.Text.Trim().Length == 0) throw new Exception("Write the words first.");
            Plain(l).Extent(out double ew, out double eh); m.Size(ew < eh ? ew / .6 / (eh / .84) : ew / .84 / (eh / .6), out W, out H);
            Layer white = Plain(l); white.Size = Scale(l, W, H) / H; low = Math.Min(ew, eh) * Scale(l, W, H); white.Color = "#FFFFFF";
            byte[] px = Pixels(new Artwork { Aspect = (double)W / H, Tall = H, Paper = "#000000", Layers = new List<Layer> { white } }.Render().Bytes, out int w, out int h);
            letters = new byte[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) letters[y * W + x] = px[(Math.Min(h - 1, y) * w + Math.Min(w - 1, x)) * 4 + 1];
        }

        private static byte[] Pixels(byte[] picture, out int w, out int h)
        {
            var b = new FormatConvertedBitmap(new Pic { Bytes = picture }.Full(), PixelFormats.Bgra32, null, 0); w = b.PixelWidth; h = b.PixelHeight; var px = new byte[w * h * 4]; b.CopyPixels(px, w * 4, 0); return px;
        }

        /// The letters as a depth picture: near and light, with soft edges.
        public byte[] Depth()
        {
            byte[] a = Soft(letters, 3); return Png(W, H, i => { byte v = (byte)(20 + a[i] * .86); return new[] { v, v, v, (byte)255 }; }, null);
        }
        /// What the painting starts from: plain letters on white. It keeps the background empty.
        public byte[] Start() => Png(W, H, i => { double k = letters[i] / 255.0; return new[] { (byte)(255 - (255 - colour[0]) * k), (byte)(255 - (255 - colour[1]) * k), (byte)(255 - (255 - colour[2]) * k), (byte)255 }; }, null);

        private byte[] Soft(byte[] from, int r)
        {
            byte[] a = from;
            for (int turn = 0; turn < 2; turn++)
            {
                int dx = turn == 0 ? 1 : W, n = turn == 0 ? W : H, lines = turn == 0 ? H : W, dl = turn == 0 ? W : 1; var b = new byte[a.Length];
                for (int l = 0; l < lines; l++)
                {
                    int sum = 0, at = l * dl; for (int i = -r; i <= r; i++) sum += a[at + Math.Max(0, Math.Min(n - 1, i)) * dx];
                    for (int i = 0; i < n; i++) { b[at + i * dx] = (byte)(sum / (2 * r + 1)); sum += a[at + Math.Min(n - 1, i + r + 1) * dx] - a[at + Math.Max(0, i - r) * dx]; }
                }
                a = b;
            }
            return a;
        }

        /// How far every point is from the letters, or from what is not a letter.
        private float[] Far(bool from)
        {
            var d = new float[W * H]; for (int i = 0; i < d.Length; i++) d[i] = letters[i] > 127 == from ? 0 : 9999;
            void See(int i, int x, int y, float by) { if (x >= 0 && x < W && y >= 0 && y < H) d[i] = Math.Min(d[i], d[y * W + x] + by); }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; See(i, x - 1, y, 1); See(i, x, y - 1, 1); See(i, x - 1, y - 1, 1.41f); See(i, x + 1, y - 1, 1.41f); }
            for (int y = H - 1; y >= 0; y--) for (int x = W - 1; x >= 0; x--) { int i = y * W + x; See(i, x + 1, y, 1); See(i, x, y + 1, 1); See(i, x + 1, y + 1, 1.41f); See(i, x - 1, y + 1, 1.41f); }
            return d;
        }
        private static double Fade(double v, double full, double none) => v <= full ? 1 : v >= none ? 0 : (none - v) / (none - full);

        /// Takes the letters out of the painted picture, with the flames and the glow that belong to them. Whatever else the model wrote stays behind.
        public byte[] Cut(byte[] painted)
        {
            byte[] px = Pixels(painted, out int w, out int h); if (w != W || h != H) throw new Exception("ComfyUI made a picture of another size.");
            // the background is what is at the edge
            var back = new double[3]; for (int c = 0; c < 3; c++) { var e = new List<byte>(); for (int x = 0; x < W; x += 3) { e.Add(px[x * 4 + c]); e.Add(px[((H - 1) * W + x) * 4 + c]); } for (int y = 0; y < H; y += 3) { e.Add(px[y * W * 4 + c]); e.Add(px[(y * W + W - 1) * 4 + c]); } e.Sort(); back[c] = e[e.Count / 2]; }
            var see = new double[W * H];
            for (int i = 0; i < see.Length; i++)
            {
                double a = 0; for (int c = 0; c < 3; c++) { double v = px[i * 4 + c] - back[c]; a = Math.Max(a, v < 0 ? -v / Math.Max(1, back[c]) : v / Math.Max(1, 255 - back[c]) * Math.Min(1, (255 - back[c]) / 60)); }
                see[i] = Math.Max(0, Math.Min(1, (a - .05) / .9));
            }
            float[] outside = Far(true), inside = Far(false); double unit = Math.Min(W, H) / 768.0, near = 18 * unit, reach = Math.Min(120 * unit, low * .5);
            var joined = new bool[W * H]; var next = new Queue<int>(); for (int i = 0; i < joined.Length; i++) if (outside[i] == 0) { joined[i] = true; next.Enqueue(i); }
            while (next.Count > 0)
            {
                int i = next.Dequeue(), x = i % W, y = i / W;
                void Go(int j) { if (!joined[j] && see[j] > .1 && outside[j] < reach) { joined[j] = true; next.Enqueue(j); } }
                if (x > 0) Go(i - 1); if (x < W - 1) Go(i + 1); if (y > 0) Go(i - W); if (y < H - 1) Go(i + W);
            }
            var alpha = new double[W * H]; int half = 8, tall = 8;
            for (int i = 0; i < alpha.Length; i++)
            {
                double keep = Math.Max(Fade(outside[i], near, near * 1.8), joined[i] ? Fade(outside[i], reach * .5, reach) : 0), core = 1 - Fade(inside[i], 1 * unit, 4 * unit);
                alpha[i] = Math.Max(see[i] * keep, core); if (alpha[i] > .03) { half = Math.Max(half, Math.Abs(i % W - W / 2) + 2); tall = Math.Max(tall, Math.Abs(i / W - H / 2) + 2); }
            }
            // cut evenly around the middle, so that the words stay where they were
            half = Math.Min(half, W / 2); tall = Math.Min(tall, H / 2); int nw = half * 2, nh = tall * 2;
            return Png(nw, nh, n =>
            {
                int i = (n / nw + H / 2 - tall) * W + n % nw + W / 2 - half; double a = see[i], core = 1 - Fade(inside[i], 1 * unit, 4 * unit); var o = new byte[4]; o[3] = (byte)Math.Round(alpha[i] * 255);
                for (int c = 0; c < 3; c++) { double v = px[i * 4 + 2 - c]; if (core < a && a < 1 && a > 0) { double plain = (v - (1 - a) * back[2 - c]) / a; v = v * core + plain * (1 - core); } o[c] = (byte)Math.Max(0, Math.Min(255, Math.Round(v))); }
                return o;
            }, "size " + W + " " + H);
        }

        // ---- on the page

        /// Puts the finished picture in the place of the words, exactly over them.
        public static void Put(Layer l, Pic p, string look)
        {
            Match(p.Bytes, out int w, out int h); if (l.Kind == "picture") Back(l);
            double k = w > 0 ? l.Size / Scale(l, w, h) : 0; if (k == 0) { l.Extent(out double ew, out double _); k = ew / p.Image.PixelWidth; }
            var full = p.Full(); l.Kind = "picture"; l.Image = p; l.W = l.PaintW = full.PixelWidth * k; l.H = full.PixelHeight * k; l.Look = look.Trim();
        }
        /// The words as they were before, but as large as they are now.
        public static void Back(Layer l) { if (l.PaintW > 0) l.Size *= l.W / l.PaintW; l.Kind = "text"; l.Image = null; l.PaintW = 0; }

        private const string Mark = "ItemMaker words size ";
        private static void Match(byte[] b, out int w, out int h)
        {
            w = h = 0; string head = Encoding.ASCII.GetString(b, 0, Math.Min(200, b.Length)); int at = head.IndexOf(Mark, StringComparison.Ordinal); if (at < 0) return;
            string[] n = head.Substring(at + Mark.Length).Split(' ', ';'); if (n.Length > 1 && int.TryParse(n[0], out int x) && int.TryParse(n[1], out int y)) { w = x; h = y; }
        }

        /// Writes a PNG file from red, green, blue and alpha, with a note in it.
        private static byte[] Png(int w, int h, Func<int, byte[]> dot, string note)
        {
            var raw = new byte[(w * 4 + 1) * h]; int at = 0; for (int y = 0; y < h; y++) { raw[at++] = 0; for (int x = 0; x < w; x++) { byte[] c = dot(y * w + x); for (int i = 0; i < 4; i++) raw[at++] = c[i]; } }
            uint a = 1, b = 0; foreach (byte v in raw) { a = (a + v) % 65521; b = (b + a) % 65521; }
            var zip = new MemoryStream(); zip.WriteByte(0x78); zip.WriteByte(0x01); using (var d = new DeflateStream(zip, CompressionMode.Compress, true)) d.Write(raw, 0, raw.Length); zip.Write(Four(b << 16 | a), 0, 4);
            var f = new MemoryStream(); f.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
            void Part(string name, byte[] data) { byte[] all = Encoding.ASCII.GetBytes(name).Concat(data).ToArray(); uint crc = 0xFFFFFFFF; foreach (byte v in all) { crc ^= v; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; } f.Write(Four((uint)data.Length), 0, 4); f.Write(all, 0, all.Length); f.Write(Four(~crc), 0, 4); }
            Part("IHDR", Four((uint)w).Concat(Four((uint)h)).Concat(new byte[] { 8, 6, 0, 0, 0 }).ToArray()); if (note != null) Part("tEXt", Encoding.ASCII.GetBytes("Comment\0ItemMaker words " + note + ";")); Part("IDAT", zip.ToArray()); Part("IEND", new byte[0]);
            return f.ToArray();
        }
        private static byte[] Four(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
    }
}
