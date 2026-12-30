using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Hshop;
using Hshop.Game;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CustomItems
{
    /// The pictures of a product: the print on its model, and the cover for the shop's pages.
    /// What is kept from an earlier start is there at once. While the game loads the rest can wait: it is then made one item a frame,
    /// and a page that shows the cover before that gets it right away.
    internal class Paint
    {
        private readonly Item item;
        private readonly string dir, cover, back, spine, skin;
        private readonly Product prefab;
        private readonly bool header;   // goods with a card on top, which shows the cover too
        private readonly Kept kept;
        private bool printed;

        /// Prefab: the model that is printed on. Skin: a print that was made by hand, instead of one from the cover.
        public Paint(Item item, string dir, string cover, string skin, Product prefab, bool header)
        {
            (this.item, this.dir, this.cover, this.skin, this.prefab, this.header) = (item, dir, cover, skin, prefab, header);
            back = Item.FindImage(dir, "back"); spine = Item.FindImage(dir, "spine");
            CatalogueItem line = item.line;
            kept = new Kept(line.id, new[] { cover, back, spine, skin }, ProductFormats.Id(line.format), prefab != null ? prefab.name : null, line.titleEn, line.circle);
        }

        /// Takes what is kept. True when nothing is left to do.
        public bool Start()
        {
            if (!kept.Read()) return false;
            item.data.skin = kept.Take(item.line.id + "_skin"); printed = !kept.Skipped(item.line.id + "_skin");
            if (kept.Take(item.line.id) is Texture2D t) Show(t);
            return printed && item.data.cover != null;
        }

        /// Makes what is missing.
        public void Finish()
        {
            if (!printed)
            {
                Texture2D pic = Art.OnWhite(Art.Load(cover));
                if (skin != null) item.data.skin = Art.Finish(Art.Load(skin), item.line.id + "_skin", kept);
                else if (prefab != null) item.data.skin = Art.BuildSkin(prefab, item.line, pic, back, spine, header ? ItemMaker.Pic.Load(cover) : null, kept);
                printed = true;
                Art.Finish(pic, item.line.id, kept); if (item.data.cover == null) Show(pic); else Object.Destroy(pic);
                kept.Write();
            }
            else if (item.data.cover == null) Show(Cover());
        }

        private Texture2D Cover() => Art.Finish(Art.OnWhite(Art.Load(cover)), item.line.id);
        private void Show(Texture2D t)
        {
            foreach (ProductData d in new[] { item.data, item.pillow }) if (d != null) { d.cover = t; d.lazyCover = null; }
        }

        // ---- what waits

        private static readonly List<Paint> waiting = new List<Paint>();

        /// The rest is made while the game goes on.
        public void Later()
        {
            waiting.Add(this);
            foreach (ProductData d in new[] { item.data, item.pillow }) if (d != null) d.lazyCover = Now;
        }
        private Texture2D Now()
        {
            if (item.data.cover == null)
                try { Show(Cover()); }
                catch (Exception) { foreach (ProductData d in new[] { item.data, item.pillow }) if (d != null) d.lazyCover = null; }   // Rest says what is wrong with it
            return item.data.cover;
        }

        /// Starts on everything that waits. Gives how many items that are.
        public static int Rest()
        {
            int count = waiting.Count; if (count > 0) Plugin.Run(Resting());   // takes them out of the list at once
            return count;
        }
        private static IEnumerator Resting()
        {
            // The ones that are still blank on the shelves come first.
            var all = new Queue<Paint>(waiting.OrderBy(p => p.printed)); waiting.Clear();
            Stopwatch clock = Stopwatch.StartNew(); int count = all.Count;
            while (all.Count > 0)
            {
                yield return null;
                float began = Time.realtimeSinceStartup;
                do all.Dequeue().End(); while (all.Count > 0 && Time.realtimeSinceStartup - began < .008f);
            }
            Plugin.Log.LogInfo($"The pictures of {count} item(s) were finished {clock.ElapsedMilliseconds} ms after loading");
        }

        private void End()
        {
            if (!Live.Holds(item) || !Directory.Exists(dir)) return;   // it was changed since, and has new pictures already, or it is gone
            bool blank = !printed || item.data.skin == null;
            try { Finish(); if (blank) Live.Repaint(item); }
            catch (Exception ex)
            {
                Plugin.Log.LogError(item.folder + " was not loaded: " + ex.Message);
                Live.Withdraw(dir); Live.Seen(dir);
            }
        }
    }
}
