// The players of the chosen save, between the run's buttons and its saves: each one's survivor, damage and rarest items. More opens
// everything one player holds across the full width, with everyone's names along the top to go from one to the next.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace RainCheck
{
    static class PlayersPanel
    {
        const float Width = SavesScreen.DetailsWidth;
        // The game's own lobbies hold four. Mods allow more, who are then shown smaller, eight at most.
        const int MostLarge = 4;
        public const int MostShown = 8;
        const float ColumnGap = 18f, PortraitSize = 74f, BarTop = 118f, TilesTop = 136f, TileSize = 42f, TileGap = 6f;
        const int MostLines = 3;
        // The least it can do with: one line of items.
        public const float LeastHeight = TilesTop + TileSize;
        // With one player's items open.
        const float NameHeight = 48f, NameGap = 8f, CloseWidth = 92f, BoxTop = NameHeight + 8f, OpenSize = 44f, OpenGap = 5f, Pad = 12f;

        class Held
        {
            public ItemDef Def;
            public int Count;
        }

        static Transform area;
        static float height;
        static List<PlayerState> players = new List<PlayerState>();
        static string yours, open;              // players' keys. open: whose items are open, or null
        static string runKey;                   // the run it is open for
        // What a controller can reach: the names and Close, or each player's More, or the small players. With whose each is.
        static readonly List<MPButton> buttons = new List<MPButton>();
        static readonly List<string> buttonOf = new List<string>();
        static MPButton[] tiles = new MPButton[0];      // every item of the open player, null until the list has made it
        static int perLine = 1;
        static MPButton above, below, before;   // where a controller goes from here: the run's buttons, its saves, and the run
        static readonly Dictionary<ItemIndex, Sprite> icons = new Dictionary<ItemIndex, Sprite>();

        public static MPButton First { get { return buttons.FirstOrDefault(); } }
        public static MPButton Last { get { return buttons.LastOrDefault(); } }

        // Forgets the buttons, which are about to be drawn again.
        public static void Clear()
        {
            buttons.Clear();
            buttonOf.Clear();
            tiles = new MPButton[0];
        }

        // Another save of the same run keeps the same player's items open, so two saves can be compared.
        public static void Draw(Transform into, SaveFile save, string run, List<PlayerState> inOrder, string you, float space)
        {
            area = into;
            height = space;
            players = inOrder.Take(MostShown).ToList();
            yours = inOrder.Count > 1 ? you : null;     // alone there is nobody to tell you from
            if (run != runKey || players.All(p => p.Key != open)) open = null;
            runKey = run;
            Draw();
        }

        // Escape or B with a player's items open. False when none are.
        public static bool CloseItems()
        {
            if (open == null || !area) return false;
            Show(null);
            return true;
        }

        // Nothing is left open for the next time the screen is.
        public static void Forget() { open = null; }

        static void Show(string key)
        {
            string from = key ?? open;
            open = key;
            SavesScreen.Disarm();
            Draw();
            SavesScreen.Link();
            int at = buttonOf.IndexOf(from);
            SavesScreen.Select(at >= 0 ? buttons[at] : First);
        }

        static void Draw()
        {
            Ui.Clear(area);
            Clear();
            if (open != null) DrawOpen();
            else if (players.Count > MostLarge)
            {
                const float wide = Width / 4f;
                for (int i = 0; i < players.Count; i++) DrawSmall(players[i], i % 4 * wide, i / 4 * 86f, wide - 12f);
            }
            else
            {
                float wide = (Width - ColumnGap * (players.Count - 1)) / Mathf.Max(1, players.Count);
                ulong most = 1;
                foreach (var p in players) if (p.Damage > most) most = p.Damage;
                for (int i = 0; i < players.Count; i++) DrawColumn(players[i], i * (wide + ColumnGap), wide, most);
            }
        }

        static void Reach(MPButton button, string key)
        {
            buttons.Add(button);
            buttonOf.Add(key);
        }

        static void DrawColumn(PlayerState p, float x, float width, ulong most)
        {
            var column = Ui.Part(area, "Player", x, 0f, width, height);
            Portrait(column, p.Body, p.Key == yours, 0f, 0f, PortraitSize);
            float left = PortraitSize + 14f, w = width - left;
            var held = HeldBy(p);
            string allies = p.Minions.Count + (p.Minions.Count == 1 ? " Ally" : " Allies");
            Ui.Shrink(Ui.Words(column, Clean(p.Name), left, -4f, w, 30f, 23f, Ui.White));
            Ui.Shrink(Ui.Words(column, Names.Survivor(p.Body), left, 25f, w, 26f, 18f, Ui.Grey));
            // Four across leaves no room for both at a size that reads.
            Ui.Shrink(Ui.Words(column, ItemCount(held) + (players.Count < MostLarge ? Names.Sep + allies : ""), left, 50f, w, 26f, 18f, Ui.Grey));

            Ui.Words(column, "Damage", 0f, 89f, width, 28f, 20f, Ui.Grey);
            Ui.Words(column, Names.Number(p.Damage), 0f, 89f, width, 28f, 20f, Ui.Accent, TextAlignmentOptions.Right);
            Ui.Box(column, "Bar", 0f, BarTop, width, 7f, Ui.BarBack);
            Ui.Box(column, "Share", 0f, BarTop, width * (float)((double)p.Damage / most), 7f, Ui.Accent);

            const float step = TileSize + TileGap;
            int across = Mathf.Max(1, Mathf.FloorToInt((width + TileGap) / step));
            int lines = Mathf.Clamp(Mathf.FloorToInt((height - TilesTop + TileGap) / step), 1, MostLines);
            int room = across * lines, shown = held.Count > room ? room - 1 : held.Count;
            for (int i = 0; i < shown; i++) DrawItem(column, held[i], i % across * step, TilesTop + i / across * step, TileSize, false);
            if (shown == held.Count) return;

            // In the last place, saying how many kinds of item there wasn't room for.
            var more = Ui.Button(column, "", shown % across * step, TilesTop + shown / across * step, TileSize, TileSize, () => Show(p.Key));
            Ui.Words(more.transform, "+" + (held.Count - shown), 0f, 3f, TileSize, 21f, 16f, Ui.White, TextAlignmentOptions.Center);
            Ui.Words(more.transform, "More", 0f, 21f, TileSize, 17f, 13f, Ui.White, TextAlignmentOptions.Center);
            Reach(more, p.Key);
        }

        // One of more than four. Pressing it opens their items.
        static void DrawSmall(PlayerState p, float x, float y, float width)
        {
            var row = Ui.MakeRow(area, p.Key, x, y, width, 80f, () => Show(p.Key));
            row.Show(false);
            Portrait(row.Area, p.Body, p.Key == yours, 7f, 7f, 66f);
            float left = 82f, w = width - 88f;
            Ui.Shrink(Ui.Words(row.Area, Clean(p.Name), left, 2f, w, 26f, 20f, Ui.White));
            Ui.Shrink(Ui.Words(row.Area, Names.Survivor(p.Body), left, 27f, w, 24f, 17f, Ui.Grey));
            Ui.Shrink(Ui.Words(row.Area, Ui.Tint(Names.Number(p.Damage), Ui.Accent) + Names.Sep + ItemCount(HeldBy(p)), left, 51f, w, 24f, 17f, Ui.Grey));
            Reach(row.Button, p.Key);
        }

        static void DrawOpen()
        {
            int count = players.Count;
            float wide = Mathf.Min(178f, (Width - CloseWidth - NameGap * count) / count), x = 0f;
            foreach (var p in players)
            {
                string key = p.Key;
                var name = Ui.MakeRow(area, key, x, 0f, wide, NameHeight, () => { if (key != open) Show(key); });
                name.Show(key == open);
                if (key == yours) Ui.Box(name.Area, "Outline", 2f, 2f, 44f, 44f, Ui.You);
                Portrait(name.Area, p.Body, false, 4f, 4f, 40f);
                if (key == yours) Ui.Diamond(name.Area, 24f, 45f, 0.65f);
                float w = wide - 58f;
                if (w > 50f)        // with more than four players there is only room for their pictures
                {
                    Ui.Shrink(Ui.Words(name.Area, Clean(p.Name), 52f, 2f, w, 25f, 20f, Ui.White));
                    Ui.Shrink(Ui.Words(name.Area, ItemCount(HeldBy(p)), 52f, 25f, w, 20f, 15f, Ui.Grey));
                }
                Reach(name.Button, key);
                x += wide + NameGap;
            }
            Reach(Ui.Button(area, "Close", Width - CloseWidth, 0f, CloseWidth, NameHeight, () => Show(null)), null);

            float space = height - BoxTop;
            Ui.Box(area, "Edge", 0f, BoxTop, Width, space, Ui.RowEdge);
            Ui.Box(area, "Back", 2f, BoxTop + 2f, Width - 4f, space - 4f, Ui.RowFill);
            var held = HeldBy(players.First(p => p.Key == open));
            if (held.Count == 0)
            {
                Ui.Words(area, "No items.", 0f, BoxTop, Width, space, 20f, Ui.Grey, TextAlignmentOptions.Center);
                return;
            }
            const float step = OpenSize + OpenGap;
            // Room on the right for the bar beside the list.
            perLine = Mathf.FloorToInt((Width - 2f * Pad - 14f + OpenGap) / step);
            tiles = new MPButton[held.Count];
            LazyRows list = null;
            list = Ui.List(area, "Items", Pad, BoxTop + 10f, perLine * step - OpenGap, space - 20f, (held.Count + perLine - 1) / perLine, OpenSize, OpenGap, line =>
            {
                int first = line * perLine, end = Mathf.Min(held.Count, first + perLine);
                for (int i = first; i < end; i++)
                    tiles[i] = DrawItem(list.transform.GetChild(0), held[i], (i - first) * step, line * step, OpenSize, true);
                for (int i = first - perLine; i < end + perLine; i++) LinkTile(i);
            });
            list.Show(null, 0);
        }

        // An item's icon, outlined in the colour of how rare it is, with how many there are. Pointing at it shows the game's own box
        // with its name and what it does. A controller only gets there where the items are open, so only those are buttons.
        static MPButton DrawItem(Transform parent, Held item, float x, float y, float size, bool reachable)
        {
            var tier = ItemTierCatalog.GetItemTierDef(item.Def.tier);
            Image tile;
            var button = Ui.Tile(parent, x, y, size, tier ? (Color)ColorCatalog.GetColor(tier.colorIndex) : Ui.RowEdge, reachable, out tile);
            var icon = Ui.Icon(tile.transform, null, 2f, 2f, size - 4f);
            icon.enabled = false;
            ShowIcon(icon, item.Def);
            if (item.Count > 1)
            {
                // Its own shadow, since an icon can be as bright as the number.
                string count = "x" + item.Count;
                Ui.Words(tile.transform, count, 1f, size - 19f, size - 4f, 18f, 15f, Color.black, TextAlignmentOptions.Right);
                Ui.Words(tile.transform, count, 0f, size - 20f, size - 4f, 18f, 15f, Ui.White, TextAlignmentOptions.Right);
            }
            var tip = tile.gameObject.AddComponent<TooltipProvider>();
            tip.titleToken = item.Def.nameToken;
            tip.titleColor = tier ? (Color)ColorCatalog.GetColor(tier.darkColorIndex) : Ui.RowEdge;
            tip.bodyToken = item.Def.pickupToken;
            tip.bodyColor = new Color(0.6f, 0.6f, 0.6f, 1f);        // as in the game's own inventory
            tip.AllowTooltipOnNavigationSelect = reachable;
            return button;
        }

        // Most icons are only addresses until asked for. Kept once loaded, so they are asked for once.
        static void ShowIcon(Image image, ItemDef def)
        {
            Action<Sprite> show = s =>
            {
                if (!image || !s) return;
                image.sprite = s;
                image.enabled = true;
            };
            Sprite known;
            if (icons.TryGetValue(def.itemIndex, out known) && known) { show(known); return; }
#pragma warning disable 618   // obsolete for the game itself, but still where other mods put their icons
            var ready = def.pickupIconSprite;
#pragma warning restore 618
            var address = def.pickupIconSpriteReference;
            if (ready) show(ready);
            else if (address != null && address.RuntimeKeyIsValid())
                Addressables.LoadAssetAsync<Sprite>(address.RuntimeKey).Completed += h =>
                {
                    icons[def.itemIndex] = h.Result;
                    show(h.Result);
                };
        }

        // What a player can see in their inventory, rarest first and then the largest stacks. The game also uses hidden items, such
        // as the one for the difficulty, and an item from a mod that is no longer installed has nothing to show.
        static List<Held> HeldBy(PlayerState p)
        {
            return p.Inventory.Items.Where(i => i.Permanent > 0)
                .Select(i => new Held { Def = ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(i.Name)), Count = i.Permanent })
                .Where(h => h.Def && !h.Def.hidden && h.Def.tier != ItemTier.NoTier)
                .OrderBy(h => Rank(h.Def.tier)).ThenByDescending(h => h.Count).ToList();
        }

        static int Rank(ItemTier tier)
        {
            switch (tier)
            {
                case ItemTier.Tier3: return 0;
                case ItemTier.VoidTier3: return 1;
                case ItemTier.Boss: return 2;
                case ItemTier.VoidBoss: return 3;
                case ItemTier.Lunar: return 4;
                case ItemTier.Tier2: return 6;
                case ItemTier.VoidTier2: return 7;
                case ItemTier.Tier1: return 8;
                case ItemTier.VoidTier1: return 9;
                default: return 5;      // food, and whatever mods add
            }
        }

        static string ItemCount(List<Held> held)
        {
            int n = held.Sum(h => h.Count);
            return n + (n == 1 ? " Item" : " Items");
        }

        // A survivor's icon in a frame. Empty for a survivor from a mod that is no longer installed. Yours has the yellow outline
        // and diamond the lobby puts on the survivor you picked.
        static void Portrait(Transform parent, string bodyName, bool you, float x, float y, float size)
        {
            const float reach = 5f, line = 2f;
            if (you)
            {
                var outline = Ui.Box(parent, "Outline", x - reach, y - reach, size + 2f * reach, size + 2f * reach, Ui.You).transform;
                Ui.Box(outline, "Gap", line, line, size + 2f * (reach - line), size + 2f * (reach - line), Ui.PageFill);
            }
            var frame = Ui.Box(parent, "Portrait", x, y, size, size, Ui.RowEdge).transform;
            Ui.Box(frame, "Back", 2f, 2f, size - 4f, size - 4f, Ui.ButtonFill);
            var texture = SavesScreen.PortraitOf(bodyName);
            if (texture) SavesScreen.Picture(frame, texture, 2f, 2f, size - 4f);
            if (you) Ui.Diamond(parent, x + size / 2f, y + size + reach - line / 2f, size / PortraitSize);
        }

        // Players' names go into rich text, where a < would start a tag.
        static string Clean(string name) { return (name ?? "").Replace("<", "").Replace(">", ""); }

        // up: the run's buttons. down: its first save. left: the run in the list.
        public static void Link(MPButton up, MPButton down, MPButton left)
        {
            above = up;
            below = down;
            before = left;
            bool two = open == null && players.Count > MostLarge;       // small players stand in two lines of four
            for (int i = 0; i < buttons.Count; i++)
            {
                bool starts = i == 0 || two && i % 4 == 0;
                Ui.Link(buttons[i], two && i >= 4 ? buttons[i - 4] : above, two && i + 4 < buttons.Count ? buttons[i + 4] : Tile(0) ?? below,
                    starts ? before : buttons[i - 1], i < buttons.Count - 1 && !(two && i % 4 == 3) ? buttons[i + 1] : null);
            }
            for (int i = 0; i < tiles.Length; i++) LinkTile(i);
        }

        static MPButton Tile(int i) { return i >= 0 && i < tiles.Length ? tiles[i] : null; }

        static void LinkTile(int i)
        {
            if (!Tile(i)) return;
            int line = i / perLine;
            // Down from above a shorter last line goes to its end.
            MPButton under = line < (tiles.Length - 1) / perLine ? Tile(Mathf.Min(i + perLine, tiles.Length - 1)) : below;
            Ui.Link(tiles[i], line > 0 ? Tile(i - perLine) : buttons[buttonOf.IndexOf(open)], under,
                i % perLine > 0 ? Tile(i - 1) : before, i % perLine < perLine - 1 ? Tile(i + 1) : null);
        }
    }
}
