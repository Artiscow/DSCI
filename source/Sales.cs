using System;
using System.Collections.Generic;
using System.Linq;
using CustomItems.Maker;
using Hshop.Game;
using Hshop.UI.ViewModels;
using Hshop.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems
{
    using static Kit;

    /// The Custom tab's page about what was sold: how many, for how much, and what the shop kept of it.
    internal static class Sales
    {
        internal class Row_ { public string Id, Title, Now; public int Sold, Cost; public long Taken; public bool Toys; public long Kept => Taken - (long)Cost * Sold; }
        private static int days = 7;     // 0: since the start
        private static readonly (int days, string en, string ja)[] spans = { (1, "Today", "今日"), (7, "Last 7 days", "7日間"), (28, "Last 28 days", "28日間"), (0, "Since the start", "全期間") };

        /// All custom goods, cards and capsule toys that can be sold or were, the best first.
        internal static List<Row_> Rows(GameState s, int span)
        {
            int from = span == 0 ? int.MinValue : s.Day - span + 1; var rows = new Dictionary<string, Row_>();
            Row_ Of(string id, string title) => rows.TryGetValue(id, out Row_ r) ? r : rows[id] = new Row_ { Id = id, Title = title, Now = Buzz.Now(s, id) };
            foreach (CatalogueItem i in s.catalogue.Items.Concat(Live.Waiting)) if (Store.Mine(i.id)) Of(i.id, LocText.Pick(i.titleEn, string.IsNullOrEmpty(i.titleJa) ? i.titleEn : i.titleJa)).Cost = s.AvgCost(i.id);
            foreach (SaleRecord r in s.sales)
            {
                if (r.day < from || !Store.Mine(r.productId)) continue;
                if (!rows.TryGetValue(r.productId, out Row_ row)) { CatalogueItem i = s.catalogue.Get(r.productId); row = Of(r.productId, i != null ? LocText.Pick(i.titleEn, i.titleJa) : r.productId); row.Cost = s.AvgCost(r.productId); }
                row.Sold++; row.Taken += r.price;
            }
            // the game notes turns of its capsule machines with the series' name
            foreach (var g in Live.Toys())
            {
                Row_ row = Of(g.id, LocText.Pick(g.en, string.IsNullOrEmpty(g.ja) ? g.en : g.ja)); row.Toys = true;
                foreach (LedgerEntry e in s.economy.ledger) if (e.day >= from && e.category == LedgerCategory.Sale && e.memo == "Gacha: " + g.en) { row.Sold++; row.Taken += e.amount; }
            }
            return rows.Values.OrderByDescending(r => r.Taken).ThenBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static string Yen(long v) => (v < 0 ? "-" : "") + "\u00A5" + Math.Abs(v).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        private static string made;

        /// Lays the page over what the game's furniture page shows, or takes it away again.
        internal static void Show(VisualElement body, VisualElement footer, bool on)
        {
            if (body == null) return; VisualElement page = body.Q("custom-sales");
            if (!on) { if (page == null) return; page.RemoveFromHierarchy(); foreach (VisualElement e in body.Children()) e.style.display = StyleKeyword.Null; footer?.Show(true); return; }
            foreach (VisualElement e in body.Children()) if (e.name != "custom-sales") e.Show(false); footer?.Show(false);
            GameState s = ShopGame.Instance?.state; if (s == null) return;
            List<Row_> rows = Rows(s, days); string now = LocText.Pick("en", "ja") + days + string.Join("|", rows.Select(r => r.Id + r.Title + r.Sold + "/" + r.Taken + "/" + r.Cost + r.Now));
            if (page != null && now == made) return; made = now;
            Vector2 at = page?.Q<ScrollView>()?.scrollOffset ?? Vector2.zero; page?.RemoveFromHierarchy();
            page = Col().Pad(14, 22); page.name = "custom-sales"; page.style.flexGrow = 1; page.style.flexShrink = 1; page.style.minHeight = 0; page.style.width = Length.Percent(100); body.Add(page);

            VisualElement top = Row(true); page.Add(top);
            foreach (var x in spans) { int d = x.days; top.Add(new Choice(LocText.Pick(x.en, x.ja), () => { days = d; Show(body, footer, true); }) { On = d == days }.Gap(0, 8, 8)); }
            VisualElement sums = Row().Gap(8, 0, 12); page.Add(sums);
            void Sum(string name, string value) => sums.Add(Col().Back(White).Round(10).Border(1.5f, Line).Pad(10, 18).Gap(0, 12).Put(Text(name, 15, false, Soft), Text(value, 28, true)));
            Sum(LocText.Pick("Sold", "販売数"), rows.Sum(r => r.Sold).ToString("N0")); Sum(LocText.Pick("Took in", "売上"), Yen(rows.Sum(r => r.Taken))); Sum(LocText.Pick("Kept after costs", "利益"), Yen(rows.Where(r => !r.Toys).Sum(r => r.Kept)));

            float[] wide = { 90, 210, 130 };
            Label Cell(string t, int c, bool bold, Color? k = null) { Label l = Text(t, 17, bold, k, false); l.style.width = wide[c]; l.style.flexShrink = 0; l.style.unityTextAlign = TextAnchor.MiddleRight; return l; }
            VisualElement head = Row().Pad(4, 16); head.style.flexShrink = 0; Label item = Text(LocText.Pick("Item", "商品"), 15, false, Soft); item.style.flexGrow = 1; head.Put(item, Cell(LocText.Pick("Sold", "販売数"), 0, false, Soft), Cell(LocText.Pick("Took in", "売上"), 1, false, Soft), Cell(LocText.Pick("Kept", "利益"), 2, false, Soft)); page.Add(head);
            var list = new ScrollView(ScrollViewMode.Vertical); list.style.flexGrow = 1; list.style.flexShrink = 1; list.style.minHeight = 0; page.Add(list);
            if (rows.Count == 0) list.Add(Text(LocText.Pick("Nothing here yet. Make something in the Item Maker, order it, and its sales show up here.", "まだ何もありません。「アイテムメーカー」で作って仕入れると、ここに売上が出ます。"), 18, false, Soft).Gap(20, 0, 0, 8));
            long best = Math.Max(1, rows.Count == 0 ? 1 : rows.Max(r => r.Taken));
            foreach (Row_ r in rows)
            {
                VisualElement name = Col(); name.style.flexGrow = 1; name.style.flexShrink = 1; name.style.flexBasis = 0; name.style.minWidth = 0; name.Add(Text(r.Title, 18, true, null, false)); if (r.Now.Length > 0) name.Add(Text(r.Now, 15, false, Berry).Gap(2));
                VisualElement bar = Col().Back(Pink).Round(4), full = Col().Back(Berry).Round(4); bar.Size(80, 8); full.Size(Mathf.Max(r.Taken > 0 ? 4 : 0, 80f * r.Taken / best), 8); bar.Add(full); bar.style.flexShrink = 0;
                VisualElement took = Row(); took.style.width = wide[1]; took.style.flexShrink = 0; Label yen = Text(Yen(r.Taken), 17, r.Taken > 0, null, false); yen.style.flexGrow = 1; yen.style.unityTextAlign = TextAnchor.MiddleRight; took.Put(bar.Gap(0, 0, 0, 24), yen);
                VisualElement line = Row().Back(White).Round(8).Pad(10, 16).Gap(0, 6, 6); line.style.flexShrink = 0; line.Put(name, Cell(r.Sold.ToString("N0"), 0, false), took, Cell(r.Toys ? "\u2013" : r.Sold == 0 ? "" : Yen(r.Kept), 2, false, r.Kept < 0 && !r.Toys ? Bad : Ink)); list.Add(line);
            }
            if (rows.Any(r => r.Toys)) list.Add(Hint(LocText.Pick("For capsule toys every turn counts as one sale. The game buys them by the carton, so there is no profit per turn.", "カプセルトイは1回転を1販売として数えます。カートン単位で仕入れるため、1回ごとの利益は出ません。")).Gap(4, 0, 8, 4));
            page.schedule.Execute(() => list.scrollOffset = at).ExecuteLater(30);
        }
    }
}
