using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hshop;
using Hshop.Game;
using Hshop.UI.ViewModels;

namespace CustomItems
{
    /// Release rushes and sales of custom goods: more customers want them, and on sale they cost the shop less.
    internal static class Buzz
    {
        internal class Plan { public string Id, Title; public int From; public ItemMaker.SaleEvents Events; }
        /// All goods with events, by what the game sells them as.
        internal static readonly Dictionary<string, Plan> Plans = new Dictionary<string, Plan>();
        private static readonly Dictionary<string, float> wanted = new Dictionary<string, float>(); private static readonly Dictionary<string, int> off = new Dictionary<string, int>();
        private static GameState last; private static int lastDay, version = -1; internal static int Version;

        public static void Patch(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(DemandModel), nameof(DemandModel.Appeal)) ?? throw new Exception("DemandModel.Appeal is missing"), null, new HarmonyMethod(typeof(Buzz), nameof(AfterAppeal)));
            h.Patch(AccessTools.Method(typeof(Market), nameof(Market.Wholesale)) ?? throw new Exception("Market.Wholesale is missing"), null, new HarmonyMethod(typeof(Buzz), nameof(AfterWholesale)));
        }
        private static void AfterAppeal(CatalogueItem i, ref float __result) { if (wanted.Count > 0 && i?.id != null && wanted.TryGetValue(i.id, out float k)) __result *= k; }
        private static void AfterWholesale(CatalogueItem i, ref int __result) { if (off.Count > 0 && i?.id != null && off.TryGetValue(i.id, out int o)) __result = ItemMaker.Rules.Round10(__result * (100 - o) / 100.0); }

        /// The day an item came into the store of this save. Items without a first day of their own are noted when they are first seen.
        internal static int First(GameState s, Plan p)
        {
            if (p.From > 1) return p.From;
            string note = "customitems_first:" + p.Id + ":"; string had = s.flags.FirstOrDefault(f => f.StartsWith(note, StringComparison.Ordinal));
            if (had != null && int.TryParse(had.Substring(note.Length), out int day)) return day;
            s.flags.Add(note + s.Day); return s.Day;
        }

        /// Every frame; does something on a new day, in another save and when an item was changed.
        internal static void Tick()
        {
            GameState s = ShopGame.Instance?.state; if (s == null || s == last && s.Day == lastDay && version == Version) return;
            bool morning = s == last && s.Day == lastDay + 1; last = s; lastDay = s.Day; version = Version; wanted.Clear(); off.Clear(); int d = s.Day;
            foreach (Plan p in Plans.Values)
            {
                if (s.catalogue?.Get(p.Id) == null || Live.Early(p.Id) > 0) continue;
                int first = p.Events.Rush.Length > 0 ? First(s, p) : 0; double k = p.Events.Factor(d, first); if (k > 1) wanted[p.Id] = (float)k; if (p.Events.OnSale(d)) off[p.Id] = p.Events.Off;
                if (!morning) continue;
                if (p.Events.OnSale(d) && p.Events.Sale(d) == d) ShopGame.Instance.Log(p.Title + ": the sale starts today, " + p.Events.Off + "% off when you order.", p.Title + "：本日からセール、仕入れ値" + p.Events.Off + "%引き。");
                if (p.Events.Rushing(d, first) && first == d) ShopGame.Instance.Log(p.Title + " is out today, and customers are waiting for it.", p.Title + "：本日発売。お客さんが待っています。");
            }
        }

        /// What goes on with an item, for the sales page.
        internal static string Now(GameState s, string id)
        {
            if (!Plans.TryGetValue(id, out Plan p)) return ""; int d = s.Day; var l = new List<string>(); ItemMaker.SaleEvents e = p.Events;
            int early = Live.Early(id); if (early > 0) return LocText.Pick("Comes on day " + early, early + "日目に発売");
            if (e.Rush.Length > 0) { int first = First(s, p); if (e.Rushing(d, first)) l.Add(LocText.Pick("Release rush until day " + (first + e.Long - 1), "発売ラッシュ（" + (first + e.Long - 1) + "日目まで）")); }
            int sale = e.Sale(d); if (sale > 0) l.Add(sale <= d ? LocText.Pick("Sale until day " + (sale + e.Days - 1) + ", " + e.Off + "% off", "セール中（" + (sale + e.Days - 1) + "日目まで、" + e.Off + "%引き）") : LocText.Pick("Sale from day " + sale, sale + "日目からセール"));
            return string.Join(LocText.Pick(". ", "。"), l);
        }
    }
}
