// The Hexes on screen: a row of icons under the health bar, and the full list, which drops down from the scoreboard while that
// (Tab) is up.
// The row is inside the health bar's corner of the HUD, so it has that corner's tilt and goes when the game hides the HUD. The
// list is beside the scoreboard, which is flat and in a part of the HUD of its own.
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
        const float DropSeconds = 0.09f;   // how long the list takes to drop down or fold away
        const float MinShrink = 0.5f;
        const float RefreshSeconds = 0.25f;

        static HUD builtFor;
        static RectTransform bar, list;   // the row of icons and the list
        static TMP_FontAsset font;
        static string shown;
        static float nextRefresh, progress;   // progress: how far the list has dropped down, 0 to 1
        static Vector2 barSize, listSize;
        static Transform space;         // the part of the HUD that holds the scoreboard
        static Vector3 boardAt;         // where the list goes, in that space. Kept for folding away, when the scoreboard is already gone
        static Quaternion boardTurn;
        static float boardWidth;        // 0 until the scoreboard has been seen
        static readonly Vector3[] corners = new Vector3[4];
        static bool layoutLogged;
        static readonly Dictionary<ItemDef, Sprite> icons = new Dictionary<ItemDef, Sprite>();
        static readonly HashSet<ItemDef> iconsAsked = new HashSet<ItemDef>();

        public static void Destroy()
        {
            Remove(bar);
            Remove(list);
            bar = list = null;
            builtFor = null;
            shown = null;
        }

        static void Remove(RectTransform part)
        {
            if (!part) return;
            part.gameObject.SetActive(false);   // Destroy only takes effect at the end of the frame
            Object.Destroy(part.gameObject);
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
            if (rows.Count == 0) { Destroy(); progress = 0f; return; }
            string key = Key(rows);
            if (bar && list && hud == builtFor && key == shown) return;
            Destroy();
            var holder = hud.scoreboardPanel.transform.parent;
            if (holder != space) { space = holder; boardWidth = 0f; }
            Build(hud, rows);
            builtFor = hud;
            shown = key;
        }

        // Every frame, because the HUD's parts move and the scoreboard grows with the number of players.
        static void Animate(HUD hud)
        {
            if (!bar || !list || hud != builtFor) return;
            float target = hud.scoreboardPanel.activeInHierarchy && FindBoard(hud) ? 1f : 0f;
            // Unscaled, so it still moves while the game is paused.
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / DropSeconds);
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
            bar = Child(hud.healthBar.transform.parent, "ActiveHexesIcons", 0f, 0f, 0f, 0f);
            list = Child(space, "ActiveHexesList", 0f, 0f, 0f, 0f);
            // The HUD lays out the health bar's corner itself, and would stack the row with the rest.
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            list.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            list.gameObject.AddComponent<RectMask2D>();   // hides what is below the list's edge while it drops down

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

            // Its height is set once the rows are in.
            var back = Image(list, "Back", BackColour, x, 0f, width, 0f);
            Image(list, "Heading", colour, x, 0f, width, HeadingHeight);
            var heading = Text(list, x + Pad, 0f, width - Pad * 2f, HeadingHeight, 15f);
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            heading.text = "<b>" + title + "</b>";

            // The row has one icon per Hex, where the list can have a line per holder.
            var inBar = rows.Where(r => r.InBar).GroupBy(r => r.Def).ToList();
            if (inBar.Count > 0)
            {
                float barWidth = BarEdge + inBar.Count * BarCell, inset = (BarCell - BarIcon) / 2f;
                Image(bar, "Back", BackColour, barLeft, 0f, barWidth, BarCell);
                Image(bar, "Edge", colour, barLeft, 0f, BarEdge, BarCell);
                for (int i = 0; i < inBar.Count; i++)
                {
                    float at = barLeft + BarEdge + inset + i * BarCell;
                    HexIcon(bar, inBar[i].Key, at, inset, BarIcon);
                    int stacks = inBar[i].Sum(r => r.Stacks);
                    if (stacks < 2) continue;
                    var count = Text(bar, at, inset - 3f, BarIcon + 2f, 16f, 14f);
                    count.alignment = TextAlignmentOptions.TopRight;
                    count.enableWordWrapping = false;
                    count.text = "<b>x" + stacks + "</b>";
                }
                barSize = new Vector2(barLeft + barWidth, BarCell);
            }

            foreach (var row in rows)
            {
                float left = Pad + Icon + Pad, textWidth = width - left - Pad;
                var text = Text(list, x + left, y, textWidth, 0f, 15f);
                text.enableWordWrapping = true;
                text.alignment = TextAlignmentOptions.TopLeft;
                text.text = "<b>" + Language.GetString(row.Def.nameToken) + "</b>" + (row.Stacks > 1 ? " x" + row.Stacks : "") +
                            "  <color=" + WhoColour + ">" + row.Who + "</color>" +
                            (Plugin.ShowEffects.Value ? "\n<size=88%><color=" + EffectColour + ">" + row.Effect + "</color></size>" : "");
                float textHeight = text.GetPreferredValues(text.text, textWidth, 0f).y;
                text.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);

                HexIcon(list, row.Def, x + Pad, y, Icon);
                y += Mathf.Max(Icon, textHeight) + RowGap;
            }
            back.rectTransform.sizeDelta = new Vector2(width, y);
            listSize = new Vector2(x + width, Mathf.Max(listSize.y, y));
        }

        // Nothing until the icon has loaded, after which the panel is rebuilt.
        static void HexIcon(Transform parent, ItemDef def, float x, float y, float size)
        {
            var sprite = IconFor(def);
            if (!sprite) return;
            var image = Image(parent, "Icon", Color.white, x, y, size, size);
            image.sprite = sprite;
            image.preserveAspect = true;
        }

        static Image Image(Transform parent, string name, Color colour, float x, float y, float width, float height)
        {
            var image = Child(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        // Positioned from its parent's top left corner, y counted downwards.
        static RectTransform Child(Transform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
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

        static void Place(HUD hud)
        {
            var health = (RectTransform)hud.healthBar.transform;
            health.GetWorldCorners(corners);   // bottom left, top left, top right, bottom right
            // The top of the level row above the health bar, which is about as tall as the bar, at the end the tilt raises.
            float bottom = space.InverseTransformPoint(corners[0]).y, top = space.InverseTransformPoint(corners[1]).y;
            float ceiling = Mathf.Max(top, space.InverseTransformPoint(corners[2]).y) + top - bottom;

            Vector3 at = bar.parent.InverseTransformPoint(corners[0]), across = bar.parent.InverseTransformPoint(corners[3]) - at;
            // Too narrow means not laid out yet, or shrunk away by another mod. Only the row goes with it: the list still has the scoreboard.
            bool laidOut = across.magnitude >= 10f;
            // Hexes from other mods can make the row longer than the health bar, so it shrinks to fit.
            float scale = laidOut ? across.magnitude / Mathf.Max(BarFull, barSize.x) * Plugin.PanelSize.Value : 0f;
            Put(bar, at + new Vector3(Plugin.MoveRight.Value, -UnderHealth - Plugin.MoveDown.Value, 0f), health.localRotation, scale);

            bool open = progress > 0f && boardWidth > 0f;
            if (list.gameObject.activeSelf != open) list.gameObject.SetActive(open);
            if (open)
            {
                // A long list may reach down to the level row, and gets smaller past that.
                float listScale = boardWidth / ListFull * Plugin.PanelSize.Value;
                listScale *= Mathf.Clamp((boardAt.y - ceiling) / (listSize.y * listScale), MinShrink, 1f);
                Put(list, boardAt, boardTurn, listScale);
                list.sizeDelta = new Vector2(listSize.x, listSize.y * Mathf.SmoothStep(0f, 1f, progress));
            }

            if (layoutLogged || !laidOut) return;
            layoutLogged = true;
            Plugin.Log.LogInfo("Icons placed in " + bar.parent.name + " at " + bar.localPosition + ", scale " + scale + ", under a health bar " + across.magnitude + " wide.");
        }

        static void Put(RectTransform rt, Vector3 at, Quaternion turn, float scale)
        {
            rt.localPosition = at;
            rt.localRotation = turn;
            rt.localScale = new Vector3(scale, scale, scale);
        }

        // For a new run: icons that didn't load are asked for again. Not sooner, because the game logs an error for each try.
        public static void RetryIcons()
        {
            iconsAsked.RemoveWhere(def => { Sprite sprite; return !icons.TryGetValue(def, out sprite) || !sprite; });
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
