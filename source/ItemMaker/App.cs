using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Win32;

[assembly: AssemblyTitle("Custom Item Maker")]
[assembly: AssemblyProduct("Custom Items for Doujin Shop Simulator")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace ItemMaker
{
    public static class App
    {
        private const string Game = "Doujin Shop Simulator", Mod = @"BepInEx\plugins\CustomItems";

        [STAThread]
        public static void Main()
        {
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) => { MessageBox.Show("Something went wrong: " + e.Exception.Message + "\n\nYour last change may not have worked. You can keep going.", "Custom Item Maker"); e.Handled = true; };
            string dir = FindItems();
            if (dir != null) app.Run(new MainWindow(dir));
        }

        /// The mod's Items folder: from where this program is, or from the Steam libraries, or by asking.
        private static string FindItems()
        {
            var at = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (DirectoryInfo d = at; d != null; d = d.Parent)
                if (ItemsIn(d.FullName) is string found) return found;
            foreach (string lib in SteamLibraries())
                if (ItemsIn(Path.Combine(lib, "steamapps", "common", Game)) is string found) return found;
            while (true)
            {
                if (MessageBox.Show("The Custom Items mod was not found. Choose DoujinShopSimulator.exe in the game folder, so your items can be saved in the right place.", "Custom Item Maker", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return null;
                var pick = new OpenFileDialog { Title = "Choose DoujinShopSimulator.exe", Filter = "Doujin Shop Simulator|DoujinShopSimulator.exe" };
                if (pick.ShowDialog() != true) return null;
                if (ItemsIn(Path.GetDirectoryName(pick.FileName)) is string found) return found;
                MessageBox.Show("The game is there, but the Custom Items mod is not. Install the mod first, then start this program again.", "Custom Item Maker");
            }
        }

        private static string ItemsIn(string dir)
        {
            foreach (string mod in new[] { dir, Path.Combine(dir, Mod) })
                if (File.Exists(Path.Combine(mod, "CustomItems.dll"))) return Directory.CreateDirectory(Path.Combine(mod, "Items")).FullName;
            return null;
        }

        private static IEnumerable<string> SteamLibraries()
        {
            string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (steam == null) return new string[0];
            var libs = new List<string> { steam };
            try { libs.AddRange(Regex.Matches(File.ReadAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf")), "\"path\"\\s+\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value.Replace(@"\\", @"\"))); }
            catch (IOException) { }
            return libs;
        }
    }
}
