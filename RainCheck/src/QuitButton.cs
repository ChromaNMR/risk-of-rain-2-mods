// Quit, beside the lobby's Back: closes the game. The first press only arms it. It fills red and its letters roll over to Confirm,
// and the second press quits. Left alone it goes back to Quit by itself, and so it does at Escape or a press anywhere else.
// It is a copy of Back, so it has the look and sounds of the game's own buttons.
using System.Collections.Generic;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RainCheck
{
    class QuitButton : MonoBehaviour, ISelectHandler
    {
        // Tune it here. Times are in seconds.
        const float ArmedFor = 3f;              // how long it waits for the second press
        const float RedSeconds = 0.2f;          // the red filling it, from the left
        const float LetterSeconds = 0.15f;      // each letter rolling
        const float LetterGap = 0.028f;         // from one letter starting to the next
        const float ConfirmWait = 0.06f;        // Confirm's letters behind Quit's
        const float GlowSeconds = 0.25f;        // the red glow round it as it arms
        const float GlowReach = 14f;            // and how far out that starts
        static readonly Color Red = new Color(0.75f, 0.05f, 0.05f, 1f);         // as ARMED beside the health bar
        static readonly Color Glow = new Color(1f, 0.23f, 0.23f, 0.8f);

        const string Before = "Quit", After = "Confirm";
        const float Rim = 6.5f;                 // the outline of Back, which the red stays inside
        const float IconSize = 19f, IconWidth = 16.6f, IconGap = 7f, BarHeight = 3f, BarEdge = 2f;

        // All the letters take, the last of Confirm's being the last to land.
        static readonly float Length = ConfirmWait + (After.Length - 1) * LetterGap + LetterSeconds;

        class Letter
        {
            public RectTransform Rect;
            public float Delay;
            public bool Arriving;               // one of Confirm's
        }

        readonly List<Letter> letters = new List<Letter>();
        readonly List<TextMeshProUGUI> quit = new List<TextMeshProUGUI>(), confirm = new List<TextMeshProUGUI>();
        MPButton button;
        TMP_Text label;                         // Back's, for what the letters look like
        RectTransform inside, red, bar, glow, icon;
        Image glowImage;
        Vector2 laidOut;
        float clock, left, glowing, fontSize;
        TMP_FontAsset font;
        bool armed, quitting, linked;

        public bool Armed { get { return armed; } }
        public MPButton Button { get { return button; } }

        // parent: the row it shares with Back.
        public static QuitButton Create(HGButton back, RectTransform parent)
        {
            var glow = Ui.Box(parent, "Glow", 0f, 0f, 0f, 0f, Glow);
            var copy = LobbyPanel.CopyButton(back, parent, "Quit", () => { });
            var q = copy.gameObject.AddComponent<QuitButton>();
            q.button = copy;
            q.glowImage = glow;
            q.glow = glow.rectTransform;
            q.label = back.GetComponentInChildren<TMP_Text>(true);
            copy.GetComponentInChildren<TMP_Text>(true).text = "";      // the letters take its place
            LobbyPanel.OnClick(copy, q.Press);
            q.Build();
            return q;
        }

        // In the row, from its top left corner.
        public void Place(float x, float y, float width, float height)
        {
            var rt = (RectTransform)transform;
            var size = new Vector2(width, height);
            if (rt.sizeDelta == size && rt.anchoredPosition == new Vector2(x, -y)) return;
            rt.localRotation = Quaternion.identity;
            LobbyPanel.Place(rt, new Vector2(0f, 1f), x, y, width, height);
        }

        void Build()
        {
            // A Mask and not a RectMask2D, which cuts along the screen's own axes and this is tilted.
            var area = Ui.Box(transform, "RainCheck Inside", 0f, 0f, 10f, 10f, Color.white);
            area.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            inside = area.rectTransform;
            inside.anchorMin = Vector2.zero;
            inside.anchorMax = Vector2.one;
            inside.offsetMin = new Vector2(Rim, Rim);
            inside.offsetMax = new Vector2(-Rim, -Rim);
            red = Ui.Box(inside, "Red", 0f, 0f, 0f, 0f, Red).rectTransform;
            icon = Ui.Icon(inside, Icons.Eject, 0f, 0f, IconSize).rectTransform;
            letters.Add(new Letter { Rect = icon });
            for (int i = 0; i < Before.Length; i++) Add(quit, Before[i], (i + 1) * LetterGap, false);
            for (int i = 0; i < After.Length; i++) Add(confirm, After[i], ConfirmWait + i * LetterGap, true);
            bar = Ui.Box(inside, "Time Left", 0f, 0f, 0f, 0f, Color.white).rectTransform;
        }

        void Add(List<TextMeshProUGUI> word, char letter, float delay, bool arriving)
        {
            var words = Ui.Words(inside, letter.ToString(), 0f, 0f, 10f, 10f, 20f, Color.white);
            words.overflowMode = TextOverflowModes.Overflow;
            word.Add(words);
            letters.Add(new Letter { Rect = words.rectTransform, Delay = delay, Arriving = arriving });
        }

        // Again whenever the size changes, or the game changes how its buttons' words look, which it does a moment after making one.
        void LayOut()
        {
            if (!label) return;
            var size = inside.rect.size;
            if (size == laidOut && label.fontSize == fontSize && label.font == font) return;
            laidOut = size;
            fontSize = label.fontSize;
            font = label.font;
            float quitWidth = Width(quit, Before, fontSize), confirmWidth = Width(confirm, After, fontSize);
            Spread(quit, Before, fontSize, (size.x - IconWidth - IconGap - quitWidth) / 2f + IconWidth + IconGap);
            icon.anchoredPosition = new Vector2((size.x - IconWidth - IconGap - quitWidth) / 2f - (IconSize - IconWidth) / 2f, 0f);
            // The longer word, so it can have to be a little smaller.
            float fit = Mathf.Min(1f, (size.x - 6f) / confirmWidth);
            Spread(confirm, After, fontSize * fit, (size.x - confirmWidth * fit) / 2f);
        }

        float Width(List<TextMeshProUGUI> word, string text, float size)
        {
            foreach (var letter in word)
            {
                letter.font = label.font;
                letter.fontSharedMaterial = label.fontSharedMaterial;
                letter.fontStyle = label.fontStyle;
                letter.characterSpacing = label.characterSpacing;
                letter.fontSize = size;
            }
            return word[0].GetPreferredValues(text).x;
        }

        // Each letter where it stands in the whole word.
        void Spread(List<TextMeshProUGUI> word, string text, float size, float x)
        {
            Width(word, text, size);
            for (int i = 0; i < word.Count; i++)
            {
                float before = i == 0 ? 0f : word[0].GetPreferredValues(text.Substring(0, i)).x;
                word[i].rectTransform.anchoredPosition = new Vector2(x + before, 0f);
                word[i].rectTransform.sizeDelta = new Vector2(size * 1.5f, laidOut.y);
            }
        }

        void Press()
        {
            if (quitting) return;
            if (armed)
            {
                quitting = true;
                Plugin.Log.LogInfo("Lobby: quitting the game");
                RoR2.Console.instance.SubmitCmd((RoR2.NetworkUser)null, "quit", false);
                return;
            }
            armed = true;
            left = ArmedFor;
            glowing = GlowSeconds;
        }

        public void Disarm() { if (!quitting) armed = false; }

        void Update()
        {
            LayOut();
            Link();
            float step = LobbyCascade.Step;
            if (armed && !quitting)
            {
                left -= Time.unscaledDeltaTime;
                if (left <= 0f || Elsewhere()) armed = false;
            }
            clock = Mathf.MoveTowards(clock, armed ? Length : 0f, step);
            glowing = Mathf.Max(0f, glowing - step);
            Draw();
        }

        // At once, since the game takes a controller off any button that leads nowhere.
        public void OnSelect(BaseEventData e)
        {
            var strip = LobbyStatus.Button;
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = strip, selectOnUp = strip };
        }

        // How a controller gets here, which it can't to Back since B presses that: from the strip under Ready, and back again. Only
        // from there, or it would be in the way of moves between the lobby's own buttons, which look for whatever is nearest.
        void Link()
        {
            var events = button.eventSystem;
            var strip = LobbyStatus.Button;
            var on = events && events.currentInputSource == MPEventSystem.InputSource.Gamepad ? events.currentSelectedGameObject : null;
            if (on != gameObject && button.navigation.mode != Navigation.Mode.None) button.navigation = new Navigation { mode = Navigation.Mode.None };
            // The saves screen has moves of its own for the strip, while it is open.
            if (!strip || SavesScreen.InLobby) { linked = false; return; }
            bool onStrip = on == strip.gameObject;
            if (onStrip && strip.navigation.mode == Navigation.Mode.Automatic)
            {
                Selectable up = strip.FindSelectableOnUp(), down = strip.FindSelectableOnDown(), left = strip.FindSelectableOnLeft(), right = strip.FindSelectableOnRight();
                // To the right, unless that leads somewhere that up doesn't.
                bool free = !right || right == up;
                strip.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnLeft = left, selectOnRight = free ? button : right, selectOnDown = free || down ? down : button };
                linked = true;
            }
            else if (!onStrip && linked)
            {
                strip.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                linked = false;
            }
        }

        // A press of the mouse anywhere but on it, or a controller that has gone to another button.
        bool Elsewhere()
        {
            var events = button.eventSystem;
            if (!events) return false;
            if (events.currentInputSource == MPEventSystem.InputSource.Gamepad) return events.currentSelectedGameObject != gameObject;
            var input = events.currentInputModule ? events.currentInputModule.input : null;
            if (!input || !input.GetMouseButtonDown(0)) return false;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            return !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, input.mousePosition, canvas.worldCamera);
        }

        void Draw()
        {
            float width = laidOut.x, height = laidOut.y;
            red.sizeDelta = new Vector2(width * Ease(clock / RedSeconds), height);
            foreach (var l in letters)
            {
                float there = Ease((clock - l.Delay) / LetterSeconds);
                float y = l.Arriving ? (there - 1f) * height : there * height;
                if (l.Rect == icon) y -= (height - IconSize) / 2f;
                l.Rect.anchoredPosition = new Vector2(l.Rect.anchoredPosition.x, y);
            }
            bar.anchoredPosition = new Vector2(BarEdge, BarHeight + BarEdge - height);
            bar.sizeDelta = armed ? new Vector2((width - 2f * BarEdge) * Mathf.Clamp01(left / ArmedFor), BarHeight) : Vector2.zero;

            float on = glowing / GlowSeconds, reach = GlowReach * on;
            glowImage.enabled = on > 0f;
            if (on <= 0f) return;
            var mine = (RectTransform)transform;
            LobbyPanel.Place(glow, new Vector2(0f, 1f), mine.anchoredPosition.x - reach, -mine.anchoredPosition.y - reach, mine.sizeDelta.x + 2f * reach, mine.sizeDelta.y + 2f * reach);
            glowImage.color = new Color(Glow.r, Glow.g, Glow.b, Glow.a * on);
        }

        static float Ease(float t)
        {
            float rest = 1f - Mathf.Clamp01(t);
            return 1f - rest * rest * rest;
        }
    }
}
