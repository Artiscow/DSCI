using System;
using System.Collections.Generic;
using System.IO;

namespace ItemMaker
{
    /// One of the pictures of a moving WebP or GIF: its place, how long it stays, and what becomes of it before the next one.
    public class Part
    {
        public int X, Y, W, H;
        public int Time;            // milliseconds
        public bool Over;           // what is below shows through its see-through parts
        public int After;           // 0 it stays, 1 its place becomes see-through, 2 its place becomes what it was before
        public int Clear = -1;      // GIF: the colour that is see-through
        internal int From, To;      // in the file
    }

    /// Arrays that serve one picture after another, so that playing them leaves little to clean up. For one thread at a time.
    /// They may be longer than was asked for, and still hold what was in them.
    public class Room
    {
        private readonly byte[][] bytes = new byte[5][]; private readonly int[][] ints = new int[2][];
        internal byte[] Bytes(int which, int size) => bytes[which] != null && bytes[which].Length >= size ? bytes[which] : bytes[which] = new byte[size];
        internal int[] Ints(int which, int size) => ints[which] != null && ints[which].Length >= size ? ints[which] : ints[which] = new int[size];
    }

    /// Reads WebP pictures (RFC 9649, RFC 6386): with and without loss, with see-through parts, and moving ones.
    /// Neither the game nor Windows' older classes know the format.
    public static class WebP
    {
        private const long Most = 150000000;   // pixels

        public static bool Is(byte[] b) => b.Length > 20 && Tag(b, 0) == "RIFF" && Tag(b, 8) == "WEBP";

        /// Its beginning says that it moves, and it is not too large to play.
        public static bool Moves(byte[] b) => Is(b) && b.Length > 30 && Tag(b, 12) == "VP8X" && (b[20] & 2) != 0 && Math.Max(Three(b, 24), Three(b, 27)) < Pic.MaxSide;

        /// Rows from the top, 4 bytes each: blue, green, red, alpha. Of a moving one, the first picture. Works on any thread.
        public static byte[] Read(byte[] b, out int w, out int h)
        {
            try { return Whole(b, out w, out h); }
            catch (IndexOutOfRangeException) { throw new InvalidDataException("the WebP picture is damaged"); }
        }
        private static byte[] Whole(byte[] b, out int w, out int h)
        {
            if (!Is(b)) throw new InvalidDataException("not a WebP picture");
            w = h = 0; int end = (int)Math.Min(b.Length, 8 + (long)(uint)Int(b, 4));
            for (int at = 12; at + 8 <= end; at = Next(b, at, end))
            {
                string tag = Tag(b, at); int data = at + 8;
                if (tag == "VP8X") { Need(data + 10 <= end); w = 1 + Three(b, data + 4); h = 1 + Three(b, data + 7); Need((long)w * h <= Most); }
                else if (tag == "ANMF")
                {
                    Need(w > 0 && data + 16 <= Next(b, at, end));
                    byte[] part = Frame(b, data + 16, Next(b, at, end), new Room(), out int pw, out int ph), all = new byte[w * h * 4]; int x = 2 * Three(b, data), y = 2 * Three(b, data + 3);
                    Need(x + pw <= w && y + ph <= h);
                    for (int row = 0; row < ph; row++) Buffer.BlockCopy(part, row * pw * 4, all, ((y + row) * w + x) * 4, pw * 4);
                    return all;
                }
                else if (tag == "ALPH" || tag == "VP8 " || tag == "VP8L") return Frame(b, at, end, new Room(), out w, out h);
            }
            throw new InvalidDataException("there is no picture in it");
        }

        /// The pictures of a moving one, without unpacking them. None when it stands still.
        public static List<Part> Parts(byte[] b, out int w, out int h)
        {
            try
            {
                Need(Is(b)); w = h = 0; int end = (int)Math.Min(b.Length, 8 + (long)(uint)Int(b, 4)); var all = new List<Part>();
                for (int at = 12; at + 8 <= end; at = Next(b, at, end))
                {
                    string tag = Tag(b, at); int data = at + 8;
                    if (tag == "VP8X") { w = 1 + Three(b, data + 4); h = 1 + Three(b, data + 7); Need((long)w * h <= Most); }
                    if (tag != "ANMF") continue;
                    int to = Next(b, at, end); Need(data + 16 <= to); int how = b[data + 15];
                    var p = new Part { X = 2 * Three(b, data), Y = 2 * Three(b, data + 3), W = 1 + Three(b, data + 6), H = 1 + Three(b, data + 9), Time = Three(b, data + 12), Over = (how & 2) == 0, After = how & 1, From = data + 16, To = to };
                    Need(p.X + p.W <= w && p.Y + p.H <= h); all.Add(p);
                }
                return all;
            }
            catch (IndexOutOfRangeException) { throw new InvalidDataException("the WebP picture is damaged"); }
        }
        /// One of them by itself, in the same order of rows and colours as Read. It is only there until the room is used again.
        public static byte[] Read(byte[] b, Part p, Room room)
        {
            try { byte[] px = Frame(b, p.From, p.To, room, out int w, out int h); Need(w == p.W && h == p.H); return px; }
            catch (IndexOutOfRangeException) { throw new InvalidDataException("the WebP picture is damaged"); }
        }

        /// How large the picture is, without unpacking it. Fails when a part of the file is missing.
        public static void Size(byte[] b, out int w, out int h)
        {
            try
            {
                Need(Is(b)); w = h = 0; int end = (int)Math.Min(b.Length, 8 + (long)(uint)Int(b, 4));
                for (int at = 12; at + 8 <= end; at = Next(b, at, end))
                {
                    string tag = Tag(b, at); int data = at + 8; Next(b, at, end);
                    if (tag == "VP8X") { w = 1 + Three(b, data + 4); h = 1 + Three(b, data + 7); }
                    else if (tag == "ANMF") { Need(w > 0); return; }
                    else if (tag == "VP8L") { Need(b[data] == 0x2F); int v = Int(b, data + 1); w = (v & 0x3FFF) + 1; h = (v >> 14 & 0x3FFF) + 1; return; }
                    else if (tag == "VP8 ") { Need(b[data + 3] == 0x9D && b[data + 4] == 1 && b[data + 5] == 0x2A); w = (b[data + 6] | b[data + 7] << 8) & 0x3FFF; h = (b[data + 8] | b[data + 9] << 8) & 0x3FFF; Need(w > 0 && h > 0); return; }
                }
            }
            catch (IndexOutOfRangeException) { }
            throw new InvalidDataException("the WebP picture is damaged");
        }

        /// One picture: its see-through parts, when they are apart, and its colours.
        private static byte[] Frame(byte[] b, int at, int end, Room room, out int w, out int h)
        {
            int clear = -1, clearEnd = 0;
            for (; at + 8 <= end; at = Next(b, at, end))
            {
                string tag = Tag(b, at); int data = at + 8, stop = data + Int(b, at + 4); Need(stop >= data && stop <= end);
                if (tag == "ALPH") { clear = data; clearEnd = stop; }
                if (tag == "VP8L") return new Lossless(b, data, stop, room).Picture(out w, out h);
                if (tag != "VP8 ") continue;
                byte[] px = new Lossy(b, data, stop, room).Picture(out w, out h);
                if (clear >= 0) Clear(b, clear, clearEnd, room, px, w, h);
                return px;
            }
            throw new InvalidDataException("there is no picture in it");
        }

        /// The see-through parts of a picture with loss.
        private static void Clear(byte[] b, int at, int end, Room room, byte[] px, int w, int h)
        {
            Need(at < end); int how = b[at] & 3, filter = b[at] >> 2 & 3; at++;
            int size = w * h; byte[] a = room.Bytes(4, size);
            if (how == 0) { Need(at + size <= end); Buffer.BlockCopy(b, at, a, 0, size); }
            else { Need(how == 1); int[] from = new Lossless(b, at, end, room).Bare(w, h); for (int i = 0; i < size; i++) a[i] = (byte)(from[i] >> 8); }
            if (filter > 0)
                for (int y = 0, i = 0; y < h; y++)
                    for (int x = 0; x < w; x++, i++)
                    {
                        int left = x > 0 ? a[i - 1] : 0, up = y > 0 ? a[i - w] : 0;
                        a[i] += (byte)(x == 0 ? up : y == 0 || filter == 1 ? left : filter == 2 ? up : Byte(left + up - a[i - w - 1]));
                    }
            for (int i = 0; i < size; i++) px[i * 4 + 3] = a[i];
        }

        private static string Tag(byte[] b, int at) => new string(new[] { (char)b[at], (char)b[at + 1], (char)b[at + 2], (char)b[at + 3] });
        private static int Int(byte[] b, int at) => b[at] | b[at + 1] << 8 | b[at + 2] << 16 | b[at + 3] << 24;
        private static int Three(byte[] b, int at) => b[at] | b[at + 1] << 8 | b[at + 2] << 16;
        /// Where the next part of the file begins.
        private static int Next(byte[] b, int at, int end) { int size = Int(b, at + 4); Need(size >= 0 && size <= end - at - 8); return at + 8 + size + (size & 1); }
        private static void Need(bool fine) { if (!fine) throw new InvalidDataException("the WebP picture is damaged"); }
        private static int Byte(int v) => v < 0 ? 0 : v > 255 ? 255 : v;

        // ---- without loss

        private class Lossless
        {
            private readonly byte[] b; private readonly int end; private readonly Room room; private int at, have; private ulong bits;
            public Lossless(byte[] b, int from, int to, Room room) { this.b = b; at = from; end = to; this.room = room; }

            /// The lowest bits of the file come first.
            private int Bits(int n) { if (n == 0) return 0; Fill(); int v = (int)(bits & (1UL << n) - 1); bits >>= n; have -= n; return v; }
            private void Fill()
            {
                while (have <= 48) { if (at < end) bits |= (ulong)b[at] << have; else Need(at < end + 8); at++; have += 8; }   // a few bits beyond the end are asked for ahead of time
            }

            public byte[] Picture(out int w, out int h)
            {
                Need(Bits(8) == 0x2F); w = Bits(14) + 1; h = Bits(14) + 1; Bits(1); Need(Bits(3) == 0 && (long)w * h <= Most);
                int size = w * h * 4; int[] px = Bare(w, h); byte[] to = room.Bytes(0, size); Buffer.BlockCopy(px, 0, to, 0, size); return to;
            }

            private class Step { public int Kind, Bits, Width; public int[] Data; }

            /// The pixels as alpha, red, green, blue from the highest byte down.
            public int[] Bare(int w, int h)
            {
                var steps = new Step[4]; int count = 0, seen = 0, width = w;
                while (Bits(1) == 1)
                {
                    int kind = Bits(2); Need((seen & 1 << kind) == 0); seen |= 1 << kind; var s = steps[count++] = new Step { Kind = kind, Width = width };
                    if (kind < 2) { s.Bits = Bits(3) + 2; s.Data = Image(Part(width, s.Bits), Part(h, s.Bits), false); }
                    else if (kind == 3)
                    {
                        int colours = Bits(8) + 1; s.Data = Image(colours, 1, false);
                        for (int i = 1; i < colours; i++) s.Data[i] = Add(s.Data[i], s.Data[i - 1]);
                        s.Bits = colours <= 2 ? 3 : colours <= 4 ? 2 : colours <= 16 ? 1 : 0; width = Part(width, s.Bits);
                    }
                }
                int[] px = Image(width, h, true);
                while (count > 0)
                {
                    Step s = steps[--count];
                    if (s.Kind == 0) Guess(px, s.Width, h, s); else if (s.Kind == 1) Cross(px, s.Width, h, s); else if (s.Kind == 3) px = Colours(px, s.Width, h, s);
                    else for (int i = 0; i < s.Width * h; i++) { int c = px[i], g = c >> 8 & 255; px[i] = c & unchecked((int)0xFF00FF00) | (c & 0xFF00FF) + (g << 16 | g) & 0xFF00FF; }
                }
                return px;
            }
            private static int Part(int size, int bits) => size + (1 << bits) - 1 >> bits;

            // the five codes of a part of the picture: green with lengths and recent colours, red, blue, alpha, distance
            private int[] Image(int w, int h, bool whole)
            {
                int recent = 0; if (Bits(1) == 1) { recent = Bits(4); Need(recent >= 1 && recent <= 11); }
                int[] parts = null; int size = 0, across = 0, groups = 1;
                if (whole && Bits(1) == 1)
                {
                    size = Bits(3) + 2; across = Part(w, size); parts = Image(across, Part(h, size), false);
                    for (int i = 0; i < parts.Length; i++) { parts[i] = parts[i] >> 8 & 0xFFFF; groups = Math.Max(groups, parts[i] + 1); }
                }
                var codes = new Code[groups][];
                for (int g = 0; g < groups; g++) codes[g] = new[] { Codes(280 + (recent > 0 ? 1 << recent : 0)), Codes(256), Codes(256), Codes(256), Codes(40) };

                int total = w * h; int[] px = whole ? room.Ints(0, total) : new int[total], kept = recent > 0 ? new int[1 << recent] : null; int at = 0, x = 0, y = 0; Code[] now = codes[0];
                while (at < total)
                {
                    if (parts != null) now = codes[parts[(y >> size) * across + (x >> size)]];
                    int s = Symbol(now[0]), n = 1;
                    if (s < 256) { int red = Symbol(now[1]), blue = Symbol(now[2]); px[at] = Symbol(now[3]) << 24 | red << 16 | s << 8 | blue; }
                    else if (s >= 280) px[at] = kept[s - 280];
                    else
                    {
                        n = Long(s - 256); int far = Long(Symbol(now[4]));
                        if (far > 120) far -= 120; else { int near = Near[far - 1]; far = Math.Max(1, (near >> 4) * w + 8 - (near & 15)); }
                        Need(far <= at && n <= total - at);
                        for (int i = 0; i < n; i++) px[at + i] = px[at + i - far];
                    }
                    if (kept != null) for (int i = 0; i < n; i++) kept[(uint)(0x1E35A7BD * px[at + i]) >> 32 - recent] = px[at + i];
                    at += n; x += n; while (x >= w) { x -= w; y++; }
                }
                return px;
            }
            private int Long(int s) { if (s < 4) return s + 1; int extra = s - 2 >> 1; return (2 + (s & 1) << extra) + Bits(extra) + 1; }

            /// Codes of up to 8 bits are looked up, longer ones are followed bit by bit.
            private class Code { public int Only = -1; public short[] Quick; public int[] Count, Sorted; }

            private static readonly int[] Order = { 17, 18, 0, 1, 2, 3, 4, 5, 16, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
            private Code Codes(int symbols)
            {
                var size = new int[symbols];
                if (Bits(1) == 1)
                {
                    int two = Bits(1), one = Bits(Bits(1) == 1 ? 8 : 1); Need(one < symbols); size[one] = 1;
                    if (two == 1) { int other = Bits(8); Need(other < symbols); size[other] = 1; }
                    return Make(size);
                }
                var small = new int[19]; int given = 4 + Bits(4); for (int i = 0; i < given; i++) small[Order[i]] = Bits(3);
                Code c = Make(small); int left = symbols; if (Bits(1) == 1) left = 2 + Bits(2 + 2 * Bits(3));
                for (int i = 0, last = 8; i < symbols && left-- > 0;)
                {
                    int s = Symbol(c); if (s < 16) { size[i++] = s; if (s > 0) last = s; continue; }
                    int n = s == 16 ? 3 + Bits(2) : s == 17 ? 3 + Bits(3) : 11 + Bits(7); Need(n <= symbols - i);
                    if (s == 16) for (int k = 0; k < n; k++) size[i + k] = last; i += n;
                }
                return Make(size);
            }

            private static Code Make(int[] size)
            {
                var c = new Code { Count = new int[16] }; int all = 0, one = 0;
                for (int i = 0; i < size.Length; i++) if (size[i] > 0) { c.Count[size[i]]++; all++; one = i; }
                Need(all > 0); if (all == 1) { c.Only = one; return c; }
                var next = new int[16]; int room = 1; for (int n = 1; n < 16; n++) { room = room * 2 - c.Count[n]; Need(room >= 0); next[n] = next[n - 1] + c.Count[n - 1]; } Need(room == 0);
                c.Sorted = new int[all]; for (int i = 0; i < size.Length; i++) if (size[i] > 0) c.Sorted[next[size[i]]++] = i;
                c.Quick = new short[256];
                for (int n = 1, code = 0, i = 0; n <= 8; n++, code <<= 1)
                    for (int k = 0; k < c.Count[n]; k++, code++, i++)
                    {
                        int turned = 0; for (int j = 0; j < n; j++) turned |= (code >> j & 1) << n - 1 - j;
                        for (int j = turned; j < 256; j += 1 << n) c.Quick[j] = (short)(c.Sorted[i] << 4 | n);
                    }
                return c;
            }

            private int Symbol(Code c)
            {
                if (c.Only >= 0) return c.Only;
                if (have < 15) Fill();
                int q = c.Quick[bits & 255] & 0xFFFF; if (q != 0) { bits >>= q & 15; have -= q & 15; return q >> 4; }
                for (int n = 1, code = 0, first = 0, i = 0; n < 16; n++)
                {
                    code |= (int)(bits >> n - 1) & 1; int count = c.Count[n];
                    if (code - first < count) { bits >>= n; have -= n; return c.Sorted[i + code - first]; }
                    i += count; first = first + count << 1; code <<= 1;
                }
                throw new InvalidDataException("the WebP picture is damaged");
            }

            // ---- taking back what was done to pack it better

            private static int Add(int a, int b) => (a & unchecked((int)0xFF00FF00)) + (b & unchecked((int)0xFF00FF00)) & unchecked((int)0xFF00FF00) | (a & 0xFF00FF) + (b & 0xFF00FF) & 0xFF00FF;
            private static int Half(int a, int b) => (int)(((uint)(a ^ b) & 0xFEFEFEFE) >> 1) + (a & b);

            /// Every pixel is kept as the difference to a guess from its neighbours.
            private static void Guess(int[] px, int w, int h, Step s)
            {
                px[0] = Add(px[0], unchecked((int)0xFF000000)); for (int x = 1; x < w; x++) px[x] = Add(px[x], px[x - 1]);
                int across = Part(w, s.Bits);
                for (int y = 1; y < h; y++)
                {
                    int i = y * w; px[i] = Add(px[i], px[i - w]); i++;
                    for (int x = 1; x < w; x++, i++)
                    {
                        int l = px[i - 1], t = px[i - w], tr = px[i - w + 1], tl = px[i - w - 1], g;
                        switch (s.Data[(y >> s.Bits) * across + (x >> s.Bits)] >> 8 & 15)
                        {
                            case 1: g = l; break;
                            case 2: g = t; break;
                            case 3: g = tr; break;
                            case 4: g = tl; break;
                            case 5: g = Half(Half(l, tr), t); break;
                            case 6: g = Half(l, tl); break;
                            case 7: g = Half(l, t); break;
                            case 8: g = Half(tl, t); break;
                            case 9: g = Half(t, tr); break;
                            case 10: g = Half(Half(l, tl), Half(t, tr)); break;
                            case 11: g = Closer(l, t, tl); break;
                            case 12: g = 0; for (int k = 0; k < 32; k += 8) g |= Byte((l >> k & 255) + (t >> k & 255) - (tl >> k & 255)) << k; break;
                            case 13: g = 0; for (int k = 0; k < 32; k += 8) { int a = (l >> k & 255) + (t >> k & 255) >> 1; g |= Byte(a + (a - (tl >> k & 255)) / 2) << k; } break;
                            default: g = unchecked((int)0xFF000000); break;
                        }
                        px[i] = Add(px[i], g);
                    }
                }
            }
            private static int Closer(int l, int t, int tl)
            {
                int left = 0, up = 0; for (int k = 0; k < 32; k += 8) { int c = tl >> k & 255; left += Math.Abs((t >> k & 255) - c); up += Math.Abs((l >> k & 255) - c); }
                return left < up ? l : t;
            }

            /// Red and blue are kept without what they share with green, and blue without what it shares with red.
            private static void Cross(int[] px, int w, int h, Step s)
            {
                int across = Part(w, s.Bits);
                for (int y = 0, i = 0; y < h; y++)
                    for (int x = 0; x < w; x++, i++)
                    {
                        int m = s.Data[(y >> s.Bits) * across + (x >> s.Bits)], c = px[i], green = (sbyte)(c >> 8);
                        int red = (c >> 16) + ((sbyte)m * green >> 5) & 255, blue = c + ((sbyte)(m >> 8) * green >> 5) + ((sbyte)(m >> 16) * (sbyte)red >> 5) & 255;
                        px[i] = c & unchecked((int)0xFF00FF00) | red << 16 | blue;
                    }
            }

            /// Few colours: every pixel is a number in a list of them, several to a pixel when the list is short.
            private int[] Colours(int[] px, int w, int h, Step s)
            {
                int[] to = room.Ints(1, w * h); int across = Part(w, s.Bits), size = 8 >> s.Bits, few = (1 << s.Bits) - 1;
                for (int y = 0, i = 0; y < h; y++)
                    for (int x = 0; x < w; x++, i++) { int n = (px[y * across + (x >> s.Bits)] >> 8 & 255) >> (x & few) * size & (1 << size) - 1; to[i] = n < s.Data.Length ? s.Data[n] : 0; }
                return to;
            }
        }

        // ---- with loss: one key frame of VP8

        /// Reads bits that were packed by how likely they are.
        private class Odds
        {
            private readonly byte[] b; private readonly int end; private int at, have = -8; private uint value, range = 255;
            public Odds(byte[] b, int from, int to) { this.b = b; at = from; end = Math.Min(to, b.Length); }
            /// Odds that it is 0, out of 256.
            public int Bit(int zero)
            {
                if (have < 0) { value = value << 16 | (uint)(at < end ? b[at] : 0) << 8 | (at + 1 < end ? b[at + 1] : 0u); at += 2; have += 16; }
                uint split = 1 + ((range - 1) * (uint)zero >> 8), big = split << have; int r = 0;
                if (value >= big) { value -= big; range -= split; r = 1; } else range = split;
                while (range < 128) { range <<= 1; have--; }
                return r;
            }
            public bool Flag() => Bit(128) == 1;
            public int Number(int bits) { int v = 0; while (bits-- > 0) v = v << 1 | Bit(128); return v; }
            public int Signed(int bits) { int v = Number(bits); return Flag() ? -v : v; }
            public int Maybe(int bits) => Flag() ? Signed(bits) : 0;
        }

        private class Lossy
        {
            private readonly byte[] b; private readonly int from, end; private readonly Room room;
            public Lossy(byte[] b, int from, int to, Room room) { this.b = b; this.from = from; end = to; this.room = room; }

            private const int DC = 0, TM = 1, VE = 2, HE = 3, LD = 4, RD = 5, VR = 6, VL = 7, HD = 8, HU = 9, Small = 10;   // Small: each of the 16 blocks has its own
            private static readonly int[] Tree = { -DC, 2, -TM, 4, -VE, 6, 8, 12, -HE, 10, -RD, -VR, -LD, 14, -VL, 16, -HD, -HU };
            private static readonly int[] Zigzag = { 0, 1, 4, 8, 5, 2, 3, 6, 9, 12, 13, 10, 7, 11, 14, 15 }, Band = { 0, 1, 2, 3, 6, 4, 5, 6, 6, 6, 6, 6, 6, 6, 6, 7, 0 };
            private static readonly byte[][] Extra = { new byte[] { 173, 148, 140 }, new byte[] { 176, 155, 140, 135 }, new byte[] { 180, 157, 141, 134, 130 }, new byte[] { 254, 254, 243, 230, 196, 177, 153, 140, 133, 130, 129 } };

            private byte[] chances; private readonly int[] coefs = new int[25 * 16];
            // the planes have one row and column more at the top and left, and room on the right
            private byte[] Y, U, V; private int wide, half;

            public byte[] Picture(out int w, out int h)
            {
                Need(end - from >= 10); int tag = Three(b, from), first = tag >> 5;
                Need((tag & 1) == 0 && Three(b, from + 3) == 0x2A019D); w = (b[from + 6] | b[from + 7] << 8) & 0x3FFF; h = (b[from + 8] | b[from + 9] << 8) & 0x3FFF;
                Need(w > 0 && h > 0 && (long)w * h <= Most && from + 10 + first <= end);
                var d = new Odds(b, from + 10, from + 10 + first); d.Number(2);

                // parts of the picture with settings of their own
                bool parted = d.Flag(), map = false, whole = false; int[] partQ = new int[4], partF = new int[4], partOdds = { 255, 255, 255 };
                if (parted)
                {
                    map = d.Flag(); bool settings = d.Flag();
                    if (settings) { whole = d.Flag(); for (int i = 0; i < 4; i++) partQ[i] = d.Maybe(7); for (int i = 0; i < 4; i++) partF[i] = d.Maybe(6); }
                    if (map) for (int i = 0; i < 3; i++) if (d.Flag()) partOdds[i] = d.Number(8);
                }
                bool simple = d.Flag(); int level = d.Number(6), sharp = d.Number(3), all = 0, small = 0;
                if (d.Flag() && d.Flag()) { all = d.Maybe(6); for (int i = 0; i < 3; i++) d.Maybe(6); small = d.Maybe(6); for (int i = 0; i < 3; i++) d.Maybe(6); }

                int streams = 1 << d.Number(2), start = from + 10 + first + 3 * (streams - 1); Need(start <= end); var data = new Odds[streams];
                for (int i = 0; i < streams; i++) { int size = i < streams - 1 ? Three(b, from + 10 + first + 3 * i) : end - start; Need(size <= end - start); data[i] = new Odds(b, start, start + size); start += size; }

                int q = d.Number(7), y1 = d.Maybe(4), y2 = d.Maybe(4), y2a = d.Maybe(4), uv = d.Maybe(4), uva = d.Maybe(4); var steps = new int[4][];
                for (int i = 0; i < 4; i++)
                {
                    int n = parted ? partQ[i] + (whole ? 0 : q) : q; int At(int more) => Math.Max(0, Math.Min(127, n + more));
                    steps[i] = new[] { Dc[At(y1)], Ac[At(0)], Dc[At(y2)] * 2, Math.Max(8, Ac[At(y2a)] * 155 / 100), Math.Min(132, (int)Dc[At(uv)]), Ac[At(uva)] };
                }
                d.Flag(); chances = (byte[])Usual.Clone(); for (int i = 0; i < chances.Length; i++) if (d.Bit(Changes[i]) == 1) chances[i] = (byte)d.Number(8);
                int skips = d.Flag() ? d.Number(8) : -1;

                int mw = w + 15 >> 4, mh = h + 15 >> 4; wide = mw * 16 + 5; half = mw * 8 + 1;
                Y = room.Bytes(1, wide * (mh * 16 + 1)); U = room.Bytes(2, half * (mh * 8 + 1)); V = room.Bytes(3, half * (mh * 8 + 1));
                foreach (var p in new[] { (Y, wide), (U, half), (V, half) }) { for (int i = 0; i < p.Item1.Length; i += p.Item2) p.Item1[i] = 129; for (int i = 0; i < p.Item2; i++) p.Item1[i] = 127; }

                var above = new int[mw * 4]; var full = new int[mw * 9]; var filter = new byte[mw * mh]; var inside = new bool[mw * mh]; var modes = new int[16];
                for (int my = 0; my < mh; my++)
                {
                    var left = new int[4]; var leftFull = new int[9]; Odds t = data[my & streams - 1];
                    for (int mx = 0; mx < mw; mx++)
                    {
                        int part = map ? d.Bit(partOdds[0]) == 0 ? d.Bit(partOdds[1]) : 2 + d.Bit(partOdds[2]) : 0; bool skip = skips >= 0 && d.Bit(skips) == 1;
                        int mode = d.Bit(145) == 0 ? Small : d.Bit(156) == 0 ? d.Bit(163) == 0 ? DC : VE : d.Bit(128) == 0 ? HE : TM;
                        for (int i = 0; i < 16; i++)
                        {
                            int m = mode, x = i & 3, y = i >> 2;
                            if (mode == Small) { int odds = (above[mx * 4 + x] * 10 + left[y]) * 9; m = Tree[d.Bit(Modes[odds])]; while (m > 0) m = Tree[m + d.Bit(Modes[odds + (m >> 1)])]; m = -m; }
                            modes[i] = above[mx * 4 + x] = left[y] = m;
                        }
                        int colour = d.Bit(142) == 0 ? DC : d.Bit(114) == 0 ? VE : d.Bit(183) == 0 ? HE : TM;

                        bool any = false;
                        if (!skip) any = Coefs(t, steps[part], mode != Small, full, mx * 9, leftFull);
                        else for (int i = 0; i < (mode == Small ? 8 : 9); i++) full[mx * 9 + i] = leftFull[i] = 0;

                        int at = (my * 16 + 1) * wide + mx * 16 + 1;
                        if (mode == Small) Blocks(modes, at, my, mx == mw - 1);
                        else { Fill(Y, at, wide, 16, mode, mx > 0, my > 0); if (any) for (int i = 0; i < 16; i++) Change(Y, at + (i >> 2) * 4 * wide + (i & 3) * 4, wide, i * 16); }
                        int c = (my * 8 + 1) * half + mx * 8 + 1; Fill(U, c, half, 8, colour, mx > 0, my > 0); Fill(V, c, half, 8, colour, mx > 0, my > 0);
                        if (any) for (int i = 0; i < 4; i++) { int to = c + (i >> 1) * 4 * half + (i & 1) * 4; Change(U, to, half, (16 + i) * 16); Change(V, to, half, (20 + i) * 16); }
                        if (any) Array.Clear(coefs, 0, coefs.Length);

                        int f = (parted ? partF[part] + (whole ? 0 : level) : level) + all + (mode == Small ? small : 0);
                        filter[my * mw + mx] = (byte)(level == 0 ? 0 : Math.Max(0, Math.Min(63, f))); inside[my * mw + mx] = any || mode == Small;
                    }
                }
                Smooth(mw, mh, filter, inside, simple, sharp);
                return Colours(w, h);
            }

            // ---- the differences to what is guessed

            /// True when there are any. Full: which blocks above and on the left had some, 4 for Y, 2 for U, 2 for V, 1 for the averages.
            private bool Coefs(Odds t, int[] step, bool averages, int[] up, int at, int[] left)
            {
                bool any = false; int first = 0, kind = 3;
                if (averages)
                {
                    int n = Block(t, 1, up[at + 8] + left[8], step[2], step[3], 0, 24 * 16); up[at + 8] = left[8] = n > 0 ? 1 : 0; first = 1; kind = 0;
                    if (n > 0) Averages();
                }
                for (int i = 0; i < 24; i++)
                {
                    int x = i < 16 ? i & 3 : 4 + (i - 16 >> 2) * 2 + (i & 1), y = i < 16 ? i >> 2 : 4 + (i - 16 >> 2) * 2 + (i >> 1 & 1);
                    int n = i < 16 ? Block(t, kind, up[at + x] + left[y], step[0], step[1], first, i * 16) : Block(t, 2, up[at + x] + left[y], step[4], step[5], 0, i * 16);
                    up[at + x] = left[y] = n > (i < 16 ? first : 0) ? 1 : 0; any |= n > 1 || coefs[i * 16] != 0;
                }
                return any;
            }

            /// Gives how far into the block there is something.
            private int Block(Odds t, int kind, int near, int dc, int ac, int n, int to)
            {
                int p = ((kind * 8 + Band[n]) * 3 + near) * 11; kind *= 264; byte[] c = chances;
                for (; n < 16; n++)
                {
                    if (t.Bit(c[p]) == 0) return n;
                    while (t.Bit(c[p + 1]) == 0) { if (++n == 16) return 16; p = kind + Band[n] * 33; }
                    int v = 1, next = kind + Band[n + 1] * 33;
                    if (t.Bit(c[p + 2]) == 1)
                    {
                        if (t.Bit(c[p + 3]) == 0) v = t.Bit(c[p + 4]) == 0 ? 2 : 3 + t.Bit(c[p + 5]);
                        else if (t.Bit(c[p + 6]) == 0) v = t.Bit(c[p + 7]) == 0 ? 5 + t.Bit(159) : 7 + 2 * t.Bit(165) + t.Bit(145);
                        else { int high = t.Bit(c[p + 8]), size = high * 2 + t.Bit(c[p + 9 + high]); v = 0; foreach (byte e in Extra[size]) v = v * 2 + t.Bit(e); v += 3 + (8 << size); }
                        next += 11;
                    }
                    p = next + 11; coefs[to + Zigzag[n]] = (t.Bit(128) == 1 ? -v : v) * (n > 0 ? ac : dc);
                }
                return 16;
            }

            /// The first number of each of the 16 blocks was packed as a block of its own.
            private void Averages()
            {
                int[] c = coefs; const int o = 24 * 16;
                for (int i = o; i < o + 4; i++)
                {
                    int a = c[i] + c[i + 12], e = c[i + 4] + c[i + 8], f = c[i + 4] - c[i + 8], g = c[i] - c[i + 12];
                    c[i] = a + e; c[i + 4] = f + g; c[i + 8] = a - e; c[i + 12] = g - f;
                }
                for (int i = 0; i < 4; i++)
                {
                    int k = o + i * 4, a = c[k] + c[k + 3] + 3, e = c[k + 1] + c[k + 2], f = c[k + 1] - c[k + 2], g = c[k] - c[k + 3] + 3, to = i * 64;
                    c[to] = a + e >> 3; c[to + 16] = f + g >> 3; c[to + 32] = a - e >> 3; c[to + 48] = g - f >> 3;
                }
            }

            private static int More(int v) => v + (v * 20091 >> 16);
            private static int Less(int v) => v * 35468 >> 16;
            private readonly int[] turned = new int[16];
            /// Adds the differences of one block of 4 x 4.
            private void Change(byte[] to, int at, int row, int from)
            {
                int[] c = coefs, m = turned; bool any = false; for (int i = from; i < from + 16 && !any; i++) any = c[i] != 0; if (!any) return;
                for (int i = 0; i < 4; i++)
                {
                    int k = from + i, a = c[k] + c[k + 8], e = c[k] - c[k + 8], f = Less(c[k + 4]) - More(c[k + 12]), g = More(c[k + 4]) + Less(c[k + 12]);
                    m[i] = a + g; m[i + 4] = e + f; m[i + 8] = e - f; m[i + 12] = a - g;
                }
                for (int i = 0; i < 16; i += 4, at += row)
                {
                    int a = m[i] + m[i + 2] + 4, e = m[i] - m[i + 2] + 4, f = Less(m[i + 1]) - More(m[i + 3]), g = More(m[i + 1]) + Less(m[i + 3]);
                    to[at] = (byte)Byte(to[at] + (a + g >> 3)); to[at + 1] = (byte)Byte(to[at + 1] + (e + f >> 3)); to[at + 2] = (byte)Byte(to[at + 2] + (e - f >> 3)); to[at + 3] = (byte)Byte(to[at + 3] + (a - g >> 3));
                }
            }

            // ---- guessing from what is above and on the left

            private static void Fill(byte[] p, int at, int row, int size, int mode, bool left, bool up)
            {
                int corner = p[at - row - 1], dc = 128;
                if (mode == DC && (left || up))
                {
                    int sum = 0; for (int i = 0; i < size; i++) sum += (up ? p[at - row + i] : 0) + (left ? p[at - 1 + i * row] : 0);
                    int of = left && up ? size * 2 : size; dc = (sum + of / 2) / of;
                }
                for (int y = 0; y < size; y++, at += row)
                {
                    int l = p[at - 1], over = at - row * (y + 1);
                    for (int x = 0; x < size; x++) p[at + x] = (byte)(mode == DC ? dc : mode == VE ? p[over + x] : mode == HE ? l : Byte(l + p[over + x] - corner));
                }
            }

            private readonly byte[] edge = new byte[13];   // from the bottom of the left side over the corner to the right end above
            private void Blocks(int[] modes, int at, int my, bool last)
            {
                // the four pixels above on the right count for all rows of blocks
                int beyond = at - wide + 16; byte r0, r1, r2, r3;
                if (last && my > 0) r0 = r1 = r2 = r3 = Y[beyond - 1]; else { r0 = Y[beyond]; r1 = Y[beyond + 1]; r2 = Y[beyond + 2]; r3 = Y[beyond + 3]; }
                byte[] e = edge;
                for (int i = 0; i < 16; i++)
                {
                    int o = at + (i >> 2) * 4 * wide + (i & 3) * 4;
                    for (int k = 0; k < 4; k++) e[k] = Y[o + (3 - k) * wide - 1];
                    for (int k = 0; k < ((i & 3) == 3 ? 5 : 9); k++) e[4 + k] = Y[o - wide - 1 + k];
                    if ((i & 3) == 3) { e[9] = r0; e[10] = r1; e[11] = r2; e[12] = r3; }
                    One(modes[i], o); Change(Y, o, wide, i * 16);
                }
            }
            private int Two(int i) => edge[i] + edge[i + 1] + 1 >> 1;
            private int Mid(int i) => edge[i - 1] + 2 * edge[i] + edge[i + 1] + 2 >> 2;

            private void One(int mode, int o)
            {
                byte[] e = edge; int dc = 4; if (mode == DC) for (int i = 0; i < 4; i++) dc += e[i] + e[5 + i];
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        int v, k;
                        switch (mode)
                        {
                            case DC: v = dc >> 3; break;
                            case TM: v = Byte(e[3 - y] + e[5 + x] - e[4]); break;
                            case VE: v = Mid(5 + x); break;
                            case HE: v = y < 3 ? Mid(3 - y) : e[1] + 3 * e[0] + 2 >> 2; break;
                            case LD: v = x + y < 6 ? Mid(6 + x + y) : e[11] + 3 * e[12] + 2 >> 2; break;
                            case RD: v = Mid(4 + x - y); break;
                            case VR: k = 2 * x - y; v = k < 0 ? Mid(k == -1 ? 4 : 5 - y) : (k & 1) == 0 ? Two(4 + k / 2) : Mid(4 + (k + 1) / 2); break;
                            case VL: v = x == 3 && y > 1 ? Mid(y == 2 ? 9 + 1 : 11) : (y & 1) == 0 ? Two(5 + x + y / 2) : Mid(6 + x + y / 2); break;
                            case HD: k = 2 * y - x; v = k < 0 ? Mid(k == -1 ? 4 : 3 + x) : (k & 1) == 0 ? Two(3 - k / 2) : Mid(4 - (k + 1) / 2); break;
                            default: k = x + 2 * y; v = k > 5 ? e[0] : k == 5 ? e[1] + 3 * e[0] + 2 >> 2 : (k & 1) == 0 ? Two(2 - k / 2) : Mid(2 - k / 2); break;
                        }
                        Y[o + y * wide + x] = (byte)v;
                    }
            }

            // ---- smoothing the edges of the blocks

            private void Smooth(int mw, int mh, byte[] filter, bool[] inside, bool simple, int sharp)
            {
                for (int my = 0, i = 0; my < mh; my++)
                    for (int mx = 0; mx < mw; mx++, i++)
                    {
                        int f = filter[i]; if (f == 0) continue;
                        int inner = f; if (sharp > 0) inner = Math.Min(inner >> (sharp > 4 ? 2 : 1), 9 - sharp); if (inner < 1) inner = 1;
                        int steep = f >= 40 ? 2 : f >= 15 ? 1 : 0, y = (my * 16 + 1) * wide + mx * 16 + 1, c = (my * 8 + 1) * half + mx * 8 + 1, limit = f * 2 + inner;
                        if (simple)
                        {
                            for (int x = mx > 0 ? 0 : 4; x < (inside[i] ? 16 : 4); x += 4) Simple(Y, y + x, 1, wide, limit + (x == 0 ? 4 : 0));
                            for (int x = my > 0 ? 0 : 4; x < (inside[i] ? 16 : 4); x += 4) Simple(Y, y + x * wide, wide, 1, limit + (x == 0 ? 4 : 0));
                            continue;
                        }
                        if (mx > 0) { Edge(Y, y, 1, wide, 16, limit + 4, inner, steep, true); Edge(U, c, 1, half, 8, limit + 4, inner, steep, true); Edge(V, c, 1, half, 8, limit + 4, inner, steep, true); }
                        if (inside[i]) { for (int x = 4; x < 16; x += 4) Edge(Y, y + x, 1, wide, 16, limit, inner, steep, false); Edge(U, c + 4, 1, half, 8, limit, inner, steep, false); Edge(V, c + 4, 1, half, 8, limit, inner, steep, false); }
                        if (my > 0) { Edge(Y, y, wide, 1, 16, limit + 4, inner, steep, true); Edge(U, c, half, 1, 8, limit + 4, inner, steep, true); Edge(V, c, half, 1, 8, limit + 4, inner, steep, true); }
                        if (inside[i]) { for (int x = 4; x < 16; x += 4) Edge(Y, y + x * wide, wide, 1, 16, limit, inner, steep, false); Edge(U, c + 4 * half, half, 1, 8, limit, inner, steep, false); Edge(V, c + 4 * half, half, 1, 8, limit, inner, steep, false); }
                    }
            }

            private static int Sign(int v) => v < -128 ? -128 : v > 127 ? 127 : v;
            private static void Simple(byte[] p, int at, int over, int along, int limit)
            {
                for (int i = 0; i < 16; i++, at += along)
                    if (Math.Abs(p[at - over] - p[at]) * 2 + (Math.Abs(p[at - 2 * over] - p[at + over]) >> 1) <= limit) Common(p, at, over, true);
            }
            private static void Common(byte[] p, int at, int over, bool outer)
            {
                int p1 = p[at - 2 * over], p0 = p[at - over], q0 = p[at], q1 = p[at + over], a = Sign(3 * (q0 - p0) + (outer ? Sign(p1 - q1) : 0)), f = Math.Min(127, a + 4) >> 3, g = Math.Min(127, a + 3) >> 3;
                p[at - over] = (byte)Byte(p0 + g); p[at] = (byte)Byte(q0 - f); if (outer) return;
                a = f + 1 >> 1; p[at - 2 * over] = (byte)Byte(p1 + a); p[at + over] = (byte)Byte(q1 - a);
            }
            /// Over: from one side of the edge to the other. Along: to its next pixel.
            private static void Edge(byte[] p, int at, int over, int along, int size, int limit, int inner, int steep, bool strong)
            {
                for (int i = 0; i < size; i++, at += along)
                {
                    int p3 = p[at - 4 * over], p2 = p[at - 3 * over], p1 = p[at - 2 * over], p0 = p[at - over], q0 = p[at], q1 = p[at + over], q2 = p[at + 2 * over], q3 = p[at + 3 * over];
                    if (Math.Abs(p0 - q0) * 2 + (Math.Abs(p1 - q1) >> 1) > limit || Math.Abs(p3 - p2) > inner || Math.Abs(p2 - p1) > inner || Math.Abs(p1 - p0) > inner || Math.Abs(q3 - q2) > inner || Math.Abs(q2 - q1) > inner || Math.Abs(q1 - q0) > inner) continue;
                    bool high = Math.Abs(p1 - p0) > steep || Math.Abs(q1 - q0) > steep;
                    if (!strong || high) { Common(p, at, over, high); continue; }
                    int w = Sign(Sign(p1 - q1) + 3 * (q0 - p0)), a = 27 * w + 63 >> 7; p[at - over] = (byte)Byte(p0 + a); p[at] = (byte)Byte(q0 - a);
                    a = 18 * w + 63 >> 7; p[at - 2 * over] = (byte)Byte(p1 + a); p[at + over] = (byte)Byte(q1 - a);
                    a = 9 * w + 63 >> 7; p[at - 3 * over] = (byte)Byte(p2 + a); p[at + 2 * over] = (byte)Byte(q2 - a);
                }
            }

            // ---- to red, green and blue

            /// The colours have half the size; each pixel takes them from the four nearest.
            private byte[] Colours(int w, int h)
            {
                byte[] to = room.Bytes(0, w * h * 4); int cw = w + 1 >> 1, ch = h + 1 >> 1;
                for (int y = 0, o = 0; y < h; y++)
                {
                    int near = (y >> 1) * half + half + 1, far = Math.Max(0, Math.Min(ch - 1, (y & 1) == 0 ? (y >> 1) - 1 : (y >> 1) + 1)) * half + half + 1, at = (y + 1) * wide + 1;
                    for (int x = 0; x < w; x++, o += 4)
                    {
                        int a = x >> 1, c = Math.Max(0, Math.Min(cw - 1, (x & 1) == 0 ? a - 1 : a + 1)), l = Y[at + x] * 19077 >> 8;
                        int u = Between(U[near + a], U[near + c], U[far + a], U[far + c]), v = Between(V[near + a], V[near + c], V[far + a], V[far + c]);
                        to[o] = (byte)Byte(l + (u * 33050 >> 8) - 17685 >> 6); to[o + 1] = (byte)Byte(l - (u * 6419 >> 8) - (v * 13320 >> 8) + 8708 >> 6); to[o + 2] = (byte)Byte(l + (v * 26149 >> 8) - 14234 >> 6); to[o + 3] = 255;
                    }
                }
                return to;
            }
            private static int Between(int a, int side, int row, int across) => (a + 3 * side + 3 * row + across + 8 >> 3) + a >> 1;
        }

        // ---- the tables of the format

        private static readonly byte[] Dc =
        {
            4, 5, 6, 7, 8, 9, 10, 10, 11, 12, 13, 14, 15, 16, 17, 17, 18, 19, 20, 20, 21, 21, 22, 22, 23, 23, 24, 25, 25, 26, 27, 28,
            29, 30, 31, 32, 33, 34, 35, 36, 37, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58,
            59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 76, 77, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89,
            91, 93, 95, 96, 98, 100, 101, 102, 104, 106, 108, 110, 112, 114, 116, 118, 122, 124, 126, 128, 130, 132, 134, 136, 138, 140, 143, 145, 148, 151, 154, 157,
        };
        private static readonly short[] Ac =
        {
            4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35,
            36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 60, 62, 64, 66, 68, 70, 72, 74, 76,
            78, 80, 82, 84, 86, 88, 90, 92, 94, 96, 98, 100, 102, 104, 106, 108, 110, 112, 114, 116, 119, 122, 125, 128, 131, 134, 137, 140, 143, 146, 149, 152,
            155, 158, 161, 164, 167, 170, 173, 177, 181, 185, 189, 193, 197, 201, 205, 209, 213, 217, 221, 225, 229, 234, 239, 245, 249, 254, 259, 264, 269, 274, 279, 284,
        };
        private static readonly byte[] Modes =
        {
            231, 120, 48, 89, 115, 113, 120, 152, 112, 152, 179, 64, 126, 170, 118, 46, 70, 95, 175, 69, 143, 80, 85, 82, 72, 155, 103, 56, 58, 10, 171, 218, 189, 17, 13, 152, 144, 71, 10, 38, 171, 213, 144, 34, 26,
            114, 26, 17, 163, 44, 195, 21, 10, 173, 121, 24, 80, 195, 26, 62, 44, 64, 85, 170, 46, 55, 19, 136, 160, 33, 206, 71, 63, 20, 8, 114, 114, 208, 12, 9, 226, 81, 40, 11, 96, 182, 84, 29, 16, 36,
            134, 183, 89, 137, 98, 101, 106, 165, 148, 72, 187, 100, 130, 157, 111, 32, 75, 80, 66, 102, 167, 99, 74, 62, 40, 234, 128, 41, 53, 9, 178, 241, 141, 26, 8, 107, 104, 79, 12, 27, 217, 255, 87, 17, 7,
            74, 43, 26, 146, 73, 166, 49, 23, 157, 65, 38, 105, 160, 51, 52, 31, 115, 128, 87, 68, 71, 44, 114, 51, 15, 186, 23, 47, 41, 14, 110, 182, 183, 21, 17, 194, 66, 45, 25, 102, 197, 189, 23, 18, 22,
            88, 88, 147, 150, 42, 46, 45, 196, 205, 43, 97, 183, 117, 85, 38, 35, 179, 61, 39, 53, 200, 87, 26, 21, 43, 232, 171, 56, 34, 51, 104, 114, 102, 29, 93, 77, 107, 54, 32, 26, 51, 1, 81, 43, 31,
            39, 28, 85, 171, 58, 165, 90, 98, 64, 34, 22, 116, 206, 23, 34, 43, 166, 73, 68, 25, 106, 22, 64, 171, 36, 225, 114, 34, 19, 21, 102, 132, 188, 16, 76, 124, 62, 18, 78, 95, 85, 57, 50, 48, 51,
            193, 101, 35, 159, 215, 111, 89, 46, 111, 60, 148, 31, 172, 219, 228, 21, 18, 111, 112, 113, 77, 85, 179, 255, 38, 120, 114, 40, 42, 1, 196, 245, 209, 10, 25, 109, 100, 80, 8, 43, 154, 1, 51, 26, 71,
            88, 43, 29, 140, 166, 213, 37, 43, 154, 61, 63, 30, 155, 67, 45, 68, 1, 209, 142, 78, 78, 16, 255, 128, 34, 197, 171, 41, 40, 5, 102, 211, 183, 4, 1, 221, 51, 50, 17, 168, 209, 192, 23, 25, 82,
            125, 98, 42, 88, 104, 85, 117, 175, 82, 95, 84, 53, 89, 128, 100, 113, 101, 45, 75, 79, 123, 47, 51, 128, 81, 171, 1, 57, 17, 5, 71, 102, 57, 53, 41, 49, 115, 21, 2, 10, 102, 255, 166, 23, 6,
            38, 33, 13, 121, 57, 73, 26, 1, 85, 41, 10, 67, 138, 77, 110, 90, 47, 114, 101, 29, 16, 10, 85, 128, 101, 196, 26, 57, 18, 10, 102, 102, 213, 34, 20, 43, 117, 20, 15, 36, 163, 128, 68, 1, 26,
            138, 31, 36, 171, 27, 166, 38, 44, 229, 67, 87, 58, 169, 82, 115, 26, 59, 179, 63, 59, 90, 180, 59, 166, 93, 73, 154, 40, 40, 21, 116, 143, 209, 34, 39, 175, 57, 46, 22, 24, 128, 1, 54, 17, 37,
            47, 15, 16, 183, 34, 223, 49, 45, 183, 46, 17, 33, 183, 6, 98, 15, 32, 183, 65, 32, 73, 115, 28, 128, 23, 128, 205, 40, 3, 9, 115, 51, 192, 18, 6, 223, 87, 37, 9, 115, 59, 77, 64, 21, 47,
            104, 55, 44, 218, 9, 54, 53, 130, 226, 64, 90, 70, 205, 40, 41, 23, 26, 57, 54, 57, 112, 184, 5, 41, 38, 166, 213, 30, 34, 26, 133, 152, 116, 10, 32, 134, 75, 32, 12, 51, 192, 255, 160, 43, 51,
            39, 19, 53, 221, 26, 114, 32, 73, 255, 31, 9, 65, 234, 2, 15, 1, 118, 73, 88, 31, 35, 67, 102, 85, 55, 186, 85, 56, 21, 23, 111, 59, 205, 45, 37, 192, 55, 38, 70, 124, 73, 102, 1, 34, 98,
            102, 61, 71, 37, 34, 53, 31, 243, 192, 69, 60, 71, 38, 73, 119, 28, 222, 37, 68, 45, 128, 34, 1, 47, 11, 245, 171, 62, 17, 19, 70, 146, 85, 55, 62, 70, 75, 15, 9, 9, 64, 255, 184, 119, 16,
            37, 43, 37, 154, 100, 163, 85, 160, 1, 63, 9, 92, 136, 28, 64, 32, 201, 85, 86, 6, 28, 5, 64, 255, 25, 248, 1, 56, 8, 17, 132, 137, 255, 55, 116, 128, 58, 15, 20, 82, 135, 57, 26, 121, 40,
            164, 50, 31, 137, 154, 133, 25, 35, 218, 51, 103, 44, 131, 131, 123, 31, 6, 158, 86, 40, 64, 135, 148, 224, 45, 183, 128, 22, 26, 17, 131, 240, 154, 14, 1, 209, 83, 12, 13, 54, 192, 255, 68, 47, 28,
            45, 16, 21, 91, 64, 222, 7, 1, 197, 56, 21, 39, 155, 60, 138, 23, 102, 213, 85, 26, 85, 85, 128, 128, 32, 146, 171, 18, 11, 7, 63, 144, 171, 4, 4, 246, 35, 27, 10, 146, 174, 171, 12, 26, 128,
            190, 80, 35, 99, 180, 80, 126, 54, 45, 85, 126, 47, 87, 176, 51, 41, 20, 32, 101, 75, 128, 139, 118, 146, 116, 128, 85, 56, 41, 15, 176, 236, 85, 37, 9, 62, 146, 36, 19, 30, 171, 255, 97, 27, 20,
            71, 30, 17, 119, 118, 255, 17, 18, 138, 101, 38, 60, 138, 55, 70, 43, 26, 142, 138, 45, 61, 62, 219, 1, 81, 188, 64, 32, 41, 20, 117, 151, 142, 20, 21, 163, 112, 19, 12, 61, 195, 128, 48, 4, 24,
        };
        private static readonly byte[] Changes =
        {
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            176, 246, 255, 255, 255, 255, 255, 255, 255, 255, 255, 223, 241, 252, 255, 255, 255, 255, 255, 255, 255, 255, 249, 253, 253, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 244, 252, 255, 255, 255, 255, 255, 255, 255, 255, 234, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 246, 254, 255, 255, 255, 255, 255, 255, 255, 255, 239, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 248, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 254, 253, 255, 254, 255, 255, 255, 255, 255, 255, 250, 255, 254, 255, 254, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            217, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 225, 252, 241, 253, 255, 255, 254, 255, 255, 255, 255, 234, 250, 241, 250, 253, 255, 253, 254, 255, 255, 255,
            255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 223, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 238, 253, 254, 254, 255, 255, 255, 255, 255, 255, 255,
            255, 248, 254, 255, 255, 255, 255, 255, 255, 255, 255, 249, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 255, 247, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 252, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 254, 253, 255, 255, 255, 255, 255, 255, 255, 255, 250, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            186, 251, 250, 255, 255, 255, 255, 255, 255, 255, 255, 234, 251, 244, 254, 255, 255, 255, 255, 255, 255, 255, 251, 251, 243, 253, 254, 255, 254, 255, 255, 255, 255,
            255, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 236, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 251, 253, 253, 254, 254, 255, 255, 255, 255, 255, 255,
            255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 254, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            248, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 250, 254, 252, 254, 255, 255, 255, 255, 255, 255, 255, 248, 254, 249, 253, 255, 255, 255, 255, 255, 255, 255,
            255, 253, 253, 255, 255, 255, 255, 255, 255, 255, 255, 246, 253, 253, 255, 255, 255, 255, 255, 255, 255, 255, 252, 254, 251, 254, 254, 255, 255, 255, 255, 255, 255,
            255, 254, 252, 255, 255, 255, 255, 255, 255, 255, 255, 248, 254, 253, 255, 255, 255, 255, 255, 255, 255, 255, 253, 255, 254, 254, 255, 255, 255, 255, 255, 255, 255,
            255, 251, 254, 255, 255, 255, 255, 255, 255, 255, 255, 245, 251, 254, 255, 255, 255, 255, 255, 255, 255, 255, 253, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 251, 253, 255, 255, 255, 255, 255, 255, 255, 255, 252, 253, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 252, 255, 255, 255, 255, 255, 255, 255, 255, 255, 249, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 253, 255, 255, 255, 255, 255, 255, 255, 255, 250, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
            255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
        };
        private static readonly byte[] Usual =
        {
            128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
            253, 136, 254, 255, 228, 219, 128, 128, 128, 128, 128, 189, 129, 242, 255, 227, 213, 255, 219, 128, 128, 128, 106, 126, 227, 252, 214, 209, 255, 255, 128, 128, 128,
            1, 98, 248, 255, 236, 226, 255, 255, 128, 128, 128, 181, 133, 238, 254, 221, 234, 255, 154, 128, 128, 128, 78, 134, 202, 247, 198, 180, 255, 219, 128, 128, 128,
            1, 185, 249, 255, 243, 255, 128, 128, 128, 128, 128, 184, 150, 247, 255, 236, 224, 128, 128, 128, 128, 128, 77, 110, 216, 255, 236, 230, 128, 128, 128, 128, 128,
            1, 101, 251, 255, 241, 255, 128, 128, 128, 128, 128, 170, 139, 241, 252, 236, 209, 255, 255, 128, 128, 128, 37, 116, 196, 243, 228, 255, 255, 255, 128, 128, 128,
            1, 204, 254, 255, 245, 255, 128, 128, 128, 128, 128, 207, 160, 250, 255, 238, 128, 128, 128, 128, 128, 128, 102, 103, 231, 255, 211, 171, 128, 128, 128, 128, 128,
            1, 152, 252, 255, 240, 255, 128, 128, 128, 128, 128, 177, 135, 243, 255, 234, 225, 128, 128, 128, 128, 128, 80, 129, 211, 255, 194, 224, 128, 128, 128, 128, 128,
            1, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 246, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 255, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
            198, 35, 237, 223, 193, 187, 162, 160, 145, 155, 62, 131, 45, 198, 221, 172, 176, 220, 157, 252, 221, 1, 68, 47, 146, 208, 149, 167, 221, 162, 255, 223, 128,
            1, 149, 241, 255, 221, 224, 255, 255, 128, 128, 128, 184, 141, 234, 253, 222, 220, 255, 199, 128, 128, 128, 81, 99, 181, 242, 176, 190, 249, 202, 255, 255, 128,
            1, 129, 232, 253, 214, 197, 242, 196, 255, 255, 128, 99, 121, 210, 250, 201, 198, 255, 202, 128, 128, 128, 23, 91, 163, 242, 170, 187, 247, 210, 255, 255, 128,
            1, 200, 246, 255, 234, 255, 128, 128, 128, 128, 128, 109, 178, 241, 255, 231, 245, 255, 255, 128, 128, 128, 44, 130, 201, 253, 205, 192, 255, 255, 128, 128, 128,
            1, 132, 239, 251, 219, 209, 255, 165, 128, 128, 128, 94, 136, 225, 251, 218, 190, 255, 255, 128, 128, 128, 22, 100, 174, 245, 186, 161, 255, 199, 128, 128, 128,
            1, 182, 249, 255, 232, 235, 128, 128, 128, 128, 128, 124, 143, 241, 255, 227, 234, 128, 128, 128, 128, 128, 35, 77, 181, 251, 193, 211, 255, 205, 128, 128, 128,
            1, 157, 247, 255, 236, 231, 255, 255, 128, 128, 128, 121, 141, 235, 255, 225, 227, 255, 255, 128, 128, 128, 45, 99, 188, 251, 195, 217, 255, 224, 128, 128, 128,
            1, 1, 251, 255, 213, 255, 128, 128, 128, 128, 128, 203, 1, 248, 255, 255, 128, 128, 128, 128, 128, 128, 137, 1, 177, 255, 224, 255, 128, 128, 128, 128, 128,
            253, 9, 248, 251, 207, 208, 255, 192, 128, 128, 128, 175, 13, 224, 243, 193, 185, 249, 198, 255, 255, 128, 73, 17, 171, 221, 161, 179, 236, 167, 255, 234, 128,
            1, 95, 247, 253, 212, 183, 255, 255, 128, 128, 128, 239, 90, 244, 250, 211, 209, 255, 255, 128, 128, 128, 155, 77, 195, 248, 188, 195, 255, 255, 128, 128, 128,
            1, 24, 239, 251, 218, 219, 255, 205, 128, 128, 128, 201, 51, 219, 255, 196, 186, 128, 128, 128, 128, 128, 69, 46, 190, 239, 201, 218, 255, 228, 128, 128, 128,
            1, 191, 251, 255, 255, 128, 128, 128, 128, 128, 128, 223, 165, 249, 255, 213, 255, 128, 128, 128, 128, 128, 141, 124, 248, 255, 255, 128, 128, 128, 128, 128, 128,
            1, 16, 248, 255, 255, 128, 128, 128, 128, 128, 128, 190, 36, 230, 255, 236, 255, 128, 128, 128, 128, 128, 149, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128,
            1, 226, 255, 128, 128, 128, 128, 128, 128, 128, 128, 247, 192, 255, 128, 128, 128, 128, 128, 128, 128, 128, 240, 128, 255, 128, 128, 128, 128, 128, 128, 128, 128,
            1, 134, 252, 255, 255, 128, 128, 128, 128, 128, 128, 213, 62, 250, 255, 255, 128, 128, 128, 128, 128, 128, 55, 93, 255, 128, 128, 128, 128, 128, 128, 128, 128,
            128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128, 128,
            202, 24, 213, 235, 186, 191, 220, 160, 240, 175, 255, 126, 38, 182, 232, 169, 184, 228, 174, 255, 187, 128, 61, 46, 138, 219, 151, 178, 240, 170, 255, 216, 128,
            1, 112, 230, 250, 199, 191, 247, 159, 255, 255, 128, 166, 109, 228, 252, 211, 215, 255, 174, 128, 128, 128, 39, 77, 162, 232, 172, 180, 245, 178, 255, 255, 128,
            1, 52, 220, 246, 198, 199, 249, 220, 255, 255, 128, 124, 74, 191, 243, 183, 193, 250, 221, 255, 255, 128, 24, 71, 130, 219, 154, 170, 243, 182, 255, 255, 128,
            1, 182, 225, 249, 219, 240, 255, 224, 128, 128, 128, 149, 150, 226, 252, 216, 205, 255, 171, 128, 128, 128, 28, 108, 170, 242, 183, 194, 254, 223, 255, 255, 128,
            1, 81, 230, 252, 204, 203, 255, 192, 128, 128, 128, 123, 102, 209, 247, 188, 196, 255, 233, 128, 128, 128, 20, 95, 153, 243, 164, 173, 255, 203, 128, 128, 128,
            1, 222, 248, 255, 216, 213, 128, 128, 128, 128, 128, 168, 175, 246, 252, 235, 205, 255, 255, 128, 128, 128, 47, 116, 215, 255, 211, 212, 255, 255, 128, 128, 128,
            1, 121, 236, 253, 212, 214, 255, 255, 128, 128, 128, 141, 84, 213, 252, 201, 202, 255, 219, 128, 128, 128, 42, 80, 160, 240, 162, 185, 255, 205, 128, 128, 128,
            1, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 244, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128, 238, 1, 255, 128, 128, 128, 128, 128, 128, 128, 128,
        };
        private static readonly byte[] Near =
        {
            24, 7, 23, 25, 40, 6, 39, 41, 22, 26, 38, 42, 56, 5, 55, 57, 21, 27, 54, 58, 37, 43, 72, 4, 71, 73, 20, 28, 53, 59, 70, 74, 36, 44, 88, 69, 75, 52, 60, 3,
            87, 89, 19, 29, 86, 90, 35, 45, 68, 76, 85, 91, 51, 61, 104, 2, 103, 105, 18, 30, 102, 106, 34, 46, 84, 92, 67, 77, 101, 107, 50, 62, 120, 1, 119, 121, 83, 93, 17, 31,
            100, 108, 66, 78, 118, 122, 33, 47, 117, 123, 49, 63, 99, 109, 82, 94, 0, 116, 124, 65, 79, 16, 32, 98, 110, 48, 115, 125, 81, 95, 64, 114, 126, 97, 111, 80, 113, 127, 96, 112,
        };
    }
}
