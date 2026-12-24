// The parts RainCheck's screen is made of: colours, boxes, words, buttons, rows and lists.
// Everything is placed by hand on a page of fixed size, which is then scaled to the screen. Positions are from the top left
// corner of whatever a part is in, y counted downwards.
using System;
using System.Collections.Generic;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    static class Ui
    {
        // Tune the colours here.
        public static readonly Color PageFill = new Color(0.05f, 0.055f, 0.08f, 0.97f);
        public static readonly Color PageEdge = new Color(0.24f, 0.26f, 0.33f, 1f);
        public static readonly Color PageCorner = new Color(0.46f, 0.5f, 0.62f, 1f);        // the brighter corners of that outline
        public static readonly Color TabFrame = new Color(0.53f, 0.53f, 0.54f, 1f);         // round the open tab, with white corners
        public static readonly Color You = new Color(0.93f, 0.86f, 0.48f, 1f);              // the outline round your own survivor
        public static readonly Color YouMark = new Color(1f, 1f, 0.78f, 1f);                // and the diamond on it
        public static readonly Color RowFill = new Color(0.114f, 0.13f, 0.17f, 1f);         // a run, a save or a setting
        public static readonly Color RowEdge = new Color(0.24f, 0.275f, 0.34f, 1f);
        public static readonly Color RowHover = new Color(0.19f, 0.22f, 0.285f, 1f);
        public static readonly Color ChosenFill = new Color(0.05f, 0.28f, 0.27f, 1f);       // what is shown: a tab, a run or a save
        public static readonly Color ChosenEdge = new Color(0.41f, 0.81f, 0.8f, 1f);        // its outline
        public static readonly Color ChosenHover = new Color(0.07f, 0.36f, 0.35f, 1f);
        public static readonly Color ButtonFill = new Color(0.2f, 0.255f, 0.31f, 1f);       // every button: the main menu's blue-grey, darker
        public static readonly Color ButtonEdge = new Color(0.52f, 0.54f, 0.575f, 1f);
        public static readonly Color ButtonHover = new Color(0.29f, 0.37f, 0.45f, 1f);
        public static readonly Color DisabledFill = new Color(0.085f, 0.095f, 0.125f, 1f);  // one that can't be pressed
        public static readonly Color DangerFill = new Color(0.6f, 0.11f, 0.1f, 1f);         // Delete, once it is asking
        public static readonly Color OnFill = new Color(0.04f, 0.47f, 0.44f, 1f);           // a setting's switch: on, then off
        public static readonly Color OffFill = new Color(0.07f, 0.08f, 0.105f, 1f);
        public static readonly Color White = Color.white;
        public static readonly Color Grey = new Color(0.68f, 0.72f, 0.78f, 1f);
        public static readonly Color LightGrey = new Color(0.88f, 0.9f, 0.93f, 1f);         // the same over a picture, which can be bright
        public static readonly Color Faint = new Color(0.45f, 0.48f, 0.54f, 1f);            // a setting that does nothing right now
        public static readonly Color Accent = new Color(0.42f, 0.9f, 0.82f, 1f);            // when it was played, and damage
        public static readonly Color Problem = new Color(1f, 0.5f, 0.45f, 1f);
        public static readonly Color BarBack = new Color(0.17f, 0.19f, 0.23f, 1f);

        // How tall a button's words are against the button: measured off the game's main menu, so these look like they belong.
        const float ButtonText = 0.54f;

        static int layer;
        static TMP_FontAsset font;
        static Material fontMaterial;
        static UILayerKey topLayer;

        // Takes the look and the input layer of one of the game's own buttons.
        public static void Copy(GameObject button)
        {
            layer = button.layer;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            font = text ? text.font : null;
            fontMaterial = text ? text.fontSharedMaterial : null;
            var like = button.GetComponentInChildren<MPButton>(true);
            topLayer = like ? like.requiredTopLayer : null;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);     // gone now, so it can't be found or counted until the frame ends
                UnityEngine.Object.Destroy(child);
            }
        }

        public static RectTransform Part(Transform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        public static Image Box(Transform parent, string name, float x, float y, float width, float height, Color colour)
        {
            var image = Part(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            image.gameObject.AddComponent<Feather>();
            return image;
        }

        // An icon, kept in proportion.
        public static Image Icon(Transform parent, Sprite sprite, float x, float y, float size)
        {
            var image = Box(parent, "Icon", x, y, size, size, White);
            image.sprite = sprite;
            image.preserveAspect = true;
            return image;
        }

        // Left, Right and Center place words by their line. The Midline ones go by the letters, so a word with a g in it sits
        // higher than the word beside it.
        public static TextMeshProUGUI Words(Transform parent, string text, float x, float y, float width, float height, float size, Color colour,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Part(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            if (font)
            {
                t.font = font;
                t.fontSharedMaterial = fontMaterial;
            }
            t.fontSize = size;
            t.color = colour;
            t.alignment = align;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        // Words too long for their space get smaller before they are cut off.
        public static TMP_Text Shrink(TMP_Text words)
        {
            words.fontSizeMax = words.fontSize;
            words.fontSizeMin = words.fontSize * 0.65f;
            words.enableAutoSizing = true;
            return words;
        }

        // How far an animation of this many seconds moves in a frame. Unscaled, so it still moves while the game is paused, and no
        // step is longer than a frame at 30 a second: the first frame is a slow one while a screen is built, and would otherwise
        // finish it before it was ever seen.
        public static float Step(float seconds) { return Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / seconds; }

        public static string Tint(string text, Color colour) { return "<color=#" + ColorUtility.ToHtmlStringRGB(colour) + ">" + text + "</color>"; }

        // A panel, outlined like the lobby's own: a dim line with brighter corners. Its corners are square but for the bottom one
        // on the side given, which is cut like the Ready button's. cut: how far it reaches along the edge.
        // The fill's cut is a little shorter, so the outline is as thick along the cut as along a side.
        public static Image Frame(Transform parent, float width, float height, float cut, bool cutRight)
        {
            const float rim = 3f;
            var outside = Shaped(Box(parent, "Frame", 0f, 0f, width, height, PageEdge), Shape.Panel(cutRight), cut);
            Shaped(Box(outside.transform, "Corners", 0f, 0f, width, height, PageCorner), Shape.PanelCorners(cutRight), cut);
            Shaped(Box(outside.transform, "Fill", rim, rim, width - 2f * rim, height - 2f * rim, PageFill), Shape.Panel(cutRight), cut - rim * (2f - Mathf.Sqrt(2f)));
            return outside;
        }

        // The lobby's mark for the open tab: a grey outline with white corners, standing off from the button. Made before the
        // button, so it is behind it.
        public static void Highlight(Transform parent, float x, float y, float width, float height)
        {
            const float reach = 7f, rim = 3f, corner = 12f;
            width += 2f * reach;
            height += 2f * reach;
            var frame = Box(parent, "Highlight", x - reach, y - reach, width, height, TabFrame).transform;
            Shaped(Box(frame, "Corners", 0f, 0f, width, height, White), Shape.Corners, corner);
            Box(frame, "Fill", rim, rim, width - 2f * rim, height - 2f * rim, new Color(PageFill.r, PageFill.g, PageFill.b, 1f));
        }

        // The diamond the lobby puts on the survivor you picked. x, y: its middle.
        public static void Diamond(Transform parent, float x, float y, float scale)
        {
            var dark = new Color(0.12f, 0.12f, 0.09f, 1f);
            var middle = Part(parent, "You", x, y, 0f, 0f);
            middle.localRotation = Quaternion.Euler(0f, 0f, 45f);
            middle.localScale = new Vector3(scale, scale, 1f);
            foreach (float size in new[] { 17f, 14f, 9f, 7f })
                Box(middle, "Square", -size / 2f, -size / 2f, size, size, size == 17f || size == 9f ? dark : YouMark);
        }

        // size: how far the picture's cut, or its bright corner, reaches along an edge.
        public static Image Shaped(Image image, Sprite sprite, float size)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Shape.CutPixels / size;
            return image;
        }

        // A row that is either chosen or not.
        public class Row
        {
            public string Id;
            public Transform Area;              // what is in the row goes in here
            public Image[] Edge, Fill, Hover;   // the flat part of each, then the part that fades out if it does
            public MPButton Button, Load;       // Load: only a save has one

            public void Show(bool chosen)
            {
                foreach (var part in Edge) part.color = chosen ? ChosenEdge : RowEdge;
                foreach (var part in Fill) part.color = chosen ? ChosenFill : RowFill;
                foreach (var part in Hover) part.color = chosen ? ChosenHover : RowHover;
            }
        }

        // clearBy: where the colour and outline of a chosen row have faded back to those of any other row, or 0 for a row that keeps
        // them to its end. In a row with a picture on its right, the picture then keeps its own colours.
        // fade: how far they take to do it. Longer is softer, and starts further left.
        public static Row MakeRow(Transform parent, string id, float x, float y, float width, float height, Action onClick, float clearBy = 0f, float fade = 0f)
        {
            var all = Box(parent, "Row", x, y, width, height, RowEdge);
            var row = new Row { Id = id, Area = all.transform };
            // Each covers all but the rim of the one before it, which leaves an outline.
            row.Edge = clearBy > 0f ? Colouring(row.Area, "Edge", 0f, width, height, RowEdge, clearBy, fade) : new[] { all };
            if (clearBy > 0f) Box(row.Area, "Under", 2f, 2f, width - 4f, height - 4f, RowFill);
            row.Fill = Colouring(row.Area, "Fill", 2f, width, height, RowFill, clearBy, fade);
            row.Hover = Colouring(row.Area, "Hover", 2f, width, height, RowHover, clearBy, fade);
            row.Button = Clickable(all, row.Hover[0], onClick);
            return row;
        }

        static Image[] Colouring(Transform row, string name, float rim, float width, float height, Color colour, float clearBy, float fade)
        {
            float high = height - 2f * rim;
            if (clearBy <= 0f) return new[] { Box(row, name, rim, rim, width - 2f * rim, high, colour) };
            float length = clearBy - fade - rim;
            var flat = Box(row, name, rim, rim, length, high, colour);
            // Inside the flat part, so the two are shown and hidden together.
            // A unit over the flat part, so the soft edges where they meet don't leave a faint line.
            var end = Box(flat.transform, "End", length - 1f, 0f, fade + 1f, high, colour);
            end.gameObject.AddComponent<Fade>().Towards = Fade.Side.Right;
            return new[] { flat, end };
        }

        public static MPButton Button(Transform parent, string label, float x, float y, float width, float height, Action onClick, Color? fill = null)
        {
            var edge = Box(parent, "Button", x, y, width, height, ButtonEdge);
            Box(edge.transform, "Fill", 2f, 2f, width - 4f, height - 4f, fill ?? ButtonFill);
            var hover = Box(edge.transform, "Hover", 2f, 2f, width - 4f, height - 4f, ButtonHover);
            Shrink(Words(edge.transform, label, 8f, 0f, width - 16f, height, height * ButtonText, White, TextAlignmentOptions.Center));
            return Clickable(edge, hover, onClick);
        }

        // A small framed square, for an item. Behind what is put in it. pressable: a controller can reach it; pressing does nothing.
        public static MPButton Tile(Transform parent, float x, float y, float size, Color edge, bool pressable, out Image tile)
        {
            const float line = 1f;          // how thick the outline is
            tile = Box(parent, "Tile", x, y, size, size, edge);
            tile.raycastTarget = true;      // so pointing at it is noticed
            Box(tile.transform, "Back", line, line, size - 2f * line, size - 2f * line, OffFill);
            if (!pressable) return null;
            return Clickable(tile, Box(tile.transform, "Hover", line, line, size - 2f * line, size - 2f * line, ButtonHover), () => { });
        }

        // Changes the words on a button in place: making it again would take a controller's selection away from it.
        public static void Relabel(MPButton button, string label) { button.GetComponentInChildren<TMP_Text>().text = label; }

        // Fills it red, pointed at or not, or puts it back.
        public static void Warn(MPButton button, bool on)
        {
            button.transform.Find("Fill").GetComponent<Image>().color = on ? DangerFill : ButtonFill;
            button.transform.Find("Hover").GetComponent<Image>().color = on ? DangerFill : ButtonHover;
        }

        // A button with nothing to do, dimmed so it doesn't look like it can be pressed.
        public static void Disable(MPButton button)
        {
            button.interactable = false;
            button.GetComponent<Image>().color = RowEdge;
            button.transform.Find("Fill").GetComponent<Image>().color = DisabledFill;
            button.GetComponentInChildren<TMP_Text>().color = Faint;
        }

        // The game's own button type, so a controller can reach it and it makes the menu's sounds. It finds the player's input
        // through the locator, which has to be there first, and shows and hides the hover fill itself.
        static MPButton Clickable(Image area, Image hover, Action onClick)
        {
            area.raycastTarget = true;
            hover.gameObject.SetActive(false);
            area.gameObject.AddComponent<MPEventSystemLocator>();
            var button = area.gameObject.AddComponent<HGButton>();
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = hover.gameObject;
            button.requiredTopLayer = topLayer;
            button.onClick.AddListener(() =>
            {
                try { onClick(); }
                catch (Exception e) { Plugin.Log.LogError("RainCheck screen button failed: " + e); }
            });
            return button;
        }

        // Where a controller goes from a button.
        public static void Link(MPButton button, MPButton up, MPButton down, MPButton left, MPButton right)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }

        // A list that scrolls when it is longer than its space, with a bar beside it. Its rows are made by `make`, given their
        // number, as they come into view.
        public static LazyRows List(Transform parent, string name, float x, float y, float width, float height, int count, float rowHeight, float gap, Action<int> make)
        {
            float length = count * (rowHeight + gap) - gap;
            var view = Part(parent, name, x, y, width, height);
            // Wider than its rows, so they aren't cut off as they slide in.
            view.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-Cascade.Shift, 0f, -Cascade.Shift, 0f);
            view.gameObject.AddComponent<Image>().color = Color.clear;      // so the wheel also works between the rows
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = Part(view, "Content", 0f, 0f, width, length);
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            if (length > height)
            {
                var track = Box(parent, name + "Bar", x + width + 6f, y, 8f, height, BarBack);
                track.raycastTarget = true;
                var handle = Box(track.transform, "Handle", 0f, 0f, 8f, height, ButtonEdge);
                handle.raycastTarget = true;
                handle.rectTransform.sizeDelta = Vector2.zero;      // the bar sets its size through its anchors
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = handle.rectTransform;
                bar.targetGraphic = handle;
                bar.navigation = new Navigation { mode = Navigation.Mode.None };
                scroll.verticalScrollbar = bar;
                view.gameObject.AddComponent<FollowSelection>().Scroll = scroll;
            }
            var rows = view.gameObject.AddComponent<LazyRows>();
            rows.Set(scroll, count, rowHeight, gap, make);
            return rows;
        }

        // Moves a list just far enough to show what is at `top`.
        public static void ScrollTo(ScrollRect scroll, float top, float height)
        {
            float view = scroll.viewport.rect.height, most = scroll.content.rect.height - view;
            if (most <= 0f) return;
            float at = scroll.content.anchoredPosition.y;
            at = Mathf.Clamp(Mathf.Clamp(at, top + height - view, top), 0f, most);
            scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, at);
        }
    }

    // Makes a list's rows as they come into view, and the rest one a frame. Making a long list all at once held up the frame
    // the screen opened on.
    class LazyRows : MonoBehaviour
    {
        ScrollRect scroll;
        Action<int> make;
        float height, step;
        bool[] made;
        int next;

        public void Set(ScrollRect list, int count, float rowHeight, float gap, Action<int> makeRow)
        {
            scroll = list;
            make = makeRow;
            height = rowHeight;
            step = rowHeight + gap;
            made = new bool[count];
        }

        public float Scrolled { get { return scroll.content.anchoredPosition.y; } }

        // Scrolls to `at`, or to wherever row `index` is in view when there is no place to go back to, and makes what shows there.
        public void Show(float? at, int index)
        {
            float most = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
            if (at.HasValue) scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(at.Value, 0f, most));
            else Ui.ScrollTo(scroll, index * step, height);
            MakeVisible();
            if (!made[index]) Make(index);      // the chosen row can be scrolled out of sight, and a controller still goes back to it
        }

        void LateUpdate()
        {
            MakeVisible();
            while (next < made.Length && made[next]) next++;
            if (next < made.Length) Make(next);
            else enabled = false;
        }

        // One row further each way, so a controller always has a next row to go to.
        void MakeVisible()
        {
            int first = Mathf.Max(0, Mathf.FloorToInt(Scrolled / step) - 1);
            int last = Mathf.Min(made.Length - 1, Mathf.FloorToInt((Scrolled + scroll.viewport.rect.height) / step) + 1);
            for (int i = first; i <= last; i++) if (!made[i]) Make(i);
        }

        void Make(int i)
        {
            made[i] = true;         // first, so a row that fails is reported once and not every frame
            try { make(i); }
            catch (Exception e) { Plugin.Log.LogError("A row could not be drawn: " + e); }
        }
    }

    // Keeps the row a controller is on in view. A mouse scrolls for itself, and would have the list move under it.
    class FollowSelection : MonoBehaviour
    {
        public ScrollRect Scroll;
        MPEventSystemLocator locator;
        GameObject last;

        void Update()
        {
            if (!locator) locator = GetComponentInChildren<MPEventSystemLocator>();
            var events = locator ? locator.eventSystem : null;
            if (!events || events.currentInputSource != MPEventSystem.InputSource.Gamepad) return;
            var now = events.currentSelectedGameObject;
            if (now == last) return;
            last = now;
            if (!now || now.transform.parent != Scroll.content) return;
            var rt = (RectTransform)now.transform;
            Ui.ScrollTo(Scroll, -rt.anchoredPosition.y, rt.rect.height);
        }
    }

    // Makes a picture or a colour fade out towards one side.
    class Fade : BaseMeshEffect
    {
        public enum Side { Left, Top, Right }
        public Side Towards;
        // With a Rise it comes in as two parts instead of one straight line: up to Low over the first Hold units, then to full over
        // Rise. The picture has to be cut into columns for that, which Feather does.
        public float Low, Hold, Rise;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var area = graphic.rectTransform.rect;
            var v = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                float share = Towards == Side.Top ? (area.yMax - v.position.y) / area.height
                    : Towards == Side.Right ? (area.xMax - v.position.x) / area.width : (v.position.x - area.xMin) / area.width;
                share = Mathf.Clamp01(share);
                if (Rise > 0f)
                {
                    float along = share * area.width, clear = Mathf.SmoothStep(0f, 1f, (along - Hold) / Rise);
                    share = Mathf.Lerp(Low * Mathf.Clamp01(along / Hold), 1f, clear);
                }
                v.color.a = (byte)(v.color.a * share);
                mesh.SetUIVertex(v, i);
            }
        }
    }

    // The lobby's shapes, drawn here rather than borrowed, so they are there during a run too, when the lobby's own pictures
    // are not loaded.
    static class Shape
    {
        const int Size = 128;
        public const float CutPixels = 28f;     // how far each cut reaches, in the picture's own pixels
        const float Corner = 17f;               // how far a panel's bright corners reach
        const float PastCut = 11f;              // and how far past a cut, where there is one
        // The part of each side that is never stretched, which holds the cut and the bright corner.
        const float Border = 40f, PanelBorder = 48f;
        static Sprite sprite, corners;
        static readonly Sprite[] panels = new Sprite[2], panelCorners = new Sprite[2];

        // Ready's: cut at the top right, bottom right and bottom left.
        public static Sprite Sprite { get { return sprite ? sprite : sprite = Draw(new[] { 0f, CutPixels, CutPixels, CutPixels }, null, Border); } }

        // Four square corners and nothing between them, each reaching CutPixels along its sides.
        public static Sprite Corners { get { return corners ? corners : corners = Draw(new float[4], new[] { CutPixels, CutPixels, CutPixels, CutPixels }, Border); } }

        // Cut at one bottom corner only.
        public static Sprite Panel(bool cutRight)
        {
            int i = cutRight ? 1 : 0;
            return panels[i] ? panels[i] : panels[i] = Draw(Cuts(cutRight), null, PanelBorder);
        }

        public static Sprite PanelCorners(bool cutRight)
        {
            int i = cutRight ? 1 : 0;
            if (panelCorners[i]) return panelCorners[i];
            var cuts = Cuts(cutRight);
            var reach = new float[4];
            for (int c = 0; c < 4; c++) reach[c] = cuts[c] > 0f ? cuts[c] + PastCut : Corner;
            return panelCorners[i] = Draw(cuts, reach, PanelBorder);
        }

        static float[] Cuts(bool right) { return new[] { 0f, 0f, right ? CutPixels : 0f, right ? 0f : CutPixels }; }

        // Corners go top left, top right, bottom right, bottom left. cuts: how far each is cut. reach: how far each bright corner
        // goes along its sides, ending on a slant like the game's, with the rest left clear; null for the whole shape.
        static Sprite Draw(float[] cuts, float[] reach, float border)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[Size * Size];
            float diagonal = Mathf.Sqrt(2f);
            for (int i = 0; i < pixels.Length; i++)
            {
                // y counts up from the bottom of the picture.
                float x = i % Size + 0.5f, y = i / Size + 0.5f, left = Size - x, below = Size - y;
                var from = new[] { x + below, left + below, left + y, x + y };
                // How far inside the shape a pixel is: from each cut's line, and from each side a pixel in. The nearest decides,
                // and the outermost pixel fades, so a turned panel's edge is smooth rather than stepped.
                float inside = Mathf.Min(Mathf.Min(x, y), Mathf.Min(left, below)) - 1f, bright = reach == null ? 1f : 0f;
                for (int c = 0; c < 4; c++)
                {
                    if (cuts[c] > 0f) inside = Mathf.Min(inside, (from[c] - cuts[c]) / diagonal);
                    if (reach != null) bright = Mathf.Max(bright, Mathf.Clamp01(0.5f + (reach[c] - from[c]) / diagonal));
                }
                pixels[i] = new Color32(255, 255, 255, (byte)(255f * bright * Mathf.Clamp01(0.5f + inside)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var made = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            made.hideFlags = HideFlags.HideAndDontSave;
            return made;
        }
    }

    // Softens the edge of a plain box or picture. The game draws without anti-aliasing, so the edge of a turned box would show
    // as steps; a ring a unit wide round it, fading to clear, gives the same soft edge the game's own panels have. The box keeps
    // its size: half the ring is inside it. Only for a plain rectangle; anything cut into more pieces is left as it is.
    // Columns: cuts it into upright strips as well, for a Fade with a curve, which needs them and is added after this.
    class Feather : BaseMeshEffect
    {
        public float Width = 1f;
        public int Columns = 1;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4) return;
            var area = graphic.rectTransform.rect;
            float h = Width / 2f;
            if (area.width <= 4f * h || area.height <= 4f * h) return;
            // Corners in the order a quad is drawn: bottom left, top left, top right, bottom right.
            var c = new UIVertex[4];
            for (int i = 0; i < 4; i++) mesh.PopulateUIVertex(ref c[i], i);
            float left = c[0].position.x, right = c[2].position.x, bottom = c[0].position.y, top = c[2].position.y;

            // Across: the outer edge, then the inside cut into columns, then the other outer edge. Up: the same, uncut.
            var xs = new List<float> { left - h };
            for (int i = 0; i <= Columns; i++) xs.Add(Mathf.Lerp(left + h, right - h, (float)i / Columns));
            xs.Add(right + h);
            var ys = new[] { bottom - h, bottom + h, top - h, top + h };
            mesh.Clear();
            foreach (float y in ys)
                foreach (float x in xs)
                {
                    // The picture and colour are those at the nearest point inside, so the ring only fades what is at the edge.
                    float u = Mathf.InverseLerp(left, right, Mathf.Clamp(x, left + h, right - h)), v = Mathf.InverseLerp(bottom, top, Mathf.Clamp(y, bottom + h, top - h));
                    var vert = c[0];
                    vert.position = new Vector3(x, y, c[0].position.z);
                    vert.uv0 = Vector2.Lerp(Vector2.Lerp(c[0].uv0, c[3].uv0, u), Vector2.Lerp(c[1].uv0, c[2].uv0, u), v);
                    Color32 colour = Color32.Lerp(Color32.Lerp(c[0].color, c[3].color, u), Color32.Lerp(c[1].color, c[2].color, u), v);
                    if (x == xs[0] || x == xs[xs.Count - 1] || y == ys[0] || y == ys[3]) colour.a = 0;
                    vert.color = colour;
                    mesh.AddVert(vert);
                }
            int across = xs.Count;
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < across - 1; col++)
                {
                    int a = row * across + col, b = a + 1, d = a + across, e = d + 1;
                    mesh.AddTriangle(a, d, e);
                    mesh.AddTriangle(e, b, a);
                }
        }
    }

    // The same for a picture of the game's own that keeps its corners as it stretches, which is drawn in up to nine pieces: the
    // outside of the whole gets the soft ring, and where the pieces meet is left alone.
    class SoftEdge : BaseMeshEffect
    {
        const float Half = 0.5f;

        public override void ModifyMesh(VertexHelper mesh)
        {
            int count = mesh.currentVertCount;
            if (!IsActive() || count == 0 || count % 4 != 0) return;
            var v = new UIVertex[count];
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                mesh.PopulateUIVertex(ref v[i], i);
                var p = v[i].position;
                left = Mathf.Min(left, p.x);
                right = Mathf.Max(right, p.x);
                bottom = Mathf.Min(bottom, p.y);
                top = Mathf.Max(top, p.y);
            }
            if (right - left <= 4f * Half || top - bottom <= 4f * Half) return;
            for (int i = 0; i < count; i += 4) if (!Upright(v, i)) return;

            mesh.Clear();
            for (int i = 0; i < count; i += 4)
            {
                var xs = Cuts(v[i].position.x, v[i + 2].position.x, left, right);
                var ys = Cuts(v[i].position.y, v[i + 2].position.y, bottom, top);
                int first = mesh.currentVertCount, across = xs.Count;
                foreach (float y in ys)
                    foreach (float x in xs) mesh.AddVert(At(v, i, x, y, x < left || x > right || y < bottom || y > top));
                for (int row = 0; row < ys.Count - 1; row++)
                    for (int col = 0; col < across - 1; col++)
                    {
                        int a = first + row * across + col, d = a + across;
                        mesh.AddTriangle(a, d, d + 1);
                        mesh.AddTriangle(d + 1, a + 1, a);
                    }
            }
        }

        // Corners in the order the game draws them: bottom left, top left, top right, bottom right.
        static bool Upright(UIVertex[] v, int i)
        {
            Vector3 a = v[i].position, b = v[i + 1].position, c = v[i + 2].position, d = v[i + 3].position;
            return Mathf.Approximately(a.x, b.x) && Mathf.Approximately(c.x, d.x) && Mathf.Approximately(a.y, d.y) && Mathf.Approximately(b.y, c.y) && a.x < c.x && a.y < c.y;
        }

        // Where a piece is cut one way: at an outer edge, half a unit past it and half a unit inside it.
        static List<float> Cuts(float from, float to, float least, float most)
        {
            var at = new List<float>();
            if (Mathf.Approximately(from, least)) { at.Add(from - Half); at.Add(Mathf.Min(from + Half, to)); }
            else at.Add(from);
            if (Mathf.Approximately(to, most)) { at.Add(Mathf.Max(to - Half, from)); at.Add(to + Half); }
            else at.Add(to);
            return at;
        }

        static UIVertex At(UIVertex[] v, int i, float x, float y, bool clear)
        {
            float u = Mathf.InverseLerp(v[i].position.x, v[i + 2].position.x, x), w = Mathf.InverseLerp(v[i].position.y, v[i + 2].position.y, y);
            var vert = v[i];
            vert.position = new Vector3(x, y, v[i].position.z);
            vert.uv0 = Vector2.Lerp(Vector2.Lerp(v[i].uv0, v[i + 3].uv0, u), Vector2.Lerp(v[i + 1].uv0, v[i + 2].uv0, u), w);
            Color32 colour = Color32.Lerp(Color32.Lerp(v[i].color, v[i + 3].color, u), Color32.Lerp(v[i + 1].color, v[i + 2].color, u), w);
            if (clear) colour.a = 0;
            vert.color = colour;
            return vert;
        }
    }

    // Scrolls words that are too long for their space, there and back with a rest at each end, so they stay a size that
    // reads. Words that fit sit still in the middle. `Moving` holds the words and their shadow, inside a masked space.
    class Marquee : MonoBehaviour
    {
        public RectTransform Moving;
        public TMP_Text Words;
        const float Speed = 32f, Rest = 1.4f;   // units a second, and seconds at each end
        float clock;
        string last;

        void LateUpdate()
        {
            if (!Moving || !Words) return;
            var space = ((RectTransform)transform).rect.width;
            if (Words.text != last) { last = Words.text; clock = 0f; }
            float over = Words.preferredWidth - space;
            float width = Mathf.Max(space, Words.preferredWidth);
            Moving.sizeDelta = new Vector2(width, Moving.sizeDelta.y);
            if (over <= 1f) { Moving.anchoredPosition = new Vector2(0f, Moving.anchoredPosition.y); return; }
            clock += Time.unscaledDeltaTime;
            float travel = over / Speed, round = 2f * (Rest + travel), t = clock % round;
            float at = t < Rest ? 0f : t < Rest + travel ? (t - Rest) / travel : t < 2f * Rest + travel ? 1f : 1f - (t - 2f * Rest - travel) / travel;
            Moving.anchoredPosition = new Vector2(-over * Mathf.SmoothStep(0f, 1f, at), Moving.anchoredPosition.y);
        }
    }

    // The two run marks the game has no icon for, drawn to match its ending icons: a white shape with a glow on black.
    static class Marks
    {
        // About as large as they are shown on a 4K screen. Without smaller copies (mipmaps), since the game's texture quality
        // setting makes it use those and blurs the shape.
        const int Size = 64;
        static Sprite inProgress, abandoned;

        // An hourglass.
        public static Sprite InProgress { get { return inProgress ? inProgress : inProgress = Draw(Hourglass); } }

        // A cross.
        public static Sprite Abandoned { get { return abandoned ? abandoned : abandoned = Draw(Cross); } }

        // How far outside the shape a point is, with the icon running from -1 to 1 both ways. Below zero is inside.
        static float Hourglass(float x, float y)
        {
            x = Mathf.Abs(x);
            y = Mathf.Abs(y);
            float glass = Mathf.Max((x - 0.04f - 0.74f * y) * 0.8f, y - 0.5f);
            float cap = Mathf.Max(x - 0.54f, Mathf.Abs(y - 0.66f) - 0.085f);
            return Mathf.Min(glass, cap);
        }

        static float Cross(float x, float y)
        {
            const float reach = 0.44f;
            x = Mathf.Abs(x);
            y = Mathf.Abs(y);
            float along = Mathf.Clamp((x + y) / 2f, 0f, reach);
            return Mathf.Sqrt((x - along) * (x - along) + (y - along) * (y - along)) - 0.15f;
        }

        static Sprite Draw(Func<float, float, float> outside)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % Size + 0.5f) / Size * 2f - 1f, y = (i / Size + 0.5f) / Size * 2f - 1f;
                float d = outside(x, y), edge = 1.5f / Size;
                float shape = Mathf.Clamp01(0.5f - d / (2f * edge)), glow = 0.3f * Mathf.Exp(-Mathf.Max(0f, d) * 14f);
                byte v = (byte)(255f * Mathf.Max(shape, glow));
                pixels[i] = new Color32(v, v, v, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.HideAndDontSave;       // kept when the scene changes
            return sprite;
        }
    }
}
