// How RainCheck's screen comes and goes. Over the lobby, the lobby's own panels slide off the sides first. Two empty panels
// fade in once they are gone, so the two are never on screen together, and what is in them drops in from the top down.
// Closing plays the same thing backwards, a little faster.
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class Cascade : MonoBehaviour
    {
        // Tune the motion here, in seconds. Opening takes PartsAt + Spread + PartSeconds in all.
        const float LobbyOut = 0.2f;        // the lobby's panels leaving
        const float PanelSeconds = 0.08f;   // the empty panels fading in, once they have left
        const float PartsAt = 0.26f;        // when the first part starts
        const float Spread = 0.22f;         // from the first part starting to the last
        const float PartSeconds = 0.2f;     // each part arriving
        const float CloseSpeed = 1.5f;      // how much faster it closes than it opens
        // How far to the side a part starts. Less than a panel's margin, so it never shows outside its panel.
        public const float Shift = 30f;
        const float Clear = 200f;           // past the edge of the screen, for the Lobby tag, which sticks out of its panel

        const float Length = PartsAt + Spread + PartSeconds;

        // One of the lobby's own panels.
        class LobbyPanel
        {
            public UIJuice Juice;           // the game's own mover, off while this one has the panel
            public RectTransform Rect;
            public float Home, Far;         // where it belongs, and how far it goes
        }

        class Piece
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Home, From, Delay;
        }

        // The game's note of where a panel belongs, since the lobby may still be sliding it in.
        static readonly FieldInfo HomeField = AccessTools.Field(typeof(UIJuice), "originalPosition");
        static readonly List<LobbyPanel> lobby = new List<LobbyPanel>();
        static Cascade current;             // the one that has the lobby's panels, also while it closes

        RectTransform left, right;
        float height, clock;
        bool closing;
        readonly List<CanvasGroup> frames = new List<CanvasGroup>();
        readonly List<Piece> pieces = new List<Piece>();

        // After the panels are drawn. gameLeft, gameRight: the lobby's own, or null during a run.
        public static void Open(GameObject root, RectTransform left, RectTransform right, float height, RectTransform gameLeft, RectTransform gameRight)
        {
            float from = 0f;
            if (current && current.closing)
            {
                // Opened again before it had closed: carries on from where the lobby's panels are.
                from = Mathf.Min(current.clock, LobbyOut);
                current.gameObject.SetActive(false);
                Destroy(current.gameObject);
            }
            else
            {
                lobby.Clear();
                Take(gameLeft, -1f);
                Take(gameRight, 1f);
            }
            if (lobby.Count == 0) from = LobbyOut;      // nothing to wait for
            foreach (var p in lobby) if (p.Juice && p.Juice.canvasGroup) p.Juice.canvasGroup.blocksRaycasts = false;

            current = root.AddComponent<Cascade>();
            current.left = left;
            current.right = right;
            current.height = height;
            current.clock = from;
            current.Gather();
            current.Apply();
        }

        // Plays it backwards and then removes the screen.
        public static void Close(GameObject root)
        {
            var c = root.GetComponent<Cascade>();
            if (!c) { Destroy(root); Restore(); return; }
            // Takes no more clicks while it goes. The lobby takes them again at once.
            root.AddComponent<CanvasGroup>().blocksRaycasts = false;
            foreach (var p in lobby) if (p.Juice && p.Juice.canvasGroup) p.Juice.canvasGroup.blocksRaycasts = true;
            // Rows may have been made or scrolled since it opened. Where each belongs is only known once the old ones are there.
            foreach (var p in c.pieces) Place(p, 1f);
            c.Gather();
            c.Apply();
            c.closing = true;
            c.enabled = true;
        }

        // The lobby's panels straight back where they were, with no motion.
        public static void Restore()
        {
            foreach (var p in lobby)
            {
                if (!p.Rect) continue;
                p.Rect.anchoredPosition = new Vector2(p.Home, p.Rect.anchoredPosition.y);
                if (!p.Juice) continue;
                if (p.Juice.canvasGroup)
                {
                    p.Juice.canvasGroup.alpha = 1f;
                    p.Juice.canvasGroup.blocksRaycasts = true;
                }
                p.Juice.enabled = true;
            }
            lobby.Clear();
            current = null;
        }

        static void Take(RectTransform panel, float side)
        {
            var juice = panel ? panel.GetComponent<UIJuice>() : null;
            if (!juice) return;
            // The edge nearest the middle has to pass the edge of the screen, which is wider than the lobby on a wide monitor.
            var parent = panel.parent;
            var corners = new Vector3[4];
            ((RectTransform)panel.GetComponentInParent<Canvas>().rootCanvas.transform).GetWorldCorners(corners);
            float screen = Mathf.Abs(parent.InverseTransformPoint(side < 0f ? corners[0] : corners[2]).x);
            float inner = panel.localPosition.x + (side < 0f ? panel.rect.xMax : panel.rect.xMin) * panel.localScale.x;
            float home = HomeField != null && juice.panningRect == panel ? ((Vector2)HomeField.GetValue(juice)).x : panel.anchoredPosition.x;
            juice.enabled = false;
            lobby.Add(new LobbyPanel { Juice = juice, Rect = panel, Home = home, Far = side * (Mathf.Max(0f, screen - side * inner) + Clear) });
        }

        void Gather()
        {
            frames.Clear();
            pieces.Clear();
            Gather(left, 0f, -Shift);
            Gather(right, 0f, Shift);
        }

        // Everything in a panel, by how far down it is. A list gives the rows in sight, and a part that only holds others gives those.
        void Gather(Transform parent, float top, float from)
        {
            foreach (Transform child in parent)
            {
                var rect = (RectTransform)child;
                float y = top - rect.anchoredPosition.y;
                if (child.name == "Frame") frames.Add(Group(child));
                else if (child.name == "Settings" || child.name == "Details" || child.name == "Save") Gather(child, y, from);
                else if (child.GetComponent<ScrollRect>())
                {
                    var content = (RectTransform)child.GetChild(0);
                    foreach (Transform row in content)
                    {
                        var r = (RectTransform)row;
                        float at = y - content.anchoredPosition.y - r.anchoredPosition.y;
                        if (at < y + rect.rect.height && at + r.rect.height > y) Add(r, at, from);
                    }
                }
                else Add(rect, y, from);
            }
        }

        void Add(RectTransform rect, float y, float from)
        {
            pieces.Add(new Piece { Rect = rect, Group = Group(rect), Home = rect.anchoredPosition.x, From = from, Delay = Spread * Mathf.Clamp01(y / height) });
        }

        static CanvasGroup Group(Transform part)
        {
            var group = part.GetComponent<CanvasGroup>();
            return group ? group : part.gameObject.AddComponent<CanvasGroup>();
        }

        void Update()
        {
            clock = Mathf.MoveTowards(clock, closing ? 0f : Length, Ui.Step(1f) * (closing ? CloseSpeed : 1f));
            Apply();
            // With no lobby to bring back there is nothing left to see from LobbyOut down.
            if (closing && (clock <= 0f || lobby.Count == 0 && clock <= LobbyOut))
            {
                if (current == this) Restore();
                Destroy(gameObject);
                enabled = false;
            }
            else if (!closing && clock >= Length) enabled = false;
        }

        // A part drawn again meanwhile, as when another tab is picked, is simply there. The old one is gone and is skipped.
        void Apply()
        {
            float away = Mathf.Clamp01(clock / LobbyOut);
            foreach (var p in lobby)
            {
                if (!p.Rect) continue;
                p.Rect.anchoredPosition = new Vector2(p.Home + p.Far * away * away * away, p.Rect.anchoredPosition.y);
                if (p.Juice && p.Juice.canvasGroup) p.Juice.canvasGroup.alpha = away < 1f ? 1f : 0f;
            }
            foreach (var frame in frames) if (frame) frame.alpha = Mathf.Clamp01((clock - LobbyOut) / PanelSeconds);
            foreach (var p in pieces)
            {
                float rest = 1f - Mathf.Clamp01((clock - PartsAt - p.Delay) / PartSeconds);
                Place(p, 1f - rest * rest * rest);
            }
        }

        static void Place(Piece p, float there)
        {
            if (!p.Rect) return;
            p.Rect.anchoredPosition = new Vector2(p.Home + p.From * (1f - there), p.Rect.anchoredPosition.y);
            p.Group.alpha = there;
        }
    }

    // Fades one of the game's own lobby parts down while RainCheck's screen is open, and back up after. It takes no clicks
    // while it is down.
    class Dim : MonoBehaviour
    {
        const float Seconds = 0.2f;
        CanvasGroup group;
        float target;

        public static void Set(GameObject part, float alpha)
        {
            if (!part) return;
            var d = part.GetComponent<Dim>();
            if (!d)
            {
                if (alpha >= 1f) return;
                d = part.AddComponent<Dim>();
                d.group = part.GetComponent<CanvasGroup>();
                if (!d.group) d.group = part.AddComponent<CanvasGroup>();
            }
            d.target = alpha;
            // Not switched off with interactable: some of the game's own buttons throw when their group does that.
            d.group.blocksRaycasts = alpha >= 1f;
            d.enabled = true;
        }

        void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, Ui.Step(Seconds));
            if (group.alpha == target) enabled = false;
        }
    }
}
