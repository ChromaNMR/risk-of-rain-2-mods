// The row of icons under the health bar. It is inside the health bar's corner of the HUD, so it has that corner's tilt and goes when
// the game hides the HUD. The full list is in List.cs.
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
        public static readonly Color GlobalColour = new Color(0.70f, 0.10f, 0.14f, 1f);     // Global Effects: bar edge and heading, red
        public static readonly Color PersonalColour = new Color(0.36f, 0.22f, 0.58f, 1f);   // Personal Effects: bar edge and heading, purple

        const float BarIcon = 29f, BarCell = 32f, BarEdge = 4f, BarGap = 8f;   // the row: icon size, room per icon, coloured left edge, space between the two kinds
        const float BarFull = 2f * (BarEdge + 7f * BarCell) + BarGap;          // both kinds with all 7 Hexes, which fills the health bar's width
        const float UnderHealth = 8f;   // space left under the health bar
        const float RefreshSeconds = 0.25f;

        static HUD builtFor;
        static RectTransform bar;
        static TMP_FontAsset font;
        static string shown;
        static float nextRefresh;
        static Vector2 barSize;
        static readonly Vector3[] corners = new Vector3[4];
        static bool layoutLogged;
        static readonly Dictionary<ItemDef, Sprite> icons = new Dictionary<ItemDef, Sprite>();
        static readonly HashSet<ItemDef> iconsAsked = new HashSet<ItemDef>();

        public static void Destroy()
        {
            Clear();
            HexList.Destroy();
        }

        static void Clear()
        {
            if (bar)
            {
                bar.gameObject.SetActive(false);   // Destroy only takes effect at the end of the frame
                Object.Destroy(bar.gameObject);
            }
            bar = null;
            builtFor = null;
            shown = null;
        }

        public static TMP_FontAsset Font { get { return font; } }

        // Something was pressed, so what shows changes now and not at the next look.
        public static void Again() { nextRefresh = 0f; shown = null; }

        public static void Update()
        {
            var hud = HUD.readOnlyInstanceList.Count > 0 ? HUD.readOnlyInstanceList[0] : null;
            if (!Run.instance || !hud || !hud.healthBar || !hud.scoreboardPanel || !Plugin.ShowPanel.Value) { Destroy(); return; }

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshSeconds;
                Refresh(hud, Hexes.Read());
            }
            Animate(hud);
        }

        static void Refresh(HUD hud, List<Row> rows)
        {
            string key = Key(rows);
            if ((bar || rows.Count == 0) && hud == builtFor && key == shown) return;
            Clear();
            if (!font)
            {
                var any = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.font);
                font = any ? any.font : HGTextMeshProUGUI.defaultLanguageFont;
            }
            if (rows.Count > 0) Build(hud, rows);
            HexList.Set(hud, rows);
            builtFor = hud;
            shown = key;
        }

        // Every frame, because the HUD's parts move.
        static void Animate(HUD hud)
        {
            if (hud != builtFor) return;
            HexList.Animate(hud);
            if (bar) Place(hud);
        }

        // Everything that changes what is drawn, so the list is rebuilt only when something did.
        static string Key(List<Row> rows)
        {
            var sb = new StringBuilder(Plugin.ShowEffects.Value ? "1" : "0").Append(Plugin.CloseList.Value ? 1 : 0).Append(Plugin.PanelSize.Value);
            foreach (var r in rows)
                sb.Append('|').Append(r.Def.name).Append(r.Stacks).Append(r.Who).Append(r.Held.Count > 0 && r.Held[0].Portrait ? r.Held[0].Portrait.name : "").Append(r.InBar ? 1 : 0).Append(r.Effect).Append(IconFor(r.Def) ? 1 : 0);
            return sb.ToString();
        }

        static void Build(HUD hud, List<Row> rows)
        {
            bar = Child(hud.healthBar.transform.parent, "ActiveHexesIcons", 0f, 0f, 0f, 0f);
            // The HUD lays out the health bar's corner itself, and would stack the row with the rest.
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            barSize = Vector2.zero;
            Section(rows.Where(r => r.Everyone && r.InBar), GlobalColour);
            Section(rows.Where(r => !r.Everyone && r.InBar), PersonalColour);
        }

        // One kind of effect: a stretch of the row, with one icon per Hex.
        static void Section(IEnumerable<Row> rows, Color colour)
        {
            float barLeft = barSize.x > 0f ? barSize.x + BarGap : 0f;
            var inBar = rows.GroupBy(r => r.Def).ToList();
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

        static void Place(HUD hud)
        {
            var health = (RectTransform)hud.healthBar.transform;
            health.GetWorldCorners(corners);   // bottom left, top left, top right, bottom right
            Vector3 at = bar.parent.InverseTransformPoint(corners[0]), across = bar.parent.InverseTransformPoint(corners[3]) - at;
            // Too narrow means not laid out yet, or shrunk away by another mod.
            bool laidOut = across.magnitude >= 10f;
            // Hexes from other mods can make the row longer than the health bar, so it shrinks to fit.
            float scale = laidOut ? across.magnitude / Mathf.Max(BarFull, barSize.x) * Plugin.PanelSize.Value : 0f;
            Put(bar, at + new Vector3(Plugin.MoveRight.Value, -UnderHealth - Plugin.MoveDown.Value, 0f), health.localRotation, scale);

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
        public static Sprite IconFor(ItemDef def)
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
