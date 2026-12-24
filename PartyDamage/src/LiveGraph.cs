// The live graph in the damage section: how much each player and their minions dealt over the last few minutes of the run.
// Every line starts at zero on the left edge, so its height on the right is that player's damage in the time shown.
// Whole-run totals would squash the lines flat late in a run, when everyone's total dwarfs the last few minutes.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyDamage
{
    class GraphLine
    {
        public Color32 Colour;
        public Texture Icon;                                 // the survivor's portrait, null when there is none
        public bool Shared;                                  // another player has the same one
        public List<Vector2> Points = new List<Vector2>();   // run seconds, damage since the left edge
    }

    class GraphData
    {
        public float Start, End, Max;
        public List<GraphLine> Lines = new List<GraphLine>();   // lowest first, so the highest is drawn on top
        public List<float> Stages = new List<float>();       // when a stage started
        public List<Vector2> Times = new List<Vector2>();    // marked along the bottom: where, and the run timer there
    }

    static partial class Tracker
    {
        // Tune the players' colours here, for every panel and graph. In this order, neighbours stay apart for colour-blind players too.
        static readonly string[] graphColours = { "#3987e5", "#d95926", "#199e70", "#c98500", "#9085e9", "#d55181" };
        const int MaxPoints = 200;   // per line; more can't be seen at this size

        // Seconds between the times along the bottom: the first that gives five or fewer.
        static readonly float[] timeSteps = { 5f, 10f, 15f, 30f, 60f, 120f, 300f, 600f };

        static string GraphColour(string sampleName)
        {
            int i = sampleNames.IndexOf(sampleName);
            return i < 0 ? "#ffffff" : graphColours[i % graphColours.Length];
        }

        public static Color Colour(string sampleName)
        {
            Color colour;
            ColorUtility.TryParseHtmlString(GraphColour(sampleName), out colour);
            return colour;
        }

        // The same colour lightened, because thin letters over the game need more contrast than a line or a bar.
        static string NameColour(string sampleName)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Colour(sampleName), Color.white, 0.4f));
        }

        // Turns a time on one of the graph's two clocks into the other, through the samples either side of it.
        static float OtherClock(float t, bool fromTimer)
        {
            var end = new Sample { Time = Now(), Timer = Run.instance.GetRunStopwatch() };
            var a = samples[0];
            foreach (var b in samples.Skip(1).Concat(new[] { end }))
            {
                float at = fromTimer ? b.Timer : b.Time;
                if (at >= t || b == end)
                {
                    float from = fromTimer ? a.Timer : a.Time, x = fromTimer ? a.Time : a.Timer, y = fromTimer ? b.Time : b.Timer;
                    return at > from ? Mathf.Lerp(x, y, (t - from) / (at - from)) : y;
                }
                a = b;
            }
            return t;
        }

        // The last `seconds` of the run from the samples, ending at the totals as they are now.
        public static GraphData Window(float seconds)
        {
            if (samples.Count == 0) return null;
            float now = Now(), timer = Run.instance.GetRunStopwatch();
            var data = new GraphData { End = now, Start = Mathf.Max(now - seconds, samples[0].Time) };
            float span = data.End - data.Start;
            if (span < 1f) return null;

            // Round times on the run timer, so they read the same as the game's own. One at the very left would stick out of the panel.
            float every = timeSteps.FirstOrDefault(x => span / x <= 5f);
            if (every <= 0f) every = timeSteps[timeSteps.Length - 1];
            float timerStart = OtherClock(data.Start, false);
            for (float t = Mathf.Ceil(timerStart / every) * every; t <= timer; t += every)
            {
                float at = OtherClock(t, true);
                if (at - data.Start > span * 0.04f) data.Times.Add(new Vector2(at, t));
            }
            // The timer has been stopped for everything on show, so say where it stopped.
            if (timer - timerStart < 1f) data.Times = new List<Vector2> { new Vector2(data.Start + span / 2f, timer) };

            // From the last sample at or before the left edge.
            int first = samples.Count - 1;
            while (first > 0 && samples[first].Time > data.Start) first--;
            for (int i = first + 1; i < samples.Count; i++)
                if (samples[i].Stage != samples[i - 1].Stage && samples[i].Time > data.Start) data.Stages.Add(samples[i].Time);
            int step = 1 + (samples.Count - first) / MaxPoints;

            var rows = Rows();
            foreach (var row in rows)
            {
                string name = row.Key;
                if (name == null) continue;
                var line = new GraphLine { Colour = Colour(name), Icon = Portrait(row.Master), Shared = SharesIcon(row, rows) };

                double from = -1;   // this player's total at the left edge
                for (int i = first; i < samples.Count; i++)
                {
                    ulong v;
                    var s = samples[i];
                    if (s.Time >= now || !s.Totals.TryGetValue(name, out v)) continue;
                    if (from < 0)
                    {
                        from = v;
                        ulong next;
                        // The left edge usually falls between two samples.
                        if (s.Time < data.Start && i + 1 < samples.Count && samples[i + 1].Totals.TryGetValue(name, out next) && samples[i + 1].Time > s.Time)
                            from += ((double)next - v) * Math.Min(1.0, (data.Start - s.Time) / (samples[i + 1].Time - s.Time));
                        line.Points.Add(new Vector2(Mathf.Max(s.Time, data.Start), 0f));
                        continue;
                    }
                    if ((i - first) % step == 0) line.Points.Add(new Vector2(s.Time, (float)Math.Max(0.0, v - from)));
                }
                if (from < 0) continue;
                line.Points.Add(new Vector2(now, (float)Math.Max(0.0, row.Total - from)));
                data.Max = Mathf.Max(data.Max, line.Points[line.Points.Count - 1].y);
                data.Lines.Add(line);
            }
            // Turned round first, so on a tie the player with the bigger total is still the one on top.
            data.Lines.Reverse();
            data.Lines = data.Lines.OrderBy(l => l.Points[l.Points.Count - 1].y).ToList();
            return data.Lines.Count == 0 ? null : data;
        }

        // From the prefab and not the body in the stage, so a dead player keeps their icon.
        public static Texture Portrait(CharacterMaster master)
        {
            var body = master && master.bodyPrefab ? master.bodyPrefab.GetComponent<CharacterBody>() : null;
            return body ? body.portraitIcon : null;
        }

        // Whether another player on show has the same survivor, so their icons can't be told apart.
        public static bool SharesIcon(Row player, List<Row> players)
        {
            var icon = Portrait(player.Master);
            return players.Count(p => Portrait(p.Master) == icon) > 1;
        }

        // For the graph's scale: 1500000 becomes "1.5 M".
        public static string Tick(float v)
        {
            int u = 0;
            while (v >= 1000f && u < unitNames.Length - 1) { v /= 1000f; u++; }
            return v.ToString("0.##") + (u > 0 ? " " + unitNames[u] : "");
        }

        public static string ClockText(float t) { return Clock(t); }
    }

    static class LiveGraph
    {
        // Tune the look here. There is no background, so the game shows through. Widths are in HUD units: about 2 pixels
        // each on a 4K screen, 1 on a 1080p one.
        internal static readonly Color32 GridLine = new Color32(190, 198, 215, 70);
        internal static readonly Color32 StageLine = new Color32(190, 198, 225, 170);
        internal const float LineWidth = 1f, GridWidth = 0.6f;
        static readonly Color LabelColour = new Color(0.72f, 0.76f, 0.80f, 1f);

        // The icons sit just past the end of their lines, so they never hide the newest damage.
        const float IconSize = 14f, IconGap = 3f;

        // TimeHeight is the strip for the times.
        const float ClassicHeight = 150f, TimeHeight = 16f, Inset = 6f, Right = Inset + IconSize + IconGap;
        static float height;

        static GameObject root;
        static Transform holder;
        static TextMeshProUGUI source;
        static GraphPlot plot;
        static readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        static readonly List<Face> icons = new List<Face>();
        static bool logged;

        public static void Hide()
        {
            if (root) UnityEngine.Object.Destroy(root);
            root = null;
            holder = null;
            labels.Clear();
            icons.Clear();
        }

        // Puts the graph in the panel holding `text`, under it. Called each time that panel is filled, so it costs nothing
        // when the graph is already there.
        public static void Attach(Transform panel, TextMeshProUGUI text)
        {
            // In Bars And Your Sources, PlayerBars has the graph.
            if (Plugin.Style.Value == PanelStyle.BarsAndYourSources) return;
            bool wanted = Plugin.ShowGraph.Value && Plugin.Style.Value == PanelStyle.Classic && Plugin.Section != null;
            if (!wanted || !panel || !text) { if (root) Hide(); return; }
            if (!root || holder != panel) { Hide(); height = ClassicHeight; Build(panel, text); Refresh(); }
            Parts.Place(root, panel, text, 300f, height);

            var rt = (RectTransform)root.transform;
            float width = text.rectTransform.rect.width;
            if (logged || width < 1f) return;
            logged = true;
            Plugin.Log.LogInfo("Live graph placed in " + panel.name + ": " + rt.rect.width + " x " + rt.rect.height + " under text " + width + " x " + text.rectTransform.rect.height);
        }

        // Puts the graph in a box of another panel, which sets its size.
        public static void Fill(RectTransform box, TextMeshProUGUI text, float boxHeight)
        {
            if (root && holder == box)
            {
                if (height == boxHeight) return;
                height = boxHeight;
                Refresh();
                return;
            }
            Hide();
            height = boxHeight;
            Build(box, text);
            Parts.Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Refresh();
        }

        static void Build(Transform panel, TextMeshProUGUI text)
        {
            holder = panel;
            source = text;
            root = Parts.Block("PartyDamageGraph", panel, text);

            var go = new GameObject("Plot", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = root.layer;
            go.transform.SetParent(root.transform, false);
            plot = go.AddComponent<GraphPlot>();
            plot.raycastTarget = false;
            Parts.Stretch(plot.rectTransform, Vector2.zero, Vector2.one, new Vector2(Inset, TimeHeight), new Vector2(-Right, -Inset));
        }

        // Labels and icons are kept and reused, so a refresh makes nothing new.
        static TextMeshProUGUI Label(int i, string words, TextAlignmentOptions alignment)
        {
            if (i == labels.Count)
            {
                var made = Parts.Add<TextMeshProUGUI>("Label", plot.transform);
                made.font = source.font;
                made.color = LabelColour;
                made.enableWordWrapping = false;
                labels.Add(made);
            }
            var label = labels[i];
            label.gameObject.SetActive(true);
            label.fontSize = source.fontSize * 0.7f;
            label.alignment = alignment;
            label.text = words;
            return label;
        }

        static Face IconAt(int i)
        {
            if (i == icons.Count) icons.Add(new Face(plot.transform));
            icons[i].Back.gameObject.SetActive(true);
            return icons[i];
        }

        public static void Refresh()
        {
            if (!root) return;
            var data = Tracker.Window(Plugin.GraphMinutes.Value * 60f);
            float plotHeight = height - TimeHeight - Inset;
            float top = 1f, step = 1f;
            if (data != null && data.Max > 0f)
            {
                // A round step that gives two to four lines across, or fewer in a short graph, where their labels would touch.
                float raw = data.Max / Mathf.Clamp(plotHeight / 30f, 1.2f, 4f), power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw))), r = raw / power;
                step = (r <= 1f ? 1f : r <= 2f ? 2f : r <= 5f ? 5f : 10f) * power;
                top = data.Max * 1.06f;
                if (step > top) step /= 2f;   // always at least one line
            }
            plot.Set(data, top, step);

            int used = 0, shown = 0;
            for (int i = 1; data != null && data.Max > 0f && i * step <= top; i++)
            {
                float at = i * step / top;
                // The top line's label would run out of the panel, so it goes under its line.
                bool under = at * plotHeight + 15f > plotHeight + Inset;
                var label = Label(used++, Tracker.Tick(i * step), under ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.BottomLeft);
                var corner = new Vector2(0f, at);
                Parts.Stretch(label.rectTransform, corner, corner, new Vector2(2f, under ? -15f : 0f), new Vector2(70f, under ? 0f : 15f));
            }
            if (data != null)
            {
                foreach (var t in data.Times)
                {
                    var foot = new Vector2((t.x - data.Start) / (data.End - data.Start), 0f);
                    var label = Label(used++, Tracker.ClockText(t.y), TextAlignmentOptions.Top);
                    Parts.Stretch(label.rectTransform, foot, foot, new Vector2(-25f, -TimeHeight), new Vector2(25f, -2f));
                }
                // Each icon goes in front of the one before, and the lines come lowest first, so the most damage is on top.
                // They are held above the bottom line, so they never cover the times.
                const float half = IconSize / 2f;
                var heights = data.Lines.Select(l => Mathf.Max(l.Points[l.Points.Count - 1].y / top * plotHeight, half)).ToList();
                foreach (var line in data.Lines)
                {
                    // An icon that is mostly covered goes without its diamond, which would look like it belonged to the one in front.
                    bool covered = shown + 1 < heights.Count && heights[shown + 1] - heights[shown] < half;
                    bool diamond = line.Shared && !covered;
                    float y = diamond ? Mathf.Max(heights[shown], half + Face.Below(IconSize)) : heights[shown];
                    var icon = IconAt(shown++);
                    icon.Show(line.Icon, line.Colour, diamond);
                    var tip = new Vector2(1f, y / plotHeight);
                    Parts.Stretch(icon.Back.rectTransform, tip, tip, new Vector2(IconGap, -half), new Vector2(IconGap + IconSize, half));
                    icon.Back.transform.SetAsLastSibling();
                }
            }
            for (int i = shown; i < icons.Count; i++) icons[i].Back.gameObject.SetActive(false);
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
        }
    }

    // Draws the grid and lines as one mesh, so a refresh is one redraw however many points there are.
    class GraphPlot : MaskableGraphic
    {
        GraphData data;
        float top = 1f, step = 1f;

        public void Set(GraphData d, float newTop, float newStep)
        {
            data = d;
            top = newTop;
            step = newStep;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (data == null) return;
            var r = rectTransform.rect;
            float span = data.End - data.Start;

            Line(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), LiveGraph.GridWidth, LiveGraph.GridLine);
            for (int i = 1; data.Max > 0f && i * step <= top; i++)
            {
                float y = r.yMin + i * step / top * r.height;
                Line(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), LiveGraph.GridWidth, LiveGraph.GridLine);
            }
            foreach (var t in data.Times)
                Upright(vh, r, (t.x - data.Start) / span, LiveGraph.GridLine, false);
            foreach (float t in data.Stages) Upright(vh, r, (t - data.Start) / span, LiveGraph.StageLine, true);

            foreach (var line in data.Lines)
                for (int i = 1; i < line.Points.Count; i++)
                    Line(vh, At(r, span, line.Points[i - 1]), At(r, span, line.Points[i]), LiveGraph.LineWidth, line.Colour, true);
        }

        Vector2 At(Rect r, float span, Vector2 p)
        {
            return new Vector2(r.xMin + (p.x - data.Start) / span * r.width, r.yMin + Mathf.Clamp01(p.y / top) * r.height);
        }

        static void Upright(VertexHelper vh, Rect r, float at, Color32 colour, bool dashed)
        {
            float x = r.xMin + at * r.width;
            if (!dashed) { Line(vh, new Vector2(x, r.yMin), new Vector2(x, r.yMax), LiveGraph.GridWidth, colour); return; }
            for (float y = r.yMin; y < r.yMax; y += 8f)
                Line(vh, new Vector2(x, y), new Vector2(x, Mathf.Min(y + 4f, r.yMax)), LiveGraph.GridWidth, colour);
        }

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 colour, bool joined = false)
        {
            var along = b - a;
            if (along.sqrMagnitude < 0.0001f) return;
            along = along.normalized * (width / 2f);
            var side = new Vector2(-along.y, along.x);
            if (joined) { a -= along; b += along; }   // overlap, so a corner has no gap
            int n = vh.currentVertCount;
            vh.AddVert(a - side, colour, Vector2.zero);
            vh.AddVert(a + side, colour, Vector2.zero);
            vh.AddVert(b + side, colour, Vector2.zero);
            vh.AddVert(b - side, colour, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
