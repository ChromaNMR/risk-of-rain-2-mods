// The two drawn panel styles. Both have a heading, then for each player their survivor's icon, name, total, share of the team's
// damage and a bar. The bars are measured against whoever has the most, so the leader's is always full.
// Bars And Your Sources adds what most of your own damage came from, and the live graph.
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyDamage
{
    // What the drawn styles and the live graph are made from.
    static class Parts
    {
        public static T Add<T>(string name, Transform parent) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var part = go.AddComponent<T>();
            part.raycastTarget = false;
            return part;
        }

        public static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        // A box measured from its parent's top left corner.
        public static void Box(RectTransform rt, float x, float y, float width, float height)
        {
            var corner = new Vector2(0f, 1f);
            Stretch(rt, corner, corner, new Vector2(x, -y - height), new Vector2(x + width, -y));
        }

        // Where something lands on the screen, in pixels: its bottom left, top left, top right and bottom right corners.
        public static void OnScreen(RectTransform rt, Canvas canvas, Vector2[] result)
        {
            var camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            rt.GetWorldCorners(corners);
            for (int i = 0; i < 4; i++) result[i] = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
        }

        static readonly Vector3[] corners = new Vector3[4];

        // An empty block that sits under the text of the panel it goes in.
        public static GameObject Block(string name, Transform panel, TextMeshProUGUI text)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            root.layer = panel.gameObject.layer;
            root.transform.SetParent(panel, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(280f, 0f);
            var layout = root.GetComponent<LayoutElement>();
            layout.ignoreLayout = text.transform == panel;
            layout.flexibleWidth = 1f;
            return root;
        }

        // Keeps a block under the text. `alone` is its width when the text is the panel itself, which has no width to copy.
        public static void Place(GameObject root, Transform panel, TextMeshProUGUI text, float alone, float height)
        {
            var rt = (RectTransform)root.transform;
            var layout = root.GetComponent<LayoutElement>();
            if (layout.preferredHeight != height) layout.minHeight = layout.preferredHeight = height;
            if (text.transform == panel)
            {
                // PartyDamage's own panel, or LookingGlass's detached one, so hang below its last line.
                rt.sizeDelta = new Vector2(alone, height);
                rt.anchoredPosition = new Vector2(0f, string.IsNullOrEmpty(text.text) ? 0f : -text.preferredHeight);
                return;
            }
            // LookingGlass's panel stacks what is in it, so being last is enough.
            if (rt.GetSiblingIndex() != panel.childCount - 1) rt.SetAsLastSibling();
            float width = text.rectTransform.rect.width;
            if (width > 1f) rt.sizeDelta = new Vector2(width, height);
        }
    }

    // A survivor's portrait. When another player has the same survivor, a diamond in the player's colour tells them apart.
    class Face
    {
        // The diamond's width as a share of the icon's. It sits on the middle of the bottom edge, half in and half out.
        const float DiamondSize = 0.4f;
        static readonly Color BackColour = new Color(0.07f, 0.08f, 0.11f, 1f);

        // Portraits are partly see-through, so a solid back keeps the game from showing in them.
        public readonly Image Back;
        readonly Image inner;   // the back again, inside the box
        readonly RawImage picture;
        readonly Diamond diamond;

        public Face(Transform parent)
        {
            Back = Parts.Add<Image>("Icon", parent);
            Back.color = BackColour;
            inner = Parts.Add<Image>("Inner", Back.transform);
            inner.color = BackColour;
            inner.enabled = false;
            picture = Parts.Add<RawImage>("Face", Back.transform);
            Parts.Stretch(picture.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            diamond = Parts.Add<Diamond>("Diamond", Back.transform);
            const float half = DiamondSize / 2f;
            Parts.Stretch(diamond.rectTransform, new Vector2(0.5f - half, -half), new Vector2(0.5f + half, half), Vector2.zero, Vector2.zero);
        }

        public void Show(Texture portrait, Color colour, bool shared)
        {
            picture.texture = portrait;
            picture.enabled = portrait;
            diamond.gameObject.SetActive(shared);
            diamond.color = colour;
            // Like the bars, it is drawn to fit the screen's pixels.
            diamond.SetVerticesDirty();
        }

        // Puts a thin box around it in the player's colour. A whole number of pixels is the only width that comes out the same on
        // every side, because the game doesn't smooth edges in its HUD. Its place has to be set first.
        public void Box(Color colour, float width)
        {
            var canvas = Back.canvas;
            float size = Back.rectTransform.rect.height;
            if (canvas && size > 0f)
            {
                Parts.OnScreen(Back.rectTransform, canvas, corners);
                float pixels = Vector2.Distance(corners[0], corners[1]) / size;
                if (pixels > 0.01f) width = Mathf.Max(1f, Mathf.Round(width * pixels)) / pixels;
            }
            Back.color = colour;
            inner.enabled = true;
            var edge = new Vector2(width, width);
            Parts.Stretch(inner.rectTransform, Vector2.zero, Vector2.one, edge, -edge);
            Parts.Stretch(picture.rectTransform, Vector2.zero, Vector2.one, edge, -edge);
        }

        static readonly Vector2[] corners = new Vector2[4];
    }

    // A diamond with a thin dark rim, so it stands out from a portrait in the same colour. Its edges fade over a pixel, because the
    // game doesn't smooth them in its HUD.
    [RequireComponent(typeof(CanvasRenderer))]
    class Diamond : MaskableGraphic
    {
        const float RimWidth = 0.2f;   // as a share of the way from the edge to the middle
        static readonly Color Rim = new Color(0.04f, 0.05f, 0.07f, 1f);
        static readonly Vector2[] corners = new Vector2[4];

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 0f || r.height <= 0f || !canvas) return;
            Parts.OnScreen(rectTransform, canvas, corners);
            float pixels = Vector2.Distance(corners[0], corners[1]);
            if (pixels < 1f) return;

            // Half a pixel across the slanted edge, as a share of the way from the middle to a point.
            float soft = 1.41f / pixels, fill = 1f - RimWidth;
            Color clear = Rim;
            clear.a = 0f;
            Ring(vh, r, 0f, color);
            Ring(vh, r, fill - soft, color);
            Ring(vh, r, fill + soft, Rim);
            Ring(vh, r, 1f - soft, Rim);
            Ring(vh, r, 1f + soft, clear);
        }

        // Four points at `size` of the full diamond, joined to the ring before.
        static void Ring(VertexHelper vh, Rect r, float size, Color colour)
        {
            int n = vh.currentVertCount;
            Vector2 middle = r.center, x = new Vector2(r.width / 2f * size, 0f), y = new Vector2(0f, r.height / 2f * size);
            vh.AddVert(middle + y, colour, Vector2.zero);
            vh.AddVert(middle + x, colour, Vector2.zero);
            vh.AddVert(middle - y, colour, Vector2.zero);
            vh.AddVert(middle - x, colour, Vector2.zero);
            if (n == 0) return;
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                vh.AddTriangle(n - 4 + i, n + i, n + next);
                vh.AddTriangle(n - 4 + i, n + next, n - 4 + next);
            }
        }
    }

    // A thin bar. The game doesn't smooth edges in its HUD, so a plain one only a few pixels thick gets thicker and thinner along its
    // length where the panel is tilted, and from row to row where it isn't.
    [RequireComponent(typeof(CanvasRenderer))]
    class Bar : MaskableGraphic
    {
        static readonly Vector2[] corners = new Vector2[4];

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 0f || r.height <= 0f || !canvas) return;

            Parts.OnScreen(rectTransform, canvas, corners);
            Vector2 low = corners[0], high = corners[1], end = corners[3];
            float pixels = Vector2.Distance(low, high);
            if (pixels < 0.01f) return;
            float pixel = r.height / pixels;

            if (Mathf.Abs(low.y - end.y) < 0.01f)
            {
                // Level, so whole pixels are sharp and every row comes out the same.
                float bottom = r.yMin + (Mathf.Round(low.y) - low.y) * pixel;
                Strip(vh, r, bottom, bottom + Mathf.Max(1f, Mathf.Round(pixels)) * pixel, color, color);
                return;
            }
            // Tilted, so the top and bottom each fade out over one pixel.
            float half = Mathf.Min(pixel, r.height) / 2f;
            Color solid = color, clear = color;
            solid.a *= Mathf.Min(1f, pixels);
            clear.a = 0f;
            Strip(vh, r, r.yMin - pixel / 2f, r.yMin + half, clear, solid);
            Strip(vh, r, r.yMin + half, r.yMax - half, solid, solid);
            Strip(vh, r, r.yMax - half, r.yMax + pixel / 2f, solid, clear);
        }

        static void Strip(VertexHelper vh, Rect r, float bottom, float top, Color below, Color above)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, bottom), below, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, top), above, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, top), above, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, bottom), below, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    static class PlayerBars
    {
        // Tune the look here. Sizes are for 14 point text and grow with the panel's own text size.
        static readonly Color Back = new Color(0.04f, 0.05f, 0.07f, 0.62f), Track = new Color(0.04f, 0.05f, 0.07f, 0.75f);
        static readonly Color ShareColour = new Color(0.84f, 0.85f, 0.89f, 1f);
        static readonly Color RuleColour = new Color(0.76f, 0.79f, 0.85f, 0.28f);   // faint, so it isn't taken for a player's bar
        const float TextSize = 14f, HeadSize = 16f, Width = 266f, Side = 10f, Gap = 8f, Top = 14f, HeadHeight = 25f, RowHeight = 30f;
        const float RuleY = 19.5f, RuleHeight = 0.75f;   // the line under each heading, in the gap that is there anyway
        const float IconSize = 25f, NameX = 32f, LineHeight = 17f, BarY = 20.5f, BarHeight = 2.4f, ShareWidth = 36f, Space = 6f;
        const float SourceGap = 8f, SourceHeight = 21f, SourceIcon = 19f, SourceNameX = 26f, GraphGap = 6f, GraphHeight = 108f, LeastGraph = 50f, LeastUnderHeading = 70f;
        const int SourcesShown = 3;

        class Heading
        {
            public TextMeshProUGUI Words;
            public Bar Rule;
        }

        class Row
        {
            public GameObject Root;
            public Face Face;
            public TextMeshProUGUI Name, Total, Share;
            public Bar Track, Fill;
        }

        class SourceRow
        {
            public GameObject Root;
            public Image Icon;
            public RawImage Portrait;
            public TextMeshProUGUI Name, Share;
        }

        static GameObject root;
        static Transform holder;
        static TextMeshProUGUI source;
        static Heading heading, sourceHeading, graphHeading;
        static RectTransform graphBox;
        static readonly List<Row> rows = new List<Row>();
        static readonly List<SourceRow> sourceRows = new List<SourceRow>();
        static float height;
        static int players, sourcesFound;
        static bool boardOpen;

        static bool Wanted { get { return Plugin.Style.Value != PanelStyle.Classic && Plugin.Section != null; } }

        public static void Hide()
        {
            if (root) Object.Destroy(root);
            root = null;
            holder = null;
            rows.Clear();
            sourceRows.Clear();
        }

        // Called each time the panel holding `text` is filled, so it costs nothing when the bars are already there.
        public static void Attach(Transform panel, TextMeshProUGUI text)
        {
            if (!Wanted || !panel || !text) { if (root) Hide(); return; }
            if (!root || holder != panel)
            {
                Hide();
                holder = panel;
                source = text;
                root = Parts.Block("PartyDamageBars", panel, text);
                var back = Parts.Add<Image>("Back", root.transform);
                back.color = Back;
                // Starts a little way down, clear of the text above.
                Parts.Stretch(back.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -Gap * source.fontSize / TextSize));
                heading = NewHeading("Heading", "Total Damage");
                sourceHeading = NewHeading("Sources Heading", "Your Top Sources");
                graphHeading = NewHeading("Graph Heading", "");
                graphBox = (RectTransform)new GameObject("Graph", typeof(RectTransform)).transform;
                graphBox.gameObject.layer = root.layer;
                graphBox.SetParent(root.transform, false);
                Refresh();
            }
            Parts.Place(root, panel, text, Width * source.fontSize / TextSize, height);
        }

        static TextMeshProUGUI Words(string name, Transform parent, TextAlignmentOptions alignment)
        {
            var made = Parts.Add<TextMeshProUGUI>(name, parent);
            made.font = source.font;
            made.color = Color.white;
            made.enableWordWrapping = false;
            made.alignment = alignment;
            return made;
        }

        static Heading NewHeading(string name, string words)
        {
            var made = new Heading { Words = Words(name, root.transform, TextAlignmentOptions.TopLeft), Rule = Parts.Add<Bar>(name + " Line", root.transform) };
            made.Words.text = words;
            made.Rule.color = RuleColour;
            return made;
        }

        static void Show(Heading head, bool shown)
        {
            head.Words.gameObject.SetActive(shown);
            head.Rule.gameObject.SetActive(shown);
        }

        // Puts a heading `y` down from the panel's top. It takes up HeadHeight.
        static void Place(Heading head, float y, float k)
        {
            head.Words.fontSize = HeadSize * k;
            Across(head.Words.rectTransform, y, HeadHeight, k);
            Across(head.Rule.rectTransform, y + RuleY, RuleHeight, k);
            head.Rule.SetVerticesDirty();   // drawn to fit the screen's pixels, like the bars
        }

        static Row RowAt(int i)
        {
            if (i == rows.Count)
            {
                var go = new GameObject("Player", typeof(RectTransform));
                go.layer = root.layer;
                go.transform.SetParent(root.transform, false);
                var made = new Row { Root = go, Face = new Face(go.transform) };
                made.Name = Words("Name", go.transform, TextAlignmentOptions.TopLeft);
                // A long name must not run into the total.
                made.Name.overflowMode = TextOverflowModes.Ellipsis;
                made.Name.richText = false;
                made.Total = Words("Total", go.transform, TextAlignmentOptions.TopRight);
                made.Share = Words("Share", go.transform, TextAlignmentOptions.TopRight);
                made.Share.color = ShareColour;
                made.Track = Parts.Add<Bar>("Track", go.transform);
                made.Track.color = Track;
                made.Fill = Parts.Add<Bar>("Fill", made.Track.transform);
                rows.Add(made);
            }
            rows[i].Root.SetActive(true);
            return rows[i];
        }

        static SourceRow SourceRowAt(int i)
        {
            if (i == sourceRows.Count)
            {
                var go = new GameObject("Source", typeof(RectTransform));
                go.layer = root.layer;
                go.transform.SetParent(root.transform, false);
                var made = new SourceRow { Root = go, Icon = Parts.Add<Image>("Icon", go.transform), Portrait = Parts.Add<RawImage>("Portrait", go.transform) };
                made.Icon.preserveAspect = true;
                made.Name = Words("Name", go.transform, TextAlignmentOptions.Left);
                made.Name.overflowMode = TextOverflowModes.Ellipsis;
                made.Name.enableAutoSizing = true;
                made.Share = Words("Share", go.transform, TextAlignmentOptions.Right);
                made.Share.color = ShareColour;
                sourceRows.Add(made);
            }
            sourceRows[i].Root.SetActive(true);
            return sourceRows[i];
        }

        // Yours is the player at this PC, dead or alive.
        static List<SourceShare> YourSources()
        {
            var you = LocalUserManager.GetFirstLocalUser();
            var master = you != null ? you.cachedMaster : null;
            return master ? Tracker.TopSources(master, SourcesShown) : new List<SourceShare>();
        }

        static bool ShowSources { get { return Plugin.SourcesInPlay.Value || boardOpen; } }

        // Tab changes what is in the panel, so it is filled again at once instead of at the next half second.
        public static void Watch()
        {
            bool open = false;
            foreach (var hud in HUD.readOnlyInstanceList) open |= hud.scoreboardPanel && hud.scoreboardPanel.activeInHierarchy;
            if (open == boardOpen) return;
            boardOpen = open;
            Refresh();
        }

        // Your sources and the graph, from `y` down. Returns where they end.
        static float Extras(float y, float k)
        {
            bool full = Plugin.Style.Value == PanelStyle.BarsAndYourSources;
            var top = full && ShowSources ? YourSources() : new List<SourceShare>();
            sourcesFound = top.Count;
            // Only the ones there is room for: a full party and a few objectives leave little under LookingGlass's stats.
            int fit = Mathf.Max(0, Mathf.FloorToInt(Room(y + SourceGap + HeadHeight, k) / SourceHeight));
            if (top.Count > fit) top.RemoveRange(fit, top.Count - fit);
            Show(sourceHeading, top.Count > 0);
            if (top.Count > 0)
            {
                y += SourceGap;
                Place(sourceHeading, y, k);
                y += HeadHeight;
            }
            for (int i = 0; i < top.Count; i++, y += SourceHeight)
            {
                var row = SourceRowAt(i);
                var look = top[i].Look;
                Across((RectTransform)row.Root.transform, y, SourceHeight, k);
                float middle = (SourceHeight - SourceIcon) / 2f;
                Parts.Box(row.Icon.rectTransform, 0f, middle * k, SourceIcon * k, SourceIcon * k);
                Parts.Box(row.Portrait.rectTransform, 0f, middle * k, SourceIcon * k, SourceIcon * k);
                row.Icon.sprite = look.Icon;
                row.Icon.color = look.Tint;
                row.Icon.enabled = look.Icon;
                row.Portrait.texture = look.Portrait;
                row.Portrait.enabled = look.Portrait;
                row.Share.fontSize = row.Name.fontSizeMax = TextSize * k;
                // A long name gets a little smaller before it is cut short.
                row.Name.fontSizeMin = row.Name.fontSizeMax * 0.75f;
                Parts.Stretch(row.Share.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                row.Share.text = top[i].Share < 0.01f ? "<1%" : (100 * top[i].Share).ToString("0") + "%";
                Parts.Stretch(row.Name.rectTransform, Vector2.zero, Vector2.one, new Vector2(SourceNameX * k, 0f), new Vector2(-row.Share.preferredWidth - Space * k, 0f));
                row.Name.text = look.Name;
            }
            for (int i = top.Count; i < sourceRows.Count; i++) sourceRows[i].Root.SetActive(false);

            // The graph takes what room is left, up to its full height.
            bool wanted = full && Plugin.ShowGraph.Value;
            float start = y + SourceGap + HeadHeight, tall = wanted ? Mathf.Min(GraphHeight, Room(start, k)) : 0f;
            // Its heading goes first when both don't fit, since the graph is worth more than its name.
            bool headed = tall >= LeastUnderHeading;
            if (wanted && !headed)
            {
                start = y + GraphGap;
                tall = Mathf.Min(GraphHeight, Room(start, k));
            }
            Show(graphHeading, headed);
            graphBox.gameObject.SetActive(tall >= LeastGraph);
            if (tall < LeastGraph) return y;
            if (headed)
            {
                graphHeading.Words.text = LiveGraph.Heading;
                Place(graphHeading, y + SourceGap, k);
            }
            y = start;
            Across(graphBox, y, tall, k);
            LiveGraph.Fill(graphBox, source, tall * k);
            return y + tall;
        }

        // For StatPriority: the room left under the players, and the height of a line of the stats above them. False while the panel
        // isn't laid out yet.
        public static bool StatsRoom(out float free, out float line)
        {
            free = line = 0f;
            if (!root || !root.activeInHierarchy || !source || source.textInfo == null || source.textInfo.lineCount < 2) return false;
            float k = source.fontSize / TextSize, room;
            if (!Measure(0f, k, out room)) return false;
            line = source.textInfo.lineInfo[1].lineHeight;
            free = (room - Top - HeadHeight - players * RowHeight) * k;
            return line > 1f;
        }

        // What your sources and a graph `graph` tall take up, in the panel's own size.
        public static float ExtrasHeight(bool sources, float graph)
        {
            if (Plugin.Style.Value != PanelStyle.BarsAndYourSources || !source) return 0f;
            int listed = sources ? sourcesFound : 0;
            float tall = listed > 0 ? SourceGap + HeadHeight + listed * SourceHeight : 0f;
            if (graph > 0f && Plugin.ShowGraph.Value) tall += SourceGap + HeadHeight + graph;
            return tall * source.fontSize / TextSize;
        }

        // How far the panel can go on below `y` before it is behind your skill icons or off the screen.
        // LookingGlass's panel is above them, and its own stats leave little room once a few players are listed.
        static float Room(float y, float k)
        {
            float room;
            return Measure(y, k, out room) ? room : GraphHeight;
        }

        static bool Measure(float y, float k, out float room)
        {
            room = 0f;
            var canvas = root.GetComponentInParent<Canvas>();
            float width = ((RectTransform)root.transform).rect.width;
            if (!canvas || width < 1f) return false;
            Parts.OnScreen((RectTransform)root.transform, canvas, panelAt);
            float pixels = Vector2.Distance(panelAt[1], panelAt[2]) / width * k;
            if (pixels < 0.01f) return false;
            float start = Mathf.Min(panelAt[1].y, panelAt[2].y) - y * pixels, floor = 0f;
            foreach (var hud in HUD.readOnlyInstanceList)
            {
                foreach (var icon in hud.skillIcons) floor = Mathf.Max(floor, Under(icon, start));
                foreach (var icon in hud.equipmentIcons) floor = Mathf.Max(floor, Under(icon, start));
            }
            room = Mathf.Floor((start - floor) / pixels - 2f);
            return true;
        }

        // The top of an icon that is in the panel's way anywhere below `start`, or 0. It can be above `start`: then there is no room.
        static float Under(Component icon, float start)
        {
            if (!icon || !icon.gameObject.activeInHierarchy) return 0f;
            var canvas = icon.GetComponentInParent<Canvas>();
            var rt = icon.transform as RectTransform;
            if (!canvas || !rt) return 0f;
            Parts.OnScreen(rt, canvas, iconAt);
            float top = Mathf.Max(iconAt[1].y, iconAt[2].y), bottom = Mathf.Min(iconAt[0].y, iconAt[3].y);
            return bottom < start && iconAt[2].x > panelAt[1].x && iconAt[1].x < panelAt[2].x ? top : 0f;
        }

        static readonly Vector2[] panelAt = new Vector2[4], iconAt = new Vector2[4];

        // A strip the width of the panel, `y` down from its top.
        static void Across(RectTransform strip, float y, float tall, float k)
        {
            Parts.Stretch(strip, new Vector2(0f, 1f), Vector2.one, new Vector2(Side * k, -(y + tall) * k), new Vector2(-Side * k, -y * k));
        }

        public static void Refresh()
        {
            if (!root) return;
            var listed = Tracker.Rows();
            players = listed.Count;
            double all = listed.Sum(p => (double)p.Total), most = players > 0 ? listed[0].Total : 0;
            float k = source.fontSize / TextSize;
            Place(heading, Top, k);
            for (int i = 0; i < players; i++)
            {
                var p = listed[i];
                var row = RowAt(i);
                float y = Top + HeadHeight + i * RowHeight;
                Across((RectTransform)row.Root.transform, y, RowHeight, k);

                Color colour = Tracker.Colour(p.Key);
                Parts.Box(row.Face.Back.rectTransform, 0f, 0f, IconSize * k, IconSize * k);
                row.Face.Show(Tracker.Portrait(p.Master), colour, Tracker.SharesIcon(p, listed));

                Line(row.Total, NameX, ShareWidth, k);
                Line(row.Share, NameX, 0f, k);
                row.Total.text = Tracker.Short(p.Total, true);
                // The name gets all the room its own total leaves.
                Line(row.Name, NameX, ShareWidth + Space + row.Total.preferredWidth / k, k);
                row.Name.text = p.Name;
                row.Share.text = all > 0 ? (100 * p.Total / all).ToString("0") + "%" : "";

                Parts.Stretch(row.Track.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(NameX * k, -(BarY + BarHeight) * k), new Vector2(0f, -BarY * k));
                Parts.Stretch(row.Fill.rectTransform, Vector2.zero, new Vector2(most > 0 ? (float)(p.Total / most) : 0f, 1f), Vector2.zero, Vector2.zero);
                row.Fill.color = colour;
                // The bars are drawn to fit the screen's pixels, which change with the resolution and where the panel is.
                row.Track.SetVerticesDirty();
                row.Fill.SetVerticesDirty();
            }
            for (int i = players; i < rows.Count; i++) rows[i].Root.SetActive(false);
            height = Extras(Top + HeadHeight + players * RowHeight, k) * k;
        }

        // Text along the top of a row, from `left` to `right` in from its sides.
        static void Line(TextMeshProUGUI words, float left, float right, float k)
        {
            words.fontSize = TextSize * k;
            Parts.Stretch(words.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left * k, -LineHeight * k), new Vector2(-right * k, 0f));
        }
    }
}
