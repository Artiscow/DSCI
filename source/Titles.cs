using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hshop;
using Hshop.UI.ViewModels;

namespace CustomItems
{
    /// The names of our items, and the price stickers on them.
    internal static class Titles
    {
        private static readonly Dictionary<string, string> english = new Dictionary<string, string>();
        private static readonly HashSet<(string, string)> pairs = new HashSet<(string, string)>();

        /// Gives back the Japanese name, so that it can be used where that is set.
        public static string Know(string en, string ja)
        {
            if (string.IsNullOrEmpty(en)) return ja;
            pairs.Add((en, en));      // the game takes the English name twice when there is no Japanese one
            if (!string.IsNullOrEmpty(ja) && en != ja) { english[ja] = en; pairs.Add((en, ja)); }
            return ja;
        }

        public static void Patch(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(LocDb), "Find"), new HarmonyMethod(typeof(Titles), nameof(BeforeFind)), new HarmonyMethod(typeof(Titles), nameof(AfterFind)));
            h.Patch(AccessTools.Method(typeof(Product), nameof(Product.SetLook)), new HarmonyMethod(typeof(Titles), nameof(BeforeLook)));
        }

        /// In other languages than English and Japanese the game looks for a sentence that fits a name. A Japanese one such as "A・B" fits
        /// one with two gaps, and came out as it is in place of the English name. Nobody has translated our names, so it is always the English one.
        private static bool BeforeFind(string en, string ja, ref string __result)
        {
            if (en == null || ja == null || !pairs.Contains((en, ja))) return true;
            __result = en; return false;
        }
        /// The same where a name stands in a sentence, and only its Japanese form is looked for.
        private static void AfterFind(string en, string ja, ref string __result)
        {
            if (en == null && ja != null && __result != null && english.TryGetValue(ja, out string own) && __result.Any(c => c >= '\u3040' && c <= '\u30FF' || c >= '\u3400' && c <= '\u9FFF')) __result = own;
        }

        /// The game puts a price sticker on about every fourth copy in shrink film. The sheets we make have nothing printed there, so it was an empty rectangle on the cover.
        private static void BeforeLook(Product __instance, ref bool withSticker)
        {
            if (withSticker && __instance.data != null && Bare.Contains(__instance.data.id)) withSticker = false;
        }
        /// Items whose sheet was made here. One with a sheet of its own, or a keychain, has a sticker on it.
        public static readonly HashSet<string> Bare = new HashSet<string>();
    }
}
