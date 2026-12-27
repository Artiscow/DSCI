using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomItems.Maker
{
    using ItemMaker;
    using static Kit;

    /// Pictures drawn by ComfyUI, the same as in the desktop program.
    internal partial class MakerScreen
    {
        private static PictureWork drawing;
        /// Pages that lie over the editor, the last one on top.
        internal abstract class Sheet : VisualElement
        {
            protected Sheet() { style.position = Position.Absolute; style.left = style.top = style.right = style.bottom = 0; }
            public abstract void Close();
            /// The back key. False when it has something to ask first.
            public virtual void Back() => Close();
        }
        private readonly List<Sheet> sheets = new List<Sheet>();
        internal Sheet panel => sheets.LastOrDefault();
        internal void Lay(Sheet s) { sheets.Add(s); s.RegisterCallback<DetachFromPanelEvent>(_ => sheets.Remove(s)); Q("body").Add(s); }
        private Button cutPicture;

        private VisualElement PictureTools() => Row().Gap(10).Put(Small("Text and layout", () => EditPictures("cover")).Gap(0, 6), Small("Make a picture", () => MakeFor("cover")), cutPicture = Small("Remove background", () => Draw(new List<PictureUse> { PictureUse.Cover(Item) }, Item.Cover, false, (f, at) => cover.Chosen(f[0]))).Gap(0, 0, 0, 6));

        private void MakeFor(string side)
        {
            List<PictureUse> uses = PictureUse.Sides(Item);
            Draw(uses, null, false, (f, at) => Try("", () =>
            {
                PictureUse u = uses[at]; Pic whole = Pic.Load(f[0]), p = u.Crop(whole);
                void Set(Pic q) { if (u.Side == "spine") SetPicture(q, x => Item.Spine = x, Item.Format.SpineOnRight ? -68 : 68); else if (u.Side == "back") SetPicture(q, x => Item.Back = x, 156); else SetPicture(q, x => Item.Cover = x, -24); }
                Set(p);
                if (u.Narrower(whole)) Lay(new CropPanel(p.Edit, a => Try("", () => Set(a.Render()))));
            }), Math.Max(0, uses.FindIndex(u => u.Side == side)));
        }
        private void Draw(List<PictureUse> uses, Pic cut, bool many, Action<string[], int> use, int first = 0, bool over = false)
        {
            if (panel != null && !over || busy) return;
            drawing = drawing ?? new PictureWork(ComfySettings.Load(Plugin.ItemsDir), Plugin.ItemsDir);
            Lay(new PicturePanel(this, drawing, uses, cut, many, use, first));
        }

        internal class PicturePanel : Sheet
        {
            private static string text = "";
            private readonly PictureWork work; private readonly List<PictureUse> uses; private readonly Pic cutting; private readonly bool many; private readonly Action<string[], int> use; private readonly MakerScreen screen; private Label tip, sizes; private Button clean;
            private readonly VisualElement form, wall; private readonly Label status, wallEmpty; private readonly Button go, take; private readonly IVisualElementScheduledItem timer;
            private readonly List<string> picked = new List<string>(); private readonly List<Texture2D> textures = new List<Texture2D>(); private int before;
            private int at, seen = -1, shown; private bool started, more, clear, closed; private object state; private ComfyStyle editing, original;

            private Comfy C => work.Comfy;
            private ComfyModel Model => C.Models.FirstOrDefault(m => m.File == work.Set.Model) ?? C.Models.FirstOrDefault();

            public PicturePanel(MakerScreen screen, PictureWork work, List<PictureUse> uses, Pic cutting, bool many, Action<string[], int> use, int first)
            {
                this.work = work; this.uses = uses; this.cutting = cutting; this.many = many; this.use = use; this.screen = screen; at = first;
                clear = uses[at].Cut;
                before = work.For(uses[at]).Length; shown = cutting != null ? before : 0;
                style.flexDirection = FlexDirection.Row; this.Back(Page).Round(10);

                VisualElement left = Col(); left.style.width = 470; left.style.flexShrink = 0;
                ScrollView s = Scroll(); s.style.flexBasis = 0; form = s.contentContainer.Pad(14, 24); left.Add(s);
                go = Primary("Make pictures", () => { if (work.Busy) work.Stop(); else Go(); });
                left.Add(Col().Pad(12, 24).Put(status = Text("", 15, true).Gap(0, 0, 8), go));
                Add(left);

                VisualElement right = Col().Back(White).Round(10); right.style.flexGrow = 1; right.style.flexBasis = 0; right.style.minWidth = 0;
                ScrollView r = Scroll(); r.style.flexBasis = 0; wall = r.contentContainer.Pad(20, 20); wall.style.flexDirection = FlexDirection.Row; wall.style.flexWrap = Wrap.Wrap; wall.style.alignItems = Align.FlexStart; wall.style.alignContent = Align.FlexStart;
                wallEmpty = Hint(cutting != null ? "The picture without its background appears here." : "Your pictures appear here. " + (many ? "Pick as many as you like." : "Pick the one you like best."));
                right.Put(wallEmpty.Gap(24, 24, 0, 24), r);
                VisualElement row = Row().Pad(12, 20); row.style.justifyContent = Justify.FlexEnd;
                right.Add(row.Put(clean = Link("Delete all", () => Delete(work.For(uses[at]))), Kit.Fill(), Small("Close", Close).Pad(12, 18), take = Primary("Use this picture", Take).Gap(0, 0, 0, 8)));
                Add(right);

                timer = schedule.Execute(Look).Every(150);
                if (!work.Busy) work.Connect();
                Look();
            }

            public override void Close()
            {
                if (closed) return;
                closed = true; timer.Pause(); work.Set.Save(); if (work.Busy && !work.Fetching) work.Stop();
                RemoveFromHierarchy(); foreach (Texture2D t in textures) UnityEngine.Object.Destroy(t);
            }
            private void Take() { if (picked.Count == 0) return; string[] files = work.Done.Where(picked.Contains).ToArray(); Close(); use(files, at); }

            internal void Describe(string s) { text = s; state = null; seen = -1; Look(); }   // for the tests
            internal void Go()
            {
                if (C == null) { work.Connect(); return; }
                if (cutting != null) { work.Cut(uses[at], cutting.Bytes); return; }
                if (text.Trim().Length == 0) { Status("Describe the picture first.", true); form.Q<Box>()?.Focus(); return; }
                if (editing != null) { Status("Save the style first, or cancel it.", true); return; }
                work.Set.Save();
                work.Draw(Model, uses[at], text, clear && C.CanCut);
            }
            private void Status(string s, bool bad) { status.text = s ?? ""; status.style.color = bad ? Bad : Soft; status.Show(!string.IsNullOrEmpty(s)); }

            private void Look()
            {
                if (closed || seen == work.Version) return;
                seen = work.Version;
                bool busy = work.Busy;
                object now = (C, busy && C == null, C?.Models.Count, C?.CanCut, work.Fetching, work.Set.Model);
                if (!Equals(now, state)) { state = now; Form(); }
                if (!busy && C != null && cutting != null && C.CanCut && !started) { started = true; work.Cut(uses[at], cutting.Bytes); return; }
                Status(busy ? work.Status + "\u2026" : C != null ? work.Error : null, !busy);
                bool can = C != null && (cutting != null ? C.CanCut : C.Models.Count > 0);
                go.Show(can || busy && C != null);
                go.Rename(busy ? "Stop" : cutting != null ? "Try again" : work.Set.Count == 1 ? "Make a picture" : "Make " + work.Set.Count + " pictures");
                form.SetEnabled(!busy);
                Wall();
            }

            private void Wall()
            {
                string[] all = work.For(uses[at]);
                for (; shown < all.Length; shown++)
                {
                    string file = all[shown]; Texture2D t;
                    try { t = Load(file); } catch (Exception) { continue; }
                    float k = Mathf.Min(230f / t.width, 280f / t.height);
                    VisualElement pic = Col().Size(t.width * k, t.height * k).Round(4).Back(Pink); pic.Picture(t);
                    Button see = Tap(() => Enlarge(file), new Hshop.UI.HsIcon("search")).Back(White).Pad(5, 5).Round(6); see.style.position = Position.Absolute; see.style.right = see.style.bottom = 6; see.tooltip = "See it large";
                    Button bin = Tap(() => Delete(new[] { file }), Sign("bin", Bad)).Back(White).Pad(5, 5).Round(6); bin.style.position = Position.Absolute; bin.style.left = bin.style.bottom = 6; bin.tooltip = "Delete it from this computer";
                    pic.Add(see); pic.Add(bin); pic.pickingMode = PickingMode.Position;
                    Button b = null; b = Tap(() => Pick(b), pic).Pad(5, 5).Gap(0, 8, 8).Border(2.5f, None); b.userData = file;
                    wall.Insert(0, b);
                    if (shown >= before && (cutting != null || !many && picked.Count == 0)) Pick(b);
                }
                clean.Show(wall.childCount > 1 && cutting == null); wallEmpty.Show(wall.childCount == 0); Taken();
            }
            private void Delete(string[] files)
            {
                if (files.Length == 0 || work.Busy) return;
                Hshop.UI.HsConfirm.Show(screen.Root, "Delete from this computer?", (files.Length == 1 ? "This picture is" : "All " + files.Length + " pictures made for this are") + " deleted for good. Items that already use " + (files.Length == 1 ? "it" : "one") + " keep their own copy.", "Delete", () => Gone(files));
            }
            internal void Gone(string[] files)
            {
                try { work.Delete(files); } catch (Exception ex) { Status("It could not be deleted: " + ex.Message, true); }
                string[] left = work.For(uses[at]);
                foreach (VisualElement t in wall.Children().ToList()) if (!left.Contains((string)t.userData)) { t.RemoveFromHierarchy(); picked.Remove((string)t.userData); }
                before = Math.Min(before, left.Length); shown = left.Length; Wall();
            }
            private void Sized() { if (sizes == null || C == null || C.Models.Count == 0) return; uses[at].Final(Model, out int w, out int h); sizes.text = uses[at].SizeText(w, h); }

            private void Enlarge(string file)
            {
                List<string> files = wall.Children().Select(e => (string)e.userData).ToList();
                screen.Lay(new ZoomPanel(files.Select((f, i) => new ZoomPanel.Shot("Picture " + (i + 1) + " of " + files.Count, () => Pic.Load(f))).ToList(), files.IndexOf(file), many ? "Pick this picture" : "Use this picture", i =>
                {
                    if (!picked.Contains(files[i])) Pick((Button)wall.Children().First(e => (string)e.userData == files[i]));
                    if (!many) Take();
                }));
            }
            private Texture2D Load(string path)
            {
                var b = new BitmapImage(); b.BeginInit(); b.DecodePixelHeight = 560; b.StreamSource = new MemoryStream(File.ReadAllBytes(path)); b.EndInit();
                Texture2D t = b.Texture; BitmapSource.Textures.Remove(t); textures.Add(t); return t;
            }
            private void Pick(Button b)
            {
                var f = (string)b.userData; bool on = !picked.Contains(f);
                if (!many) picked.Clear();
                if (on) picked.Add(f); else picked.Remove(f);
                foreach (VisualElement e in wall.Children()) e.Border(2.5f, picked.Contains((string)e.userData) ? Berry : None);
                Taken();
            }
            private void Taken() { take.Rename(picked.Count > 1 ? "Use " + picked.Count + " pictures" : "Use this picture"); take.SetEnabled(picked.Count > 0); take.style.opacity = picked.Count > 0 ? 1 : .45f; }

            // ---- the left side

            private void Tell(string s, float top = 6) => form.Add(Hint(s).Gap(top));
            private void Head(string s, float top = 18) => form.Add(Caption(s).Gap(top, 0, 6));
            internal static Box Many(string hint, int max, string value, float height, Action<string> set)
            {
                var b = new Box(hint, max, set) { multiline = true, Value = value };
                VisualElement i = b.Q(TextField.textInputUssName) ?? b; i.style.height = height; i.style.whiteSpace = WhiteSpace.Normal; i.style.unityTextAlign = TextAnchor.UpperLeft; b.style.whiteSpace = WhiteSpace.Normal;
                return b;
            }

            private void Form()
            {
                form.Clear();
                form.Add(Text(cutting != null ? "Remove the background" : many ? "Make pictures" : "Make a picture", 26, true));
                if (C == null) { if (!work.Busy) Lost(); return; }
                if (cutting != null)
                {
                    VisualElement pic = Col().Gap(16).Size(320, 320); pic.Picture(cutting.Image.Texture, true); form.Add(pic);
                    if (!C.CanCut) Cutter();
                    return;
                }
                if (C.Models.Count == 0)
                {
                    form.Add(Text("One more thing: a model", 20, true).Gap(18));
                    Tell("ComfyUI is running, but it has no model that draws pictures yet. If you have one, put it in ComfyUI's checkpoints folder and try again.");
                    Anime(true); form.Add(Row().Gap(10).Put(Small("Try again", work.Connect)));
                    return;
                }
                Tell(C.Local ? "Drawn by ComfyUI on your computer. The game uses the graphics card too, so it can take longer than in the desktop program." : "Drawn by ComfyUI at " + C.Url + ".", 4);
                if (uses.Count > 1)
                {
                    VisualElement row = Row().Gap(14); var both = new List<Choice>();
                    for (int i = 0; i < uses.Count; i++) { int n = i; Choice c = null; c = new Choice(uses[n].SideName, () => { at = n; clear = uses[at].Cut; wall.Clear(); picked.Clear(); shown = 0; before = work.For(uses[at]).Length; Wall(); Sized(); tip.text = uses[at].Tip; tip.Show(tip.text.Length > 0); foreach (Choice o in both) o.On = o == c; }) { On = at == n }; both.Add(c); row.Add(c); }
                    form.Add(row); form.Add(tip = Hint(uses[at].Tip)); tip.Show(uses[at].Tip.Length > 0);
                }
                Head("What should it show?", uses.Count > 1 ? 6 : 16);
                form.Add(Many("For example: 1girl, witch, red cloak, holding a lantern, night forest, smile", 1500, text, 104, v => text = v));
                form.Add(sizes = Hint("").Gap(6)); Sized();
                Tell("Short tags with commas work best." + (many ? " For different " + uses[at].Name + ", change the words and press the button again." : ""));
                Styles();
                if (uses[at].Cut)
                {
                    Button c = Check("Make the background transparent", v => clear = v, out Action<bool> show); show(clear && C.CanCut); c.SetEnabled(C.CanCut); form.Add(c.Gap(14));
                    if (!C.CanCut) Cutter();
                }
                Head("How many");
                VisualElement count = Row(); var all = new List<Choice>();
                foreach (int n in new[] { 1, 2, 4, 8 }) { int v = n; Choice c = null; c = new Choice(n.ToString(), () => { work.Set.Count = v; foreach (Choice o in all) o.On = o == c; seen = -1; Look(); }) { On = work.Set.Count == n }; all.Add(c); count.Add(c); }
                form.Add(count);

                Head("Model", 10);
                Menu(form, Model, C.Models, m => m.Label, m => { work.Set.Model = m.File; work.Set.Steps = null; work.Set.Cfg = null; Again(); });
                if (!C.Models.Any(m => m.Kind == "anima")) Anime(false);

                Button extra = Link(more ? "Fewer settings" : "More settings", () => { more = !more; Form(); }).Gap(14, 0, 0, -8); extra.style.alignSelf = Align.FlexStart; form.Add(extra);
                if (!more) return;
                Head("Always added", 8); form.Add(Many("", 1000, work.Set.Always, 62, v => work.Set.Always = v));
                Head("Keep out", 12); form.Add(Many("", 1500, work.Set.Never, 88, v => work.Set.Never = v));
                if (Model.Kind != "own")
                    form.Add(Pair(Field("Steps", new Box("Automatic: " + Model.Steps, 3, v => work.Set.Steps = int.TryParse(v, out int n) && n > 0 && n <= 150 ? n : (int?)null, true) { Value = work.Set.Steps?.ToString() ?? "" }),
                        Field("Guidance (CFG)", new Box("Automatic: " + Model.Cfg.ToString(CultureInfo.InvariantCulture), 5, v => work.Set.Cfg = double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double n) && n > 0 && n <= 30 ? n : (double?)null) { Value = work.Set.Cfg?.ToString(CultureInfo.InvariantCulture) ?? "" })));
                Head("Your own workflow", 16);
                Tell("Any workflow that makes a picture. In ComfyUI, save it with Export (API). Write %prompt% where the description goes, or leave your text there and it is replaced.", 0);
                form.Add(Row().Gap(8).Put(Small("Choose a workflow", () => { string[] f = Dialogs.Choose("Choose a workflow", "ComfyUI workflow (API)|*.json", false); if (f.Length > 0) work.Use(f[0]); })));
                Address();
            }

            /// The look all pictures share.
            private void Styles()
            {
                ComfySettings set = work.Set;
                Head("Style", 14);
                if (editing != null) { EditStyle(); return; }
                var names = new List<string> { "" }; names.AddRange(set.AllStyles.Select(s => s.Name));
                Menu(form, set.Look?.Name ?? "", names, n => n.Length == 0 ? "No style" : n, n => { set.Style = n; set.Save(); Again(); });
                Tell(set.Look == null ? "A style gives all your pictures the same look." : set.Look.Words + (set.Look.Lora.Length > 0 ? (set.Look.Words.Length > 0 ? ", " : "") + "LoRA " + Path.GetFileNameWithoutExtension(set.Look.Lora) : "") + ". Used for every picture until you change it.");
                form.Add(Row().Gap(8).Put(Small("New style", () => { original = null; editing = set.Look?.Copy() ?? new ComfyStyle(); editing.Name = ""; Again(); }).Gap(0, 6),
                    set.Look != null && set.Own(set.Look) ? Small("Change it", () => { original = set.Look; editing = original.Copy(); Again(); }) : null));
            }
            private void Again() { state = null; seen = -1; Look(); }

            private void EditStyle()
            {
                ComfyStyle e = editing; VisualElement p = Col().Back(Panel).Round(8).Pad(12, 14); form.Add(p);
                p.Put(Caption("Name"), new Box("For example: My shop", 40, v => e.Name = v) { Value = e.Name }, Caption("What it looks like").Gap(12, 0, 6), Many("For example: watercolor, soft colors, thin lines", 1000, e.Words, 82, v => e.Words = v));
                if (C.Loras.Count > 0 || e.Lora.Length > 0)
                {
                    p.Add(Caption("LoRA").Gap(12, 0, 6));
                    var files = new List<string> { "" }; files.AddRange(C.Loras); if (!files.Contains(e.Lora)) files.Add(e.Lora);
                    var strength = new Auto("Strength", .8, v => v.ToString("0.0", CultureInfo.InvariantCulture), 2, .1); strength.Set(e.Strength); strength.Changed = () => e.Strength = Math.Round(strength.Value ?? .8, 1);
                    Menu(p, e.Lora, files, f => f.Length == 0 ? "None" : Path.GetFileNameWithoutExtension(f.Replace('/', '\\')), f => { e.Lora = f; Again(); });
                    p.Add(strength.Gap(10)); strength.Show(e.Lora.Length > 0);
                    p.Add(Hint("A LoRA is an add-on file that teaches a style. It has to be made for the kind of model you use, and it does not go into your own workflows.").Gap(6));
                }
                Label wrong = Error(); p.Add(wrong);
                p.Add(Row().Gap(12).Put(Small("Save style", () => { try { work.Set.Keep(e, original); editing = null; Again(); } catch (Exception x) { Fail(wrong, x.Message); } }).Gap(0, 6), Small("Cancel", () => { editing = null; Again(); }).Gap(0, 6),
                    original != null ? Link("Delete style", () => { work.Set.Drop(original); editing = null; Again(); }) : null));
            }

            /// A choice from a list that opens below it.
            private static void Menu<T>(VisualElement to, T now, IEnumerable<T> all, Func<T, string> name, Action<T> set)
            {
                VisualElement menu = Col().Back(White).Border(1.5f, Line).Round(8).Pad(4, 4).Gap(4); menu.Show(false);
                ScrollView s = Scroll(); s.style.flexGrow = 0; s.style.maxHeight = 300; menu.Add(s);
                foreach (T x in all)
                {
                    T v = x; Label l = Text(name(v), 16, Equals(v, now), null, false); l.style.flexShrink = 1; l.pickingMode = PickingMode.Ignore;
                    Button b = Small("", () => set(v)).Border(0, None); b.Clear(); b.Add(l); b.style.justifyContent = Justify.FlexStart; b.style.flexShrink = 0; s.contentContainer.Add(b);
                }
                Label chosen = Text(name(now), 17, false, null, false); chosen.style.flexShrink = 1;
                Button pick = Tap(() => menu.Show(!menu.Shown()), chosen, new Hshop.UI.HsIcon("chevron-down")).Back(White).Border(1.5f, Edge).Pad(8, 12); pick.style.justifyContent = Justify.SpaceBetween;
                to.Put(pick, menu);
            }

            private void Lost()
            {
                form.Add(Text(work.Set.Url.Length > 0 ? work.Error : "ComfyUI is not running", 20, true).Gap(18));
                Tell("Pictures are drawn by ComfyUI, a free program that runs on your own computer. Start it, then try again. A graphics card with 6 GB of memory or more is best, and the game needs some of it too.");
                form.Add(Row().Gap(14).Put(Primary("Try again", work.Connect), Small("Get ComfyUI", () => Application.OpenURL("https://www.comfy.org/download")).Pad(12, 16).Gap(0, 0, 0, 8)));
                Address();
            }

            private void Address()
            {
                string url = work.Set.Url; Head("Address of ComfyUI", 20);
                var b = new Box("Automatic: this computer", 200, v => url = v) { Value = url }; b.style.flexGrow = 1; b.style.flexBasis = 0;
                form.Add(Row().Put(b, Small("Connect", () => { work.Set.Url = url.Trim(); work.Set.Save(); work.Connect(); }).Gap(0, 0, 0, 8)));
            }

            private void Anime(bool first)
            {
                Tell(first ? "Or start with Anima Turbo, a small model made for anime pictures." : "Anima Turbo is a small model made for anime pictures.", 10);
                Offer(Starter.Anime, "Download Anima (" + Starter.Gb(PictureWork.Left(C, Starter.Anime)) + ")", Starter.AnimePage, "Its licence allows non-commercial use of the model.");
            }
            private void Cutter()
            {
                if (!C.HasCutNode) { Tell("This needs a newer ComfyUI. Update ComfyUI, then open this again.", 8); return; }
                Tell("This needs BiRefNet, a small free model that cuts out the background.", 8);
                Offer(Starter.Cutter, "Download BiRefNet (" + Starter.Gb(PictureWork.Left(C, Starter.Cutter)) + ")", Starter.CutterPage, "");
            }
            private void Offer(Starter[] set, string label, string page, string licence)
            {
                bool here = set.All(s => C.FolderFor(s.Folder) != null);
                if (licence.Length > 0) Tell(licence, 4);
                if (!here) Tell("ComfyUI runs somewhere the game cannot save to. Download " + string.Join(", ", C.Missing(set).Select(s => s.Name + " into models/" + s.Folder)) + ".", 4);
                form.Add(Row().Gap(8).Put(here ? Small(label, () => work.Fetch(set)) : null, Link("Its page", () => Application.OpenURL(page)).Gap(0, 0, 0, 6)));
            }
        }
    }
}
