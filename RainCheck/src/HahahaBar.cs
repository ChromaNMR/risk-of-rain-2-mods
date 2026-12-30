// HAHAHA over the Lobby title, as the difficulty bar in a run. It starts polite, gets ruder the longer somebody isn't ready, and always
// ends in the game's own HAHAHA. It is a copy of the game's bar, taken from the run's HUD before there is a run: the panel, the
// pointer, the hatching, the lettering and each difficulty's colour.
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    static class HahahaBar
    {
        // The lines, one for each difficulty before HAHAHA. {0} is who isn't ready.
        static readonly string[] toYou =
        {
            "Waiting On Your Go", "Can't Decide?", "Waiting. On. You.", "You There?",
            GreenButton, "PRESS \"READY\"", "I WILL FIND YOU", "I'M COMING FOR YOU"
        };
        static readonly string[] aboutThem =
        {
            "Waiting For {0}", "Take Your Time, {0}", "Not That Much Time", "Any Day Now, {0}",
            "Did {0} Fall Asleep?", "WAKE UP, {0}", "I SEE {0}", "I'M COMING FOR {0}"
        };
        const string GreenButton = "It's The Big Green Button";     // Ready flashes for this one
        const int LongestName = 14;

        // Tune the look and the pace here. Sizes are in the bar's own units, but for Edge.
        const float Seconds = 120f;     // from the start of the first line to the start of HAHAHA, at one steady speed, which HAHAHA then keeps
        const float HatchSpeed = 0.3f;  // the hatching over it, against the speed of the lines
        const float UnderReady = 1.25f; // the bar's scale under the lobby box, where the 1.6 it has in a run goes off the screen. Over the title it fills the height
        const float TextSize = 12f, Beside = 9f, Narrowest = 50f;
        const float Edge = 5f, Above = 3f;      // from the frame to the bar, and over the hatching
        static readonly Color Panel = new Color(0.10f, 0.07f, 0.12f, 0.92f), Hatch = new Color(0.45f, 0.13f, 0.24f, 1f);   // the game's own hatch can't be seen on the lobby's black floor
        // The game's bar in a run. Before it is in one, its own size reads as nonsense.
        const float Across = 150f, Tall = 24f, HatchTall = 10f;

        class Part
        {
            public RectTransform Rect;
            public Image Back;
            public TextMeshProUGUI Words;
            public Color Colour;
        }

        // How a part looks: gone past, under the pointer, and still to come.
        struct Shade { public float Saturation, Value; public Color Label; }

        static readonly List<Part> parts = new List<Part>();
        static readonly Shade[] shades = new Shade[3];
        static RectTransform content, laughing;
        static float tile;              // from one HAHAHAHA to the next, so the scroll can loop
        static float view, lastAt;      // the bar's width, and where HAHAHA starts
        static RawImage gear;
        static float gearWay, clock;
        // The game's own change from one part to the next: the new one flashes white, and the one before it fades.
        static AnimationCurve flash, fade;
        static float flashSeconds, fadeSeconds, since;
        static int current = -1, before = -1;
        static string written;

        // Whether the pointer is on the line about the Ready button.
        public static bool OnGreenButton { get; private set; }

        // Fills `strip`, which has to be switched off so the game's own code in the copy never starts. Its height, or 0 when the game
        // has no such bar any more. height: how tall it has to be, or 0 for as tall as it likes.
        public static float Build(RectTransform strip, float width, float height)
        {
            float scale = height > 0f ? (height - Edge - Above) / (Tall + HatchTall) : UnderReady;
            parts.Clear();
            gear = null;
            written = null;
            var run = GameModeCatalog.FindGameModePrefabComponent("ClassicRun");
            var original = run && run.uiPrefab ? run.uiPrefab.GetComponentInChildren<DifficultyBarController>(true) : null;
            if (!original || original.segmentDefs.Length < 2 || !original.segmentPrefab || !original.segmentContainer) return 0f;

            var panel = Child(strip, "Panel").gameObject.AddComponent<Image>();
            panel.color = Panel;
            panel.raycastTarget = false;
            Fill(panel.rectTransform);

            var made = Object.Instantiate(original.gameObject, strip, false);
            var bar = made.GetComponent<DifficultyBarController>();
            var rt = (RectTransform)made.transform;
            view = (width - 2f * Edge) / scale;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = new Vector3(scale, scale, scale);
            rt.sizeDelta = new Vector2(view, Tall);
            rt.anchoredPosition3D = new Vector3(0f, Edge, 0f);

            content = bar.segmentContainer;
            for (int i = content.childCount - 1; i >= 0; i--) Object.DestroyImmediate(content.GetChild(i).gameObject);
            Fill(content);
            shades[0] = new Shade { Saturation = bar.pastSaturationMultiplier, Value = bar.pastValueMultiplier, Label = bar.pastLabelColor };
            shades[1] = new Shade { Saturation = bar.currentSaturationMultiplier, Value = bar.currentValueMultiplier, Label = bar.currentLabelColor };
            shades[2] = new Shade { Saturation = bar.upcomingSaturationMultiplier, Value = bar.upcomingValueMultiplier, Label = bar.upcomingLabelColor };

            flash = bar.flashAnimationCurve;
            fade = bar.fadeAnimationCurve;
            flashSeconds = Mathf.Max(0.01f, bar.flashAnimationDuration);
            fadeSeconds = Mathf.Max(0.01f, bar.fadeAnimationDuration);

            // The game's own colours, spread over the lines should there ever be more or fewer of them.
            var last = bar.segmentDefs[bar.segmentDefs.Length - 1];
            int colours = bar.segmentDefs.Length - 1;
            for (int i = 0; i < toYou.Length; i++)
                parts.Add(MakePart(bar, bar.segmentDefs[Mathf.Min(i * colours / toYou.Length, colours - 1)].color));

            // The last one's colour fades out along it, and HAHAHA goes on for ever after that.
            tile = Mathf.Max(20f, bar.elementWidth);
            var end = MakePart(bar, last.color);
            if (bar.finalSegmentSprite) end.Back.sprite = bar.finalSegmentSprite;
            parts.Add(end);
            laughing = Child(content, "Laughing");
            Column(laughing, 0f, 0f);
            int count = Mathf.CeilToInt(view / tile) + 3;
            for (int i = 0; i < count; i++)
            {
                var one = Object.Instantiate(end.Words.gameObject, laughing, false).GetComponent<TextMeshProUGUI>();
                one.alignment = TextAlignmentOptions.MidlineLeft;
                one.enableAutoSizing = true;
                one.color = bar.currentLabelColor;
                one.text = Language.GetString(last.token);
                Column(one.rectTransform, i * tile, tile);
            }
            end.Words.gameObject.SetActive(false);

            // The run's clock has a strip too, and that one isn't in the copy.
            foreach (var image in made.GetComponentsInChildren<RawImage>(true))
                if (System.Array.IndexOf(bar.wormGearImages, image) >= 0) gear = image;
            gearWay = Mathf.Sign(bar.UVScaleToScrollX);
            if (gear)
            {
                gear.color = Hatch;
                var uv = gear.uvRect;
                uv.width *= view / Across;     // as wide a hatch as in a run, only more of it
                gear.uvRect = uv;
            }

            foreach (var extra in made.GetComponentsInChildren<HudElement>(true)) Object.DestroyImmediate(extra.gameObject);
            Object.DestroyImmediate(bar);
            // The corners round the game's timer.
            var corners = run.uiPrefab.GetComponentsInChildren<Image>(true).FirstOrDefault(q => q.name == "OutlineImage");
            if (corners)
            {
                var frame = Object.Instantiate(corners.gameObject, strip, false);
                frame.SetActive(true);
                frame.transform.localScale = Vector3.one;
                frame.GetComponent<Image>().raycastTarget = false;
                Fill((RectTransform)frame.transform);
            }
            foreach (var child in strip.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = strip.gameObject.layer;
            return Edge + (Tall + HatchTall) * scale + Above;
        }

        // From the first line again.
        public static void Restart() { clock = 0f; current = -1; }

        // Every frame while it shows. `you` is whether this screen's own player is the one everybody waits for.
        public static void Step(List<string> waiting, bool you)
        {
            string who = waiting.Count == 1 ? waiting[0] : waiting.Count + " Players";
            if (who.Length > LongestName) who = who.Substring(0, LongestName - 1).TrimEnd() + "...";
            string now = you ? "" : who;
            bool fresh = written != now;
            if (fresh) { Write(you ? toYou : aboutThem, who); current = -1; }
            written = now;

            float passed = Mathf.Min(Time.unscaledDeltaTime, 0.1f);     // so a hitch doesn't make it jump
            clock += passed;
            since += passed;
            int at = parts.Count - 1;
            float moved = clock * lastAt / Seconds, over = Mathf.Max(0f, moved - view / 2f - lastAt);
            while (at > 0 && moved < parts[at].Rect.anchoredPosition.x) at--;
            content.anchoredPosition = new Vector2(view / 2f - moved, 0f);
            // Each HAHAHAHA that has gone off the left goes round to the right.
            laughing.anchoredPosition = new Vector2(lastAt + Mathf.FloorToInt(over / tile) * tile, 0f);
            OnGreenButton = you && at < toYou.Length && toYou[at] == GreenButton;

            // Nothing flashes when the bar has only just come up or been written again.
            if (at != current) { before = current; current = at; since = before < 0 ? flashSeconds + fadeSeconds : 0f; }
            for (int i = 0; i < parts.Count; i++)
            {
                var shade = shades[i < at ? 0 : i == at ? 1 : 2];
                float hue, saturation, value;
                Color.RGBToHSV(parts[i].Colour, out hue, out saturation, out value);
                var colour = Color.HSVToRGB(hue, Mathf.Clamp01(saturation * shade.Saturation), Mathf.Clamp01(value * shade.Value));
                if (i == at) colour = Color.Lerp(colour, Color.white, flash.Evaluate(Mathf.Clamp01(since / flashSeconds)));
                else if (i == before && i < at) colour = Color.Lerp(parts[i].Colour, colour, fade.Evaluate(Mathf.Clamp01(since / fadeSeconds)));
                parts[i].Back.color = colour;
                parts[i].Words.color = shade.Label;
            }
            if (!gear) return;
            var uv = gear.uvRect;
            uv.x = Mathf.Repeat(moved * HatchSpeed * gearWay * uv.width / view, 1f);
            gear.uvRect = uv;
        }

        // Each part is as wide as its line, so none has to shrink to fit.
        static void Write(string[] lines, string who)
        {
            float x = 0f;
            for (int i = 0; i < lines.Length; i++)
            {
                var words = parts[i].Words;
                words.text = lines[i].Replace("{0}", lines[i] == lines[i].ToUpperInvariant() ? who.ToUpper() : who);
                float wide = Mathf.Max(Narrowest, words.GetPreferredValues(words.text, 10000f, 0f).x + 2f * Beside);
                Column(parts[i].Rect, x, wide);
                x += wide;
            }
            lastAt = x;
            Column(parts[lines.Length].Rect, x, tile);
        }

        static Part MakePart(DifficultyBarController bar, Color colour)
        {
            var go = Object.Instantiate(bar.segmentPrefab, content, false);
            go.SetActive(true);
            var part = new Part { Rect = (RectTransform)go.transform, Back = go.GetComponent<Image>(), Words = go.GetComponentInChildren<TextMeshProUGUI>(true), Colour = colour };
            var translated = part.Words.GetComponent<LanguageTextMeshController>();
            if (translated) Object.DestroyImmediate(translated);
            part.Words.gameObject.SetActive(true);
            part.Words.richText = false;
            part.Words.enableWordWrapping = false;
            part.Words.overflowMode = TextOverflowModes.Overflow;
            part.Words.alignment = TextAlignmentOptions.Midline;
            part.Words.enableAutoSizing = false;
            part.Words.fontSize = TextSize;
            Fill(part.Words.rectTransform);
            return part;
        }

        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // As tall as what it is in, from `x` along it.
        static void Column(RectTransform rt, float x, float wide)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(wide, 0f);
            rt.anchoredPosition = new Vector2(x, 0f);
        }

        static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
