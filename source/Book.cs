using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Hshop.Game;
using Hshop.UI.ViewModels.Mocks;
using UnityEngine;

namespace CustomItems
{
    /// Pictures across two pages. The game prints every page with a margin; at the fold these have none, so that their halves meet.
    /// Pages in formats the game cannot read are exchanged for their PNG when the game asks for them.
    internal static class Book
    {
        private static bool half; private static BookPrinter last;
        private static readonly Dictionary<string, int> known = new Dictionary<string, int>();
        private static readonly AccessTools.FieldRef<BookPrinter, List<string>> samples = AccessTools.FieldRefAccess<BookPrinter, List<string>>("samples");

        public static void Patch(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(BookPrinter), "Print") ?? throw new Exception("BookPrinter.Print is missing"), new HarmonyMethod(typeof(Book), nameof(BeforePrint)));
            h.Patch(AccessTools.Method(typeof(BookPrinter), nameof(BookPrinter.ArtRect)), null, new HarmonyMethod(typeof(Book), nameof(AfterArtRect)));
            h.Patch(AccessTools.Method(typeof(BookPrinter), nameof(BookPrinter.Get)) ?? throw new Exception("BookPrinter.Get is missing"), new HarmonyMethod(typeof(Book), nameof(BeforeGet)));
            h.Patch(AccessTools.Method(typeof(MockProducts), nameof(MockProducts.LoadTextureOwned)) ?? throw new Exception("MockProducts.LoadTextureOwned is missing"), new HarmonyMethod(typeof(Book), nameof(BeforeLoad)));
        }

        private static void BeforeGet(BookPrinter __instance, PageSpec p)
        {
            if (p.Kind != PageKind.Sample || __instance.Has(p)) return;
            List<string> all = samples(__instance); if (p.Sample >= 0 && p.Sample < all.Count) all[p.Sample] = Readable(all[p.Sample]);
        }
        /// Screenshots of games and DVDs. The game loads those that stand still by itself.
        private static bool BeforeLoad(ref string path, ref Texture2D __result)
        {
            try { if (Ours(path)) __result = Films.Load(path); }
            catch (Exception e) { Plugin.Log.LogWarning("Moving screenshots: " + Path.GetFileName(path) + ": " + e.Message); }
            if (__result != null) return false;
            path = Readable(path); return true;
        }
        private static bool Ours(string path) => !string.IsNullOrEmpty(path) && Path.GetFullPath(path).StartsWith(Path.GetFullPath(Plugin.ItemsDir), StringComparison.OrdinalIgnoreCase) && File.Exists(path);
        private static string Readable(string path)
        {
            try { return Ours(path) ? Plain.File(path) : path; }
            catch (Exception e) { Plugin.Log.LogWarning("Pages: " + e.Message); return path; }
        }

        private static void BeforePrint(BookPrinter __instance, PageSpec p)
        {
            half = false;
            try
            {
                if (__instance != last) { last = __instance; known.Clear(); }   // another book, or the same one after it was changed
                List<string> all = samples(__instance);
                if (p.Kind != PageKind.Sample || p.Sample < 0 || p.Sample >= all.Count || all[p.Sample] == null) return;
                // the right half on a right page, the left one on a left page; anything else is torn apart anyway
                int h = Half(all[p.Sample]); half = h == 2 && BookPrinter.Side(p) < 0 || h == 1 && BookPrinter.Side(p) > 0;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Pages: " + e.Message); }
        }
        private static void AfterArtRect(int side, ref Vector4 __result)
        {
            if (!half) return;
            float w = __result.z - __result.x;
            if (side > 0) { __result.x = 1 - w; __result.z = 1; } else { __result.x = 0; __result.z = w; }
        }

        /// Which half of a picture a page is, from "spreads" in its item's item.json: 1 the left one, 2 the right one.
        private static int Half(string file)
        {
            if (known.TryGetValue(file, out int h)) return h;
            string key = file; file = Plain.Origin(file); string name = Path.GetFileNameWithoutExtension(file), dir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(file)));
            if (name.EndsWith("_mosaic", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 7);
            if (dir != null && dir.StartsWith(Path.GetFullPath(Plugin.ItemsDir), StringComparison.OrdinalIgnoreCase) && int.TryParse(name, out int n) && File.Exists(Path.Combine(dir, "item.json")))
                foreach (object s in ItemMaker.Json.List(ItemMaker.Json.At(ItemMaker.Json.Read(File.ReadAllText(Path.Combine(dir, "item.json"))), "spreads")))
                    if (ItemMaker.Json.Number(s)) { int first = Convert.ToInt32(s); if (first == n) h = 2; else if (first == n - 1) h = 1; }
            return known[key] = h;
        }
    }
}
