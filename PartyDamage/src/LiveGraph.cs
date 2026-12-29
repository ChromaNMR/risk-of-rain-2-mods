// The live graph in the damage section: each player's damage per minute, minions included, over the last few minutes of the run.
// A line's height is what that player dealt in the minute before, so it rises in a fight and falls after it.
// Totals would only ever climb, and late in a run they would dwarf the last few minutes and squash the lines flat.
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
        public Texture Portrait;
        public List<Vector2> Points = new List<Vector2>();   // run seconds, damage in the minute before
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
        // Tune the players' colours here, for every panel and graph: a set for each Colour Blind Mode, in the same order.
        // Each set was picked to be as far apart as it can be for someone with that colour blindness, on a dark background. The
        // first four count most, because most lobbies stop there. The last is only shades of grey.
        static readonly string[][] colourSets =
        {
            new[] { "#3987e5", "#d95926", "#199e70", "#c98500", "#9085e9", "#d55181" },
            new[] { "#8068d9", "#ecee5c", "#cd5324", "#cbc4fe", "#98b319", "#b691a1" },
            new[] { "#3873d7", "#ecee5c", "#72d1fe", "#877819", "#cd60ad", "#82ca72" },
            new[] { "#ce4c54", "#3dffcc", "#fdb0e3", "#378d20", "#75b1ef", "#b474e0" },
            new[] { "#ffffff", "#a4a4a4", "#d1d1d1", "#7a7a7a", "#e8e8e8", "#8f8f8f" }
        };
        static string[] GraphColours { get { return colourSets[(int)Plugin.ColourBlind.Value]; } }
        const int MaxPoints = 200;   // per line; more can't be seen at this size
        const float RateSeconds = 60f;   // each point is the damage in this long before it. Shorter is too jumpy to read

        // Seconds between the times along the bottom: the first that gives five or fewer.
        static readonly float[] timeSteps = { 5f, 10f, 15f, 30f, 60f, 120f, 300f, 600f };

        static string GraphColour(string sampleName)
        {
            int i = sampleNames.IndexOf(sampleName);
            return i < 0 ? "#ffffff" : GraphColours[i % GraphColours.Length];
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

        // A total at `t`, between the readings either side of it. `i` is where the last look ended, so looks have to go forward in time.
        static double TotalAt(List<float> times, List<double> totals, float t, ref int i)
        {
            while (i < times.Count - 1 && times[i + 1] <= t) i++;
            if (t <= times[i] || i == times.Count - 1) return totals[i];
            return totals[i] + (totals[i + 1] - totals[i]) * (t - times[i]) / (times[i + 1] - times[i]);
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
            // The first point needs the minute before it too.
            int back = first;
            while (back > 0 && samples[back].Time > data.Start - RateSeconds) back--;

            foreach (var row in Rows())
            {
                string name = row.Key;
                if (name == null) continue;
                var line = new GraphLine { Colour = Colour(name), Portrait = Portrait(row.Master) };

                var times = new List<float>();
                var totals = new List<double>();
                var at = new List<float>();     // when to draw a point
                for (int i = back; i < samples.Count; i++)
                {
                    ulong v;
                    var s = samples[i];
                    if (s.Time >= now || !s.Totals.TryGetValue(name, out v)) continue;
                    times.Add(s.Time);
                    totals.Add(v);
                    // Counted from the start of the run and not of the graph, so the same samples are left out each time and the lines keep still.
                    if (s.Time > data.Start && i % step == 0) at.Add(s.Time);
                }
                if (times.Count == 0) continue;
                at.Insert(0, Mathf.Max(times[0], data.Start));
                at.Add(now);
                times.Add(now);
                totals.Add(row.Total);
                int late = 0, early = 0;
                foreach (float t in at)
                {
                    float dealt = (float)Math.Max(0.0, TotalAt(times, totals, t, ref late) - TotalAt(times, totals, t - RateSeconds, ref early));
                    line.Points.Add(new Vector2(t, dealt));
                    data.Max = Mathf.Max(data.Max, dealt);
                }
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

    // The graph under the text of the Classic style. PlayerBars and BigGraph each have one of their own.
    static class LiveGraph
    {
        const float ClassicHeight = 150f;
        static float height;

        // Only Classic's heading is made here, in the same size and place as Total Damage in its text. PlayerBars makes its own.
        const float HeadSize = 1.15f, HeadIndent = 0.6f, HeadGap = 0.7f, HeadHeight = 1.6f;   // in the text's own size
        static TextMeshProUGUI heading;
        static float headRoom;

        // Without this the lines look like the totals above and put the players in the wrong order.
        internal const string Heading = "Damage Per Minute";

        static GameObject root;
        static Transform holder;
        static GraphView view;
        static bool logged;

        public static void Hide()
        {
            if (root) UnityEngine.Object.Destroy(root);
            root = null;
            holder = null;
            heading = null;
            view = null;
        }

        // Puts the graph in the panel holding `text`, under it. Called each time that panel is filled, so it costs nothing
        // when the graph is already there.
        public static void Attach(Transform panel, TextMeshProUGUI text)
        {
            bool wanted = Plugin.ShowGraph.Value && Plugin.Style.Value == PanelStyle.Classic && Plugin.Section != null;
            if (!wanted || !panel || !text) { if (root) Hide(); return; }
            if (!root || holder != panel)
            {
                Hide();
                headRoom = (HeadGap + HeadHeight) * text.fontSize;
                // LookingGlass's panel has no room to grow, so there the heading comes out of the graph's height.
                height = Plugin.Integrated ? ClassicHeight : ClassicHeight + headRoom;
                holder = panel;
                root = Parts.Block("PartyDamageGraph", panel, text);
                view = new GraphView(root.transform, text.font, text.fontSize * 0.7f, 1f) { HeadRoom = headRoom };
                heading = Parts.Add<TextMeshProUGUI>("Heading", root.transform);
                heading.font = text.font;
                heading.color = text.color;
                heading.enableWordWrapping = false;
                heading.alignment = TextAlignmentOptions.TopLeft;
                heading.fontSize = HeadSize * text.fontSize;
                Parts.Stretch(heading.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(HeadIndent * text.fontSize, -headRoom), new Vector2(0f, -HeadGap * text.fontSize));
                Refresh();
            }
            Parts.Place(root, panel, text, 300f, height);

            var rt = (RectTransform)root.transform;
            float width = text.rectTransform.rect.width;
            if (logged || width < 1f) return;
            logged = true;
            Plugin.Log.LogInfo("Live graph placed in " + panel.name + ": " + rt.rect.width + " x " + rt.rect.height + " under text " + width + " x " + text.rectTransform.rect.height);
        }

        public static void Refresh()
        {
            if (!root) return;
            heading.text = Heading;
            view.Refresh(height);
        }
    }

    // One graph with its labels, filling whatever it is put in.
    class GraphView
    {
        // Tune the look here. There is no background, so the game shows through. Widths are in HUD units: about 2 pixels
        // each on a 4K screen, 1 on a 1080p one.
        internal static readonly Color32 GridLine = new Color32(190, 198, 215, 70);
        internal static readonly Color32 StageLine = new Color32(190, 198, 225, 170);
        internal const float LineWidth = 1f, GridWidth = 0.6f;
        static readonly Color LabelColour = new Color(0.84f, 0.87f, 0.91f, 1f);

        // TimeHeight is the strip for the times. The right side leaves room for half a time.
        const float TimeHeight = 16f, Inset = 6f, Right = 12f;

        // The portraits beside the graph, only in Colour Blind Mode. They shrink as far as LeastFace when the graph is short.
        const float FaceSize = 14f, LeastFace = 10f, FaceGap = 3f, FaceBox = 0.65f;
        static readonly float[] faceWant = new float[IconPlaces.Most], faceAt = new float[IconPlaces.Most];
        static readonly bool[] faceRight = new bool[IconPlaces.Most];

        public float HeadRoom;      // kept free along the top
        readonly float scale;       // of every size above
        readonly float labelSize;
        readonly TMP_FontAsset font;
        readonly GraphPlot plot;
        readonly List<Face> faces = new List<Face>();
        readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();

        public GraphView(Transform holder, TMP_FontAsset font, float labelSize, float scale)
        {
            this.font = font;
            this.labelSize = labelSize;
            this.scale = scale;
            plot = Parts.Add<GraphPlot>("Plot", holder);
            plot.Scale = scale;
        }

        // `lines` comes lowest first. When there isn't room for everyone's, those with the least damage go without.
        void ShowFaces(List<GraphLine> lines, float top, float plotHeight)
        {
            int count = 0;
            float size = FaceSize * scale;
            if (Plugin.ColourBlind.Value != ColourBlindMode.Off)
            {
                float room = plotHeight + Inset * scale;   // from the bottom line, so they never cover the times
                int wanted = Mathf.Min(lines.Count, IconPlaces.Most);
                while (size > LeastFace * scale && 2 * Mathf.FloorToInt(room / size) < wanted) size -= 0.5f;
                count = Mathf.Min(wanted, 2 * Mathf.FloorToInt(room / size));
                int first = lines.Count - count;
                for (int i = 0; i < count; i++)
                {
                    var points = lines[first + i].Points;
                    faceWant[i] = points[points.Count - 1].y / top * plotHeight / size;
                }
                if (count > 0) IconPlaces.Place(faceWant, count, room / size, faceRight, faceAt);
                for (int i = 0; i < count; i++)
                {
                    if (i == faces.Count) faces.Add(new Face(plot.transform));
                    var face = faces[i];
                    face.Back.gameObject.SetActive(true);
                    var foot = new Vector2(1f, 0f);
                    float x = FaceGap * scale + (faceRight[i] ? size : 0f), y = (faceAt[i] - 0.5f) * size;
                    Parts.Stretch(face.Back.rectTransform, foot, foot, new Vector2(x, y), new Vector2(x + size, y + size));
                    face.Show(lines[first + i].Portrait, lines[first + i].Colour, false);
                    face.Box(lines[first + i].Colour, FaceBox * scale);
                }
            }
            for (int i = count; i < faces.Count; i++) faces[i].Back.gameObject.SetActive(false);

            // Room for both columns whenever there are two players, so the graph doesn't change width as they get closer.
            float right = count == 0 ? 0f : FaceGap * scale + size * (count > 1 ? 2 : 1) + 1f;
            Parts.Stretch(plot.rectTransform, Vector2.zero, Vector2.one, new Vector2(Inset, TimeHeight) * scale, new Vector2(-Mathf.Max(Right * scale, right), -Inset * scale - HeadRoom));
        }

        // Labels are kept and reused, so a refresh makes nothing new.
        TextMeshProUGUI Label(int i, string words, TextAlignmentOptions alignment)
        {
            if (i == labels.Count)
            {
                var made = Parts.Add<TextMeshProUGUI>("Label", plot.transform);
                made.font = font;
                made.color = LabelColour;
                made.enableWordWrapping = false;
                labels.Add(made);
            }
            var label = labels[i];
            label.gameObject.SetActive(true);
            label.fontSize = labelSize;
            label.alignment = alignment;
            label.text = words;
            return label;
        }

        // `height` is that of what it is in.
        public void Refresh(float height)
        {
            var data = Tracker.Window(Plugin.GraphMinutes.Value * 60f);
            float plotHeight = height - HeadRoom - (TimeHeight + Inset) * scale;
            float top = 1f, step = 1f;
            if (data != null && data.Max > 0f)
            {
                // A round step that gives two to four lines across, or fewer in a short graph, where their labels would touch.
                float raw = data.Max / Mathf.Clamp(plotHeight / scale / 30f, 1.2f, 4f), power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw))), r = raw / power;
                step = (r <= 1f ? 1f : r <= 2f ? 2f : r <= 5f ? 5f : 10f) * power;
                top = data.Max * 1.06f;
                if (step > top) step /= 2f;   // always at least one line
            }
            ShowFaces(data != null ? data.Lines : new List<GraphLine>(), top, plotHeight);
            plot.Set(data, top, step);

            int used = 0;
            for (int i = 1; data != null && data.Max > 0f && i * step <= top; i++)
            {
                float at = i * step / top;
                // The top line's label would run out of the panel, so it goes under its line.
                bool under = at * plotHeight + 15f * scale > plotHeight + Inset * scale;
                var label = Label(used++, Tracker.Tick(i * step), under ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.BottomLeft);
                var corner = new Vector2(0f, at);
                Parts.Stretch(label.rectTransform, corner, corner, new Vector2(2f, under ? -15f : 0f) * scale, new Vector2(70f, under ? 0f : 15f) * scale);
            }
            if (data != null)
            {
                float end = float.MinValue, width = plot.rectTransform.rect.width;
                foreach (var t in data.Times)
                {
                    var foot = new Vector2((t.x - data.Start) / (data.End - data.Start), 0f);
                    // Late in a run the times are long, and in a narrow graph they would run into each other.
                    float half = labelSize * 0.29f * Tracker.ClockText(t.y).Length, middle = foot.x * width;
                    if (middle - half < end + labelSize * 0.3f) continue;
                    end = middle + half;
                    var label = Label(used++, Tracker.ClockText(t.y), TextAlignmentOptions.Top);
                    Parts.Stretch(label.rectTransform, foot, foot, new Vector2(-25f, -TimeHeight) * scale, new Vector2(25f, -2f) * scale);
                }
            }
            for (int i = used; i < labels.Count; i++) labels[i].gameObject.SetActive(false);
        }
    }

    // Draws the grid and lines as one mesh, so a refresh is one redraw however many points there are.
    [RequireComponent(typeof(CanvasRenderer))]
    class GraphPlot : MaskableGraphic
    {
        GraphData data;
        float top = 1f, step = 1f;
        public float Scale = 1f;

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

            Line(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), GraphView.GridWidth, GraphView.GridLine);
            for (int i = 1; data.Max > 0f && i * step <= top; i++)
            {
                float y = r.yMin + i * step / top * r.height;
                Line(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), GraphView.GridWidth, GraphView.GridLine);
            }
            foreach (var t in data.Times)
                Upright(vh, r, (t.x - data.Start) / span, GraphView.GridLine, false);
            foreach (float t in data.Stages) Upright(vh, r, (t - data.Start) / span, GraphView.StageLine, true);

            foreach (var line in data.Lines)
                for (int i = 1; i < line.Points.Count; i++)
                    Line(vh, At(r, span, line.Points[i - 1]), At(r, span, line.Points[i]), GraphView.LineWidth, line.Colour, true);

            // The right edge is the present moment. Drawn after the lines, so it is seen to end them.
            Line(vh, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), GraphView.GridWidth, GraphView.StageLine);
        }

        Vector2 At(Rect r, float span, Vector2 p)
        {
            return new Vector2(r.xMin + (p.x - data.Start) / span * r.width, r.yMin + Mathf.Clamp01(p.y / top) * r.height);
        }

        void Upright(VertexHelper vh, Rect r, float at, Color32 colour, bool dashed)
        {
            float x = r.xMin + at * r.width;
            if (!dashed) { Line(vh, new Vector2(x, r.yMin), new Vector2(x, r.yMax), GraphView.GridWidth, colour); return; }
            for (float y = r.yMin; y < r.yMax; y += 8f * Scale)
                Line(vh, new Vector2(x, y), new Vector2(x, Mathf.Min(y + 4f * Scale, r.yMax)), GraphView.GridWidth, colour);
        }

        void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 colour, bool joined = false)
        {
            width *= Scale;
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
