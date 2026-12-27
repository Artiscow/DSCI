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
            public string Name; private readonly Pic pic; private readonly string file;
            public Shot(string name, Pic p) { Name = name; pic = p; }
            public Shot(string name, string f) { Name = name; file = f; }
            public BitmapSource Load() => (pic ?? Pic.Load(file)).Full();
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
        private BitmapSource now; private Point? grab; private double gx, gy;

        public ZoomWindow(Window owner, ResourceDictionary res, List<Shot> shots, int at, string use = null)
        {
            this.shots = shots; At = Math.Max(0, at);
            Owner = owner; Title = "Custom Item Maker"; Icon = owner.Icon; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = Math.Min(1200, SystemParameters.WorkArea.Width * .9); Height = SystemParameters.WorkArea.Height * .92; MinWidth = 520; MinHeight = 400;
            Background = Ui.Brush("#FCF3F5"); Foreground = Ui.Brush("#2A1830"); FontFamily = new FontFamily("Segoe UI, Yu Gothic UI"); FontSize = 14; UseLayoutRounding = true;
            Resources.MergedDictionaries.Add(res);
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            var both = new TransformGroup(); both.Children.Add(scale); both.Children.Add(move);
            back.Child = image; back.Background = PictureWindow.Checks; back.RenderTransform = both; back.RenderTransformOrigin = new Point(.5, .5);
            stage.Children.Add(back);

            var bar = new DockPanel { Margin = new Thickness(20, 12, 20, 14), LastChildFill = false };
            Button B(string text, Action act, string style = null) { var b = new Button { Content = text, Margin = new Thickness(6, 0, 0, 0) }; if (style != null) b.Style = (Style)res[style]; b.Click += (s, e) => act(); return b; }
            bar.Children.Add(name); bar.Children.Add(size);
            var right = new StackPanel { Orientation = Orientation.Horizontal };
            before = B("Previous", () => Go(-1)); after = B("Next", () => Go(1));
            if (shots.Count > 1) { right.Children.Add(before); right.Children.Add(after); }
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
                if (e.Key == Key.Left || e.Key == Key.PageUp) Go(-1); else if (e.Key == Key.Right || e.Key == Key.PageDown) Go(1);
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
                if (s.SnapX) d.DrawLine(guide, new Point(w / 2, 0), new Point(w / 2, h));
                if (s.SnapY) d.DrawLine(guide, new Point(0, h / 2), new Point(w, h / 2));
                if (s.Corners(w, h) is double[][] c)
                {
                    Point P(int i) => new Point(c[i][0], c[i][1]);
                    var white = new Pen(Brushes.White, 4); var pen = new Pen(Ui.Berry, 1.6);
                    foreach (Pen p in new[] { white, pen }) { for (int i = 0; i < 4; i++) d.DrawLine(p, P(i), P((i + 1) % 4)); d.DrawLine(p, new Point((c[0][0] + c[1][0]) / 2, (c[0][1] + c[1][1]) / 2), P(4)); }
                    for (int i = 0; i < 4; i++) d.DrawRectangle(Brushes.White, pen, new Rect(c[i][0] - 5, c[i][1] - 5, 10, 10));
                    d.DrawEllipse(Brushes.White, pen, P(4), 6, 6);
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
            var yes = new Button { Content = "Use it", Style = (Style)res["Primary"], Margin = new Thickness(8, 0, 0, 0) }; yes.Click += (a, b) => { sure = true; DialogResult = Session.Changed; }; ends.Children.Add(yes);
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
        public Action<PictureUse, Action<string>> Make;    // drawn by ComfyUI
        private void MakePicture(PictureUse use, Action<Pic> then) => Make(use, f => Try(() => { then(Pic.Load(f)); Again(); }));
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
            hint.Text = Session.Selected != null ? "Drag to move. The corners change the size, the round handle turns it." : "Click something to change it. Scroll to zoom in.";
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
            form.Children.Add(new TextBlock { Text = "Text and layout", FontSize = 22, FontWeight = FontWeights.SemiBold }); form.Children.Add(error);
            Head("Ready-made", 14);
            var ready = Wrap(Enumerable.Range(0, Layouts.Names.Length).Select(i => (UIElement)Small(Layouts.Names[i], () => { Layouts.Apply(Session, i, all); Again(); })).ToArray());
            if (Session.Sides.Count > 1)
            {
                var c = new CheckBox { Content = "On all sides, also the spine and the back", IsChecked = all, Margin = new Thickness(0, 2, 0, 0) }; c.Click += (s, e) => all = c.IsChecked == true; form.Children.Add(c);
            }
            Tell("Uses the title, number and circle you filled in. It replaces what is on the picture now, and you can change every part.");
            Head("Add");
            Wrap(Small("Text", () => { Session.PutText(); Again(); (form.Children.OfType<TextBox>().FirstOrDefault())?.Focus(); form.Children.OfType<TextBox>().FirstOrDefault()?.SelectAll(); }), Small("Picture", () => ChoosePicture(p => Session.PutPicture(p))), Small("Make a picture", () => MakePicture(PictureUse.Sticker, p => Session.PutPicture(p))));
            Wrap(Enumerable.Range(0, Layer.Shapes.GetLength(0)).Select(i => (UIElement)Small(Layer.Shapes[i, 1], () => { Session.PutShape(Layer.Shapes[i, 0]); Again(); })).ToArray());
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
                foreach (Layer x in Enumerable.Reverse(art.Layers)) { Layer t = x; Button b = Small(t.Label, () => { Session.Selected = t; Again(); }); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 0, 4); form.Children.Add(b); }
            }
            Head("Background");
            Wrap(Small(art.Base == null ? "Choose a picture" : "Change picture", () => ChoosePicture(Session.Under)), Small("Make one", () => MakePicture(PictureUse.Under(Session), Session.Under)), art.Base != null ? Small("Remove picture", () => { Session.Under(null); Again(); }) : null);
            if (art.Base != null) { Slide("Zoom", 100, 100, 400, 5, art.Zoom * 100, Percent, v => art.Zoom = v / 100); Tell("Drag the picture to choose the part that shows."); }
            else Colours("Colour", art.Paper, false, c => art.Paper = c);
        }

        private void Thing(Layer l)
        {
            var head = new DockPanel { LastChildFill = false };
            head.Children.Add(new TextBlock { Text = l.IsText ? "Text" : l.Label, FontSize = 22, FontWeight = FontWeights.SemiBold });
            Button done = Small("Done", () => { Session.Selected = null; Again(); }); DockPanel.SetDock(done, Dock.Right); head.Children.Add(done);
            form.Children.Add(head); form.Children.Add(error);
            if (l.IsText || l.Kind == "barcode")
            {
                var t = new TextBox { Text = l.Text, AcceptsReturn = l.IsText, TextWrapping = TextWrapping.Wrap, Height = l.IsText ? 72 : double.NaN, VerticalContentAlignment = l.IsText ? VerticalAlignment.Top : VerticalAlignment.Center, Margin = new Thickness(0, 12, 0, 0), MaxLength = 400 };
                AutomationProperties.SetName(t, "Text"); t.TextChanged += (s, e) => Set("text", () => l.Text = t.Text.Replace("\r", "")); form.Children.Add(t);
            }
            if (l.IsText)
            {
                Head("Font", 14);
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
            if (l.Kind != "picture") Colours("Colour", l.Color, !l.IsText, c => l.Color = c);
            if (l.Kind != "picture") { Colours("Outline", l.Line, true, c => l.Line = c); Slide("Thickness", 10, 0, 40, 1, l.LineWidth * 100, v => Math.Round(v).ToString(), v => l.LineWidth = v / 100); }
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
                Slide("Stretch", 100, 40, 200, 5, l.Wide * 100, Percent, v => l.Wide = v / 100);
                Slide("Spacing", 0, -10, 60, 1, l.Spacing * 100, v => Math.Round(v).ToString(), v => l.Spacing = v / 100);
                var c = new CheckBox { Content = "Top to bottom, as on Japanese spines", IsChecked = l.Columns, Margin = new Thickness(0, 6, 0, 0) }; c.Click += (s, e) => { Set("columns", () => { l.Columns = c.IsChecked == true; if (l.Columns && Math.Abs(l.Angle) == 90) l.Angle = 0; }); Again(); }; form.Children.Add(c);
                if (l.Text.Contains("\n"))
                {
                    var w = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; string[] names = { "Middle", l.Columns ? "Top" : "Left", l.Columns ? "Bottom" : "Right" };
                    foreach (int i in new[] { 1, 0, 2 }) { int n = i; var r = new RadioButton { Style = (Style)res["Chip"], Content = names[i], IsChecked = l.Align == i, GroupName = "align" }; r.Click += (s, e) => Set("align", () => l.Align = n); w.Children.Add(r); }
                    form.Children.Add(w);
                }
            }
            if (l.Kind != "picture") { var c = new CheckBox { Content = "Shadow", IsChecked = l.Shadow, Margin = new Thickness(0, 10, 0, 0) }; c.Click += (s, e) => Set("shadow", () => l.Shadow = c.IsChecked == true); form.Children.Add(c); }
            Head("Order");
            Wrap(Small("Forward", () => { Session.Lift(1); Again(); }), Small("Backward", () => { Session.Lift(-1); Again(); }), Small("Duplicate", () => { Session.Twin(); Again(); }), Small("Delete", () => { Session.Drop(); Again(); }));
        }
        internal void AddFont(string file) { FontFile f = FontFile.Add(file); Set("font", () => Session.Selected.Font = f.Id); Again(); }
    }
}
