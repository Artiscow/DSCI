using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ItemMaker
{
    /// A TrueType or OpenType font, read straight from its file. The outlines are the same in the desktop program and in the game,
    /// nothing has to be installed, and Japanese can be set in columns.
    public class FontFile
    {
        public string Path, Name, Note = "";
        public string Id => System.IO.Path.GetFileName(Path);
        public bool Own => Note.Length == 0;

        /// The fonts that come with the mod, and what they are good for. The first three are the game's own.
        private static readonly string[,] Known =
        {
            { "DelaGothicOne-Regular.ttf", "Dela Gothic One", "the game's titles" }, { "MPLUSRounded1c-ExtraBold.ttf", "Rounded M+", "the game's menus" }, { "YuseiMagic-Regular.ttf", "Yusei Magic", "the game's marker pen" },
            { "ReggaeOne-Regular.ttf", "Reggae One", "action" }, { "RocknRollOne-Regular.ttf", "RocknRoll One", "pop" }, { "PottaOne-Regular.ttf", "Potta One", "comedy" }, { "KaiseiDecol-Bold.ttf", "Kaisei Decol", "romance" },
            { "YujiBoku-Regular.ttf", "Yuji Boku", "ink brush" }, { "HachiMaruPop-Regular.ttf", "Hachi Maru Pop", "cute" }, { "DotGothic16-Regular.ttf", "DotGothic16", "retro game" }, { "Bangers-Regular.ttf", "Bangers", "comic" },
        };
        public const string Title = "DelaGothicOne-Regular.ttf", Plain = "MPLUSRounded1c-ExtraBold.ttf", Filter = "Fonts|*.ttf;*.otf;*.ttc";

        public static string Folder = "";
        private static List<FontFile> all;
        public static List<FontFile> All
        {
            get
            {
                if (all != null) return all;
                var list = new List<FontFile>();
                if (Directory.Exists(Folder))
                    foreach (string f in Directory.GetFiles(Folder).Where(f => new[] { ".ttf", ".otf", ".ttc" }.Contains(System.IO.Path.GetExtension(f).ToLowerInvariant())))
                    {
                        int at = Enumerable.Range(0, Known.GetLength(0)).Where(i => string.Equals(Known[i, 0], System.IO.Path.GetFileName(f), StringComparison.OrdinalIgnoreCase)).DefaultIfEmpty(-1).First();
                        try { list.Add(at >= 0 ? new FontFile { Path = f, Name = Known[at, 1], Note = Known[at, 2] } : new FontFile { Path = f, Name = NameOf(f) }); } catch (Exception) { }
                    }
                int Rank(FontFile f) { for (int i = 0; i < Known.GetLength(0); i++) if (Known[i, 0].Equals(f.Id, StringComparison.OrdinalIgnoreCase)) return i; return 99; }
                return all = list.OrderBy(Rank).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();
            }
        }
        public static FontFile Get(string id) => All.FirstOrDefault(f => f.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase)) ?? All.FirstOrDefault(f => f.Id == Plain) ?? All.FirstOrDefault();

        /// Copies a font of the person's own next to the others, after a look whether it can be read.
        public static FontFile Add(string file)
        {
            var f = new FontFile { Path = file };
            try { f.Name = NameOf(file); if (f.Glyph('A') == 0 && f.Glyph('あ') == 0) throw new Exception(); f.Outline(f.Glyph(f.Glyph('A') != 0 ? 'A' : 'あ')); }
            catch (Exception) { throw new Exception(System.IO.Path.GetFileName(file) + " is not a font this app can read. Use a TTF or OTF file."); }
            Directory.CreateDirectory(Folder);
            string to = System.IO.Path.Combine(Folder, System.IO.Path.GetFileName(file));
            if (!string.Equals(System.IO.Path.GetFullPath(to), System.IO.Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase) && !File.Exists(to)) File.Copy(file, to);
            all = null;
            return Get(System.IO.Path.GetFileName(file));
        }

        // ---- the file

        private byte[] b; private Dictionary<string, int> tables;
        private int em = 1000, locFormat, metrics, glyphs; private readonly Dictionary<int, List<Seg>> done = new Dictionary<int, List<Seg>>(); private Dictionary<int, int> upright; private int cmap; private Cff cff;

        private int U8(int p) => b[p];
        private int U16(int p) => b[p] << 8 | b[p + 1];
        private int S16(int p) => (short)U16(p);
        private int U32(int p) => b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3];

        private static string NameOf(string path)
        {
            using (var s = File.OpenRead(path))
            {
                byte[] Read(long at, int n) { var x = new byte[n]; s.Position = at; int got = 0; while (got < n) { int k = s.Read(x, got, n - got); if (k <= 0) throw new IOException(); got += k; } return x; }
                int B16(byte[] x, int p) => x[p] << 8 | x[p + 1]; int B32(byte[] x, int p) => B16(x, p) << 16 | B16(x, p + 2);
                byte[] h = Read(0, 16); int at0 = h[0] == 't' ? B32(h, 12) : 0; h = Read(at0, 12); int n0 = B16(h, 4); byte[] dir = Read(at0 + 12, n0 * 16);
                for (int i = 0; i < n0; i++)
                {
                    if (Encoding.ASCII.GetString(dir, i * 16, 4) != "name") continue;
                    byte[] t = Read(B32(dir, i * 16 + 8), B32(dir, i * 16 + 12)); int n = B16(t, 2), text = B16(t, 4); string family = null, style = null, full = null; bool ja = false;
                    for (int k = 0; k < n; k++)
                    {
                        int r = 6 + k * 12; if (B16(t, r) != 3) continue;
                        string v = Encoding.BigEndianUnicode.GetString(t, text + B16(t, r + 10), B16(t, r + 8)); int id = B16(t, r + 6); bool en = B16(t, r + 4) == 0x409; if (!en && ja) continue;
                        if (id == 1 && (family == null || en)) family = v; if (id == 2 && (style == null || en)) style = v; if (id == 4 && (full == null || en)) full = v;
                    }
                    string name = full ?? family; if (name != null) return name.EndsWith(" Regular") ? name.Substring(0, name.Length - 8) : name;
                }
            }
            return System.IO.Path.GetFileNameWithoutExtension(path);
        }

        private void Open()
        {
            if (tables != null) return;
            b = File.ReadAllBytes(Path);
            int at = b[0] == 't' ? U32(12) : 0, n = U16(at + 4);
            var t = new Dictionary<string, int>();
            for (int i = 0; i < n; i++) t[Encoding.ASCII.GetString(b, at + 12 + i * 16, 4)] = U32(at + 12 + i * 16 + 8);
            em = U16(t["head"] + 18); locFormat = U16(t["head"] + 50); metrics = U16(t["hhea"] + 34); glyphs = U16(t["maxp"] + 4);
            int c = t["cmap"], best = -1;
            for (int i = 0; i < U16(c + 2); i++)
            {
                int plat = U16(c + 4 + i * 8), enc = U16(c + 6 + i * 8), o = c + U32(c + 8 + i * 8), f = U16(o);
                int score = f == 12 && (plat == 3 || plat == 0) ? 3 : f == 4 && plat == 3 && enc == 1 ? 2 : f == 4 && plat == 0 ? 1 : -1;
                if (score > best) { best = score; cmap = o; }
            }
            if (best < 0) throw new Exception("no Unicode table");
            if (t.ContainsKey("CFF ")) cff = new Cff(b, t["CFF "]); else if (!t.ContainsKey("glyf")) throw new Exception("no outlines");
            tables = t;
        }

        public int Glyph(int c)
        {
            Open();
            if (U16(cmap) == 12)
            {
                int lo = 0, hi = U32(cmap + 12) - 1;
                while (lo <= hi) { int m = (lo + hi) / 2, g = cmap + 16 + m * 12; if (c < U32(g)) hi = m - 1; else if (c > U32(g + 4)) lo = m + 1; else return U32(g + 8) + c - U32(g); }
                return 0;
            }
            if (c > 0xFFFF) return 0;
            int seg = U16(cmap + 6) / 2, ends = cmap + 14, starts = ends + seg * 2 + 2, deltas = starts + seg * 2, offsets = deltas + seg * 2;
            for (int i = 0; i < seg; i++)
            {
                if (c > U16(ends + i * 2)) continue;
                if (c < U16(starts + i * 2)) return 0;
                int r = U16(offsets + i * 2);
                if (r == 0) return (c + U16(deltas + i * 2)) & 0xFFFF;
                int g = U16(offsets + i * 2 + r + (c - U16(starts + i * 2)) * 2);
                return g == 0 ? 0 : (g + U16(deltas + i * 2)) & 0xFFFF;
            }
            return 0;
        }

        /// How far the pen moves, in parts of the font size.
        public double Advance(int glyph) { Open(); return (double)U16(tables["hmtx"] + Math.Min(glyph, metrics - 1) * 4) / em; }

        /// The form of a sign for Japanese in columns, the same one if there is no other.
        public int Upright(int glyph)
        {
            Open();
            if (upright == null)
            {
                upright = new Dictionary<int, int>();
                try { ReadVert(); } catch (Exception) { }
            }
            return upright.TryGetValue(glyph, out int v) ? v : glyph;
        }
        private void ReadVert()
        {
            if (!tables.TryGetValue("GSUB", out int g)) return;
            int features = g + U16(g + 6), lookups = g + U16(g + 8);
            for (int i = 0; i < U16(features); i++)
            {
                string tag = Encoding.ASCII.GetString(b, features + 2 + i * 6, 4); if (tag != "vert" && tag != "vrt2") continue;
                int f = features + U16(features + 6 + i * 6);
                for (int k = 0; k < U16(f + 2); k++)
                {
                    int l = lookups + U16(lookups + 2 + U16(f + 4 + k * 2) * 2), type = U16(l);
                    for (int s = 0; s < U16(l + 4); s++)
                    {
                        int t = l + U16(l + 6 + s * 2), kind = type; if (type == 7) { kind = U16(t + 2); t += U32(t + 4); }
                        if (kind != 1) continue;
                        int cov = t + U16(t + 2), index = 0;
                        void Put(int gl) { int to = U16(t) == 1 ? (gl + S16(t + 4)) & 0xFFFF : U16(t + 6 + index * 2); index++; if (!upright.ContainsKey(gl)) upright[gl] = to; }
                        if (U16(cov) == 1) for (int q = 0; q < U16(cov + 2); q++) Put(U16(cov + 4 + q * 2));
                        else for (int q = 0; q < U16(cov + 2); q++) for (int x = U16(cov + 4 + q * 6); x <= U16(cov + 6 + q * 6); x++) Put(x);
                    }
                }
            }
        }

        /// One step of an outline: M, L, Q or C, in parts of the font size, y up.
        public struct Seg { public char C; public double X1, Y1, X2, Y2, X, Y; }

        public List<Seg> Outline(int glyph)
        {
            Open();
            if (done.TryGetValue(glyph, out List<Seg> o)) return o;
            o = new List<Seg>();
            if (cff != null) cff.Draw(glyph, o); else Simple(glyph, o, 1, 0, 0, 1, 0, 0, 0);
            double k = 1.0 / em;
            for (int i = 0; i < o.Count; i++) { Seg s = o[i]; s.X1 *= k; s.Y1 *= k; s.X2 *= k; s.Y2 *= k; s.X *= k; s.Y *= k; o[i] = s; }
            return done[glyph] = o;
        }

        private void Simple(int g, List<Seg> o, double a, double bb, double c, double d, double e, double f, int deep)
        {
            if (g >= glyphs || deep > 6) return;
            int loca = tables["loca"], from = locFormat == 0 ? U16(loca + g * 2) * 2 : U32(loca + g * 4), to = locFormat == 0 ? U16(loca + g * 2 + 2) * 2 : U32(loca + g * 4 + 4);
            if (to <= from) return;
            int p = tables["glyf"] + from, n = S16(p); p += 10;
            if (n < 0)
            {
                int flags;
                do
                {
                    flags = U16(p); int child = U16(p + 2); p += 4; double dx = 0, dy = 0, x = 1, y = 0, z = 0, w = 1;
                    if ((flags & 1) != 0) { dx = S16(p); dy = S16(p + 2); p += 4; } else { dx = (sbyte)b[p]; dy = (sbyte)b[p + 1]; p += 2; }
                    if ((flags & 2) == 0) dx = dy = 0;
                    if ((flags & 8) != 0) { x = w = S16(p) / 16384.0; p += 2; } else if ((flags & 64) != 0) { x = S16(p) / 16384.0; w = S16(p + 2) / 16384.0; p += 4; }
                    else if ((flags & 128) != 0) { x = S16(p) / 16384.0; y = S16(p + 2) / 16384.0; z = S16(p + 4) / 16384.0; w = S16(p + 6) / 16384.0; p += 8; }
                    Simple(child, o, a * x + c * y, bb * x + d * y, a * z + c * w, bb * z + d * w, a * dx + c * dy + e, bb * dx + d * dy + f, deep + 1);
                } while ((flags & 32) != 0);
                return;
            }
            var ends = new int[n]; for (int i = 0; i < n; i++, p += 2) ends[i] = U16(p);
            int count = n == 0 ? 0 : ends[n - 1] + 1; p += 2 + U16(p);
            var fl = new byte[count]; for (int i = 0; i < count;) { byte v = b[p++]; fl[i++] = v; if ((v & 8) != 0) for (int r = b[p++]; r > 0 && i < count; r--) fl[i++] = v; }
            var xs = new double[count]; var ys = new double[count]; int at = 0;
            for (int i = 0; i < count; i++) { if ((fl[i] & 2) != 0) at += (fl[i] & 16) != 0 ? b[p++] : -b[p++]; else if ((fl[i] & 16) == 0) { at += S16(p); p += 2; } xs[i] = at; }
            at = 0;
            for (int i = 0; i < count; i++) { if ((fl[i] & 4) != 0) at += (fl[i] & 32) != 0 ? b[p++] : -b[p++]; else if ((fl[i] & 32) == 0) { at += S16(p); p += 2; } ys[i] = at; }
            for (int i = 0; i < count; i++) { double x = xs[i], y = ys[i]; xs[i] = a * x + c * y + e; ys[i] = bb * x + d * y + f; }
            int s0 = 0;
            foreach (int end in ends)
            {
                int m = end - s0 + 1; int S = s0; s0 = end + 1; if (m < 2) continue;
                bool On(int i) => (fl[S + i % m] & 1) != 0; double X(int i) => xs[S + i % m]; double Y(int i) => ys[S + i % m];
                int first = 0; double sx, sy;
                while (first < m && !On(first)) first++;
                if (first == m) { first = 0; sx = (X(0) + X(m - 1)) / 2; sy = (Y(0) + Y(m - 1)) / 2; first = -1; } else { sx = X(first); sy = Y(first); }
                o.Add(new Seg { C = 'M', X = sx, Y = sy });
                int i0 = first + 1, last = first + m;   // first == -1: starts between two points that are off the line
                for (int i = i0; i <= last; i++)
                {
                    if (On(i)) { o.Add(new Seg { C = 'L', X = X(i), Y = Y(i) }); continue; }
                    bool next = On(i + 1); double qx = X(i), qy = Y(i), ex, ey;
                    if (i == last) { ex = sx; ey = sy; } else if (next) { ex = X(i + 1); ey = Y(i + 1); } else { ex = (qx + X(i + 1)) / 2; ey = (qy + Y(i + 1)) / 2; }
                    o.Add(new Seg { C = 'Q', X1 = qx, Y1 = qy, X = ex, Y = ey });
                    if (next && i != last) i++;
                }
            }
        }

        /// The outlines of OpenType fonts with PostScript curves.
        private class Cff
        {
            private readonly byte[] b; private readonly int start; private readonly int[] chars, global; private readonly int[][] local; private readonly int select = -1;
            private int U16(int p) => b[p] << 8 | b[p + 1];

            public Cff(byte[] data, int at)
            {
                b = data; start = at;
                int p = at + b[at + 2]; Index(ref p); int[] tops = Index(ref p); Index(ref p); global = Index(ref p);
                Dictionary<int, double[]> top = Dict(tops[0], tops[1]);
                int q = at + (int)top[17][0]; chars = Index(ref q);
                if (top.TryGetValue(1236, out double[] fd))
                {
                    q = at + (int)fd[0]; int[] fonts = Index(ref q); local = new int[fonts.Length - 1][];
                    for (int i = 0; i + 1 < fonts.Length; i++) local[i] = Private(Dict(fonts[i], fonts[i + 1]));
                    select = at + (int)top[1237][0];
                }
                else local = new[] { Private(top) };
            }
            private int[] Private(Dictionary<int, double[]> d)
            {
                if (!d.TryGetValue(18, out double[] v)) return new int[1];
                int p = start + (int)v[1]; Dictionary<int, double[]> q = Dict(p, p + (int)v[0]);
                if (!q.TryGetValue(19, out double[] s)) return new int[1];
                int at = p + (int)s[0]; return Index(ref at);
            }
            /// Where the parts of a list start; one more at the end.
            private int[] Index(ref int p)
            {
                int n = U16(p); p += 2; if (n == 0) return new int[1];
                int size = b[p++]; var o = new int[n + 1]; int data = p + size * (n + 1) - 1;
                for (int i = 0; i <= n; i++) { int v = 0; for (int k = 0; k < size; k++) v = v << 8 | b[p++]; o[i] = data + v; }
                p = o[n]; return o;
            }
            private Dictionary<int, double[]> Dict(int p, int end)
            {
                var d = new Dictionary<int, double[]>(); var s = new List<double>();
                while (p < end)
                {
                    int v = b[p++];
                    if (v <= 21) { if (v == 12) v = 1200 + b[p++]; d[v] = s.ToArray(); s.Clear(); }
                    else if (v == 28) { s.Add((short)U16(p)); p += 2; } else if (v == 29) { s.Add(U16(p) << 16 | U16(p + 2)); p += 4; }
                    else if (v == 30) { var t = new StringBuilder(); for (bool on = true; on;) { int x = b[p++]; foreach (int h in new[] { x >> 4, x & 15 }) { if (h == 15) { on = false; break; } t.Append(h < 10 ? h.ToString() : h == 10 ? "." : h == 11 ? "E" : h == 12 ? "E-" : h == 14 ? "-" : ""); } } double.TryParse(t.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double r); s.Add(r); }
                    else if (v <= 246) s.Add(v - 139); else if (v <= 250) s.Add((v - 247) * 256 + b[p++] + 108); else if (v <= 254) s.Add(-(v - 251) * 256 - b[p++] - 108);
                }
                return d;
            }
            private int Font(int g)
            {
                if (select < 0) return 0;
                if (b[select] == 0) return b[select + 1 + g];
                int n = U16(select + 1); for (int i = 0; i < n; i++) if (g < U16(select + 6 + i * 3)) return b[select + 5 + i * 3];
                return 0;
            }

            public void Draw(int g, List<Seg> o)
            {
                if (g + 1 >= chars.Length) return;
                int[] subs = local[Math.Min(Font(g), local.Length - 1)]; var s = new List<double>(); double x = 0, y = 0; int stems = 0; bool ended = false; int Bias(int[] i) => i.Length - 1 < 1240 ? 107 : i.Length - 1 < 33900 ? 1131 : 32768;
                void Move(double dx, double dy) { x += dx; y += dy; o.Add(new Seg { C = 'M', X = x, Y = y }); }
                void Line(double dx, double dy) { x += dx; y += dy; o.Add(new Seg { C = 'L', X = x, Y = y }); }
                void Curve(double a, double bb, double c, double d, double e, double f) { double x1 = x + a, y1 = y + bb, x2 = x1 + c, y2 = y1 + d; x = x2 + e; y = y2 + f; o.Add(new Seg { C = 'C', X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, X = x, Y = y }); }
                void Run(int p, int end, int deep)
                {
                    while (p < end && !ended)
                    {
                        int v = b[p++];
                        if (v >= 32 || v == 28)
                        {
                            if (v == 28) { s.Add((short)U16(p)); p += 2; } else if (v <= 246) s.Add(v - 139); else if (v <= 250) s.Add((v - 247) * 256 + b[p++] + 108); else if (v <= 254) s.Add(-(v - 251) * 256 - b[p++] - 108);
                            else { s.Add((U16(p) << 16 | U16(p + 2)) / 65536.0); p += 4; }
                            continue;
                        }
                        int n = s.Count, i = 0;
                        switch (v)
                        {
                            case 1: case 3: case 18: case 23: stems += n / 2; break;
                            case 19: case 20: stems += n / 2; p += (stems + 7) / 8; break;
                            case 21: Move(s[n - 2], s[n - 1]); break;
                            case 22: Move(s[n - 1], 0); break;
                            case 4: Move(0, s[n - 1]); break;
                            case 5: for (; i + 1 < n; i += 2) Line(s[i], s[i + 1]); break;
                            case 6: case 7: { bool h = v == 6; for (; i < n; i++, h = !h) if (h) Line(s[i], 0); else Line(0, s[i]); break; }
                            case 8: for (; i + 5 < n; i += 6) Curve(s[i], s[i + 1], s[i + 2], s[i + 3], s[i + 4], s[i + 5]); break;
                            case 24: for (; i + 7 < n; i += 6) Curve(s[i], s[i + 1], s[i + 2], s[i + 3], s[i + 4], s[i + 5]); Line(s[i], s[i + 1]); break;
                            case 25: for (; i + 7 < n; i += 2) Line(s[i], s[i + 1]); Curve(s[i], s[i + 1], s[i + 2], s[i + 3], s[i + 4], s[i + 5]); break;
                            case 26: { double d = 0; if (n % 4 == 1) d = s[i++]; for (; i + 3 < n; i += 4) { Curve(d, s[i], s[i + 1], s[i + 2], 0, s[i + 3]); d = 0; } break; }
                            case 27: { double d = 0; if (n % 4 == 1) d = s[i++]; for (; i + 3 < n; i += 4) { Curve(s[i], d, s[i + 1], s[i + 2], s[i + 3], 0); d = 0; } break; }
                            case 30: case 31:
                            {
                                bool h = v == 31;
                                for (; i + 3 < n; i += 4, h = !h) { double last = n - i == 5 ? s[i + 4] : 0; if (h) Curve(s[i], 0, s[i + 1], s[i + 2], last, s[i + 3]); else Curve(0, s[i], s[i + 1], s[i + 2], s[i + 3], last); }
                                break;
                            }
                            case 10: case 29:
                            {
                                int[] set = v == 10 ? subs : global; int k = (int)s[n - 1] + Bias(set); s.RemoveAt(n - 1);
                                if (k >= 0 && k + 1 < set.Length && deep < 10) Run(set[k], set[k + 1], deep + 1);
                                continue;
                            }
                            case 11: return;
                            case 14: ended = true; break;
                            case 12:
                            {
                                int w = b[p++];
                                if (w == 35) { Curve(s[0], s[1], s[2], s[3], s[4], s[5]); Curve(s[6], s[7], s[8], s[9], s[10], s[11]); }
                                else if (w == 34) { Curve(s[0], 0, s[1], s[2], s[3], 0); Curve(s[4], 0, s[5], -s[2], s[6], 0); }
                                else if (w == 36) { Curve(s[0], s[1], s[2], s[3], s[4], 0); Curve(s[5], 0, s[6], s[7], s[8], -(s[1] + s[3] + s[7])); }
                                else if (w == 37) { double dx = s[0] + s[2] + s[4] + s[6] + s[8], dy = s[1] + s[3] + s[5] + s[7] + s[9]; bool h = Math.Abs(dx) > Math.Abs(dy); Curve(s[0], s[1], s[2], s[3], s[4], s[5]); Curve(s[6], s[7], s[8], s[9], h ? s[10] : -dx, h ? -dy : s[10]); }
                                break;
                            }
                        }
                        s.Clear();
                    }
                }
                Run(chars[g], chars[g + 1], 0);
            }
        }
    }

    /// Words as an outline, set in lines or in columns.
    public class Lettering
    {
        public string Path = "";                       // in parts of the font size, around the middle of what is visible
        public double Width, Height;

        private static readonly Dictionary<string, Lettering> made = new Dictionary<string, Lettering>();

        public static Lettering Of(string text, string font, bool columns, double spacing, int align)
        {
            string key = font + "|" + columns + "|" + spacing.ToString("0.###", CultureInfo.InvariantCulture) + "|" + align + "|" + text;
            if (made.TryGetValue(key, out Lettering l)) return l;
            if (made.Count > 300) made.Clear();
            return made[key] = Set(text ?? "", FontFile.Get(font), columns, spacing, align);
        }

        private struct Sign { public FontFile Font; public int Glyph; public int Char; }

        private static List<Sign> Signs(string s, FontFile font)
        {
            var l = new List<Sign>(); if (font == null) return l;
            for (int i = 0; i < s.Length; i++)
            {
                int c = char.IsHighSurrogate(s[i]) && i + 1 < s.Length ? char.ConvertToUtf32(s[i], s[++i]) : s[i];
                FontFile f = font; int g = f.Glyph(c);
                if (g == 0 && c > 32) foreach (FontFile o in FontFile.All.Where(x => !x.Own)) { int k = o.Glyph(c); if (k != 0) { f = o; g = k; break; } }
                if (g != 0 || c == ' ') l.Add(new Sign { Font = f, Glyph = g, Char = c });
            }
            return l;
        }
        public static bool Asian(int c) => c >= 0x2E80;
        /// Signs that lie down in columns when the font has no form of its own for that.
        private const string Lying = "ー〜～―…‥（）「」『』【】〈〉《》［］｛｝：；＝－";

        private static Lettering Set(string text, FontFile font, bool columns, double spacing, int align)
        {
            var o = new StringBuilder("F1"); double l = 1e9, t = 1e9, r = -1e9, b = -1e9;
            var rows = text.Replace("\r", "").Split('\n').Select(x => Signs(x, font)).ToArray();
            var pen = new List<(FontFile.Seg s, double x, double y, bool lie)>();
            void Put(Sign s, int glyph, double x, double y, bool lie, double squeeze = 1)
            {
                foreach (FontFile.Seg q in s.Font.Outline(glyph)) { FontFile.Seg k = q; if (squeeze != 1) { k.X *= squeeze; k.X1 *= squeeze; k.X2 *= squeeze; } pen.Add((k, x, y, lie)); }
            }
            double Wide(Sign s) => s.Glyph == 0 ? .3 : s.Font.Advance(s.Glyph);
            if (!columns)
            {
                double[] widths = rows.Select(x => x.Sum(s => Wide(s) + spacing)).ToArray(); double all = widths.DefaultIfEmpty(0).Max();
                for (int i = 0; i < rows.Length; i++)
                {
                    double x = align == 1 ? 0 : align == 2 ? all - widths[i] : (all - widths[i]) / 2;
                    foreach (Sign s in rows[i]) { Put(s, s.Glyph, x, i * 1.12, false); x += Wide(s) + spacing; }
                }
            }
            else
            {
                double Long(List<Sign> row, bool draw, double cx, double y)
                {
                    for (int i = 0; i < row.Count;)
                    {
                        Sign s = row[i];
                        if (Asian(s.Char))
                        {
                            if (draw)
                            {
                                int v = s.Font.Upright(s.Glyph); double a = s.Font.Advance(s.Glyph);
                                if (v == s.Glyph && (Lying.IndexOf((char)s.Char) >= 0 || "、。，．".IndexOf((char)s.Char) >= 0))
                                {
                                    // no form of its own: placed by its ink
                                    double x0 = 9, x1 = -9, y0 = 9, y1 = -9; foreach (FontFile.Seg q in s.Font.Outline(v)) { x0 = Math.Min(x0, q.X); x1 = Math.Max(x1, q.X); y0 = Math.Min(y0, q.Y); y1 = Math.Max(y1, q.Y); }
                                    double mx0 = (x0 + x1) / 2, my0 = (y0 + y1) / 2; char ch = (char)s.Char;
                                    if ("、。，．".IndexOf(ch) >= 0) Put(s, v, cx + .3 - mx0, y + .2 + my0, false);
                                    else { bool opens = "（「『【〈《［｛".IndexOf(ch) >= 0, shuts = "）」』】〉》］｝".IndexOf(ch) >= 0; Put(s, v, cx + (ch == '「' || ch == '『' ? .2 : ch == '」' || ch == '』' ? -.2 : 0) - my0, y + (opens ? .75 : shuts ? .25 : .5) - mx0, true); }
                                }
                                else if (v == s.Glyph && "ぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ".IndexOf((char)s.Char) >= 0) Put(s, s.Glyph, cx - a / 2 + .1, y + .88 - .1, false);
                                else Put(s, v, cx - a / 2, y + .88, false);
                            }
                            y += 1 + spacing; i++; continue;
                        }
                        int j = i; while (j < row.Count && !Asian(row[j].Char)) j++;
                        List<Sign> run = row.GetRange(i, j - i); i = j;
                        double w = run.Sum(Wide);
                        if (run.Count <= 2 && run.All(k => k.Char >= '0' && k.Char <= '9' || k.Char == '!' || k.Char == '?') )
                        {
                            double k = Math.Min(1, 1 / w), x = cx - w * k / 2;   // two digits stand side by side
                            foreach (Sign d in run) { if (draw) Put(d, d.Glyph, x, y + .86, false, k); x += Wide(d) * k; }
                            y += 1 + spacing; continue;
                        }
                        foreach (Sign d in run) { if (draw) Put(d, d.Glyph, cx - .36, y, true); y += Wide(d) + spacing; }
                    }
                    return y;
                }
                double[] longs = rows.Select(x => Long(x, false, 0, 0)).ToArray(); double most = longs.DefaultIfEmpty(0).Max();
                for (int i = 0; i < rows.Length; i++) Long(rows[i], true, -i * 1.15, align == 0 && rows.Length > 1 ? 0 : align == 2 ? most - longs[i] : 0);
            }
            // lie: turned a quarter to the right around the start of the sign on its line
            (double, double) P(double x, double y, double ox, double oy, bool lie) => lie ? (ox + y, oy + x) : (ox + x, oy - y);
            foreach (var (s, x, y, lie) in pen) { var (px, py) = P(s.X, s.Y, x, y, lie); l = Math.Min(l, px); r = Math.Max(r, px); t = Math.Min(t, py); b = Math.Max(b, py); }
            if (pen.Count == 0) return new Lettering { Width = .5, Height = 1 };
            double mx = (l + r) / 2, my = (t + b) / 2; bool open = false;
            // a hundred times larger, so that few digits are enough
            string N(double v) => (v * 100).ToString("0.##", CultureInfo.InvariantCulture);
            foreach (var (s, x, y, lie) in pen)
            {
                void Two(double u, double v) { var (px, py) = P(u, v, x, y, lie); o.Append(N(px - mx)).Append(' ').Append(N(py - my)).Append(' '); }
                if (s.C == 'M') { if (open) o.Append('Z'); open = true; }
                o.Append(s.C); if (s.C == 'Q' || s.C == 'C') Two(s.X1, s.Y1); if (s.C == 'C') Two(s.X2, s.Y2); Two(s.X, s.Y);
            }
            return new Lettering { Path = o.Append('Z').ToString(), Width = r - l, Height = b - t };
        }
    }
}
