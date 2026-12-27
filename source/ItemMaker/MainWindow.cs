using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomItems.Shared;

namespace ItemMaker
{
    public class MainWindow : Window
    {
        public const string PictureFilter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp";
        public readonly string ItemsDir;
        public Item Item = new Item();
        public bool Dirty { get; private set; }
        /// Asks a question; tests replace it. Returns the number of the chosen button, -1 for cancel.
        public Func<string, string, string[], int> Ask;

        private readonly Grid root;
        private readonly ResourceDictionary res;
        private readonly Slot cover, back, spine;
        private readonly Preview preview = new Preview();
        private readonly AutoSlider hype, quality, height, look, turn;
        private readonly List<AutoSlider> appeal = new List<AutoSlider>();
        private readonly EntryEditor entries;
        private readonly System.Windows.Threading.DispatcherTimer later;   // redraws the preview of a series shortly after the last change
        private bool filling, picking;

        public T Get<T>(string name) where T : class => root.FindName(name) as T;
        private TextBox Box(string n) => Get<TextBox>(n);
        private TextBlock Txt(string n) => Get<TextBlock>(n);

        public MainWindow(string itemsDir)
        {
            ItemsDir = itemsDir;
            Assembly me = Assembly.GetExecutingAssembly();
            using (Stream s = me.GetManifestResourceStream("ui.xaml")) root = (Grid)XamlReader.Load(s);
            using (Stream s = me.GetManifestResourceStream("app.ico")) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            res = root.Resources;
            Content = root;
            Title = "Custom Item Maker";
            Width = 1220; Height = 820; MinWidth = 1000; MinHeight = 600;
            Width = Math.Min(Width, SystemParameters.WorkArea.Width); Height = Math.Min(Height, SystemParameters.WorkArea.Height);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Ask = (title, text, buttons) => Question.Show(this, res, title, text, buttons);

            // type
            var types = Get<UniformGrid>("Types");
            types.SizeChanged += (s, e) => types.Columns = types.ActualWidth < 480 ? 4 : types.ActualWidth < 570 ? 5 : 6;
            types.SizeChanged += (s, e) => { foreach (string n in new[] { "Decor", "SetTypes" }) Get<UniformGrid>(n).Columns = types.ActualWidth < 520 ? 2 : 3; };
            foreach (Format f in Format.All)
            {
                bool deco = f.Decor != null || f.IsSet;
                var icon = new Grid { Width = 28, Height = 28 };
                var path = Ui.Icon(f.Icon, Ui.Berry); path.HorizontalAlignment = HorizontalAlignment.Left; path.VerticalAlignment = VerticalAlignment.Top;
                icon.Children.Add(path);
                var sp = new StackPanel { Orientation = deco ? Orientation.Horizontal : Orientation.Vertical }; sp.Children.Add(icon); sp.Children.Add(new TextBlock { Text = f.Name, Margin = deco ? new Thickness(8, 0, 0, 0) : new Thickness(0, 5, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
                var r = new RadioButton { Content = sp, Style = (Style)res["Chip"], GroupName = "type", Tag = f, Padding = new Thickness(4, 10, 4, 9) };
                AutomationProperties.SetName(r, f.Name);
                r.Checked += (s, e) => { path.Stroke = Brushes.White; if (filling) return; Item.Format = f; Item.Model = ""; Item.OwnShape = f.Id == "figure_loose"; Item.Height = null; Item.Retail = null; Box("RetailBox").Text = ""; Touch(); if (f.IsSet) entries.Open(); ShowFormat(); preview.TurnTo(-24); };
                r.Unchecked += (s, e) => path.Stroke = Ui.Berry;
                (f.IsSet ? Get<UniformGrid>("SetTypes") : deco ? Get<UniformGrid>("Decor") : types).Children.Add(r);
            }
            Get<ComboBox>("Model").SelectionChanged += (s, e) => { if (filling || !(Get<ComboBox>("Model").SelectedItem is ComboBoxItem c)) return; if (Item.Format.Id == Sets.Gacha) { Item.Kind = (string)c.Tag; Touch(); ShowModelHint(); entries.Refresh(); ShowPictures(); ShowNumbers(); preview.TurnTo(-24); return; } Item.OwnShape = (string)c.Tag == Rules.Own; Item.Model = Item.OwnShape ? "" : (string)c.Tag; Touch(); ShowModelHint(); ShowShape(); ShowPictures(); ShowNumbers(); };

            // series
            later = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            later.Tick += (s, e) => { later.Stop(); if (Item.Format.IsSet) ShowSeries(); };
            Closed += (s, e) => later.Stop();
            entries = new EntryEditor(res, () => Item) { Changed = () => { Touch(); ShowNumbers(); }, Say = Say };
            entries.Selected = () => { if (preview.Side != First) { Side(First); preview.TurnTo(-24); } ShowSeries(); };
            Get<StackPanel>("SetBox").Children.Add(entries);
            Bind("CodeBox", v => Item.Code = Regex.Replace(v.ToUpperInvariant(), "[^A-Z0-9]", ""));
            foreach (int p in Sets.Prices)
            {
                int price = p;
                var r = new RadioButton { Content = "\u00A5" + p, Style = (Style)res["Chip"], GroupName = "turnprice", Tag = p };
                r.Checked += (s, e) => { if (filling) return; Item.Retail = price; Touch(); ShowNumbers(); };
                Get<WrapPanel>("TurnPrices").Children.Add(r);
            }

            // pictures
            cover = new Slot("Cover", "Drop your cover here, or click to choose", res);
            back = new Slot("Back", "Made from the cover", res);
            spine = new Slot("Spine", "", res);
            foreach (Slot s in new[] { cover, back, spine }) Get<StackPanel>("Slots").Children.Add(s);
            cover.Chosen = p => SetPicture(p, x => Item.Cover = x, -24); cover.Removed = () => { Item.Cover = null; Touch(); ShowPictures(); };
            back.Chosen = p => SetPicture(p, x => Item.Back = x, 156); back.Removed = () => { Item.Back = null; Touch(); ShowPictures(); };
            spine.Chosen = p => SetPicture(p, x => Item.Spine = x, Item.Format.SpineOnRight ? -68 : 68); spine.Removed = () => { Item.Spine = null; Touch(); ShowPictures(); };

            // 3D model and size
            turn = new AutoSlider("Turn", 0, res, v => Math.Round(v) + "\u00B0"); turn.Range(-180, 180, 0);
            turn.Changed = () => { Item.Turn = turn.Value ?? 0; Touch(); preview.Show(Item); ShowSize(); preview.TurnTo(0, false); };
            Get<StackPanel>("TurnRow").Children.Add(turn);
            Get<Button>("Tip").Click += (s, e) => { Item.Tilt = Item.Tilt >= 180 ? -90 : Item.Tilt + 90; Touch(); preview.Show(Item); ShowSize(); };
            height = new AutoSlider("Height", 77, res, v => Math.Round(v) + " cm", 100, 1);
            height.Changed = () => { Item.Height = height.Value / 100; Touch(); ShowSize(); };
            Get<StackPanel>("SizeRow").Children.Add(height);
            look = new AutoSlider("Adds to the look", 1, res, v => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), 5, .1);
            look.Changed = () => { Item.Look = look.Value == null ? null : (double?)Math.Round(look.Value.Value, 1); Touch(); };
            Get<StackPanel>("LookRow").Children.Add(look);
            Get<Button>("ShapeChoose").Click += (s, e) =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a 3D model", Filter = Shape3D.Filter };
                if (d.ShowDialog(this) == true) SetShape(d.FileName);
            };
            Get<Button>("ShapeRemove").Click += (s, e) => { Item.Shape = null; Touch(); ShowShape(); ShowPictures(); ShowSize(); };
            var shapeDrop = Get<Border>("ShapeDrop");
            shapeDrop.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; shapeDrop.Background = Ui.Pink; e.Handled = true; };
            shapeDrop.DragLeave += (s, e) => shapeDrop.Background = Ui.Panel;
            shapeDrop.Drop += (s, e) => { shapeDrop.Background = Ui.Panel; if (e.Data.GetData(DataFormats.FileDrop) is string[] f && f.Length > 0) SetShape(f.FirstOrDefault(Shape3D.IsModel) ?? f[0]); };

            Get<Button>("AddPages").Click += (s, e) =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose one or more pictures", Filter = PictureFilter, Multiselect = true };
                if (d.ShowDialog(this) == true) AddPages(d.FileNames);
            };
            var drop = Get<Border>("PagesDrop");
            drop.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; drop.Background = Ui.Pink; e.Handled = true; };
            drop.DragLeave += (s, e) => drop.Background = Ui.Panel;
            drop.Drop += (s, e) => { drop.Background = Ui.Panel; if (e.Data.GetData(DataFormats.FileDrop) is string[] f) AddPages(f); };

            // details
            Bind("TitleBox", v => Item.Title = v.Trim()); Bind("TitleJaBox", v => Item.TitleJa = v.Trim()); Bind("CircleBox", v => Item.Circle = v.Trim()); Bind("SeriesBoxText", v => Item.Series = v.Trim());
            Bind("RetailBox", v => Item.Retail = Yen(v)); Bind("WholesaleBox", v => Item.Wholesale = Yen(v));
            foreach (string n in new[] { "RetailBox", "WholesaleBox" })
            {
                Box(n).PreviewTextInput += (s, e) => e.Handled = !e.Text.All(char.IsDigit);
                DataObject.AddPastingHandler(Box(n), (s, e) =>
                {
                    string digits = Regex.Replace(e.DataObject.GetData(DataFormats.UnicodeText) as string ?? "", "[^0-9]", "");
                    if (digits.Length == 0) e.CancelCommand(); else e.DataObject = new DataObject(DataFormats.UnicodeText, digits);
                });
            }
            for (int i = 0; i < 6; i++)
            {
                int heat = i;
                var r = new RadioButton { Content = Rules.Ratings[i], Style = (Style)res["Chip"], GroupName = "rating" };
                r.Checked += (s, e) => { if (filling) return; Item.Heat = heat; Touch(); ShowNumbers(); };
                Get<WrapPanel>("Ratings").Children.Add(r);
            }
            Get<Button>("AddTag").Click += (s, e) => AddTag();
            Box("TagBox").KeyDown += (s, e) => { if (e.Key == Key.Enter) { AddTag(); e.Handled = true; } };

            // more
            hype = new AutoSlider("Popularity", 50, res); quality = new AutoSlider("Quality", 50, res);
            hype.Changed = () => { Item.Hype = hype.Value / 100; Touch(); }; quality.Changed = () => { Item.Quality = (int?)quality.Value; Touch(); };
            Get<StackPanel>("Sliders").Children.Add(hype); Get<StackPanel>("Sliders").Children.Add(quality);
            for (int i = 0; i < Rules.Customers.GetLength(0); i++)
            {
                string key = Rules.Customers[i, 0];
                var a = new AutoSlider(Rules.Customers[i, 1], 50, res);
                a.Changed = () => { if (a.Value == null) Item.Appeal.Remove(key); else Item.Appeal[key] = a.Value.Value / 100; Touch(); };
                appeal.Add(a); Get<StackPanel>("AppealRows").Children.Add(a);
            }
            var lim = Get<CheckBox>("Limited");
            lim.Click += (s, e) => { Item.Limited = lim.IsChecked == true; Touch(); ShowNumbers(); };
            Get<Button>("More").Click += (s, e) => ShowMore(Get<StackPanel>("MoreBox").Visibility != Visibility.Visible);

            // preview
            Get<Grid>("Stage").Children.Add(preview);
            foreach (string n in new[] { "Front", "Spine", "Back", "In its pack", "Prize", "Machine card", "Card", "Pack", "Box" })
            {
                var r = new RadioButton { Content = n, Style = (Style)res["Chip"], GroupName = "side", Tag = n, Margin = new Thickness(3, 0, 3, 0), Padding = new Thickness(12, 4, 12, 4) };
                r.Click += (s, e) =>
                {
                    if (Item.Format.IsSet) { preview.Side = n; ShowSeries(); preview.TurnTo(n == "Box" ? -24 : 0); return; }
                    bool pack = n == "In its pack";
                    if (preview.Packed != pack) { preview.Packed = pack; preview.Show(Item); }
                    preview.TurnTo(pack ? -24 : n == "Front" ? 0 : n == "Back" ? 180 : Item.Format.SpineOnRight ? -90 : 90);
                };
                Get<StackPanel>("Sides").Children.Add(r);
            }
            preview.Turned = NoSide;

            // items
            var list = Get<ListBox>("List");
            list.SelectionChanged += (s, e) =>
            {
                if (picking || !(list.SelectedItem is ListBoxItem li)) return;
                string dir = (string)li.Tag;
                if (dir != Item.Dir && !LeaveItem()) { SelectCurrent(); return; }
                if (dir != Item.Dir) Open(ItemMaker.Item.Load(dir, true));
            };
            Get<Button>("NewItem").Click += (s, e) => New();
            Get<Button>("Save").Click += (s, e) => Save();
            Get<Button>("OpenFolder").Click += (s, e) => Process.Start("explorer.exe", "\"" + ItemsDir + "\"");
            Get<Button>("Toggle").Click += (s, e) => Try("The item could not be switched. ", () =>
            {
                Item.Switch(!Item.On);
                Fill(); RefreshList();
                Say(Item.On ? "Switched on. Restart the game to see it." : "Switched off. It stays here, but the game will not load it.", true);
            });
            Get<Button>("Copy").Click += (s, e) => Duplicate();
            Get<Button>("Delete").Click += (s, e) => DeleteItem();
            PreviewKeyDown += (s, e) =>
            {
                if (Keyboard.Modifiers != ModifierKeys.Control) return;
                if (e.Key == Key.S) { Save(); e.Handled = true; }
                if (e.Key == Key.N) { New(); e.Handled = true; }
            };
            Closing += (s, e) => { if (!LeaveItem()) e.Cancel = true; };

            RefreshList();
            Open(new Item());
        }

        // ---- the item on screen

        public void Open(Item it) { Item = it; Dirty = false; Fill(); Say("", true); Get<ScrollViewer>("Scroll").ScrollToTop(); SelectCurrent(); preview.TurnTo(-24, false); }

        public void New() { if (LeaveItem()) { Open(new Item()); Box("TitleBox").Focus(); Get<ScrollViewer>("Scroll").ScrollToTop(); } }

        private void Fill()
        {
            filling = true;
            foreach (RadioButton r in Get<UniformGrid>("Types").Children.Cast<RadioButton>().Concat(Get<UniformGrid>("Decor").Children.Cast<RadioButton>()).Concat(Get<UniformGrid>("SetTypes").Children.Cast<RadioButton>())) r.IsChecked = r.Tag == Item.Format;
            Box("SeriesBoxText").Text = Item.Series ?? ""; Box("SeriesBoxText").IsEnabled = Item.Series != null;
            look.Set(Item.Look); turn.Set(Item.Turn == 0 ? (double?)null : Item.Turn);
            Box("TitleBox").Text = Item.Title; Box("TitleJaBox").Text = Item.TitleJa; Box("CircleBox").Text = Item.Circle;
            Box("RetailBox").Text = Item.Retail?.ToString() ?? ""; Box("WholesaleBox").Text = Item.Wholesale?.ToString() ?? ""; Box("TagBox").Text = "";
            ((RadioButton)Get<WrapPanel>("Ratings").Children[Item.Format.Id == Sets.Cards ? Math.Max(1, Item.Heat) : Item.Heat]).IsChecked = true;
            Box("CodeBox").Text = Item.Code;
            hype.Set(Item.Hype * 100); quality.Set(Item.Quality);
            for (int i = 0; i < appeal.Count; i++) appeal[i].Set(Item.Appeal.TryGetValue(Rules.Customers[i, 0], out double v) ? v * 100 : (double?)null);
            Get<CheckBox>("Limited").IsChecked = Item.Limited;
            filling = false;
            ShowMore(Item.Hype != null || Item.Quality != null || Item.Limited || Item.Appeal.Count > 0);
            Get<StackPanel>("Actions").Visibility = Item.Dir != null ? Visibility.Visible : Visibility.Hidden;
            Get<Button>("Toggle").Content = Item.On ? "Switch off" : "Switch on";
            string notice = Item.Problem != null ? "Part of this item could not be read: " + Item.Problem.TrimEnd('.') + ". Fill in what is missing and save to repair it."
                : !Item.On ? "This item is switched off, so the game does not load it."
                : Item.HasSkin ? "This item has its own skin.png, so in the shop the game uses that instead of the cover, back and spine here." : null;
            Get<Border>("Notice").Visibility = notice != null ? Visibility.Visible : Visibility.Collapsed;
            Txt("NoticeText").Text = notice ?? "";
            Box("CodeBox").Tag = "Automatic: " + Sets.CodeFor(Item.Title);
            Error("TitleError", null); Error("CoverError", null); Error("ShapeError", null);
            Entry was = entries.Current;
            entries.Open();
            if (was != null && Item.Entries.Contains(was)) entries.Select(was);
            ShowTags(); ShowFormat();
        }

        private void Touch()
        {
            Dirty = true;
            if (Item.Format.IsSet) { later.Stop(); later.Start(); }
            if (Txt("Status").Text.Length > 0) Say("", true);
            Heading();
        }

        private void Heading()
        {
            Txt("Heading").Text = Item.Name;
            Title = (Dirty ? "\u2022 " : "") + Item.Name + " - Custom Item Maker";
            Txt("SumTitle").Text = Item.Title.Length > 0 ? Item.Title : "Untitled";
            Txt("SumCircle").Text = Item.Circle;
            Txt("SumCircle").Visibility = Item.Circle.Length > 0 && Item.Format.Decor == null && Item.Format.Id != Sets.Cards ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ShowFormat()
        {
            Format f = Item.Format;
            string[,] models = f.Id == "goods" ? Rules.GoodsModels : f.Id == "figure_loose" ? Rules.FigureModels : f.Id == Sets.Gacha ? Kinds : null;
            Get<StackPanel>("ModelRow").Visibility = models != null ? Visibility.Visible : Visibility.Collapsed;
            if (models != null)
            {
                bool was = filling; filling = true;
                Txt("ModelLabel").Text = f.Id == Sets.Gacha ? "What is in the capsules?" : f.Id == "goods" ? "What kind of goods?" : "Which model?";
                var box = Get<ComboBox>("Model");
                box.Items.Clear();
                for (int i = 0; i < models.GetLength(0); i++) box.Items.Add(new ComboBoxItem { Content = models[i, 1], Tag = models[i, 0] });
                var pick = box.Items.Cast<ComboBoxItem>().FirstOrDefault(c => (string)c.Tag == (Item.Format.Id == Sets.Gacha ? Item.Kind : Item.Format.Id == "figure_loose" && Item.OwnShape ? Rules.Own : Item.Model));
                if (pick == null) box.Items.Add(pick = new ComboBoxItem { Content = Item.Model, Tag = Item.Model });   // set by hand in item.json
                box.SelectedItem = pick;
                filling = was;
                ShowModelHint();
            }
            bool deco = f.Decor != null;
            foreach (string n in new[] { "CircleCol", "TagsBox", "WholesaleCol" }) Get<StackPanel>(n).Visibility = deco || f.IsSet && (n != "CircleCol" || f.Id == Sets.Cards) ? Visibility.Collapsed : Visibility.Visible;
            Get<Button>("More").Visibility = deco || f.IsSet ? Visibility.Collapsed : Visibility.Visible;
            if (deco || f.IsSet) Get<StackPanel>("MoreBox").Visibility = Visibility.Collapsed; else ShowMore(Item.Hype != null || Item.Quality != null || Item.Limited || Item.Appeal.Count > 0);
            Get<StackPanel>("LookBox").Visibility = deco ? Visibility.Visible : Visibility.Collapsed;
            if (deco) look.Range(0, 5, f.Decor.Appeal);
            Get<StackPanel>("SeriesBox").Visibility = !f.IsSet && (!deco || f.Id == "cutout") ? Visibility.Visible : Visibility.Collapsed;
            Txt("SeriesHint").Text = f.Id == "cutout" ? "Products with exactly the same series sell a little better near this cutout." : "Needed only if a cutout should help sell it: give both the same series.";
            Txt("RetailLabel").Text = f.Id == Sets.Cards ? "One pack, in yen" : deco ? "Price in yen" : "List price in yen";
            // the game counts every card pack as at least mild
            var rate = Get<WrapPanel>("Ratings").Children;
            rate[0].Visibility = f.Id == Sets.Cards ? Visibility.Collapsed : Visibility.Visible;
            { bool was = filling; filling = true; ((RadioButton)rate[f.Id == Sets.Cards ? Math.Max(1, Item.Heat) : Item.Heat]).IsChecked = true; filling = was; }
            Get<StackPanel>("SetBox").Visibility = f.IsSet ? Visibility.Visible : Visibility.Collapsed;
            Get<StackPanel>("CodeCol").Visibility = f.Id == Sets.Cards ? Visibility.Visible : Visibility.Collapsed;
            Get<WrapPanel>("TurnPrices").Visibility = f.Id == Sets.Gacha ? Visibility.Visible : Visibility.Collapsed;
            Get<Grid>("PriceBoxes").Visibility = f.Id == Sets.Gacha ? Visibility.Collapsed : Visibility.Visible;
            { bool was = filling; filling = true; foreach (RadioButton r in Get<WrapPanel>("TurnPrices").Children) r.IsChecked = (int)r.Tag == (Item.Retail ?? 300); filling = was; }
            System.Windows.Automation.AutomationProperties.SetName(Box("RetailBox"), Txt("RetailLabel").Text);
            height.Range(5, Item.MaxHeight * 100, Item.UsualHeight * 100);
            height.Set(Item.Height * 100);
            back.Visibility = f.Back ? Visibility.Visible : Visibility.Collapsed;
            spine.Visibility = f.Spine ? Visibility.Visible : Visibility.Collapsed;
            Get<StackPanel>("PagesBox").Visibility = f.Pages != null ? Visibility.Visible : Visibility.Collapsed;
            foreach (RadioButton r in Get<StackPanel>("Sides").Children) r.Visibility = SideOfSet((string)r.Tag) != (f.IsSet ? f.Id : null) || (string)r.Tag == "Spine" && !f.Spine || (string)r.Tag == "In its pack" && f.Id != Charm.Id || (string)r.Tag == "Back" && deco && f.Decor.Mount != "floor" && f.Decor.Mount != "ceiling" ? Visibility.Collapsed : Visibility.Visible;
            NoSide();
            preview.Packed = false; preview.Side = First;
            ShowShape(); ShowPages(); ShowPictures(); ShowNumbers();
        }

        private static readonly string[,] Kinds = KindNames();
        private static string[,] KindNames() { var k = new string[5, 2]; for (int i = 0; i < 5; i++) { k[i, 0] = Sets.Kinds[i, 0]; k[i, 1] = Sets.Kinds[i, 1]; } return k; }
        private static string SideOfSet(string side) => side == "Prize" || side == "Machine card" ? Sets.Gacha : side == "Card" || side == "Pack" || side == "Box" ? Sets.Cards : null;
        private string First => Item.Format.Id == Sets.Cards ? "Card" : "Prize";
        private void Side(string name) { preview.Side = name; foreach (RadioButton r in Get<StackPanel>("Sides").Children) r.IsChecked = Item.Format.IsSet && (string)r.Tag == name; }
        private void ShowSeries() { preview.Entry = entries.Current; preview.Show(Item); }
        public void AddEntries(IEnumerable<string> files) => entries.Add(files);
        internal EntryEditor Entries => entries;

        private void ShowModelHint()
        {
            string t = Item.Format.Id == Sets.Gacha ? (Sets.Big(Item.Kind) ? "They come in large 65 mm capsules, 50 to a machine." : "They come in 50 mm capsules, 80 to a machine.") : Item.Format.Id == "figure_loose"
                ? Item.OwnShape ? "Your model stands on the shelf. You can also order it and sell it like any other figure." : (Item.Model == "" ? "A flat card figure with your picture on it." : "The shop shows the game's own 3D figure. Your cover is used on the order site and in menus.")
                : Item.Model == "" ? "A pack on a hook, with your picture on the front."
                : "Your picture is printed on the game's own model. The preview shows it as a plain pack.";
            Txt("ModelHint").Text = t;
        }

        private void ShowPictures()
        {
            Format f = Item.Format;
            if (f.IsSet)
            {
                bool cards = f.Id == Sets.Cards;
                Txt("PicturesTitle").Text = cards ? "Pack and box" : "Machine card";
                cover.Rename(cards ? "Pack picture" : "Banner picture", cards ? "Taken from your rarest card. Drop another picture here to use that" : "Made from your prizes. Drop a wide picture here to use that");
                if (cards) cover.Show(Item.Cover, 236 * 832 / 1324.0, 236); else cover.Show(Item.Cover, 400, 400 * 352 / 1024.0);
                Txt("CoverHint").Text = cards ? "Printed on the booster pack and the booster box, with your title over it. Best size: 832 x 1324." : "The card behind the machine's window. It also shows your title, the prizes and the price. Best size: 1024 x 352.";
                Error("CoverError", null);
                Side(preview.Side ?? First);
                ShowSeries(); ShowSize();
                return;
            }
            double h = 236, w = h * f.W / f.H, bh = 150;
            bool deco = f.Decor != null, shape = Item.UsesShape, key = f.Id == Charm.Id;
            if (key && Item.Cover != null)
                try { var c = Item.Cover.Charm; }
                catch (Exception ex) { Item.Cover = null; Error("CoverError", "That picture cannot be used: " + ex.Message + "."); }
            Txt("PicturesTitle").Text = deco || key ? "Picture" : "Pictures";
            cover.Rename(deco || key ? "Picture" : "Cover", shape ? "Made from your model. Drop a picture here to use that instead" : key ? "Drop a PNG with a transparent background here, or click to choose" : deco ? "Drop your picture here, or click to choose" : "Drop your cover here, or click to choose");
            if (deco || key)
            {
                // Decorations take the shape of their picture.
                double shown = Item.Cover != null ? (double)Item.Cover.Image.PixelWidth / Item.Cover.Image.PixelHeight : shape || key ? 1 : .707;
                h = Math.Min(236, 380 / shown); w = h * shown;
                cover.Show(Item.Cover, w, h);
                if (Item.PictureReady) Error("CoverError", null);
                bool solid = Item.Cover != null && Item.Cover.Outline.X.Length == 4;
                Txt("CoverHint").Text = key ? KeyHint() : shape ? "This is what the Furniture app shows. PNG or JPG."
                    : f.Id == "cutout" ? (solid ? "This picture has no see-through background, so the cutout is a plain rectangle. For a cut shape, use a PNG with a transparent background." : "Use a PNG with a transparent background. It is cut out around the edge, with a thin white border.")
                    : f.Id == "floor_sticker" ? "Any shape. A PNG with a transparent background is cut out around its edge."
                    : "Any shape, nothing is cut off. PNG or JPG, about 1000 x 1414 for a normal poster.";
                preview.Show(Item);
                ShowSize();
                return;
            }
            cover.Show(Item.Cover, w, h);
            back.Show(Item.Back, bh * f.W / f.H, bh);
            spine.Show(Item.Spine, Math.Max(26, bh * f.D / f.H), bh);
            if (shape && Item.PictureReady) Error("CoverError", null);
            string hint = shape ? "The cover is what the order site and menus show." : "Best size: " + f.CoverHint + " or the same shape. PNG or JPG. You can drop files straight onto the boxes.";
            if (Item.Cover != null)
            {
                double a = (double)Item.Cover.Image.PixelWidth / Item.Cover.Image.PixelHeight / (f.W / f.H);
                if (f.Id == "dakimakura") hint = "The box shows the middle of your picture. The full pillow, " + f.CoverHint + ", is used on display stands.";
                else if (a > 1.12) hint = "Your cover is wider than a " + f.Word + ", so its sides are cut off as shown. Best size: " + f.CoverHint + ".";
                else if (a < .88) hint = "Your cover is taller than a " + f.Word + ", so its top and bottom are cut off as shown. Best size: " + f.CoverHint + ".";
                Error("CoverError", null);
            }
            if (f.Spine && Item.Spine == null) hint += " An empty spine is filled from the cover.";
            Txt("CoverHint").Text = hint;
            preview.Show(Item);
            ShowSize();
        }

        private string KeyHint()
        {
            if (Item.Cover == null) return "The charm is cut out around your picture, in clear acrylic with a thin white border. Your title goes on the card of its pack.";
            Charm c = Item.Cover.Charm;
            string size = " The charm is " + Math.Round(c.Width * 100, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " x " + Math.Round(c.Height * 100, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " cm.";
            return (c.Solid ? "This picture has no see-through background, so the charm is a plain rectangle. For a cut shape, use a PNG with a transparent background."
                : c.Dropped ? "Some parts were too far from the rest to hold on to, so they were left out. Move them closer in your picture to keep them."
                : "Cut out around your picture, in clear acrylic with a thin white border.") + size;
        }

        private void ShowShape()
        {
            Get<StackPanel>("ShapeBox").Visibility = Item.UsesShape ? Visibility.Visible : Visibility.Collapsed;
            Shape3D s = Item.Shape;
            Txt("ShapeName").Text = s == null ? "Drop your 3D model here" : s.Name;
            int n = s == null ? 0 : s.File.Triangles;
            Txt("ShapeInfo").Text = s == null ? "GLB works best. VRM, glTF, OBJ and STL work too."
                : n.ToString("N0") + " triangles." + (n > 150000 ? " That is a lot for one object. If the game slows down, use a simpler version." : "") + (s.File.Note != null ? " " + s.File.Note : "");
            Get<Button>("ShapeChoose").Content = s == null ? "Choose a file" : "Replace";
            Get<Button>("ShapeRemove").Visibility = Txt("ShapeInfo").Visibility = Visibility.Visible;
            if (s == null) Get<Button>("ShapeRemove").Visibility = Visibility.Collapsed; else Error("ShapeError", null);
            Get<DockPanel>("ShapeTurn").Visibility = s == null ? Visibility.Collapsed : Visibility.Visible;
        }

        public void SetShape(string path)
        {
            Try("", () =>
            {
                Mouse.OverrideCursor = Cursors.Wait;
                try { Item.Shape = Shape3D.Load(path); }
                finally { Mouse.OverrideCursor = null; }
                Item.Turn = Item.Tilt = 0; turn.Set(null);
                Touch(); ShowShape(); ShowPictures(); ShowNumbers(); NoSide(); preview.TurnTo(-24);
            });
        }

        private static string Cm(double m) => Math.Max(1, Math.Round(m * 100)) + " cm";

        private void ShowSize()
        {
            bool on = Item.Format.Decor != null || Item.UsesShape;
            Get<StackPanel>("SizeBox").Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            if (!on) return;
            double[] s = Item.Size();
            double wanted = Math.Min(Item.MaxHeight, Item.Height ?? Item.UsualHeight);
            Txt("SizeHint").Text = s == null ? "" : (Item.Format.Id == "floor_sticker" ? Cm(s[1]) + " long and " + Cm(s[0]) + " wide" : Cm(s[1]) + " tall and " + Cm(s[0]) + " wide") + (Item.UsesShape ? ", " + Cm(s[2]) + " deep" : "") + "."
                + (s[1] < wanted - .005 ? " It is so wide that it was made smaller to fit." : Item.Format.Id == "cutout" ? " An adult is about 170 cm." : "");
            Txt("SizeHint").Visibility = s == null ? Visibility.Collapsed : Visibility.Visible;
            ShowNumbers();
        }

        private void SetPicture(string path, Action<Pic> set, double angle)
        {
            if (Item.Format.IsSet)
            {
                Try("", () => { set(Pic.Load(path)); Side(Item.Format.Id == Sets.Cards ? "Pack" : "Machine card"); Touch(); ShowPictures(); preview.TurnTo(0); });
                return;
            }
            Try("", () =>
            {
                Pic p = Pic.Load(path);
                if (Item.Format.Id == Charm.Id)
                    try { var c = p.Charm; }
                    catch (Exception ex) { throw new Exception(System.IO.Path.GetFileName(path) + " cannot be used: " + ex.Message + "."); }
                set(p); Touch(); ShowPictures(); NoSide(); preview.TurnTo(angle); });
        }
        public void SetCover(string p) => cover.Chosen(p);
        public void SetBack(string p) => back.Chosen(p);
        public void SetSpine(string p) => spine.Chosen(p);

        public void AddPages(IEnumerable<string> files)
        {
            var failed = new List<string>();
            foreach (string f in ItemMaker.Item.Sorted(files.SelectMany(x => Directory.Exists(x) ? Directory.GetFiles(x) : new[] { x }).Where(Pic.IsPicture)))
            {
                try { Item.Pages.Add(Pic.Load(f)); Item.PagesChanged = true; }
                catch (Exception) { failed.Add(System.IO.Path.GetFileName(f)); }
            }
            Touch(); ShowPages();
            if (failed.Count > 0) Say("These could not be read and were left out: " + string.Join(", ", failed), false);
        }

        private void ShowPages()
        {
            var wrap = Get<WrapPanel>("Pages");
            wrap.Children.Clear();
            string kind = Item.Format.Pages ?? "Pages";
            Txt("PagesTitle").Text = kind + (Item.Pages.Count > 0 ? " (" + Item.Pages.Count + ")" : "");
            Txt("PagesEmpty").Text = kind == "Pages" ? "Optional. Drop the pages here in one go, and they are put in order by file name." : "Optional. Drop screenshots here, and they are put in order by file name.";
            Txt("PagesEmpty").Visibility = Item.Pages.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < Item.Pages.Count; i++)
            {
                int n = i;
                Pic p = Item.Pages[i];
                var sp = new StackPanel { Margin = new Thickness(0, 0, 9, 10), Width = 82 };
                var pic = new Image { Source = p.Image, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality);
                sp.Children.Add(new Border { Height = 112, Child = pic });
                var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
                row.Children.Add(PageButton("M5,0 L0,5 L5,10", "Move page " + (n + 1) + " earlier", n > 0, () => Move(n, -1)));
                row.Children.Add(PageButton("M0,0 L8,8 M8,0 L0,8", "Remove page " + (n + 1), true, () => { Item.Pages.RemoveAt(n); PagesEdited(); }));
                row.Children.Add(PageButton("M0,0 L5,5 L0,10", "Move page " + (n + 1) + " later", n < Item.Pages.Count - 1, () => Move(n, 1)));
                sp.Children.Add(row);
                wrap.Children.Add(sp);
            }
        }
        private Button PageButton(string icon, string name, bool on, Action act)
        {
            var b = new Button { Style = (Style)res["Tiny"], Content = Ui.Icon(icon, Ui.Brush("#2A1830"), 1.8), IsEnabled = on, ToolTip = name, Margin = new Thickness(1, 0, 1, 0) };
            AutomationProperties.SetName(b, name);
            b.Click += (s, e) => act();
            return b;
        }
        public void Move(int n, int by) { Pic p = Item.Pages[n]; Item.Pages.RemoveAt(n); Item.Pages.Insert(n + by, p); PagesEdited(); }
        private void PagesEdited() { Item.PagesChanged = true; Touch(); ShowPages(); }

        private void ShowTags()
        {
            var wrap = Get<WrapPanel>("Tags");
            wrap.Children.Clear();
            foreach (string t in Rules.Tags.Concat(Item.Tags.Where(x => !Rules.Tags.Contains(x))).ToList())
            {
                string tag = t;
                var b = new ToggleButton { Content = tag == "scifi" ? "sci-fi" : tag.Replace('_', ' '), IsChecked = Item.Tags.Contains(tag), Style = (Style)res["TagChip"] };
                b.Click += (s, e) => { if (b.IsChecked == true) Item.Tags.Add(tag); else Item.Tags.Remove(tag); Touch(); };
                wrap.Children.Add(b);
            }
        }
        private void AddTag()
        {
            foreach (string t in Box("TagBox").Text.Split(','))
            {
                string tag = Regex.Replace(t.Trim().ToLowerInvariant(), "\\s+", "-");
                if (tag == "sci-fi") tag = "scifi";
                if (tag == "slice-of-life") tag = "slice_of_life";
                if (tag.Length > 0 && !Item.Tags.Contains(tag)) { Item.Tags.Add(tag); Touch(); }
            }
            Box("TagBox").Text = "";
            ShowTags();
        }

        private static int? Yen(string v) => int.TryParse(v, out int n) && n > 0 ? n : (int?)null;

        private void ShowNumbers()
        {
            int autoRetail = Item.Format.Retail(Item.Heat), retail = Item.Retail ?? autoRetail, autoCost = Rules.Wholesale(retail, Item.Heat), cost = Item.Wholesale ?? autoCost, gain = retail - cost;
            Box("RetailBox").Tag = "Automatic: " + autoRetail.ToString("N0"); Box("WholesaleBox").Tag = "Automatic: " + autoCost.ToString("N0");
            Txt("PriceHint").Text = gain > 0 ? "You earn about \u00A5" + gain.ToString("N0") + " on every copy sold at list price. Prices drift a little with demand."
                : "At this price you lose money on every copy. Raise the list price or lower what you pay.";
            Txt("PriceHint").Foreground = gain > 0 ? Ui.Soft : Ui.Bad;
            Format f = Item.Format;
            if (f.Decor != null)
            {
                Txt("PriceHint").Text = "What one costs in the Furniture app. You get half of it back if you sell it.";
                Txt("PriceHint").Foreground = Ui.Soft;
            }
            if (f.Id == Sets.Gacha) Txt("PriceHint").Text = "What one turn of the machine costs. You pay half of that for each capsule, " + (Sets.Big(Item.Kind) ? 30 : 50) + " in a carton.";
            if (f.Id == Sets.Cards) Txt("PriceHint").Text = "You pay about half of this for a pack. A box of 20 costs customers a little less than 20 packs.";
            if (f.IsSet) Txt("PriceHint").Foreground = Ui.Soft;
            Rules.Source(Item.Format, Item.Heat, Item.Limited, out string seller, out string needs);
            var g = Get<Grid>("Facts");
            g.Children.Clear(); g.RowDefinitions.Clear();
            string[,] rows = { { "Type", Item.Format.Name }, { "Rating", Rules.Ratings[Item.Heat] }, { "List price", "\u00A5" + retail.ToString("N0") }, { "You pay", "\u00A5" + cost.ToString("N0") }, { "Sold by", seller }, { "You need", needs } };
            if (f.Decor != null)
            {
                double[] s = Item.Size();
                string place = f.Decor.Mount == "wall" ? "On a wall" : f.Decor.Mount == "ceiling" ? "Hangs from the ceiling" : f.Decor.Mount == "flat" ? "Lies on the floor" : "Stands on the floor";
                rows = new[,] { { "Type", f.Name }, { "Rating", Rules.Ratings[Item.Heat] }, { "Price", "\u00A5" + retail.ToString("N0") }, { "Size", s == null ? "-" : Cm(s[1]) + " x " + Cm(s[0]) }, { "Goes", place },
                    { "Sold in", "Furniture app, Decorations" }, { "You need", Item.Heat >= 4 ? "The back room" : Item.Heat == 3 ? "The 2F 18+ floor" : Item.Heat == 2 ? "An 18+ area to put it in" : "Nothing, it is there from day one" } };
            }
            string place3 = Item.Heat >= 4 ? "The back room" : Item.Heat == 3 ? "The 2F 18+ floor" : Item.Heat == 2 ? "An 18+ area" : null;
            if (f.Id == Sets.Gacha)
                rows = new[,] { { "Type", Sets.Kinds[Sets.KindAt(Item.Kind), 1] }, { "Rating", Rules.Ratings[Item.Heat] }, { "One turn", "\u00A5" + (Item.Retail ?? 300) }, { "Prizes", Item.Entries.Count + (Item.Entries.Any(x => x.Secret) ? ", " + Item.Entries.Count(x => x.Secret) + " secret" : "") },
                    { "A carton", "\u00A5" + ((Item.Retail ?? 300) / 2 * (Sets.Big(Item.Kind) ? 30 : 50)).ToString("N0") }, { "Sold by", "NEKO-PON, on the shop PC" }, { "You need", "A capsule machine" + (place3 != null ? " and " + char.ToLower(place3[0]) + place3.Substring(1) : "") } };
            if (f.Id == Sets.Cards)
            {
                string all = string.Join(", ", Enumerable.Range(0, 6).Select(i => Tuple.Create(i, Item.Entries.Count(x => x.Power == i))).Where(x => x.Item2 > 0).Select(x => x.Item2 + " " + Sets.RarityNames[x.Item1].ToLower()));
                int packYen = Rules.Round10(retail * (1 + .3 * Math.Max(0, Item.Heat - 1)));
                rows = new[,] { { "Type", "Card set for YOIBANA" }, { "Rating", Rules.Ratings[Math.Max(1, Item.Heat)] }, { "Cards", Item.Entries.Count + (all.Length > 0 ? ": " + all : "") }, { "A pack", "\u00A5" + packYen.ToString("N0") + ", 5 cards" }, { "A box", "\u00A5" + Rules.Round10(packYen * 20 * .95).ToString("N0") + ", 20 packs" },
                    { "Sold in", "The order site, as pack and box" }, { "You need", place3 ?? "Nothing, it is there from day one" } };
            }
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var a = new TextBlock { Text = rows[i, 0], Foreground = Ui.Soft, FontSize = 13, Margin = new Thickness(0, 0, 0, 7) };
                var b = new TextBlock { Text = rows[i, 1], FontSize = 13, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 7) };
                Grid.SetRow(a, i); Grid.SetRow(b, i); Grid.SetColumn(b, 1);
                g.Children.Add(a); g.Children.Add(b);
            }
            Heading();
        }

        private void ShowMore(bool on)
        {
            Get<StackPanel>("MoreBox").Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            Get<Button>("More").Content = on ? "Hide more options" : "More options: popularity, quality, customers";
        }

        // ---- saving and the list

        public bool Save()
        {
            Error("TitleError", Item.Title.Length == 0 ? "Give your item a title." : null);
            bool deco = Item.Format.Decor != null, noShape = Item.UsesShape && Item.Shape == null, noPicture = !Item.UsesShape && Item.Cover == null, noTitle = Item.Title.Length == 0;
            if (Item.Format.IsSet) return SaveSet(noTitle);
            bool plain = deco || Item.Format.Id == Charm.Id;
            string picture = plain ? "a picture" : "a cover";
            Error("ShapeError", noShape ? "Add a 3D model file." : null);
            Error("CoverError", noPicture ? (plain ? "Add a picture. There is nothing to show without one." : "Add a cover picture. The game cannot show the item without one.") : null);
            if (noShape || noPicture || noTitle)
            {
                Say("Not saved yet. It still needs " + string.Join(" and ", new[] { noShape ? "a 3D model" : null, noPicture ? picture : null, noTitle ? "a title" : null }.Where(x => x != null)) + ".", false);
                if (noShape) Get<StackPanel>("ShapeBox").BringIntoView(); else if (noPicture) cover.BringIntoView(); else Box("TitleBox").Focus();
                return false;
            }
            return Try("The item could not be saved. ", () =>
            {
                Item.Save(ItemsDir);
                Dirty = false;
                Fill(); RefreshList();
                Say(Item.On ? "Saved. Restart the game to see it." : "Saved. It is switched off, so the game will not load it yet.", true);
            });
        }

        private bool SaveSet(bool noTitle)
        {
            bool cards = Item.Format.Id == Sets.Cards;
            string one = cards ? "card" : "prize";
            int bare = Item.Entries.Count(e => e.Art == null && !(e.Shape != null && Item.Kind == "minifig"));
            string wrong = cards && Item.Entries.Count < Sets.MinCards ? "Add at least 5 cards. A pack holds 5 different ones." : Item.Entries.Count == 0 ? "Add at least one prize." : bare > 0 ? (bare == 1 ? "One " + one + " has no picture yet." : bare + " " + one + "s have no picture yet.") : null;
            Error("CoverError", null); Error("ShapeError", null);
            entries.Error(wrong);
            if (wrong != null || noTitle)
            {
                Say("Not saved yet. " + (wrong ?? "It still needs a title."), false);
                if (wrong != null) Get<StackPanel>("SetBox").BringIntoView(); else Box("TitleBox").Focus();
                return false;
            }
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                return Try("The item could not be saved. ", () =>
                {
                    Item.Save(ItemsDir);
                    Dirty = false;
                    Fill(); RefreshList();
                    Say(Item.On ? "Saved. Restart the game to see it." : "Saved. It is switched off, so the game will not load it yet.", true);
                });
            }
            finally { Mouse.OverrideCursor = null; }
        }

        private void Duplicate()
        {
            if (!LeaveItem()) return;
            Try("The item could not be duplicated. ", () =>
            {
                Item copy = ItemMaker.Item.Load(Item.Dir, true);
                copy.PrintsFrom = copy.Dir; copy.Dir = null; copy.HasSkin = false; copy.Json.Remove("id"); copy.Title += " (copy)";
                Open(copy);
                Touch();
                Say("This is a copy. Change it and save it as a new item.", true);
            });
        }

        private void DeleteItem()
        {
            if (Ask("Delete \u201C" + Item.Name + "\u201D?", Item.Format.Id == Sets.Cards ? "The set goes to the Recycle Bin. Its cards leave your binder and decks, and its packs and boxes your shop, the next time you load the save." : Item.Format.Id == Sets.Gacha ? "The series goes to the Recycle Bin. Machines loaded with it are empty the next time you load the save." : Item.Format.Decor != null ? "The item goes to the Recycle Bin. Any you have in your shop disappear the next time you load the save." : "The item goes to the Recycle Bin. Copies on your shop's shelves disappear the next time you load the save, and unopened boxes of it can no longer be used.", new[] { "Delete item" }) != 0) return;
            Try("The item could not be deleted. ", () =>
            {
                string name = Item.Name;
                ItemMaker.Item.Recycle(Item.Dir, true);
                RefreshList(); Open(new Item());
                Say(name + " was moved to the Recycle Bin.", true);
            });
        }

        /// True when the item on screen may be replaced: nothing to save, saved now, or given up.
        private bool LeaveItem()
        {
            if (!Dirty) return true;
            int a = Ask("Save your changes?", "\u201C" + Item.Name + "\u201D has changes that are not saved yet.", new[] { "Save", "Don't save" });
            if (a == 0) return Save();
            if (a == 1) { Dirty = false; return true; }
            return false;
        }

        public void RefreshList()
        {
            picking = true;
            var list = Get<ListBox>("List");
            list.Items.Clear();
            foreach (string dir in Directory.GetDirectories(ItemsDir).Where(d => !System.IO.Path.GetFileName(d).StartsWith(".")).OrderBy(d => System.IO.Path.GetFileName(d).TrimStart('_'), StringComparer.OrdinalIgnoreCase))
            {
                Item it = ItemMaker.Item.Load(dir, false);
                var row = new DockPanel { Opacity = it.On ? 1 : .6 };
                var thumb = new Border { Width = 34, Height = 46, CornerRadius = new CornerRadius(3), Background = Ui.Panel, Margin = new Thickness(0, 0, 10, 0) };
                BitmapSource img = Thumb(ItemMaker.Item.Find(dir, "cover") ?? ItemMaker.Item.Find(dir, "pack") ?? ItemMaker.Item.Find(dir, "header"));
                bool broken = it.Problem != null || it.Format.IsSet && it.Entries.Count == 0 || img == null && !it.Format.IsSet && !(it.Format.Id == "prop" && Shape3D.Find(dir) != null);
                if (img != null) thumb.Background = Ui.Crop(img, 34 / 46.0);
                row.Children.Add(thumb);
                var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                text.Children.Add(new TextBlock { Text = it.Name, FontWeight = FontWeights.SemiBold, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis });
                text.Children.Add(new TextBlock { Text = broken ? "Needs fixing" : it.Format.Name + (it.On ? "" : ", off"), FontSize = 12, Foreground = broken ? Ui.Bad : Ui.Soft });
                row.Children.Add(text);
                var li = new ListBoxItem { Content = row, Tag = dir, ToolTip = it.Name };
                AutomationProperties.SetName(li, it.Name);
                list.Items.Add(li);
            }
            Get<TextBlock>("ListEmpty").Visibility = list.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            picking = false;
            SelectCurrent();
        }

        private static BitmapSource Thumb(string path)
        {
            if (path == null) return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; b.DecodePixelHeight = 92;
                b.StreamSource = new MemoryStream(File.ReadAllBytes(path)); b.EndInit(); b.Freeze();
                return b;
            }
            catch (Exception) { return null; }
        }

        private void SelectCurrent()
        {
            picking = true;
            var list = Get<ListBox>("List");
            list.SelectedItem = list.Items.Cast<ListBoxItem>().FirstOrDefault(i => Item.Dir != null && (string)i.Tag == Item.Dir);
            picking = false;
        }

        // ---- small things

        private void Bind(string box, Action<string> set) => Box(box).TextChanged += (s, e) =>
        {
            if (filling) return;
            set(Box(box).Text); Touch();
            if (box == "TitleBox" && Item.Title.Length > 0) Error("TitleError", null);
            if (box.StartsWith("Title") && preview.Packed) preview.Show(Item);
            if (box == "TitleBox") Box("CodeBox").Tag = "Automatic: " + Sets.CodeFor(Item.Title);
            if (box == "RetailBox" || box == "WholesaleBox") ShowNumbers();
        };
        private void NoSide() { foreach (RadioButton r in Get<StackPanel>("Sides").Children) r.IsChecked = false; }
        private void Error(string name, string text) { Txt(name).Text = text ?? ""; Txt(name).Visibility = text != null ? Visibility.Visible : Visibility.Collapsed; }
        private void Say(string text, bool good) { Txt("Status").Text = text; Txt("Status").Foreground = (Brush)res[good ? "Good" : "Bad"]; Txt("Status").Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; }
        private bool Try(string what, Action act)
        {
            try { act(); return true; }
            catch (UnauthorizedAccessException) { Say(what + "Windows did not allow writing to the items folder.", false); }
            catch (Exception ex) { Say(what + ex.Message, false); }
            return false;
        }
    }

    internal class Question : Window
    {
        private int answer = -1;
        public static int Show(Window owner, ResourceDictionary res, string title, string text, string[] buttons)
        {
            var q = new Question { Owner = owner, Title = "Custom Item Maker", SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Background = Ui.Brush("#FCF3F5"),
                FontFamily = new FontFamily("Segoe UI, Yu Gothic UI"), FontSize = 14, Foreground = Ui.Brush("#2A1830"), UseLayoutRounding = true };
            q.Resources.MergedDictionaries.Add(res);
            var sp = new StackPanel { Margin = new Thickness(24, 20, 24, 20), Width = 400 };
            sp.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 20) });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = new Button { Content = "Cancel", IsCancel = true };
            row.Children.Add(cancel);
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                int n = i;
                var b = new Button { Content = buttons[i], Margin = new Thickness(8, 0, 0, 0), IsDefault = i == 0 };
                if (i == 0) b.Style = (Style)res["Primary"];
                b.Click += (s, e) => { q.answer = n; q.Close(); };
                row.Children.Add(b);
            }
            sp.Children.Add(row);
            q.Content = sp;
            q.ShowDialog();
            return q.answer;
        }
    }
}
