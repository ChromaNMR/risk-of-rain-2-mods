// SeekerHud: puts Seeker's petals, R cooldown and meditation arrows around the crosshair. Client-side only.
// Written in C# 5 because it is built with the .NET Framework csc.exe (no SDK on this machine).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SeekerHud
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "SeekerHud", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.seekerhud";
        public const string Version = "1.1.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> ShowPetals, ShowBars, ShowSprinting, MoveArrows;
        internal static ConfigEntry<float> BarY, BarLength, BarThickness, PetalBarY, PetalBarLength, PetalBarThickness, ArrowY, ArrowScale, TimerY, OffsetY;

        static Overlay overlay;
        static FieldInfo currentPrefab;
        static bool failed;      // for the rest of this run

        void Awake()
        {
            Log = Logger;
            ShowPetals = Config.Bind("Display", "Show Petal Bar", true, "Show the thin yellow petal bar above the cooldown bar. It grows one step per petal.");
            ShowBars = Config.Bind("Display", "Show Cooldown Bar", true, "Show the R cooldown bar under the crosshair.");
            ShowSprinting = Config.Bind("Display", "Show While Sprinting", false, "Keep both bars on while you sprint. Off hides them until you stop sprinting.");
            MoveArrows = Config.Bind("Display", "Move Meditation Arrows", true, "Move the game's own meditation arrows up under the crosshair. Turn off to leave them where the game puts them.");
            BarY = Config.Bind("Layout", "Cooldown Bar Height", -48f, new ConfigDescription("Height of the R cooldown bar relative to the crosshair centre. Negative is below.", new AcceptableValueRange<float>(-300f, 300f)));
            BarLength = Config.Bind("Layout", "Cooldown Bar Length", 90f, new ConfigDescription("Full length of the R cooldown bar in UI pixels. It fills outward from the centre.", new AcceptableValueRange<float>(20f, 400f)));
            BarThickness = Config.Bind("Layout", "Cooldown Bar Thickness", 4f, new ConfigDescription("Thickness of the R cooldown bar in UI pixels.", new AcceptableValueRange<float>(1f, 20f)));
            PetalBarY = Config.Bind("Layout", "Petal Bar Height", -43f, new ConfigDescription("Height of the petal bar relative to the crosshair centre. Negative is below.", new AcceptableValueRange<float>(-300f, 300f)));
            PetalBarLength = Config.Bind("Layout", "Petal Bar Length", 80f, new ConfigDescription("Full length of the petal bar in UI pixels.", new AcceptableValueRange<float>(20f, 400f)));
            PetalBarThickness = Config.Bind("Layout", "Petal Bar Thickness", 2f, new ConfigDescription("Thickness of the petal bar in UI pixels.", new AcceptableValueRange<float>(1f, 20f)));
            ArrowY = Config.Bind("Meditation Arrows", "Arrow Height", -95f, new ConfigDescription("Height of the meditation arrows relative to the crosshair centre, in UI pixels. Negative is below.", new AcceptableValueRange<float>(-400f, 400f)));
            OffsetY = Config.Bind("Layout", "Move Everything Up", 4f, new ConfigDescription("Moves the bars, arrows and timer up together, in UI pixels. Negative moves them down.", new AcceptableValueRange<float>(-200f, 200f)));
            TimerY = Config.Bind("Meditation Arrows", "Timer Height", -140f, new ConfigDescription("Height of the meditation timer bar relative to the crosshair centre, in UI pixels. It uses the same size as the arrows.", new AcceptableValueRange<float>(-400f, 400f)));
            ArrowScale = Config.Bind("Meditation Arrows", "Arrow Size", 0.5f, new ConfigDescription("Size of the meditation arrows compared with the game's own. 0.5 is half size.", new AcceptableValueRange<float>(0.2f, 2f)));
            SettingsPage.Add(this, Config, Log, "Seeker's petals and R cooldown around the crosshair.");
            try
            {
                var target = AccessTools.Method(typeof(CrosshairManager), "UpdateCrosshair");
                if (target == null) throw new Exception("CrosshairManager.UpdateCrosshair not found");
                new Harmony(Guid).Patch(target, null,
                    new HarmonyMethod(typeof(Plugin).GetMethod("AfterUpdateCrosshair", BindingFlags.NonPublic | BindingFlags.Static)));
                currentPrefab = AccessTools.Field(typeof(CrosshairManager), "currentCrosshairPrefab");
                // What failed in the last run is tried again in this one.
                Run.onRunStartGlobal += run => failed = false;
                Log.LogInfo("SeekerHud loaded.");
            }
            catch (Exception e)
            {
                Log.LogError("SeekerHud failed to start and is off: " + e);
            }
        }

        // A failure here must never break the game's own crosshair code.
        static void AfterUpdateCrosshair(CrosshairManager __instance)
        {
            // The game calls this every frame, so without the flag one error would repeat for the rest of the run.
            if (failed) return;
            try { Refresh(__instance); }
            catch (Exception e)
            {
                failed = true;
                Log.LogError("SeekerHud failed and is off for this run: " + e);
                if (overlay != null) overlay.Destroy();
                overlay = null;
            }
        }

        static void Refresh(CrosshairManager cm)
        {
            var rig = cm.cameraRigController;
            var body = rig ? rig.targetBody : null;
            var seekerController = body ? body.GetComponent<SeekerController>() : null;
            var cc = cm.crosshairController;

            if (!seekerController)
            {
                if (overlay != null) overlay.SetVisible(false);
                return;
            }

            // Arrows are not tied to the crosshair being visible: meditating can hide it.
            Arrows.Move(seekerController);

            // The crosshair is destroyed and replaced when you sprint or the skill set changes, so follow whichever is live.
            var prefab = currentPrefab != null ? currentPrefab.GetValue(cm) as GameObject : null;
            bool shown = cc && prefab && (ShowSprinting.Value || !body.isSprinting) && Visible(cc);
            if (!shown)
            {
                if (overlay != null) overlay.SetVisible(false);
                return;
            }

            if (overlay == null || !overlay.Root) overlay = new Overlay();
            overlay.Attach(cc.transform);
            // The game doesn't send other players' cooldowns, so while spectating a Seeker the bar would always read as ready.
            overlay.Update(Petals(body), Cooldown(body), Util.HasEffectiveAuthority(body.gameObject));
        }

        // True when the live crosshair is drawing something, so the overlay appears and disappears with it. The overlay is inside the
        // crosshair, so its own bars are left out, or they would keep themselves on.
        static bool Visible(CrosshairController cc)
        {
            var own = overlay != null && overlay.Root ? overlay.Root.transform : null;
            foreach (var g in cc.GetComponentsInChildren<Graphic>(false))
                if (g.enabled && g.color.a > 0.02f && !(own && g.transform.IsChildOf(own))) return true;
            return false;
        }

        static int Petals(CharacterBody body)
        {
            return body.master ? body.master.seekerChakraGate : 0;
        }

        // 0 when R is ready, up to 1 right after it is used.
        static float Cooldown(CharacterBody body)
        {
            var sl = body.skillLocator;
            if (!sl || !sl.special) return 0f;
            var s = sl.special;
            if (s.stock > 0 || s.CalculateFinalRechargeInterval() <= 0f) return 0f;
            return Mathf.Clamp01(s.cooldownRemaining / s.CalculateFinalRechargeInterval());
        }
    }

    // Petal dots and cooldown bars, parented to the live crosshair so they move with it.
    class Overlay
    {
        static Sprite pill;

        public readonly GameObject Root;
        readonly Image cooldownBack, cooldownFill, petalBack, petalFill;

        public Overlay()
        {
            Root = new GameObject("SeekerHudOverlay", typeof(RectTransform));
            if (!pill) pill = MakePill();
            cooldownBack = MakeBar("CooldownBack", new Color32(255, 255, 255, 70));
            cooldownFill = MakeBar("CooldownFill", new Color32(255, 255, 255, 235));
            petalBack = MakeBar("PetalBack", new Color32(255, 240, 150, 60));
            petalFill = MakeBar("PetalFill", new Color32(255, 240, 150, 255));
        }

        Image MakeBar(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(Root.transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = pill;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public void Attach(Transform crosshair)
        {
            if (Root.transform.parent == crosshair) return;
            Root.transform.SetParent(crosshair, false);
            var rt = (RectTransform)Root.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        public void SetVisible(bool on)
        {
            if (Root && Root.activeSelf != on) Root.SetActive(on);
        }

        public void Destroy()
        {
            if (Root) UnityEngine.Object.Destroy(Root);
        }

        // Everything is hidden at 7 petals, the maximum.
        public void Update(int petals, float cooldown, bool cooldownKnown)
        {
            bool full = petals >= 7;
            SetVisible(!full);
            if (full) return;

            // R cooldown: fills outward from the centre, mirrored left and right. Full means ready.
            Place(cooldownBack, cooldownFill, Plugin.ShowBars.Value && cooldownKnown, Plugin.BarLength.Value, Plugin.BarThickness.Value,
                Plugin.BarY.Value + Plugin.OffsetY.Value, 1f - cooldown);
            // Petals: a thinner bar that grows one seventh per petal.
            Place(petalBack, petalFill, Plugin.ShowPetals.Value, Plugin.PetalBarLength.Value, Plugin.PetalBarThickness.Value,
                Plugin.PetalBarY.Value + Plugin.OffsetY.Value, petals / 7f);
        }

        static void Place(Image back, Image fill, bool on, float length, float thickness, float y, float amount)
        {
            back.gameObject.SetActive(on);
            fill.gameObject.SetActive(on && amount > 0f);
            if (!on) return;
            // Sprite border is 8 units at 1x; scale it so the round end is exactly half the thickness, not squashed to a point.
            back.pixelsPerUnitMultiplier = fill.pixelsPerUnitMultiplier = 16f / thickness;
            back.rectTransform.sizeDelta = new Vector2(length, thickness);
            back.rectTransform.anchoredPosition = new Vector2(0f, y);
            fill.rectTransform.sizeDelta = new Vector2(length * Mathf.Clamp01(amount), thickness);
            fill.rectTransform.anchoredPosition = new Vector2(0f, y);
        }

        // A white rounded block that stretches without squashing its round ends.
        static Sprite MakePill()
        {
            const int n = 16;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - Mathf.Sqrt(dx * dx + dy * dy))));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(n / 2f, n / 2f, n / 2f, n / 2f));
        }
    }

    // The game's own meditation arrows, moved up under the crosshair and made smaller. Nothing is copied or hidden,
    // so the game keeps drawing and colouring them exactly as it does now.
    static class Arrows
    {
        static readonly FieldInfo locatorField = AccessTools.Field(typeof(EntityStates.Seeker.Meditate), "overlayInstanceChildLocator");
        static readonly FieldInfo namesField = typeof(EntityStates.Seeker.Meditate)
            .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(f => f.FieldType == typeof(string[]));
        static bool logged;

        public static void Move(SeekerController sc)
        {
            if (!Plugin.MoveArrows.Value || locatorField == null || namesField == null) return;
            var names = namesField.GetValue(null) as string[];
            if (names == null || names.Length == 0) return;

            // The arrows belong to the meditate state's own overlay, not Seeker's lotus overlay.
            ChildLocator loc = null;
            foreach (var esm in sc.GetComponents<EntityStateMachine>())
            {
                var meditate = esm.state as EntityStates.Seeker.Meditate;
                if (meditate != null) { loc = locatorField.GetValue(meditate) as ChildLocator; break; }
            }
            if (!loc) return;

            // Each arrow sits in a frame inside a shared row. Move the row, which is the overlay's top-level child.
            var top = loc.FindChild(names[0]);
            while (top && top.parent && top.parent != loc.transform) top = top.parent;
            var rt = top as RectTransform;
            if (!rt || rt == loc.transform) return;

            rt.anchoredPosition = new Vector2(0f, Plugin.ArrowY.Value + Plugin.OffsetY.Value);
            rt.localScale = Vector3.one * Plugin.ArrowScale.Value;

            // The timer bar goes under the arrows at the same scale.
            var timer = loc.transform.Find("MeditationTimerRoot") as RectTransform;
            if (timer)
            {
                timer.anchoredPosition = new Vector2(0f, Plugin.TimerY.Value + Plugin.OffsetY.Value);
                timer.localScale = Vector3.one * Plugin.ArrowScale.Value;
            }
            if (!logged) { logged = true; Plugin.Log.LogInfo("Meditation arrows moved: " + rt.name); }
        }
    }
}
