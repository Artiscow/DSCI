using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems.Maker
{
    using ItemMaker;
    using static Kit;

    /// Packing items for other people, and adding theirs.
    internal partial class MakerScreen
    {
        private void OpenExport() => LeaveItem(() => { if (panel == null && !busy) Lay(new ExportPanel(this)); });
        private void OpenImport() => LeaveItem(() => { if (panel == null && !busy) Lay(new ImportPanel(this)); });

        /// The game takes the new items in at once.
        private void Taken(List<string> dirs)
        {
            foreach (string d in dirs) Live.Update(d);
            if (Item.Dir != null && Directory.Exists(Item.Dir)) Open(Item.Load(Item.Dir, true)); else if (Item.Dir != null) Open(new Item());
            RefreshList();
        }

        internal abstract class SharePanel : Sheet
        {
            protected readonly MakerScreen screen; protected readonly VisualElement head, list, options; protected readonly Label status; protected readonly Button go, all;
            protected class Line { public bool On, Can; public Action<bool> Show; }
            protected readonly List<Line> lines = new List<Line>(); private readonly List<Texture2D> textures = new List<Texture2D>(); private bool closed; protected bool working;

            protected SharePanel(MakerScreen screen, string title, string text)
            {
                this.screen = screen; this.Back(Page).Round(10).Pad(18, 28);
                Add(head = Col().Put(Text(title, 24, true), Hint(text).Gap(6))); head.style.flexShrink = 0;
                ScrollView s = Scroll(); s.style.flexBasis = 0; list = s.contentContainer; Add(s.Gap(12, 0, 12));
                Add(options = Col()); options.style.flexShrink = 0;
                Add(status = Text("", 16, true).Gap(8)); status.style.flexShrink = 0; status.Show(false);
                go = Primary("", () => { if (!working) Go(); }).Gap(0, 0, 0, 8); all = Link("Select all", () => { bool on = lines.Any(l => l.Can && !l.On); foreach (Line l in lines) if (l.Can) { l.On = on; l.Show(on); } Count(); });
                VisualElement row = Row().Gap(12).Put(all, Kit.Fill(), Small("Close", Close).Pad(12, 18), go); row.style.flexShrink = 0; Add(row);
            }
            protected abstract void Go();
            protected abstract void Count();
            protected void Say(string s, bool good) { status.text = s ?? ""; status.style.color = good ? Good : Bad; status.Show(!string.IsNullOrEmpty(s)); }
            /// Shows what is going on first: large packs take a moment.
            protected void Work(string what, Action act) { working = true; Say(what, true); schedule.Execute(() => { try { act(); } catch (Exception e) { Say(e.Message, false); } finally { working = false; } }).StartingIn(60); }
            protected void Empty() { lines.Clear(); list.Clear(); foreach (Texture2D t in textures) UnityEngine.Object.Destroy(t); textures.Clear(); }
            public override void Close() { if (closed || working) return; closed = true; Empty(); Gone(); RemoveFromHierarchy(); }
            protected virtual void Gone() { }

            protected void Add(string picture, string name, string about, string note, bool bad, bool on, bool can)
            {
                var line = new Line { On = on && can, Can = can }; lines.Add(line);
                Button tick = Check("", v => { line.On = v; Count(); }, out line.Show); line.Show(line.On); tick.SetEnabled(can); tick.style.alignSelf = Align.Center;
                VisualElement pic = Col().Size(38, 50).Round(4).Back(Panel).Gap(0, 12, 0, 4); pic.style.flexShrink = 0; Texture2D t = screen.Thumb(picture); if (t != null) { screen.thumbs.Remove(t); textures.Add(t); pic.Picture(t); }
                VisualElement text = Col().Put(Text(name, 17, true, null, false), about.Length > 0 ? Text(about, 15, false, Soft, false) : null, string.IsNullOrEmpty(note) ? null : Text(note, 15, false, bad ? Bad : Soft)); text.style.flexShrink = 1; text.style.flexGrow = 1; text.style.minWidth = 0;
                VisualElement row = Row().Gap(0, 0, 10).Put(tick, pic, text); row.style.flexShrink = 0; list.Add(row);
            }
        }

        internal class ExportPanel : SharePanel
        {
            private readonly List<Item> items; private bool editable;
            public ExportPanel(MakerScreen screen) : base(screen, "Export items", "Packs items into one zip file that you can upload or send. Others press Import and choose the file.")
            {
                items = ItemFolders.All().Select(d => Item.Load(d, false)).ToList();
                foreach (Item i in items)
                {
                    string under = ItemFolders.Under(i.Dir);
                    Add(Item.Find(i.Dir, "cover") ?? Item.Find(i.Dir, "pack") ?? Item.Find(i.Dir, "header"), i.Name, i.Problem != null ? "" : i.Format.Name + (under.Length > 0 ? ", in " + under : ""), i.Problem != null ? "Needs fixing first" : null, true, i.Dir == screen.Item.Dir, i.Problem == null);
                }
                if (items.Count == 0) list.Add(Hint("There are no items yet. Make one first."));
                options.Add(Check("Include text that can still be edited, and uncropped pictures", v => editable = v, out _));
                Count();
            }
            private List<Item> Picked => items.Where((x, n) => lines[n].On).ToList();
            protected override void Count() { int n = Picked.Count; go.Rename(n == 1 ? "Export 1 item" : "Export " + n + " items"); go.SetEnabled(n > 0); all.Rename(lines.Any(l => l.Can && !l.On) ? "Select all" : "Select none"); all.SetEnabled(lines.Any(l => l.Can)); Say(null, true); }
            protected override void Go()
            {
                List<Item> some = Picked; Dialogs.Save("Save the pack", "Zip file|*.zip", Export.FileName(some), to => Write(some, to));
            }
            private void Write(List<Item> some, string to)
            {
                if (!to.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) to += ".zip";
                Work("Packing\u2026", () => { try { Export.Write(some, to, editable); Say("Saved as " + Path.GetFileName(to) + " (" + Math.Max(.1, new FileInfo(to).Length / 1e6).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB).", true); } catch (Exception e) { Say("The items could not be exported. " + e.Message, false); } });
            }
        }

        internal class ImportPanel : SharePanel
        {
            private Import found; private Known known = Known.Skip; private readonly VisualElement same;
            public ImportPanel(MakerScreen screen) : base(screen, "Import items", "Choose a zip file with items, or a folder. A folder is searched with everything in it. Items made with other programs are read as well as possible.")
            {
                head.Add(Row().Gap(12).Put(Small("Choose a zip file", () => { if (working) return; Dialogs.Choose("Choose a zip file with items", "Zip file|*.zip", false, f => Read(f[0])); }), Small("Choose a folder", () => { if (working) return; Dialogs.Folder("Choose a folder with items", Read); }).Gap(0, 0, 0, 8)));
                VisualElement choices = Row(true); options.Add(same = Col().Put(Caption("Items you already have"), choices)); same.Show(false);
                foreach (var o in new[] { (Known.Skip, "Leave mine as they are"), (Known.Replace, "Replace mine"), (Known.Both, "Keep both") }) { Known k = o.Item1; choices.Add(new Choice(o.Item2, () => { known = k; Mark(choices, c => (Known)c.Tag == k); Count(); }) { Tag = k, On = k == known }); }
                same.Add(Hint("Replaced items go to the Recycle Bin. With \u201CKeep both\u201D the new ones get their own ID."));
                Count();
            }
            internal void Read(string path) => Work("Looking for items\u2026", () =>
            {
                Import next = Import.Read(path); found?.Dispose(); found = next; Empty();
                foreach (Import.Found f in found.Items) Add(f.Picture, f.Title, f.Type + (f.Under.Length > 0 ? (f.Type.Length > 0 ? ", in " : "In ") + f.Under : ""), f.Problem ?? (f.Same ? "You already have this one." : f.Have != null ? "You have another version of it. " + f.Note : f.Note), !f.Can, f.Take, f.Can && !f.Same);
                same.Show(found.Items.Any(f => f.Can && f.Have != null && !f.Same));
                Count();
                if (found.Items.Count == 0) Say("There are no items in \u201C" + found.Name + "\u201D.", false); else if (found.Cut) Say("This folder is very large, so only a part of it was searched. Choose a folder closer to the items.", false);
            });
            private int Ready() { if (found == null) return 0; for (int i = 0; i < lines.Count; i++) found.Items[i].Take = lines[i].On; return found.Items.Count(f => f.Take && f.Can && !(f.Have != null && known == Known.Skip)); }
            protected override void Count() { int n = Ready(); go.Rename(n == 1 ? "Add 1 item" : "Add " + n + " items"); go.SetEnabled(n > 0); all.Rename(lines.Any(l => l.Can && !l.On) ? "Select all" : "Select none"); all.visible = lines.Any(l => l.Can); Say(null, true); }
            protected override void Go()
            {
                if (Ready() == 0) return;
                Work("Adding\u2026", () =>
                {
                    List<string> now = found.Add(known, out List<string> wrong); Empty(); found.Dispose(); found = null; same.Show(false);
                    screen.Taken(now); Count();
                    Say((now.Count == 1 ? "1 item was added. It is" : now.Count + " items were added. They are") + " in the store now, under Custom." + (wrong.Count > 0 ? " Not added: " + string.Join(" ", wrong) : ""), wrong.Count == 0);
                });
            }
            protected override void Gone() => found?.Dispose();
        }
    }
}
