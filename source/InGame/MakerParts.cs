using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems.Maker
{
    using ItemMaker;
    using static Kit;

    /// Small pictures of pages, cards and prizes, and putting them in another order.
    internal partial class MakerScreen
    {
        private readonly Dictionary<Pic, Texture2D> small = new Dictionary<Pic, Texture2D>(); private readonly Queue<(VisualElement, Pic, bool)> smallWaits = new Queue<(VisualElement, Pic, bool)>();
        /// A small picture, as soon as it is its turn: hundreds of them at once would stop the game.
        private void ShowSmall(VisualElement on, Pic p, bool whole) { if (p == null) return; if (small.TryGetValue(p, out Texture2D t)) on.Picture(t, whole); else smallWaits.Enqueue((on, p, whole)); }
        private void NextSmall()
        {
            float began = Time.realtimeSinceStartup;
            while (smallWaits.Count > 0 && Time.realtimeSinceStartup - began < .012f)
            {
                var (on, p, whole) = smallWaits.Dequeue(); if (on.panel == null) continue;
                if (!small.TryGetValue(p, out Texture2D t))
                {
                    try { var b = new BitmapImage { DecodePixelHeight = 244, StreamSource = new MemoryStream(p.Bytes) }; b.BeginInit(); b.EndInit(); t = b.Texture; BitmapSource.Textures.Remove(t); b.Free(); }
                    catch (Exception) { t = null; }
                    small[p] = t;
                }
                on.Picture(t, whole);
            }
        }
        private void ForgetSmall() { smallWaits.Clear(); foreach (Texture2D t in small.Values) if (t != null) UnityEngine.Object.Destroy(t); small.Clear(); }

        /// Pictures that can be dragged to another place: the picture follows the pointer, and an outline shows where it would land. The others stand still meanwhile.
        private class Sorter
        {
            public readonly List<VisualElement> Tiles = new List<VisualElement>(); public Func<bool> Can; public Func<int, Pic> Picture; public Action<int> Click; public Action<int, int> Move;
            private readonly MakerScreen screen; private readonly VisualElement strip; private int held = -1, target; private bool dragging; private Vector2 heldAt, over; private VisualElement ghost, outline;

            public Sorter(MakerScreen screen, VisualElement strip)
            {
                this.screen = screen; this.strip = strip;
                strip.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button != 0 || !Can() || (e.target as VisualElement)?.GetFirstOfType<Button>() != null) return; int n = At(e.position, false); if (n < 0) return;
                    held = n; dragging = false; heldAt = e.position; strip.CapturePointer(e.pointerId);
                });
                strip.RegisterCallback<PointerMoveEvent>(e =>
                {
                    if (held < 0 || !strip.HasPointerCapture(e.pointerId)) return; over = e.position; if (!dragging && (over - heldAt).magnitude < 8) return;
                    if (!dragging)
                    {
                        dragging = true; Tiles[held].style.opacity = .3f;
                        ghost = Col().Size(92, 116).Back(White).Border(2, Berry).Round(6); ghost.style.position = Position.Absolute; ghost.pickingMode = PickingMode.Ignore; ghost.style.opacity = .92f; screen.ShowSmall(ghost, Picture(held), true); screen.Root.Add(ghost); ghost.schedule.Execute(AtEdge).Every(25);
                        outline = Col().Border(3, Berry).Round(6); outline.style.position = Position.Absolute; outline.pickingMode = PickingMode.Ignore; strip.Add(outline);
                    }
                    Follow();
                });
                strip.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (held < 0) return; int from = held, to = target; bool moved = dragging; strip.ReleasePointer(e.pointerId); Drop();
                    if (!moved) Click(from); else if (to != from) Move(from, to);
                });
                strip.RegisterCallback<PointerCaptureOutEvent>(_ => Drop());
            }
            public void Clear() { Drop(); Tiles.Clear(); strip.Clear(); }
            public void Add(VisualElement tile) { Tiles.Add(tile); strip.Add(tile); }

            private void Follow()
            {
                Vector2 p = screen.Root.WorldToLocal(over); ghost.style.left = p.x + 12; ghost.style.top = p.y + 10; target = At(over, true);
                Rect r = Tiles[target].layout; outline.style.left = r.x; outline.style.top = r.y; outline.Size(r.width, r.height);
            }
            /// The picture at a place on the screen; with `near` the closest one.
            private int At(Vector2 p, bool near)
            {
                int best = -1; float least = float.MaxValue;
                for (int i = 0; i < Tiles.Count; i++) { Rect r = Tiles[i].worldBound; if (r.Contains(p)) return i; float far = (r.center - p).sqrMagnitude; if (near && far < least) { least = far; best = i; } }
                return best;
            }
            /// A long page goes on by itself while a picture is held at the top or bottom of the window.
            private void AtEdge()
            {
                ScrollView s = screen.scroll; Rect r = s.worldBound; float by = over.y < r.yMin + 40 ? -14 : over.y > r.yMax - 40 ? 14 : 0; if (ghost == null || by == 0) return;
                s.scrollOffset = new Vector2(0, Mathf.Clamp(s.scrollOffset.y + by, 0, Mathf.Max(0, s.contentContainer.layout.height - s.contentViewport.layout.height))); Follow();
            }
            private void Drop() { if (held >= 0 && held < Tiles.Count) Tiles[held].style.opacity = 1; held = -1; dragging = false; ghost?.RemoveFromHierarchy(); outline?.RemoveFromHierarchy(); ghost = outline = null; }
        }
    }
}
