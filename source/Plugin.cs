using System;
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
using Hshop.UI.ViewModels.Depth;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomItems
{
    /// Loads every folder in CustomItems/Items as a product or a decoration. Products go in through the game's own
    /// CatalogueHooks and ShopWorld.Extra. The furniture list has no such opening, so its loading is patched.
    [BepInPlugin("doujinshop.customitems", "Custom Items", "1.3.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        private string itemsDir;
        private List<Item> items;   // built once per launch, when the game first asks for its catalogue or furniture
        private readonly List<Decoration> decorations = new List<Decoration>();
        private static Plugin instance;

        private void Awake()
        {
            Log = Logger;
            instance = this;
            itemsDir = Path.Combine(Path.GetDirectoryName(Info.Location), "Items");
            Directory.CreateDirectory(itemsDir);
            CatalogueHooks.Extenders.Add(Extend);
            Log.LogInfo("Items folder: " + itemsDir);
            try { new Harmony("doujinshop.customitems").Patch(AccessTools.Method(typeof(FurnitureCatalog), nameof(FurnitureCatalog.Parse)), new HarmonyMethod(typeof(Plugin), nameof(BeforeFurniture)), new HarmonyMethod(typeof(Plugin), nameof(AfterFurniture))); }
            catch (Exception ex) { Log.LogError("Decorations are off, this version of the game loads its furniture differently: " + ex.Message); }
            Extra("Capsule toys", GachaSeries.Patch);
            Extra("Card sets", CardSet.Patch);
        }

        private static void Extra(string what, Action<Harmony> patch)
        {
            try { patch(new Harmony("doujinshop.customitems")); }
            catch (Exception ex) { Log.LogError(what + " are off, this version of the game loads them differently: " + ex.Message); }
        }

        private void Update() => CardSet.Tick();

        /// For the patches: everything is read before the game sees any of its lists.
        internal static void Prepare() => BeforeFurniture();

        /// Reads the folders, the first time it is called.
        private void Ready()
        {
            if (items != null) return;
            GameConfig cfg = GameConfig.Load();
            items = new List<Item>();
            LoadAll(cfg);
            foreach (Item item in items)
            {
                // Pillow covers are two products to the game: the cover itself (display stands) and "<id>_pack", its box.
                if (item.pillow == null) continue;
                cfg.productCatalog.products.Add(item.pillow);
                cfg.productCatalog.products.Add(item.data);
            }
            foreach (Decoration d in decorations) DepthConfig.Load().units.Add(new DepthConfig.UnitPrefab { unit = d.def.unit, prefab = d.prefab });
            var shown = AccessTools.Field(typeof(DepthHub), "pictures")?.GetValue(null) as Dictionary<string, Texture2D>;
            if (shown != null) foreach (Decoration d in decorations) if (d.picture != null) shown[d.def.id] = d.picture;
            // Cutouts go into the game's own list of them, from which it makes the furniture entries itself.
            if (decorations.Any(d => d.standee != null)) StandeeCatalog.Override(StandeeCatalog.All.Concat(decorations.Where(d => d.standee != null).Select(d => d.standee)).ToList());
        }

        private static void BeforeFurniture()
        {
            try { instance.Ready(); }
            catch (Exception ex) { Log.LogError(ex); }
        }

        private static void AfterFurniture(FurnitureCatalog __result)
        {
            foreach (Decoration d in instance.decorations)
            {
                FurnitureDef own = __result.Get(d.def.id);
                if (own == null) __result.defs.Add(d.def);
                else if (d.standee != null) { own.level = 1; own.descriptionEn = d.def.descriptionEn; own.descriptionJa = d.def.descriptionJa; }
            }
            if (instance.decorations.Count > 0) Log.LogInfo(instance.decorations.Count + " custom decoration(s) in the furniture list");
        }

        private void Extend(Catalogue cat)
        {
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
            Log.LogInfo(added + " custom item(s) in the catalogue");
        }

        private void LoadAll(GameConfig cfg)
        {
            var ids = new HashSet<string>();
            int others = 0, wave = 3;   // the game has two card sets of its own
            Stopwatch clock = Stopwatch.StartNew();
            foreach (string dir in Directory.GetDirectories(itemsDir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                string folder = Path.GetFileName(dir);
                if (folder.StartsWith("_") || folder.StartsWith(".")) continue;   // "_name" switches an item off
                try
                {
                    Dictionary<string, object> json = Item.ReadJson(dir);
                    if (!ids.Add(json.S("id"))) throw new Exception("another folder already uses the id '" + json.S("id") + "'");
                    string format = (json.S("format") ?? "").Trim().ToLowerInvariant();
                    if (format == GachaSeries.Format)
                    {
                        GachaSeries g = GachaSeries.Load(dir, json);
                        g.Keep(); others++;
                        Log.LogInfo($"{folder}: \"{g.def.en}\" (capsule toys, {g.def.kind}, heat {g.def.heat}, {g.def.price} yen a turn, {g.def.items.Count} prizes)");
                        continue;
                    }
                    if (format == CardSet.Format)
                    {
                        CardSet c = CardSet.Load(dir, json, wave);
                        c.Keep(); others++; wave++;
                        Log.LogInfo($"{folder}: \"{c.set.en}\" (card set {c.set.code}, {c.set.cards.Count} cards, pack {Hshop.Tcg.TcgCatalogue.PackRetail(c.set)} yen, box {Hshop.Tcg.TcgCatalogue.BoxRetail(c.set)} yen)");
                        continue;
                    }
                    DecorKind kind = DecorKind.Get(format);
                    if (kind != null)
                    {
                        Decoration d = Decoration.Load(dir, json, kind);
                        decorations.Add(d);
                        Log.LogInfo($"{folder}: \"{d.def.nameEn}\" ({kind.Id}, heat {d.def.heat}, {d.def.price} yen, {d.def.w:F2} x {d.def.h:F2} m)");
                        continue;
                    }
                    Item item = Item.Load(dir, json, cfg);
                    items.Add(item);
                    Log.LogInfo($"{folder}: \"{item.line.titleEn}\" ({ProductFormats.Id(item.line.format)}, heat {item.line.heat}, " +
                                $"retail {item.line.retail}, wholesale {item.line.wholesale}, {item.line.samples.Length} pages, from {Distributors.Of(item.line)})");
                }
                catch (Exception ex)
                {
                    Log.LogError(folder + " was not loaded: " + ex.Message);   // one bad item never stops the others
                }
            }
            Log.LogInfo($"{items.Count + decorations.Count + others} item(s) read in {clock.ElapsedMilliseconds} ms");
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

        public static Item Load(string dir, Dictionary<string, object> json, GameConfig cfg)
        {
            string folder = Path.GetFileName(dir);
            // To the game a keychain is goods with its own model.
            string asked = (json.S("format") ?? "").Trim().ToLowerInvariant();
            bool keychain = asked == Charm.Id || asked == "goods" && (json.S("model_from") ?? "").StartsWith("goods_key");   // the second is how they were made before version 1.2
            if (keychain) json["format"] = "goods";
            if (!ProductFormats.TryParse(json.S("format"), out ProductFormat format))
                throw new Exception("unknown or missing \"format\". Use doujin, manga, magazine, dvd, game, goods, keychain, tapestry, dakimakura, figure, figure_loose, or for decorations poster_framed, poster, poster_hanging, cutout, floor_sticker or prop, for capsule toys gacha, for cards card_set");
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

            Texture2D cover = Art.Load(coverPath);
            if (keychain)
            {
                Keychain.Make(data, line, cover, cfg);
                if (FindImage(dir, "skin") is string own) data.skin = Art.Finish(Art.Load(own), line.id + "_skin");
                return new Item { folder = folder, line = line, data = data };
            }
            cover = Art.OnWhite(cover);
            string skinPath = FindImage(dir, "skin");
            if (skinPath != null)
            {
                data.skin = Art.Finish(Art.Load(skinPath), line.id + "_skin");
            }
            else
            {
                Product prefab = data.prefab != null ? data.prefab.GetComponent<Product>() : null;
                if (prefab == null) prefab = cfg.ProductPrefab(line.format);
                if (prefab != null) data.skin = Art.BuildSkin(prefab, line, cover, FindImage(dir, "back"), FindImage(dir, "spine"));
            }
            data.cover = Art.Finish(cover, line.id);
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
