// The Short panel style: a heading, then for each player their survivor's icon, name, total, share of the team's damage and a bar.
// The bars are measured against whoever has the most, so the leader's is always full.
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyDamage
{
    // What the Short style and the live graph are both made from.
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

    // A survivor's portrait with an edge in the player's colour.
    class Face
    {
        const float EdgeWidth = 1.5f;
        static readonly Color Back = new Color(0.07f, 0.08f, 0.11f, 1f);

        public readonly Image Edge;
        readonly RawImage picture;

        public Face(Transform parent)
        {
            Edge = Parts.Add<Image>("Icon", parent);
            // Portraits are partly see-through, so a solid back keeps the lines and other icons from showing in them.
            var back = Parts.Add<Image>("Back", Edge.transform);
            back.color = Back;
            picture = Parts.Add<RawImage>("Face", Edge.transform);
            var edge = new Vector2(EdgeWidth, EdgeWidth);
            Parts.Stretch(back.rectTransform, Vector2.zero, Vector2.one, edge, -edge);
            Parts.Stretch(picture.rectTransform, Vector2.zero, Vector2.one, edge, -edge);
        }

        public void Show(Texture portrait, Color colour)
        {
            Edge.color = colour;
            picture.texture = portrait;
            picture.enabled = portrait;
        }
    }

    static class PlayerBars
    {
        // Tune the look here. Sizes are for 14 point text and grow with the panel's own text size.
        static readonly Color Back = new Color(0.04f, 0.05f, 0.07f, 0.62f), Track = new Color(0.04f, 0.05f, 0.07f, 0.75f);
        static readonly Color ShareColour = new Color(0.84f, 0.85f, 0.89f, 1f);
        const float TextSize = 14f, HeadSize = 16f, Width = 266f, Side = 10f, Gap = 8f, Top = 14f, HeadHeight = 25f, RowHeight = 30f;
        const float IconSize = 25f, NameX = 32f, LineHeight = 17f, BarY = 18f, BarHeight = 6f, ShareWidth = 36f, Space = 6f;

        class Row
        {
            public GameObject Root;
            public Face Face;
            public TextMeshProUGUI Name, Total, Share;
            public Image Track, Fill;
        }

        static GameObject root;
        static Transform holder;
        static TextMeshProUGUI source, heading;
        static readonly List<Row> rows = new List<Row>();
        static float height;

        static bool Wanted { get { return Plugin.Style.Value == PanelStyle.Short && Plugin.Section != null; } }

        public static void Hide()
        {
            if (root) Object.Destroy(root);
            root = null;
            holder = null;
            rows.Clear();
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
                heading = Words("Heading", root.transform, TextAlignmentOptions.TopLeft);
                heading.text = "Total Damage";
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
                made.Track = Parts.Add<Image>("Track", go.transform);
                made.Track.color = Track;
                made.Fill = Parts.Add<Image>("Fill", made.Track.transform);
                rows.Add(made);
            }
            rows[i].Root.SetActive(true);
            return rows[i];
        }

        public static void Refresh()
        {
            if (!root) return;
            var players = Tracker.Rows();
            double all = players.Sum(p => (double)p.Total), most = players.Count > 0 ? players[0].Total : 0;
            float k = source.fontSize / TextSize;
            heading.fontSize = HeadSize * k;
            Parts.Stretch(heading.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(Side * k, -(Top + HeadHeight) * k), new Vector2(-Side * k, -Top * k));
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                var row = RowAt(i);
                float y = Top + HeadHeight + i * RowHeight;
                Parts.Stretch((RectTransform)row.Root.transform, new Vector2(0f, 1f), Vector2.one, new Vector2(Side * k, -(y + RowHeight) * k), new Vector2(-Side * k, -y * k));

                Color colour = Tracker.Colour(p.Key);
                Parts.Box(row.Face.Edge.rectTransform, 0f, 0f, IconSize * k, IconSize * k);
                row.Face.Show(Tracker.Portrait(p.Master), colour);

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
            }
            for (int i = players.Count; i < rows.Count; i++) rows[i].Root.SetActive(false);
            height = (Top + HeadHeight + players.Count * RowHeight) * k;
        }

        // Text along the top of a row, from `left` to `right` in from its sides.
        static void Line(TextMeshProUGUI words, float left, float right, float k)
        {
            words.fontSize = TextSize * k;
            Parts.Stretch(words.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left * k, -LineHeight * k), new Vector2(-right * k, 0f));
        }
    }
}
