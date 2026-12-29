// The two drawn panel styles. Both have a heading, then for each player their survivor's icon, name, total, share of the team's
// damage and a bar. The bars are measured against whoever has the most, so the leader's is always full.
// Bars And Your Sources adds what most of your own damage came from, and the live graph.
using System.Collections.Generic;
using System.Linq;
using ChromaShared;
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
        // `textHeight` is the text's own when it isn't what the text would like.
        public static void Place(GameObject root, Transform panel, TextMeshProUGUI text, float alone, float height, float textHeight = -1f)
        {
            var rt = (RectTransform)root.transform;
            var layout = root.GetComponent<LayoutElement>();
            if (layout.preferredHeight != height) layout.minHeight = layout.preferredHeight = height;
            if (text.transform == panel)
            {
                // PartyDamage's own panel, or LookingGlass's detached one, so hang below its last line.
                rt.sizeDelta = new Vector2(alone, height);
                rt.anchoredPosition = new Vector2(0f, string.IsNullOrEmpty(text.text) ? 0f : textHeight >= 0f ? -textHeight : -text.preferredHeight);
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

    // What goes under LookingGlass's stats, or in PartyDamage's own panel. It picks what to show by how much room there is, down to
    // the skill icons, and with the scoreboard open its titles and players can be pressed.
    static class PlayerBars
    {
        // Tune the look here. Sizes are for 14 point text and grow with the panel's own text size.
        public static readonly Color Back = new Color(0.04f, 0.05f, 0.07f, 0.62f);
        static readonly Color Track = new Color(0.04f, 0.05f, 0.07f, 0.75f);
        static readonly Color ShareColour = new Color(0.84f, 0.85f, 0.89f, 1f);
        static readonly Color RuleColour = new Color(0.76f, 0.79f, 0.85f, 0.28f);   // faint, so it isn't taken for a player's bar
        const float TextSize = 14f, HeadSize = 16f, SumSize = 12.5f, Width = 266f, Side = 10f, Gap = 8f, Top = 14f, HeadHeight = 25f, Foot = 4f;
        const float RuleY = 19.5f, RuleHeight = 0.75f;   // the line under each heading, in the gap that is there anyway
        const float RowHeight = 30f, ThinRow = 21f, LineHeight = 17f, ShareWidth = 36f, Space = 6f;
        const float SourceGap = 8f, SourceHeight = 21f, SourceIcon = 19f, SourceNameX = 26f, GraphHeight = 108f, MoreHeight = 18f;
        const float BestHeight = 58f, BestIcon = 38f, ArrowRoom = 16f;
        const float MarkWidth = 3f, MarkGap = 3f;       // the bar beside the player whose sources show, in their colour
        const int SourcesShown = 3, SourcesOnBoard = 15;

        class Title
        {
            public TextMeshProUGUI Words, Sum;
            public Bar Rule;
            public Chevron Arrow;
        }

        class Player
        {
            public Image Mark;
            public Face Face;
            public TextMeshProUGUI Name, Total, Share;
            public Bar Track, Fill;
        }

        class Source
        {
            public Image Icon;
            public RawImage Portrait;
            public TextMeshProUGUI Name, Share;
        }

        // One way to fill the room. They are tried in order, and each gives up a little more than the one before.
        class Step
        {
            public int Sources = None;  // how many, or None, which also takes their title
            public float Graph;         // its least height, 0 for none
            public int Hide = StatPriority.Last + 1;    // stats of this level and up may hide
            public bool Best, Thin;
            public int Players = int.MaxValue;
        }
        const int None = -1;

        static GameObject root;
        static Transform holder;
        static TextMeshProUGUI source;
        static SlideBox box;
        static GraphicRaycaster mouse;      // ours, on LookingGlass's panel, which has none of its own
        static float builtSize, roomUsed;
        static CharacterMaster picked;      // whose sources show, null for your own
        static bool playersShut, sourcesShut;
        static readonly Glide live = new Glide(0f);     // 1 while the parts to press show

        public static bool GraphShut;
        public static bool BoardOpen { get; private set; }

        static bool Wanted { get { return Plugin.Style.Value != PanelStyle.Classic && Plugin.Section != null; } }
        static bool Full { get { return Plugin.Style.Value == PanelStyle.BarsAndYourSources; } }
        public static bool WantsBigGraph { get { return root && Full && BoardOpen && Plugin.ShowGraph.Value; } }
        public static TMP_FontAsset Font { get { return source ? source.font : null; } }

        public static void Hide()
        {
            if (mouse) Object.Destroy(mouse);
            StatLines.Detach();
            BigGraph.Hide();
            if (root) Object.Destroy(root);
            root = null;
            holder = null;
            box = null;
            mouse = null;
            roomUsed = 0f;
        }

        // Called each time the panel holding `text` is filled, so it costs nothing when the bars are already there.
        public static void Attach(Transform panel, TextMeshProUGUI text)
        {
            if (!Wanted || !panel || !text) { if (root) Hide(); return; }
            if (!root || holder != panel || builtSize != text.fontSize)
            {
                Hide();
                holder = panel;
                source = text;
                builtSize = text.fontSize;
                root = Parts.Block("PartyDamageBars", panel, text);
                float k = source.fontSize / TextSize;
                box = new SlideBox("Damage", root.transform, Back) { Shift = Motion.Shift * k / 1.4f };
                // Starts a little way down, clear of the text above.
                box.Rect.anchoredPosition = new Vector2(0f, -Gap * k);
                var canvas = root.GetComponentInParent<Canvas>();
                if (canvas && !canvas.GetComponent<GraphicRaycaster>()) mouse = canvas.gameObject.AddComponent<GraphicRaycaster>();
                LookForBoard();
                if (mouse) mouse.enabled = BoardOpen;
                if (Plugin.Integrated) StatLines.Attach(text);
                Refresh(true);
            }
            Stack();
        }

        static void Stack()
        {
            float k = source.fontSize / TextSize;
            Parts.Place(root, holder, source, Width * k, box.Shown ? Gap * k + box.Height.Value : 0f, StatLines.Here ? StatLines.Height : -1f);
        }

        public static void LookForBoard()
        {
            bool open = false;
            foreach (var hud in HUD.readOnlyInstanceList) open |= Board.Open(hud);
            BoardOpen = open;
        }

        // Every frame while the panel is on.
        static float holderAt, nextLook;    // where the panel was when it was last filled

        public static void Animate()
        {
            if (!root) { BigGraph.Hide(); return; }
            bool was = BoardOpen;
            LookForBoard();
            if (BoardOpen != was || live.Target != (BoardOpen ? 1f : 0f))
            {
                if (!BoardOpen) { picked = null; StatLines.Editing = false; }
                if (mouse) mouse.enabled = BoardOpen;
                live.To(BoardOpen ? 1f : 0f, Motion.PartSeconds, 0f);
                Refresh();
            }
            // The objective above has grown or shrunk. Waiting for the next look would leave the panel over your skills until then.
            else if (Mathf.Abs(holder.localPosition.y - holderAt) > 3f && Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 0.05f;
                Refresh();
            }
            float step = Motion.Step;
            bool lights = live.Moving;
            live.Step(step);
            StatLines.Step(step);
            box.Step(step);
            if (lights) foreach (var title in titles) Light(title);
            BigGraph.Animate(step);
            Stack();
        }

        // ---- choosing what fits

        static List<Step> Steps(int players, int sources)
        {
            var steps = new List<Step>();
            int low = Mathf.Min(SourcesShown, sources), mid = Mathf.Min(5, sources), last = StatPriority.Last;
            if (!Full) { for (int hide = last + 1; hide >= 1; hide--) steps.Add(new Step { Hide = hide }); steps.Add(new Step { Hide = 1, Thin = true }); }
            else if (BoardOpen && sources == 0) for (int hide = last + 1; hide >= 1; hide--) steps.Add(new Step { Hide = hide });
            else if (BoardOpen)
            {
                for (int n = sources; n >= mid; n--) steps.Add(new Step { Sources = n, Best = true });
                for (int n = sources; n >= mid; n--) steps.Add(new Step { Sources = n });
                for (int n = mid; n >= low; n--) steps.Add(new Step { Sources = n, Hide = last });
                steps.Add(new Step { Sources = low, Hide = 2 });
                steps.Add(new Step { Sources = low, Hide = 2, Thin = true });
                for (int n = low; n >= 1; n--) steps.Add(new Step { Sources = n, Hide = 1, Thin = true });
            }
            else
            {
                int n = sources > 0 ? low : None;
                float graph = Plugin.ShowGraph.Value ? 1f : 0f;
                steps.Add(new Step { Sources = n, Graph = 108f * graph });
                steps.Add(new Step { Sources = n, Graph = 108f * graph, Hide = 3 });
                steps.Add(new Step { Sources = n, Graph = 85f * graph, Hide = 3 });
                steps.Add(new Step { Sources = n, Graph = 85f * graph, Hide = 2 });
                steps.Add(new Step { Sources = n, Graph = 60f * graph, Hide = 2 });
                steps.Add(new Step { Sources = n, Graph = 60f * graph, Hide = 2, Thin = true });
                for (; n >= 1; n--) steps.Add(new Step { Sources = n, Graph = 60f * graph, Hide = 1, Thin = true });
                steps.Add(new Step { Graph = 60f * graph, Hide = 1, Thin = true });
            }
            for (int shown = players; shown >= 1; shown--) steps.Add(new Step { Hide = 1, Thin = true, Players = shown });
            return steps;
        }

        // From the end of the stats to the end of the panel.
        static float Needs(Step step, int players)
        {
            int shown = playersShut ? 0 : Mathf.Min(step.Players, players);
            float tall = Top + HeadHeight + shown * (step.Thin ? ThinRow : RowHeight) + (shown < players && !playersShut ? MoreHeight : 0f) + Foot;
            if (step.Sources != None) tall += SourceGap + HeadHeight + (sourcesShut ? 0 : step.Sources) * SourceHeight + (step.Best && !sourcesShut ? BestHeight : 0f);
            if (step.Graph > 0f && !GraphShut) tall += SourceGap + HeadHeight + step.Graph;
            return tall;
        }

        public static void Refresh(bool now = false)
        {
            if (!root) return;
            float k = source.fontSize / TextSize, width = ((RectTransform)root.transform).rect.width;
            if (width < 1f) width = Width * k;
            var rows = Tracker.Rows();
            var user = LocalUserManager.GetFirstLocalUser();
            var you = user != null ? user.cachedMaster : null;
            if (!picked || !rows.Any(r => r.Master == picked) || picked == you) picked = null;
            var whose = rows.FirstOrDefault(r => r.Master == (picked ? picked : you));
            var top = Full && whose != null && (BoardOpen || Plugin.SourcesInPlay.Value) ? Tracker.TopSources(whose.Master, BoardOpen ? SourcesOnBoard : SourcesShown) : new List<SourceShare>();

            // The HUD sways a little as you move, so the room has to change by more than that to count.
            float room = Room(k);
            holderAt = holder.localPosition.y;
            if (Mathf.Abs(room - roomUsed) > 3f) roomUsed = room;
            room = roomUsed;

            float fixedStats = StatLines.FixedHeight(room * k) / k;
            var stats = StatLines.All;
            Step step = null;
            foreach (var s in Steps(rows.Count, top.Count))
            {
                float left = room - Needs(s, rows.Count);
                if (fixedStats >= 0f) { if (fixedStats > left) continue; }
                else
                {
                    stats = StatPriority.Keep(StatLines.All, s.Hide, Mathf.FloorToInt((left - StatLines.HeightOf(1) / k) * k / StatLines.LineHeight + 1f));
                    if (stats == null) continue;
                }
                step = s;
                break;
            }
            // Not even one player fits under what is pinned.
            if (step == null && fixedStats < 0f) stats = StatPriority.Keep(StatLines.All, 1, Mathf.FloorToInt(room * k / StatLines.LineHeight)) ?? StatLines.All.Where(l => StatPriority.Of(l.Name) == StatPriority.Pinned).ToList();
            StatLines.Show(stats, room * k, now);
            float statsTall = fixedStats >= 0f ? fixedStats : StatLines.HeightOf(stats.Sum(l => l.Rows)) / k;

            box.Begin();
            titles.Clear();
            float y = Top - Gap;
            if (step != null) y = Fill(step, rows, whose, top, room - statsTall - Needs(step, rows.Count), width / k, k);
            box.End(step != null ? y * k : 0f, width, now);
            BigGraph.Refresh();
        }

        static float Fill(Step step, List<Tracker.Row> rows, Tracker.Row whose, List<SourceShare> top, float spare, float width, float k)
        {
            float y = Top - Gap, inner = width - 2f * Side;
            double all = rows.Sum(p => (double)p.Total), most = rows.Count > 0 ? rows[0].Total : 0;
            Head("Total Damage", "Total Damage", playersShut ? Tracker.Short((ulong)all, true) : "", y, inner, k, playersShut, () => { playersShut = !playersShut; Refresh(); });
            y += HeadHeight;

            int shown = playersShut ? 0 : Mathf.Min(step.Players, rows.Count);
            float tall = step.Thin ? ThinRow : RowHeight;
            for (int i = 0; i < shown; i++, y += tall)
                FillPlayer(box.Put("Player " + rows[i].Master.GetInstanceID(), Side * k, y * k, inner * k, tall * k), rows[i], rows, all, most, BoardOpen && Full && rows[i] == whose, k);
            if (shown < rows.Count && !playersShut)
            {
                var more = box.Put("More", Side * k, y * k, inner * k, MoreHeight * k);
                if (more.Holds == null) more.Holds = Filling(Words("Words", more.Rect, TextAlignmentOptions.Left, 13f * k, Widgets.Quiet));
                ((TextMeshProUGUI)more.Holds).text = "+" + (rows.Count - shown) + " more";
                y += MoreHeight;
            }

            if (step.Sources != None)
            {
                y += SourceGap;
                string id = " " + whose.Master.GetInstanceID();
                Head("Sources" + id, picked ? whose.Name + "'s Sources" : "Your Top Sources", "", y, inner, k, sourcesShut, () => { sourcesShut = !sourcesShut; Refresh(); });
                y += HeadHeight;
                for (int i = 0; !sourcesShut && i < step.Sources; i++, y += SourceHeight)
                    FillSource(box.Put("Source " + i + id, Side * k, y * k, inner * k, SourceHeight * k), top[i], k);
                if (step.Best && !sourcesShut)
                {
                    FillBest(box.Put("Best" + id, Side * k, (y + 10f) * k, inner * k, (BestHeight - 14f) * k), whose, k);
                    y += BestHeight;
                }
            }

            if (step.Graph > 0f && !GraphShut)
            {
                float graph = Mathf.Min(GraphHeight, step.Graph + spare);
                Head("Graph Title", LiveGraph.Heading, "", y + SourceGap, inner, k, false, null);
                y += SourceGap + HeadHeight;
                var part = box.Put("Graph", Side * k, y * k, inner * k, graph * k);
                if (part.Holds == null)
                {
                    part.Holds = new GraphView(part.Rect, source.font, source.fontSize * 0.7f, 1f);
                    part.RollsShut = true;
                }
                ((GraphView)part.Holds).Refresh(graph * k);
                y += graph;
            }
            return y + Foot;
        }

        // ---- what is in it

        static readonly List<Title> titles = new List<Title>();

        static TextMeshProUGUI Words(string name, Transform parent, TextAlignmentOptions alignment, float size, Color colour)
        {
            return Widgets.Words(name, parent, source.font, alignment, size, colour);
        }

        // Too long for its place, it gets a little smaller before it is cut short.
        public static void Shrinks(TextMeshProUGUI words, float least)
        {
            words.fontSizeMax = words.fontSize;
            words.fontSizeMin = words.fontSize * least;
            words.enableAutoSizing = true;
        }

        static TextMeshProUGUI Filling(TextMeshProUGUI words)
        {
            Parts.Stretch(words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return words;
        }

        // `sum` is what a folded part comes down to. `fold` is null for a title that can't be pressed.
        static void Head(string key, string words, string sum, float y, float inner, float k, bool shut, System.Action fold)
        {
            var part = box.Put(key, Side * k, y * k, inner * k, HeadHeight * k);
            var title = part.Holds as Title;
            if (title == null)
            {
                part.Holds = title = new Title();
                if (fold != null)
                {
                    var hit = Parts.Add<Image>("Hit", part.Rect);
                    Parts.Stretch(hit.rectTransform, Vector2.zero, Vector2.one, new Vector2(-6f * k, 2f * k), new Vector2(6f * k, 3f * k));
                    Press.On(hit, Color.clear, Widgets.Over, fold);
                }
                title.Words = Filling(Words("Words", part.Rect, TextAlignmentOptions.TopLeft, HeadSize * k, Color.white));
                title.Words.overflowMode = TextOverflowModes.Ellipsis;
                title.Words.richText = false;
                Shrinks(title.Words, 0.75f);
                title.Sum = Filling(Words("Sum", part.Rect, TextAlignmentOptions.TopRight, SumSize * k, Widgets.Quiet));
                title.Sum.overflowMode = TextOverflowModes.Ellipsis;
                title.Rule = Parts.Add<Bar>("Line", part.Rect);
                title.Rule.color = RuleColour;
                Parts.Stretch(title.Rule.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -(RuleY + RuleHeight) * k), new Vector2(0f, -RuleY * k));
                if (fold != null)
                {
                    title.Arrow = Parts.Add<Chevron>("Arrow", part.Rect);
                    Parts.Stretch(title.Arrow.rectTransform, Vector2.one, Vector2.one, new Vector2(-10f * k, -15f * k), new Vector2(0f, -4f * k));
                }
            }
            title.Words.text = words;
            title.Sum.text = sum;
            if (title.Arrow) title.Arrow.Shut = shut;
            title.Rule.SetVerticesDirty();      // drawn to fit the screen's pixels, like the bars
            titles.Add(title);
            Light(title);
        }

        // The arrow shows only while it can be pressed, and what is beside it makes room.
        static void Light(Title title)
        {
            if (!title.Words) return;
            float k = source.fontSize / TextSize, room = title.Arrow ? ArrowRoom * k * live.Value : 0f;
            if (title.Arrow) title.Arrow.color = new Color(1f, 1f, 1f, live.Value);
            title.Sum.rectTransform.offsetMax = new Vector2(-room, -2.5f * k);
            float used = title.Sum.text.Length > 0 ? title.Words.GetPreferredValues(title.Words.text).x + Space * k : 0f;
            title.Sum.rectTransform.offsetMin = new Vector2(used, 0f);
            // Always clear of the arrow, or a long title would change size as that comes and goes.
            title.Words.rectTransform.offsetMax = new Vector2(title.Arrow ? -ArrowRoom * k : 0f, 0f);
        }

        static void FillPlayer(SlidePart part, Tracker.Row p, List<Tracker.Row> rows, double all, double most, bool chosen, float k)
        {
            var row = part.Holds as Player;
            if (row == null)
            {
                part.Holds = row = new Player();
                var hit = Parts.Add<Image>("Hit", part.Rect);
                Parts.Stretch(hit.rectTransform, Vector2.zero, Vector2.one, new Vector2(-6f * k, 0.5f * k), new Vector2(6f * k, 3f * k));
                var master = p.Master;
                Press.On(hit, Color.clear, Widgets.Over, () => { picked = master; sourcesShut = false; Refresh(); });
                row.Mark = Parts.Add<Image>("Mark", part.Rect);
                row.Face = new Face(part.Rect);
                row.Name = Words("Name", part.Rect, TextAlignmentOptions.TopLeft, TextSize * k, Color.white);
                // A long name must not run into the total.
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                row.Name.richText = false;
                row.Total = Words("Total", part.Rect, TextAlignmentOptions.TopRight, TextSize * k, Color.white);
                row.Share = Words("Share", part.Rect, TextAlignmentOptions.TopRight, TextSize * k, ShareColour);
                row.Track = Parts.Add<Bar>("Track", part.Rect);
                row.Track.color = Track;
                row.Fill = Parts.Add<Bar>("Fill", row.Track.transform);
                part.Resized = LayPlayer;
            }
            Color colour = Tracker.Colour(p.Key);
            row.Mark.enabled = chosen;
            row.Mark.color = colour;
            row.Face.Show(Tracker.Portrait(p.Master), colour, Tracker.SharesIcon(p, rows));
            row.Total.text = Tracker.Short(p.Total, true);
            row.Name.text = p.Name;
            row.Share.text = all > 0 ? (100 * p.Total / all).ToString("0") + "%" : "";
            Parts.Stretch(row.Fill.rectTransform, Vector2.zero, new Vector2(most > 0 ? (float)(p.Total / most) : 0f, 1f), Vector2.zero, Vector2.zero);
            row.Fill.color = colour;
            LayPlayer(part);
        }

        // Between a full row and a thin one it is part of the way from one to the other.
        static void LayPlayer(SlidePart part)
        {
            var row = (Player)part.Holds;
            float k = source.fontSize / TextSize, thin = part.Height > 0f ? Mathf.InverseLerp(RowHeight, ThinRow, part.Height / k) : 0f;
            float icon = Mathf.Lerp(25f, 17f, thin), left = Mathf.Lerp(32f, 24f, thin), barY = Mathf.Lerp(20.5f, 16.5f, thin), bar = Mathf.Lerp(2.4f, 1.8f, thin);
            Parts.Box(row.Face.Back.rectTransform, 0f, 0f, icon * k, icon * k);
            Parts.Box(row.Mark.rectTransform, -(MarkGap + MarkWidth) * k, 0f, MarkWidth * k, icon * k);
            Line(row.Total, left, ShareWidth, k);
            Line(row.Share, left, 0f, k);
            // The name gets all the room its own total leaves.
            Line(row.Name, left, ShareWidth + Space + row.Total.preferredWidth / k, k);
            Parts.Stretch(row.Track.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left * k, -(barY + bar) * k), new Vector2(0f, -barY * k));
            // The bars are drawn to fit the screen's pixels, which change with the resolution and where the panel is.
            row.Track.SetVerticesDirty();
            row.Fill.SetVerticesDirty();
        }

        // Text along the top of a row, from `left` to `right` in from its sides.
        static void Line(TextMeshProUGUI words, float left, float right, float k)
        {
            Parts.Stretch(words.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left * k, -LineHeight * k), new Vector2(-right * k, 0f));
        }

        static string Percent(float share) { return share < 0.01f ? "<1%" : (100 * share).ToString("0") + "%"; }

        static Source Picture(SlidePart part, float size, float y)
        {
            var made = new Source { Icon = Parts.Add<Image>("Icon", part.Rect), Portrait = Parts.Add<RawImage>("Portrait", part.Rect) };
            made.Icon.preserveAspect = true;
            Parts.Box(made.Icon.rectTransform, 0f, y, size, size);
            Parts.Box(made.Portrait.rectTransform, 0f, y, size, size);
            return made;
        }

        static void Look(Source row, SourceLook look)
        {
            row.Icon.sprite = look != null ? look.Icon : null;
            row.Icon.color = look != null ? look.Tint : Color.white;
            row.Icon.enabled = look != null && look.Icon;
            row.Portrait.texture = look != null ? look.Portrait : null;
            row.Portrait.enabled = look != null && look.Portrait;
        }

        static void FillSource(SlidePart part, SourceShare share, float k)
        {
            var row = part.Holds as Source;
            if (row == null)
            {
                part.Holds = row = Picture(part, SourceIcon * k, (SourceHeight - SourceIcon) / 2f * k);
                row.Name = Words("Name", part.Rect, TextAlignmentOptions.Left, TextSize * k, Color.white);
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                Shrinks(row.Name, 0.75f);
                row.Share = Filling(Words("Share", part.Rect, TextAlignmentOptions.Right, TextSize * k, ShareColour));
            }
            Look(row, share.Look);
            row.Share.text = Percent(share.Share);
            Parts.Stretch(row.Name.rectTransform, Vector2.zero, Vector2.one, new Vector2(SourceNameX * k, 0f), new Vector2(-row.Share.preferredWidth - Space * k, 0f));
            row.Name.text = share.Look.Name;
        }

        static void FillBest(SlidePart part, Tracker.Row whose, float k)
        {
            var row = part.Holds as Source;
            if (row == null)
            {
                part.Holds = row = Picture(part, BestIcon * k, 2f * k);
                row.Share = Words("Amount", part.Rect, TextAlignmentOptions.TopLeft, 17f * k, Color.white);
                Parts.Box(row.Share.rectTransform, (BestIcon + 8f) * k, 2f * k, part.Wide - (BestIcon + 8f) * k, 21f * k);
                row.Name = Words("Words", part.Rect, TextAlignmentOptions.TopLeft, 13f * k, Widgets.Quiet);
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                Shrinks(row.Name, 0.73f);
                Parts.Box(row.Name.rectTransform, (BestIcon + 8f) * k, 22f * k, part.Wide - (BestIcon + 8f) * k, 18f * k);
            }
            SourceLook look;
            string words = Tracker.BestWords(whose, out look);
            Look(row, look);
            row.Share.text = Tracker.Format(whose.Best);
            row.Name.text = "Biggest Hit" + (words.Length > 0 ? ": " + words : "");
        }

        // ---- where it is on the screen

        // How far it is from the top of the stats down to your skill icons, or to the end of the screen. Measured along both edges of
        // the panel, since one is nearer to you than the other where the HUD is tilted.
        static float Room(float k)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            var panel = holder as RectTransform;
            if (!canvas || !panel || panel.rect.width < 1f) return roomUsed;
            source.rectTransform.GetWorldCorners(world);
            float top = panel.InverseTransformPoint(world[1]).y;
            Vector2 left = At(canvas, panel, panel.rect.xMin, top), right = At(canvas, panel, panel.rect.xMax, top);
            float leftScale = (left.y - At(canvas, panel, panel.rect.xMin, top - 100f).y) / 100f, rightScale = (right.y - At(canvas, panel, panel.rect.xMax, top - 100f).y) / 100f;
            if (leftScale < 0.01f || rightScale < 0.01f) return roomUsed;
            float floor = 0f, start = Mathf.Min(left.y, right.y);
            foreach (var hud in HUD.readOnlyInstanceList)
            {
                foreach (var icon in hud.skillIcons) floor = Mathf.Max(floor, Under(icon, start, left.x, right.x));
                foreach (var icon in hud.equipmentIcons) floor = Mathf.Max(floor, Under(icon, start, left.x, right.x));
            }
            return Mathf.Floor(Mathf.Min((left.y - floor) / leftScale, (right.y - floor) / rightScale) / k - 3f);
        }

        static Vector2 At(Canvas canvas, RectTransform panel, float x, float y)
        {
            var camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(camera, panel.TransformPoint(x, y, 0f));
        }

        // The top of an icon that is in the panel's way anywhere below `start`, or 0. It can be above `start`: then there is no room.
        static float Under(Component icon, float start, float left, float right)
        {
            if (!icon || !icon.gameObject.activeInHierarchy) return 0f;
            var canvas = icon.GetComponentInParent<Canvas>();
            var rt = icon.transform as RectTransform;
            if (!canvas || !rt) return 0f;
            Parts.OnScreen(rt, canvas, iconAt);
            float top = Mathf.Max(iconAt[1].y, iconAt[2].y), bottom = Mathf.Min(iconAt[0].y, iconAt[3].y);
            return bottom < start && iconAt[2].x > left && iconAt[1].x < right ? top : 0f;
        }

        static readonly Vector2[] iconAt = new Vector2[4];
        static readonly Vector3[] world = new Vector3[4];
    }
}
