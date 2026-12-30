using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CustomItems.Shared;
using Hshop;
using Hshop.Game;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomItems
{
    /// Turns a cover picture into the packaging sheet ("skin") the game's models are textured with. Where the front,
    /// back and spine sit on the sheet is read from the model's own UVs, so it follows the game if a layout changes.
    internal static class Art
    {
        private const int Size = 2048;

        public static Texture2D Load(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!t.LoadImage(File.ReadAllBytes(path)))
            {
                Object.Destroy(t);
                throw new Exception(Path.GetFileName(path) + " is not a readable PNG or JPG");
            }
            return t;
        }

        public static Outline Trace(Texture2D t)
        {
            Outline.Grid(t.width, t.height, out int gw, out int gh);
            return Outline.Trace(Alpha(t, gw, gh), gw, gh);
        }

        /// How solid the picture is, as gw x gh values with the first row at the top.
        public static byte[] Alpha(Texture2D t, int gw, int gh)
        {
            int mip = 0;
            while (mip + 1 < t.mipmapCount && (t.width >> (mip + 1)) >= gw && (t.height >> (mip + 1)) >= gh) mip++;
            Color32[] px = t.GetPixels32(mip);
            int w = Mathf.Max(1, t.width >> mip), h = Mathf.Max(1, t.height >> mip);
            var a = new byte[gw * gh];
            for (int y = 0; y < gh; y++)
                for (int x = 0; x < gw; x++) a[y * gw + x] = px[(h - 1 - Mathf.Min(h - 1, (int)((y + .5f) * h / gh))) * w + Mathf.Min(w - 1, (int)((x + .5f) * w / gw))].a;
            return a;
        }

        /// A small copy for the shop's pages, with its see-through parts.
        public static Texture2D Small(Texture2D t)
        {
            int mip = 0;
            while (mip + 1 < t.mipmapCount && Mathf.Max(t.width, t.height) >> mip > 700) mip++;
            var s = new Texture2D(Mathf.Max(1, t.width >> mip), Mathf.Max(1, t.height >> mip), TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            s.SetPixels32(t.GetPixels32(mip));
            s.Apply(false, true);
            return s;
        }

        /// See-through parts become white card.
        public static Texture2D OnWhite(Texture2D t)
        {
            Color32[] px = t.GetPixels32();
            bool clear = false;
            for (int i = 0; i < px.Length && !clear; i++) clear = px[i].a < 255;
            if (!clear) return t;
            for (int i = 0; i < px.Length; i++) if (px[i].a < 255) px[i] = Color32.LerpUnclamped(new Color32(255, 255, 255, 255), new Color32(px[i].r, px[i].g, px[i].b, 255), px[i].a / 255f);
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        /// Compresses the texture where its size allows it and hands it over to the GPU. Keep: takes a copy for the next start.
        public static Texture2D Finish(Texture2D t, string name, Kept keep = null)
        {
            Dress(t, name);
            if (t.width % 4 == 0 && t.height % 4 == 0) t.Compress(false);
            keep?.Add(t);
            t.Apply(false, true);
            return t;
        }

        public static void Dress(Texture2D t, string name)
        {
            t.name = name;
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
        }

        /// Null when the model shows the plain cover (tapestry, pillow cover) or its mesh cannot be read.
        public static Texture2D BuildSkin(Product prefab, CatalogueItem line, Texture2D cover, string backPath, string spinePath, ItemMaker.Pic picture = null, Kept keep = null)
        {
            if (!prefab.FindCoverSlot()) return null;
            MeshFilter mf = prefab.coverRenderer.GetComponent<MeshFilter>();
            Mesh mesh = mf != null ? mf.sharedMesh : null;
            if (mesh == null || !mesh.isReadable) return null;

            Quaternion toRoot = Quaternion.Inverse(prefab.transform.rotation) * prefab.coverRenderer.transform.rotation;
            Vector4 front = prefab.frontUV;
            // Clear files and mouse pads: there the game's "front" is only the card at the top of the bag, the product behind it has a larger place.
            if (line.format == ProductFormat.Goods && front != new Vector4(0f, 0f, 1f, 1f) && Region(mesh, prefab.coverSlot, toRoot, Vector3.forward, 0.95f, front, out Vector4 product, null)
                && (product.z - product.x) * (product.w - product.y) > (front.z - front.x) * (front.w - front.y) * 1.5f) return Bagged(mesh, prefab, toRoot, line, cover, front, product, backPath, spinePath, picture, keep);
            if (front == new Vector4(0f, 0f, 1f, 1f))
            {
                // No atlas noted on the prefab: the front is whatever part of the sheet faces forward.
                if (!Region(mesh, prefab.coverSlot, toRoot, Vector3.forward, 0.95f, null, out front, null)) return null;
                if (front.x < 0.01f && front.y < 0.01f && front.z > 0.99f && front.w > 0.99f) return null;
            }

            var swatches = new List<Vector2>();
            bool hasBack = Region(mesh, prefab.coverSlot, toRoot, Vector3.back, 0.95f, front, out Vector4 back, swatches);
            bool hasSpine = Region(mesh, prefab.coverSlot, toRoot, ProductFormats.SpineSide(line.format), ProductFormats.RightBound(line.format) ? 0.5f : 0.95f, front, out Vector4 spine, swatches);
            Region(mesh, prefab.coverSlot, toRoot, Vector3.up, 0.95f, front, out _, swatches);

            Plugin.Log.LogDebug($"{line.id}: front {front:F3} back {(hasBack ? back.ToString("F3") : "-")} spine {(hasSpine ? spine.ToString("F3") : "-")}");

            Picture pic = new Picture(cover);
            Color32 accent = pic.Average(0.8f);
            var px = new Color32[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = accent;

            if (hasBack)
            {
                if (backPath != null) DrawFile(px, backPath, back);
                else
                {
                    // A small copy of the cover on the plain back, as the game's own books have it.
                    float w = (back.z - back.x) * 0.5f, h = (back.w - back.y) * 0.5f;
                    float x = back.x + (back.z - back.x) * 0.25f, y = back.y + (back.w - back.y) * 0.32f;
                    pic.Draw(px, new Vector4(x, y, x + w, y + h), 0);
                }
            }
            if (hasSpine)
            {
                if (spinePath != null) DrawFile(px, spinePath, spine);
                else pic.Draw(px, spine, 0);
            }
            pic.Draw(px, front, 6);

            // Page edges are textured from a single point of the sheet; price stickers from their own corner.
            var paper = new Color32(242, 238, 228, 255);
            foreach (Vector2 s in swatches)
                if (!Inside(s, front)) Fill(px, new Vector4(s.x, s.y, s.x, s.y), 8, paper);
            MeshFilter label = prefab.sticker != null ? prefab.sticker.GetComponentInChildren<MeshFilter>(true) : null;
            if (label != null && label.sharedMesh != null && label.sharedMesh.isReadable && label.sharedMesh.uv.Length > 0)
            {
                Vector4 r = new Vector4(1f, 1f, 0f, 0f);
                foreach (Vector2 u in label.sharedMesh.uv) r = Grow(r, u);
                if (r.w <= front.y + 0.02f || r.x >= front.z - 0.02f) Fill(px, r, 0, new Color32(250, 250, 246, 255));
            }

            var skin = new Texture2D(Size, Size, TextureFormat.RGB24, true);
            skin.SetPixels32(px);
            skin.Apply(true);
            return Finish(skin, line.id + "_skin", keep);
        }

        /// The sheet of a product in a clear bag: the product with the cover, and the card at the top with a picture of its own.
        private static Texture2D Bagged(Mesh mesh, Product prefab, Quaternion toRoot, CatalogueItem line, Texture2D cover, Vector4 card, Vector4 product, string backPath, string cardPath, ItemMaker.Pic picture, Kept keep)
        {
            var swatches = new List<Vector2>();
            bool any = Region(mesh, prefab.coverSlot, toRoot, Vector3.back, 0.95f, null, out Vector4 back, swatches), two = Region(mesh, prefab.coverSlot, toRoot, Vector3.back, 0.95f, back, out Vector4 cardBack, null);
            if (any && !two) cardBack = back;   // the underside of a mouse pad is plain rubber
            Region(mesh, prefab.coverSlot, toRoot, Vector3.up, 0.95f, null, out _, swatches);
            Plugin.Log.LogDebug($"{line.id}: product {product:F3} card {card:F3} back {(two ? back.ToString("F3") : "-")} back of the card {(any ? cardBack.ToString("F3") : "-")}");

            var paper = new Color32(248, 246, 240, 255); var px = new Color32[Size * Size]; for (int i = 0; i < px.Length; i++) px[i] = paper;
            var pic = new Picture(cover); if (two) { if (backPath != null) DrawFile(px, backPath, back); else pic.Draw(px, back, 4); }
            Texture2D top = null;
            try { top = cardPath != null ? Load(cardPath) : Read(ItemMaker.HeaderCard.Make(line.titleEn, line.circle, (card.z - card.x) / (card.w - card.y), picture).Bytes); } catch (Exception e) { Plugin.Log.LogWarning(line.id + ": its card is plain. " + e.Message); }
            if (top != null)
            {
                var p = new Picture(top); if (any) { if (!two && backPath != null) DrawFile(px, backPath, cardBack); else p.Draw(px, cardBack, 4); }
                p.Draw(px, card, 4); Object.Destroy(top);
            }
            pic.Draw(px, product, 0);
            foreach (Vector2 s in swatches) if (!Inside(s, product) && !Inside(s, card)) Fill(px, new Vector4(s.x, s.y, s.x, s.y), 8, paper);
            var skin = new Texture2D(Size, Size, TextureFormat.RGB24, true); skin.SetPixels32(px); skin.Apply(true); return Finish(skin, line.id + "_skin", keep);
        }
        private static Texture2D Read(byte[] b) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); if (t.LoadImage(b)) return t; Object.Destroy(t); return null; }

        /// A rectangle of the 2048 sheet, in pixels from its top left, as texture coordinates.
        private static Vector4 At(float x0, float y0, float x1, float y1) => new Vector4(x0 / Size, 1f - y1 / Size, x1 / Size, 1f - y0 / Size);

        private static Color32[] Sheet(Color32 c)
        {
            var px = new Color32[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            return px;
        }

        private static Texture2D Done(Color32[] px, string name, Kept keep)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGB24, true);
            t.SetPixels32(px);
            t.Apply(true);
            return Finish(t, name, keep);
        }

        /// The print of a booster pack, laid out like the game's: the front with room for the seals, and the back.
        public static Texture2D PackSheet(Texture2D front, string id, Kept keep)
        {
            var pic = new Picture(front);
            Color32[] px = Sheet(pic.Average(.35f));
            pic.Draw(px, At(106, 150, 916, 1290), 0);
            pic.Draw(px, At(1140, 160, 1480, 640), 0);
            return Done(px, id + "_pack_skin", keep);
        }

        /// The print of a booster box: front, back, lid, bottom and sides.
        public static Texture2D BoxSheet(Texture2D front, Texture2D pack, string id, Kept keep)
        {
            Picture pic = new Picture(front), small = new Picture(pack);
            Color32[] px = Sheet(pic.Average(.35f));
            pic.Draw(px, At(7, 7, 940, 568), 6);
            pic.Draw(px, At(1007, 7, 1940, 568), 6);
            pic.Draw(px, At(7, 627, 940, 1116), 6);
            small.Draw(px, At(7, 1177, 496, 1738), 6);
            small.Draw(px, At(567, 1177, 1056, 1738), 6);
            return Done(px, id + "_box_skin", keep);
        }

        private static void DrawFile(Color32[] px, string path, Vector4 rect)
        {
            Texture2D t = Load(path);
            new Picture(t).Draw(px, rect, 4);
            Object.Destroy(t);
        }

        /// The sheet area used by the triangles facing `dir`, without those inside `skip`: the largest connected
        /// piece, so neighbouring parts of the sheet are never taken for one. Triangles collapsed to a point of the
        /// sheet are colour swatches and are collected separately.
        private static bool Region(Mesh mesh, int slot, Quaternion toRoot, Vector3 dir, float minDot, Vector4? skip, out Vector4 rect, List<Vector2> swatches)
        {
            rect = new Vector4(1f, 1f, 0f, 0f);
            if (slot >= mesh.subMeshCount) return false;
            Vector3[] v = mesh.vertices;
            Vector2[] uv = mesh.uv;
            if (uv.Length != v.Length) return false;
            int[] t = mesh.GetTriangles(slot);

            var parent = new Dictionary<Vector2Int, Vector2Int>();   // union-find over the sheet points
            Vector2Int Root(Vector2Int k)
            {
                while (parent.TryGetValue(k, out Vector2Int up) && up != k) k = up;
                return k;
            }
            Vector2Int Key(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x * 8192f), Mathf.RoundToInt(p.y * 8192f));

            var tris = new List<int>();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 n = toRoot * Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (n.sqrMagnitude < 1e-14f || Vector3.Dot(n.normalized, dir) < minDot) continue;
                Vector2 a = uv[t[i]], b = uv[t[i + 1]], c = uv[t[i + 2]];
                if (Area(a, b, c) < 1e-9f)
                {
                    if (swatches != null && !swatches.Contains(a)) swatches.Add(a);
                    continue;
                }
                if (skip.HasValue && Inside((a + b + c) / 3f, skip.Value)) continue;
                tris.Add(i);
                Vector2Int ra = Root(Key(a));
                parent[ra] = ra;
                parent[Root(Key(b))] = ra;
                parent[Root(Key(c))] = ra;
            }

            var area = new Dictionary<Vector2Int, float>();
            var rects = new Dictionary<Vector2Int, Vector4>();
            Vector2Int best = default;
            float most = 0f;
            foreach (int i in tris)
            {
                Vector2 a = uv[t[i]], b = uv[t[i + 1]], c = uv[t[i + 2]];
                Vector2Int r = Root(Key(a));
                area.TryGetValue(r, out float sum);
                if (!rects.TryGetValue(r, out Vector4 box)) box = rect;
                area[r] = sum += Area(a, b, c);
                rects[r] = Grow(Grow(Grow(box, a), b), c);
                if (sum > most) { most = sum; best = r; }
            }
            if (most <= 0f) return false;
            rect = rects[best];
            return true;
        }

        private static float Area(Vector2 a, Vector2 b, Vector2 c)
        {
            return Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y));
        }

        private static bool Inside(Vector2 p, Vector4 r)
        {
            return p.x >= r.x && p.x <= r.z && p.y >= r.y && p.y <= r.w;
        }

        private static Vector4 Grow(Vector4 r, Vector2 p)
        {
            return new Vector4(Mathf.Min(r.x, p.x), Mathf.Min(r.y, p.y), Mathf.Max(r.z, p.x), Mathf.Max(r.w, p.y));
        }

        private static void Fill(Color32[] px, Vector4 r, int pad, Color32 c)
        {
            int x0 = Mathf.Max(0, (int)(r.x * Size) - pad), x1 = Mathf.Min(Size - 1, (int)(r.z * Size) + pad);
            int y0 = Mathf.Max(0, (int)(r.y * Size) - pad), y1 = Mathf.Min(Size - 1, (int)(r.w * Size) + pad);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) px[y * Size + x] = c;
        }

        /// A picture drawn scaled into the sheet, cropped to fill, from the mip level nearest the size it is drawn at.
        private class Picture
        {
            private readonly Texture2D tex;
            public Picture(Texture2D t) { tex = t; }

            public Color32 Average(float shade)
            {
                Color32 c = tex.GetPixels32(tex.mipmapCount - 1)[0];
                return new Color32((byte)(c.r * shade), (byte)(c.g * shade), (byte)(c.b * shade), 255);
            }

            public void Draw(Color32[] px, Vector4 r, int bleed)
            {
                float dw = (r.z - r.x) * Size, dh = (r.w - r.y) * Size;
                if (dw < 1f || dh < 1f) return;
                Vector4 st = Product.CropST(tex.width, tex.height, dw / dh);
                int mip = Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(Mathf.Max(1f, tex.height * st.y / dh), 2f) + 0.3f), 0, tex.mipmapCount - 1);
                Color32[] src = tex.GetPixels32(mip);
                int sw = Mathf.Max(1, tex.width >> mip), sh = Mathf.Max(1, tex.height >> mip);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(r.x * Size) - bleed), x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(r.z * Size) + bleed);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(r.y * Size) - bleed), y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(r.w * Size) + bleed);
                if (x1 < x0) return;
                // Where each column comes from is the same for all rows, and the rows are shared out among the processor's cores.
                var left = new int[x1 - x0 + 1]; var part = new float[left.Length];
                for (int i = 0; i < left.Length; i++)
                {
                    float fx = (Mathf.Clamp01((x0 + i + 0.5f - r.x * Size) / dw) * st.x + st.z) * sw - 0.5f;
                    left[i] = Mathf.Clamp(Mathf.FloorToInt(fx), 0, sw - 1);
                    part[i] = Mathf.Clamp01(fx - left[i]);
                }
                Parallel.For(y0, y1 + 1, y =>
                {
                    float fy = (Mathf.Clamp01((y + 0.5f - r.y * Size) / dh) * st.y + st.w) * sh - 0.5f;
                    int ya = Mathf.Clamp(Mathf.FloorToInt(fy), 0, sh - 1), yb = Mathf.Min(ya + 1, sh - 1);
                    float ty = Mathf.Clamp01(fy - ya);
                    Color32[] from = src, to = px; int[] col = left; float[] mix = part;
                    int a = ya * sw, b = yb * sw, at = y * Size + x0, last = sw - 1;
                    for (int i = 0; i < col.Length; i++)
                    {
                        int xa = col[i], xb = xa < last ? xa + 1 : last; float tx = mix[i];
                        Color32 c = Color32.LerpUnclamped(Color32.LerpUnclamped(from[a + xa], from[a + xb], tx),
                                                          Color32.LerpUnclamped(from[b + xa], from[b + xb], tx), ty);
                        c.a = 255;
                        to[at + i] = c;
                    }
                });
            }
        }
    }
}
