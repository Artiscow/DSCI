using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using CustomItems.Shared;

namespace ItemMaker
{
    internal static class Ui
    {
        public static SolidColorBrush Brush(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }
        public static readonly Brush Berry = Brush("#C93469"), Line = Brush("#C98AA0"), Soft = Brush("#75536A"), Panel = Brush("#F9E7EC"), Pink = Brush("#F6DDE4"), Bad = Brush("#B3261E");
        public static Path Icon(string data, Brush stroke, double thickness = 1.7) => new Path { Data = Geometry.Parse(data), Stroke = stroke, StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };

        /// The picture cropped to a shape around its middle: the crop the game makes.
        public static ImageBrush Crop(BitmapSource img, double aspect)
        {
            double a = (double)img.PixelWidth / img.PixelHeight;
            double w = a > aspect ? aspect / a : 1, h = a > aspect ? 1 : a / aspect;
            var b = new ImageBrush(img) { Viewbox = new Rect((1 - w) / 2, (1 - h) / 2, w, h), Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality);
            b.Freeze();
            return b;
        }

        public static Color Average(BitmapSource img, double shade)
        {
            var small = new FormatConvertedBitmap(new TransformedBitmap(img, new ScaleTransform(Math.Min(1, 24.0 / img.PixelWidth), Math.Min(1, 24.0 / img.PixelHeight))), PixelFormats.Bgra32, null, 0);
            var px = new byte[small.PixelWidth * small.PixelHeight * 4];
            small.CopyPixels(px, small.PixelWidth * 4, 0);
            double r = 0, g = 0, b = 0;
            for (int i = 0; i < px.Length; i += 4) { b += px[i]; g += px[i + 1]; r += px[i + 2]; }
            double k = shade * 4 / px.Length;
            return Color.FromRgb((byte)(r * k), (byte)(g * k), (byte)(b * k));
        }
    }

    /// A place for one picture: click to choose, or drop a file on it.
    internal class Slot : StackPanel
    {
        public Action<string> Chosen;
        public Action Removed;
        private readonly Button button;
        private readonly Border art;
        private readonly Rectangle dash;
        private readonly TextBlock empty;
        private readonly Button remove;
        private string name;
        private readonly TextBlock label;

        public Slot(string name, string emptyText, ResourceDictionary res)
        {
            this.name = name;
            Margin = new Thickness(0, 0, 18, 0);
            VerticalAlignment = VerticalAlignment.Top;
            var g = new Grid();
            dash = new Rectangle { RadiusX = 8, RadiusY = 8, Stroke = Ui.Line, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 4, 3 }, Fill = Brushes.White };
            empty = new TextBlock { Text = emptyText, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6), FontSize = 13, FontWeight = FontWeights.Normal, Foreground = Ui.Soft };
            art = new Border { CornerRadius = new CornerRadius(4) };
            g.Children.Add(dash); g.Children.Add(empty); g.Children.Add(art);
            var t = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };
            button = new Button { Content = g, Template = t, Cursor = Cursors.Hand, AllowDrop = true, Padding = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Left, FocusVisualStyle = (Style)res["Focus"] };
            button.Click += (s, e) =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose the " + this.name.ToLower(), Filter = MainWindow.PictureFilter };
                if (d.ShowDialog() == true) Chosen(d.FileName);
            };
            button.MouseEnter += (s, e) => dash.Stroke = Ui.Berry;
            button.MouseLeave += (s, e) => { dash.Stroke = Ui.Line; dash.Fill = Brushes.White; };
            button.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; dash.Fill = Ui.Pink; dash.Stroke = Ui.Berry; e.Handled = true; };
            button.DragLeave += (s, e) => { dash.Fill = Brushes.White; dash.Stroke = Ui.Line; };
            button.Drop += (s, e) => { dash.Fill = Brushes.White; if (e.Data.GetData(DataFormats.FileDrop) is string[] f && f.Length > 0) Chosen(f[0]); e.Handled = true; };
            Children.Add(button);
            Children.Add(label = new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, FontSize = 13, Margin = new Thickness(0, 7, 0, 0) });
            remove = new Button { Content = "Remove", Style = (Style)res["Link"], HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-8, 0, 0, 0) };
            AutomationProperties.SetName(remove, "Remove the " + name.ToLower());
            remove.Click += (s, e) => Removed();
            Children.Add(remove);
        }

        public void Rename(string text, string emptyText)
        {
            name = label.Text = text;
            empty.Text = emptyText;
            AutomationProperties.SetName(remove, "Remove the " + text.ToLower());
        }

        public void Show(Pic pic, double width, double height)
        {
            button.Width = width; button.Height = height;
            art.Background = pic != null ? Ui.Crop(pic.Image, width / height) : null;
            dash.Visibility = empty.Visibility = pic == null ? Visibility.Visible : Visibility.Hidden;
            remove.Visibility = pic != null ? Visibility.Visible : Visibility.Hidden;
            AutomationProperties.SetName(button, name + (pic == null ? ", empty, choose a picture" : ", choose another picture"));
        }
    }

    /// A slider whose value can also be left to the game.
    internal class AutoSlider : DockPanel
    {
        public Action Changed;
        private readonly Slider slider;
        private readonly TextBlock text;
        private readonly Button reset;
        private double start;
        private readonly Func<double, string> words;
        private bool quiet;
        public double? Value { get; private set; }

        /// `words` turns a value into text; without it the slider runs from 0 to 100%.
        public AutoSlider(string label, double start, ResourceDictionary res, Func<double, string> words = null, double max = 100, double step = 5)
        {
            this.start = start;
            this.words = words;
            Margin = new Thickness(0, 0, 0, 6);
            var l = new TextBlock { Text = label, Width = 130, VerticalAlignment = VerticalAlignment.Center };
            reset = new Button { Content = words != null ? "Usual" : "Automatic", Style = (Style)res["Link"], VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(reset, label + (words != null ? ": back to the usual value" : ": set to automatic"));
            text = new TextBlock { Width = words != null ? 64 : 78, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold, FontSize = 13 };
            slider = new Slider { Minimum = 0, Maximum = max, SmallChange = step, LargeChange = max / 10, IsSnapToTickEnabled = true, TickFrequency = step, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(slider, label);
            slider.ValueChanged += (s, e) => { if (quiet) return; Value = slider.Value; Draw(); Changed(); };
            reset.Click += (s, e) => { Set(null); Changed(); };
            SetDock(l, Dock.Left); SetDock(reset, Dock.Right); SetDock(text, Dock.Right);
            Children.Add(l); Children.Add(reset); Children.Add(text); Children.Add(slider);
            Set(null);
        }

        public void Range(double min, double max, double usual) { quiet = true; slider.Minimum = min; slider.Maximum = max; slider.LargeChange = (max - min) / 10; start = usual; quiet = false; Set(Value); }
        public void Set(double? v) { quiet = true; Value = v; slider.Value = v ?? start; quiet = false; Draw(); }
        private void Draw()
        {
            text.Text = words != null ? words(Value ?? start) : Value == null ? "Automatic" : Math.Round(Value.Value) + "%";
            text.Foreground = Value == null ? Ui.Soft : Brushes.Black;
            slider.Foreground = Value == null ? Ui.Line : Ui.Berry;
            reset.Visibility = Value == null ? Visibility.Hidden : Visibility.Visible;
        }
    }

    /// The finished product as a turning 3D model, built from the same crops and sizes the game uses.
    internal class Preview : Grid
    {
        private readonly ModelVisual3D model = new ModelVisual3D();
        private readonly AxisAngleRotation3D turn = new AxisAngleRotation3D(new Vector3D(0, 1, 0), -24), tilt = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 9);
        private readonly TextBlock empty;
        private Point? grab;
        private double grabTurn;
        public Action Turned;

        public Preview()
        {
            Background = Brushes.Transparent;
            var view = new Viewport3D { Camera = new PerspectiveCamera(new Point3D(0, 0, 4.3), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 30), ClipToBounds = true };
            view.Children.Add(new ModelVisual3D { Content = Lights() });
            var tr = new Transform3DGroup();
            tr.Children.Add(new RotateTransform3D(turn));
            tr.Children.Add(new RotateTransform3D(tilt));
            model.Transform = tr;
            view.Children.Add(model);
            Children.Add(view);
            empty = new TextBlock { Text = "Add a cover to see your item here", Foreground = Ui.Soft, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14) };
            Children.Add(empty);
            MouseLeftButtonDown += (s, e) => { grab = e.GetPosition(this); grabTurn = turn.Angle; turn.BeginAnimation(AxisAngleRotation3D.AngleProperty, null); turn.Angle = grabTurn; CaptureMouse(); };
            MouseMove += (s, e) => { if (grab != null) { turn.Angle = grabTurn + (e.GetPosition(this).X - grab.Value.X) * .8; Turned?.Invoke(); } };
            MouseLeftButtonUp += (s, e) => { grab = null; ReleaseMouseCapture(); };
            LostMouseCapture += (s, e) => grab = null;
        }

        public void TurnTo(double angle, bool animate = true)
        {
            double from = turn.Angle % 360;
            if (from - angle > 180) from -= 360;
            if (angle - from > 180) from += 360;
            turn.BeginAnimation(AxisAngleRotation3D.AngleProperty, null);
            turn.Angle = angle;
            if (animate && SystemParameters.ClientAreaAnimation)
                turn.BeginAnimation(AxisAngleRotation3D.AngleProperty, new DoubleAnimation(from, angle, TimeSpan.FromMilliseconds(420)) { EasingFunction = new QuinticEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop });
        }

        public void Show(Item it)
        {
            Format f = it.Format;
            bool ready = it.UsesShape ? it.Shape != null : it.Cover != null;
            empty.Text = it.UsesShape ? "Add a 3D model to see it here" : f.Decor != null ? "Add a picture to see it here" : "Add a cover to see your item here";
            empty.Visibility = ready ? Visibility.Hidden : Visibility.Visible;
            model.Content = Build(it, out _);
        }

        private static Model3DGroup Build(Item it, out double width)
        {
            width = 1.4;
            if (it.UsesShape) return it.Shape != null ? Shape(it, out width) : null;
            return it.Format.Decor != null ? Decoration(it) : Product(it);
        }

        /// The shop's picture of a 3D model.
        public static Pic Portrait(Item it)
        {
            bool figure = it.Format.Decor == null;
            int w = figure ? 900 : 800, h = figure ? 1500 : 800;
            Model3DGroup g = Build(it, out double width);
            var turned = new Transform3DGroup();
            turned.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), -20)));
            turned.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 7)));
            double seen = Math.Max(1.72 * 1.16 * w / h, width * 1.16), away = seen / 2 / Math.Tan(Math.PI / 12) + width / 2;
            var view = new Viewport3D { Width = w, Height = h, Camera = new PerspectiveCamera(new Point3D(0, 0, away), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 30) };
            view.Children.Add(new ModelVisual3D { Content = Lights() });
            view.Children.Add(new ModelVisual3D { Content = g, Transform = turned });
            var back = new Border { Width = w, Height = h, Background = figure ? Ui.Panel : null, Child = view };
            back.Measure(new Size(w, h)); back.Arrange(new Rect(0, 0, w, h)); back.UpdateLayout();
            var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            b.Render(back);
            return Pic.Of(b);
        }

        private static Model3DGroup Lights()
        {
            var lights = new Model3DGroup();
            lights.Children.Add(new AmbientLight(Color.FromRgb(188, 186, 188)));
            lights.Children.Add(new DirectionalLight(Color.FromRgb(92, 90, 88), new Vector3D(-.35, -.5, -1)));
            return lights;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], BitmapSource> decoded = new System.Runtime.CompilerServices.ConditionalWeakTable<byte[], BitmapSource>();

        private static Model3DGroup Shape(Item it, out double width)
        {
            ModelFile m = it.Shape.Placed(1, it.Turn, it.Tilt, 1e9, out double[] s);
            double k = 1.72 / Math.Max(s[1], Math.Max(s[0], s[2]) * 1.2);
            width = Math.Sqrt(s[0] * s[0] + s[2] * s[2]) * k;
            var g = new Model3DGroup();
            foreach (ModelFile.Part p in m.Parts.OrderBy(p => p.Mat.Cutout))
            {
                int n = p.Pos.Length / 3;
                var pos = new Point3DCollection(n); var nrm = new Vector3DCollection(n); var uv = new PointCollection(n);
                for (int i = 0; i < n; i++)
                {
                    pos.Add(new Point3D(p.Pos[i * 3] * k, (p.Pos[i * 3 + 1] - s[1] / 2) * k, p.Pos[i * 3 + 2] * k));
                    nrm.Add(new Vector3D(p.Nrm[i * 3], p.Nrm[i * 3 + 1], p.Nrm[i * 3 + 2]));
                    uv.Add(new Point(p.Uv[i * 2], p.Uv[i * 2 + 1]));
                }
                var mesh = new MeshGeometry3D { Positions = pos, Normals = nrm, TextureCoordinates = uv, TriangleIndices = new Int32Collection(p.Tri) };
                Color c = Color.FromRgb((byte)(Math.Min(1, p.Mat.R) * 255), (byte)(Math.Min(1, p.Mat.G) * 255), (byte)(Math.Min(1, p.Mat.B) * 255));
                Brush brush = new SolidColorBrush(c);
                if (p.Mat.Image != null)
                {
                    try { brush = new ImageBrush(decoded.GetValue(p.Mat.Image, Decode)) { Stretch = Stretch.Fill, TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1) }; }
                    catch (Exception) { }   // shown in its plain colour
                }
                var mat = new DiffuseMaterial(brush);
                if (brush is ImageBrush) mat.Color = c;
                g.Children.Add(new GeometryModel3D(mesh, mat) { BackMaterial = p.Mat.TwoSided ? mat : null });
            }
            return g;
        }

        private static BitmapSource Decode(byte[] file)
        {
            var b = new System.Windows.Media.Imaging.BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; b.DecodePixelWidth = 1024;
            b.StreamSource = new System.IO.MemoryStream(file);
            b.EndInit(); b.Freeze();
            return b;
        }

        /// Posters, cutouts and stickers, drawn like the mod builds them.
        private static Model3DGroup Decoration(Item it)
        {
            string id = it.Format.Id;
            double aspect = it.Cover != null ? (double)it.Cover.Image.PixelWidth / it.Cover.Image.PixelHeight : .707;
            bool cut = (id == "cutout" || id == "floor_sticker") && it.Cover != null;
            Outline o = cut ? it.Cover.Outline : Outline.Rect();
            double left = o.X.Min(), right = o.X.Max(), top = o.Y.Min(), low = o.Y.Max();
            double k = 1.6 / Math.Max(low - top, (right - left) * aspect * 1.2);
            double X(double u) => (u - (left + right) / 2) * aspect * k;
            double Y(double v) => ((top + low) / 2 - v) * k;
            double w = (right - left) * aspect * k / 2, h = (low - top) * k / 2, thick = id == "cutout" ? .006 : .003;
            Color white = Color.FromRgb(255, 252, 253);
            var g = new Model3DGroup();
            Material paper = new DiffuseMaterial(new SolidColorBrush(white));
            Material front = paper;
            if (it.Cover != null)
            {
                var pic = new ImageBrush(it.Cover.Image) { Stretch = Stretch.Fill, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1) };
                RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality);
                var both = new MaterialGroup();
                both.Children.Add(paper); both.Children.Add(new DiffuseMaterial(pic));
                front = both;
            }
            Material back = id == "poster_hanging" ? front : id == "cutout" ? new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(201, 168, 126))) : paper;
            foreach (int s in new[] { 1, -1 })
            {
                var m = new MeshGeometry3D();
                bool flip = s < 0 && id == "poster_hanging";
                for (int i = 0; i < o.X.Length; i++) { m.Positions.Add(new Point3D(X(o.X[i]), Y(o.Y[i]), s * thick)); m.TextureCoordinates.Add(new Point(flip ? 1 - o.X[i] : o.X[i], o.Y[i])); }
                for (int i = 0; i < o.Tri.Length; i += 3) { m.TriangleIndices.Add(o.Tri[i]); m.TriangleIndices.Add(o.Tri[i + (s > 0 ? 2 : 1)]); m.TriangleIndices.Add(o.Tri[i + (s > 0 ? 1 : 2)]); }
                g.Children.Add(new GeometryModel3D(m, s > 0 ? front : back));
            }
            for (int i = 0; id == "cutout" && i < o.X.Length; i++)
            {
                int j = (i + 1) % o.X.Length;
                Face(g, new SolidColorBrush(Color.FromRgb(236, 230, 226)), new Point3D(X(o.X[j]), Y(o.Y[j]), thick), new Point3D(X(o.X[i]), Y(o.Y[i]), thick), new Point3D(X(o.X[i]), Y(o.Y[i]), -thick), new Point3D(X(o.X[j]), Y(o.Y[j]), -thick));
            }
            Color metal = Color.FromRgb(178, 176, 184), wire = Color.FromRgb(90, 84, 96);
            if (id == "poster_framed")
            {
                double b = .016;
                Box(g, metal, 0, h, .004, w + b, b, .02); Box(g, metal, 0, -h, .004, w + b, b, .02);
                Box(g, metal, -w, 0, .004, b, h, .02); Box(g, metal, w, 0, .004, b, h, .02);
            }
            if (id == "poster")
                foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
                {
                    double cx = sx * (w - .012), cy = sy * (h - .012), a = .05, c = .018;
                    Point3D P(double along, double across) => new Point3D(cx + (along * sx - across * sx) * .707, cy + (-along * sy - across * sy) * .707, thick + .004);
                    var q = new[] { P(-a, -c), P(-a, c), P(a, c), P(a, -c) };
                    if (sx * sy < 0) Array.Reverse(q);
                    var tape = new SolidColorBrush(Color.FromArgb(170, 250, 244, 226));
                    Face(g, tape, q[0], q[1], q[2], q[3]); Face(g, tape, q[3], q[2], q[1], q[0]);
                }
            if (id == "poster_hanging")
            {
                Box(g, metal, 0, h, 0, w + .01, .022, .016); Box(g, metal, 0, -h, 0, w + .01, .022, .016);
                Box(g, wire, -w * .8, h + .16, 0, .003, .16, .003); Box(g, wire, w * .8, h + .16, 0, .003, .16, .003);
            }
            if (id == "cutout") Box(g, white, 0, -h, 0, Math.Max(w * .8, .12), .008, .15);
            return g;
        }

        private static void Box(Model3DGroup g, Color c, double x, double y, double z, double w, double h, double d)
        {
            var b = new SolidColorBrush(c);
            Point3D P(int i, int j, int k) => new Point3D(x + i * w, y + j * h, z + k * d);
            Face(g, b, P(-1, 1, 1), P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1));
            Face(g, b, P(1, 1, -1), P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1));
            Face(g, b, P(1, 1, 1), P(1, -1, 1), P(1, -1, -1), P(1, 1, -1));
            Face(g, b, P(-1, 1, -1), P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1));
            Face(g, b, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            Face(g, b, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
        }

        private static Model3DGroup Product(Item it)
        {
            Format f = it.Format;
            double k = 1.72 / Math.Max(f.H, f.W * 1.25), w = f.W * k / 2, h = f.H * k / 2, d = Math.Max(f.Id == "figure_loose" ? .01 : f.D * k / 2, .012);
            var g = new Model3DGroup();
            Color plain = Color.FromRgb(255, 252, 253), accent = it.Cover != null ? Ui.Average(it.Cover.Image, .8) : plain;
            Brush paper = Ui.Brush("#F2EEE4"), side = new SolidColorBrush(accent);
            bool book = f.SpineOnRight, wrapped = f.Back;
            Brush front = it.Cover != null ? (Brush)Ui.Crop(it.Cover.Image, f.W / f.H) : new SolidColorBrush(plain);
            Brush back = !wrapped ? new SolidColorBrush(plain) : it.Back != null ? Ui.Crop(it.Back.Image, f.W / f.H) : BackOf(it, f, accent);
            double thick = f.D / f.H;
            Brush spine = !f.Spine ? (wrapped ? side : new SolidColorBrush(plain)) : it.Spine != null ? Ui.Crop(it.Spine.Image, thick) : it.Cover != null ? Ui.Crop(it.Cover.Image, thick) : new SolidColorBrush(Color.FromRgb(246, 221, 228));
            Brush edge = book ? paper : wrapped ? side : new SolidColorBrush(plain);

            Face(g, front, new Point3D(-w, h, d), new Point3D(-w, -h, d), new Point3D(w, -h, d), new Point3D(w, h, d));
            Face(g, back, new Point3D(w, h, -d), new Point3D(w, -h, -d), new Point3D(-w, -h, -d), new Point3D(-w, h, -d));
            Face(g, f.SpineOnRight ? spine : edge, new Point3D(w, h, d), new Point3D(w, -h, d), new Point3D(w, -h, -d), new Point3D(w, h, -d));
            Face(g, f.SpineOnRight ? edge : spine, new Point3D(-w, h, -d), new Point3D(-w, -h, -d), new Point3D(-w, -h, d), new Point3D(-w, h, d));
            Face(g, edge, new Point3D(-w, h, -d), new Point3D(-w, h, d), new Point3D(w, h, d), new Point3D(w, h, -d));
            Face(g, edge, new Point3D(-w, -h, d), new Point3D(-w, -h, -d), new Point3D(w, -h, -d), new Point3D(w, -h, d));
            return g;
        }

        private static Brush BackOf(Item it, Format f, Color accent)
        {
            if (it.Cover == null) return new SolidColorBrush(accent);
            var g = new DrawingGroup();
            g.Children.Add(new GeometryDrawing(new SolidColorBrush(accent), null, new RectangleGeometry(new Rect(0, 0, f.W, f.H))));
            g.Children.Add(new GeometryDrawing(Ui.Crop(it.Cover.Image, f.W / f.H), null, new RectangleGeometry(new Rect(f.W * .25, f.H * .18, f.W * .5, f.H * .5))));
            return new DrawingBrush(g);
        }

        private static void Face(Model3DGroup g, Brush brush, Point3D a, Point3D b, Point3D c, Point3D e)
        {
            var m = new MeshGeometry3D();
            foreach (var p in new[] { a, b, c, e }) m.Positions.Add(p);
            foreach (var t in new[] { new Point(0, 0), new Point(0, 1), new Point(1, 1), new Point(1, 0) }) m.TextureCoordinates.Add(t);
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) m.TriangleIndices.Add(i);
            g.Children.Add(new GeometryModel3D(m, new DiffuseMaterial(brush)));
        }
    }
}
