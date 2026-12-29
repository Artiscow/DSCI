using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hshop.Audio;
using UnityEngine;
using UnityEngine.Networking;

namespace CustomItems
{
    /// Plays the songs from the folder "Music" in the shop, together with the game's own or in their place.
    internal static class Music
    {
        private const string Shop = "bgm_shop_day";
        private static readonly Dictionary<string, AudioClip> known = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);   // null: could not be read
        private static AudioClip[] own; private static int[] starts; private static float volume; private static bool playlist, loop, had;
        private static string mark; private static float next; private static UnityWebRequest now; private static string file; private static readonly Queue<string> waiting = new Queue<string>(); private static bool dirty;

        internal static string Playing { get { AudioSource a = Source(); return a != null && HsAudio.CurrentMusic == Shop && a.clip != null ? known.FirstOrDefault(k => k.Value == a.clip).Key is string f ? ItemMaker.Songs.Name(f) : "" : ""; } }
        internal static bool Bad(string f) => known.TryGetValue(f, out AudioClip c) && c == null;
        /// At once: the window for them changes something.
        internal static void Look() => next = 0;

        internal static void Tick()
        {
            Back(false);
            if (now != null) { if (!now.isDone) return; Take(); }
            if (waiting.Count > 0) { Fetch(waiting.Dequeue()); return; }
            if (dirty && Ready()) { dirty = false; Use(); }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 2;
            string m = ItemMaker.Songs.Mark(); if (m == mark) return; mark = m;
            ItemMaker.Songs.Settings s = ItemMaker.Songs.Read(); List<string> all = ItemMaker.Songs.All();
            foreach (string gone in known.Keys.Where(k => !all.Contains(k)).ToList()) known.Remove(gone);
            if (s.On) foreach (string f in all) if (!known.ContainsKey(f) && !s.Off.Contains(Path.GetFileName(f))) waiting.Enqueue(f);
            dirty = true;
        }
        private static bool Ready() => HsAudio.Bank != null && HsAudio.Bank.TryGet(Shop, out HsAudioCue _);

        private static void Fetch(string f)
        {
            file = f; string kind = Path.GetExtension(f).ToLowerInvariant();
            try
            {
                now = UnityWebRequestMultimedia.GetAudioClip(new Uri(f).AbsoluteUri, kind == ".mp3" ? AudioType.MPEG : kind == ".ogg" ? AudioType.OGGVORBIS : AudioType.WAV);
                if (kind != ".wav") ((DownloadHandlerAudioClip)now.downloadHandler).compressed = true;   // a song takes ten times as much memory otherwise
                now.SendWebRequest();
            }
            catch (Exception e) { Plugin.Log.LogWarning("Music: " + Path.GetFileName(f) + ": " + e.Message); known[f] = null; now?.Dispose(); now = null; }
        }
        private static void Take()
        {
            AudioClip c = null;
            try { if (now.result != UnityWebRequest.Result.Success) throw new Exception(now.error); c = DownloadHandlerAudioClip.GetContent(now); if (c == null || c.length < .5f) { c = null; throw new Exception("there is no sound in it"); } c.name = "custom " + ItemMaker.Songs.Name(file); c.hideFlags = HideFlags.HideAndDontSave; }
            catch (Exception e) { Plugin.Log.LogWarning("Music: " + Path.GetFileName(file) + " cannot be played. " + e.Message); }
            now.Dispose(); now = null; known[file] = c;
        }

        /// Gives the shop's music its list of songs.
        private static void Use()
        {
            Back(true); HsAudio.Bank.TryGet(Shop, out HsAudioCue cue);
            if (!had) { had = true; own = cue.clips; starts = cue.startSamples; volume = cue.volume; playlist = cue.playlist; loop = cue.loop; }
            ItemMaker.Songs.Settings s = ItemMaker.Songs.Read();
            AudioClip[] mine = s.On ? known.Where(k => k.Value != null && !s.Off.Contains(Path.GetFileName(k.Key))).Select(k => k.Value).ToArray() : new AudioClip[0], was = cue.clips;
            cue.volume = mine.Length > 0 ? volume * (float)s.Volume : volume;
            AudioClip[] all = mine.Length == 0 ? own : s.Games ? own.Concat(mine).ToArray() : mine; if (was.SequenceEqual(all)) return;
            cue.clips = all; cue.startSamples = mine.Length == 0 ? starts : s.Games && starts != null ? Enumerable.Range(0, all.Length).Select(i => i < own.Length && i < starts.Length ? starts[i] : 0).ToArray() : null;
            cue.playlist = mine.Length > 0 || playlist; cue.loop = mine.Length > 0 || loop;
            Plugin.Log.LogInfo("Music: " + mine.Length + " of your songs" + (mine.Length > 0 && !s.Games ? ", without the game's own" : ""));
            // what plays now goes on when it is still in the list
            AudioSource a = Source(); if (HsAudio.CurrentMusic == Shop && (a == null || mine.Except(was).Any() || !all.Contains(a.clip))) Next();
        }

        /// Another song. The game starts its shop music again as soon as nothing plays.
        internal static void Next()
        {
            if (HsAudio.CurrentMusic != Shop) return;
            // the one that plays now is left out until the next one has begun, or it could be the same again
            AudioClip c = Source()?.clip;
            if (left == null && c != null && HsAudio.Bank.TryGet(Shop, out HsAudioCue cue) && cue.clips.Any(x => x != c))
            {
                left = c; full = cue.clips; begins = cue.startSamples; until = Time.unscaledTime + 5; int[] keep = Enumerable.Range(0, full.Length).Where(i => full[i] != c).ToArray();
                cue.clips = keep.Select(i => full[i]).ToArray(); if (begins != null) cue.startSamples = keep.Select(i => i < begins.Length ? begins[i] : 0).ToArray();
            }
            HsAudio.StopMusic(.5f);
        }
        private static AudioClip left; private static AudioClip[] full; private static int[] begins; private static float until;
        private static void Back(bool now)
        {
            if (left == null) return; AudioSource a = Source(); if (!now && Time.unscaledTime < until && (HsAudio.CurrentMusic != Shop || a == null || a.clip == left)) return;
            left = null; if (HsAudio.Bank.TryGet(Shop, out HsAudioCue cue)) { cue.clips = full; cue.startSamples = begins; }
        }

        private static AudioSource Source()
        {
            object p = HarmonyLib.AccessTools.Field(typeof(HsAudio), "_player")?.GetValue(null); if (p == null) return null;
            var all = HarmonyLib.AccessTools.Field(p.GetType(), "_music")?.GetValue(p) as Array; if (all == null) return null;
            object f = all.GetValue((int)HarmonyLib.AccessTools.Field(p.GetType(), "_musicIdx").GetValue(p)); return f == null ? null : HarmonyLib.AccessTools.Field(f.GetType(), "src").GetValue(f) as AudioSource;
        }
    }
}
