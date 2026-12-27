using System;
using System.Collections.Generic;
using System.Linq;

namespace CustomItems.Shared
{
    /// The decorations there are, with their usual height (metres), price (yen) and share in the shop's looks.
    public class DecorKind
    {
        public string Id, Mount;
        public string Surface;       // "floor" or "walls": covers a room, with one picture beside the other
        public double Height, MaxHeight, Appeal;
        public int Price;
        public static readonly DecorKind[] All =
        {
            new DecorKind { Id = "poster_framed", Mount = "wall", Height = .77, MaxHeight = 2, Price = 2400, Appeal = 1 },
            new DecorKind { Id = "poster", Mount = "wall", Height = .77, MaxHeight = 2, Price = 800, Appeal = .5 },
            new DecorKind { Id = "poster_hanging", Mount = "ceiling", Height = .65, MaxHeight = 1.2, Price = 1800, Appeal = 1 },
            new DecorKind { Id = "cutout", Mount = "floor", Height = 1.7, MaxHeight = 2.2, Price = 12000, Appeal = 2.5 },
            new DecorKind { Id = "floor_sticker", Mount = "flat", Height = .6, MaxHeight = 3, Price = 600, Appeal = .3 },
            new DecorKind { Id = "prop", Mount = "floor", Height = .8, MaxHeight = 2.3, Price = 9000, Appeal = 2 },
            new DecorKind { Id = "floor", Mount = "room", Surface = "floor", Height = 1, MaxHeight = 4, Price = 20000 },
            new DecorKind { Id = "wallpaper", Mount = "room", Surface = "walls", Height = 1, MaxHeight = 4, Price = 15000 },
        };
        public static DecorKind Get(string id) => All.FirstOrDefault(k => k.Id == (id ?? "").Trim().ToLowerInvariant());
        public const double MaxWidth = 3, Wire = .12;
        public const double FigureHeight = .25, FigureMax = .4, FigureWidth = .3;

        /// Height and width of a picture shown `height` metres high, made smaller when it would get too wide or too high.
        public void Size(double height, double aspect, out double w, out double h)
        {
            h = Math.Min(MaxHeight, Math.Max(.05, height > 0 ? height : Height));
            w = h * aspect;
            double max = Surface != null ? 12 : MaxWidth;
            if (w > max) { w = max; h = w / aspect; }
        }
    }

    /// The outline of a picture with a see-through background, as a flat shape to cut out of card.
    public class Outline
    {
        public double[] X, Y;      // 0..1 across the picture, Y down; may reach a little outside it. Runs clockwise on screen.
        public int[] Tri;

        public static Outline Rect() => new Outline { X = new double[] { 0, 1, 1, 0 }, Y = new double[] { 0, 0, 1, 1 }, Tri = new[] { 0, 1, 2, 0, 2, 3 } };

        /// How large the alpha picture handed to Trace should be.
        public static void Grid(int w, int h, out int gw, out int gh)
        {
            double k = Math.Min(1, 240.0 / Math.Max(w, h));
            gw = Math.Max(2, (int)Math.Round(w * k)); gh = Math.Max(2, (int)Math.Round(h * k));
        }

        /// alpha: gw x gh values, first row at the top. Holes are filled, and of several separate pieces only the largest stays.
        public static Outline Trace(byte[] alpha, int gw, int gh)
        {
            if (alpha.Count(a => a > 128) > alpha.Length * .995) return Rect();
            const int edge = 3, pad = edge + 3;
            int w = gw + pad * 2, h = gh + pad * 2;
            var on = new bool[w * h];
            for (int y = 0; y < gh; y++)
                for (int x = 0; x < gw; x++)
                    if (alpha[y * gw + x] > 100)
                        for (int dy = -edge; dy <= edge; dy++)
                            for (int dx = -edge; dx <= edge; dx++)
                                if (dx * dx + dy * dy <= edge * edge + 1) on[(y + pad + dy) * w + x + pad + dx] = true;

            int[] piece = Pieces(on, w, h, out int[] sizes);
            if (sizes.Length == 0) return Rect();
            int best = Array.IndexOf(sizes, sizes.Max());
            var off = new bool[w * h];
            for (int i = 0; i < off.Length; i++) off[i] = piece[i] != best;
            int[] ground = Pieces(off, w, h, out _);
            int outside = ground[0];

            // Slightly blurred, then followed along the half-way line: the edge comes out smooth.
            var f = new double[w * h];
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    double s = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) s += (ground[(y + dy) * w + x + dx] == outside ? 0 : 1) * (dx == 0 ? 2 : 1) * (dy == 0 ? 2 : 1);
                    f[y * w + x] = s / 16;
                }
            List<double[]> loop = Loops(f, w, h, .5).OrderByDescending(l => l.Count).FirstOrDefault();
            if (loop == null || loop.Count < 3) return Rect();
            loop = Simplify(loop, .3);
            if (loop.Count < 3) return Rect();
            double area = 0;
            for (int i = 0; i < loop.Count; i++) { var a = loop[i]; var b = loop[(i + 1) % loop.Count]; area += a[0] * b[1] - b[0] * a[1]; }
            if (area < 0) loop.Reverse();
            return new Outline { X = loop.Select(p => (p[0] + .5 - pad) / gw).ToArray(), Y = loop.Select(p => (p[1] + .5 - pad) / gh).ToArray(), Tri = Fill(loop) };
        }

        internal static int[] Pieces(bool[] on, int w, int h, out int[] sizes)
        {
            var id = new int[on.Length];
            for (int i = 0; i < id.Length; i++) id[i] = -1;
            var all = new List<int>();
            var todo = new Stack<int>();
            for (int s = 0; s < on.Length; s++)
            {
                if (!on[s] || id[s] >= 0) continue;
                int n = 0;
                id[s] = all.Count; todo.Push(s);
                while (todo.Count > 0)
                {
                    int i = todo.Pop(), x = i % w;
                    n++;
                    foreach (int j in new[] { x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, i - w, i + w })
                        if (j >= 0 && j < on.Length && on[j] && id[j] < 0) { id[j] = all.Count; todo.Push(j); }
                }
                all.Add(n);
            }
            sizes = all.ToArray();
            return id;
        }

        /// Marching squares: every line along which f passes `level`. Points sit on the grid lines, so each belongs to exactly two pieces.
        internal static List<List<double[]>> Loops(double[] f, int w, int h, double level)
        {
            var next = new Dictionary<int, int>();
            var at = new Dictionary<int, double[]>();
            int Point(int x, int y, bool down)
            {
                int key = (y * w + x) * 2 + (down ? 1 : 0);
                if (!at.ContainsKey(key))
                {
                    double a = f[y * w + x], b = down ? f[(y + 1) * w + x] : f[y * w + x + 1], t = (level - a) / (b - a);
                    at[key] = down ? new[] { x, y + t } : new[] { x + t, (double)y };
                }
                return key;
            }
            for (int y = 0; y < h - 1; y++)
                for (int x = 0; x < w - 1; x++)
                {
                    bool a = f[y * w + x] > level, b = f[y * w + x + 1] > level, c = f[(y + 1) * w + x + 1] > level, d = f[(y + 1) * w + x] > level;
                    int k = (a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0) | (d ? 8 : 0);
                    if (k == 0 || k == 15) continue;
                    int T() => Point(x, y, false); int B() => Point(x, y + 1, false); int L() => Point(x, y, true); int R() => Point(x + 1, y, true);
                    // from -> to with the filled side always on the same hand
                    switch (k)
                    {
                        case 1: next[L()] = T(); break;
                        case 2: next[T()] = R(); break;
                        case 3: next[L()] = R(); break;
                        case 4: next[R()] = B(); break;
                        case 5: next[L()] = T(); next[R()] = B(); break;
                        case 6: next[T()] = B(); break;
                        case 7: next[L()] = B(); break;
                        case 8: next[B()] = L(); break;
                        case 9: next[B()] = T(); break;
                        case 10: next[T()] = R(); next[B()] = L(); break;
                        case 11: next[B()] = R(); break;
                        case 12: next[R()] = L(); break;
                        case 13: next[R()] = T(); break;
                        case 14: next[T()] = L(); break;
                    }
                }
            var all = new List<List<double[]>>();
            var used = new HashSet<int>();
            foreach (int start in next.Keys.ToList())
            {
                var loop = new List<double[]>();
                for (int k = start; used.Add(k); k = next[k]) { loop.Add(at[k]); if (!next.ContainsKey(k)) break; }
                if (loop.Count > 2) all.Add(loop);
            }
            return all;
        }

        internal static List<double[]> Simplify(List<double[]> p, double tolerance)
        {
            int far = 0;
            double most = -1;
            for (int i = 0; i < p.Count; i++) { double d = Math.Pow(p[i][0] - p[0][0], 2) + Math.Pow(p[i][1] - p[0][1], 2); if (d > most) { most = d; far = i; } }
            var keep = new bool[p.Count + 1];
            var q = new List<double[]>(p) { p[0] };
            keep[0] = keep[far] = true;
            var todo = new Stack<int[]>();
            todo.Push(new[] { 0, far }); todo.Push(new[] { far, p.Count });
            while (todo.Count > 0)
            {
                int[] r = todo.Pop();
                double[] a = q[r[0]], b = q[r[1]];
                double dx = b[0] - a[0], dy = b[1] - a[1], len = Math.Sqrt(dx * dx + dy * dy), worst = tolerance;
                int at = -1;
                for (int i = r[0] + 1; i < r[1]; i++)
                {
                    double d = len < 1e-9 ? Math.Sqrt(Math.Pow(q[i][0] - a[0], 2) + Math.Pow(q[i][1] - a[1], 2)) : Math.Abs((q[i][0] - a[0]) * dy - (q[i][1] - a[1]) * dx) / len;
                    if (d > worst) { worst = d; at = i; }
                }
                if (at < 0) continue;
                keep[at] = true;
                todo.Push(new[] { r[0], at }); todo.Push(new[] { at, r[1] });
            }
            return p.Where((x, i) => keep[i]).ToList();
        }

        /// Ear clipping.
        private static int[] Fill(List<double[]> p)
        {
            var tri = new List<int>();
            List<int> left = Enumerable.Range(0, p.Count).ToList();
            double Cross(int a, int b, int c) => (p[b][0] - p[a][0]) * (p[c][1] - p[a][1]) - (p[b][1] - p[a][1]) * (p[c][0] - p[a][0]);
            while (left.Count > 3)
            {
                int ear = -1;
                for (int i = 0; i < left.Count && ear < 0; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Cross(a, b, c) <= 1e-12) continue;
                    if (!left.Any(k => k != a && k != b && k != c && Cross(a, b, k) >= 0 && Cross(b, c, k) >= 0 && Cross(c, a, k) >= 0)) ear = i;
                }
                if (ear < 0) { left.RemoveAt(0); continue; }   // only a line is left over here
                tri.Add(left[(ear + left.Count - 1) % left.Count]); tri.Add(left[ear]); tri.Add(left[(ear + 1) % left.Count]);
                left.RemoveAt(ear);
            }
            tri.AddRange(left);
            return tri.ToArray();
        }
    }
}
