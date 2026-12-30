using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Hshop.UI;
using Hshop.UI.Depth;
using Hshop.UI.ViewModels;
using UnityEngine;

namespace CustomItems.Maker
{
    /// Puts the editor on the shop PC's desktop.
    internal static class MakerApp
    {
        public const string App = "itemmaker";
        public const UiScreen Screen = (UiScreen)4771;
        private static MakerScreen screen;

        public static void Patch(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(PcDesktopScreen), "AppScreens"), null, new HarmonyMethod(typeof(MakerApp), nameof(AfterScreens)));
            h.Patch(AccessTools.Method(typeof(PcApps), nameof(PcApps.IconArt)), new HarmonyMethod(typeof(MakerApp), nameof(BeforeIcon)));
            PcApps.AddExtra(new PcApps.App
            {
                Id = App, Icon = "pencil", En = "Item Maker", Ja = "アイテムメーカー", ShortEn = "Item Maker", ShortJa = "作成",
                DescEn = "Make your own items and sell them right away.", DescJa = "自分だけのアイテムを作って、すぐに売れる。"
            }, null, Open);
            anyOpen = Its("AnyAppOpen"); closeApps = Its("CloseApps"); nextFrame = Its("NextFrame");
            h.Patch(Its("Launch"), new HarmonyMethod(typeof(MakerApp), nameof(BeforeLaunch)));
        }

        private static MethodInfo anyOpen, closeApps, nextFrame;
        private static MethodInfo Its(string method) => AccessTools.Method(typeof(PcDesktopScreen), method) ?? throw new Exception("PcDesktopScreen." + method + " is missing");

        /// The game closes the PC's desktop before it opens an added app. This one opens on top of the desktop, like the game's own.
        private static bool BeforeLaunch(PcDesktopScreen __instance, string id, ref bool __result)
        {
            if (id != App) return true;
            __result = true; bool any = (bool)anyOpen.Invoke(__instance, null);
            if (any && PcApps.Current == App) return false;
            if (any) closeApps.Invoke(__instance, new object[] { true });
            HsSfx.Click(); PcApps.Opened(App);
            nextFrame.Invoke(__instance, new object[] { (Action)(() => { if (!Open()) HsSfx.Error(); }) });
            return false;
        }

        public static bool Open()
        {
            if (!(UiHub.Nav is HsUIRoot ui) || ui.ScreenLayer == null) return false;
            if (screen == null || screen.Ui != ui)
            {
                screen = new MakerScreen(ui);
                MethodInfo add = typeof(HsUIRoot).GetMethod("RegisterScreen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);   // not every version of the game has it
                if (add != null) add.Invoke(ui, new object[] { Screen, screen });
                else
                {
                    if (!(AccessTools.Field(typeof(HsUIRoot), "screens")?.GetValue(ui) is Dictionary<UiScreen, HsScreen> all)) { screen = null; return false; }
                    all[Screen] = screen;
                    ui.ScreenLayer.Add(screen.Root);
                }
            }
            PcApps.Opened(App);
            ui.Open(Screen);
            return true;
        }

        private static IEnumerable<UiScreen> AfterScreens(IEnumerable<UiScreen> __result) { foreach (UiScreen s in __result) yield return s; yield return Screen; }

        private static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        private static bool BeforeIcon(string id, ref Texture2D __result)
        {
            if (id != App) return true;
            if (!icons.TryGetValue(id, out Texture2D t) || t == null)
                using (Stream s = typeof(MakerApp).Assembly.GetManifestResourceStream("icon_" + id))
                {
                    if (s == null) return true;
                    var b = new byte[s.Length]; s.Read(b, 0, b.Length);
                    t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                    t.LoadImage(b, true);
                    icons[id] = t;
                }
            __result = t;
            return false;
        }
    }
}
