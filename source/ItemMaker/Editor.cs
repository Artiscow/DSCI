using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ItemMaker
{
    /// A picture as large as the window: the wheel makes it larger, dragging moves it.
    internal class ZoomWindow : Window
    {
        public class Shot
        {
            public string Name; private readonly Func<Pic> later; private readonly Pic pic; private readonly string file;
            public Shot(string name, Pic p) { Name = name; pic = p; }
            public Shot(string name, string f) { Name = name; file = f; }
            public Shot(string name, Func<Pic> p) { Name = name; later = p; }
            public BitmapSource Load() => (later?.Invoke() ?? pic ?? Pic.Load(file)).Full();
        }

        public int At { get; private set; }
        internal readonly Lens Lens = new Lens();
        private readonly List<Shot> shots;
        private readonly Image image = new Image { Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly Border back = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly ScaleTransform scale = new ScaleTransform(); private readonly TranslateTransform move = new TranslateTransform();
        private readonly Grid stage = new Grid { ClipToBounds = true, Background = Ui.Brush("#2A1830"), Focusable = true };
        private readonly TextBlock name = new TextBlock { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }, size = new TextBlock { Foreground = Ui.Soft, FontSize = 13, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly Button before, after;
        private BitmapSource now; private readonly bool book; private Point? grab; private double gx, gy;

        public ZoomWindow(Window owner, ResourceDictionary res, List<Shot> shots, int at, string use = null, bool book = false)
        {
            this.shots = shots; At = Math.Max(0, at);
            Owner = owner; Title = "Custom Item Maker"; Icon = owner.Icon; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = Math.Min(1200, SystemParameters.WorkArea.Width * .9); Height = SystemParameters.WorkArea.Height * .92; MinWidth = 520; MinHeight = 400;
            Background = Ui.Brush("#FCF3F5"); Foreground = Ui.Brush("#2A1830"); FontFamily = new FontFamily("Segoe UI, Yu Gothic UI"); FontSize = 14; UseLayoutRounding = true;
            Resources.MergedDictionaries.Add(res);
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            var both = new TransformGroup(); both.Children.Add(scale); both.Children.Add(move);
            back.Child = image; if (!book) back.Background = PictureWindow.Checks; back.RenderTransform = both; back.RenderTransformOrigin = new Point(.5, .5);
            stage.Children.Add(back);

            var bar = new DockPanel { Margin = new Thickness(20, 12, 20, 14), LastChildFill = false };
            Button B(string text, Action act, string style = null) { var b = new Button { Content = text, Margin = new Thickness(6, 0, 0, 0) }; if (style != null) b.Style = (Style)res[style]; b.Click += (s, e) => act(); return b; }
            bar.Children.Add(name); bar.Children.Add(size);
            var right = new StackPanel { Orientation = Orientation.Horizontal };
            before = B("Previous", () => Go(-1)); after = B("Next", () => Go(1));
            // a book is read from right to left, so its next pages are on the left
            if (book) { this.book = true; before.Content = "Back \u25B6"; after.Content = "\u25C0 Next pages"; right.Children.Add(after); right.Children.Add(before); }
            else if (shots.Count > 1) { right.Children.Add(before); right.Children.Add(after); }
            var close = B("Close", Close); close.IsCancel = true; close.Margin = new Thickness(20, 0, 0, 0); right.Children.Add(close);
            if (use != null) right.Children.Add(B(use, () => DialogResult = true, "Primary"));
            DockPanel.SetDock(right, Dock.Right); bar.Children.Add(right);
            var all = new DockPanel(); DockPanel.SetDock(bar, Dock.Bottom); all.Children.Add(bar); all.Children.Add(stage); Content = all;

            stage.SizeChanged += (s, e) => Place();
            stage.MouseWheel += (s, e) => { Point p = e.GetPosition(stage); Zoom(e.Delta > 0 ? 1.25 : .8, p.X - stage.ActualWidth / 2, p.Y - stage.ActualHeight / 2); };
            stage.MouseLeftButtonDown += (s, e) =>
            {
                stage.Focus(); Point p = e.GetPosition(stage);
                if (e.ClickCount == 2) { if (Lens.Scale > 1) { Lens.Reset(); Place(); } else Zoom(3, p.X - stage.ActualWidth / 2, p.Y - stage.ActualHeight / 2); return; }
                grab = p; gx = Lens.X; gy = Lens.Y; stage.CaptureMouse();
            };
            stage.MouseMove += (s, e) => { if (grab is Point g) { Point p = e.GetPosition(stage); Lens.X = gx + p.X - g.X; Lens.Y = gy + p.Y - g.Y; Place(); } stage.Cursor = Lens.Scale > 1 ? Cursors.SizeAll : Cursors.Arrow; };
            stage.MouseLeftButtonUp += (s, e) => { grab = null; stage.ReleaseMouseCapture(); };
            PreviewKeyDown += (s, e) =>
            {
                e.Handled = true;
                if (e.Key == Key.Left || e.Key == Key.Right) Go(e.Key == Key.Left == this.book ? 1 : -1); else if (e.Key == Key.PageUp) Go(-1); else if (e.Key == Key.PageDown || this.book && e.Key == Key.Space) Go(1);
                else if (e.Key == Key.Add || e.Key == Key.OemPlus) Zoom(1.25, 0, 0); else if (e.Key == Key.Subtract || e.Key == Key.OemMinus) Zoom(.8, 0, 0); else if (e.Key == Key.D0 || e.Key == Key.NumPad0) { Lens.Reset(); Place(); }
                else e.Handled = false;
            };
            Loaded += (s, e) => stage.Focus();
            Go(0);
        }

        internal void Go(int by)
        {
            int to = At + by; if (to < 0 || to >= shots.Count) return;
            At = to; Lens.Reset();
            try { now = shots[At].Load(); } catch (Exception) { now = null; }
            image.Source = now; name.Text = shots[At].Name;
            before.IsEnabled = At > 0; after.IsEnabled = At < shots.Count - 1;
            Place();
        }
        internal void Zoom(double k, double x, double y) { Lens.By(k, x, y, 16); Place(); }
        private void Place()
        {
            size.Text = now == null ? "This picture could not be read." : now.PixelWidth + " x " + now.PixelHeight + (Lens.Scale > 1 ? ", " + Math.Round(Lens.Scale * 100) + "%" : "") + ". Scroll to zoom in.";
            if (now == null || stage.ActualWidth < 20) return;
            double vw = stage.ActualWidth, vh = stage.ActualHeight, k = Lens.Fit(now.PixelWidth, now.PixelHeight, vw - 32, vh - 32);
            image.Width = now.PixelWidth * k; image.Height = now.PixelHeight * k;
            Lens.Hold(image.Width, image.Height, vw, vh);
            scale.ScaleX = scale.ScaleY = Lens.Scale; move.X = Lens.X; move.Y = Lens.Y;
        }
    }

    /// Which part of a picture shows: the frame is dragged over the whole picture.
    internal class CropWindow : Window
    {
        public readonly Artwork Art;
        internal readonly Stage View;

        internal class Stage : FrameworkElement
        {
            private readonly Artwork a; public Action Changed = () => { }; private Vector? grab;
            public Stage(Artwork a) { this.a = a; Focusable = true; FocusVisualStyle = null; Cursor = Cursors.SizeAll; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); }
            internal Rect Whole { get { BitmapSource b = a.Base.Image; double k = Lens.Fit(b.PixelWidth, b.PixelHeight, Math.Max(20, ActualWidth - 40), Math.Max(20, ActualHeight - 40)), w = b.PixelWidth * k, h = b.PixelHeight * k; return new Rect((ActualWidth - w) / 2, (ActualHeight - h) / 2, w, h); } }
            internal Rect Part { get { Rect r = Whole, f = a.Frame(); return new Rect(r.X + f.X * r.Width, r.Y + f.Y * r.Height, f.Width * r.Width, f.Height * r.Height); } }
            protected override void OnRender(DrawingContext d)
            {
                d.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight)); if (ActualWidth < 60 || ActualHeight < 60) return;
                Rect r = Whole, p = Part; d.DrawRectangle(PictureWindow.Checks, null, r); d.DrawImage(a.Base.Image, r);
                var dark = new SolidColorBrush(Color.FromArgb(165, 26, 16, 24)); d.DrawGeometry(dark, null, new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(r), new RectangleGeometry(p)));
                d.DrawRectangle(null, new Pen(Brushes.White, 4), p); d.DrawRectangle(null, new Pen(Ui.Berry, 2), p);
            }
            public void To(double x, double y) { Rect r = Whole; a.FrameTo((x - r.X) / r.Width, (y - r.Y) / r.Height); Changed(); InvalidateVisual(); }
            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); Point p = e.GetPosition(this); Rect f = Part; grab = f.Contains(p) ? p - f.TopLeft : new Vector(f.Width / 2, f.Height / 2); CaptureMouse(); To(p.X - grab.Value.X, p.Y - grab.Value.Y); }
            protected override void OnMouseMove(MouseEventArgs e) { if (grab is Vector g) { Point p = e.GetPosition(this); To(p.X - g.X, p.Y - g.Y); } }
            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { grab = null; ReleaseMouseCapture(); }
            protected override void OnMouseWheel(MouseWheelEventArgs e) => Zoom(a.Zoom * (e.Delta > 0 ? 1.1 : 1 / 1.1));
            public void Zoom(double z) { a.FrameZoom(z); Changed(); InvalidateVisual(); }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                Rect f = Part; double n = Keyboard.Modifiers == ModifierKeys.Shift ? 20 : 3; e.Handled = true;
                if (e.Key == Key.Left) To(f.X - n, f.Y); else if (e.Key == Key.Right) To(f.X + n, f.Y); else if (e.Key == Key.Up) To(f.X, f.Y - n); else if (e.Key == Key.Down) To(f.X, f.Y + n); else e.Handled = false;
            }
        }

        public CropWindow(Window owner, ResourceDictionary res, Artwork art)
        {
            Art = art.Copy();
            Owner = owner; Title = "Custom Item Maker"; Icon = owner.Icon; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = 860; Height = Math.Min(820, SystemParameters.WorkArea.Height); MinWidth = 620; MinHeight = 460;
            Background = Ui.Brush("#FCF3F5"); Foreground = Ui.Brush("#2A1830"); FontFamily = new FontFamily("Segoe UI, Yu Gothic UI"); FontSize = 14; UseLayoutRounding = true; Resources.MergedDictionaries.Add(res);
            var all = new DockPanel(); var top = new StackPanel { Margin = new Thickness(24, 18, 24, 14) }; DockPanel.SetDock(top, Dock.Top); all.Children.Add(top);
            top.Children.Add(new TextBlock { Text = "Which part should show?", FontSize = 22, FontWeight = FontWeights.SemiBold });
            top.Children.Add(new TextBlock { Text = "Drag the frame to where you want it. Scroll to make it smaller or larger.", Style = (Style)res["Hint"], Margin = new Thickness(0, 4, 0, 0) });
            var low = new DockPanel { Margin = new Thickness(24, 14, 24, 20) }; DockPanel.SetDock(low, Dock.Bottom); all.Children.Add(low);
            var ends = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 0, 0, 0) }; ends.Children.Add(new Button { Content = "Cancel", IsCancel = true });
            var yes = new Button { Content = "Use this part", Style = (Style)res["Primary"], Margin = new Thickness(8, 0, 0, 0), IsDefault = true }; yes.Click += (s, e) => DialogResult = true; ends.Children.Add(yes); DockPanel.SetDock(ends, Dock.Right); low.Children.Add(ends);
            var zoom = new AutoSlider("Zoom", 100, res, v => Math.Round(v) + "%", 500, 5); zoom.Range(100, 500, 100); zoom.Set(Art.Zoom * 100); ((TextBlock)zoom.Children[0]).Width = 60; zoom.VerticalAlignment = VerticalAlignment.Center; low.Children.Add(zoom);
            View = new Stage(Art); AutomationProperties.SetName(View, "The picture with the frame"); all.Children.Add(View);
            zoom.Changed = () => View.Zoom((zoom.Value ?? 100) / 100); View.Changed = () => { if (Math.Abs((zoom.Value ?? 100) - Art.Zoom * 100) > 1) zoom.Set(Art.Zoom * 100); };
            Content = all; Loaded += (s, e) => View.Focus();
        }
    }

    /// Words, shapes and pictures on top of the pictures of an item.
    internal class EditorWindow : Window
    {
        private readonly ResourceDictionary res;
        internal readonly ArtSession Session;
        private readonly StackPanel form = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        private readonly ScrollViewer formScroll;
        internal readonly Canvas Paper;
        private readonly Button undo, redo;
        private readonly StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly TextBlock hint, error;
        private bool sure, alone, all = true; private string shown;

        /// The picture being worked on.
        internal class Canvas : FrameworkElement
        {
            private readonly ArtSession s; public readonly Lens Lens = new Lens(); public Action Selected = () => { }, Changed = () => { };
            private Point? pan; private double px, py;
            public Canvas(ArtSession s) { this.s = s; Focusable = true; ClipToBounds = true; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); FocusVisualStyle = null; }
            private double fit = 1; private double H => fit * Lens.Scale; private double W => H * s.Art.Aspect;
            internal Point Origin { get { Layout(); return new Point((ActualWidth - W) / 2 + Lens.X, (ActualHeight - H) / 2 + Lens.Y); } }
            internal Size Shown { get { Layout(); return new Size(W, H); } }
            private void Layout() { fit = Math.Max(10, Math.Min(ActualHeight - 60, (ActualWidth - 60) / s.Art.Aspect)); Lens.Hold(fit * s.Art.Aspect, fit, ActualWidth, ActualHeight); }

            protected override void OnRender(DrawingContext d)
            {
                d.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight));
                if (ActualWidth < 80 || ActualHeight < 80) return;
                Point o = Origin; double w = W, h = H;
                d.PushTransform(new TranslateTransform(o.X, o.Y));
                d.DrawRectangle(PictureWindow.Checks, null, new Rect(0, 0, w, h));
                d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
                s.Art.Draw(d, w, h, p => p.Image);
                d.Pop();
                d.DrawRectangle(null, new Pen(Ui.Line, 1), new Rect(-.5, -.5, w + 1, h + 1));
                var guide = new Pen(Ui.Berry, 1) { DashStyle = DashStyles.Dash };
                if (s.Wide) d.DrawLine(new Pen(Ui.Soft, 1) { DashStyle = DashStyles.Dash }, new Point(w / 2, 0), new Point(w / 2, h));   // the fold
                if (s.SnapX) d.DrawLine(guide, new Point(w / 2, 0), new Point(w / 2, h));
                if (s.SnapY) d.DrawLine(guide, new Point(0, h / 2), new Point(w, h / 2));
                if (s.Corners(w, h) is double[][] c)
                {
                    Point P(int i) => new Point(c[i][0], c[i][1]);
                    var white = new Pen(Brushes.White, 4); var pen = new Pen(Ui.Berry, 1.6);
                    foreach (Pen p in new[] { white, pen }) { for (int i = 0; i < 4; i++) d.DrawLine(p, P(i), P((i + 1) % 4)); d.DrawLine(p, new Point((c[0][0] + c[1][0]) / 2, (c[0][1] + c[1][1]) / 2), P(4)); }
                    for (int i = 0; i < 4; i++) d.DrawRectangle(Brushes.White, pen, new Rect(c[i][0] - 5, c[i][1] - 5, 10, 10));
                    d.DrawEllipse(Brushes.White, pen, P(4), 6, 6); if (c.Length > 5) d.DrawEllipse(Ui.Berry, new Pen(Brushes.White, 2), P(5), 7, 7);
                }
                d.Pop();
            }
            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); Point p = e.GetPosition(this), o = Origin; Layer was = s.Selected; s.Down(p.X - o.X, p.Y - o.Y, W, H); CaptureMouse(); if (s.Selected != was) Selected(); InvalidateVisual(); }
            protected override void OnMouseDown(MouseButtonEventArgs e) { base.OnMouseDown(e); if (e.ChangedButton == MouseButton.Middle || e.ChangedButton == MouseButton.Right) { pan = e.GetPosition(this); px = Lens.X; py = Lens.Y; CaptureMouse(); } }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                Point p = e.GetPosition(this);
                if (pan is Point g) { Lens.X = px + p.X - g.X; Lens.Y = py + p.Y - g.Y; InvalidateVisual(); return; }
                if (e.LeftButton != MouseButtonState.Pressed) return;
                Point o = Origin; if (s.Move(p.X - o.X, p.Y - o.Y, W, H)) { Changed(); InvalidateVisual(); }
            }
            protected override void OnMouseUp(MouseButtonEventArgs e) { base.OnMouseUp(e); if (pan != null) pan = null; else { s.Up(); Selected(); } ReleaseMouseCapture(); InvalidateVisual(); }
            protected override void OnMouseWheel(MouseWheelEventArgs e) { Point p = e.GetPosition(this); Zoom(e.Delta > 0 ? 1.25 : .8, p.X - ActualWidth / 2, p.Y - ActualHeight / 2); }
            public void Zoom(double k, double x, double y) { Lens.By(k, x, y, 16); InvalidateVisual(); }
        }

        /// A word in its own font.
        private class Sample : FrameworkElement
        {
            private readonly string text, font; private readonly double size;
            public Sample(string text, string font, double size) { this.text = text; this.font = font; this.size = size; Height = size * 1.3; Width = Lettering.Of(text, font, false, 0, 1).Width * size + 4; SnapsToDevicePixels = false; }
            protected override void OnRender(DrawingContext d) => new Layer { Text = text, Font = font, Size = size / ActualHeight, X = .5, Y = .5, Color = "#2A1830", Line = "" }.Draw(d, ActualWidth, ActualHeight, null);
        }

        public EditorWindow(Window owner, ResourceDictionary res, ArtSession s)
        {
            this.res = res; Session = s;
            Owner = owner; Title = "Custom Item Maker"; Icon = owner.Icon; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = Math.Min(1160, SystemParameters.WorkArea.Width); Height = Math.Min(860, SystemParameters.WorkArea.Height); MinWidth = 820; MinHeight = 520;
            Background = Ui.Brush("#FCF3F5"); Foreground = Ui.Brush("#2A1830"); FontFamily = new FontFamily("Segoe UI, Yu Gothic UI"); FontSize = 14; UseLayoutRounding = true;
            Resources.MergedDictionaries.Add(res);
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(400) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(formScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = form });

            var right = new DockPanel { Background = Brushes.White };
            var top = new DockPanel { Margin = new Thickness(20, 16, 20, 0), LastChildFill = false };
            top.Children.Add(tabs);
            undo = Small("Undo", () => { Session.Undo(); Again(); }); redo = Small("Redo", () => { Session.Redo(); Again(); });
            var steps = new StackPanel { Orientation = Orientation.Horizontal }; steps.Children.Add(undo); redo.Margin = new Thickness(6, 0, 0, 0); steps.Children.Add(redo); DockPanel.SetDock(steps, Dock.Right); top.Children.Add(steps);
            DockPanel.SetDock(top, Dock.Top); right.Children.Add(top);
            var row = new DockPanel { Margin = new Thickness(20, 12, 20, 20) };
            var ends = new StackPanel { Orientation = Orientation.Horizontal };
            var no = new Button { Content = "Cancel", IsCancel = true }; no.Click += (a, b) => Close(); ends.Children.Add(no);
            var yes = new Button { Content = "Use it", Style = (Style)res["Primary"], Margin = new Thickness(8, 0, 0, 0) }; yes.Click += (a, b) => { sure = true; DialogResult = Session.Wanted; }; ends.Children.Add(yes);
            DockPanel.SetDock(ends, Dock.Right); row.Children.Add(ends);
            hint = new TextBlock { Style = (Style)res["Hint"], VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 14, 0) }; row.Children.Add(hint);
            DockPanel.SetDock(row, Dock.Bottom); right.Children.Add(row);
            Paper = new Canvas(s) { Selected = () => Again(), Changed = Steps }; AutomationProperties.SetName(Paper, "The picture"); right.Children.Add(Paper);
            Grid.SetColumn(right, 1); g.Children.Add(right); Content = g;
            error = new TextBlock { Style = (Style)res["Error"] };

            PreviewKeyDown += (a, e) =>
            {
                bool ctrl = Keyboard.Modifiers == ModifierKeys.Control, typing = Keyboard.FocusedElement is TextBox;
                e.Handled = true;
                if (ctrl && e.Key == Key.Z && !typing) { Session.Undo(); Again(); } else if (ctrl && e.Key == Key.Y && !typing) { Session.Redo(); Again(); }
                else if (ctrl && e.Key == Key.D) { Session.Twin(); Again(); }
                else if (e.Key == Key.Delete && !typing && Session.Selected != null) { Session.Drop(); Again(); }
                else if (Keyboard.FocusedElement == Paper && Session.Selected != null && (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down))
                { double n = Keyboard.Modifiers == ModifierKeys.Shift ? .02 : .003; Session.Nudge(e.Key == Key.Left ? -n : e.Key == Key.Right ? n : 0, e.Key == Key.Up ? -n : e.Key == Key.Down ? n : 0); Steps(); Paper.InvalidateVisual(); }
                else e.Handled = false;
            };
            Closing += (a, e) =>
            {
                if (sure || !Session.Changed || DialogResult == true) return;
                if (Quiet) return;
                if (MessageBox.Show(this, "Your changes to this picture are not kept.", "Close without keeping them?", MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK) e.Cancel = true;
            };
            Again();
        }
        public Action<PictureUse, bool, Action<string[]>> Make;    // drawn by ComfyUI; the second says whether several may be used
        private void MakePicture(PictureUse use, Action<Pic> then) => Make(use, false, f => Try(() => { then(Pic.Load(f[0])); Again(); }));
        internal static bool Quiet;    // for the tests

        private Button Small(string text, Action act, string style = "Small") { var b = new Button { Style = (Style)res[style], Content = text }; b.Click += (s, e) => act(); return b; }
        private void Steps() { undo.IsEnabled = Session.CanUndo; redo.IsEnabled = Session.CanRedo; }

        /// A change from the left side.
        private void Set(string what, Action act) { if (alone) return; Session.Do(what); act(); Steps(); Paper.InvalidateVisual(); }

        internal void Again()
        {
            tabs.Children.Clear();
            for (int i = 0; i < Session.Sides.Count && Session.Sides.Count > 1; i++)
            {
                int n = i; var r = new RadioButton { Style = (Style)res["Chip"], Content = Session.Sides[i].Name, IsChecked = i == Session.At, GroupName = "side" };
                r.Click += (s, e) => { Session.Turn(n); Paper.Lens.Reset(); Again(); }; tabs.Children.Add(r);
            }
            Layer l = Session.Selected;
            hint.Text = l != null && l.IsPanel ? (l.Image == null ? "Choose or make a picture for this panel. The corners change its size." : ArtSession.Frames ? "Drag to move the panel. The corners change its size." : "Drag to choose what shows. The corners change the panel's size.")
                : l != null && l.IsBubble && l.Tail ? "Drag to move. The red dot moves the end of the tail, and the corners change the size." : l != null ? "Drag to move. The corners change the size, the round handle turns it." : Session.Paged ? "Click a panel to change it. Scroll to zoom in." : "Click something to change it. Scroll to zoom in.";
            string now = Session.At + "|" + (Session.Selected != null ? Session.Art.Layers.IndexOf(Session.Selected) + Session.Selected.Kind : ""); double at = now == shown ? formScroll.VerticalOffset : 0; shown = now;
            Form(); formScroll.ScrollToVerticalOffset(at); Steps(); Paper.InvalidateVisual();
        }

        // ---- the left side

        private void Head(string s, double top = 18) => form.Children.Add(new TextBlock { Text = s, Style = (Style)res["Label"], Margin = new Thickness(0, top, 0, 7) });
        private WrapPanel Wrap(params UIElement[] all) { var w = new WrapPanel(); foreach (UIElement e in all) { if (e == null) continue; if (e is FrameworkElement f && f is Button) f.Margin = new Thickness(0, 0, 6, 6); w.Children.Add(e); } form.Children.Add(w); return w; }
        private void Tell(string s) => form.Children.Add(new TextBlock { Text = s, Style = (Style)res["Hint"], Margin = new Thickness(0, 4, 0, 0) });
        private AutoSlider Slide(string label, double usual, double min, double max, double step, double now, Func<double, string> words, Action<double> set)
        {
            var a = new AutoSlider(label, usual, res, words, max, step); a.Range(min, max, usual); a.Set(now);
            a.Changed = () => Set(label, () => set(a.Value ?? usual)); ((TextBlock)a.Children[0]).Width = 86;
            form.Children.Add(a); return a;
        }
        private static string Percent(double v) => Math.Round(v) + "%";

        private void Colours(string what, string now, bool none, Action<string> set)
        {
            Head(what); var w = new WrapPanel(); form.Children.Add(w);
            TextBox hex = null; var all = new List<(string, Border)>();
            void Mark(string c) { foreach (var (n, b) in all) b.BorderBrush = string.Equals(n, c, StringComparison.OrdinalIgnoreCase) ? Ui.Berry : Brushes.Transparent; }
            foreach (string c in (none ? new[] { "" } : new string[0]).Concat(ArtSession.Colors))
            {
                string v = c; var ring = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), BorderThickness = new Thickness(2.5), Padding = new Thickness(2) };
                UIElement dot = c.Length > 0 ? (UIElement)new Border { CornerRadius = new CornerRadius(13), Background = Layer.Fill(c), BorderBrush = Ui.Line, BorderThickness = new Thickness(1) }
                    : new Border { CornerRadius = new CornerRadius(13), Background = Brushes.White, BorderBrush = Ui.Line, BorderThickness = new Thickness(1), Child = Ui.Icon("M0,10 L10,0", Ui.Bad, 2) };
                ring.Child = dot; all.Add((c, ring));
                var b = new Button { Content = ring, Padding = new Thickness(0), BorderThickness = new Thickness(0), Background = Brushes.Transparent, Margin = new Thickness(0, 0, 3, 3), MinWidth = 0, MinHeight = 0, ToolTip = c.Length > 0 ? c : "None" };
                AutomationProperties.SetName(b, what + " " + (c.Length > 0 ? c : "none"));
                b.Click += (s, e) => { Set(what, () => set(v)); Mark(v); alone = true; hex.Text = v; alone = false; };
                w.Children.Add(b);
            }
            hex = new TextBox { Text = now, Width = 92, MaxLength = 7, Margin = new Thickness(4, 1, 0, 0), ToolTip = "Any colour, written like #C93469" }; AutomationProperties.SetName(hex, what + ", code");
            hex.TextChanged += (s, e) => { string t = hex.Text.Trim(); if (!alone && System.Text.RegularExpressions.Regex.IsMatch(t, "^#?[0-9A-Fa-f]{6}$")) { t = "#" + t.TrimStart('#').ToUpperInvariant(); Set(what, () => set(t)); Mark(t); } };
            w.Children.Add(hex); Mark(now);
        }

        private void Try(Action act) { error.Visibility = Visibility.Collapsed; try { act(); } catch (Exception ex) { error.Text = ex.Message; error.Visibility = Visibility.Visible; } }
        private void ChoosePicture(Action<Pic> use) { var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a picture", Filter = MainWindow.PictureFilter }; if (d.ShowDialog(this) == true) Try(() => { use(Pic.Load(d.FileName)); Again(); }); }

        private void Form()
        {
            form.Children.Clear(); error.Visibility = Visibility.Collapsed;
            Artwork art = Session.Art; Layer l = Session.Selected;
            if (l != null) { Thing(l); return; }
            form.Children.Add(new TextBlock { Text = !Session.Paged ? "Text and layout" : Session.Wide ? "Two pages" : "Manga page", FontSize = 22, FontWeight = FontWeights.SemiBold }); form.Children.Add(error); if (Session.Stills != null) Tell(Session.Stills);
            if (Session.Paged) PagePart(); else Ready();
            Head("Add");
            Wrap(Small("Text", () => { Session.PutText(); Again(); Write(); }), Small("Picture", () => ChoosePicture(p => Session.PutPicture(p))), Small("Make a picture", () => MakePicture(PictureUse.Sticker, p => Session.PutPicture(p))));
            Wrap(Enumerable.Range(0, Layer.Shapes.GetLength(0)).Select(i => (UIElement)Small(Layer.Shapes[i, 1], () => { Session.PutShape(Layer.Shapes[i, 0]); Again(); })).ToArray());
            if (Session.Side.Id != "spine") Comic();
            More(art);
        }
        private void Write() { TextBox t = form.Children.OfType<TextBox>().FirstOrDefault(); t?.Focus(); t?.SelectAll(); }

        /// How a page is divided, and the pictures for it.
        private void PagePart()
        {
            Head("Panels", 14); var w = new WrapPanel(); form.Children.Add(w); string[] names = Manga.Names(Session.Wide);
            for (int i = 0; i < names.Length; i++)
            {
                int n = i; BitmapSource icon = Manga.Icon(n, Session.Wide, Session.Art.Aspect);
                var b = new Button { Style = (Style)res["Small"], Padding = new Thickness(5), Margin = new Thickness(0, 0, 6, 6), ToolTip = names[n], Content = new Image { Source = icon, Height = 62, Width = 62.0 * icon.PixelWidth / icon.PixelHeight, Stretch = Stretch.Fill } };
                RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality); AutomationProperties.SetName(b, "Layout: " + names[n]); b.Click += (s, e) => { Session.Layout(n); Again(); }; w.Children.Add(b);
            }
            List<OwnLayout> own = OwnLayout.All(Session.Wide);
            if (own.Count > 0)
            {
                Head("Your layouts", 8); var mine = new WrapPanel(); form.Children.Add(mine);
                for (int i = 0; i < own.Count; i++)
                {
                    OwnLayout o = own[i]; BitmapSource icon = Manga.Icon(o, Session.Art.Aspect); string name = "your layout " + (i + 1); var one = new StackPanel { Margin = new Thickness(0, 0, 6, 4) };
                    var b = new Button { Style = (Style)res["Small"], Padding = new Thickness(5), ToolTip = System.IO.Path.GetFileNameWithoutExtension(o.File), Content = new Image { Source = icon, Height = 62, Width = 62.0 * icon.PixelWidth / icon.PixelHeight, Stretch = Stretch.Fill } };
                    RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality); AutomationProperties.SetName(b, "Use " + name); b.Click += (s, e) => { Session.Layout(o.Panels(Session.Art.Aspect)); Again(); }; one.Children.Add(b);
                    var x = new Button { Style = (Style)res["Link"], Content = "Delete", HorizontalAlignment = HorizontalAlignment.Center }; AutomationProperties.SetName(x, "Delete " + name); x.Click += (s, e) => Try(() => { if (PictureWindow.Sure(this, "This layout is deleted for good. Pages you made with it stay.")) { o.Drop(); Again(); } }); one.Children.Add(x); mine.Children.Add(one);
                }
            }
            Wrap(Small("Add one panel", () => { Session.PutPanel(); Again(); }), Session.Panels.Any() ? Small("Save this layout", () => Try(() => { OwnLayout.Keep(Session.Panels, Session.Wide, Session.Art.Aspect); Again(); })) : null);
            if (own.Count == 0) Tell("For a layout of your own, add, move, size and cut panels, then save it to use it again.");
            int empty = Session.Panels.Count(p => p.Image == null);
            if (empty > 0)
            {
                Head("Fill the panels", 8);
                Wrap(Small("Choose pictures", () => { var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose pictures for the panels", Filter = MainWindow.PictureFilter, Multiselect = true }; if (d.ShowDialog(this) == true) Fill(d.FileNames); }), Small("Make pictures", () => Make(PictureUse.Panel(Session.Panels.First(p => p.Image == null)), true, Fill)));
                Tell("Pick as many as you like. They go into the empty panels in reading order, from right to left.");
            }
            else Tell("Another layout keeps your pictures. Click a panel to change its picture, or to cut it in two.");
            if (Session.Wide) Tell("The dashed line is the fold. Keep faces and words away from it.");
        }
        internal void Fill(string[] files) => Try(() => { Session.Fill(Item.Sorted(files).Select(Pic.Load).ToList()); Again(); });

        /// Bubbles, sounds and lines.
        private void Comic()
        {
            Head("Speech and thoughts");
            Wrap(Enumerable.Range(0, Manga.Bubbles.GetLength(0)).Select(i => (UIElement)Small(Manga.Bubbles[i, 1], () => { Session.PutBubble(Manga.Bubbles[i, 0]); Again(); Write(); })).ToArray());
            Head("Sound effects");
            var both = new WrapPanel(); form.Children.Add(both);
            foreach (bool ja in new[] { false, true }) { bool j = ja; var r = new RadioButton { Style = (Style)res["Chip"], Content = ja ? "Japanese" : "English", IsChecked = Manga.Japanese == ja, GroupName = "sounds" }; r.Click += (s, e) => { Manga.Japanese = j; Again(); }; both.Children.Add(r); }
            Wrap(Manga.Sounds.Select((s, i) => { Button b = Small(Manga.Japanese ? s.Ja : s.En, () => { Session.PutSound(i); Again(); }); b.ToolTip = Manga.Japanese ? s.En : s.Ja; return (UIElement)b; }).ToArray());
            List<OwnSound> own = OwnSound.All(); if (own.Count > 0) Head("Your sound effects", 8);
            Wrap(own.Select(o => (UIElement)Small(o.Words.Label, () => { Session.PutSound(o); Again(); })).Concat(new UIElement[] { Small("Make your own", () => { Session.PutSound(null); Again(); Write(); }) }).ToArray());
            Tell("You can change the words, the font and the colours afterwards.");
            Head("Action lines");
            Wrap(Enumerable.Range(0, Manga.Lines.GetLength(0)).Select(i => (UIElement)Small(Manga.Lines[i, 1], () => { Session.PutLines(Manga.Lines[i, 0]); Again(); })).ToArray());
        }

        private void Ready()
        {
            Head("Ready-made", 14);
            var ready = Wrap(Enumerable.Range(0, Layouts.Names.Length).Select(i => (UIElement)Small(Layouts.Names[i], () => { Layouts.Apply(Session, i, all); Again(); })).ToArray());
            if (Session.Sides.Count > 1)
            {
                var c = new CheckBox { Content = "On all sides, also the spine and the back", IsChecked = all, Margin = new Thickness(0, 2, 0, 0) }; c.Click += (s, e) => all = c.IsChecked == true; form.Children.Add(c);
            }
            Tell("Uses the title, number and circle you filled in. It replaces what is on the picture now, and you can change every part.");
        }

        private void More(Artwork art)
        {
            List<Sticker> own = Session.Stickers();
            if (own.Count > 0)
            {
                Head("Stickers from this item"); var w = new WrapPanel();
                foreach (Sticker x in own)
                {
                    Sticker k = x; var pic = new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(k.Round ? 29 : 4), Background = k.Round || k.Card ? (Brush)Ui.Crop(k.Pic.Image, 1) : new ImageBrush(k.Pic.Image) { Stretch = Stretch.Uniform } };
                    RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality);
                    var b = new Button { Style = (Style)res["Small"], Content = pic, Padding = new Thickness(4), Margin = new Thickness(0, 0, 6, 6), ToolTip = k.Name + (k.Secret ? " (secret)" : "") }; AutomationProperties.SetName(b, "Sticker " + b.ToolTip);
                    b.Click += (s, e) => Try(() => { Session.PutSticker(k); Again(); }); w.Children.Add(b);
                }
                form.Children.Add(new ScrollViewer { MaxHeight = 228, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = w });
                var c = new CheckBox { Content = "White sticker edge", IsChecked = ArtSession.Rim, Margin = new Thickness(0, 2, 0, 0) }; c.Click += (s, e) => ArtSession.Rim = c.IsChecked == true; form.Children.Add(c);
                if (own.Count(s => s.Entry != null && !s.Secret) > 1) { Button row = Small("All in a row", () => Try(() => { Session.PutRow(); Again(); })); row.HorizontalAlignment = HorizontalAlignment.Left; row.Margin = new Thickness(0, 8, 0, 0); form.Children.Add(row); Tell(own.Any(s => s.Secret) ? "Up to 8 at once, without the secret ones." : "Up to 8 at once."); }
            }
            if (art.Layers.Count > 0)
            {
                Head("On this picture");
                foreach (Layer x in Enumerable.Reverse(art.Layers)) { Layer t = x; Button b = Small(Session.NameOf(t), () => { Session.Selected = t; Again(); }); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 0, 4); form.Children.Add(b); }
            }
            if (Session.Page && Session.Pictures) { Head("Pictures on this page"); Looks("page", Session.Tone, t => Session.Tone = t); }
            Head("Background");
            Wrap(Small(art.Base == null ? "Choose a picture" : "Change picture", () => ChoosePicture(Session.Under)), Small("Make one", () => MakePicture(PictureUse.Under(Session), Session.Under)), art.Base != null ? Small("Remove picture", () => { Session.Under(null); Again(); }) : null);
            if (art.Base != null) { Slide("Zoom", 100, 100, 400, 5, art.Zoom * 100, Percent, v => art.Zoom = v / 100); Tell("Drag the picture to choose the part that shows."); if (!Session.Page) { Head("Look of the picture"); Looks("base", art.Tone, t => { Session.Do(null); art.Tone = t; }); } }
            else Colours("Colour", art.Paper, false, c => art.Paper = c);
        }

        private void Thing(Layer l)
        {
            var head = new DockPanel { LastChildFill = false };
            head.Children.Add(new TextBlock { Text = l.IsText ? "Text" : l.IsPanel ? Session.NameOf(l).Split(',')[0] : l.IsBubble ? Manga.Name(Manga.Bubbles, l.Kind) : l.Label, FontSize = 22, FontWeight = FontWeights.SemiBold });
            Button done = Small("Done", () => { Session.Selected = null; Again(); }); DockPanel.SetDock(done, Dock.Right); head.Children.Add(done);
            form.Children.Add(head); form.Children.Add(error);
            if (l.IsPanel) { PanelPart(l); return; }
            if (l.IsBubble)
            {
                var kinds = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; form.Children.Add(kinds);
                for (int i = 0; i < Manga.Bubbles.GetLength(0); i++) { string k = Manga.Bubbles[i, 0]; var r = new RadioButton { Style = (Style)res["Chip"], Content = Manga.Bubbles[i, 1], IsChecked = l.Kind == k, GroupName = "bubble" }; r.Click += (s, e) => { Set("bubble", () => l.Kind = k); Again(); }; kinds.Children.Add(r); }
            }
            if (l.IsText || l.IsBubble || l.Kind == "barcode")
            {
                var t = new TextBox { Text = l.Text, AcceptsReturn = l.Kind != "barcode", TextWrapping = TextWrapping.Wrap, Height = l.Kind != "barcode" ? 72 : double.NaN, VerticalContentAlignment = l.Kind != "barcode" ? VerticalAlignment.Top : VerticalAlignment.Center, Margin = new Thickness(0, 12, 0, 0), MaxLength = 400 };
                AutomationProperties.SetName(t, "Text"); t.TextChanged += (s, e) => Set("text", () => l.Text = t.Text.Replace("\r", "")); form.Children.Add(t);
            }
            if (l.IsBubble)
            {
                Slide("Letters", 3, 1, 12, .25, l.Size * 100, v => v.ToString("0.##"), v => l.Size = v / 100); Tell("Lines break on their own, and the letters get smaller when the words do not fit.");
                var c = new CheckBox { Content = "Tail", IsChecked = l.Tail, Margin = new Thickness(0, 10, 0, 0) }; c.Click += (s, e) => { Set("tail", () => { l.Tail = c.IsChecked == true; if (l.Tail && l.TX == 0 && l.TY == 0) l.TY = l.H; }); Again(); }; form.Children.Add(c);
                var t = new CheckBox { Content = "Top to bottom, as in Japanese manga", IsChecked = l.Columns, Margin = new Thickness(0, 6, 0, 0) }; t.Click += (s, e) => Set("columns", () => l.Columns = t.IsChecked == true); form.Children.Add(t);
            }
            if (l.IsText || l.Look.Length > 0 && l.Kind == "picture") PaintPart(l); 
            if (l.IsText || l.IsBubble)
            {
                if (l.IsText && Session.Side.Id != "spine") SoundPart(l); Head("Font", 14);
                var list = new ListBox { Height = 190, BorderBrush = Ui.Line, Background = Brushes.White }; ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled); AutomationProperties.SetName(list, "Font");
                foreach (FontFile f in FontFile.All)
                {
                    var p = new DockPanel { Margin = new Thickness(4, 5, 4, 5) };
                    var note = new TextBlock { Text = f.Own ? "yours" : f.Note, Foreground = Ui.Soft, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(note, Dock.Right); p.Children.Add(note);
                    p.Children.Add(new Sample(f.Name, f.Id, 19) { HorizontalAlignment = HorizontalAlignment.Left });
                    var i = new ListBoxItem { Content = p, Tag = f.Id, IsSelected = f.Id == FontFile.Get(l.Font)?.Id, HorizontalContentAlignment = HorizontalAlignment.Stretch }; AutomationProperties.SetName(i, f.Name + ", " + note.Text); list.Items.Add(i);
                }
                list.SelectionChanged += (s, e) => { if (list.SelectedItem is ListBoxItem i) Set("font", () => l.Font = (string)i.Tag); };
                list.Loaded += (s, e) => { if (list.SelectedItem != null) list.ScrollIntoView(list.SelectedItem); };
                form.Children.Add(list);
                Button add = Small("Add a font", () =>
                {
                    var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a font", Filter = FontFile.Filter };
                    if (d.ShowDialog(this) == true) Try(() => AddFont(d.FileName));
                }); add.HorizontalAlignment = HorizontalAlignment.Left; add.Margin = new Thickness(0, 8, 0, 0); form.Children.Add(add);
            }
            if (l.IsBubble) Colours("Words", l.Ink, false, c => l.Ink = c);
            if (l.Kind != "picture") Colours(l.IsBubble ? "Bubble" : "Colour", l.Color, !l.IsText && !l.IsLines, c => l.Color = c);
            if (l.IsLines) { Slide("How many", 10, 2, 30, 1, l.Size * 100, v => Math.Round(v * 10) + "%", v => l.Size = v / 100); if (l.Kind == "focus") Slide("Middle", 50, 5, 95, 5, l.Middle * 100, v => Math.Round(v).ToString(), v => l.Middle = v / 100); }
            else if (l.Kind != "picture") { Colours("Outline", l.Line, true, c => l.Line = c); Slide("Thickness", 10, 0, 40, 1, l.LineWidth * 100, v => Math.Round(v).ToString(), v => l.LineWidth = v / 100); }
            Head("Size and place");
            if (l.IsText) Slide("Size", 10, 1, 60, .5, l.Size * 100, v => v.ToString("0.#"), v => l.Size = v / 100);
            else
            {
                double shape = l.H / l.W;
                Slide(l.Kind == "picture" ? "Size" : "Width", 30, 1, 150, 1, l.W * 100, v => Math.Round(v).ToString(), v => { l.W = v / 100; if (l.Kind == "picture") l.H = l.W * shape; });
                if (l.Kind == "picture") Looks("tone", l.Tone, t => { Session.Do(null); l.Tone = t; });
                if (l.Kind != "picture") Slide("Height", 15, 1, 120, 1, l.H * 100, v => Math.Round(v).ToString(), v => l.H = v / 100);
            }
            Slide("Turn", 0, -180, 180, 1, Math.IEEERemainder(l.Angle, 360), v => Math.Round(v) + "\u00B0", v => l.Angle = v);
            if (l.IsText)
            {
                Slide("Stretch", 100, 40, 200, 5, l.Wide * 100, Percent, v => l.Wide = v / 100);
                Slide("Growing", 0, -60, 60, 5, l.Grow * 100, v => Math.Round(v) + "%", v => l.Grow = v / 100);
                Slide("Spacing", 0, -10, 60, 1, l.Spacing * 100, v => Math.Round(v).ToString(), v => l.Spacing = v / 100);
                var c = new CheckBox { Content = "Top to bottom, as on Japanese spines", IsChecked = l.Columns, Margin = new Thickness(0, 6, 0, 0) }; c.Click += (s, e) => { Set("columns", () => { l.Columns = c.IsChecked == true; if (l.Columns && Math.Abs(l.Angle) == 90) l.Angle = 0; }); Again(); }; form.Children.Add(c);
                if (l.Text.Contains("\n"))
                {
                    var w = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; string[] names = { "Middle", l.Columns ? "Top" : "Left", l.Columns ? "Bottom" : "Right" };
                    foreach (int i in new[] { 1, 0, 2 }) { int n = i; var r = new RadioButton { Style = (Style)res["Chip"], Content = names[i], IsChecked = l.Align == i, GroupName = "align" }; r.Click += (s, e) => Set("align", () => l.Align = n); w.Children.Add(r); }
                    form.Children.Add(w);
                }
            }
            if (l.Kind != "picture" && !l.IsLines) { var c = new CheckBox { Content = "Shadow", IsChecked = l.Shadow, Margin = new Thickness(0, 10, 0, 0) }; c.Click += (s, e) => Set("shadow", () => l.Shadow = c.IsChecked == true); form.Children.Add(c); }
            Order();
        }
        /// Words that a model paints.
        private void PaintPart(Layer l)
        {
            bool had = !l.IsText; Head(had ? "Painted text" : "Painted look", 14);
            void Paint() => Try(() => { PictureUse u = PictureUse.Letters(l); MakePicture(u, p => Session.Paint(l, p, u.Look)); });
            Wrap(Small(had ? "Paint it again" : "Paint this text", Paint), had ? Small("Back to plain text", () => { Session.Unpaint(l); Again(); }) : null);
            Tell(had ? "To change the words or the font, go back to plain text first." : "Turns the words into fire, ice, gold or anything else, with ComfyUI. They keep their font and their spelling.");
        }
        /// Words can be kept as a sound effect, with everything that was chosen for them.
        private void SoundPart(Layer l)
        {
            OwnSound had = OwnSound.Of(l); Head("Your sound effects");
            Wrap(Small(had == null ? "Save as a sound effect" : "Save the changes", () => Try(() => { OwnSound.Keep(l); Again(); })),
                had != null ? Small("Delete it", () => Try(() => { if (PictureWindow.Sure(this, "\u201C" + had.Words.Label + "\u201D is deleted from your sound effects for good. Pages you made with it stay.")) { had.Drop(); Again(); } })) : null);
            Tell(had == null ? "It is then in the list with its font, colours and slant." : "It is in your list. After changing its look, save it again.");
        }
        /// In colour, or in black and white as in a printed manga.
        private void Looks(string group, string now, Action<string> set)
        {
            var w = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) }; form.Children.Add(w);
            for (int i = 0; i < Tones.All.GetLength(0); i++) { string k = Tones.All[i, 0]; var r = new RadioButton { Style = (Style)res["Chip"], Content = Tones.All[i, 1], IsChecked = now == k, GroupName = group }; r.Click += (s, e) => Try(() => { set(k); Again(); }); w.Children.Add(r); }
            Tell(Tones.Hint);
        }
        private void PanelPart(Layer l)
        {
            Head("Picture", 14);
            Wrap(Small(l.Image == null ? "Choose a picture" : "Change picture", () => ChoosePicture(p => Session.PutInto(l, p))), Small("Make one", () => MakePicture(PictureUse.Panel(l), p => Session.PutInto(l, p))), l.Image != null ? Small("Remove picture", () => { Session.PutInto(l, null); Again(); }) : null);
            if (l.Image != null)
            {
                Slide("Zoom", 100, 100, 500, 5, l.Zoom * 100, Percent, v => l.Zoom = v / 100);
                Looks("tone", l.Tone, t => { Session.Do(null); l.Tone = t; });
                var c = new CheckBox { Content = "Drag the panel instead of its picture", IsChecked = ArtSession.Frames, Margin = new Thickness(0, 4, 0, 0) }; c.Click += (s, e) => { ArtSession.Frames = c.IsChecked == true; Again(); }; form.Children.Add(c);
            }
            Head("Cut this panel in two");
            void Cut(bool down, double slant) => Try(() => { if (!Session.Split(down, slant)) throw new Exception("This panel is too small to cut."); Again(); });
            Wrap(Small("Side by side", () => Cut(true, 0)), Small("Side by side, slanted", () => Cut(true, 12)), Small("One above the other", () => Cut(false, 0)), Small("One above the other, slanted", () => Cut(false, -8)));
            Tell("The picture goes on across the cut. Give either part another one if you like.");
            Comic();
            Colours("Border", l.Line, true, c => l.Line = c); Slide("Thickness", 2.5, 0, 12, .5, l.LineWidth * 100, v => v.ToString("0.#"), v => l.LineWidth = v / 100);
            Colours("Behind the picture", l.Color, true, c => l.Color = c);
            Head("Size and place");
            Slide("Width", 30, 2, 150, 1, l.W * 100, v => Math.Round(v).ToString(), v => l.W = v / 100); Slide("Height", 30, 2, 120, 1, l.H * 100, v => Math.Round(v).ToString(), v => l.H = v / 100);
            Slide("Turn", 0, -180, 180, 1, Math.IEEERemainder(l.Angle, 360), v => Math.Round(v) + "\u00B0", v => l.Angle = v);
            Order();
        }
        private void Order()
        {
            Head("Order");
            Wrap(Small("Forward", () => { Session.Lift(1); Again(); }), Small("Backward", () => { Session.Lift(-1); Again(); }), Small("Duplicate", () => { Session.Twin(); Again(); }), Small("Delete", () => { Session.Drop(); Again(); }));
        }
        internal void AddFont(string file) { FontFile f = FontFile.Add(file); Set("font", () => Session.Selected.Font = f.Id); Again(); }
    }
}
