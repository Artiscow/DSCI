using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UnityEngine;
using UnityEngine.UIElements;
using Color = UnityEngine.Color;

namespace CustomItems.Maker
{
    using ItemMaker;
    using static Kit;

    /// Words and shapes on pictures, and pictures seen large; the same as in the desktop program.
    internal partial class MakerScreen
    {
        public void EditPictures(string side) { if (panel == null && !busy) Edit(new ArtSession(Item, side), PicturesChanged); }
        private void PicturesChanged() { Touch(); ShowPictures(); if (Item.Format.IsSet) SetSide(Item.Format.Id == Sets.Cards ? "Pack" : "Machine card"); else NoSide(); }
        /// Which part of a picture shows. What was put on it stays where it is.
        private void CropPicture(ArtSession s, Action after)
        {
            if (panel != null || busy || !s.CanCrop) return;
            Lay(new CropPanel(s.Art, a => Try("The picture could not be finished. ", () => { s.Side.Art = a; s.Side.Touched = true; s.Finish(); after(); })));
        }
        private void Edit(ArtSession s, Action after)
        {
            if (panel != null || busy) return;
            Lay(new EditorPanel(s, () =>
            {
                Pic was = Item.Cover;
                Try("The picture could not be finished. ", () =>
                {
                    s.Finish();
                    if (Item.Format.Id == CustomItems.Shared.Charm.Id && Item.Cover != null) try { var c = Item.Cover.Charm; } catch (Exception ex) { Item.Cover = was; throw new Exception(ex.Message + "."); }
                    after();
                });
            }, (use, then) => Draw(new List<PictureUse> { use }, null, false, (f, at) => then(f[0]), 0, true)));
        }
        private void Enlarge(string side)
        {
            var all = new List<ZoomPanel.Shot>(); int at = 0;
            foreach (var x in new[] { ("cover", cover.Name, Item.Cover), ("spine", "Spine", Item.Spine), ("back", "Back", Item.Back) }) if (x.Item3 != null) { if (x.Item1 == side) at = all.Count; all.Add(new ZoomPanel.Shot(x.Item2, () => x.Item3)); }
            if (panel == null) Lay(new ZoomPanel(all, at));
        }
        private void EnlargePage(int n) { if (panel == null) Lay(new ZoomPanel(Item.Pages.Select((p, i) => new ZoomPanel.Shot("Page " + (i + 1), () => p)).ToList(), n)); }

        /// A picture as large as the screen allows: the wheel makes it larger, dragging moves it.
        internal class ZoomPanel : Sheet
        {
            public class Shot { public readonly string Name; public readonly Func<Pic> Pic; public Shot(string name, Func<Pic> pic) { Name = name; Pic = pic; } }
            private readonly List<Shot> shots; internal readonly Lens Lens = new Lens(); internal int At;
            private readonly VisualElement stage = Col(), image = Col(); private readonly Label name = Text("", 17, true, null, false), size = Text("", 15, false, Soft, false); private readonly Button before, after;
            private Texture2D texture; private Vector2? grab; private double gx, gy;

            public ZoomPanel(List<Shot> shots, int at, string use = null, Action<int> then = null)
            {
                this.shots = shots; At = Math.Max(0, at); this.Back(Page).Round(10); style.overflow = Overflow.Hidden;
                stage.Back(Ink); stage.style.flexGrow = 1; stage.style.flexBasis = 0; stage.style.overflow = Overflow.Hidden; image.style.position = Position.Absolute; image.Back(Pink); image.pickingMode = PickingMode.Ignore; stage.Add(image);
                before = Small("Previous", () => Go(-1)); after = Small("Next", () => Go(1)).Gap(0, 0, 0, 6);
                Add(stage); Add(Row().Pad(12, 20).Put(name, size.Gap(0, 0, 0, 12), Kit.Fill(), shots.Count > 1 ? before : null, shots.Count > 1 ? after : null, Small("Close", Close).Pad(12, 18).Gap(0, 0, 0, 20), use != null ? Primary(use, () => { int n = At; Close(); then(n); }).Gap(0, 0, 0, 8) : null));
                stage.RegisterCallback<GeometryChangedEvent>(_ => Place());
                stage.RegisterCallback<WheelEvent>(e => { Vector2 p = stage.WorldToLocal(e.mousePosition); Zoom(e.delta.y < 0 ? 1.25 : .8, p.x - stage.layout.width / 2, p.y - stage.layout.height / 2); e.StopPropagation(); });
                stage.RegisterCallback<PointerDownEvent>(e => { if (e.clickCount == 2) { if (Lens.Scale > 1) { Lens.Reset(); Place(); } else Zoom(3, e.localPosition.x - stage.layout.width / 2, e.localPosition.y - stage.layout.height / 2); return; } grab = e.localPosition; gx = Lens.X; gy = Lens.Y; stage.CapturePointer(e.pointerId); });
                stage.RegisterCallback<PointerMoveEvent>(e => { if (grab is Vector2 g) { Lens.X = gx + e.localPosition.x - g.x; Lens.Y = gy + e.localPosition.y - g.y; Place(); } });
                stage.RegisterCallback<PointerUpEvent>(e => { grab = null; stage.ReleasePointer(e.pointerId); });
                Go(0);
            }
            internal void Go(int by)
            {
                int to = At + by; if (to < 0 || to >= shots.Count) return;
                At = to; Lens.Reset(); Drop();
                try { texture = shots[At].Pic().Full().Texture; BitmapSource.Textures.Remove(texture); } catch (Exception) { }
                image.Picture(texture); image.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); name.text = shots[At].Name; before.SetEnabled(At > 0); after.SetEnabled(At < shots.Count - 1); Place();
            }
            internal void Zoom(double k, double x, double y) { Lens.By(k, x, y, 16); Place(); }
            private void Place()
            {
                size.text = texture == null ? "This picture could not be read." : texture.width + " x " + texture.height + (Lens.Scale > 1 ? ", " + Math.Round(Lens.Scale * 100) + "%" : "") + ". Scroll to zoom in.";
                double vw = stage.layout.width, vh = stage.layout.height; if (texture == null || double.IsNaN(vw) || vw < 20) return;
                double k = Lens.Fit(texture.width, texture.height, vw - 24, vh - 24), w = texture.width * k, h = texture.height * k; Lens.Hold(w, h, vw, vh); w *= Lens.Scale; h *= Lens.Scale;
                image.Size((float)w, (float)h); image.style.left = (float)((vw - w) / 2 + Lens.X); image.style.top = (float)((vh - h) / 2 + Lens.Y);
            }
            private void Drop() { if (texture != null) UnityEngine.Object.Destroy(texture); texture = null; }
            public override void Close() { RemoveFromHierarchy(); Drop(); }
        }

        /// The frame is dragged over the whole picture.
        internal class CropPanel : Sheet
        {
            internal readonly Artwork Art; private readonly VisualElement stage = Col(), image = Col(), marks = Col(); private readonly Auto zoom; private Vector2? grab;
            public CropPanel(Artwork art, Action<Artwork> use)
            {
                Art = art.Copy(); this.Back(Page).Round(10); focusable = true;
                Add(Col().Pad(14, 24).Put(Text("Which part should show?", 26, true), Hint("Drag the frame to where you want it. Scroll to make it smaller or larger.").Gap(4)));
                stage.Back(White); stage.style.flexGrow = 1; stage.style.flexBasis = 0; stage.style.overflow = Overflow.Hidden; Add(stage);
                image.style.position = marks.style.position = Position.Absolute; image.pickingMode = marks.pickingMode = PickingMode.Ignore; image.Back(Pink).Picture(Art.Base.Image.Texture); image.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
                marks.style.left = marks.style.top = marks.style.right = marks.style.bottom = 0; stage.Put(image, marks); marks.generateVisualContent += Marks;
                zoom = new Auto("Zoom", 100, v => Math.Round(v) + "%", 500, 5); zoom.Range(100, 500, 100); zoom.Set(Art.Zoom * 100); zoom[0].style.width = 60; zoom[2].style.width = 60; zoom.style.width = 420; zoom.Changed = () => { Art.FrameZoom((zoom.Value ?? 100) / 100); marks.MarkDirtyRepaint(); };
                Add(Row().Pad(12, 24).Put(zoom, Kit.Fill(), Small("Cancel", Close).Pad(12, 18), Primary("Use this part", () => { Close(); use(Art); }).Gap(0, 0, 0, 8)));
                stage.RegisterCallback<GeometryChangedEvent>(_ => Place());
                stage.RegisterCallback<WheelEvent>(e => { Art.FrameZoom(Art.Zoom * (e.delta.y < 0 ? 1.1 : 1 / 1.1)); zoom.Set(Art.Zoom * 100); marks.MarkDirtyRepaint(); e.StopPropagation(); });
                stage.RegisterCallback<PointerDownEvent>(e => { stage.CapturePointer(e.pointerId); Down(e.localPosition); });
                stage.RegisterCallback<PointerMoveEvent>(e => { if (grab != null) Move(e.localPosition); });
                stage.RegisterCallback<PointerUpEvent>(e => { grab = null; stage.ReleasePointer(e.pointerId); });
            }
            private UnityEngine.Rect Whole { get { float vw = stage.layout.width, vh = stage.layout.height; BitmapSource b = Art.Base.Image; float k = (float)Lens.Fit(b.PixelWidth, b.PixelHeight, Math.Max(20, vw - 40), Math.Max(20, vh - 40)), w = b.PixelWidth * k, h = b.PixelHeight * k; return new UnityEngine.Rect((vw - w) / 2, (vh - h) / 2, w, h); } }
            internal UnityEngine.Rect Part { get { UnityEngine.Rect r = Whole; System.Windows.Rect f = Art.Frame(); return new UnityEngine.Rect(r.x + (float)f.X * r.width, r.y + (float)f.Y * r.height, (float)f.Width * r.width, (float)f.Height * r.height); } }
            internal void Down(Vector2 p) { UnityEngine.Rect f = Part; grab = f.Contains(p) ? p - f.position : f.size / 2; Move(p); }
            internal void Move(Vector2 p) { UnityEngine.Rect r = Whole; Vector2 g = grab ?? Vector2.zero; Art.FrameTo((p.x - g.x - r.x) / r.width, (p.y - g.y - r.y) / r.height); marks.MarkDirtyRepaint(); }
            private void Place() { UnityEngine.Rect r = Whole; if (float.IsNaN(r.width)) return; image.Size(r.width, r.height); image.style.left = r.x; image.style.top = r.y; marks.MarkDirtyRepaint(); }
            private void Marks(MeshGenerationContext m)
            {
                Painter2D d = m.painter2D; UnityEngine.Rect r = Whole, p = Part; if (float.IsNaN(r.width)) return;
                void Box4(UnityEngine.Rect q) { d.MoveTo(q.min); d.LineTo(new Vector2(q.xMax, q.y)); d.LineTo(q.max); d.LineTo(new Vector2(q.x, q.yMax)); d.ClosePath(); }
                foreach (var q in new[] { new UnityEngine.Rect(r.x, r.y, r.width, p.y - r.y), new UnityEngine.Rect(r.x, p.yMax, r.width, r.yMax - p.yMax), new UnityEngine.Rect(r.x, p.y, p.x - r.x, p.height), new UnityEngine.Rect(p.xMax, p.y, r.xMax - p.xMax, p.height) })
                    if (q.width > .5f && q.height > .5f) { d.fillColor = new Color(.1f, .06f, .09f, .65f); d.BeginPath(); Box4(q); d.Fill(); }
                foreach (var (c, w) in new[] { (White, 4f), (Berry, 2f) }) { d.strokeColor = c; d.lineWidth = w; d.BeginPath(); Box4(p); d.Stroke(); }
            }
            public override void Close() => RemoveFromHierarchy();
        }

        internal class EditorPanel : Sheet
        {
            internal readonly ArtSession Session; internal readonly Lens Lens = new Lens(); private readonly Action use; private readonly Action<PictureUse, Action<string>> make;
            private readonly VisualElement form, tabs = Row(), stage = Col(), paper = Col(), marks = Col(); private readonly ScrollView scroll; private readonly Button undo, redo; private readonly Label hint, asking; private readonly VisualElement ends, sure; private Label error;
            private readonly IVisualElementScheduledItem timer; private Texture2D picture; private byte[] pixels, flipped; private bool moving, dirty = true, all = true, closed; private string shown; private int pointer = -1; private Vector2? pan; private double px, py;
            private readonly Dictionary<string, Texture2D> samples = new Dictionary<string, Texture2D>(); private readonly Queue<(FontFile, VisualElement)> waiting = new Queue<(FontFile, VisualElement)>();
            internal double Took;    // milliseconds of the last drawing

            public EditorPanel(ArtSession s, Action use, Action<PictureUse, Action<string>> make)
            {
                Session = s; this.use = use; this.make = make; style.flexDirection = FlexDirection.Row; this.Back(Page).Round(10); focusable = true;
                VisualElement left = Col(); left.style.width = 470; left.style.flexShrink = 0; scroll = Scroll(); scroll.style.flexBasis = 0; form = scroll.contentContainer.Pad(14, 24); left.Add(scroll); Add(left);

                VisualElement right = Col().Back(White).Round(10); right.style.flexGrow = 1; right.style.flexBasis = 0; right.style.minWidth = 0;
                undo = Small("Undo", () => { Session.Undo(); Again(); }); redo = Small("Redo", () => { Session.Redo(); Again(); }).Gap(0, 0, 0, 6);
                right.Add(Row().Pad(12, 20).Put(tabs, Kit.Fill(), undo, redo));
                stage.style.flexGrow = 1; stage.style.flexBasis = 0; stage.style.overflow = Overflow.Hidden; right.Add(stage);
                paper.style.position = marks.style.position = Position.Absolute; paper.pickingMode = marks.pickingMode = PickingMode.Ignore; paper.Back(Pink); marks.style.left = marks.style.top = marks.style.right = marks.style.bottom = 0; stage.Put(paper, marks); marks.generateVisualContent += Marks;
                hint = Hint(""); hint.style.flexGrow = 1; hint.style.flexShrink = 1;
                ends = Row().Put(Small("Cancel", Back).Pad(12, 18), Primary("Use it", () => { bool changed = Session.Changed; Close(); if (changed) this.use(); }).Gap(0, 0, 0, 8));
                asking = Text("Close without keeping your changes?", 16, true); sure = Row().Put(asking, Small("Keep editing", () => Ask(false)).Pad(12, 18).Gap(0, 0, 0, 14), Primary("Close", Close).Gap(0, 0, 0, 8)); sure.Show(false);
                right.Add(Row().Pad(12, 20).Put(hint, ends, sure)); Add(right);

                stage.RegisterCallback<GeometryChangedEvent>(_ => dirty = true);
                stage.RegisterCallback<WheelEvent>(e => { Vector2 p = stage.WorldToLocal(e.mousePosition); Lens.By(e.delta.y < 0 ? 1.25 : .8, p.x - stage.layout.width / 2, p.y - stage.layout.height / 2, 16); dirty = true; e.StopPropagation(); });
                stage.RegisterCallback<PointerDownEvent>(e => { Focus(); pointer = e.pointerId; stage.CapturePointer(pointer); if (e.button != 0) { pan = e.localPosition; px = Lens.X; py = Lens.Y; } else Down(e.localPosition); });
                stage.RegisterCallback<PointerMoveEvent>(e => { if (pointer < 0) return; if (pan is Vector2 g) { Lens.X = px + e.localPosition.x - g.x; Lens.Y = py + e.localPosition.y - g.y; dirty = true; } else Move(e.localPosition); });
                stage.RegisterCallback<PointerUpEvent>(e => { if (pointer < 0) return; stage.ReleasePointer(pointer); pointer = -1; if (pan != null) pan = null; else Up(); });
                RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.target is TextField || (e.target as VisualElement)?.GetFirstAncestorOfType<TextField>() != null) return;
                    double n = e.shiftKey ? .02 : .003;
                    if (e.ctrlKey && e.keyCode == KeyCode.Z) { Session.Undo(); Again(); } else if (e.ctrlKey && e.keyCode == KeyCode.Y) { Session.Redo(); Again(); } else if (e.ctrlKey && e.keyCode == KeyCode.D) { Session.Twin(); Again(); }
                    else if (Session.Selected == null) return;
                    else if (e.keyCode == KeyCode.Delete) { Session.Drop(); Again(); }
                    else if (e.keyCode == KeyCode.LeftArrow) Nudge(-n, 0); else if (e.keyCode == KeyCode.RightArrow) Nudge(n, 0); else if (e.keyCode == KeyCode.UpArrow) Nudge(0, -n); else if (e.keyCode == KeyCode.DownArrow) Nudge(0, n);
                    else return;
                    e.StopPropagation();
                });
                timer = schedule.Execute(Tick).Every(16);
                Again();
            }

            private void Nudge(double x, double y) { Session.Nudge(x, y); Steps(); dirty = true; }
            private void Ask(bool on) { sure.Show(on); ends.Show(!on); hint.Show(!on); }
            public override void Back() { if (Session.Changed && !sure.Shown()) Ask(true); else if (sure.Shown()) Ask(false); else Close(); }
            public override void Close()
            {
                if (closed) return;
                closed = true; timer.Pause(); RemoveFromHierarchy(); if (picture != null) UnityEngine.Object.Destroy(picture); foreach (Texture2D t in samples.Values) UnityEngine.Object.Destroy(t);
            }

            // ---- the picture

            private double fit; private double H => fit * Lens.Scale; private double W => H * Session.Art.Aspect;
            internal Vector2 Origin { get { double vw = stage.layout.width, vh = stage.layout.height; fit = Math.Max(10, Math.Min(vh - 50, (vw - 50) / Session.Art.Aspect)); Lens.Hold(fit * Session.Art.Aspect, fit, vw, vh); return new Vector2((float)((vw - W) / 2 + Lens.X), (float)((vh - H) / 2 + Lens.Y)); } }
            internal Vector2 Sized { get { _ = Origin; return new Vector2((float)W, (float)H); } }
            internal void Down(Vector2 p) { Vector2 o = Origin; Layer was = Session.Selected; Session.Down(p.x - o.x, p.y - o.y, W, H); if (Session.Selected != was) Again(); dirty = true; }
            internal void Move(Vector2 p) { Vector2 o = Origin; if (Session.Move(p.x - o.x, p.y - o.y, W, H)) { Steps(); moving = dirty = true; } }
            internal void Up() { moving = false; Session.Up(); Again(); }

            private void Tick()
            {
                if (closed) return;
                if (waiting.Count > 0) { var (f, to) = waiting.Dequeue(); if (to.panel != null || !samples.ContainsKey(f.Id)) to.Picture(Sample(f), true); to.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left); }
                if (!dirty || float.IsNaN(stage.layout.width) || stage.layout.width < 80) return;
                dirty = false; var clock = System.Diagnostics.Stopwatch.StartNew();
                Vector2 o = Origin; paper.style.left = o.x; paper.style.top = o.y; paper.Size((float)W, (float)H);
                // sharp on this screen, but never larger than is quick to draw
                double sharp = H * Math.Max(1, scaledPixelsPerPoint); if (sharp > 1500) sharp = 1500; if (sharp * Session.Art.Aspect > 1500) sharp = 1500 / Session.Art.Aspect;
                if (moving) sharp *= .55;   // follows the hand; drawn finely again when it stops
                int h = Math.Max(8, (int)sharp), w = Math.Max(4, (int)(sharp * Session.Art.Aspect));
                if (picture == null || picture.width != w || picture.height != h)
                {
                    if (picture != null) UnityEngine.Object.Destroy(picture);
                    picture = new Texture2D(w, h, TextureFormat.BGRA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; pixels = new byte[w * h * 4]; flipped = new byte[w * h * 4];
                    paper.Picture(picture); paper.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
                }
                Draw(Session.Art.Draw, w, h, picture, pixels, flipped); marks.MarkDirtyRepaint(); Took = clock.Elapsed.TotalMilliseconds;
            }
            private static void Draw(Action<DrawingContext, double, double, Func<Pic, BitmapSource>> what, int w, int h, Texture2D to, byte[] px, byte[] flip)
            {
                var v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen()) what(d, w, h, p => p.Image);
                var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(v); int row = w * 4; b.CopyPixels(px, row, 0); b.Free();
                for (int y = 0; y < h; y++) Buffer.BlockCopy(px, y * row, flip, (h - 1 - y) * row, row);
                to.SetPixelData(flip, 0); to.Apply(false);
            }
            private Texture2D Sample(FontFile f)
            {
                if (samples.TryGetValue(f.Id, out Texture2D t)) return t;
                int h = 52, w = Math.Min(500, (int)(Lettering.Of(f.Name, f.Id, false, 0, 1).Width * 38) + 8);
                t = new Texture2D(w, h, TextureFormat.BGRA32, false) { hideFlags = HideFlags.HideAndDontSave };
                Draw((d, a, b, full) => new Layer { Text = f.Name, Font = f.Id, Size = 38.0 / h, Color = "#2A1830", Line = "" }.Draw(d, a, b, full), w, h, t, new byte[w * h * 4], new byte[w * h * 4]);
                return samples[f.Id] = t;
            }

            private void Marks(MeshGenerationContext m)
            {
                Painter2D d = m.painter2D; Vector2 o = Origin; float w = (float)W, h = (float)H;
                void Way(Color c, float width, bool close, params Vector2[] p) { d.strokeColor = c; d.lineWidth = width; d.BeginPath(); d.MoveTo(p[0]); foreach (Vector2 q in p.Skip(1)) d.LineTo(q); if (close) d.ClosePath(); d.Stroke(); }
                Way(Line, 1, true, o, o + new Vector2(w, 0), o + new Vector2(w, h), o + new Vector2(0, h));
                if (Session.SnapX) Way(Berry, 1, false, o + new Vector2(w / 2, 0), o + new Vector2(w / 2, h));
                if (Session.SnapY) Way(Berry, 1, false, o + new Vector2(0, h / 2), o + new Vector2(w, h / 2));
                double[][] c4 = Session.Corners(W, H); if (c4 == null) return;
                Vector2[] c = c4.Select(p => o + new Vector2((float)p[0], (float)p[1])).ToArray();
                foreach (var (colour, width) in new[] { (White, 4f), (Berry, 1.8f) }) { Way(colour, width, true, c[0], c[1], c[2], c[3]); Way(colour, width, false, (c[0] + c[1]) / 2, c[4]); }
                for (int i = 0; i < 5; i++)
                {
                    d.fillColor = White; d.strokeColor = Berry; d.lineWidth = 1.8f; d.BeginPath();
                    if (i == 4) d.Arc(c[4], 6.5f, new Angle(0), new Angle(360)); else { d.MoveTo(c[i] + new Vector2(-5, -5)); d.LineTo(c[i] + new Vector2(5, -5)); d.LineTo(c[i] + new Vector2(5, 5)); d.LineTo(c[i] + new Vector2(-5, 5)); }
                    d.ClosePath(); d.Fill(); d.Stroke();
                }
            }

            // ---- the left side

            private void Steps() { undo.SetEnabled(Session.CanUndo); redo.SetEnabled(Session.CanRedo); undo.style.opacity = Session.CanUndo ? 1 : .45f; redo.style.opacity = Session.CanRedo ? 1 : .45f; }
            private void Set(string what, Action act) { Session.Do(what); act(); Steps(); dirty = true; }

            internal void Again()
            {
                tabs.Clear();
                for (int i = 0; i < Session.Sides.Count && Session.Sides.Count > 1; i++) { int n = i; tabs.Add(new Choice(Session.Sides[i].Name, () => { Session.Turn(n); Lens.Reset(); Again(); }) { On = i == Session.At }.Gap(0, 8)); }
                hint.text = Session.Selected != null ? "Drag to move. The corners change the size, the round handle turns it." : "Click something to change it. Scroll to zoom in.";
                string now = Session.At + "|" + (Session.Selected != null ? Session.Art.Layers.IndexOf(Session.Selected) + Session.Selected.Kind : ""); Vector2 at = now == shown ? scroll.scrollOffset : Vector2.zero; shown = now;
                form.Clear(); waiting.Clear(); error = Error();
                if (Session.Selected != null) Thing(Session.Selected); else Whole();
                Steps(); dirty = true; scroll.schedule.Execute(() => scroll.scrollOffset = at);
            }

            private void Head(string s, float top = 18) => form.Add(Caption(s).Gap(top, 0, 6));
            private VisualElement Wrapped(IEnumerable<VisualElement> all) { VisualElement r = Row(true); foreach (VisualElement e in all) if (e != null) r.Add(e.Gap(0, 6, 6)); form.Add(r); return r; }
            private void Slide(string label, double usual, double min, double max, double step, double now, Func<double, string> words, Action<double> set)
            {
                var a = new Auto(label, usual, words, max, step); a.Range(min, max, usual); a.Set(now); a[0].style.width = 86; a[2].style.width = 58; a.Changed = () => Set(label, () => set(a.Value ?? usual)); form.Add(a);
            }
            private static Color Paint(string s) => ColorUtility.TryParseHtmlString(s, out Color c) ? c : Color.white;
            private void Colours(string what, string now, bool none, Action<string> set)
            {
                Head(what); VisualElement row = Row(true); form.Add(row); var all = new List<Button>(); Box hex = null;
                void Mark(string c) { foreach (Button b in all) b.Border(2.5f, string.Equals((string)b.userData, c, StringComparison.OrdinalIgnoreCase) ? Berry : None); }
                foreach (string c in (none ? new[] { "" } : new string[0]).Concat(ArtSession.Colors))
                {
                    string v = c; VisualElement dot = Col().Size(24, 24).Round(12).Back(c.Length > 0 ? Paint(c) : White).Border(1, Edge);
                    if (c.Length == 0) { var x = new Hshop.UI.HsIcon("close"); x.style.width = x.style.height = 16; x.style.color = Bad; dot.style.alignItems = Align.Center; dot.style.justifyContent = Justify.Center; dot.Add(x); }
                    Button b = Tap(() => { Set(what, () => set(v)); Mark(v); hex.Value = v; }, dot).Pad(2, 2).Round(16).Gap(0, 3, 3); b.userData = c; b.tooltip = c.Length > 0 ? c : "None"; all.Add(b); row.Add(b);
                }
                hex = new Box("#C93469", 7, t => { t = t.Trim(); if (Regex.IsMatch(t, "^#?[0-9A-Fa-f]{6}$")) { t = "#" + t.TrimStart('#').ToUpperInvariant(); Set(what, () => set(t)); Mark(t); } }) { Value = now }; hex.style.width = 110; hex.Gap(0, 0, 0, 6); row.Add(hex); Mark(now);
            }
            private void Try(Action act) { try { act(); } catch (Exception ex) { Fail(error, ex.Message); scroll.scrollOffset = Vector2.zero; } }
            private void ChoosePicture(Action<Pic> then) { string[] f = Dialogs.Choose("Choose a picture", Dialogs.Pictures, false); if (f.Length > 0) Try(() => { then(Pic.Load(f[0])); Again(); }); }
            private void MakePicture(PictureUse what, Action<Pic> then) => make(what, f => Try(() => { then(Pic.Load(f)); Again(); }));

            private void Whole()
            {
                Artwork art = Session.Art;
                form.Put(Text("Text and layout", 26, true), error);
                Head("Ready-made", 14); Wrapped(Enumerable.Range(0, Layouts.Names.Length).Select(i => Small(Layouts.Names[i], () => { Layouts.Apply(Session, i, all); Again(); })));
                if (Session.Sides.Count > 1) { Button c = Check("On all sides, also the spine and the back", v => all = v, out Action<bool> show); show(all); form.Add(c); }
                form.Add(Hint("Uses the title, number and circle you filled in. It replaces what is on the picture now, and you can change every part.").Gap(4));
                Head("Add"); Wrapped(new[] { Small("Text", () => { Session.PutText(); Again(); }), Small("Picture", () => ChoosePicture(p => Session.PutPicture(p))), Small("Make a picture", () => MakePicture(PictureUse.Sticker, p => Session.PutPicture(p))) });
                Wrapped(Enumerable.Range(0, Layer.Shapes.GetLength(0)).Select(i => Small(Layer.Shapes[i, 1], () => { Session.PutShape(Layer.Shapes[i, 0]); Again(); })));
                List<Sticker> own = Session.Stickers();
                if (own.Count > 0)
                {
                    Head("Stickers from this item"); ScrollView list = Scroll(); list.style.maxHeight = 228; list.style.flexGrow = 0; VisualElement tiles = Row(true); list.Add(tiles); form.Add(list);
                    foreach (Sticker x in own)
                    {
                        Sticker k = x; VisualElement pic = Col().Size(58, 58).Round(k.Round ? 29 : 4); pic.Picture(k.Pic.Image.Texture, !k.Round && !k.Card);
                        Button b = Tap(() => Try(() => { Session.PutSticker(k); Again(); }), pic).Hover(White, Pink).Border(1.5f, Line).Pad(4, 4).Gap(0, 6, 6); b.tooltip = k.Name + (k.Secret ? " (secret)" : ""); tiles.Add(b);
                    }
                    Button c = Check("White sticker edge", v => ArtSession.Rim = v, out Action<bool> show); show(ArtSession.Rim); form.Add(c);
                    if (own.Count(s => s.Entry != null && !s.Secret) > 1) { Button row = Small("All in a row", () => Try(() => { Session.PutRow(); Again(); })).Gap(8); row.style.alignSelf = Align.FlexStart; form.Add(row); form.Add(Hint(own.Any(s => s.Secret) ? "Up to 8 at once, without the secret ones." : "Up to 8 at once.").Gap(4)); }
                }
                if (art.Layers.Count > 0)
                {
                    Head("On this picture");
                    foreach (Layer x in Enumerable.Reverse(art.Layers)) { Layer t = x; string s = t.Label; Button b = Small(s.Length > 40 ? s.Substring(0, 40) + "\u2026" : s, () => { Session.Selected = t; Again(); }).Gap(0, 0, 4); b.style.justifyContent = Justify.FlexStart; form.Add(b); }
                }
                Head("Background");
                Wrapped(new[] { Small(art.Base == null ? "Choose a picture" : "Change picture", () => ChoosePicture(Session.Under)), Small("Make one", () => MakePicture(PictureUse.Under(Session), Session.Under)), art.Base != null ? Small("Remove picture", () => { Session.Under(null); Again(); }) : null });
                if (art.Base != null) { Slide("Zoom", 100, 100, 400, 5, art.Zoom * 100, v => Math.Round(v) + "%", v => art.Zoom = v / 100); form.Add(Hint("Drag the picture to choose the part that shows.")); }
                else Colours("Colour", art.Paper, false, c => art.Paper = c);
            }

            private void Thing(Layer l)
            {
                form.Put(Row().Put(Text(l.IsText ? "Text" : l.Label, 26, true), Kit.Fill(), Small("Done", () => { Session.Selected = null; Again(); })), error);
                if (l.IsText) form.Add(PicturePanel.Many("", 400, l.Text, 84, v => Set("text", () => l.Text = v.Replace("\r", ""))).Gap(12));
                else if (l.Kind == "barcode") form.Add(new Box("", 40, v => Set("text", () => l.Text = v)) { Value = l.Text }.Gap(12));
                if (l.IsText)
                {
                    Head("Font", 14);
                    ScrollView list = Scroll(); list.style.height = 212; list.style.flexGrow = 0; list.Back(White).Border(1.5f, Edge).Round(8); var rows = new List<Button>(); string now = FontFile.Get(l.Font)?.Id;
                    void Mark(string id) { foreach (Button b in rows) b.Back((string)b.userData == id ? Pink : None); }
                    foreach (FontFile f in FontFile.All)
                    {
                        FontFile g = f; VisualElement name = Col(); name.style.height = 28; name.style.flexGrow = 1; name.pickingMode = PickingMode.Ignore; waiting.Enqueue((g, name));
                        Button b = Tap(() => { Set("font", () => l.Font = g.Id); Mark(g.Id); }, name, Text(f.Own ? "yours" : f.Note, 14, false, Soft, false)).Pad(6, 12).Round(0); b.userData = f.Id; b.style.flexShrink = 0; rows.Add(b); list.contentContainer.Add(b);
                    }
                    Mark(now); form.Add(list); int at = rows.FindIndex(b => (string)b.userData == now); if (at > 3) list.schedule.Execute(() => list.ScrollTo(rows[at])).ExecuteLater(60);
                    Button add = Small("Add a font", () => { string[] f = Dialogs.Choose("Choose a font", FontFile.Filter, false); if (f.Length > 0) Try(() => AddFont(f[0])); }).Gap(8); add.style.alignSelf = Align.FlexStart; form.Add(add);
                }
                if (l.Kind != "picture") { Colours("Colour", l.Color, !l.IsText, c => l.Color = c); Colours("Outline", l.Line, true, c => l.Line = c); Slide("Thickness", 10, 0, 40, 1, l.LineWidth * 100, v => Math.Round(v).ToString(), v => l.LineWidth = v / 100); }
                Head("Size and place");
                if (l.IsText) Slide("Size", 10, 1, 60, .5, l.Size * 100, v => v.ToString("0.#"), v => l.Size = v / 100);
                else
                {
                    double shape = l.H / l.W;
                    Slide(l.Kind == "picture" ? "Size" : "Width", 30, 1, 150, 1, l.W * 100, v => Math.Round(v).ToString(), v => { l.W = v / 100; if (l.Kind == "picture") l.H = l.W * shape; });
                    if (l.Kind != "picture") Slide("Height", 15, 1, 120, 1, l.H * 100, v => Math.Round(v).ToString(), v => l.H = v / 100);
                }
                Slide("Turn", 0, -180, 180, 1, Math.IEEERemainder(l.Angle, 360), v => Math.Round(v) + "\u00B0", v => l.Angle = v);
                if (l.IsText)
                {
                    Slide("Stretch", 100, 40, 200, 5, l.Wide * 100, v => Math.Round(v) + "%", v => l.Wide = v / 100);
                    Slide("Spacing", 0, -10, 60, 1, l.Spacing * 100, v => Math.Round(v).ToString(), v => l.Spacing = v / 100);
                    Button c = Check("Top to bottom, as on Japanese spines", v => { Set("columns", () => { l.Columns = v; if (v && Math.Abs(l.Angle) == 90) l.Angle = 0; }); Again(); }, out Action<bool> show); show(l.Columns); form.Add(c.Gap(4));
                    if (l.Text.Contains("\n"))
                    {
                        VisualElement row = Row().Gap(10); string[] names = { "Middle", l.Columns ? "Top" : "Left", l.Columns ? "Bottom" : "Right" }; var both = new List<Choice>();
                        foreach (int i in new[] { 1, 0, 2 }) { int n = i; Choice q = null; q = new Choice(names[i], () => { Set("align", () => l.Align = n); foreach (Choice o in both) o.On = o == q; }) { On = l.Align == i }; both.Add(q); row.Add(q); }
                        form.Add(row);
                    }
                }
                if (l.Kind != "picture") { Button c = Check("Shadow", v => Set("shadow", () => l.Shadow = v), out Action<bool> show); show(l.Shadow); form.Add(c.Gap(8)); }
                Head("Order"); Wrapped(new[] { Small("Forward", () => { Session.Lift(1); Again(); }), Small("Backward", () => { Session.Lift(-1); Again(); }), Small("Duplicate", () => { Session.Twin(); Again(); }), Small("Delete", () => { Session.Drop(); Again(); }) });
            }
            internal void AddFont(string file) { FontFile f = FontFile.Add(file); Set("font", () => Session.Selected.Font = f.Id); Again(); }
        }
    }
}
