// The buttons and small drawn parts of the panels, for the parts of them that can be pressed while the scoreboard is open.
using System;
using ChromaShared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyDamage
{
    static class Widgets
    {
        // Tune the colours here.
        public static readonly Color Quiet = new Color(0.86f, 0.88f, 0.92f, 1f);            // words that matter less
        public static readonly Color Over = new Color(0.75f, 0.80f, 0.92f, 0.16f);          // a title or a player under the mouse
        static readonly Color Rest = new Color(0.20f, 0.25f, 0.31f, 1f), RestOver = new Color(0.29f, 0.37f, 0.45f, 1f), RestEdge = new Color(0.52f, 0.54f, 0.58f, 1f);
        static readonly Color On = new Color(0.05f, 0.28f, 0.27f, 1f), OnOver = new Color(0.07f, 0.38f, 0.36f, 1f);
        public static readonly Color OnEdge = new Color(0.41f, 0.81f, 0.80f, 1f);
        static readonly Color Pin = new Color(0.54f, 0.35f, 0f, 1f), PinOver = new Color(0.65f, 0.44f, 0.05f, 1f), PinEdge = new Color(1f, 0.78f, 0.34f, 1f);

        public static TextMeshProUGUI Words(string name, Transform parent, TMP_FontAsset font, TextAlignmentOptions alignment, float size, Color colour)
        {
            var made = Parts.Add<TextMeshProUGUI>(name, parent);
            made.font = font;
            made.color = colour;
            made.fontSize = size;
            made.enableWordWrapping = false;
            made.alignment = alignment;
            return made;
        }

        // A button that fills `place`.
        public static Press Button(Transform place, TMP_FontAsset font, float size, string label, Action pressed)
        {
            var plate = Parts.Add<Plate>("Button", place);
            Parts.Stretch(plate.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var words = Words("Label", plate.transform, font, TextAlignmentOptions.Center, size, Color.white);
            Parts.Stretch(words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            words.text = label;
            var press = Press.On(plate, Rest, RestOver, pressed);
            Mark(press, false, false);
            return press;
        }

        // Which of a row of buttons is the one in use. A pinned stat's is yellow.
        public static void Mark(Press button, bool on, bool pin)
        {
            var plate = button.GetComponent<Plate>();
            plate.Edge = !on ? RestEdge : pin ? PinEdge : OnEdge;
            plate.SetVerticesDirty();
            button.Colours(!on ? Rest : pin ? Pin : On, !on ? RestOver : pin ? PinOver : OnOver);
        }
    }

    // A filled box with a thin edge.
    [RequireComponent(typeof(CanvasRenderer))]
    class Plate : MaskableGraphic
    {
        public Color Edge = Color.white;
        static readonly Vector2[] corners = new Vector2[4];

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 0f || r.height <= 0f || !canvas) return;
            // A whole number of pixels, or its sides come out in different widths.
            Parts.OnScreen(rectTransform, canvas, corners);
            float pixels = Vector2.Distance(corners[0], corners[1]) / r.height, edge = pixels > 0.01f ? Mathf.Max(1f, Mathf.Round(0.7f * pixels)) / pixels : 0f;
            Quad(vh, r.xMin, r.yMin, r.xMax, r.yMax, color);
            if (Edge.a <= 0f || edge <= 0f) return;
            Quad(vh, r.xMin, r.yMin, r.xMin + edge, r.yMax, Edge);
            Quad(vh, r.xMax - edge, r.yMin, r.xMax, r.yMax, Edge);
            Quad(vh, r.xMin, r.yMin, r.xMax, r.yMin + edge, Edge);
            Quad(vh, r.xMin, r.yMax - edge, r.xMax, r.yMax, Edge);
        }

        static void Quad(VertexHelper vh, float left, float bottom, float right, float top, Color colour)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(left, bottom), colour, Vector2.zero);
            vh.AddVert(new Vector3(left, top), colour, Vector2.zero);
            vh.AddVert(new Vector3(right, top), colour, Vector2.zero);
            vh.AddVert(new Vector3(right, bottom), colour, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
