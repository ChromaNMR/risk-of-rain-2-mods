// The Hexes on screen: a row of icons under the health bar during play, which opens into the full list under the scoreboard
// while that (Tab) is up.
// The HUD's corners are tilted into the screen and the scoreboard is flat, so the panel belongs to neither. It is a child of
// the part of the HUD that holds both, and takes its place and tilt from whichever it is at.
// Both shapes are the same objects. Each icon, heading and background knows its place in the row and in the list,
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

        const float Pad = 8f, HeadingHeight = 24f, Icon = 34f, RowGap = 6f, ColumnGap = 8f;
        const float BarIcon = 29f, BarCell = 32f, BarEdge = 4f, BarGap = 8f;   // the row: icon size, room per icon, coloured left edge, space between the two kinds
        const float BarFull = 2f * (BarEdge + 7f * BarCell) + BarGap;          // both kinds with all 7 Hexes, which fills the health bar's width
        const float ListFull = 1000f;   // the scoreboard's width in the list's own units. More makes the text smaller
        const float UnderHealth = 8f, UnderBoard = 10f;   // space left under the health bar and the scoreboard
        const float MorphSeconds = 0.18f;
        const float MinShrink = 0.5f;
        const float RefreshSeconds = 0.25f;

        static HUD builtFor;
        static GameObject root;
        static TMP_FontAsset font;
        static string shown;
        static float nextRefresh, progress;   // progress: 0 is the row, 1 is the list
        static Vector2 barSize, listSize;
        static Transform space;         // the part of the HUD that holds the health bar and the scoreboard
        static Vector3 boardAt;         // where the list goes, in that space. Kept for the slide back, when the scoreboard is already gone
        static Quaternion boardTurn;
        static float boardWidth;        // 0 until the scoreboard has been seen
        static readonly Vector3[] corners = new Vector3[4];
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
            if (!Run.instance || !hud || !hud.healthBar || !hud.scoreboardPanel || !Plugin.ShowPanel.Value) { Destroy(); progress = 0f; return; }

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshSeconds;
                Refresh(hud, Hexes.Read());
            }
            Animate(hud);
        }

        static void Refresh(HUD hud, List<Row> rows)
        {
            if (rows.Count == 0) { Destroy(); return; }
            string key = Key(rows);
            if (root && hud == builtFor && key == shown) return;
            Destroy();
            var holder = Common(hud.healthBar.transform, hud.scoreboardPanel.transform);
            if (holder != space) { space = holder; boardWidth = 0f; }
            Build(hud, rows);
            builtFor = hud;
            shown = key;
            Morph();
        }

        // Every frame, because the HUD's parts move and the scoreboard grows with the number of players.
        static void Animate(HUD hud)
        {
            if (!root || hud != builtFor) return;
            float target = hud.scoreboardPanel.activeInHierarchy && FindBoard(hud) ? 1f : 0f;
            if (progress != target)
            {
                // Unscaled, so it still moves while the game is paused.
                progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / MorphSeconds);
                Morph();
            }
            Place(hud);
        }

        // Everything that changes what is drawn, so the list is rebuilt only when something did.
        static string Key(List<Row> rows)
        {
            var sb = new StringBuilder(Plugin.ShowEffects.Value ? "1" : "0").Append(Plugin.PanelSize.Value);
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
            root = new GameObject("ActiveHexesPanel", typeof(RectTransform), typeof(LayoutElement));
            root.transform.SetParent(space, false);
            root.layer = hud.healthBar.gameObject.layer;
            root.GetComponent<LayoutElement>().ignoreLayout = true;   // in case the HUD lays out this part itself
            var rt = (RectTransform)root.transform;
            rt.pivot = new Vector2(0f, 1f);

            listText = Layer("ListText");
            barText = Layer("BarText");

            barSize = listSize = Vector2.zero;
            Section(rows.Where(r => r.Everyone).ToList(), "Global Effects", GlobalColour);
            Section(rows.Where(r => !r.Everyone).ToList(), "Personal Effects", PersonalColour);
        }

        // One kind of effect: a stretch of the row, and half the list's width with a heading over its Hexes.
        static void Section(List<Row> rows, string title, Color colour)
        {
            if (rows.Count == 0) return;
            // The list is always as wide as the scoreboard, so a bigger Panel Size means bigger text on shorter lines.
            float width = (ListFull / Plugin.PanelSize.Value - ColumnGap) / 2f;
            float x = listSize.x > 0f ? listSize.x + ColumnGap : 0f, y = HeadingHeight + RowGap;
            float barLeft = barSize.x > 0f ? barSize.x + BarGap : 0f;
            bool inBar = rows.Any(r => r.InBar);

            var back = new Piece { Rect = Image("Back", BackColour).rectTransform, BarAt = new Vector2(barLeft, 0f), ListAt = new Vector2(x, 0f) };
            pieces.Add(back);
            pieces.Add(new Piece
            {
                Rect = Image("Heading", colour).rectTransform,
                BarAt = new Vector2(barLeft, 0f), BarSize = inBar ? new Vector2(BarEdge, BarCell) : Vector2.zero,
                ListAt = new Vector2(x, 0f), ListSize = new Vector2(width, HeadingHeight)
            });
            var heading = Text(listText.transform, x + Pad, 0f, width - Pad * 2f, HeadingHeight, 15f);
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            heading.text = "<b>" + title + "</b>";

            // The row has one icon per Hex. In the list a Hex can have a row per holder, and they all slide out of that icon.
            var slots = new Dictionary<ItemDef, Vector2>();
            foreach (var row in rows.Where(r => r.InBar))
            {
                if (slots.ContainsKey(row.Def)) continue;
                float inset = (BarCell - BarIcon) / 2f;
                var slot = new Vector2(barLeft + BarEdge + inset + slots.Count * BarCell, inset);
                slots[row.Def] = slot;
                int stacks = rows.Where(r => r.InBar && r.Def == row.Def).Sum(r => r.Stacks);
                if (stacks < 2) continue;
                var count = Text(barText.transform, slot.x, slot.y - 3f, BarIcon + 2f, 16f, 14f);
                count.alignment = TextAlignmentOptions.TopRight;
                count.enableWordWrapping = false;
                count.text = "<b>x" + stacks + "</b>";
            }
            if (inBar)
            {
                back.BarSize = new Vector2(BarEdge + slots.Count * BarCell, BarCell);
                barSize = new Vector2(barLeft + back.BarSize.x, BarCell);
            }

            var placed = new HashSet<ItemDef>();
            foreach (var row in rows)
            {
                float left = Pad + Icon + Pad, textWidth = width - left - Pad;
                var text = Text(listText.transform, x + left, y, textWidth, 0f, 15f);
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
                    var at = new Vector2(x + Pad, y);
                    pieces.Add(new Piece
                    {
                        Rect = image.rectTransform,
                        // An icon that is only in the list grows out of the corner its section opens from.
                        BarAt = hasSlot ? slot : back.BarAt, BarSize = hasSlot ? new Vector2(BarIcon, BarIcon) : Vector2.zero,
                        ListAt = at, ListSize = new Vector2(Icon, Icon),
                        FadeIn = hasSlot && placed.Add(row.Def) ? null : image
                    });
                }
                y += Mathf.Max(Icon, textHeight) + RowGap;
            }
            back.ListSize = new Vector2(width, y);
            listSize = new Vector2(x + width, Mathf.Max(listSize.y, y));
        }

        // Puts everything where `progress` says, between the row and the list.
        static void Morph()
        {
            float t = Mathf.SmoothStep(0f, 1f, progress);
            foreach (var p in pieces)
            {
                var at = Vector2.Lerp(p.BarAt, p.ListAt, t);
                p.Rect.anchoredPosition = new Vector2(at.x, -at.y);
                p.Rect.sizeDelta = Vector2.Lerp(p.BarSize, p.ListSize, t);
                if (p.FadeIn) p.FadeIn.color = new Color(1f, 1f, 1f, t);
            }
            // The list's text waits until the backgrounds have nearly opened, so it doesn't spill over their edges.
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

        // The nearest part of the HUD that both are in.
        static Transform Common(Transform a, Transform b)
        {
            while (a.parent && !b.IsChildOf(a)) a = a.parent;
            return a;
        }

        // Where the scoreboard ends: its lowest row, or what the game shows under the rows. Measured from the rows because its
        // own size leaves room for more than is drawn.
        // False while it has no rows laid out, which is so for a moment after it first opens.
        static bool FindBoard(HUD hud)
        {
            var board = hud.scoreboardPanel.GetComponentInChildren<ScoreboardController>();
            if (!board || !board.container) return false;
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue;
            for (int i = 0; i < board.container.childCount; i++)
            {
                var strip = board.container.GetChild(i) as RectTransform;
                if (!strip || !strip.gameObject.activeInHierarchy) continue;
                strip.GetWorldCorners(corners);
                Vector3 low = board.container.InverseTransformPoint(corners[0]), high = board.container.InverseTransformPoint(corners[2]);
                left = Mathf.Min(left, low.x);
                right = Mathf.Max(right, high.x);
                bottom = Mathf.Min(bottom, low.y);
            }
            if (right - left < 100f) return false;
            // Clicking an item opens its description under the rows, and the game can list suppressed items there too.
            // Measured from what is inside each part, because the space for a description is kept while there is none.
            foreach (Transform part in board.container.parent)
            {
                if (part == board.container || !part.gameObject.activeInHierarchy) continue;
                foreach (Transform inside in part)
                    if (inside.gameObject.activeSelf) bottom = Mathf.Min(bottom, Low(inside, board.container));
            }
            boardAt = space.InverseTransformPoint(board.container.TransformPoint(left, bottom - UnderBoard, 0f));
            boardWidth = (space.InverseTransformPoint(board.container.TransformPoint(right, bottom - UnderBoard, 0f)) - boardAt).magnitude;
            boardTurn = Quaternion.Inverse(space.rotation) * board.container.rotation;
            return true;
        }

        // The bottom edge of a part of the HUD, in another part's local space.
        static float Low(Transform part, Transform within)
        {
            var rt = part as RectTransform;
            if (!rt) return float.MaxValue;
            rt.GetWorldCorners(corners);
            return within.InverseTransformPoint(corners[0]).y;
        }

        // Under the health bar with its tilt, under the scoreboard without, and in between while it slides.
        static void Place(HUD hud)
        {
            var health = (RectTransform)hud.healthBar.transform;
            health.GetWorldCorners(corners);   // bottom left, top left, top right, bottom right
            Vector3 at = space.InverseTransformPoint(corners[0]), top = space.InverseTransformPoint(corners[1]);
            Vector3 across = space.InverseTransformPoint(corners[3]) - at, up = (top - at).normalized;
            // The top of the level row, which is about as tall as the bar, at the end the tilt raises.
            float ceiling = Mathf.Max(top.y, space.InverseTransformPoint(corners[2]).y) + (top - at).magnitude;
            if (across.magnitude < 10f) return;   // not laid out yet

            // Hexes from other mods can make the row longer than the health bar, so it shrinks to fit.
            float scale = across.magnitude / Mathf.Max(BarFull, barSize.x) * Plugin.PanelSize.Value;
            at += across.normalized * Plugin.MoveRight.Value - up * (UnderHealth + Plugin.MoveDown.Value);
            var turn = Quaternion.Inverse(space.rotation) * health.rotation;

            if (boardWidth > 0f)
            {
                // A long list may reach down to the level row, and gets smaller past that.
                float t = Mathf.SmoothStep(0f, 1f, progress), listScale = boardWidth / ListFull * Plugin.PanelSize.Value;
                listScale *= Mathf.Clamp((boardAt.y - ceiling) / (listSize.y * listScale), MinShrink, 1f);
                at = Vector3.Lerp(at, boardAt, t);
                turn = Quaternion.Slerp(turn, boardTurn, t);
                scale = Mathf.Lerp(scale, listScale, t);
            }
            var rt = (RectTransform)root.transform;
            rt.localPosition = at;
            rt.localRotation = turn;
            rt.localScale = new Vector3(scale, scale, scale);

            if (layoutLogged) return;
            layoutLogged = true;
            Plugin.Log.LogInfo("Panel placed in " + space.name + " at " + at + ", turned " + turn.eulerAngles + ", scale " + scale + ", under a health bar " + across.magnitude + " wide.");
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
