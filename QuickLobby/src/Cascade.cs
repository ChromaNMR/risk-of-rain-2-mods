// How the lobby's dropdown, Default Friends and Lobby Setup come and go: the empty box fades in, then what is in it slides in from
// the right, from the top down. Closing plays the same thing backwards, a little faster. It is the motion of RainCheck's own
// screen, so the two mods move alike side by side.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    // Switched on only while something moves.
    class Cascade : MonoBehaviour
    {
        // Tune the motion here, in seconds. The numbers are those in RainCheck's Cascade.cs, less the 0.2 it waits for the lobby's
        // panels to leave, so change both. Opening takes PartsAt + Spread + PartSeconds in all.
        const float PanelSeconds = 0.08f;   // the empty box fading in
        const float PartsAt = 0.06f;        // when the first part starts
        const float Spread = 0.22f;         // from the first part starting to the last
        const float PartSeconds = 0.2f;     // each part arriving
        const float CloseSpeed = 1.5f;      // how much faster it closes than it opens
        const float Shift = 30f;            // how far to the right a part starts

        const float Length = PartsAt + Spread + PartSeconds;

        class Piece
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Home, Delay;
        }

        readonly List<Piece> pieces = new List<Piece>();
        CanvasGroup box;
        Mask mask;
        Image cutout;                       // null when the box has a picture of its own to cut to
        float clock;
        bool gathered;

        // Still on screen, but on its way out.
        public bool Closing { get; private set; }

        public static Cascade Add(GameObject box)
        {
            var c = box.AddComponent<Cascade>();
            c.enabled = false;
            c.box = Group(box.transform);
            // The parts reach closer to the edge than they slide, so they are cut off there. A Mask, since the panel is tilted, and
            // only while they move, so it never cuts a button's hover outline.
            if (!box.GetComponent<Graphic>())
            {
                c.cutout = box.AddComponent<Image>();
                c.cutout.raycastTarget = false;
                c.cutout.enabled = false;
            }
            c.mask = box.AddComponent<Mask>();
            c.mask.showMaskGraphic = !c.cutout;
            c.mask.enabled = false;
            return c;
        }

        // Once the box is switched on. One that was still closing turns round where it is.
        public void Open()
        {
            if (!Closing) clock = 0f;
            Closing = false;
            Begin();
        }

        // Switches the box off when it is done.
        public void Close()
        {
            Closing = true;
            Begin();
        }

        // Off at once, with no motion.
        public void Drop()
        {
            Closing = false;
            gameObject.SetActive(false);
        }

        public void Remove()
        {
            Destroy(this);
            Destroy(mask);
            if (cutout) Destroy(cutout);
        }

        void Begin()
        {
            Settle();       // where each part belongs is only known once it is there
            box.blocksRaycasts = !Closing;
            Cut(true);
            enabled = true;
        }

        void OnEnable() { Canvas.willRenderCanvases += Apply; }

        void OnDisable()
        {
            Canvas.willRenderCanvases -= Apply;
            if (!mask) return;      // still being added
            Settle();
            Cut(false);
        }

        // Unscaled, and no step is longer than a frame at 30 a second: the first frame is a slow one while a box is filled, and
        // would otherwise finish it before it was ever seen.
        void Update()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            clock = Mathf.MoveTowards(clock, Closing ? 0f : Length, Closing ? step * CloseSpeed : step);
            if (Closing && clock <= 0f) { Drop(); enabled = false; }
            else if (!Closing && clock >= Length) enabled = false;
        }

        // Just before drawing, after the game's layout has run, which puts its own buttons back in place whenever one changes.
        void Apply()
        {
            if (!gathered)
            {
                gathered = true;
                Gather(transform);
            }
            box.alpha = Mathf.Clamp01(clock / PanelSeconds);
            foreach (var p in pieces)
            {
                float rest = 1f - Mathf.Clamp01((clock - PartsAt - p.Delay) / PartSeconds);
                Place(p, 1f - rest * rest * rest);
            }
        }

        // Every part in the box, by how far down it is. A list gives the rows in sight, and a part that only stacks others gives
        // those. A part made meanwhile, as when a player joins, is simply there.
        void Gather(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (!child.gameObject.activeSelf) continue;
                var layout = child.GetComponent<LayoutElement>();
                if (layout && layout.ignoreLayout) continue;        // the box's own fill and outline
                var scroll = child.GetComponent<ScrollRect>();
                if (scroll)
                {
                    float top = Down(child, 1), bottom = Down(child, 0);
                    foreach (Transform row in scroll.content)
                        if (row.gameObject.activeSelf && Down(row, 1) < bottom && Down(row, 0) > top) Add(row);
                }
                else if (child.GetComponent<VerticalLayoutGroup>()) Gather(child);
                else Add(child);
            }
        }

        void Add(Transform part)
        {
            var rect = (RectTransform)part;
            float height = ((RectTransform)transform).rect.height;
            float delay = height > 0f ? Spread * Mathf.Clamp01(Down(part, 1) / height) : 0f;
            pieces.Add(new Piece { Rect = rect, Group = Group(part), Home = rect.anchoredPosition.x, Delay = delay });
        }

        static readonly Vector3[] corners = new Vector3[4];

        // How far below the top of the box a part's top left corner (1) or bottom left one (0) is.
        float Down(Transform part, int corner)
        {
            ((RectTransform)part).GetWorldCorners(corners);
            return ((RectTransform)transform).rect.yMax - transform.InverseTransformPoint(corners[corner]).y;
        }

        void Settle()
        {
            foreach (var p in pieces) Place(p, 1f);
            pieces.Clear();
            gathered = false;
            box.alpha = 1f;
            box.blocksRaycasts = true;
        }

        void Cut(bool on)
        {
            if (cutout) cutout.enabled = on;
            mask.enabled = on;
        }

        static void Place(Piece p, float there)
        {
            if (!p.Rect) return;
            p.Rect.anchoredPosition = new Vector2(p.Home + Shift * (1f - there), p.Rect.anchoredPosition.y);
            p.Group.alpha = there;
        }

        static CanvasGroup Group(Transform part)
        {
            var group = part.GetComponent<CanvasGroup>();
            return group ? group : part.gameObject.AddComponent<CanvasGroup>();
        }
    }
}
