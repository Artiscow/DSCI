using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Logging;
using CustomItems.Shared;
using HarmonyLib;
using Hshop;
using Hshop.Game;
using Hshop.Game.Depth;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomItems
{
    /// Loads every folder in CustomItems/Items as a product or a decoration. Products go in through the game's own
    /// CatalogueHooks and ShopWorld.Extra. The furniture list has no such opening, so its loading is patched.
    /// Live.cs changes the same lists while a game is running.
    [BepInPlugin("doujinshop.customitems", "Custom Items", ItemMaker.Updates.Now)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static string ItemsDir;
        internal static List<Item> items;   // built once per launch, when the game first asks for its catalogue or furniture
        internal static readonly List<Decoration> decorations = new List<Decoration>();

        private static Plugin self;
        /// Work that is spread over frames. It goes on when the shop PC is closed.
        internal static void Run(IEnumerator steps) => self.StartCoroutine(steps);

        private void Awake()
        {
            self = this;
            Log = Logger;
            ItemsDir = Path.Combine(Path.GetDirectoryName(Info.Location), "Items");
            Directory.CreateDirectory(ItemsDir);
            ItemMaker.ItemFolders.Root = ItemsDir;
            ItemMaker.FontFile.Folder = Path.Combine(Path.GetDirectoryName(Info.Location), "Fonts");
            ItemMaker.Updates.Load(ItemsDir);
            CatalogueHooks.Extenders.Add(Extend);
            Log.LogInfo("Items folder: " + ItemsDir);
            try { new Harmony("doujinshop.customitems").Patch(AccessTools.Method(typeof(FurnitureCatalog), nameof(FurnitureCatalog.Parse)), new HarmonyMethod(typeof(Plugin), nameof(Prepare)), new HarmonyMethod(typeof(Plugin), nameof(AfterFurniture))); }
            catch (Exception ex) { Log.LogError("Decorations are off, this version of the game loads its furniture differently: " + ex.Message); }
            Extra("Floors and wallpapers", Surface.Patch);
            Extra("Names in other languages and price stickers", Titles.Patch);
            Extra("Pictures across two pages", Book.Patch);
            Extra("Capsule toys", GachaSeries.Patch);
            Extra("Card sets", CardSet.Patch);
            Extra("Changes while a game is running", Live.Patch);
            Extra("Release rushes and sales", Buzz.Patch);
            Extra("The Custom tab in the store", Store.Patch);
            Extra("The Item Maker on the shop PC", Maker.MakerApp.Patch);
            try { KeepAfterRestart(); } catch (Exception ex) { Log.LogWarning("Mods may be missing after the game restarts itself: " + ex.Message); }
        }

        /// Puts the patcher in Restart/ where BepInEx looks for it, when it is not there yet.
        private static void KeepAfterRestart()
        {
            const string name = "CustomItems.Restart.dll"; string to = Path.Combine(Paths.PatcherPluginPath, name);
            if (File.Exists(to)) return;
            using (Stream s = typeof(Plugin).Assembly.GetManifestResourceStream(name) ?? throw new Exception(name + " is not in this build"))
            {
                var b = new byte[s.Length]; s.Read(b, 0, b.Length);
                Directory.CreateDirectory(Paths.PatcherPluginPath); File.WriteAllBytes(to, b);
            }
            Log.LogInfo("Installed " + name + " in " + Paths.PatcherPluginPath);
        }

        private static void Extra(string what, Action<Harmony> patch)
        {
            try { patch(new Harmony("doujinshop.customitems")); }
            catch (Exception ex) { Log.LogError(what + ": off, this version of the game works differently: " + ex.Message); }
        }

        private static bool quiet;
        private static void Try(Action a) { if (!quiet) try { a(); } catch (Exception e) { quiet = true; Log.LogError("The shop music: " + e); } }
        private void Update() { CardSet.Tick(); Live.Tick(); Buzz.Tick(); Try(Music.Tick); Maker.Dialogs.Tick(); Tell(); }

        private bool told;
        /// Once per start, when a save is open: there is a newer version.
        private void Tell()
        {
            if (told || ItemMaker.Updates.Newer == null || ShopGame.Instance?.state == null || ShopGame.Instance.Modal || Hshop.UI.ViewModels.UiHub.Nav == null || Hshop.UI.ViewModels.UiHub.Nav.IsOpen(Hshop.UI.ViewModels.UiScreen.Dialogue)) return;   // not behind a window or a conversation
            told = true;
            string v = ItemMaker.Updates.Newer.TrimStart('v', 'V');
            Log.LogInfo(ItemMaker.Updates.Text + " " + ItemMaker.Updates.Page);
            ShopGame.Instance.Log("Custom Items " + v + " is out. You can update in the Item Maker on the shop PC.", "Custom Items " + v + " が公開されました。ショップPCの「アイテムメーカー」から更新できます。");
        }

        /// For the patches: everything is read before the game sees any of its lists.
        internal static void Prepare()
        {
            try { Ready(); }
            catch (Exception ex) { Log.LogError(ex); }
        }

        /// Reads the folders, the first time it is called.
        private static void Ready()
        {
            if (items != null) return;
            items = new List<Item>();
            Stopwatch clock = Stopwatch.StartNew();
            int read = 0;
            foreach (string dir in ItemMaker.ItemFolders.All())
            {
                if (Off(dir)) continue;
                // one bad item never stops the others
                try { object it = Read(dir, true); Place(it); Live.Own(it, dir); read++; }
                catch (Exception ex) { Log.LogError(Path.GetFileName(dir) + " was not loaded: " + ex.Message); }
                Live.Seen(dir);
            }
            int rest = Paint.Rest(); Kept.Rest(); Kept.Tidy(Live.Ids);
            Log.LogInfo($"{read} item(s) read in {clock.ElapsedMilliseconds} ms" + (rest > 0 ? $", the pictures of {rest} follow while the game goes on" : ""));
        }

        internal static bool Off(string dir) => ItemMaker.ItemFolders.Off(dir);

        /// Makes what a folder describes, without telling the game about it. Later: pictures of products that take long may follow afterwards.
        internal static object Read(string dir, bool later = false)
        {
            string folder = Path.GetFileName(dir);
            Dictionary<string, object> json = Item.ReadJson(dir);
            string id = json.S("id"), other = Live.FolderOf(id);
            if (other != null && !string.Equals(other, dir, StringComparison.OrdinalIgnoreCase) && Directory.Exists(other)) throw new Exception("'" + ItemMaker.ItemFolders.Under(other).TrimEnd('/') + "/" + Path.GetFileName(other) + "' already uses the ID " + id.Substring("custom-".Length) + ". Give one of them another ID in the Item Maker");
            string format = (json.S("format") ?? "").Trim().ToLowerInvariant();
            if (format == GachaSeries.Format)
            {
                GachaSeries g = GachaSeries.Load(dir, json);
                Log.LogInfo($"{folder}: \"{g.def.en}\" (capsule toys, {g.def.kind}, heat {g.def.heat}, {g.def.price} yen a turn, {g.def.items.Count} prizes)");
                return g;
            }
            if (format == CardSet.Format)
            {
                CardSet c = CardSet.Load(dir, json);
                Log.LogInfo($"{folder}: \"{c.set.en}\" (card set {c.set.code}, {c.set.cards.Count} cards, pack {Hshop.Tcg.TcgCatalogue.PackRetail(c.set)} yen, box {Hshop.Tcg.TcgCatalogue.BoxRetail(c.set)} yen)");
                return c;
            }
            DecorKind kind = DecorKind.Get(format);
            if (kind?.Surface != null)
            {
                Surface s = Surface.Load(dir, json, kind);
                Log.LogInfo($"{folder}: \"{s.finish.nameEn}\" ({kind.Id}, {s.finish.price} yen, one picture covers {s.size.x:F2} x {s.size.y:F2} m)");
                return s;
            }
            if (kind != null)
            {
                Decoration d = Decoration.Load(dir, json, kind);
                Log.LogInfo($"{folder}: \"{d.def.nameEn}\" ({kind.Id}, heat {d.def.heat}, {d.def.price} yen, {d.def.w:F2} x {d.def.h:F2} m)");
                return d;
            }
            Item item = Item.Load(dir, json, GameConfig.Load(), later);
            Log.LogInfo($"{folder}: \"{item.line.titleEn}\" ({ProductFormats.Id(item.line.format)}, heat {item.line.heat}, retail {item.line.retail}, wholesale {item.line.wholesale}, {item.line.samples.Length} pages)");
            return item;
        }

        /// Puts it where the game's lists are filled from.
        internal static void Place(object it)
        {
            if (it is GachaSeries g) g.Keep();
            else if (it is CardSet c) c.Keep();
            else if (it is Surface s) s.Keep();
            else if (it is Decoration d)
            {
                decorations.Add(d);
                DepthConfig.Load().units.Add(new DepthConfig.UnitPrefab { unit = d.def.unit, prefab = d.prefab });
                if (d.picture != null && Live.Pictures != null) Live.Pictures[d.def.id] = d.picture;
                // Cutouts go into the game's own list of them, from which it makes the furniture entries itself.
                if (d.standee != null) StandeeCatalog.Override(StandeeCatalog.All.Where(s => s.id != d.standee.id).Concat(new[] { d.standee }).ToList());
            }
            else if (it is Item item)
            {
                items.Add(item);
                // Pillow covers are two products to the game: the cover itself (display stands) and "<id>_pack", its box.
                if (item.pillow == null) return;
                GameConfig cfg = GameConfig.Load();
                cfg.productCatalog.products.Add(item.pillow);
                cfg.productCatalog.products.Add(item.data);
            }
        }

        private static void AfterFurniture(FurnitureCatalog __result)
        {
            foreach (Decoration d in decorations)
            {
                FurnitureDef own = __result.Get(d.def.id);
                if (own == null) __result.defs.Add(d.def);
                else if (d.standee != null) { own.level = 1; own.descriptionEn = d.def.descriptionEn; own.descriptionJa = d.def.descriptionJa; }
            }
        }

        private static void Extend(Catalogue cat)
        {
            Live.Forget();
            Ready();
            int added = 0;
            foreach (Item item in items)
            {
                if (cat.Has(item.line.id))
                {
                    Log.LogWarning(item.folder + ": id '" + item.line.id + "' is already taken, skipped");
                    continue;
                }
                cat.Add(item.line);
                if (item.pillow == null) ShopWorld.Extra[item.line.id] = item.data;
                added++;
            }
            if (added > 0) cat.Source += " + " + added + " custom items";
            Log.LogInfo($"{added} custom product(s) in the catalogue, {decorations.Count} decoration(s), {Surface.all.Count} floor(s) and wallpaper(s), {GachaSeries.Count} capsule toy series, {CardSet.Count} card set(s)");
        }
    }

    internal class Item
    {
        public string folder;
        public CatalogueItem line;
        public ProductData data;
        public ProductData pillow;   // dakimakura only

        private static readonly string[] ImageTypes = { ".png", ".jpg", ".jpeg" };

        public static Dictionary<string, object> ReadJson(string dir)
        {
            string folder = Path.GetFileName(dir);
            string jsonPath = Path.Combine(dir, "item.json");
            if (!File.Exists(jsonPath)) throw new Exception("there is no item.json");
            Dictionary<string, object> json;
            try { json = MiniJson.ParseObject(File.ReadAllText(jsonPath)); }
            catch (Exception ex) { throw new Exception("item.json is not valid JSON (" + ex.Message + ")"); }

            // Always prefixed: a custom id can never collide with one of the game's, or with its save migrations.
            string id = json.Has("id") ? json["id"].ToString() : folder;
            id = Regex.Replace(id.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            if (id.Length == 0) throw new Exception("the id needs at least one letter a-z or digit (add \"id\" to item.json)");
            json["id"] = "custom-" + id;
            return json;
        }

        public static Item Load(string dir, Dictionary<string, object> json, GameConfig cfg, bool later)
        {
            string folder = Path.GetFileName(dir);
            // To the game a keychain is goods with its own model.
            string asked = (json.S("format") ?? "").Trim().ToLowerInvariant();
            bool keychain = asked == Charm.Id || asked == "goods" && (json.S("model_from") ?? "").StartsWith("goods_key");   // the second is how they were made before version 1.2
            if (keychain) json["format"] = "goods";
            if (!ProductFormats.TryParse(json.S("format"), out ProductFormat format))
                throw new Exception("unknown or missing \"format\". Use doujin, manga, magazine, dvd, game, goods, keychain, tapestry, dakimakura, figure, figure_loose, or for decorations poster_framed, poster, poster_hanging, cutout, floor_sticker, prop, floor or wallpaper, for capsule toys gacha, for cards card_set");
            if (format == ProductFormat.TcgPack || format == ProductFormat.TcgBox || format == ProductFormat.TcgSingle)
                throw new Exception("packs, boxes and single cards come with a whole set. Use \"card_set\"");

            string coverPath = FindImage(dir, "cover") ?? throw new Exception("there is no cover.png or cover.jpg");

            CatalogueItem line = CatalogueLoader.FromJson(json);
            if (!json.Has("title") && !json.Has("title_en")) line.titleEn = folder;
            line.cover = Path.GetFileName(coverPath);
            line.tags = new[] { ProductFormats.Id(line.format), "tier" + line.heat }.Concat(line.tags).Distinct().ToArray();
            if (line.heat == 0 && line.appeal.Count == 0) line.appeal = CatalogueLoader.AllAgesAppeal(line.id);
            line.samples = Pages(Path.Combine(dir, "pages"));
            line.samplesEn = Pages(Path.Combine(dir, "pages_en"));
            if (line.samples.Length == 0) line.samples = line.samplesEn;

            ProductData data = ScriptableObject.CreateInstance<ProductData>();
            data.hideFlags = HideFlags.HideAndDontSave;
            data.name = data.id = line.id;
            data.title = line.titleEn;
            data.titleJp = line.titleJa;
            Titles.Know(line.titleEn, line.titleJa); Titles.Bare.Remove(line.id);
            data.circle = line.circle;
            data.circleJp = line.circleJa;
            data.format = line.format;
            data.heat = line.heat;
            data.price = line.retail;

            string like = json.S("model_from"), model = line.format == ProductFormat.FigureLoose ? Models.Find(dir) : null;
            if (model != null) data.prefab = Models.Figure(model, json);
            else if (!string.IsNullOrEmpty(like))
            {
                ProductData source = cfg.productCatalog.products.Find(p => p != null && p.id == like);
                if (source == null) throw new Exception("model_from: the game has no product '" + like + "'");
                if (source.format != line.format)
                    throw new Exception($"model_from: '{like}' is a {ProductFormats.Id(source.format)}, this item is a {ProductFormats.Id(line.format)}");
                data.prefab = source.prefab;
                data.packaging = source.packaging;
            }

            if (keychain)
            {
                Keychain.Make(data, line, Art.Load(coverPath), cfg);
                if (FindImage(dir, "skin") is string own) data.skin = Art.Finish(Art.Load(own), line.id + "_skin");
                return new Item { folder = folder, line = line, data = data };
            }
            if (FindImage(dir, "skin") == null) Titles.Bare.Add(line.id);
            var item = new Item { folder = folder, line = line, data = data };
            if (line.format == ProductFormat.DakimakuraPack)
            {
                item.pillow = Object.Instantiate(data);
                item.pillow.hideFlags = HideFlags.HideAndDontSave;
                item.pillow.name = line.id;
                item.pillow.format = ProductFormat.Dakimakura;
                item.pillow.skin = null;
                data.name = data.id = line.id + "_pack";
            }
            Product prefab = data.prefab != null ? data.prefab.GetComponent<Product>() : null;
            if (prefab == null) prefab = cfg.ProductPrefab(line.format);
            var paint = new Paint(item, dir, coverPath, FindImage(dir, "skin"), prefab, line.format == ProductFormat.Goods && !string.IsNullOrEmpty(like));
            if (!paint.Start()) if (later) paint.Later(); else paint.Finish();
            return item;
        }

        internal static string FindImage(string dir, string name)
        {
            return ImageTypes.Select(ext => Path.Combine(dir, name + ext)).FirstOrDefault(File.Exists);
        }

        private static string[] Pages(string dir)
        {
            if (!Directory.Exists(dir)) return Array.Empty<string>();
            return Directory.GetFiles(dir)
                .Where(f => ImageTypes.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Where(f => !Path.GetFileNameWithoutExtension(f).EndsWith("_mosaic", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => Regex.Replace(Path.GetFileName(f), "[0-9]+", m => m.Value.PadLeft(8, '0')), StringComparer.OrdinalIgnoreCase)
                .Select(f => f.Replace('\\', '/'))
                .ToArray();
        }
    }
}
