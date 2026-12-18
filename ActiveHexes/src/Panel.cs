// The Hexes on screen: a small bar of icons during play, which opens into the full list while the scoreboard (Tab) is up.
// A child of the HUD's money box, so it has the box's left edge, width and tilt, and hides when the HUD does. It sits lower
// than the box, under the ally cards.
// Both shapes are the same objects. Each icon, heading and the background knows its place in the bar and in the list,
// and `progress` slides them between the two.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace ActiveHexes
{
    static class Panel
    {
        // Tune the colours here.
        static readonly Color BackColour = new Color(0.06f, 0.05f, 0.09f, 0.85f);
        static readonly Color GlobalColour = new Color(0.70f, 0.10f, 0.14f, 1f);     // Global Effects: bar edge and heading, red
        static readonly Color PersonalColour = new Color(0.36f, 0.22f, 0.58f, 1f);   // Personal Effects: bar edge and heading, purple
        const string WhoColour = "#FFC857";
        const string EffectColour = "#DCDCE6";

        const float Pad = 8f, HeadingHeight = 22f, Icon = 32f, RowGap = 6f, Gap = 10f;
        const float BarIcon = 36f, BarCell = 40f, BarEdge = 5f;   // the bar: icon size, room per icon, coloured left edge
        const int BarSlots = 7;         // icons that fill the money box's width; there are 7 Hexes of each kind
        const float ListScale = 0.8f;   // the list's text size. Smaller fits more on a line and makes the list shorter
        const float MorphSeconds = 0.18f;
        const float MinShrink = 0.5f;
        const float RefreshSeconds = 0.25f;

        static HUD builtFor;
        static GameObject root;
        static TMP_FontAsset font;
        static string shown;
        static float nextRefresh, progress;   // progress: 0 is the bar, 1 is the list
        static Vector2 barSize, listSize;
        static Transform space;         // the money box's part of the HUD
        static Rect box;                // the money box, in that space
        static float listWidth;             // the list's, before scaling
        static CanvasGroup listText, barText;
        static readonly List<Piece> pieces = new List<Piece>();
        static bool layoutLogged;
        static readonly Dictionary<ItemDef, Sprite> icons = new Dictionary<ItemDef, Sprite>();
        static readonly HashSet<ItemDef> iconsAsked = new HashSet<ItemDef>();

        // Positions are from the panel's top left corner, y counted downwards.
        class Piece
        {
            public RectTransform Rect;
            public Vector2 BarAt, BarSize, ListAt, ListSize;
            public Image FadeIn;   // set for an icon that is only in the list
        }

        public static void Destroy()
        {
            if (root)
            {
                root.SetActive(false);   // Destroy only takes effect at the end of the frame
                Object.Destroy(root);
            }
            root = null;
            builtFor = null;
            shown = null;
            pieces.Clear();
        }

        public static void Update()
        {
            var hud = HUD.readOnlyInstanceList.Count > 0 ? HUD.readOnlyInstanceList[0] : null;
            if (!Run.instance || !hud || !hud.allyCardManager || !Plugin.ShowPanel.Value) { Destroy(); progress = 0f; return; }

            float target = hud.scoreboardPanel && hud.scoreboardPanel.activeInHierarchy ? 1f : 0f;
            if (progress != target)
            {
                // Unscaled, so it still moves while the game is paused.
                progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / MorphSeconds);
                if (root && hud == builtFor) { Morph(); Place(hud); }
            }

            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            var rows = Hexes.Read();
            if (rows.Count == 0) { Destroy(); return; }

            FindBox(hud);
            string key = Key(rows) + space.GetInstanceID() + "|" + Mathf.RoundToInt(box.width);
            if (!root || hud != builtFor || key != shown)
            {
                Destroy();
                Build(hud, rows);
                builtFor = hud;
                shown = key;
                Morph();
            }
            Place(hud);
        }

        // Everything that changes what is drawn, so the list is rebuilt only when something did.
        static string Key(List<Row> rows)
        {
            var sb = new StringBuilder(Plugin.ShowEffects.Value ? "1" : "0");
            foreach (var r in rows)
                sb.Append('|').Append(r.Def.name).Append(r.Stacks).Append(r.Who).Append(r.InBar ? 1 : 0).Append(r.Effect).Append(IconFor(r.Def) ? 1 : 0);
            return sb.ToString();
        }

        static void Build(HUD hud, List<Row> rows)
        {
            if (!font)
            {
                var any = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.font);
                font = any ? any.font : HGTextMeshProUGUI.defaultLanguageFont;
            }
            root = new GameObject("ActiveHexesPanel", typeof(RectTransform), typeof(LayoutElement), typeof(Image));
            root.transform.SetParent(space, false);
            root.layer = hud.allyCardManager.gameObject.layer;
            root.GetComponent<LayoutElement>().ignoreLayout = true;   // in case the HUD lays out this column itself
            var back = root.GetComponent<Image>();
            back.color = BackColour;
            back.raycastTarget = false;

            listWidth = box.width / ListScale;
            listText = Layer("ListText");
            barText = Layer("BarText");

            var global = rows.Where(r => r.Everyone).ToList();
            var personal = rows.Where(r => !r.Everyone).ToList();
            barSize = Vector2.zero;
            float y = 0f;
            y = Section(global, "Global Effects", GlobalColour, y);
            y = Section(personal, "Personal Effects", PersonalColour, y);
            listSize = new Vector2(listWidth, y);
            ((RectTransform)root.transform).pivot = new Vector2(0f, 1f);
        }

        // One kind of effect: a row of the bar, and a heading with its rows in the list. Returns the list's new height.
        static float Section(List<Row> rows, string title, Color colour, float y)
        {
            if (rows.Count == 0) return y;
            float barTop = barSize.y;
            bool inBar = rows.Any(r => r.InBar);

            var edge = Image("Heading", colour);
            pieces.Add(new Piece
            {
                Rect = edge.rectTransform,
                BarAt = new Vector2(0f, barTop), BarSize = inBar ? new Vector2(BarEdge, BarCell) : Vector2.zero,
                ListAt = new Vector2(0f, y), ListSize = new Vector2(listWidth, HeadingHeight)
            });
            var heading = Text(listText.transform, Pad, y, listWidth - Pad * 2f, HeadingHeight, 14f);
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            heading.text = "<b>" + title + "</b>";
            y += HeadingHeight + RowGap;

            // The bar has one icon per Hex. In the list a Hex can have a row per holder, and they all slide out of that icon.
            var slots = new Dictionary<ItemDef, Vector2>();
            foreach (var row in rows.Where(r => r.InBar))
            {
                if (slots.ContainsKey(row.Def)) continue;
                float inset = (BarCell - BarIcon) / 2f;
                var slot = new Vector2(BarEdge + inset + slots.Count * BarCell, barTop + inset);
                slots[row.Def] = slot;
                int stacks = rows.Where(r => r.InBar && r.Def == row.Def).Sum(r => r.Stacks);
                if (stacks < 2) continue;
                var count = Text(barText.transform, slot.x, slot.y - 2f, BarIcon + 2f, 16f, 15f);
                count.alignment = TextAlignmentOptions.TopRight;
                count.enableWordWrapping = false;
                count.text = "<b>x" + stacks + "</b>";
            }
            if (inBar) barSize = new Vector2(Mathf.Max(barSize.x, BarEdge + slots.Count * BarCell + 2f), barTop + BarCell);

            var placed = new HashSet<ItemDef>();
            foreach (var row in rows)
            {
                float left = Pad + Icon + Pad, textWidth = listWidth - left - Pad;
                var text = Text(listText.transform, left, y, textWidth, 0f, 14f);
                text.enableWordWrapping = true;
                text.alignment = TextAlignmentOptions.TopLeft;
                text.text = "<b>" + Language.GetString(row.Def.nameToken) + "</b>" + (row.Stacks > 1 ? " x" + row.Stacks : "") +
                            "  <color=" + WhoColour + ">" + row.Who + "</color>" +
                            (Plugin.ShowEffects.Value ? "\n<size=88%><color=" + EffectColour + ">" + row.Effect + "</color></size>" : "");
                float textHeight = text.GetPreferredValues(text.text, textWidth, 0f).y;
                text.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);

                var sprite = IconFor(row.Def);
                if (sprite)
                {
                    var image = Image("Icon", Color.white);
                    image.sprite = sprite;
                    image.preserveAspect = true;
                    Vector2 slot;
                    bool hasSlot = slots.TryGetValue(row.Def, out slot);
                    var at = new Vector2(Pad, y);
                    pieces.Add(new Piece
                    {
                        Rect = image.rectTransform,
                        BarAt = hasSlot ? slot : at, BarSize = new Vector2(BarIcon, BarIcon),
                        ListAt = at, ListSize = new Vector2(Icon, Icon),
                        FadeIn = hasSlot && placed.Add(row.Def) ? null : image
                    });
                }
                y += Mathf.Max(Icon, textHeight) + RowGap;
            }
            return y;
        }

        // Puts everything where `progress` says, between the bar and the list.
        static void Morph()
        {
            float t = Mathf.SmoothStep(0f, 1f, progress);
            ((RectTransform)root.transform).sizeDelta = Vector2.Lerp(barSize, listSize, t);
            foreach (var p in pieces)
            {
                var at = Vector2.Lerp(p.BarAt, p.ListAt, t);
                p.Rect.anchoredPosition = new Vector2(at.x, -at.y);
                p.Rect.sizeDelta = Vector2.Lerp(p.BarSize, p.ListSize, t);
                if (p.FadeIn) p.FadeIn.color = new Color(1f, 1f, 1f, t);
            }
            // The list's text waits until the background has nearly opened, so it doesn't spill over the edge.
            listText.alpha = Mathf.Clamp01((t - 0.6f) / 0.4f);
            barText.alpha = Mathf.Clamp01(1f - t * 2.5f);
        }

        // Holds text that fades together. Always in front of the icons, which are put behind it.
        static CanvasGroup Layer(string name)
        {
            var group = Child(root.transform, name, 0f, 0f, 0f, 0f).gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            return group;
        }

        static Image Image(string name, Color colour)
        {
            var rt = Child(root.transform, name, 0f, 0f, 0f, 0f);
            rt.SetSiblingIndex(pieces.Count);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        // Positioned from the panel's top left corner, y counted downwards.
        static RectTransform Child(Transform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = root.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        static TextMeshProUGUI Text(Transform parent, float x, float y, float width, float height, float size)
        {
            var text = Child(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            if (font) text.font = font;
            text.fontSize = size;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        // The money box is whichever part of the HUD holds the money but not the ally cards, so this doesn't depend on the
        // names the game gives its parts. Its edges come from its pictures, since its own size may not match what is drawn.
        static void FindBox(HUD hud)
        {
            var cards = (RectTransform)hud.allyCardManager.transform;
            var part = hud.moneyText ? hud.moneyText.transform : null;
            while (part && part.parent && !cards.IsChildOf(part.parent)) part = part.parent;
            if (part && part.parent && part.gameObject.activeInHierarchy)
            {
                float left = float.MaxValue, right = float.MinValue;
                foreach (var image in part.GetComponentsInChildren<Image>())
                {
                    if (!image.enabled || image.color.a < 0.01f || root && image.transform.IsChildOf(root.transform)) continue;
                    Rect r = Bounds(image.rectTransform, part);
                    left = Mathf.Min(left, r.xMin);
                    right = Mathf.Max(right, r.xMax);
                }
                if (right - left > 100f && right - left < 500f)
                {
                    space = part;
                    box = Rect.MinMaxRect(left, 0f, right, 0f);
                    return;
                }
            }
            // Not found, or not laid out yet: the ally column, which is about as wide.
            space = cards.parent;
            Rect column = Bounds(cards, space);
            box = Rect.MinMaxRect(column.xMin, 0f, column.xMin + (column.width > 100f ? column.width : 207f), 0f);
        }

        // Under the last ally card. When the cards leave too little room (many drones), right of them instead, and only
        // then smaller than asked. Measured from the cards each time, since they come and go during a run.
        static void Place(HUD hud)
        {
            var cards = (RectTransform)hud.allyCardManager.transform;
            Rect area = Bounds(cards, space);
            float bottom = area.yMax, right = area.xMin;
            int count = 0;
            for (int i = 0; i < cards.childCount; i++)
            {
                var card = cards.GetChild(i) as RectTransform;
                if (!card || !card.gameObject.activeInHierarchy) continue;
                Rect r = Bounds(card, space);
                bottom = Mathf.Min(bottom, r.yMin);
                right = Mathf.Max(right, r.xMax);
                count++;
            }
            float full = area.height < 100f ? 500f : area.height;   // the column has no height of its own
            float gap = count > 0 ? Gap : 0f;
            float below = full - (area.yMax - bottom) - gap;
            var under = new Vector2(box.xMin, bottom - gap);
            var beside = new Vector2(right + Gap, area.yMax);

            // The HUD is empty for a while under the ally column, so a long list may run past its end a little.
            float spare = full * 0.15f;
            Vector3 bar = Fit(barSize.y, box.width / (BarEdge + BarSlots * BarCell + 2f), count > 0, under, below, beside, full);
            Vector3 list = Fit(listSize.y, ListScale, count > 0, under, below + spare, beside, full + spare);
            Vector3 at = Vector3.Lerp(bar, list, Mathf.SmoothStep(0f, 1f, progress));   // z carries the scale

            var rt = (RectTransform)root.transform;
            rt.localScale = new Vector3(at.z, at.z, 1f);
            rt.localPosition = new Vector3(at.x + Plugin.MoveRight.Value, at.y - Plugin.MoveDown.Value, 0f);

            if (layoutLogged) return;
            layoutLogged = true;
            Plugin.Log.LogInfo("Panel placed in " + space.name + ": box " + box.xMin + " to " + box.xMax + ", ally column " + area + ", " + count + " cards, bar " +
                               barSize + " at " + bar + ", list " + listSize + " at " + list + " (x, y, scale)");
        }

        static Vector3 Fit(float height, float scale, bool cards, Vector2 under, float below, Vector2 beside, float full)
        {
            float size = Plugin.PanelSize.Value * scale;
            if (height <= 0f) return new Vector3(under.x, under.y, size);   // nothing in the bar
            bool moved = cards && height * size > below;
            var at = moved ? beside : under;
            return new Vector3(at.x, at.y, size * Mathf.Clamp((moved ? full : below) / (height * size), MinShrink, 1f));
        }

        // A rect's corners in another transform's local space.
        static Rect Bounds(RectTransform rt, Transform space)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector3 a = space.InverseTransformPoint(corners[0]), b = space.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        // Newer items carry only an address for their icon, so it is loaded once and the list redraws when it arrives.
        static Sprite IconFor(ItemDef def)
        {
#pragma warning disable 618   // obsolete for the game itself, but still where other mods put their icons
            if (def.pickupIconSprite) return def.pickupIconSprite;
#pragma warning restore 618
            Sprite sprite;
            if (icons.TryGetValue(def, out sprite) && sprite) return sprite;
            var reference = def.pickupIconSpriteReference;
            if (iconsAsked.Add(def) && reference != null && reference.RuntimeKeyIsValid())
                Addressables.LoadAssetAsync<Sprite>(reference.RuntimeKey).Completed += h => { if (h.Result) icons[def] = h.Result; };
            return null;
        }
    }
}
