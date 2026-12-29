// HAHAHA under the lobby box, as the difficulty bar in a run. It starts polite, gets ruder the longer somebody isn't ready, and always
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
            "It's The Big Green Button", "PRESS \"READY\"", "I WILL FIND YOU", "I'M COMING FOR YOU"
        };
        static readonly string[] aboutThem =
        {
            "Waiting For {0}", "Take Your Time, {0}", "Not That Much Time", "Any Day Now, {0}",
            "Did {0} Fall Asleep?", "WAKE UP, {0}", "I SEE {0}", "I'M COMING FOR {0}"
        };
        const int LongestName = 14;

        // Tune the look and the pace here. Sizes are in the bar's own units, but for Edge.
        const float StepSeconds = 4f, GlideSeconds = 0.6f;      // each line, and the slide to the next at the end of it
        const float Speed = 9f;         // units a second, once it is laughing
        const float Scale = 1.25f;      // of the game's bar. In a run it is 1.6, which runs off the bottom of the lobby
        const float TextSize = 12f, Beside = 9f, Narrowest = 50f;
        const float Edge = 5f;          // from the frame to the bar
        static readonly Color Panel = new Color(0.10f, 0.07f, 0.12f, 0.92f), Hatch = new Color(0.45f, 0.13f, 0.24f, 1f);   // the game's own hatch can't be seen on the lobby's black floor
        // The game's bar in a run. Before it is in one, its own size reads as nonsense.
        const float Across = 150f, Tall = 24f, HatchTall = 10f;

        class Part
        {
            public RectTransform Rect;
            public Image Back;
            public TextMeshProUGUI Words;
            public Color Colour;
            public float Middle;
        }

        // How a part looks: gone past, under the pointer, and still to come.
        struct Shade { public float Saturation, Value; public Color Label; }

        static readonly List<Part> parts = new List<Part>();
        static readonly Shade[] shades = new Shade[3];
        static RectTransform content, laughing;
        static float tile;              // from one HAHAHAHA to the next, so the scroll can loop
        static float view, lastAt;      // the bar's width, and where HAHAHA starts
        static RawImage gear;
        static float gearPerUnit, clock;
        static string written;

        // Fills `strip`, which has to be switched off so the game's own code in the copy never starts. Its height, or 0 when the game
        // has no such bar any more.
        public static float Build(RectTransform strip, float width)
        {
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
            view = (width - 2f * Edge) / Scale;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = new Vector3(Scale, Scale, Scale);
            rt.sizeDelta = new Vector2(view, Tall);
            rt.anchoredPosition3D = new Vector3(0f, Edge, 0f);

            content = bar.segmentContainer;
            for (int i = content.childCount - 1; i >= 0; i--) Object.DestroyImmediate(content.GetChild(i).gameObject);
            Fill(content);
            shades[0] = new Shade { Saturation = bar.pastSaturationMultiplier, Value = bar.pastValueMultiplier, Label = bar.pastLabelColor };
            shades[1] = new Shade { Saturation = bar.currentSaturationMultiplier, Value = bar.currentValueMultiplier, Label = bar.currentLabelColor };
            shades[2] = new Shade { Saturation = bar.upcomingSaturationMultiplier, Value = bar.upcomingValueMultiplier, Label = bar.upcomingLabelColor };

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
            gearPerUnit = bar.UVScaleToScrollX;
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
            return Edge + (Tall + HatchTall) * Scale + 3f;
        }

        // From the first line again.
        public static void Restart() { clock = 0f; }

        // Every frame while it shows. `you` is whether this screen's own player is the one everybody waits for.
        public static void Step(List<string> waiting, bool you)
        {
            string who = waiting.Count == 1 ? waiting[0] : waiting.Count + " Players";
            if (who.Length > LongestName) who = who.Substring(0, LongestName - 1).TrimEnd() + "...";
            string now = you ? "" : who;
            bool fresh = written != now;
            if (fresh) Write(you ? toYou : aboutThem, who);
            written = now;

            clock += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            int lines = parts.Count - 1, at = Mathf.Min(lines, Mathf.FloorToInt(clock / StepSeconds));
            float middle = parts[at].Middle, over = 0f;
            if (at < lines)
            {
                float glide = Mathf.SmoothStep(0f, 1f, (clock - at * StepSeconds - (StepSeconds - GlideSeconds)) / GlideSeconds);
                middle = Mathf.Lerp(middle, parts[at + 1].Middle, glide);
                if (glide > 0.5f) at++;
            }
            else over = (clock - lines * StepSeconds) * Speed;
            float moved = middle + over;
            content.anchoredPosition = new Vector2(view / 2f - moved, 0f);
            // One HAHAHAHA always stays behind the left edge, so there is never a gap there.
            laughing.anchoredPosition = new Vector2(lastAt + Mathf.Max(0, Mathf.FloorToInt(over / tile) - 1) * tile, 0f);

            float change = fresh ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * 10f);
            for (int i = 0; i < parts.Count; i++)
            {
                var shade = shades[i < at ? 0 : i == at ? 1 : 2];
                float hue, saturation, value;
                Color.RGBToHSV(parts[i].Colour, out hue, out saturation, out value);
                parts[i].Back.color = Color.Lerp(parts[i].Back.color, Color.HSVToRGB(hue, Mathf.Clamp01(saturation * shade.Saturation), Mathf.Clamp01(value * shade.Value)), change);
                parts[i].Words.color = Color.Lerp(parts[i].Words.color, shade.Label, change);
            }
            if (!gear) return;
            var uv = gear.uvRect;
            uv.x = Mathf.Repeat(Mathf.Sign(uv.width) * moved * gearPerUnit, 1f);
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
                parts[i].Middle = x + wide / 2f;
                x += wide;
            }
            lastAt = x;
            Column(parts[lines.Length].Rect, x, tile);
            parts[lines.Length].Middle = x + tile / 2f;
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
