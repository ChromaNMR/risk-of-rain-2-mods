// What the host sees while End After Stage is on or the safety is off: a small box left of the HP bar, and,
// once sound files are added, a sound. Both are the host's only, because only the host runs RainCheck.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Path = System.IO.Path;

namespace RainCheck
{
    // Text boxes left of the HP bar, as tall as the "Lv:" row and the bar together, so they catch the eye.
    // They are children of the game's HUD, so they move with the HUD's scale and hide when the HUD does.
    static class StatusIcon
    {
        const float Gap = 8f;
        // Tune the colours here. Dark text on orange reads better than white, which is too low in contrast.
        static readonly Color AfterStageColour = new Color(1f, 0.55f, 0f, 1f);         // End After Stage on: orange
        static readonly Color AfterStageTextColour = new Color(0.08f, 0.08f, 0.08f, 1f);
        static readonly Color SafetyOffColour = new Color(0.75f, 0.05f, 0.05f, 0.95f);  // safety off: red
        static readonly Color SafetyOffTextColour = Color.white;

        static HUD builtFor;
        static GameObject afterStageBox;
        static GameObject safetyBox;
        static float afterStageShape, safetyShape;
        const float AfterStageText = 0.5f, SafetyText = 0.36f;       // text size against the height of its box
        static bool disabled;

        public static void Disable()
        {
            disabled = true;
            Destroy();
        }

        public static void Update()
        {
            if (disabled) return;
            bool inRun = NetworkServer.active && Run.instance;
            bool showAfterStage = inRun && CheckpointEnd.AfterStage;
            bool showSafety = inRun && CheckpointEnd.SafetyOff;
            var hud = HUD.readOnlyInstanceList.Count > 0 ? HUD.readOnlyInstanceList[0] : null;
            if (!hud || !hud.healthBar || (!showAfterStage && !showSafety))
            {
                if (afterStageBox) afterStageBox.SetActive(false);
                if (safetyBox) safetyBox.SetActive(false);
                return;
            }
            if (hud != builtFor || !afterStageBox || !safetyBox) Build(hud);

            afterStageBox.SetActive(showAfterStage);
            safetyBox.SetActive(showSafety);

            // Right to left from the HP bar's left edge, spanning from the top of the "Lv:" row to the bottom of the
            // bar: End After Stage nearest the bar, then the safety. Measured every
            // frame in the bar's parent space, so a HUD scale change or a row that moves is followed.
            var bar = (RectTransform)hud.healthBar.transform;
            var parent = bar.parent;
            Rect barRect = Bounds(bar, parent);
            float top = barRect.yMax;
            var levelRow = hud.levelText ? hud.levelText.transform as RectTransform : null;
            if (levelRow) top = Mathf.Max(top, Bounds(levelRow, parent).yMax);
            float height = top - barRect.yMin;
            // No level row found, or it is not above the bar: twice the bar's height, as the row normally is.
            if (height < barRect.height * 1.2f) height = barRect.height * 2f;
            if (height < 16f) height = 64f;
            float middle = barRect.yMin + height / 2f;
            float right = barRect.xMin - Gap;
            // Smaller when there isn't room for them between the bar and the edge of the screen, as with both showing.
            float wide = (showAfterStage ? afterStageShape * height + Gap : 0f) + (showSafety ? safetyShape * height + Gap : 0f), room = Room(hud, bar, barRect.width);
            if (wide > room) height *= room / wide;
            Place(afterStageBox, afterStageShape, height, middle, ref right);
            Place(safetyBox, safetyShape, height, middle, ref right);
        }

        static void Place(GameObject box, float shape, float height, float middle, ref float right)
        {
            if (!box.activeSelf) return;
            var rt = (RectTransform)box.transform;
            if (Mathf.Abs(rt.sizeDelta.y - height) > 0.5f)
            {
                rt.sizeDelta = new Vector2(height * shape, height);
                var text = rt.GetComponentInChildren<TextMeshProUGUI>(true);
                text.fontSize = height * (box == safetyBox ? SafetyText : AfterStageText);
            }
            rt.localPosition = new Vector3(right, middle, 0f);
            right -= rt.sizeDelta.x + Gap;
        }

        // The space left of the bar, in the bar's own units. Measured on the screen, because the HUD is tilted in 3D.
        static float Room(HUD hud, RectTransform bar, float barWidth)
        {
            var canvas = bar.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            bar.GetWorldCorners(corners);
            float left = RectTransformUtility.WorldToScreenPoint(camera, corners[0]).x, end = RectTransformUtility.WorldToScreenPoint(camera, corners[3]).x;
            // A little short of the edge, since the tilt makes things larger towards it.
            return end - left < 1f ? float.MaxValue : Mathf.Max(40f, left / (end - left) * barWidth * 0.88f);
        }

        // A rect's corners in another transform's local space.
        static Rect Bounds(RectTransform rt, Transform space)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector3 min = space.InverseTransformPoint(corners[0]), max = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        // A box's width against its height: square, unless its label needs more.
        static float Shape(GameObject box, float textShare)
        {
            var text = box.GetComponentInChildren<TextMeshProUGUI>(true);
            text.fontSize = 100f * textShare;
            return Mathf.Max(1f, text.GetPreferredValues(text.text).x / 100f + 0.24f);
        }

        static void Destroy()
        {
            if (afterStageBox) UnityEngine.Object.Destroy(afterStageBox);
            if (safetyBox) UnityEngine.Object.Destroy(safetyBox);
            afterStageBox = safetyBox = null;
            builtFor = null;
        }

        static void Build(HUD hud)
        {
            Destroy();
            builtFor = hud;
            var bar = (RectTransform)hud.healthBar.transform;
            var anyText = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.font);
            var font = anyText ? anyText.font : null;
            var parent = bar.parent;
            afterStageBox = MakeBox(parent, "RainCheckAfterStageIcon", "RC", AfterStageColour, AfterStageTextColour, font);
            safetyBox = MakeBox(parent, "RainCheckSafetyIcon", "ARMED", SafetyOffColour, SafetyOffTextColour, font);
            afterStageShape = Shape(afterStageBox, AfterStageText);
            safetyShape = Shape(safetyBox, SafetyText);
            Plugin.Log.LogInfo("Status icon: built beside the HP bar (bar " + bar.rect.size + " at " + bar.localPosition +
                               ", scale " + bar.localScale + ", level row " + (hud.levelText ? "found" : "missing") + ")");
        }

        // Text on a solid box. Update sizes it.
        static GameObject MakeBox(Transform parent, string name, string label, Color colour, Color textColour, TMP_FontAsset font)
        {
            const float height = 32f;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().ignoreLayout = true;   // in case the HUD lays out its children itself
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(1f, 0.5f);                       // positioned by its right edge, centred on the bar
            rt.sizeDelta = Vector2.zero;                            // so the first Update always sizes it
            var bg = go.AddComponent<Image>();
            bg.color = colour;
            bg.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(3f, 3f);
            trt.offsetMax = new Vector2(-3f, -3f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            if (font) text.font = font;
            text.text = label;
            text.color = textColour;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.lineSpacing = -20f;
            text.enableAutoSizing = false;
            text.fontSize = height * 0.5f;
            text.raycastTarget = false;
            go.SetActive(false);
            return go;
        }
    }

    // Dormant until sound files are added: plays <RainCheck plugin folder>/Sounds/<name>.wav if that file exists,
    // and does nothing otherwise. None ship yet. Untested in game: Risk of Rain 2 plays its own sound through
    // Wwise, so Unity's audio may need checking once a file is added.
    static class Sound
    {
        public const string Enabled = "Enabled";
        public const string Disabled = "Disabled";
        public const string SafetyOff = "Safety Off";
        public const string SafetyOn = "Safety On";

        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource source;
        static string folder;

        public static void Play(string name)
        {
            try
            {
                AudioClip clip;
                if (!clips.TryGetValue(name, out clip))
                {
                    clip = Load(name);
                    clips[name] = clip;     // a missing file is remembered too, so it is looked for once
                }
                if (!clip) return;
                if (!source)
                {
                    var go = new GameObject("RainCheckSound");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    source = go.AddComponent<AudioSource>();
                    source.spatialBlend = 0f;
                }
                source.PlayOneShot(clip);
            }
            catch (Exception e) { Plugin.Log.LogWarning("RainCheck sound '" + name + "' failed: " + e.Message); }
        }

        static AudioClip Load(string name)
        {
            if (folder == null)
                folder = Path.Combine(Path.GetDirectoryName(typeof(Sound).Assembly.Location), "Sounds");
            string path = Path.Combine(folder, name + ".wav");
            if (!File.Exists(path)) return null;
            var clip = ReadWav(File.ReadAllBytes(path), name);
            Plugin.Log.LogInfo("Sound loaded: " + path);
            return clip;
        }

        // 8, 16, 24 or 32 bit PCM, or 32 bit float, any channel count and rate.
        static AudioClip ReadWav(byte[] b, string name)
        {
            if (b.Length < 12 || Tag(b, 0) != "RIFF" || Tag(b, 8) != "WAVE") throw new InvalidDataException("not a WAV file");
            int format = 0, channels = 0, rate = 0, bits = 0, dataAt = -1, dataLength = 0;
            for (int i = 12; i + 8 <= b.Length; )
            {
                string id = Tag(b, i);
                int len = BitConverter.ToInt32(b, i + 4);
                int body = i + 8;
                // A broken file can say less than nothing, which would step back and read the same part forever.
                if (len < 0) throw new InvalidDataException("a part of the file has a broken length");
                if (id == "fmt ")
                {
                    format = BitConverter.ToUInt16(b, body);
                    channels = BitConverter.ToUInt16(b, body + 2);
                    rate = BitConverter.ToInt32(b, body + 4);
                    bits = BitConverter.ToUInt16(b, body + 14);
                    if (format == 0xFFFE && len >= 26) format = BitConverter.ToUInt16(b, body + 24);   // extensible
                }
                else if (id == "data") { dataAt = body; dataLength = Math.Min(len, b.Length - body); break; }
                i = body + len + (len & 1);
            }
            if (dataAt < 0 || channels < 1 || rate < 1) throw new InvalidDataException("no audio data");
            if (!(format == 1 && (bits == 8 || bits == 16 || bits == 24 || bits == 32)) && !(format == 3 && bits == 32))
                throw new InvalidDataException("unsupported WAV format " + format + ", " + bits + " bit");

            int step = bits / 8;
            int count = dataLength / step;
            var samples = new float[count];
            for (int n = 0, p = dataAt; n < count; n++, p += step)
            {
                switch (bits)
                {
                    case 8: samples[n] = (b[p] - 128) / 128f; break;
                    case 16: samples[n] = BitConverter.ToInt16(b, p) / 32768f; break;
                    case 24: samples[n] = ((b[p] << 8 | b[p + 1] << 16 | b[p + 2] << 24) >> 8) / 8388608f; break;
                    default: samples[n] = format == 3 ? BitConverter.ToSingle(b, p) : BitConverter.ToInt32(b, p) / 2147483648f; break;
                }
            }
            var clip = AudioClip.Create("RainCheck " + name, count / channels, channels, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static string Tag(byte[] b, int at) { return System.Text.Encoding.ASCII.GetString(b, at, 4); }
    }
}
