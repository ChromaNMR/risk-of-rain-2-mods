// A box in the HUD whose parts slide in from the right, top first, and slide out the same way backwards, or stay still while it rolls
// open over them. The box grows and shrinks with them. It moves the way RainCheck's lobby does, so the mods look like they belong together, only quicker, because it opens in
// the middle of a fight.
// Compiled into each mod that uses it, so no mod needs another to be installed.
using System;
using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaShared
{
    // Tune the motion here, in seconds.
    static class Motion
    {
        public const float PartsAt = 0.09f;         // when the first part starts, once the box has room for it
        public const float Spread = 0.16f;          // from the first part starting to the last
        public const float PartSeconds = 0.15f;     // each part arriving
        public const float BoxSeconds = 0.25f;      // the box growing
        public const float CloseSpeed = 1.5f;       // how much faster it closes than it opens
        public const float LeavingFirst = 0.1f;     // how long a shrinking box waits for the parts that leave
        public const float Shift = 30f;             // how far to the right a part starts, in HUD units

        // Unscaled, so it still moves while the game is paused. Capped, so a slow frame doesn't skip the motion.
        public static float Step { get { return Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); } }

        // 0 to 1 becomes fast at first and slow at the end.
        public static float Ease(float there) { float rest = 1f - there; return 1f - rest * rest * rest; }

        // Moves a part's 0 to 1 towards being there or gone, after its wait.
        public static void Move(ref float there, ref float delay, bool leaving, float step)
        {
            if (delay > 0f) { delay -= step; return; }
            there = leaving ? Mathf.Max(0f, there - step * CloseSpeed / PartSeconds) : Mathf.Min(1f, there + step / PartSeconds);
        }
    }

    // A number on its way to another, slow at both ends.
    class Glide
    {
        float from, startSpeed, speed, clock, seconds, wait;

        public float Value { get; private set; }
        public float Target { get; private set; }
        public bool Moving { get; private set; }

        public Glide(float value) { Set(value); }

        public void Set(float value)
        {
            Value = Target = value;
            speed = 0f;
            Moving = false;
        }

        // wait: before it sets off. Being sent where it is already going changes nothing.
        public void To(float target, float seconds, float wait)
        {
            if (target == Target) return;
            Target = target;
            from = Value;
            startSpeed = wait > 0f ? 0f : speed;    // carries on at the speed it had, so a change halfway doesn't jolt it
            this.seconds = seconds;
            this.wait = wait;
            clock = 0f;
            Moving = true;
        }

        public void Step(float step)
        {
            if (!Moving) return;
            if (wait > 0f) { wait -= step; speed = 0f; return; }
            clock += step;
            float s = Mathf.Clamp01(clock / seconds), s2 = s * s, s3 = s2 * s;
            Value = (2f * s3 - 3f * s2 + 1f) * from + (s3 - 2f * s2 + s) * seconds * startSpeed + (3f * s2 - 2f * s3) * Target;
            speed = ((6f * s2 - 6f * s) * (from - Target) + (3f * s2 - 4f * s + 1f) * seconds * startSpeed) / seconds;
            if (s >= 1f) Set(Target);
        }
    }

    // Not every mod uses all of these.
#pragma warning disable 649

    // One thing in a box. Whoever puts it there fills `Rect` while `Holds` is empty, and keeps what it needs again in it.
    class SlidePart
    {
        public string Key;
        public RectTransform Rect;
        public object Holds;
        public Action<SlidePart> Resized;   // called when its size changes, for parts that lay themselves out
        public bool Still;                  // doesn't slide: the box rolls open over it instead
        public bool RollsShut;              // goes by sinking out of the bottom of the box
        public bool GoesFirst;              // doesn't wait for its turn to leave

        internal CanvasGroup Group;
        internal readonly Glide X = new Glide(0f), Y = new Glide(0f), W = new Glide(0f), H = new Glide(0f);
        internal float AtX, AtY, Wide, Tall, There, Delay;
        internal bool Leaving = true, Placed, Drawn;

        public float Width { get { return W.Value; } }
        public float Height { get { return H.Value; } }
        internal bool Moving { get { return X.Moving || Y.Moving || W.Moving || H.Moving; } }
    }

#pragma warning restore 649

    // Fill it with Begin, a Put for each part and End, each time what it shows changes. Then Step it every frame.
    class SlideBox
    {
        public readonly RectTransform Rect;
        public readonly Image Back;
        public readonly Glide Height = new Glide(0f), Width = new Glide(0f);
        public float Shift = Motion.Shift;      // in the box's own units
        public bool Rolls = false;              // opens and shuts straight over its parts, with none of them sliding

        readonly Dictionary<string, SlidePart> parts = new Dictionary<string, SlidePart>();
        readonly List<SlidePart> gone = new List<SlidePart>();
        bool stale = true;

        public SlideBox(string name, Transform parent, Color back)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            Rect = (RectTransform)go.transform;
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0f, 1f);
            Back = go.AddComponent<Image>();
            // Unity skips drawing what is fully see-through, and the mask with it.
            Back.color = back.a > 0f ? back : Color.white;
            Back.raycastTarget = false;
            // Not RectMask2D, which cuts along the screen's own axes and would cut a tilted box crooked.
            go.AddComponent<Mask>().showMaskGraphic = back.a > 0f;
        }

        public bool Moving { get; private set; }
        public bool Shown { get { return Height.Value >= 0.5f || Height.Target >= 0.5f; } }

        public void Begin()
        {
            foreach (var part in parts.Values) part.Placed = false;
        }

        // `key` says which part it is, so one that was there already moves to its new place. `y` counts down from the top.
        public SlidePart Put(string key, float x, float y, float width, float height)
        {
            SlidePart part;
            if (!parts.TryGetValue(key, out part))
            {
                var go = new GameObject(key, typeof(RectTransform), typeof(CanvasGroup));
                go.layer = Rect.gameObject.layer;
                go.transform.SetParent(Rect, false);
                part = new SlidePart { Key = key, Rect = (RectTransform)go.transform, Group = go.GetComponent<CanvasGroup>() };
                part.Rect.anchorMin = part.Rect.anchorMax = part.Rect.pivot = new Vector2(0f, 1f);
                parts.Add(key, part);
            }
            part.Placed = true;
            part.AtX = x;
            part.AtY = y;
            part.Wide = width;
            part.Tall = height;
            return part;
        }

        // now: jumps there without moving. wait: before anything that was there already sets off. late: how much later than usual new
        // parts arrive, for when they take the place of what is still leaving.
        public void End(float height, float width, bool now, float wait = 0f, float late = 0f)
        {
            // Nothing to see yet, so there is nothing to move from.
            bool closed = !Shown;
            if (Rolls) foreach (var part in parts.Values) part.Still = closed || height <= 0f;
            float was = Mathf.Max(Height.Target, 1f), span = Mathf.Max(height, 1f);
            bool leaving = false;
            foreach (var part in parts.Values) if (!part.Placed && !part.Leaving && !part.Still) leaving = true;
            bool shrinks = height < Height.Target - 0.5f;
            float seconds = shrinks ? Motion.BoxSeconds / Motion.CloseSpeed : Motion.BoxSeconds;
            if (wait <= 0f && shrinks && leaving) wait = Motion.LeavingFirst;

            Go(Height, height, seconds, wait, now);
            if (height > 0f || now) Go(Width, width, seconds, wait, now || closed);
            foreach (var part in parts.Values)
            {
                if (!part.Placed)
                {
                    if (part.Leaving) continue;
                    part.Leaving = true;
                    // The last to arrive is the first to go.
                    part.Delay = part.GoesFirst ? 0f : Motion.Spread * (1f - Mathf.Clamp01(part.Y.Value / was)) / Motion.CloseSpeed;
                    if (now) part.There = 0f;
                    continue;
                }
                bool arrives = part.Leaving && part.There <= 0f;
                if (part.Leaving)
                {
                    part.Leaving = false;
                    part.Delay = now ? 0f : late + Motion.PartsAt + Motion.Spread * Mathf.Clamp01(part.AtY / span);
                }
                if (now || part.Still) { part.There = 1f; part.Delay = 0f; }
                Go(part.X, part.AtX, seconds, wait, now || arrives);
                Go(part.Y, part.AtY, seconds, wait, now || arrives);
                Go(part.W, part.Wide, seconds, wait, now || arrives);
                Go(part.H, part.Tall, seconds, wait, now || arrives);
            }
            stale = true;
        }

        static void Go(Glide glide, float to, float seconds, float wait, bool now)
        {
            if (now) glide.Set(to); else glide.To(to, seconds, wait);
        }

        // Costs nothing while the box is at rest.
        public void Step(float step)
        {
            if (!stale && !Moving) return;
            stale = false;
            Height.Step(step);
            Width.Step(step);
            Moving = Height.Moving || Width.Moving;
            foreach (var part in parts.Values)
            {
                part.X.Step(step);
                part.Y.Step(step);
                part.W.Step(step);
                part.H.Step(step);
                // What the box rolls over stays until the box is shut.
                if (part.Still && part.Leaving) { if (!Height.Moving) part.There = 0f; }
                else if (part.There != (part.Leaving ? 0f : 1f)) Motion.Move(ref part.There, ref part.Delay, part.Leaving, step);
                if (part.Moving || part.There != (part.Leaving ? 0f : 1f)) Moving = true;
                if (part.Leaving && part.There <= 0f) gone.Add(part); else Draw(part);
            }
            foreach (var part in gone)
            {
                parts.Remove(part.Key);
                UnityEngine.Object.Destroy(part.Rect.gameObject);
            }
            gone.Clear();

            Rect.sizeDelta = new Vector2(Width.Value, Mathf.Max(0f, Height.Value));
            bool shown = Shown;
            if (Rect.gameObject.activeSelf != shown) Rect.gameObject.SetActive(shown);
        }

        void Draw(SlidePart part)
        {
            float there = Motion.Ease(part.There), x = part.X.Value, y = part.Y.Value;
            if (part.RollsShut && part.Leaving) y += (1f - there) * part.H.Value;
            else x += Shift * (1f - there);
            part.Rect.anchoredPosition = new Vector2(x, -y);
            part.Group.alpha = part.RollsShut && part.Leaving ? 1f : there;
            part.Group.blocksRaycasts = !part.Leaving;
            var size = new Vector2(part.W.Value, part.H.Value);
            if (part.Rect.sizeDelta == size && part.Drawn) return;
            part.Rect.sizeDelta = size;
            part.Drawn = true;
            if (part.Resized != null) part.Resized(part);
        }
    }

    // Something the mouse can press. It lights up under the mouse and makes the game's own sounds.
    class Press : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        Graphic face;
        Color rest, over;
        bool on;
        public Action Pressed;
        public Action<bool> Hovered = null;

        // `face` takes the mouse, so it has to cover the whole of what can be pressed.
        public static Press On(Graphic face, Color rest, Color over, Action pressed)
        {
            var press = face.GetComponent<Press>() ?? face.gameObject.AddComponent<Press>();
            face.raycastTarget = true;
            press.face = face;
            press.Pressed = pressed;
            press.Colours(rest, over);
            return press;
        }

        public void Colours(Color rest, Color over)
        {
            this.rest = rest;
            this.over = over;
            face.color = on ? over : rest;
        }

        public void OnPointerEnter(PointerEventData e) { Hover(true); if (Pressed != null) Sound("Play_UI_menuHover"); }
        public void OnPointerExit(PointerEventData e) { Hover(false); }
        void OnDisable() { if (on) Hover(false); }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || Pressed == null) return;
            Sound("Play_UI_menuClick");
            Pressed();
        }

        void Hover(bool now)
        {
            on = now;
            if (face) face.color = on ? over : rest;
            if (Hovered != null) Hovered(now);
        }

        static void Sound(string name)
        {
            if (RoR2Application.instance) Util.PlaySound(name, RoR2Application.instance.gameObject);
        }
    }

    // The arrow at the end of a title: down while what is under it shows, sideways while that is folded away.
    [RequireComponent(typeof(CanvasRenderer))]
    class Chevron : MaskableGraphic
    {
        bool shut;
        public bool Shut { set { if (value == shut) return; shut = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float size = Mathf.Min(r.width, r.height) * 0.36f;
            Vector2 middle = r.center, along = shut ? Vector2.up : Vector2.right, point = shut ? Vector2.right : Vector2.down;
            Vector2 tip = middle + point * size * 0.5f, a = tip - along * size - point * size, b = tip + along * size - point * size;
            Arm(vh, a, tip, size * 0.34f);
            Arm(vh, b, tip, size * 0.34f);
        }

        // Solid in the middle and faded out at both sides, because the game doesn't smooth edges in its HUD.
        void Arm(VertexHelper vh, Vector2 from, Vector2 to, float width)
        {
            Vector2 along = (to - from).normalized, side = new Vector2(-along.y, along.x) * width;
            to += along * width * 0.7f;
            Color clear = color;
            clear.a = 0f;
            int n = vh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                var off = side * (i == 0 ? -1f : i == 1 ? -0.45f : i == 2 ? 0.45f : 1f);
                var colour = i == 0 || i == 3 ? clear : color;
                vh.AddVert(from + off, colour, Vector2.zero);
                vh.AddVert(to + off, colour, Vector2.zero);
            }
            for (int i = 0; i < 3; i++)
            {
                vh.AddTriangle(n + i * 2, n + i * 2 + 1, n + i * 2 + 3);
                vh.AddTriangle(n + i * 2, n + i * 2 + 3, n + i * 2 + 2);
            }
        }
    }

    // The scoreboard as it is drawn: how wide its rows are and where they end.
    class Board
    {
        public Transform Space;         // the part of the HUD that holds it
        public Vector3 BottomLeft;      // in that space
        public Quaternion Turn;
        public float Width;
        public float Scale;             // of the space's units, against the rows' own

        static readonly Vector3[] corners = new Vector3[4];

        // Where something in the HUD looks to be on the flat part of it the scoreboard is in. The HUD's corners are tilted, so their own
        // positions don't say.
        public static Vector3 Flat(Transform space, Vector3 world)
        {
            var canvas = space.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 at;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)space, RectTransformUtility.WorldToScreenPoint(camera, world), camera, out at);
            return at;
        }

        public static bool Open(HUD hud) { return hud && hud.scoreboardPanel && hud.scoreboardPanel.activeInHierarchy; }

        // Measured from the rows, because the scoreboard's own size leaves room for more than is drawn. False while it has no rows
        // laid out, which is so for a moment after it first opens.
        public bool Find(HUD hud)
        {
            var board = hud.scoreboardPanel ? hud.scoreboardPanel.GetComponentInChildren<ScoreboardController>() : null;
            if (!board || !board.container) return false;
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue;
            for (int i = 0; i < board.container.childCount; i++)
            {
                var strip = board.container.GetChild(i) as RectTransform;
                if (!strip || !strip.gameObject.activeInHierarchy) continue;
                strip.GetWorldCorners(corners);
                Vector3 low = board.container.InverseTransformPoint(corners[0]), high = board.container.InverseTransformPoint(corners[2]);
                left = Mathf.Min(left, low.x);
                right = Mathf.Max(right, high.x);
                bottom = Mathf.Min(bottom, low.y);
            }
            if (right - left < 100f) return false;
            // Clicking an item opens its description under the rows, and the game can list suppressed items there too.
            // Measured from what is inside each part, because the space for a description is kept while there is none.
            foreach (Transform part in board.container.parent)
            {
                if (part == board.container || !part.gameObject.activeInHierarchy) continue;
                foreach (Transform inside in part)
                {
                    var rt = inside as RectTransform;
                    if (!rt || !inside.gameObject.activeSelf) continue;
                    rt.GetWorldCorners(corners);
                    bottom = Mathf.Min(bottom, board.container.InverseTransformPoint(corners[0]).y);
                }
            }
            Space = hud.scoreboardPanel.transform.parent;
            BottomLeft = Space.InverseTransformPoint(board.container.TransformPoint(left, bottom, 0f));
            Width = (Space.InverseTransformPoint(board.container.TransformPoint(right, bottom, 0f)) - BottomLeft).magnitude;
            Turn = Quaternion.Inverse(Space.rotation) * board.container.rotation;
            Scale = Width / (right - left);
            return true;
        }
    }
}
