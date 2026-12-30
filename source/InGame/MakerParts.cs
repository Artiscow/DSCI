using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
        private readonly Dictionary<Pic, Texture2D> small = new Dictionary<Pic, Texture2D>(); private readonly List<(VisualElement On, Pic Of, bool Whole)> smallWaits = new List<(VisualElement, Pic, bool)>(); private readonly List<(Pic Of, Task<BitmapImage> Work)> smallWork = new List<(Pic, Task<BitmapImage>)>();
        /// A small picture, as soon as it is its turn: hundreds of them at once would stop the game.
        private void ShowSmall(VisualElement on, Pic p, bool whole) { if (p == null) return; if (small.TryGetValue(p, out Texture2D t)) on.Picture(t, whole); else smallWaits.Add((on, p, whole)); }
        /// They are made beside the game, a few at a time, first those that are on the screen.
        private void NextSmall()
        {
            if (smallWaits.Count == 0 && smallWork.Count == 0) return;
            float began = Time.realtimeSinceStartup; var damaged = new List<Pic>();
            for (int n = 0; n < smallWork.Count && Time.realtimeSinceStartup - began < .008f; )
            {
                var (p, work) = smallWork[n]; if (!work.IsCompleted) { n++; continue; }
                smallWork.RemoveAt(n); small[p] = null; BitmapImage b = work.Result ?? Smalls.Get(p.Kept); if (b == null) { damaged.Add(p); continue; }   // what did not work beside the game gets a second try here
                try { small[p] = Faces.Picture(b); } catch (Exception) { }
            }
            smallWaits.RemoveAll(w =>
            {
                if (w.On.panel == null) return true;
                if (small.TryGetValue(w.Of, out Texture2D t)) { w.On.Picture(t, w.Whole); return true; }
                return false;
            });
            if (smallWaits.Count > 0 && smallWork.Count < Smalls.AtOnce)
            {
                Rect seen = scroll.worldBound;
                foreach (var w in smallWaits.OrderBy(w => w.On.worldBound.Overlaps(seen) ? 0 : 1))
                {
                    if (smallWork.Any(x => x.Of == w.Of)) continue;
                    byte[] from = w.Of.Kept; smallWork.Add((w.Of, Task.Run(() => Smalls.Get(from)))); if (smallWork.Count >= Smalls.AtOnce) break;
                }
            }
            if (damaged.Count > 0 && hosted == null) Damaged(damaged);
        }
        /// Pictures of a saved item are only unpacked here, so it turns out late that one cannot be read. A card or prize needs a new one then, a page keeps its file.
        private void Damaged(List<Pic> those)
        {
            foreach (Entry e in Item.Entries.Where(e => those.Contains(e.Art))) { if (e.Own == e.Art) e.Own = null; e.Art = null; }
            Item.Problem = Item.Problem ?? "one of its pictures is damaged"; ShowNotice(); RefreshEntries();
        }
        private void ForgetSmall()
        {
            smallWaits.Clear(); foreach (var w in smallWork) w.Work.ContinueWith(t => t.Result?.Free()); smallWork.Clear();
            foreach (Texture2D t in small.Values) if (t != null) UnityEngine.Object.Destroy(t); small.Clear();
        }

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
            private IEnumerator<VisualElement> rest;   // the tiles that are still to be made
            /// Shows these tiles instead of the old ones. With `bySteps` they follow over the next frames: hundreds of them at once would stop the game.
            public void Fill(IEnumerable<VisualElement> tiles, bool bySteps) { Drop(); Tiles.Clear(); strip.Clear(); rest = tiles.GetEnumerator(); Next(bySteps ? Step : float.MaxValue); }
            private const float Step = .004f;
            /// Once a frame.
            public void Next(float most = Step)
            {
                float began = Time.realtimeSinceStartup;
                while (rest != null)
                {
                    if (!rest.MoveNext()) { rest = null; return; }
                    Tiles.Add(rest.Current); strip.Add(rest.Current); if (Time.realtimeSinceStartup - began > most) return;
                }
            }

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
