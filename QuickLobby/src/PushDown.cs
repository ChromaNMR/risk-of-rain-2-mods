// The space under the Lobby bar. Whatever is open there, the dropdown, Default Friends or Lobby Setup, is drawn as one box that
// grows out of the bar, and the column below it, from Difficulty down, is pushed down by as much as the box needs. The column
// keeps its bottom edge, so what no longer fits rolls into it and can be scrolled to.
using System.Reflection;
using HarmonyLib;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    class PushDown
    {
        // Tune the push here.
        public const float BoxSeconds = 0.34f;      // the box growing. It closes faster by Cascade.CloseSpeed
        const float ColumnGap = 8f;                 // between the box and the column
        const float BarSeconds = 0.1f;              // the column's scroll bar fading out while it moves, and back in after

        static readonly MethodInfo PlaceIcons = AccessTools.Method(typeof(RuleBookViewerStrip), "UpdatePosition");

        readonly float top;                 // where the box starts, from the top of the panel
        readonly RectTransform column;      // null if the game has changed, and then only the box moves
        readonly Vector2 home;
        readonly CanvasGroup scrollBar;
        RuleBookViewerStrip[] strips = new RuleBookViewerStrip[0];
        float stillFor;                     // how long the column has been still
        float from, startSpeed, speed, clock, seconds, wait;

        public float Height { get; private set; }
        public float Target { get; private set; }
        public bool Moving { get; private set; }

        public PushDown(Transform panel, float top)
        {
            this.top = top;
            var side = panel.parent.parent;
            var rules = side ? side.GetComponentInChildren<RuleBookViewer>() : null;
            if (!rules) { Plugin.Log.LogWarning("The difficulty column was not found, so the lobby menu opens over it."); return; }
            var t = rules.transform;
            while (t.parent != side) t = t.parent;
            column = (RectTransform)t;
            home = column.offsetMax;
            var scroll = rules.GetComponentInChildren<ScrollRect>();
            var bar = scroll ? scroll.verticalScrollbar : null;
            if (!bar) return;
            scrollBar = bar.GetComponent<CanvasGroup>();
            if (!scrollBar) scrollBar = bar.gameObject.AddComponent<CanvasGroup>();
        }

        // wait: until what is in the box has begun to leave.
        public void To(float target, bool closing, float wait)
        {
            Target = target;
            from = Height;
            startSpeed = wait > 0f ? 0f : speed;    // carries on at the speed it had, so a press halfway doesn't jolt it
            seconds = closing ? BoxSeconds / Cascade.CloseSpeed : BoxSeconds;
            this.wait = wait;
            clock = 0f;
            Moving = true;
            stillFor = 0f;
            if (scrollBar && !scrollBar.gameObject.activeInHierarchy) scrollBar.alpha = 0f;     // the push brings it up
            if (!column) return;
            strips = column.GetComponentsInChildren<RuleBookViewerStrip>();
            Canvas.willRenderCanvases -= KeepIcons;
            Canvas.willRenderCanvases += KeepIcons;
        }

        public void Step()
        {
            float step = Cascade.Step;
            if (scrollBar) scrollBar.alpha = Mathf.MoveTowards(scrollBar.alpha, Moving ? 0f : 1f, step / BarSeconds);
            if (!Moving) { stillFor += step; return; }
            if (wait > 0f)
            {
                wait -= step;
                speed = 0f;
                return;
            }
            clock += step;
            float s = Mathf.Clamp01(clock / seconds), s2 = s * s, s3 = s2 * s;
            Height = Mathf.Max(0f, (2f * s3 - 3f * s2 + 1f) * from + (s3 - 2f * s2 + s) * seconds * startSpeed + (3f * s2 - 2f * s3) * Target);
            speed = ((6f * s2 - 6f * s) * (from - Target) + (3f * s2 - 4f * s + 1f) * seconds * startSpeed) / seconds;
            if (s >= 1f)
            {
                Height = Target;
                speed = 0f;
                Moving = false;
            }
            Push();
        }

        // Only once the box has reached it.
        void Push()
        {
            if (column) column.offsetMax = new Vector2(home.x, Mathf.Min(home.y, -(top + Height + ColumnGap)));
        }

        // Just before drawing. Each new size makes the game lay the column out again, which moves the difficulty icons off the
        // place they were scrolled to until the next frame. It does so once more a few frames after the last.
        void KeepIcons()
        {
            if (stillFor > 0.25f || !column) Canvas.willRenderCanvases -= KeepIcons;
            if (PlaceIcons == null) return;
            foreach (var strip in strips) if (strip) PlaceIcons.Invoke(strip, null);
        }

        public void Remove()
        {
            Canvas.willRenderCanvases -= KeepIcons;
            if (column) column.offsetMax = home;
            if (scrollBar) scrollBar.alpha = 1f;
        }
    }
}
