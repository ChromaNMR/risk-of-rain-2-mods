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
        public List<Vector2> Points = new List<Vector2>();   // run seconds, damage since the left edge
    }

    class GraphData
    {
        public float Start, End, Max;
        public List<GraphLine> Lines = new List<GraphLine>();   // lowest first, so the highest is drawn on top
        public List<float> Stages = new List<float>();       // when a stage started
        public List<float> Times = new List<float>();        // the run times marked along the bottom
    }

    static partial class Tracker
    {
        // Tune the line colours here. The same order as the browser graph, so a player has one colour in both.
        static readonly string[] graphColours = { "#7ec8ff", "#7dff9a", "#ffd35e", "#ff6b6b", "#c79bff", "#ff9f5e" };
        const int MaxPoints = 200;   // per line; more can't be seen at this size

        // Seconds between the times along the bottom: the first that gives five or fewer.
        static readonly float[] timeSteps = { 5f, 10f, 15f, 30f, 60f, 120f, 300f, 600f };

        static string GraphColour(string sampleName)
        {
            int i = sampleNames.IndexOf(sampleName);
            return i < 0 ? "#ffffff" : graphColours[i % graphColours.Length];
        }

        // The last `seconds` of the run from the samples, ending at the totals as they are now.
        public static GraphData Window(float seconds)
        {
            if (samples.Count == 0) return null;
            float now = Run.instance.GetRunStopwatch();
            var data = new GraphData { End = now, Start = Mathf.Max(now - seconds, samples[0].Time) };
            float span = data.End - data.Start;
            if (span < 1f) return null;

            // Round run times, so they read the same as the game's own timer. One at the very left would stick out of the panel.
            float every = timeSteps.FirstOrDefault(x => span / x <= 5f);
            if (every <= 0f) every = timeSteps[timeSteps.Length - 1];
            for (float t = Mathf.Ceil(data.Start / every) * every; t <= data.End; t += every)
                if (t - data.Start > span * 0.04f) data.Times.Add(t);

            // From the last sample at or before the left edge.
            int first = samples.Count - 1;
            while (first > 0 && samples[first].Time > data.Start) first--;
            for (int i = first + 1; i < samples.Count; i++)
                if (samples[i].Stage != samples[i - 1].Stage && samples[i].Time > data.Start) data.Stages.Add(samples[i].Time);
            int step = 1 + (samples.Count - first) / MaxPoints;

            var totals = new Dictionary<string, ulong>();
            foreach (var row in Rows())
            {
                string name = SampleName(row, totals);
                totals[name] = row.Total;
                var line = new GraphLine();
                Color colour;
                ColorUtility.TryParseHtmlString(GraphColour(name), out colour);
                line.Colour = colour;
                line.Icon = Portrait(row.Master);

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
        static Texture Portrait(CharacterMaster master)
        {
            var body = master && master.bodyPrefab ? master.bodyPrefab.GetComponent<CharacterBody>() : null;
            return body ? body.portraitIcon : null;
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

        const float IconSize = 22f, IconEdge = 1.5f;   // the edge is in the player's line colour
        static readonly Color IconBack = new Color(0.07f, 0.08f, 0.11f, 1f);

        // TimeHeight is the strip for the times. The right side leaves room for half an icon, which sits on the end of its line.
        const float Height = 150f, TimeHeight = 16f, Inset = 6f, Right = Inset + IconSize / 2f;
        const float PlotHeight = Height - TimeHeight - Inset;

        class Icon
        {
            public Image Edge;
            public RawImage Face;
        }

        static GameObject root;
        static Transform holder;
        static TextMeshProUGUI source;
        static GraphPlot plot;
        static readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        static readonly List<Icon> icons = new List<Icon>();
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
            if (!Plugin.ShowGraph.Value || Plugin.Section == null || !panel || !text) { if (root) Hide(); return; }
            if (!root || holder != panel) { Hide(); Build(panel, text); Refresh(); }

            var rt = (RectTransform)root.transform;
            float width = text.rectTransform.rect.width;
            if (text.transform == panel)
            {
                // The text is the panel itself (PartyDamage's own, or LookingGlass's detached one), so hang below its last line.
                rt.sizeDelta = new Vector2(300f, Height);
                rt.anchoredPosition = new Vector2(0f, -text.preferredHeight);
            }
            else
            {
                // LookingGlass's panel stacks what is in it, so being last is enough.
                if (rt.GetSiblingIndex() != panel.childCount - 1) rt.SetAsLastSibling();
                if (width > 1f) rt.sizeDelta = new Vector2(width, Height);
            }
            if (logged || width < 1f) return;
            logged = true;
            Plugin.Log.LogInfo("Live graph placed in " + panel.name + ": " + rt.rect.width + " x " + rt.rect.height + " under text " + width + " x " + text.rectTransform.rect.height);
        }

        static void Build(Transform panel, TextMeshProUGUI text)
        {
            holder = panel;
            source = text;
            root = new GameObject("PartyDamageGraph", typeof(RectTransform), typeof(LayoutElement));
            root.layer = panel.gameObject.layer;
            root.transform.SetParent(panel, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(280f, Height);
            var layout = root.GetComponent<LayoutElement>();
            layout.ignoreLayout = text.transform == panel;
            layout.minHeight = layout.preferredHeight = Height;
            layout.flexibleWidth = 1f;

            var go = new GameObject("Plot", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = root.layer;
            go.transform.SetParent(root.transform, false);
            plot = go.AddComponent<GraphPlot>();
            plot.raycastTarget = false;
            Stretch(plot.rectTransform, Vector2.zero, Vector2.one, new Vector2(Inset, TimeHeight), new Vector2(-Right, -Inset));
        }

        static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static T Part<T>(string name, Transform parent) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = root.layer;
            go.transform.SetParent(parent, false);
            var part = go.AddComponent<T>();
            part.raycastTarget = false;
            return part;
        }

        // Labels and icons are kept and reused, so a refresh makes nothing new.
        static TextMeshProUGUI Label(int i, string words, TextAlignmentOptions alignment)
        {
            if (i == labels.Count)
            {
                var made = Part<TextMeshProUGUI>("Label", plot.transform);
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

        static Icon IconAt(int i)
        {
            if (i == icons.Count)
            {
                var made = new Icon { Edge = Part<Image>("Icon", plot.transform) };
                // Portraits are partly see-through, so a solid back keeps the lines and other icons from showing in them.
                var back = Part<Image>("Back", made.Edge.transform);
                back.color = IconBack;
                made.Face = Part<RawImage>("Face", made.Edge.transform);
                var edge = new Vector2(IconEdge, IconEdge);
                Stretch(back.rectTransform, Vector2.zero, Vector2.one, edge, -edge);
                Stretch(made.Face.rectTransform, Vector2.zero, Vector2.one, edge, -edge);
                icons.Add(made);
            }
            icons[i].Edge.gameObject.SetActive(true);
            return icons[i];
        }

        public static void Refresh()
        {
            if (!root) return;
            var data = Tracker.Window(Plugin.GraphMinutes.Value * 60f);
            float top = 1f, step = 1f;
            if (data != null && data.Max > 0f)
            {
                // A round step that gives two to four lines across.
                float raw = data.Max / 4f, power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw))), r = raw / power;
                step = (r <= 1f ? 1f : r <= 2f ? 2f : r <= 5f ? 5f : 10f) * power;
                top = data.Max * 1.06f;
            }
            plot.Set(data, top, step);

            int used = 0, shown = 0;
            for (int i = 1; data != null && data.Max > 0f && i * step <= top; i++)
            {
                float at = i * step / top;
                // The top line's label would run out of the panel, so it goes under its line.
                bool under = at * PlotHeight + 15f > PlotHeight + Inset;
                var label = Label(used++, Tracker.Tick(i * step), under ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.BottomLeft);
                var corner = new Vector2(0f, at);
                Stretch(label.rectTransform, corner, corner, new Vector2(2f, under ? -15f : 0f), new Vector2(70f, under ? 0f : 15f));
            }
            if (data != null)
            {
                foreach (float t in data.Times)
                {
                    var foot = new Vector2((t - data.Start) / (data.End - data.Start), 0f);
                    var label = Label(used++, Tracker.ClockText(t), TextAlignmentOptions.Top);
                    Stretch(label.rectTransform, foot, foot, new Vector2(-25f, -TimeHeight), new Vector2(25f, -2f));
                }
                // Each icon goes in front of the one before, and the lines come lowest first, so the most damage is on top.
                foreach (var line in data.Lines)
                {
                    var icon = IconAt(shown++);
                    icon.Edge.color = line.Colour;
                    icon.Face.texture = line.Icon;
                    icon.Face.enabled = line.Icon;
                    // Held above the bottom line, so it never covers the times.
                    float half = IconSize / 2f, y = Mathf.Max(line.Points[line.Points.Count - 1].y / top, half / PlotHeight);
                    var tip = new Vector2(1f, y);
                    Stretch(icon.Edge.rectTransform, tip, tip, new Vector2(-half, -half), new Vector2(half, half));
                    icon.Edge.transform.SetAsLastSibling();
                }
            }
            for (int i = shown; i < icons.Count; i++) icons[i].Edge.gameObject.SetActive(false);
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
            foreach (float t in data.Times)
                Upright(vh, r, (t - data.Start) / span, LiveGraph.GridLine, false);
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
