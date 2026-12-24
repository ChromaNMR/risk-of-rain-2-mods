// The space under the Lobby title. Whatever is open there, the dropdown, Default Friends or Lobby Setup, is drawn as one box that
// grows out of the title, and the column below it, from Difficulty down, is pushed down by as much as the box needs. The column
// keeps its bottom edge, unless the menu over Back (LeaveMenu.cs) pushes that up. Folding.cs makes what is in it fit, and anything
// that still doesn't can be scrolled to.
using System.Reflection;
using HarmonyLib;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class PushDown
    {
        // Tune the push here.
        public const float BoxSeconds = 0.34f;      // the box growing. It closes faster by LobbyCascade.CloseSpeed
        const float ColumnGap = 8f;                 // between the box and the column
        const float BarSeconds = 0.1f;              // the column's scroll bar fading out while it moves, and back in after

        static readonly MethodInfo PlaceIcons = AccessTools.Method(typeof(RuleBookViewerStrip), "UpdatePosition");

        readonly float top;                 // where the box starts, from the top of the panel
        readonly RectTransform column;      // null if the game has changed, and then only the box moves
        readonly Vector2 home, homeMin;
        readonly CanvasGroup scrollBar;
        RuleBookViewerStrip[] strips = new RuleBookViewerStrip[0];
        readonly ScrollRect scroll;
        readonly Glide box = new Glide(0f);
        float stillFor;                     // how long the column has been still
        bool moved;

        // How far its bottom edge is pushed up.
        public float Lift { get; private set; }

        public float Height { get { return box.Value; } }
        public float Target { get { return box.Target; } }

        // rules: null if the game has changed.
        public PushDown(Transform panel, RuleBookViewer rules, float top)
        {
            this.top = top;
            if (!rules) { Plugin.Log.LogWarning("The difficulty column was not found, so the lobby menu opens over it."); return; }
            var side = panel.parent.parent;
            var t = rules.transform;
            while (t.parent != side) t = t.parent;
            column = (RectTransform)t;
            home = column.offsetMax;
            homeMin = column.offsetMin;
            scroll = rules.GetComponentInChildren<ScrollRect>();
            var bar = scroll ? scroll.verticalScrollbar : null;
            if (!bar) return;
            scrollBar = bar.GetComponent<CanvasGroup>();
            if (!scrollBar) scrollBar = bar.gameObject.AddComponent<CanvasGroup>();
        }

        // wait: until what is in the box has begun to leave.
        public void To(float target, float seconds, float wait)
        {
            box.To(target, seconds, wait);
            Stir();
        }

        // The column is on the move, by this or by its sections folding.
        public void Stir()
        {
            bool under = stillFor == 0f && strips.Length > 0;
            stillFor = 0f;
            if (scrollBar && !scrollBar.gameObject.activeInHierarchy) scrollBar.alpha = 0f;     // the move brings it up
            if (!column || under) return;
            strips = column.GetComponentsInChildren<RuleBookViewerStrip>();
            Canvas.willRenderCanvases -= KeepIcons;
            Canvas.willRenderCanvases += KeepIcons;
        }

        // The box's own next height, which the sections go by. Step then moves the column to it.
        public void Advance()
        {
            moved = box.Moving;
            if (moved) box.Step(LobbyCascade.Step);
        }

        public void Step(bool folding)
        {
            float step = LobbyCascade.Step;
            if (folding) Stir();
            if (scrollBar) scrollBar.alpha = Mathf.MoveTowards(scrollBar.alpha, moved || folding ? 0f : 1f, step / BarSeconds);
            if (moved) Push();
            else stillFor += step;
        }

        // Only once the box has reached it.
        void Push() { if (column) column.offsetMax = new Vector2(home.x, Top(Height)); }

        float Top(float height) { return Mathf.Min(home.y, -(top + height + Mathf.Min(height, ColumnGap))); }

        // Keeps the column's bottom edge above a place on the screen, or lets it go home. True if that moved it.
        public bool Raise(bool on, Vector3 above)
        {
            if (!column) return false;
            float lift = 0f;
            if (on)
            {
                var side = (RectTransform)column.parent;
                float bottom = side.rect.yMin + column.anchorMin.y * side.rect.height + homeMin.y;
                lift = Mathf.Max(0f, side.InverseTransformPoint(above).y - bottom);
            }
            if (Mathf.Abs(lift - Lift) < 0.01f && (lift > 0f || Lift == 0f)) return false;
            Lift = lift;
            column.offsetMin = new Vector2(homeMin.x, homeMin.y + lift);
            Stir();
            return true;
        }

        // How much of the column can be seen with the box at that height, and its bottom edge at home.
        public float Room(float height)
        {
            return scroll && scroll.viewport ? scroll.viewport.rect.height + Lift + Top(height) - column.offsetMax.y : 0f;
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
            if (column)
            {
                column.offsetMax = home;
                column.offsetMin = homeMin;
            }
            if (scrollBar) scrollBar.alpha = 1f;
        }
    }
}
