// How what is in the lobby's dropdown, Default Friends and Lobby Setup comes and goes: it slides in from the right, from the top
// down, while the box still grows. Closing plays the same thing backwards, a little faster. It is the motion of the saves
// screen (Cascade.cs), so the two move alike side by side. PushDown moves the box itself.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    // Switched on only while something moves.
    class LobbyCascade : MonoBehaviour
    {
        // Tune the motion here, in seconds. Spread, PartSeconds, CloseSpeed and Shift are those in RainCheck's LobbyCascade.cs, so
        // change both. Opening takes PartsAt + Spread + PartSeconds in all.
        const float PartsAt = 0.12f;            // when the first part starts, once the box has room for it
        const float Spread = 0.22f;             // from the first part starting to the last
        const float PartSeconds = 0.2f;         // each part arriving
        public const float CloseSpeed = 1.5f;   // how much faster it closes than it opens
        const float AsideSpeed = 2.4f;          // and how much faster the dropdown's parts make way for a box over them
        const float FadeSeconds = 0.16f;        // a box over the dropdown fading in
        const float Shift = 30f;                // how far to the right a part starts

        const float Length = PartsAt + Spread + PartSeconds;

        class Piece
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Home, Delay;
        }

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<RectTransform> outline = new List<RectTransform>();
        CanvasGroup box;
        Mask mask;
        Cutout cutout;                      // null when the box has a fill of its own to cut to
        float clock, height;
        bool gathered, aside;

        // The box's height once it is open.
        public float Full;

        // The dropdown is showing under this one, in the same outline, so this one fades instead of growing from nothing.
        public bool Under;

        // Still on screen, but on its way out.
        public bool Closing { get; private set; }

        // Hides what is under it. Not in the last moments of closing.
        public bool Covers { get { return gameObject.activeInHierarchy && (!Closing || clock > FadeSeconds); } }

        // How long the box waits before it closes, so that it closes on parts that have begun to leave.
        public float LeavingFirst { get { return Closing ? Mathf.Max(0f, clock - PushDown.BoxSeconds) / CloseSpeed : 0f; } }

        // Unscaled, and no longer than a frame at 30 a second: the first frame is a slow one while a box is filled, and would
        // otherwise finish the motion before it was ever seen.
        public static float Step { get { return Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); } }

        public static LobbyCascade Add(GameObject root)
        {
            var c = root.AddComponent<LobbyCascade>();
            c.enabled = false;
            c.box = Group(root.transform);
            // What is in the box is cut off at its edge while that moves, and while the parts do, which slide further than their
            // margin. A Mask, since the panel is tilted. Not at rest, where it would cut the buttons' hover outlines.
            if (!root.GetComponent<Graphic>())
            {
                c.cutout = root.AddComponent<Cutout>();
                c.cutout.raycastTarget = false;
                c.cutout.enabled = false;
                foreach (Transform child in root.transform) if (IsOutline(child)) c.outline.Add((RectTransform)child);
            }
            c.mask = root.AddComponent<Mask>();
            c.mask.showMaskGraphic = !c.cutout;
            c.mask.enabled = false;
            return c;
        }

        // Once the box is switched on. One that was still closing turns round where it is.
        public void Open(float boxHeight)
        {
            if (!Closing) clock = 0f;
            Closing = aside = false;
            Begin();
            Stretch(boxHeight);
        }

        // Switches the box off when it is done.
        public void Close()
        {
            Closing = true;
            aside = false;
            Begin();
        }

        // Off at once, with no motion.
        public void Drop()
        {
            Closing = aside = false;
            enabled = false;
            gameObject.SetActive(false);
        }

        // Its parts make way for a box over it, and come back when that goes.
        public void Aside(bool on)
        {
            if (on == aside || Closing || !gameObject.activeInHierarchy) return;
            aside = on;
            Begin();
        }

        public void Remove()
        {
            Stretch(Full);
            Destroy(this);
            Destroy(mask);
            if (cutout) Destroy(cutout);
        }

        // The box as it is now, whatever height it will have. The dropdown's own layout would squeeze what is in it, so that one
        // keeps its size and only its outline and the cut move.
        public void Stretch(float boxHeight)
        {
            height = boxHeight;
            if (cutout)
            {
                cutout.Height = height;
                foreach (var part in outline) part.offsetMin = new Vector2(part.offsetMin.x, Full - height);
            }
            else
            {
                var rt = (RectTransform)transform;
                if (rt.sizeDelta.y != height) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            }
            Cut();
        }

        void Cut()
        {
            bool on = enabled || Mathf.Abs(height - Full) > 0.1f;
            if (mask.enabled == on) return;
            if (cutout) cutout.enabled = on;
            mask.enabled = on;
        }

        void Begin()
        {
            Settle();       // where each part belongs is only known once it is there
            box.blocksRaycasts = !Closing && !aside;
            enabled = true;
            Cut();
        }

        void OnEnable() { Canvas.willRenderCanvases += Apply; }

        void OnDisable()
        {
            Canvas.willRenderCanvases -= Apply;
            if (!mask) return;      // still being added
            Settle();
            Cut();
        }

        void Update()
        {
            if (Closing) clock = Mathf.MoveTowards(clock, 0f, Step * CloseSpeed);
            else if (aside) clock = Mathf.MoveTowards(clock, PartsAt, Step * AsideSpeed);
            else clock = Mathf.MoveTowards(clock, Length, Step);
            if (Closing && clock <= 0f && (Under || height <= 0f)) Drop();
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
            box.alpha = Under ? Mathf.Clamp01(clock / FadeSeconds) : 1f;
            foreach (var p in pieces)
            {
                // Making way, the top ones go first, since those of the box over them come in there first.
                float there = There(p.Delay);
                Place(p, aside ? Mathf.Min(there, There(Spread - p.Delay)) : there);
            }
        }

        float There(float delay)
        {
            float rest = 1f - Mathf.Clamp01((clock - PartsAt - delay) / PartSeconds);
            return 1f - rest * rest * rest;
        }

        // The box's own fill and outline, which its layout leaves alone.
        static bool IsOutline(Transform part)
        {
            var layout = part.GetComponent<LayoutElement>();
            return layout && layout.ignoreLayout;
        }

        // Every part in the box, by how far down it is. A list gives the rows in sight, and a part that only stacks others gives
        // those. A part made meanwhile, as when a player joins, is simply there.
        void Gather(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (!child.gameObject.activeSelf || IsOutline(child)) continue;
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
            float delay = Full > 0f ? Spread * Mathf.Clamp01(Down(part, 1) / Full) : 0f;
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

    // What a Mask cuts to: the top of a box, down to a height of its own.
    class Cutout : MaskableGraphic
    {
        float height;

        public float Height
        {
            set
            {
                if (height == value) return;
                height = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = GetPixelAdjustedRect();
            float bottom = r.yMax - height;
            mesh.AddVert(new Vector3(r.xMin, bottom), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, bottom), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
