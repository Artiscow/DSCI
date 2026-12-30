using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems.Maker
{
    using ItemMaker;
    using static Kit;

    /// Packing items for other people, and adding theirs.
    internal partial class MakerScreen
    {
        private void OpenExport()
        {
            List<string> picked = selecting && selectedDirs.Count > 0 ? selectedDirs.ToList() : null; string was = Item.Dir;
            LeaveItem(() => { if (picked != null) RemapCurrent(picked, was); if (panel == null && !busy) Lay(new ExportPanel(this, picked)); });
        }
        private void OpenImport() => LeaveItem(() => { if (panel == null && !busy) Lay(new ImportPanel(this)); });

        /// After the game has taken in new items.
        private void Taken()
        {
            if (Item.Dir != null && Directory.Exists(Item.Dir)) Bring(Item.Dir, Item.Name); else if (Item.Dir != null) Open(new Item());
            RefreshList();
        }

        internal abstract class SharePanel : Sheet
        {
            protected readonly MakerScreen screen; protected readonly VisualElement head, main, list, options, buttons; protected readonly ScrollView scroll; protected readonly Label status; protected readonly Button go, all, close;
            protected class Line { public bool On, Can; public Action<bool> Show; }
            protected readonly List<Line> lines = new List<Line>(); private readonly Dictionary<string, Texture2D> small = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase); private readonly Queue<(VisualElement, string, bool)> waiting = new Queue<(VisualElement, string, bool)>(); private bool closed; protected bool working;

            protected SharePanel(MakerScreen screen, string title, string text)
            {
                this.screen = screen; this.Back(Page).Round(10).Pad(18, 28);
                Add(head = Col().Put(Text(title, 24, true), Hint(text).Gap(6))); head.style.flexShrink = 0;
                // the list has the room between the head and the buttons, and a panel can put a column beside it
                main = Row().Gap(12, 0, 12); main.style.alignItems = Align.Stretch; main.style.flexGrow = 1; main.style.flexShrink = 1; main.style.flexBasis = 0; main.style.minHeight = 0; Add(main);
                scroll = Scroll(); scroll.style.flexBasis = 0; scroll.Add(list = Col()); list.style.flexShrink = 0; main.Add(scroll);
                Add(options = Col()); options.style.flexShrink = 0;
                Add(status = Text("", 16, true).Gap(8)); status.style.flexShrink = 0; status.Show(false);
                go = Primary("", () => { if (!working) Go(); }).Gap(0, 0, 0, 8); all = Link("Select all", () => { bool on = lines.Any(l => l.Can && !l.On); foreach (Line l in lines) if (l.Can) { l.On = on; l.Show(on); } Count(); });
                close = Small("Close", Close).Pad(12, 18); buttons = Row().Gap(12).Put(all, Kit.Fill(), close, go); buttons.style.flexShrink = 0; Add(buttons);
                schedule.Execute(NextSmall).Every(15);
            }
            protected abstract void Go();
            protected abstract void Count();
            protected void Say(string s, bool good) { status.text = s ?? ""; status.style.color = good ? Good : Bad; status.Show(!string.IsNullOrEmpty(s)); }
            /// Shows what is going on first: large packs take a moment.
            protected void Work(string what, Action act) { working = true; Say(what, true); schedule.Execute(() => { try { act(); } catch (Exception e) { Say(e.Message, false); } finally { working = false; } }).StartingIn(60); }
            /// The same for work that takes longer.
            protected void Work(string what, IEnumerator steps) { working = true; Say(what, true); Plugin.Run(Through(steps, wrong => Say(wrong, false), () => working = false)); }
            /// Stays open when the player leaves the app.
            internal virtual bool Stays => working;
            protected void Empty() { lines.Clear(); list.Clear(); waiting.Clear(); foreach (Texture2D t in small.Values) UnityEngine.Object.Destroy(t); small.Clear(); }
            public override void Close() { if (closed || working) return; closed = true; Gone(); Empty(); RemoveFromHierarchy(); }
            protected virtual void Gone() { }

            /// A small picture, as soon as it is its turn: reading hundreds of them at once would stop the game.
            protected void ShowSmall(VisualElement on, string file, bool whole) { if (file == null) return; if (small.TryGetValue(file, out Texture2D t)) on.Picture(t, whole); else waiting.Enqueue((on, file, whole)); }
            private void NextSmall()
            {
                float began = Time.realtimeSinceStartup;
                while (waiting.Count > 0 && Time.realtimeSinceStartup - began < .012f)
                {
                    var (on, file, whole) = waiting.Dequeue(); if (on.panel == null) continue;
                    if (!small.TryGetValue(file, out Texture2D t)) small[file] = t = Faces.Read(file, 160);
                    on.Picture(t, whole);
                }
            }

            protected void Add(string picture, string name, string about, string note, bool bad, bool on, bool can)
            {
                var line = new Line { On = on && can, Can = can }; lines.Add(line);
                Button tick = Check("", v => { line.On = v; Count(); }, out line.Show); line.Show(line.On); tick.SetEnabled(can); tick.style.alignSelf = Align.Center;
                VisualElement pic = Col().Size(38, 50).Round(4).Back(Panel).Gap(0, 12, 0, 4); pic.style.flexShrink = 0; ShowSmall(pic, picture, false);
                VisualElement text = Col().Put(Text(name, 17, true, null, false), about.Length > 0 ? Text(about, 15, false, Soft, false) : null, string.IsNullOrEmpty(note) ? null : Text(note, 15, false, bad ? Bad : Soft)); text.style.flexShrink = 1; text.style.flexGrow = 1; text.style.minWidth = 0;
                VisualElement row = Row().Gap(0, 0, 10).Put(tick, pic, text); row.style.flexShrink = 0; list.Add(row);
            }
        }

        /// Makes a folder, or changes one: its name, and what lies in it.
        internal class FolderPanel : SharePanel
        {
            private readonly List<Item> items; private readonly string old; private readonly Box title;
            public FolderPanel(MakerScreen screen, string folder) : base(screen, folder == null ? "New folder" : "Change folder", "Tick the items that belong in it. Folders only sort your list, the store stays the same.")
            {
                old = folder; items = ItemFolders.All().Select(d => Item.Load(d, false)).OrderBy(i => folder != null && ItemFolders.Under(i.Dir) == folder ? 0 : 1).ToList();
                head.Add(Caption("Name").Gap(14)); head.Add(title = new Box("", 100, v => Count())); title.Value = folder ?? ""; title.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return && go.enabledSelf) { e.StopPropagation(); if (!working) Go(); } }, TrickleDown.TrickleDown);
                head.Add(Hint("For a folder inside a folder, write both: Series/Volumes. A name that starts with _ switches everything in it off.").Gap(6));
                foreach (Item i in items) { string under = ItemFolders.Under(i.Dir); Add(Item.Find(i.Dir, "cover") ?? Item.Find(i.Dir, "pack") ?? Item.Find(i.Dir, "header"), i.Name, i.Format.Name + (under.Length > 0 && under != folder ? ", in " + under : ""), null, false, folder != null && under == folder, true); }
                if (items.Count == 0) list.Add(Hint("There are no items yet."));
                if (folder != null) { Button away = Link("Remove this folder and keep its items", () => { if (!working) End(() => Folders.Remove(old) ? "The folder was removed. Its items are still here." : "The items were taken out. The folder has other files in it, so it is still there."); }); away.style.alignSelf = Align.FlexStart; away.Q<Label>().style.color = Bad; options.Add(away); }
                Count(); if (folder == null) schedule.Execute(() => title.Focus()).StartingIn(80);
            }
            private void End(Func<string> act) { if (screen.busy) return; bool ok = false; working = true; Say("One moment\u2026", true); schedule.Execute(() => { string wrong = screen.Arrange(act); ok = wrong == null; working = false; if (ok) Close(); else Say(wrong, false); }).StartingIn(60); }
            protected override void Count() { if (title == null) return; go.Rename(old == null ? "Create folder" : "Save folder"); go.SetEnabled(Folders.Clean(title.Value).Length > 0); all.Rename(lines.Any(l => !l.On) ? "Select all" : "Select none"); all.SetEnabled(lines.Count > 0); Say(null, true); }
            protected override void Go()
            {
                if (Folders.Wrong(title.Value, old) is string wrong) { Say(wrong, false); return; }
                string now = Folders.Clean(title.Value); List<string> some = items.Where((x, n) => lines[n].On).Select(i => i.Dir).ToList();
                End(() => { Folders.Arrange(old, now, some); return old == null ? "The folder \u201C" + Folds.Name(now) + "\u201D was made." : "The folder was saved."; });
            }
        }

        private void EditFolder(string folder) => LeaveItem(() => { if (panel == null && !busy) Lay(new FolderPanel(this, folder)); });

        /// Moves items and folders around. The open item goes along, and the game looks where everything is now. Gives back what went wrong.
        private string Arrange(Func<string> act)
        {
            string wrong = null, done = null, was = Item.Dir; Folders.Begin(); Folds.Still = true;
            try { done = act(); } catch (Exception e) { wrong = e.Message; }
            try { try { Live.Sync(); } catch (Exception e) { Plugin.Log.LogError(e); } RefreshList(); } finally { Folds.Still = false; }
            if (was == null) { Say(wrong ?? done, wrong == null); return wrong; }
            Item.Dir = Folders.Now(was);
            Bring(Item.Dir, Item.Name, it => { Folds.Still = true; try { Open(it); } finally { Folds.Still = false; } Say(wrong ?? done, wrong == null); });
            return wrong;
        }

        // ---- dragging an item onto a folder, or onto an item in one

        private string heldItem; private bool dragged; private Vector2 heldAt; private VisualElement ghost;
        private void CanDrag(Button b, string dir, string name)
        {
            b.RegisterCallback<PointerDownEvent>(e => { dragged = false; heldItem = e.button == 0 && !busy ? dir : null; heldAt = e.position; }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (heldItem != dir) return; Vector2 p = e.position; if (!dragged && (p - heldAt).magnitude < 8) return;
                if (!dragged) { dragged = true; ghost = Text(name, 15, true, White, false).Back(Berry).Round(8).Pad(6, 12); ghost.pickingMode = PickingMode.Ignore; ghost.style.position = Position.Absolute; ghost.style.maxWidth = 240; Root.Add(ghost); over = p; ghost.schedule.Execute(AtEdge).Every(25); }
                Vector2 l = Root.WorldToLocal(p); ghost.style.left = l.x + 14; ghost.style.top = l.y + 10; over = p; MarkFolder(Under(p));
            }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(e => { string to = dragged && heldItem == dir ? Under(e.position) : null; Drop(); Root.schedule.Execute(() => dragged = false); if (to != null) PutInto(dir, to); }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCaptureOutEvent>(_ => Drop()); b.RegisterCallback<DetachFromPanelEvent>(_ => { if (heldItem == dir) Drop(); });
        }
        private Vector2 over;
        /// A long list goes on by itself while an item is held at its top or bottom.
        private void AtEdge()
        {
            ScrollView s = list.GetFirstAncestorOfType<ScrollView>(); Rect r = s.worldBound; if (ghost == null || over.x < r.xMin || over.x > r.xMax) return;
            float by = over.y < r.yMin + 30 ? -10 : over.y > r.yMax - 30 ? 10 : 0; if (by == 0) return;
            s.scrollOffset = new Vector2(0, Mathf.Clamp(s.scrollOffset.y + by, 0, Mathf.Max(0, list.layout.height - s.contentViewport.layout.height))); MarkFolder(Under(over));
        }
        private void Drop() { heldItem = null; ghost?.RemoveFromHierarchy(); ghost = null; MarkFolder(null); }
        private void MarkFolder(string folder) { foreach (var h in heads) h.Value.Item1.parent.parent.Back(h.Key == folder ? White : None); }
        /// The folder at a place on the screen: "" outside of all folders, null beside the list.
        private string Under(Vector2 p)
        {
            if (!list.GetFirstAncestorOfType<ScrollView>().worldBound.Contains(p)) return null;
            foreach (var h in heads) { VisualElement line = h.Value.Item1.parent.parent; if (line.Shown() && line.worldBound.Contains(p)) return h.Key; }
            foreach (var r in rows) if (r.Item1.Shown() && r.Item1.worldBound.Contains(p)) return r.Item2;
            return "";
        }
        internal void PutInto(string dir, string folder)
        {
            if (ItemFolders.Under(dir).Equals(folder, StringComparison.OrdinalIgnoreCase)) return;
            bool open = dir == Item.Dir;   // saving it first can give its folder another name
            LeaveItem(() => Root.schedule.Execute(() => { if (open) dir = Item.Dir; Arrange(() => { Folders.Put(dir, folder); return folder.Length == 0 ? "The item is not in a folder any more." : "The item is in \u201C" + Folds.Name(folder) + "\u201D now."; }); }));
        }

        internal class ExportPanel : SharePanel
        {
            private readonly List<Item> items; private bool editable, webp; private readonly Label moving = Hint(Export.MovingNote); private readonly Dictionary<Item, bool> moves = new Dictionary<Item, bool>();
            public ExportPanel(MakerScreen screen, List<string> picked = null) : base(screen, "Export items", "Packs items into one zip file that you can upload or send. Others press Import and choose the file.")
            {
                items = ItemFolders.All().Select(d => Item.Load(d, false)).ToList();
                foreach (Item i in items)
                {
                    string under = ItemFolders.Under(i.Dir);
                    Add(Item.Find(i.Dir, "cover") ?? Item.Find(i.Dir, "pack") ?? Item.Find(i.Dir, "header"), i.Name, i.Problem != null ? "" : i.Format.Name + (under.Length > 0 ? ", in " + under : ""), i.Problem != null ? "Needs fixing first" : null, true, picked == null ? i.Dir == screen.Item.Dir : picked.Contains(i.Dir), i.Problem == null);
                }
                if (items.Count == 0) list.Add(Hint("There are no items yet. Make one first."));
                options.Add(Check("Include text that can still be edited, and uncropped pictures", v => editable = v, out _));
                options.Add(Check(Export.KeepWebP, v => webp = v, out _).Gap(6)); options.Add(moving.Gap(6));
                Count();
            }
            private List<Item> Picked => items.Where((x, n) => lines[n].On).ToList();
            private bool Moves(Item i) => moves.TryGetValue(i, out bool m) ? m : moves[i] = Export.HasMoving(i);
            protected override void Count() { int n = Picked.Count; moving.Show(Picked.Any(Moves)); go.Rename(n == 1 ? "Export 1 item" : "Export " + n + " items"); go.SetEnabled(n > 0); all.Rename(lines.Any(l => l.Can && !l.On) ? "Select all" : "Select none"); all.SetEnabled(lines.Any(l => l.Can)); Say(null, true); }
            protected override void Go()
            {
                List<Item> some = Picked; Dialogs.Save("Save the pack", "Zip file|*.zip", Export.FileName(some), to => Write(some, to));
            }
            private void Write(List<Item> some, string to)
            {
                if (!to.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) to += ".zip";
                Work("Packing\u2026", Packing(some, to));
            }
            private IEnumerator Packing(List<Item> some, string to)
            {
                // pictures are turned into PNG beside the game
                var locked = new VisualElement[] { scroll, options, all }; foreach (VisualElement e in locked) e.SetEnabled(false);
                bool edit = editable, keep = webp; string now = null, shown = null; Task work = Task.Run(() => Export.Write(some, to, edit, keep, s => Volatile.Write(ref now, s)));
                while (!work.IsCompleted) { string s = Volatile.Read(ref now); if (s != shown) Say(shown = s, true); yield return null; }
                foreach (VisualElement e in locked) e.SetEnabled(true);
                try { work.GetAwaiter().GetResult(); Say("Saved as " + Path.GetFileName(to) + " (" + Math.Max(.1, new FileInfo(to).Length / 1e6).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB).", true); }
                catch (Exception e) { Say("The items could not be exported. " + e.Message, false); }
            }
        }
    }
}
