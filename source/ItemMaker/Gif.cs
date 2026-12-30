using System;
using System.Collections.Generic;

namespace ItemMaker
{
    /// Reads the pictures of a GIF (GIF87a, GIF89a), each by itself, so that several threads can unpack them.
    internal static class Gif
    {
        public static bool Is(byte[] b) => b.Length > 13 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8';

        /// More than one picture, and not too large to play.
        public static bool Moves(byte[] b) => Is(b) && Parts(b, out int w, out int h).Count > 1 && Math.Max(w, h) <= Pic.MaxSide;

        /// All pictures that are complete, without unpacking them. The size is the one of the whole.
        public static List<Part> Parts(byte[] b, out int w, out int h)
        {
            w = Two(b, 6); h = Two(b, 8); var all = new List<Part>(); var p = new Part();
            try
            {
                for (int at = 13 + Colours(b[10]); at < b.Length && b[at] != 0x3B;)
                {
                    if (b[at] == 0x21)
                    {
                        if (b[at + 1] == 0xF9 && b[at + 2] >= 4)   // belongs to the next picture
                        {
                            int how = b[at + 3], after = how >> 2 & 7;
                            p.Time = Two(b, at + 4) * 10; p.Clear = (how & 1) == 1 ? b[at + 6] : -1; p.After = after == 2 ? 1 : after == 3 ? 2 : 0;
                        }
                        at = Skip(b, at + 2); continue;
                    }
                    if (b[at] != 0x2C) break;
                    p.From = at; p.X = Two(b, at + 1); p.Y = Two(b, at + 3); p.W = Two(b, at + 5); p.H = Two(b, at + 7); p.Over = true;
                    p.To = at = Skip(b, at + 10 + Colours(b[at + 9]) + 1);
                    if (p.W > 0 && p.H > 0) all.Add(p);
                    p = new Part();
                }
            }
            catch (IndexOutOfRangeException) { }   // the end of the file is missing
            if (all.Count > 0) { w = Math.Max(w, all[0].X + all[0].W); h = Math.Max(h, all[0].Y + all[0].H); }
            return all;
        }

        /// One of them, rows from the top, 4 bytes each: blue, green, red, alpha. It is only there until the room is used again.
        /// What cannot be read of a damaged one is see-through.
        public static byte[] Read(byte[] b, Part p, Room room)
        {
            int w = p.W, h = p.H, size = w * h, how = b[p.From + 9], at = p.From + 10 + Colours(how);
            byte[] px = room.Bytes(0, size * 4); Array.Clear(px, 0, size * 4);
            int colours = Colours((how & 0x80) != 0 ? how : b[10]) / 3, list = (how & 0x80) != 0 ? p.From + 10 : 13;
            int least = b[at++]; if (least < 1 || least > 11) return px;

            // each code stands for a row of colours: the row of an earlier code, and one more
            int[] before = room.Ints(0, 4096); byte[] last = room.Bytes(1, 4096), row = room.Bytes(2, 4097);
            int clear = 1 << least, wide = least + 1, next = clear + 2, old = -1, first = 0, bits = 0, have = 0, left = 0;
            bool mixed = (how & 0x40) != 0; int pass = 0, step = mixed ? 8 : 1, x = 0, y = 0;   // mixed: every 8th row first, then those between
            for (int done = 0; done < size;)
            {
                while (have < wide)
                {
                    if (left == 0 && (at >= p.To || (left = b[at++]) == 0)) return px;
                    bits |= b[at++] << have; have += 8; left--;
                }
                int code = bits & (1 << wide) - 1, n = 0, c = code; bits >>= wide; have -= wide;
                if (code == clear) { wide = least + 1; next = clear + 2; old = -1; continue; }
                if (code == clear + 1 || code > next || code >= next && old < 0) return px;
                if (code == next) { row[n++] = (byte)first; c = old; }
                while (c >= clear) { row[n++] = last[c]; c = before[c]; }
                row[n++] = (byte)(first = c);
                if (old >= 0 && next < 4096) { before[next] = old; last[next] = (byte)first; if (++next == 1 << wide && wide < 12) wide++; }
                old = code;
                while (n > 0 && done < size)
                {
                    c = row[--n]; done++;
                    if (c != p.Clear && c < colours) { int to = (y * w + x) * 4, from = list + c * 3; px[to] = b[from + 2]; px[to + 1] = b[from + 1]; px[to + 2] = b[from]; px[to + 3] = 255; }
                    if (++x < w) continue;
                    x = 0; y += step;
                    while (mixed && y >= h && pass < 3) { pass++; y = 8 >> pass; step = 16 >> pass; }
                }
            }
            return px;
        }

        /// How long a list of colours is, from the byte that tells of it.
        private static int Colours(int how) => (how & 0x80) != 0 ? 3 * (2 << (how & 7)) : 0;
        private static int Two(byte[] b, int at) => b[at] | b[at + 1] << 8;
        /// Behind the blocks that begin here.
        private static int Skip(byte[] b, int at) { while (b[at] != 0) at += b[at] + 1; return at + 1; }
    }
}
