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

    internal partial class MakerScreen
    {
        /// The songs for the shop: which ones play, and how loud.
        internal class MusicPanel : Sheet
        {
            private readonly ScrollView list = Scroll(); private readonly Label status = Text("", 15, true), song = Text("", 16, false, Soft, false); private readonly Songs.Settings now = Songs.Read();
            public MusicPanel()
            {
                this.Back(Page).Round(10);
                VisualElement head = Col().Pad(20, 28); head.style.flexShrink = 0; Add(head);
                head.Put(Text("Shop music", 26, true), Hint(Songs.Note).Gap(4, 0, 14));
                Button on = Check("Play my songs in the shop", v => { now.On = v; Keep(); }, out Action<bool> a), games = Check("Also play the game's own songs", v => { now.Games = v; Keep(); }, out Action<bool> b); a(now.On); b(now.Games); head.Put(on, games.Gap(8));
                var loud = new Auto("How loud", 100, v => Math.Round(v) + "%", 150, 5); loud.Range(0, 150, 100); loud.Set(now.Volume * 100); loud.Changed = () => { now.Volume = (loud.Value ?? 100) / 100; Keep(); }; head.Add(loud.Gap(12));
                head.Add(Row().Gap(12).Put(song, Kit.Fill(), Small("Next song", () => { Music.Next(); Playing(); }))); song.style.flexShrink = 1;
                list.Pad(0, 28); list.style.flexGrow = 1; list.style.flexBasis = 0; Add(list);
                Add(Row().Pad(14, 28).Put(status, Kit.Fill(), Small("Close", Close).Pad(12, 18), Primary("Add songs", () => Dialogs.Choose("Choose songs", Songs.Filter, true, AddSongs)).Gap(0, 0, 0, 8))); status.style.flexShrink = 1;
                schedule.Execute(Playing).Every(700); Playing(); Fill();
            }
            private void Playing() { string s = Music.Playing; song.text = s.Length > 0 ? "Playing now: " + s : "Now one of the game's own songs, or none."; }
            private void Keep() { try { Songs.Write(now); Music.Look(); } catch (Exception e) { Say("This could not be saved. " + e.Message, false); } }
            private void Say(string s, bool good) { status.text = s; status.style.color = good ? Good : Bad; }
            internal void AddSongs(string[] files) { try { int n = Songs.Add(files); Say(n == 0 ? "These songs are already in the list." : n == 1 ? "One song added." : n + " songs added.", true); } catch (Exception e) { Say(e.Message, false); } Music.Look(); Fill(); }
            private void Fill()
            {
                list.Clear(); List<string> all = Songs.All();
                if (all.Count == 0) list.Add(Col().Back(Panel).Round(8).Pad(16, 16).Put(Hint("No songs yet. Add MP3, OGG or WAV files.")));
                foreach (string f in all)
                {
                    string file = f, name = Path.GetFileName(f); Button c = Check(Songs.Name(f), v => { if (v) now.Off.Remove(name); else now.Off.Add(name); Keep(); }, out Action<bool> show); show(!now.Off.Contains(name)); c.style.flexShrink = 1;
                    VisualElement line = Row().Back(White).Round(8).Pad(8, 14).Gap(0, 0, 6).Put(c, Kit.Fill(), Music.Bad(f) ? Text("cannot be played", 15, false, Kit.Bad) : null, Link("Remove", () => { try { Songs.Remove(file); Say(Songs.Name(file) + " is in the recycle bin.", true); } catch (Exception e) { Say(e.Message, false); } Music.Look(); Fill(); }).Gap(0, 0, 0, 12)); line.style.flexShrink = 0; list.Add(line);
                }
            }
            public override void Close() => RemoveFromHierarchy();
        }
    }
}
