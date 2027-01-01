// The whole run's graph on the end screen. The mouse wheel zooms it, a press on a stage goes to that stage, and dragging moves it.
// Only what is between `from` and `to` is drawn, and its scale fits that.
using System.Collections.Generic;
using System.Linq;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PartyDamage
{
    class RunGraph : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        // Tune the look here. Sizes are in the end screen's own units: two pixels each on a 4K screen, one on a 1080p one.
        const float Left = 72f, Right = 46f, Top = 34f, Bottom = 28f;
        const float FaceSize = 36f, FaceGap = 2f, FaceBox = 3f, TextSize = 17f;
        const float ZoomIn = 0.8f, ZoomOut = 1.25f, LeastSpan = 20f, GlideSeconds = 0.22f;
        const float LineWidth = 2.6f, LineAlpha = 0.8f;      // LineAlpha: for everyone but the picked player, whose line is also on top
        static readonly Color StageColour = new Color32(38, 42, 56, 255), StageHover = new Color32(62, 70, 92, 255);
        static readonly Color TipBack = new Color32(12, 14, 20, 240), CrossColour = new Color(1f, 1f, 1f, 0.7f);
        const float TipWidth = 270f, TipLine = 25f;

        static readonly float[] timeSteps = { 5f, 10f, 15f, 30f, 60f, 120f, 300f, 600f, 1200f, 1800f, 3600f };

        class StageButton
        {
            public HGButton Button;
            public TextMeshProUGUI Words;
        }

        class TipRow
        {
            public Image Mark;
            public TextMeshProUGUI Name, Total;
        }

        EndRun run;
        EndPlayer picked;
        EndScreen screen;
        RunPlot plot;
        Image cross, tip;
        TextMeshProUGUI tipHead;
        readonly List<TipRow> tipRows = new List<TipRow>();
        readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        readonly List<StageButton> stages = new List<StageButton>();
        readonly Dictionary<EndPlayer, Face> faces = new Dictionary<EndPlayer, Face>();

        float from, to, glideFrom, glideTo, goalFrom, goalTo, glideStart = -1f;
        PointerEventData pointer;
        bool dragging;
        float dragX, dragFrom, dragTo;
        bool stale;

        public bool Whole { get { return from <= run.Start && to >= run.End; } }
        RectTransform Area { get { return (RectTransform)transform; } }

        public static RunGraph Make(EndScreen screen, Transform parent, EndRun run)
        {
            // Nothing to see, but it is what the mouse lands on.
            var area = Parts.Add<Image>("Graph", parent);
            area.color = Color.clear;
            area.raycastTarget = true;
            var made = area.gameObject.AddComponent<RunGraph>();
            made.screen = screen;
            made.run = run;
            made.from = run.Start;
            made.to = run.End;
            made.Build();
            return made;
        }

        void Build()
        {
            plot = Parts.Add<RunPlot>("Plot", transform);
            Parts.Stretch(plot.rectTransform, Vector2.zero, Vector2.one, new Vector2(Left, Bottom), new Vector2(-Right, -Top));
            for (int i = 0; i < run.Stages.Count; i++)
            {
                var stage = run.Stages[i];
                var made = new StageButton();
                made.Button = screen.Button("Stage", transform, StageColour, StageHover, () => PressStage(stage));
                made.Words = screen.Words("Name", made.Button.transform, TextSize, TextAlignmentOptions.Center);
                Parts.Stretch(made.Words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                stages.Add(made);
            }
            foreach (var p in run.Players) faces[p] = new Face(transform);
            cross = Parts.Add<Image>("Cross", plot.transform);
            cross.color = CrossColour;
            tip = Parts.Add<Image>("Tip", transform);
            tip.color = TipBack;
            tipHead = screen.Words("When", tip.transform, TextSize, TextAlignmentOptions.Left);
            tipHead.color = EndScreen.Grey;
            foreach (var p in run.Players)
            {
                var row = new TipRow { Mark = Parts.Add<Image>("Mark", tip.transform) };
                row.Name = screen.Words("Name", tip.transform, TextSize, TextAlignmentOptions.Left);
                row.Name.richText = false;
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                row.Total = screen.Words("Total", tip.transform, TextSize, TextAlignmentOptions.Right);
                tipRows.Add(row);
            }
            Hover(false);
        }

        public void Pick(EndPlayer player)
        {
            picked = player;
            stale = true;
        }

        public void Redraw() { stale = true; }

        public void ShowWhole() { Zoom(run.Start, run.End, true); }

        void PressStage(EndStage stage)
        {
            // Where it is going counts, not where it has got to.
            float a = glideStart >= 0f ? goalFrom : from, b = glideStart >= 0f ? goalTo : to;
            float wantA = stage.From, wantB = stage.To;
            Fit(ref wantA, ref wantB);
            if (Mathf.Abs(a - wantA) < 1f && Mathf.Abs(b - wantB) < 1f) ShowWhole();
            else Zoom(wantA, wantB, true);
        }

        void Fit(ref float a, ref float b)
        {
            float span = Mathf.Min(run.End - run.Start, Mathf.Max(LeastSpan, b - a)), middle = (a + b) / 2f;
            a = Mathf.Clamp(middle - span / 2f, run.Start, run.End - span);
            b = a + span;
        }

        void Zoom(float a, float b, bool smooth)
        {
            Fit(ref a, ref b);
            if (smooth)
            {
                glideFrom = from;
                glideTo = to;
                goalFrom = a;
                goalTo = b;
                glideStart = Time.unscaledTime;
                return;
            }
            glideStart = -1f;
            from = a;
            to = b;
            stale = true;
        }

        // Where the pointer is, from this graph's top left corner.
        Vector2 Point(PointerEventData data)
        {
            Vector2 at;
            var canvas = plot.canvas ? plot.canvas.rootCanvas : null;
            var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, data.position, camera, out at);
            var r = Area.rect;
            return new Vector2(at.x - r.xMin, r.yMax - at.y);
        }

        float PlotWidth { get { return Area.rect.width - Left - Right; } }
        float PlotHeight { get { return Area.rect.height - Top - Bottom; } }

        public void OnPointerEnter(PointerEventData data) { pointer = data; }
        public void OnPointerExit(PointerEventData data) { pointer = null; Hover(false); }

        public void OnScroll(PointerEventData data)
        {
            if (data.scrollDelta.y == 0f) return;
            float share = Mathf.Clamp01((Point(data).x - Left) / PlotWidth), at = from + share * (to - from);
            float span = (to - from) * (data.scrollDelta.y > 0f ? ZoomIn : ZoomOut);
            float a = at - share * span, b = a + span;
            if (span < LeastSpan) { a = at - share * LeastSpan; b = a + LeastSpan; }
            Zoom(a, b, false);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            dragging = true;
            dragX = Point(data).x;
            dragFrom = from;
            dragTo = to;
            glideStart = -1f;
        }

        public void OnDrag(PointerEventData data)
        {
            if (!dragging) return;
            float by = (Point(data).x - dragX) / PlotWidth * (dragTo - dragFrom);
            Zoom(dragFrom - by, dragTo - by, false);
        }

        public void OnEndDrag(PointerEventData data) { dragging = false; }

        void OnDisable()
        {
            pointer = null;
            dragging = false;
            if (tip) Hover(false);
        }

        void LateUpdate()
        {
            try
            {
                if (glideStart >= 0f)
                {
                    float done = Mathf.Clamp01((Time.unscaledTime - glideStart) / GlideSeconds), eased = 1f - Mathf.Pow(1f - done, 3f);
                    from = Mathf.Lerp(glideFrom, goalFrom, eased);
                    to = Mathf.Lerp(glideTo, goalTo, eased);
                    if (done >= 1f) { from = goalFrom; to = goalTo; glideStart = -1f; }
                    stale = true;
                }
                if (stale) Draw();
                Follow();
            }
            catch (System.Exception e) { screen.Fail(e); }
        }

        TextMeshProUGUI Label(int i, string words, TextAlignmentOptions alignment)
        {
            if (i == labels.Count)
            {
                var made = screen.Words("Label", plot.transform, TextSize, alignment);
                made.color = EndScreen.Grey;
                labels.Add(made);
            }
            var label = labels[i];
            label.gameObject.SetActive(true);
            label.alignment = alignment;
            label.text = words;
            return label;
        }

        // Someone who joined later has no line until then.
        double Value(EndPlayer p, float t)
        {
            double v = run.At(p, t);
            return double.IsNaN(v) ? 0.0 : v;
        }

        void Draw()
        {
            float width = PlotWidth, height = PlotHeight, span = to - from;
            if (width < 10f || height < 10f || span <= 0f) return;
            stale = false;

            double low = Whole ? 0.0 : run.Players.Min(p => Value(p, from)), high = run.Players.Max(p => Value(p, to));
            high += (high > low ? high - low : 1.0) * 0.06;
            double raw = (high - low) / Mathf.Clamp(height / 55f, 2f, 6f), power = System.Math.Pow(10.0, System.Math.Floor(System.Math.Log10(raw))), r = raw / power;
            double step = (r <= 1.0 ? 1.0 : r <= 2.0 ? 2.0 : r <= 5.0 ? 5.0 : 10.0) * power;

            int used = 0;
            var across = new List<float>();
            for (double v = System.Math.Ceiling(low / step) * step; v <= high; v += step)
            {
                float at = (float)((v - low) / (high - low));
                across.Add(at);
                var side = new Vector2(0f, at);
                Parts.Stretch(Label(used++, Tracker.Tick((float)v), TextAlignmentOptions.Right).rectTransform, side, side, new Vector2(-Left, -12f), new Vector2(-8f, 12f));
            }

            // Round times on the run timer, so they read the same as the game's own.
            float timerFrom = run.Convert(from, false), timerTo = run.Convert(to, false);
            float every = timeSteps.FirstOrDefault(x => span / x <= width / 110f);
            if (every <= 0f) every = timeSteps[timeSteps.Length - 1];
            for (float t = Mathf.Ceil(timerFrom / every) * every; t <= timerTo; t += every)
            {
                float x = (run.Convert(t, true) - from) / span;
                if (x * width < 20f || (1f - x) * width < 16f) continue;
                var foot = new Vector2(x, 0f);
                Parts.Stretch(Label(used++, Tracker.ClockText(t), TextAlignmentOptions.Center).rectTransform, foot, foot, new Vector2(-50f, -Bottom), new Vector2(50f, -4f));
            }
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);

            var changes = new List<float>();
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = run.Stages[i];
                float a = (Mathf.Max(stage.From, from) - from) / span * width, b = (Mathf.Min(stage.To, to) - from) / span * width;
                if (stage.From > from && stage.From < to) changes.Add((stage.From - from) / span);
                bool room = b - a > 7f;
                stages[i].Button.gameObject.SetActive(room);
                if (!room) continue;
                Parts.Box((RectTransform)stages[i].Button.transform, Left + a + 2f, 2f, b - a - 4f, Top - 10f);
                stages[i].Words.text = b - a > 84f ? "Stage " + stage.Number : b - a > 22f ? stage.Number.ToString() : "";
            }

            var order = run.Players.OrderBy(p => p == picked).ThenBy(p => Value(p, to)).ToList();
            var lines = new List<RunPlot.Line>();
            float finest = span / Mathf.Max(60f, width / 2f);   // a point every two units is as much as can be seen
            int first = EndRun.After(run.Time, from), last = EndRun.After(run.Time, to);
            // Points are left out by their place in the whole run, so the same ones stay while it moves.
            int skip = 1 + (int)((last - first) * finest / span);
            foreach (var p in order)
            {
                var line = new RunPlot.Line { Colour = p.Colour, Width = LineWidth };
                if (p != picked) line.Colour.a = LineAlpha;
                if (!double.IsNaN(run.At(p, from))) line.Points.Add(new Vector2(0f, Up(p, from, low, high)));
                for (int i = first; i < last && i < run.Time.Length; i++)
                    if (run.Time[i] > from && i % skip == 0 && !double.IsNaN(p.Values[i])) line.Points.Add(new Vector2((run.Time[i] - from) / span, (float)((p.Values[i] - low) / (high - low))));
                if (!double.IsNaN(run.At(p, to))) line.Points.Add(new Vector2(1f, Up(p, to, low, high)));
                lines.Add(line);
            }
            plot.Set(across, changes, lines);
            PlaceFaces(height, low, high);
        }

        float Up(EndPlayer p, float t, double low, double high) { return Mathf.Clamp01((float)((run.At(p, t) - low) / (high - low))); }

        // Everyone's portrait is at the end of their line. Those that would overlap are pushed down, then back up off the bottom.
        void PlaceFaces(float height, double low, double high)
        {
            var order = run.Players.OrderByDescending(p => Value(p, to)).ToList();
            float size = Mathf.Min(FaceSize, (height + FaceSize) / order.Count - FaceGap), foot = Top + height + 6f;
            var at = order.Select(p => Top + (1f - (float)((Value(p, to) - low) / (high - low))) * height - size / 2f).ToArray();
            for (int i = 1; i < at.Length; i++) at[i] = Mathf.Max(at[i], at[i - 1] + size + FaceGap);
            for (int i = at.Length - 1; i >= 0; i--) at[i] = Mathf.Min(at[i], i == at.Length - 1 ? foot - size : at[i + 1] - size - FaceGap);
            for (int i = 0; i < at.Length; i++)
            {
                var face = faces[order[i]];
                Parts.Box(face.Back.rectTransform, Area.rect.width - Right + 6f, at[i], size, size);
                face.Show(order[i].Portrait, order[i].Colour, false);
                face.Box(order[i].Colour, FaceBox);
            }
        }

        void Hover(bool shown)
        {
            cross.gameObject.SetActive(shown);
            tip.gameObject.SetActive(shown);
        }

        // The pointer's place in time, with everyone's total there.
        void Follow()
        {
            if (pointer == null || dragging) { if (tip.gameObject.activeSelf) Hover(false); return; }
            var at = Point(pointer);
            float share = (at.x - Left) / PlotWidth;
            bool shown = share >= 0f && share <= 1f && at.y >= Top && at.y <= Area.rect.height;
            if (tip.gameObject.activeSelf != shown) Hover(shown);
            if (!shown) return;

            float t = from + share * (to - from);
            Parts.Stretch(cross.rectTransform, new Vector2(share, 0f), new Vector2(share, 1f), new Vector2(-0.75f, 0f), new Vector2(0.75f, 0f));
            var stage = run.StageAt(t);
            tipHead.text = Tracker.ClockText(run.Convert(t, false)) + (stage != null ? "   Stage " + stage.Number : "");
            Parts.Box(tipHead.rectTransform, 12f, 6f, TipWidth - 24f, TipLine);
            var order = run.Players.OrderByDescending(p => Value(p, t)).ToList();
            int fit = Mathf.Min(order.Count, Mathf.Max(1, Mathf.FloorToInt((PlotHeight - 24f) / TipLine) - 1));
            for (int i = 0; i < tipRows.Count; i++)
            {
                var row = tipRows[i];
                bool used = i < fit;
                row.Mark.gameObject.SetActive(used);
                row.Name.gameObject.SetActive(used);
                row.Total.gameObject.SetActive(used);
                if (!used) continue;
                float y = 8f + (i + 1) * TipLine;
                row.Mark.color = order[i].Colour;
                Parts.Box(row.Mark.rectTransform, 12f, y + 6f, 12f, 12f);
                Parts.Box(row.Name.rectTransform, 32f, y, TipWidth - 142f, TipLine);
                Parts.Box(row.Total.rectTransform, TipWidth - 112f, y, 100f, TipLine);
                row.Name.text = order[i].Name;
                row.Total.text = Tracker.Short((ulong)Value(order[i], t));
            }
            float x = Left + share * PlotWidth;
            Parts.Box(tip.rectTransform, x > Area.rect.width / 2f ? x - TipWidth - 14f : x + 14f, Top + 6f, TipWidth, 16f + (fit + 1) * TipLine);
        }
    }

    // Draws the grid and every line as one mesh. The game doesn't smooth edges in its menus and tilts this one, so each line fades
    // out over a pixel on both sides.
    class RunPlot : MaskableGraphic
    {
        public class Line
        {
            public Color Colour;
            public float Width;
            public List<Vector2> Points = new List<Vector2>();      // both ways 0 to 1
        }

        const float GridWidth = 1f, Dash = 5f;
        static readonly Color GridColour = new Color32(190, 198, 215, 46), StageColour = new Color32(190, 198, 225, 130);
        static readonly Vector2[] corners = new Vector2[4];
        readonly List<Vector2> path = new List<Vector2>();
        List<float> across = new List<float>(), changes = new List<float>();
        List<Line> lines = new List<Line>();

        public void Set(List<float> newAcross, List<float> newChanges, List<Line> newLines)
        {
            across = newAcross;
            changes = newChanges;
            lines = newLines;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 0f || r.height <= 0f || !canvas) return;
            Parts.OnScreen(rectTransform, canvas, corners);
            float pixels = Vector2.Distance(corners[0], corners[1]);
            if (pixels < 1f) return;
            float pixel = r.height / pixels;

            foreach (float y in across) Straight(vh, r, new Vector2(0f, y), new Vector2(1f, y), GridColour, pixel);
            foreach (float x in changes)
                for (float y = 0f; y < r.height; y += 2f * Dash)
                    Straight(vh, r, new Vector2(x, y / r.height), new Vector2(x, Mathf.Min(1f, (y + Dash) / r.height)), StageColour, pixel);
            foreach (var line in lines)
            {
                path.Clear();
                foreach (var p in line.Points) Add(r, p);
                Ribbon(vh, line.Width, line.Colour, pixel);
            }
        }

        void Straight(VertexHelper vh, Rect r, Vector2 a, Vector2 b, Color colour, float pixel)
        {
            path.Clear();
            Add(r, a);
            Add(r, b);
            Ribbon(vh, GridWidth, colour, pixel);
        }

        void Add(Rect r, Vector2 p)
        {
            var at = new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height);
            if (path.Count == 0 || (at - path[path.Count - 1]).sqrMagnitude > 0.01f) path.Add(at);
        }

        // One strip along the path. Each corner is shared by the pieces either side, so a see-through line has no darker joints.
        void Ribbon(VertexHelper vh, float width, Color colour, float pixel)
        {
            if (path.Count < 2) return;
            float inner = Mathf.Max(0f, (width - pixel) / 2f), outer = (Mathf.Max(width, pixel) + pixel) / 2f;
            Color solid = colour, clear = colour;
            solid.a *= Mathf.Min(1f, width / pixel);
            clear.a = 0f;
            int n = vh.currentVertCount;
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 before = i > 0 ? (path[i] - path[i - 1]).normalized : (path[1] - path[0]).normalized;
                Vector2 after = i + 1 < path.Count ? (path[i + 1] - path[i]).normalized : before;
                Vector2 a = new Vector2(-before.y, before.x), b = new Vector2(-after.y, after.x);
                // A sharp corner would reach far out, so how far is capped.
                Vector2 side = (a + b) / Mathf.Max(0.5f, 1f + Vector2.Dot(a, b));
                vh.AddVert(path[i] - side * outer, clear, Vector2.zero);
                vh.AddVert(path[i] - side * inner, solid, Vector2.zero);
                vh.AddVert(path[i] + side * inner, solid, Vector2.zero);
                vh.AddVert(path[i] + side * outer, clear, Vector2.zero);
                if (i == 0) continue;
                for (int k = 0; k < 3; k++)
                {
                    int low = n + (i - 1) * 4 + k;
                    vh.AddTriangle(low, low + 1, low + 5);
                    vh.AddTriangle(low, low + 5, low + 4);
                }
            }
        }
    }
}
