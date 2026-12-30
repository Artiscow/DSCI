using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ItemMaker
{
    /// Colour pictures as they would be printed in a manga: greys made of dots, or only ink.
    /// The colours stay in the item, so a picture can get them back at any time.
    public static class Tones
    {
        public static readonly string[,] All = { { "", "In colour" }, { "dots", "Manga dots" }, { "light", "Light dots" }, { "grey", "Soft grey" }, { "ink", "Only ink" } };
        public const string Hint = "The colours are kept, so you can go back at any time.";
        internal static string Known(string s) { for (int i = 0; i < All.GetLength(0); i++) if (All[i, 0] == s) return s; return ""; }

        /// The picture as it is to be drawn. High: how high all of it is, in parts of the page's height, so that every dot on a page is as large as the next.
        internal static BitmapSource See(Pic p, string look, double high, Func<Pic, BitmapSource> full)
        {
            BitmapSource plain = full(p); if (string.IsNullOrEmpty(look)) return plain;
            // the distance between the dots is kept in steps, so that zooming does not print the picture anew every time
            int step = look == "grey" || look == "ink" ? 0 : (int)Math.Round(Math.Log(1 / (150 * Math.Max(.02, high))) / Math.Log(1.18));
            bool small = ReferenceEquals(plain, p.Image); string key = look + step + (small ? "s" : "");
            if (p.Toned == null) p.Toned = new List<KeyValuePair<string, BitmapSource>>();
            foreach (var kv in p.Toned) if (kv.Key == key) return kv.Value;
            BitmapSource b = null;
            if (small) foreach (var kv in p.Toned) if (kv.Key == look + step) b = kv.Value;
            bool fresh = b == null;
            if (fresh) { BitmapSource whole = small ? p.Full() : plain; b = Print(whole, look, Math.Pow(1.18, step)); if (small) Pic.Free(whole); }
            if (small && b.PixelHeight > plain.PixelHeight) { double k = (double)plain.PixelHeight / b.PixelHeight; BitmapSource large = b; b = new TransformedBitmap(large, new ScaleTransform(k, k)); b.Freeze(); if (fresh) Pic.Free(large); }
            while (p.Toned.Count > 2) p.Toned.RemoveAt(0);
            p.Toned.Add(new KeyValuePair<string, BitmapSource>(key, b)); return b;
        }

        /// Gap: from one dot to the next, in parts of the picture's height.
        private static BitmapSource Print(BitmapSource from, string look, double gap)
        {
            var c = new FormatConvertedBitmap(from, PixelFormats.Bgra32, null, 0); int w = c.PixelWidth, h = c.PixelHeight; var px = new byte[w * h * 4]; c.CopyPixels(px, w * 4, 0);
            // how light every spot is, with the picture's darkest as black and its lightest as white
            var lum = new float[w * h]; var count = new int[256]; int seen = 0;
            for (int i = 0; i < lum.Length; i++) { float v = (px[i * 4] * .114f + px[i * 4 + 1] * .587f + px[i * 4 + 2] * .299f) / 255; lum[i] = v; if (px[i * 4 + 3] > 40) { count[(int)(v * 255)]++; seen++; } }
            double lo = 0, hi = 1; int sum = 0; for (int i = 0; i < 256; i++) { sum += count[i]; if (sum <= seen * .015) lo = i / 255.0; if (sum <= seen * .97) hi = i / 255.0; }
            lo = Math.Min(lo, .35); hi = Math.Max(hi, .6); float a = (float)lo, k = (float)(1 / (hi - lo));
            double power = look == "light" ? .42 : look == "grey" ? .8 : .6;
            Parallel.For(0, h, y => { for (int i = y * w; i < y * w + w; i++) lum[i] = (float)Math.Pow(Math.Max(0, Math.Min(1, (lum[i] - a) * k)), power); });
            float[] soft = look == "grey" ? null : Blur(lum, w, h, Math.Max(1, (int)Math.Round(look == "ink" ? h / 90.0 : gap * h * .5)));
            // small pictures get more pixels, so that the dots stay round
            double period = gap * h; int more = look == "dots" || look == "light" ? Math.Max(1, Math.Min(4, (int)Math.Ceiling(6 / period))) : 1; while (more > 1 && Math.Max(w, h) * more > 3200) more--;
            int W = w * more, H = h * more; var to = new byte[W * H * 4]; double turn = Math.PI * 2 / (period * more) * Math.Sqrt(.5), hard = Math.Max(1.4, period * more * .42);
            Parallel.For(0, H, y =>
            {
                for (int x = 0; x < W; x++)
                {
                    double v, s = 0; int i = y / more * w + x / more;
                    if (more == 1) { v = lum[i]; if (soft != null) s = soft[i]; }
                    else { v = At(lum, w, h, (x + .5) / more - .5, (y + .5) / more - .5); s = At(soft, w, h, (x + .5) / more - .5, (y + .5) / more - .5); }
                    if (look == "ink") v = Clamp((v - Math.Min(.62, s * .55 + .16)) * 7 + .5);
                    else if (look != "grey")
                    {
                        // black stays ink and white stays paper; lines are drawn over the dots
                        double t = Clamp((s - .13) / .73), dot = t <= 0 ? 0 : t >= 1 ? 1 : Clamp((t - (.5 + .25 * (Math.Cos((x + y) * turn) + Math.Cos((x - y) * turn)))) * hard + .5);
                        double line = Clamp(1.15 - (s - v - .07) * 7), light = Clamp((v - s - .16) * 7);
                        v = Math.Max(Math.Min(dot, line), light); if (lum[i] < .1) v = Math.Min(v, lum[i]);
                    }
                    int o = (y * W + x) * 4; to[o] = to[o + 1] = to[o + 2] = (byte)Math.Round(Clamp(v) * 255); to[o + 3] = px[i * 4 + 3];
                }
            });
            BitmapSource made = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, to, W * 4); made.Freeze(); return made;
        }
        private static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
        private static double At(float[] m, int w, int h, double x, double y)
        {
            x = Math.Max(0, Math.Min(w - 1, x)); y = Math.Max(0, Math.Min(h - 1, y)); int a = (int)x, b = (int)y, c = Math.Min(w - 1, a + 1), d = Math.Min(h - 1, b + 1); double u = x - a, v = y - b;
            return (m[b * w + a] * (1 - u) + m[b * w + c] * u) * (1 - v) + (m[d * w + a] * (1 - u) + m[d * w + c] * u) * v;
        }
        private static float[] Blur(float[] m, int w, int h, int r)
        {
            var t = new float[m.Length]; var o = new float[m.Length];
            Parallel.For(0, h, y => { float s = 0; for (int x = -r; x <= r; x++) s += m[y * w + Math.Max(0, Math.Min(w - 1, x))]; for (int x = 0; x < w; x++) { t[y * w + x] = s / (r * 2 + 1); s += m[y * w + Math.Min(w - 1, x + r + 1)] - m[y * w + Math.Max(0, x - r)]; } });
            Parallel.For(0, w, x => { float s = 0; for (int y = -r; y <= r; y++) s += t[Math.Max(0, Math.Min(h - 1, y)) * w + x]; for (int y = 0; y < h; y++) { o[y * w + x] = s / (r * 2 + 1); s += t[Math.Min(h - 1, y + r + 1) * w + x] - t[Math.Max(0, y - r) * w + x]; } });
            return o;
        }
    }
}
