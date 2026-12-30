using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hshop.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems.Maker
{
    using ItemMaker;
    using Item = ItemMaker.Item;
    using static Kit;

    /// Adding items from a zip file or a folder. Loose pictures become an item each, or one item together.
    internal partial class MakerScreen
    {
        // ---- the page of an item, lent to the import while it puts one together

        private ImportPanel hosted; private Item before; private VisualElement chooseRow; private Label chooseHint; private Button chooseFile;
        /// Something lies over the page of the item.
        private bool Covered => panel != null && panel != hosted;

        private void Host(ImportPanel p, VisualElement into, Item it)
        {
            if (hosted == null) before = Item;
            hosted = p; into.Add(scroll); into.Add(aside); p.HeadIn(scroll); Frame(); Open(it); Dirty = true; Heading();
        }
        private void Unhost()
        {
            if (hosted == null) return;
            hosted.HeadIn(null); hosted = null; VisualElement body = Q("body"); body.Insert(1, scroll); body.Insert(2, aside); Frame(); Item was = before; before = null; Open(was);
        }
        /// Only the types that hold many pictures can be made from many pictures, and the import has its own button for saving.
        private void Frame()
        {
            bool on = hosted != null; decorHead.Show(!on); decor.Show(!on); save.Show(!on);
            foreach (VisualElement row in new[] { types, sets }) foreach (Choice c in row.Children()) { var f = (Format)c.Tag; c.Show(!on || ImportPanel.Holds(f)); c.style.opacity = on && hosted.Fits(f) != null ? .45f : 1; }
        }

        private void ShowBack(Button b) { int n = hosted?.Left ?? 0; b.Show(n > 0); b.Rename(n == 1 ? "Put back 1 picture you left out" : "Put back " + n + " pictures you left out"); }
        private void ShowChoosing()
        {
            string at = hosted?.Filling; cover.Waits = at == "cover"; back.Waits = at == "back"; spine.Waits = at == "spine"; chooseRow.Show(hosted != null && !Item.Format.IsSet); chooseFile.Show(at != null);
            chooseHint.text = at == null ? "Click a picture above to choose another one of your pictures for it." : "Now click the picture below that becomes the " + (at == "cover" ? cover : at == "back" ? back : spine).Name.ToLower() + "."; chooseHint.style.color = at == null ? Soft : BerryDark;
        }

        internal class ImportPanel : SharePanel
        {
            private static readonly string[] Holders = { "manga", "doujin", "magazine", "dvd", "game", Sets.Cards, Sets.Gacha };
            internal static bool Holds(Format f) => Holders.Contains(f.Id);

            private Import found; private Known known = Known.Skip; private readonly VisualElement same, choices, modes, modeRow, waits; private readonly Button back; private bool closing;
            private List<string> loose = new List<string>();

            // the one item
            private bool one, wanted; private Format format = Format.Get("manga"); private Item draft; private Half other; private string askedFor;   // wanted: the choice that was made, it stays for the next file
            private readonly List<Pic> pics = new List<Pic>(); private readonly Dictionary<Pic, int> at = new Dictionary<Pic, int>(); private readonly List<string> files = new List<string>();   // what was read, its place, and its file
            internal string Filling { get; private set; }   // the place that the next picture goes into

            /// Books and series use the pictures in different ways. The way that is not shown waits here.
            private class Half
            {
                public Pic Cover, Back, Spine; public List<Pic> Pages = new List<Pic>(); public List<Entry> Entries = new List<Entry>();
                public Half Swap(Item it)
                {
                    var was = new Half { Cover = it.Cover, Back = it.Back, Spine = it.Spine, Pages = it.Pages, Entries = it.Entries };
                    it.Cover = Cover; it.Back = Back; it.Spine = Spine; it.Pages = Pages; it.Entries = Entries; it.PagesChanged = Pages.Count > 0; it.Next = Entries.Count + 1; return was;
                }
            }

            public ImportPanel(MakerScreen screen) : base(screen, "Import items", "Choose a zip file with items, or a folder. A folder is searched with everything in it. Items made with other programs are read as well as possible.")
            {
                head.Add(Row().Gap(12).Put(Small("Choose a zip file", () => { if (!Busy) Dialogs.Choose("Choose a zip file with items", Import.Filter, false, f => Read(f[0])); }), Small("Choose a folder", () => { if (!Busy) Dialogs.Folder("Choose a folder with items", Read); }).Gap(0, 0, 0, 8)));
                modes = Row(); foreach (var m in new[] { (false, "Separate items"), (true, "One item") }) { bool all = m.Item1; modes.Add(new Choice(m.Item2, () => Mode(all)) { Tag = all, On = all == one }); }
                head.Add(modeRow = Row().Gap(14).Put(Caption("These pictures become").Gap(0, 12, 8), modes)); modeRow.Show(false);

                choices = Row(true); options.Add(same = Col().Put(Caption("Items you already have"), choices)); same.Show(false);
                foreach (var o in new[] { (Known.Skip, "Leave mine as they are"), (Known.Replace, "Replace mine"), (Known.Both, "Keep both") }) { Known k = o.Item1; choices.Add(new Choice(o.Item2, () => { SetKnown(k); Count(); }) { Tag = k, On = k == known }); }
                same.Add(Hint("Replaced items go to the Recycle Bin. With \u201CKeep both\u201D the new ones get their own ID."));

                back = Tap(Close, new HsIcon("chevron-left"), Text("Back", 15, true, null, false)).Border(1.5f, Kit.Line).Pad(12, 18).Hover(White, Pink); VisualElement arrow = back[0]; arrow.style.width = arrow.style.height = 15; arrow.style.marginRight = 6; arrow.style.color = Berry;
                back.Show(false); buttons.Insert(2, back);
                VisualElement turns = Spinner(); waits = Col().Back(Page).Put(turns); waits.style.alignItems = Align.Center; waits.style.justifyContent = Justify.Center; waits.style.position = Position.Absolute;
                waits.style.left = waits.style.top = waits.style.right = waits.style.bottom = 0; waits.Show(false); main.Add(waits); schedule.Execute(() => { if (waits.Shown()) turns.style.rotate = new Rotate(new Angle(Time.unscaledTime * 360 % 360)); }).Every(15);
                Count();
            }

            /// The head scrolls with the page of the item, so that the preview beside it begins at the top. Null puts it back above the list.
            internal void HeadIn(ScrollView form)
            {
                if (form != null) { form.Insert(0, head); head.Gap(-4, 0, 18, -22); } else { Insert(0, head); head.Gap(); }   // the page keeps its own distance to the edge
                main.style.marginTop = form != null ? 0 : 12;
            }

            private bool Busy => working || screen.busy;
            private void SetKnown(Known k) { known = k; Mark(choices, c => (Known)c.Tag == k); }

            // ---- reading

            internal void Read(string path)
            {
                if (Busy) return;
                if (one) screen.Ask("Choose other pictures?", "\u201C" + Title + "\u201D is not in your game yet. What you set up here is lost.", "Continue", () => Work("Looking for items\u2026", Reading(path)), null, null); else Work("Looking for items\u2026", Reading(path));
            }
            private IEnumerator Reading(string path)
            {
                // unpacking and comparing happen beside the game
                string now = null, shown = null; Task<Import> reading = Task.Run(() => Import.Read(path, s => Volatile.Write(ref now, s)));
                while (!reading.IsCompleted) { string s = Volatile.Read(ref now); if (s != shown) Say(shown = s, true); yield return null; }
                Import next = reading.GetAwaiter().GetResult(); Forget(); found = next; loose = found.Loose(); float began = Time.realtimeSinceStartup;
                foreach (Import.Found f in found.Items)
                {
                    if (Time.realtimeSinceStartup - began > .012f) { yield return null; began = Time.realtimeSinceStartup; }
                    Add(f.Picture, f.Title, f.Type + (f.Under.Length > 0 ? (f.Type.Length > 0 ? ", in " : "In ") + f.Under : ""), f.Problem ?? (f.Same ? "You already have this one." : f.Have != null ? "You have another version of it. " + f.Note : f.Note), !f.Can, f.Take, f.Can && !f.Same);
                }
                back.Show(false); close.Show(true); modeRow.Show(loose.Count > 1); ShowMode();
                if (found.Items.Count == 0) Say("There are no items or pictures in \u201C" + found.Name + "\u201D.", false); else if (found.Cut) Say("This folder is very large, so only a part of it was searched. Choose a folder closer to the items.", false);
                if (wanted && loose.Count > 1) for (IEnumerator p = Preparing(); p.MoveNext();) yield return null;
            }

            /// Everything of the last file goes, the kind of item that was chosen stays.
            private void Forget()
            {
                if (one) { one = false; screen.Unhost(); }
                found?.Dispose(); found = null; draft = null; other = null; Empty(); loose.Clear(); pics.Clear(); at.Clear(); files.Clear(); Filling = askedFor = null; same.Show(false); SetKnown(Known.Skip);
            }

            private void Mode(bool together)
            {
                if (Busy || found == null || together == one) return;
                wanted = together; if (together) Work("Reading the pictures\u2026", Preparing()); else { one = false; ShowMode(); }
            }
            private void ShowMode()
            {
                Mark(modes, c => (bool)c.Tag == one); scroll.Show(!one); all.Show(!one); Filling = askedFor = null; SetKnown(Known.Skip);
                if (one) screen.Host(this, main, draft); else screen.Unhost();
                same.Show(!one && found != null && found.Items.Any(f => f.Can && f.Have != null && !f.Same)); Count();
            }

            /// Makes the item of all the pictures, once, and shows its page.
            private IEnumerator Preparing()
            {
                var left = new List<string>();
                if (draft == null)
                {
                    pics.Clear(); at.Clear(); files.Clear(); List<string> all = loose.ToList(); Pic[] read = null, sides = null; int now = 0, shown = 0; float began = Time.realtimeSinceStartup; int first = format.Id == Sets.Cards ? 1 : format.IsSet ? 8 : 0;
                    // reading happens beside the game, and so does unpacking what is shown first
                    Task work = Task.Run(() => { read = Import.Pictures(all, n => Volatile.Write(ref now, n)); sides = Import.Sides(all, read); Import.Unpack(read.Where(p => p != null).Take(first).ToList()); });
                    while (!work.IsCompleted)
                    {
                        if (Time.realtimeSinceStartup - began > .12f && !waits.Shown()) { waits.BringToFront(); waits.Show(true); }
                        int n = Volatile.Read(ref now); if (n > shown) Say("Reading picture " + (shown = n) + " of " + all.Count + "\u2026", true); yield return null;
                    }
                    waits.Show(false); work.GetAwaiter().GetResult();
                    for (int i = 0; i < all.Count; i++) if (read[i] == null) left.Add(Path.GetFileName(all[i])); else { at[read[i]] = pics.Count; pics.Add(read[i]); files.Add(all[i]); }
                    if (sides[0] == null) { Say("None of the pictures can be read. Save them as PNG or JPG and try again.", false); yield break; }
                    var book = new Half { Cover = sides[0], Back = sides[1], Spine = sides[2], Pages = pics.ToList() }; var set = new Half { Entries = pics.Select((p, n) => New(p, n + 1)).ToList() };
                    if (Fits(format) != null) format = Format.Get("manga");
                    string name = found.Name.Trim(); draft = new Item { Format = format, Title = name.Length > 120 ? name.Substring(0, 120) : name }; (format.IsSet ? set : book).Swap(draft); other = format.IsSet ? book : set;
                }
                one = true; ShowMode();
                if (left.Count > 0) Say("These could not be read and were left out: " + string.Join(", ", left), false);
            }
            private Entry New(Pic p, int no) => new Entry { No = no, Art = p, Own = p, Name = Nice(Path.GetFileNameWithoutExtension(files[at[p]])) };

            // ---- the one item

            private string Title => draft != null && draft.Title.Length > 0 ? draft.Title : found?.Name ?? "";
            internal string Fits(Format f) => f.Id == Sets.Cards && pics.Count < Sets.MinCards ? "A card set needs at least " + Sets.MinCards + " pictures." : f.IsSet && pics.Count > Sets.MaxCards ? "A set can have up to " + Sets.MaxCards + " pictures." : null;
            /// Another type was clicked. False when the pictures do not fit it.
            internal bool Switch(Format f)
            {
                if (Busy) return false; if (Fits(f) is string no) { Say(no, false); return false; }
                List<Pic> first = f.IsSet ? ShownFirst(f, draft.Format.IsSet ? draft.Entries : other.Entries).Where(p => !p.Seen).ToList() : new List<Pic>();
                if (first.Count > 0) { Work("Preparing the pictures\u2026", Unpacking(f, first)); return false; }
                Filling = null; if (f.IsSet != draft.Format.IsSet) other = other.Swap(draft); format = f; return true;
            }
            /// Unpacks what a set shows first, then changes the type.
            private IEnumerator Unpacking(Format f, List<Pic> first)
            {
                Lock(true); Task work = Task.Run(() => Import.Unpack(first)); while (!work.IsCompleted) yield return null;
                Lock(false); work.GetAwaiter().GetResult(); working = false; screen.Pick(f);
            }
            /// Something about the item changed.
            internal void Changed() { if (askedFor != null && askedFor != Import.IdFor(draft)) { askedFor = null; same.Show(false); } Count(); }

            /// The picture of the import that one was made from, null when it came from somewhere else.
            private Pic Origin(Pic p) => p == null ? null : at.ContainsKey(p) ? p : p.Edit?.Base != null && at.ContainsKey(p.Edit.Base) ? p.Edit.Base : null;
            internal string NameOf(Pic p) => Origin(p) is Pic o ? Path.GetFileName(files[at[o]]) : null;
            private void Side(string role, Pic p) { if (role == "cover") draft.Cover = p; else if (role == "back") draft.Back = p; else draft.Spine = p; }

            /// A place for a picture was clicked: the next page that is clicked goes into it. False when a file has to be chosen.
            internal bool Choose(string role)
            {
                if (draft.Format.IsSet || draft.Pages.Count == 0) return false;
                Filling = Filling == role ? null : role; screen.ShowChoosing(); return true;
            }
            internal void ChooseFile() { Slot s = Filling == "cover" ? screen.cover : Filling == "back" ? screen.back : screen.spine; Filling = null; screen.ShowChoosing(); s.FromFile(); }
            /// Puts the picture of a page into the place that waits for one. The page itself stays.
            internal bool Take(int n)
            {
                if (Filling == null || draft.Format.IsSet) return false;
                if (screen.Pages.Long(n) > 1) { Say("A picture across two pages cannot be used here. Click another one.", false); return true; }
                string role = Filling; Filling = null; Pic p = draft.Pages[n];
                screen.Try("", () => screen.SetPicture(p, x => Side(role, x), role == "cover" ? -24 : role == "back" ? 156 : draft.Format.SpineOnRight ? -68 : 68)); return true;
            }
            /// Back among the pages, to where it was.
            private void Home(Pic p)
            {
                int to = draft.Pages.FindIndex(q => Origin(q) is Pic o && at[o] > at[p]); if (to < 0) to = draft.Pages.Count; if (screen.Pages.Two(to - 1)) to++;
                draft.Pages.Insert(to, p);
            }

            /// The pictures that are no page, card or prize any more.
            private List<Pic> Away()
            {
                var used = new HashSet<Pic>((draft.Format.IsSet ? draft.Entries.Select(e => e.Own) : draft.Pages).Select(Origin).Where(p => p != null));
                return pics.Where(p => !used.Contains(p)).ToList();
            }
            internal int Left => draft == null ? 0 : Away().Count;
            internal void PutBack()
            {
                if (Busy) return; List<Pic> away = Away();
                if (!draft.Format.IsSet) { foreach (Pic p in away) Home(p); screen.PagesEdited(); return; }
                foreach (Pic p in away) { int to = draft.Entries.FindIndex(q => Origin(q.Own) is Pic o && at[o] > at[p]); draft.Entries.Insert(to < 0 ? draft.Entries.Count : to, New(p, 0)); }
                screen.Number(); screen.Changed(); screen.RefreshEntries(); screen.Selected();
            }

            /// What the item still needs before it can be added.
            private string Needs()
            {
                if (draft.Format.IsSet)
                {
                    bool cards = draft.Format.Id == Sets.Cards; int n = draft.Entries.Count;
                    if (cards && n < Sets.MinCards) return "A card set needs at least " + Sets.MinCards + " pictures."; if (n == 0) return "It still needs at least one prize."; if (n > Sets.MaxCards) return "A set can have up to " + Sets.MaxCards + " pictures.";
                    if (draft.Entries.Any(e => e.Art == null)) return "One of the " + (cards ? "cards" : "prizes") + " has no picture yet.";
                }
                else if (draft.Cover == null) return "It still needs a cover.";
                return draft.Title.Length == 0 ? "It still needs a title." : null;
            }

            // ---- adding

            private int Ready() { if (found == null) return 0; for (int i = 0; i < lines.Count; i++) found.Items[i].Take = lines[i].On; return found.Items.Count(f => f.Take && f.Can && !(f.Have != null && known == Known.Skip)); }
            private static string Items(int n) => n == 1 ? "1 item" : n + " items";
            protected override void Count()
            {
                if (go == null || same == null) return;
                string needs = one ? Needs() : null; int n = one ? 1 : Ready(); go.Rename("Add " + Items(n)); go.SetEnabled(n > 0 && needs == null);
                all.Rename(lines.Any(l => l.Can && !l.On) ? "Select all" : "Select none"); all.visible = lines.Any(l => l.Can); Say(needs, false);
            }

            protected override void Go()
            {
                if (Busy || found == null) return;
                if (one) { Bring(); return; }
                int n = Ready(); if (n == 0) return; if (n == 1) { Work("Adding\u2026", Adding(1)); return; }
                screen.Ask("Add " + n + " separate items?", loose.Count > 1 ? "Each of these pictures becomes a product of its own. To make one book, card set or series from them, choose \u201COne item\u201D instead." : "They are added as " + n + " separate products, each with its own type and pictures.", "Add " + Items(n), () => { if (!Busy && Ready() is int now && now > 0) Work("Adding\u2026", Adding(now)); }, null, null);
            }

            private void Bring()
            {
                void No(string why) { closing = false; Say(why, false); }
                string id = Import.IdFor(draft), have = ItemFolders.Other(id, null, false);
                if (have == null && draft.IdProblem() is string bad) { No(bad); return; }
                if (have != null && askedFor != id) { askedFor = id; SetKnown(Known.Both); same.Show(true); No("You already have an item with this ID, \u201C" + Item.Load(have, false).Name + "\u201D. Choose above what happens with it, then press Add again."); return; }
                if (have != null && known == Known.Skip) { No("With \u201CLeave mine as they are\u201D this item is not added. Choose one of the others."); return; }
                Work("Adding\u2026", Adding(1, true));
            }

            private void Lock(bool on) { foreach (VisualElement e in new[] { scroll, modes, options, screen.scroll, screen.aside }) e.SetEnabled(!on); }
            private IEnumerator Adding(int count, bool together = false)
            {
                List<string> now = new List<string>(), wrong = new List<string>(); bool shut = closing; closing = false; Lock(true); Live.Bringing++;
                try
                {
                    Import.Found joined = null;
                    if (together)
                    {
                        joined = new Import.Found(); int all = draft.Format.IsSet ? draft.Entries.Count : draft.Pages.Count, ready = 0, raw = 0, shown = 0;
                        Task work = Task.Run(() => Import.Finish(draft, (n, of) => { Volatile.Write(ref raw, of); Volatile.Write(ref ready, n); }));
                        while (!work.IsCompleted) { int n = Volatile.Read(ref ready); if (n > shown) Say("Converting picture " + (shown = n) + " of " + raw + "\u2026", true); yield return null; }
                        work.GetAwaiter().GetResult();
                        foreach (int n in found.Join(draft, joined)) { Say("Preparing picture " + n + " of " + all + "\u2026", true); yield return null; }
                        if (joined.Same) { Say("You already have this item, with exactly the same pictures and settings.", false); yield break; }
                    }
                    foreach (int n in found.Steps(known, now, wrong, joined)) { Say("Copying " + n + " of " + count + "\u2026", true); yield return null; }
                    if (now.Count == 0) { Say("Nothing was added. " + string.Join(" ", wrong), false); yield break; }
                    for (int i = 0; i < now.Count; i++) { Say("Putting " + (i + 1) + " of " + now.Count + " in the store\u2026", true); yield return null; if (Directory.Exists(now[i]) && Live.Update(now[i]) is string error) wrong.Add(Path.GetFileName(now[i]) + ": " + error + "."); }
                }
                finally { Live.Bringing--; Lock(false); }
                Forget(); modeRow.Show(false); scroll.Show(true); all.Show(true); screen.Taken(); Count();
                if (screen.wanted != null) { Say(screen.opensText.text, true); while (screen.wanted != null) yield return null; }   // the open item can be one that was replaced
                close.Show(false); back.Show(true);
                string done = (now.Count == 1 ? "1 item was added. It is" : now.Count + " items were added. They are") + " in the store now, under Custom." + (wrong.Count > 0 ? " Problems: " + string.Join(" ", wrong) : "");
                Say(done, wrong.Count == 0); if (shut && wrong.Count == 0) { working = false; base.Close(); screen.Say(done, true); }
            }

            // ---- leaving

            /// Something was chosen and is not added yet.
            private bool Pending => found != null && (one || found.Items.Any(f => f.Can && !f.Same));
            internal override bool Stays => working || Pending;
            public override void Close()
            {
                if (Busy || HsConfirm.IsOpen) return; if (!Pending) { base.Close(); return; }
                void Leave() => base.Close();
                int n = one ? 1 : Ready();
                if (n == 0) screen.Ask("Close without adding anything?", "Nothing from \u201C" + found.Name + "\u201D is ticked, so nothing is added to your game.", "Close", Leave, null, null);
                else screen.Ask(one ? "Add this item first?" : "Add what you ticked first?", one ? "\u201C" + Title + "\u201D is not in your game yet. What you set up here is lost when you close it." : Items(n) + (n == 1 ? " is" : " are") + " not in your game yet." + (n > 1 ? " Each becomes a product of its own." : ""), "Add " + Items(n), () => { closing = true; if (one) { if (go.enabledSelf) Go(); else closing = false; } else Work("Adding\u2026", Adding(n)); }, "Don't add", Leave);
            }
            protected override void Gone() => Forget();
        }
    }
}
