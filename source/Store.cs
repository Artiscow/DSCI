using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hshop;
using Hshop.Game;
using Hshop.Game.Depth;
using Hshop.Game.Gacha;
using Hshop.UI;
using Hshop.UI.Depth;
using Hshop.UI.Gacha;
using Hshop.UI.ViewModels;
using Hshop.UI.ViewModels.Depth;
using Hshop.UI.ViewModels.Gacha;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems
{
    /// A shop of its own on the PC for everything custom, with its own address. It uses the game's three order pages (goods,
    /// furniture, capsules), which then show custom items only; opened as the game's own apps they show none.
    internal static class Store
    {
        public const string App = "customstore", Goods = "custom_goods", Decor = "custom_decor", Toys = "custom_toys", Site = "custom-goods-market.jp";
        public const string NameEn = "Custom Goods Market", NameJa = "カスタムグッズ市場";
        private const UiScreen Furniture = (UiScreen)201, Capsules = (UiScreen)211;

        /// The pages are open as the Custom Store.
        public static bool On { get; private set; }

        private static readonly (string id, string en, string ja)[] tabs = { (Goods, "Goods and cards", "グッズ・カード"), (Decor, "Decorations", "装飾"), (Toys, "Capsule toys", "カプセルトイ") };

        public static bool Mine(string id) => id != null && (id.StartsWith("custom-") || id.StartsWith("standee_custom-") || id.StartsWith("tcg_cs") || id.StartsWith("tcgs_cs"));

        public static void Patch(Harmony h)
        {
            HarmonyMethod Me(string name) => new HarmonyMethod(typeof(Store), name);
            void Before(Type t, string method, string mine) => h.Patch(AccessTools.Method(t, method) ?? throw new Exception(t.Name + "." + method + " is missing"), Me(mine));
            void After(Type t, string method, string mine) => h.Patch(AccessTools.Method(t, method) ?? throw new Exception(t.Name + "." + method + " is missing"), null, Me(mine));

            section = AccessTools.FieldRefAccess<DepthPcScreen, string>("section");
            dist = AccessTools.FieldRefAccess<OrderScreen, string>("dist");

            After(typeof(Distributors), nameof(Distributors.Of), nameof(AfterOf));
            After(typeof(Distributors), nameof(Distributors.Name), nameof(AfterName));
            h.Patch(AccessTools.PropertyGetter(typeof(GameUiModels.OrderModel), "Distributors"), null, Me(nameof(AfterDistributors)));
            Before(typeof(OrderScreen), nameof(OrderScreen.SelectDistributor), nameof(BeforeSelect));
            After(typeof(OrderScreen), nameof(OrderScreen.ShowUpgrades), nameof(AfterShow));
            After(typeof(OrderScreen), "Url", nameof(AfterUrl));
            Before(typeof(DepthPcScreen), "Refresh", nameof(BeforeFurniture));
            After(typeof(DepthPcScreen), "Refresh", nameof(AfterFurniture));
            After(typeof(DepthPcScreen), "InSection", nameof(AfterInSection));
            h.Patch(AccessTools.PropertyGetter(typeof(GachaPcModel), "Series"), null, Me(nameof(AfterSeries)));
            h.Patch(AccessTools.Method(typeof(GachaPcScreen), "Refresh"), Me(nameof(BeforeCapsules)), Me(nameof(AfterCapsules)));
            After(typeof(PcApps), nameof(PcApps.SiteUrl), nameof(AfterSite));
            After(typeof(PcApps), nameof(PcApps.GoHome), nameof(Closed));
            After(typeof(PcApps), nameof(PcApps.ClearCurrent), nameof(Closed));
            Before(typeof(PcAppBar), nameof(PcAppBar.SetApp), nameof(BeforeBar));
            Before(typeof(PcDesktopScreen), "Launch", nameof(Closed));

            // things that are sold from a later day on
            Type model = typeof(GameUiModels.OrderModel);
            selected = AccessTools.FieldRefAccess<OrderScreen, IOffer>("selected");
            h.Patch(AccessTools.Method(model, "GetOffers"), Me(nameof(BeforeOffers)), finalizer: Me(nameof(OffersDone)));
            h.Patch(AccessTools.Method(typeof(OrderScreen), "MakeCard"), Me(nameof(BeforeCard)), finalizer: Me(nameof(Asked)));
            h.Patch(AccessTools.Method(typeof(OrderScreen), "RefreshDetail"), Me(nameof(BeforeDetail)), finalizer: Me(nameof(Asked)));
            h.Patch(AccessTools.PropertyGetter(model, "MaxHeatAllowed"), null, Me(nameof(AfterMaxHeat)));
            After(model, "HeatLockedReason", nameof(AfterReason));
            Before(model, "SetCartQty", nameof(BeforeCart));
            h.Patch(typeof(OrderBook).GetMethods().Where(m => m.Name == "Validate").OrderByDescending(m => m.GetParameters().Length).First(), null, Me(nameof(AfterValidate)));
            h.Patch(AccessTools.PropertyGetter(typeof(DepthModels), "Offers"), null, Me(nameof(AfterFurnitureOffers)));
            h.Patch(typeof(FurnitureShop).GetMethods().Where(m => m.Name == "BuyNow").OrderByDescending(m => m.GetParameters().Length).First(), Me(nameof(BeforeBuy)));
            Before(typeof(GachaSystem), "Order", nameof(BeforeCarton));

            PcApps.AddExtra(new PcApps.App
            {
                Id = App, Icon = "app-order", En = "Custom Store", Ja = "カスタムストア", ShortEn = "Custom", ShortJa = "カスタム",
                DescEn = "Buy the items you and others have made.", DescJa = "自作のアイテムを仕入れる。"
            }, null, Open);
        }

        private static void Closed() => On = false;

        public static bool Open()
        {
            if (UiHub.Nav == null || UiHub.Order == null) return false;
            Live.Sync();
            Show(Goods);
            return true;
        }

        /// From the editor to the page an item is on.
        public static void Leave(HsScreen from, IUiNavigator nav, string tab) { HsSfx.Tab(); Show(tab); if (On) nav.Close(from.Id); }

        /// Turns to one of the store's three pages.
        public static void Show(string tab)
        {
            IUiNavigator nav = UiHub.Nav;
            if (tab == Toys && (GachaHub.Pc == null || !GachaHub.InstallOn(nav)) || tab == Decor && DepthHub.Pc == null) { HsSfx.Error(); return; }
            On = true;
            PcApps.Opened(App);
            UiScreen to = tab == Goods ? UiScreen.OrderPc : tab == Decor ? Furniture : Capsules;
            foreach (UiScreen s in new[] { UiScreen.OrderPc, Furniture, Capsules }) if (s != to && nav.IsOpen(s)) nav.Close(s);
            if (tab == Decor) { DepthHub.PcTab = "furniture"; DepthHub.PcSection = Decor; }
            nav.Open(to);
            if (tab == Goods) ((nav as HsUIRoot)?.GetScreen(to) as OrderScreen)?.ShowUpgrades(false);
        }

        // ---- not out yet: shown with the day it comes, and not for sale

        private static AccessTools.FieldRef<OrderScreen, IOffer> selected;
        private static int asked;   // the day the card that is being drawn has to wait for
        private static string IdOf(IOffer o) => (o as GameUiModels.Offer)?.Id;
        private static string Sorry(string title, int day) => title + ": sold from day " + day;

        private static void BeforeOffers(GameUiModels.OrderModel __instance, out List<CatalogueItem> __state)
        {
            List<CatalogueItem> all = ShopGame.Instance?.state?.catalogue?.Items;
            __state = all == null ? null : Live.Waiting.Where(i => !all.Contains(i)).ToList();
            if (all != null) all.AddRange(__state);
        }
        private static void OffersDone(List<CatalogueItem> __state)
        {
            List<CatalogueItem> all = ShopGame.Instance?.state?.catalogue?.Items;
            if (__state != null && all != null) foreach (CatalogueItem i in __state) all.Remove(i);
        }

        // A card or the panel beside it can only be locked for its rating, so while a waiting item is drawn no rating is allowed.
        private static void BeforeCard(IOffer o) => asked = Live.Early(IdOf(o));
        private static void BeforeDetail(OrderScreen __instance) => asked = Live.Early(IdOf(selected(__instance)));
        private static void Asked() => asked = 0;
        private static void AfterMaxHeat(ref int __result) { if (asked > 0) __result = -1; }
        private static void AfterReason(ref LocText __result) { if (asked > 0) __result = Live.Reason(asked); }
        private static bool BeforeCart(IOffer offer, int qty) => qty <= 0 || Live.Early(IdOf(offer)) == 0;

        private static void AfterValidate(Cart cart, Catalogue cat, ref string __result)
        {
            if (__result != null || cart == null) return;
            OrderLine l = cart.lines.FirstOrDefault(x => x.qty > 0 && Live.Early(x.id) > 0);
            if (l != null) __result = Sorry(cat.Get(l.id)?.Title, Live.Early(l.id));
        }

        private static void AfterFurnitureOffers(ref IReadOnlyList<FurnitureOffer> __result)
        {
            if (!__result.Any(o => Live.Early(o.Id) > 0)) return;
            __result = __result.Select(o => { int day = Live.Early(o.Id); if (day > 0) { o.Locked = true; o.LockedReason = Live.Reason(day); } return o; }).ToList();
        }

        private static bool BeforeBuy(FurnitureDef def, ref string error, ref FixtureRecord __result)
        {
            int day = Live.Early(def?.id);
            if (day == 0) return true;
            error = Sorry(def.nameEn, day); __result = null;
            return false;
        }

        private static bool BeforeCarton(string series, ref string __result)
        {
            int day = Live.Early(series);
            if (day > 0) __result = Live.Reason(day).En;
            return day == 0;
        }

        // ---- goods and cards

        private static void AfterOf(CatalogueItem i, ref string __result) { if (i != null && Mine(i.id)) __result = Goods; }

        private static void AfterName(string id, ref string __result) { if (id == Goods) __result = NameEn; }

        private static void AfterDistributors(ref IReadOnlyList<Distributor> __result)
        {
            if (On) __result = tabs.Select(t => new Distributor { Id = t.id, Name = LocText.Of(t.en, t.ja), Blurb = LocText.Empty, Unlocked = true, LockedReason = LocText.Empty }).ToList();
        }

        private static bool BeforeSelect(string id)
        {
            if (!On || id != Decor && id != Toys) return true;
            Show(id);
            return false;
        }

        private static AccessTools.FieldRef<OrderScreen, string> dist;
        private static void AfterShow(OrderScreen __instance, bool on)
        {
            if (on || dist(__instance) == null) return;
            bool here = dist(__instance) == Goods;
            if (On && !here) __instance.SelectDistributor(Goods);
            else if (!On && here && UiHub.Order != null) __instance.SelectDistributor(UiHub.Order.Distributors[0].Id);
        }

        private static void AfterUrl(ref string __result)
        {
            int at = __result.IndexOf(".jp");
            if (On && at >= 0) __result = Site + __result.Substring(at + 3);
        }

        // ---- decorations

        private static AccessTools.FieldRef<DepthPcScreen, string> section;

        private static bool BeforeFurniture(DepthPcScreen __instance)
        {
            ref string s = ref section(__instance);
            if (!On) { if (s == Decor || s == Goods || s == Toys) s = "decor"; return true; }
            if (s == Goods || s == Toys)
            {
                string to = s;
                s = Decor;
                Show(to);
                return false;
            }
            s = Decor;
            return true;
        }

        private static void AfterFurniture(DepthPcScreen __instance)
        {
            if (!On) return;
            Tabs(__instance.Root.Q(null, "dp-chips"), Decor);
            if (__instance.Root.Q(null, "dp-grid")?.childCount == 0) Empty(__instance);
        }

        /// The store's own pages in place of a page's usual tabs.
        private static void Tabs(VisualElement bar, string current)
        {
            if (bar == null) return;
            bar.Clear();
            foreach (var t in tabs)
            {
                VisualElement tab = UiKit.Div("dp-tab");
                tab.Add(UiKit.L(LocText.Pick(t.en, t.ja), "dp-tab__name", "f-bold"));
                tab.EnableInClassList("dp-tab--on", t.id == current);
                if (t.id != current) tab.RegisterCallback<ClickEvent>(_ => { HsSfx.Tab(); Show(t.id); });
                bar.Add(tab);
            }
        }

        /// A page of the store without anything on it says where things come from.
        private static void Empty(HsScreen page)
        {
            VisualElement to = page.Root.Q("body")?.Q<ScrollView>()?.contentContainer;
            if (to == null || to.Q("nothing-yet") != null) return;
            Label l = UiKit.L(LocText.Pick("Nothing here yet. Make something in the Item Maker on this PC, and it is sold here at once.", "まだ何もありません。このPCの「アイテムメーカー」で作ると、すぐここに並びます。"), "f-body");
            l.name = "nothing-yet"; l.style.fontSize = 18; l.style.marginTop = 24; l.style.marginLeft = 8; l.style.whiteSpace = WhiteSpace.Normal; l.style.color = new UnityEngine.Color(.42f, .29f, .4f);
            to.Add(l);
        }

        private static void AfterInSection(DepthPcScreen __instance, FurnitureOffer o, ref bool __result)
        {
            bool mine = Mine(o.Id);
            if (On) __result = mine && !Live.Gone(o.Id); else if (mine) __result = false;
        }

        // ---- capsule toys

        private static void AfterSeries(ref IReadOnlyList<GachaSeriesRow> __result) => __result = __result.Where(r => Mine(r.Id) == On && !Live.Gone(r.Id))
            .Select(r => { int day = Live.Early(r.Id); if (day > 0) { r.Locked = true; r.LockedReason = Live.Reason(day); } return r; }).OrderBy(r => r.Locked).ToList();

        private static void BeforeCapsules(GachaPcScreen __instance) { if (On) __instance.Tab = "series"; }

        private static void AfterCapsules(GachaPcScreen __instance)
        {
            if (!On) return;
            Label seller = __instance.Root.Q<Label>("subtitle");
            if (seller != null) seller.text = "";
            if (!((IGachaPcModel)AccessTools.Property(typeof(GachaPcScreen), "M").GetValue(__instance)).Series.Any()) Empty(__instance);
            Tabs(__instance.Root.Q("tabs"), Toys);
        }

        // ---- the window around them

        private static void AfterSite(string id, ref string __result)
        {
            if (On && id == "furniture") __result = Site + "/catalog/decorations";
            if (On && id == "gacha") __result = Site + "/catalog/capsule-toys";
        }

        private static void BeforeBar(ref string id) { if (On && (id == "order" || id == "furniture" || id == "gacha")) id = App; }
    }
}
