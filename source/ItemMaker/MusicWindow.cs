using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace ItemMaker
{
    /// The songs for the shop: which ones play, and how loud.
    internal class MusicWindow : Window
    {
        private readonly ResourceDictionary res; private readonly StackPanel list = new StackPanel { Margin = new Thickness(24, 4, 24, 12) }; private readonly TextBlock status, percent; private readonly CheckBox on, games; private readonly Slider loud;
        private readonly MediaPlayer player = new MediaPlayer(); private string playing; private Songs.Settings now = Songs.Read(); private bool filling;

        public MusicWindow(Window owner, ResourceDictionary res)
        {
            this.res = res; Owner = owner; Title = "Custom Item Maker"; Icon = owner.Icon; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = 600; Height = Math.Min(640, SystemParameters.WorkArea.Height); MinWidth = 480; MinHeight = 420;
            Background = Ui.Brush("#FCF3F5"); Foreground = Ui.Brush("#2A1830"); FontFamily = new FontFamily("Segoe UI, Yu Gothic UI"); FontSize = 14; UseLayoutRounding = true; Resources.MergedDictionaries.Add(res); AllowDrop = true;
            var head = new StackPanel { Margin = new Thickness(24, 20, 24, 12) }; head.Children.Add(new TextBlock { Text = "Shop music", FontSize = 20, FontWeight = FontWeights.SemiBold }); head.Children.Add(new TextBlock { Text = Songs.Note, Style = (Style)res["Hint"], Margin = new Thickness(0, 6, 0, 12) });
            on = new CheckBox { Content = "Play my songs in the shop", IsChecked = now.On }; games = new CheckBox { Content = "Also play the game's own songs", IsChecked = now.Games, Margin = new Thickness(0, 8, 0, 0) };
            on.Click += (s, e) => { now.On = on.IsChecked == true; Keep(); }; games.Click += (s, e) => { now.Games = games.IsChecked == true; Keep(); }; head.Children.Add(on); head.Children.Add(games);
            loud = new Slider { Minimum = 0, Maximum = 150, Value = now.Volume * 100, SmallChange = 5, LargeChange = 10, Width = 260, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) }; AutomationProperties.SetName(loud, "How loud"); percent = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) }; row.Children.Add(new TextBlock { Text = "How loud", VerticalAlignment = VerticalAlignment.Center }); row.Children.Add(loud); row.Children.Add(percent); head.Children.Add(row);
            loud.ValueChanged += (s, e) => { if (filling) return; now.Volume = Math.Round(loud.Value / 5) * .05; percent.Text = Math.Round(now.Volume * 100) + "%"; player.Volume = Math.Min(1, now.Volume * .5); Keep(); }; percent.Text = Math.Round(now.Volume * 100) + "%";

            status = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10), Visibility = Visibility.Collapsed }; AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            var add = new Button { Style = (Style)res["Primary"], Content = "Add songs", Margin = new Thickness(8, 0, 0, 0) }; add.Click += (s, e) => { var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose songs", Filter = Songs.Filter, Multiselect = true }; if (d.ShowDialog(this) == true) Add(d.FileNames); };
            var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; right.Children.Add(new Button { Content = "Close", IsCancel = true }); right.Children.Add(add);
            var foot = new StackPanel { Margin = new Thickness(24, 12, 24, 20) }; foot.Children.Add(status); foot.Children.Add(right);
            var all = new DockPanel(); DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); all.Children.Add(head); all.Children.Add(foot); all.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = list }); Content = all;
            Drop += (s, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] f) Add(f); }; Closed += (s, e) => player.Close(); player.MediaEnded += (s, e) => Listen(null); player.MediaFailed += (s, e) => { string f = playing; Listen(null); Say(Songs.Name(f ?? "") + " could not be played here. The game may still play it.", false); };
            Fill();
        }
        internal void Add(string[] files) { try { int n = Songs.Add(files); if (!File.Exists(Path.Combine(Songs.Folder, "music.json"))) Songs.Write(now); Fill(); Say(n == 0 ? "These songs are already in the list." : n == 1 ? "One song added." : n + " songs added.", true); } catch (Exception e) { Fill(); Say(e.Message, false); } }
        private void Keep() { try { Songs.Write(now); } catch (Exception e) { Say("This could not be saved. " + e.Message, false); } }
        private void Say(string s, bool good) { status.Text = s; status.Foreground = (Brush)res[good ? "Good" : "Bad"]; status.Visibility = s.Length > 0 ? Visibility.Visible : Visibility.Collapsed; }
        private void Listen(string f) { player.Stop(); playing = f; if (f != null) { player.Open(new Uri(f)); player.Volume = Math.Min(1, now.Volume * .5); player.Play(); } Fill(); }

        private void Fill()
        {
            filling = true; list.Children.Clear(); List<string> all = Songs.All();
            if (all.Count == 0) list.Children.Add(new Border { Background = (Brush)res["Panel"], CornerRadius = new CornerRadius(8), Padding = new Thickness(16), Child = new TextBlock { Text = "No songs yet. Add MP3, OGG or WAV files, or drop them here.", Style = (Style)res["Hint"] } });
            foreach (string f in all)
            {
                string song = f, file = Path.GetFileName(f); var d = new DockPanel { LastChildFill = true };
                Button B(string text, Action act) { var b = new Button { Style = (Style)res["Link"], Content = text, Margin = new Thickness(8, 0, 0, 0) }; b.Click += (s, e) => act(); DockPanel.SetDock(b, Dock.Right); AutomationProperties.SetName(b, text + " " + Songs.Name(song)); return b; }
                d.Children.Add(B("Remove", () => { if (playing == song) { player.Close(); playing = null; } try { Songs.Remove(song); Say(Songs.Name(song) + " is in the recycle bin.", true); } catch (Exception e) { Say(e.Message, false); } Fill(); })); d.Children.Add(B(playing == song ? "Stop" : "Listen", () => Listen(playing == song ? null : song)));
                var c = new CheckBox { Content = new TextBlock { Text = Songs.Name(f), TextTrimming = TextTrimming.CharacterEllipsis }, IsChecked = !now.Off.Contains(file), VerticalAlignment = VerticalAlignment.Center }; c.Click += (s, e) => { if (c.IsChecked == true) now.Off.Remove(file); else now.Off.Add(file); Keep(); }; d.Children.Add(c);
                list.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 8, 10, 8), Margin = new Thickness(0, 0, 0, 6), Child = d });
            }
            filling = false;
        }
    }
}
