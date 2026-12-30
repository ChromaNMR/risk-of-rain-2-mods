// The full list while the scoreboard (Tab) is open: along the bottom of the screen between the health bar and the skills, or under
// the scoreboard when List Under Scoreboard is on and PartyDamage, whose graph goes there, isn't installed. Effects on
// everyone are on the left and those on one player on the right, with a short line for each Hex and the players who hold it. The
// mouse on a line shows all of what it does. A press on either heading closes the list down to its headings.
using System.Collections.Generic;
using System.Linq;
using ChromaShared;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ActiveHexes
{
    static class HexList
    {
        // Tune the look here. Sizes are in HUD units, on a 1920 by 1080 screen.
        static readonly Color BackColour = new Color(0.06f, 0.05f, 0.09f, 0.88f), OverColour = new Color(0.24f, 0.21f, 0.36f, 0.9f);
        static readonly Color GreyEdge = new Color(0.30f, 0.32f, 0.38f, 1f), YourEdge = new Color(1f, 0.78f, 0.34f, 1f), FaceBack = new Color(0.07f, 0.08f, 0.11f, 1f);
        static readonly Color TipColour = new Color(0.11f, 0.10f, 0.17f, 0.97f), EffectColour = new Color(0.94f, 0.94f, 0.97f, 1f);
        const string WhoColour = "#FFC857";
        const float Heading = 26f, HeadGap = 3f, Foot = 4f, RowHeight = 28f, LeastRow = 22f, ColumnGap = 8f, Side = 9f;
        const float NameSize = 14f, EffectSize = 13.3f, TipSize = 16f;      // the same however many Hexes there are, so they have to fit LeastRow
        const int FullRows = 5;             // in one column before the rows get smaller
        const float Widest = 800f, WidestAlone = 460f, Beside = 14f, Bottom = 0.014f, Tallest = 0.35f;    // of the screen's height, the last two
        const float UnderGap = 10f, Floor = 0.17f, LeastUnder = 200f;   // under the scoreboard: the gap to it, how much of the screen's height is kept for the HUD, and the least room to go there
        const float NameShare = 0.40f;      // of a line, before the holders
        const float TipPad = 10f, TipGap = 8f, PopUpGap = 8f;
        const int FacesShown = 4;

        class Entry
        {
            public Row First;
            public List<Row> Rows;          // one for each holder, unless the game adds them up
            public List<Held> Held;
        }

        class Head
        {
            public Chevron Arrow;
            public TextMeshProUGUI Words;
        }

        class FaceView
        {
            public Image Edge, Back;
            public RawImage Picture;
        }

        class Line
        {
            public Image Hit, Icon;
            public TextMeshProUGUI Name, Effect, More;
            public readonly List<FaceView> Faces = new List<FaceView>();
            public Entry Entry;
            public Color Colour;
            public float Left, Wide;        // of its column
        }

        static SlideBox box;
        static Transform space;
        static RectTransform room;          // where the list is going to be, for other mods to stay clear of
        static float left, bottom, width;   // the free strip along the bottom, in `space`
        static bool under;                  // it goes under the scoreboard instead, as `board` was last found
        static float most;                  // how tall it can be
        static float rowsWere;              // how wide the scoreboard was a frame ago
        static bool wanted;                 // what the setting was when it was placed
        static readonly Board board = new Board();
        static readonly Glide start = new Glide(0f);    // where the list starts in it. One column is in the middle
        static List<Entry> everyone = new List<Entry>(), personal = new List<Entry>();
        static bool wasOpen;

        static RectTransform tip;
        static CanvasGroup tipGroup;
        static Image tipEdge;
        static TextMeshProUGUI tipWords;
        static Line over;                   // the line the mouse is on
        static float tipThere, tipX;

        static RectTransform popUps;        // where the game shows a new item
        static Vector2 popUpsWere;
        static float raised;
        static CanvasGroup spectating;      // "Spectating: ...", which is in the same place

        static readonly Vector3[] corners = new Vector3[4];

        public static void Destroy()
        {
            Raise(0f);
            Cover(0f);
            if (box != null && box.Rect) Object.Destroy(box.Rect.gameObject);
            if (room) Object.Destroy(room.gameObject);
            if (tip) Object.Destroy(tip.gameObject);
            box = null;
            room = tip = null;
            over = null;
            wasOpen = false;
            tipThere = 0f;
        }

        // The Hexes as they are now.
        public static void Set(HUD hud, List<Row> rows)
        {
            everyone = Merge(rows.Where(r => r.Everyone));
            personal = Merge(rows.Where(r => !r.Everyone));
            if (wasOpen) Fill(hud);
        }

        // One line for each Hex, so the list can't be longer than there are Hexes.
        static List<Entry> Merge(IEnumerable<Row> rows)
        {
            return rows.GroupBy(r => r.Def).Select(g => new Entry { First = g.First(), Rows = g.ToList(), Held = g.SelectMany(r => r.Held).ToList() }).ToList();
        }

        // Every frame.
        public static void Animate(HUD hud)
        {
            bool open = Board.Open(hud) && everyone.Count + personal.Count > 0;
            if (box != null && (!box.Rect || space != hud.scoreboardPanel.transform.parent || wanted != Wanted)) Destroy();
            if (open != wasOpen)
            {
                if (open) { if (!Measure(hud)) return; }
                wasOpen = open;
                Fill(hud);
            }
            if (box == null) return;
            float step = Motion.Step;
            box.Step(step);
            start.Step(step);
            // The scoreboard gets longer when a player joins or an item in it is pressed.
            if (under && wasOpen && board.Find(hud) && Mathf.Abs(board.Width / board.Scale - width) > 0.5f) { width = board.Width / board.Scale; Fill(hud); }
            // It grows upwards from the bottom of the screen, and down from the scoreboard.
            float tall = Mathf.Max(0f, box.Height.Value);
            Put(box.Rect, start.Value, under ? -UnderGap : tall);
            Raise(box.Shown && !under ? box.Height.Value : 0f);
            Cover(box.Shown && !under ? box.Height.Value : 0f);
            Tip(step);
        }

        static void Fill(HUD hud)
        {
            if (box == null)
            {
                if (!wasOpen) return;
                space = hud.scoreboardPanel.transform.parent;
                box = new SlideBox("ActiveHexesList", space, BackColour) { Rolls = true, Shift = 0f };
                room = Child(space, "ActiveHexesRoom");
            }
            bool shut = Plugin.CloseList.Value;
            int columns = (everyone.Count > 0 ? 1 : 0) + (personal.Count > 0 ? 1 : 0), lines = Mathf.Max(everyone.Count, personal.Count);
            float k = Plugin.PanelSize.Value, head = Heading * Mathf.Clamp(k, 0.8f, 1.3f);
            float row = Mathf.Max(LeastRow, lines > FullRows ? RowHeight * FullRows / lines : RowHeight) * k;
            if (lines > 0) row = Mathf.Min(row, (most - head - HeadGap - Foot) / lines);
            float tall = !wasOpen || columns == 0 ? 0f : shut ? head : head + HeadGap + lines * row + Foot;

            float whole = columns == 1 ? Mathf.Min(WidestAlone, width) : width, from = (width - whole) / 2f;
            if (!box.Shown) start.Set(from);
            else if (tall > 0f) start.To(from, Motion.BoxSeconds, 0f);

            box.Begin();
            if (tall > 0f)
            {
                float each = columns == 1 ? whole : (whole - ColumnGap) / 2f, x = 0f;
                if (everyone.Count > 0) { Column("Global Effects", Panel.GlobalColour, everyone, x, each, head, row, shut); x += each + ColumnGap; }
                if (personal.Count > 0) Column("Personal Effects", Panel.PersonalColour, personal, x, each, head, row, shut);
            }
            // While it opens again from its headings, whatever was over them gets out of the way first.
            box.End(tall, tall > 0f ? whole : box.Width.Target, false, wasOpen && box.Shown && tall > box.Height.Target + 1f ? Motion.LeavingFirst : 0f);

            room.gameObject.SetActive(tall > 0f && !under);
            room.localPosition = new Vector3(left + from, bottom + tall, 0f);
            room.sizeDelta = new Vector2(whole, tall);
        }

        static void Column(string title, Color colour, List<Entry> entries, float x, float wide, float head, float row, bool shut)
        {
            var part = box.Put(title, x, 0f, wide, head);
            var heading = part.Holds as Head;
            float size = head * 0.62f;
            if (heading == null)
            {
                part.Holds = heading = new Head();
                var back = Fill(Add<Image>("Back", part.Rect));
                Press.On(back, colour, Color.Lerp(colour, Color.white, 0.14f), () => { Plugin.CloseList.Value = !Plugin.CloseList.Value; Panel.Again(); });
                heading.Words = Words(part.Rect, TextAlignmentOptions.MidlineLeft);
                Stretch(heading.Words.rectTransform, Vector2.zero, Vector2.one, new Vector2(Side, 0f), new Vector2(-head, 0f));
                heading.Arrow = Add<Chevron>("Arrow", part.Rect);
                Stretch(heading.Arrow.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-head * 0.85f, head * 0.15f), new Vector2(-head * 0.15f, -head * 0.15f));
            }
            heading.Words.fontSize = size;
            heading.Words.text = "<b>" + title + "</b>" + (shut ? "  " + entries.Count : "");
            heading.Arrow.Shut = shut;
            for (int i = 0; !shut && i < entries.Count; i++) FillLine(box.Put(entries[i].First.Def.name, x, head + HeadGap + i * row, wide, row), entries[i], colour, x);
        }

        static void FillLine(SlidePart part, Entry entry, Color colour, float x)
        {
            var line = part.Holds as Line;
            if (line == null)
            {
                part.Holds = line = new Line();
                line.Hit = Fill(Add<Image>("Hit", part.Rect));
                var made = line;
                Press.On(line.Hit, Color.clear, OverColour, null).Hovered = on => { if (on) over = made; else if (over == made) over = null; };
                line.Icon = Add<Image>("Icon", part.Rect);
                line.Icon.preserveAspect = true;
                line.Name = Words(part.Rect, TextAlignmentOptions.MidlineLeft);
                line.Name.overflowMode = TextOverflowModes.Ellipsis;
                line.Effect = Words(part.Rect, TextAlignmentOptions.MidlineRight);
                line.Effect.color = EffectColour;
                line.Effect.overflowMode = TextOverflowModes.Ellipsis;
                line.More = Words(part.Rect, TextAlignmentOptions.MidlineLeft);
            }
            line.Entry = entry;
            line.Colour = colour;
            line.Left = x;
            line.Wide = part.Wide;
            var first = entry.First;
            float row = part.Tall, wide = part.Wide, k = row / RowHeight, icon = row - 3f * k, names = Side + icon + 7f * k, faces = wide * NameShare;

            var sprite = Panel.IconFor(first.Def);
            line.Icon.enabled = sprite;
            line.Icon.sprite = sprite;
            Place(line.Icon.rectTransform, Side, (row - icon) / 2f, icon, icon);

            // The heading already says these are Hexes.
            float scale = Plugin.PanelSize.Value;
            string name = Language.GetString(first.Def.nameToken);
            if (name.StartsWith("Hex of ")) name = name.Substring(7);
            line.Name.text = "<b>" + name + "</b>" + (entry.Rows.Count == 1 && first.Stacks > 1 ? " x" + first.Stacks : "");
            Fit(line.Name, NameSize * scale, faces - names - 4f);
            Place(line.Name.rectTransform, names, 0f, faces - names - 4f, row);

            // The effect keeps its size, so when many hold a Hex some of their portraits give way to a number.
            line.Effect.text = Plugin.ShowEffects.Value ? first.Short : "";
            line.Effect.fontSize = EffectSize * scale;
            float face = row - 6f * k, at = faces, left = wide - Side - 5f - faces - line.Effect.GetPreferredValues(line.Effect.text, 10000f, 0f).x;
            int shown = Mathf.Min(entry.Held.Count, FacesShown);
            while (shown > 1 && shown * (face + 3f * k) + (shown < entry.Held.Count ? 26f * scale : 0f) > left) shown--;
            for (int i = 0; i < shown; i++, at += face + 3f * k)
            {
                if (i == line.Faces.Count)
                {
                    var made = new FaceView { Edge = Add<Image>("Holder", part.Rect) };
                    made.Back = Add<Image>("Back", made.Edge.transform);
                    made.Back.color = FaceBack;
                    made.Picture = Fill(Add<RawImage>("Face", made.Back.transform));
                    line.Faces.Add(made);
                }
                var view = line.Faces[i];
                view.Edge.gameObject.SetActive(true);
                view.Edge.color = entry.Held[i].You ? YourEdge : GreyEdge;
                view.Picture.texture = entry.Held[i].Portrait;
                view.Picture.enabled = entry.Held[i].Portrait;
                float edge = entry.Held[i].You ? 1.6f : 1f;
                Place(view.Edge.rectTransform, at, (row - face) / 2f, face, face);
                Stretch(view.Back.rectTransform, Vector2.zero, Vector2.one, new Vector2(edge, edge), new Vector2(-edge, -edge));
            }
            for (int i = shown; i < line.Faces.Count; i++) line.Faces[i].Edge.gameObject.SetActive(false);
            line.More.text = entry.Held.Count > shown ? "+" + (entry.Held.Count - shown) : "";
            line.More.fontSize = EffectSize * scale;
            Place(line.More.rectTransform, at, 0f, 30f * scale, row);
            if (line.More.text.Length > 0) at += 26f * scale;

            Place(line.Effect.rectTransform, at + 4f, 0f, wide - Side - at - 4f, row);
        }

        // ---- all of what one Hex does, over the list

        static void Tip(float step)
        {
            bool shows = over != null && over.Hit && over.Hit.gameObject.activeInHierarchy && box.Shown && wasOpen;
            if (!shows && tipThere <= 0f) { if (tip && tip.gameObject.activeSelf) tip.gameObject.SetActive(false); return; }
            if (!tip)
            {
                tip = Child(space, "ActiveHexesTip");
                tip.pivot = Vector2.zero;
                tipGroup = tip.gameObject.AddComponent<CanvasGroup>();
                tipGroup.blocksRaycasts = false;
                Fill(Add<Image>("Back", tip)).color = TipColour;
                tipEdge = Add<Image>("Edge", tip);
                Stretch(tipEdge.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f));
                tipWords = Words(tip, TextAlignmentOptions.TopLeft);
                tipWords.enableWordWrapping = true;
                tipWords.fontSize = TipSize;
            }
            if (shows)
            {
                var entry = over.Entry;
                string words = "<b>" + Language.GetString(entry.First.Def.nameToken) + "</b>" + (entry.Rows.Count == 1 && entry.First.Stacks > 1 ? " x" + entry.First.Stacks : "");
                // The game adds up what the whole team holds, so that is one effect with everyone's name on it.
                foreach (var row in entry.Rows)
                    words += (entry.Rows.Count == 1 ? "  " : "\n") + "<color=" + WhoColour + ">" + row.Who + (entry.Rows.Count > 1 && row.Stacks > 1 ? " x" + row.Stacks : "") + "</color>" + (entry.Rows.Count == 1 ? "\n" : "  ") + row.Effect;
                tipWords.text = words;
                tipEdge.color = Color.Lerp(over.Colour, Color.white, 0.2f);
                // As wide as the column it is about, with its words under the heading's.
                tip.sizeDelta = new Vector2(over.Wide, tipWords.GetPreferredValues(words, over.Wide - Side - TipPad, 0f).y + 2f * TipPad);
                Stretch(tipWords.rectTransform, Vector2.zero, Vector2.one, new Vector2(Side, TipPad), new Vector2(-TipPad, -TipPad));
                tipX = start.Value + over.Left;
            }
            float wait = 0f;
            Motion.Move(ref tipThere, ref wait, !shows, step);
            if (!tip.gameObject.activeSelf) tip.gameObject.SetActive(true);
            tip.SetAsLastSibling();
            tipGroup.alpha = Motion.Ease(tipThere);
            // On the side away from the scoreboard, or from the edge of the screen.
            Put(tip, tipX, under ? -UnderGap - box.Height.Value - TipGap - tip.sizeDelta.y : box.Height.Value + TipGap);
        }

        // ---- where it goes

        // PartyDamage's graph is under the scoreboard, so with that installed the list is always along the bottom.
        static bool Wanted { get { return Plugin.UnderBoard.Value && !BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("chroma.partydamage"); } }

        // x, y: from the bottom left of the free strip or of the scoreboard, y counted upwards. The scoreboard is further from the camera
        // than the rest, so what goes under it has to be as far away, or it looks wider than the rows.
        static void Put(RectTransform rt, float x, float y)
        {
            float scale = under ? board.Scale : 1f;
            rt.localPosition = under ? board.BottomLeft + board.Turn * (new Vector3(x, y, 0f) * scale) : new Vector3(left + x, bottom + y, 0f);
            rt.localRotation = under ? board.Turn : Quaternion.identity;
            rt.localScale = new Vector3(scale, scale, scale);
        }

        // False while there is nothing to place it by.
        static bool Measure(HUD hud)
        {
            space = hud.scoreboardPanel.transform.parent;
            var screen = ((RectTransform)space).rect;
            most = screen.height * Tallest;
            wanted = Wanted;
            under = false;
            if (wanted)
            {
                if (!board.Find(hud)) return false;
                // The first time it opens on a stage, its rows start out wider than they end up.
                float wide = board.Width / board.Scale;
                bool settled = Mathf.Abs(wide - rowsWere) < 0.5f;
                rowsWere = wide;
                if (!settled) return false;
                float below = (board.BottomLeft.y - screen.yMin - Floor * screen.height) / board.Scale - UnderGap;
                if (below >= LeastUnder)
                {
                    under = true;
                    most = Mathf.Min(most, below);
                    width = wide;
                    return true;
                }
            }
            // From the end of the health bar to the start of the key hints beside the skills.
            ((RectTransform)hud.healthBar.transform).GetWorldCorners(corners);
            float from = screen.xMin, to = screen.xMax;
            foreach (var corner in corners) from = Mathf.Max(from, Board.Flat(space, corner).x);
            // Where a mod has moved the health bar somewhere else, the middle of the screen is as good a guess as any.
            if (from > -100f || from < screen.xMin + 100f) from = screen.xMin + 0.29f * screen.width;
            var icons = new List<Component>();
            if (hud.skillIcons != null) icons.AddRange(hud.skillIcons);
            if (hud.keyItemIcon) foreach (Transform part in hud.keyItemIcon.transform.parent) icons.Add(part);
            foreach (var icon in icons)
            {
                if (!icon || !icon.gameObject.activeInHierarchy) continue;
                var rt = icon.transform as RectTransform;
                if (!rt || rt.rect.width < 1f) continue;
                rt.GetWorldCorners(corners);
                foreach (var corner in corners) to = Mathf.Min(to, Board.Flat(space, corner).x);
            }
            if (to < 100f || to > screen.xMax - 100f) to = screen.xMin + 0.67f * screen.width;
            float free = to - from - 2f * Beside;
            width = Mathf.Min(Widest, free);
            left = from + Beside + (free - width) / 2f;
            bottom = screen.yMin + Bottom * screen.height;
            return width > 200f;
        }

        // The game shows a new item right where the list is, so that moves up to stand on the list and goes back after.
        static void Raise(float listHeight)
        {
            if (listHeight <= 0f)
            {
                if (popUps && raised > 0f) popUps.anchoredPosition = popUpsWere;
                raised = 0f;
                popUps = null;
                return;
            }
            if (!popUps)
            {
                var area = space.GetComponentInChildren<NotificationUIController>();
                if (!area) return;
                popUps = area.transform as RectTransform;
                popUpsWere = popUps.anchoredPosition;
            }
            popUps.GetWorldCorners(corners);
            float low = Board.Flat(space, corners[0]).y - raised, up = Mathf.Max(0f, bottom + listHeight + PopUpGap - low);
            if (Mathf.Abs(up - raised) < 0.1f) return;
            raised = up;
            popUps.anchoredPosition = popUpsWere + new Vector2(0f, up);
        }

        // Who a dead player is watching would show through a long list, so that fades out as the list grows over it.
        static void Cover(float listHeight)
        {
            if (listHeight <= 0f)
            {
                if (spectating) spectating.alpha = 1f;
                spectating = null;
                return;
            }
            if (!spectating)
            {
                var label = space.GetComponentInChildren<SpectatorLabel>();
                if (!label) return;
                spectating = label.GetComponent<CanvasGroup>();
                if (!spectating) spectating = label.gameObject.AddComponent<CanvasGroup>();
            }
            float low = float.MaxValue;
            foreach (var part in spectating.GetComponentsInChildren<Graphic>())
            {
                part.rectTransform.GetWorldCorners(corners);
                low = Mathf.Min(low, Board.Flat(space, corners[0]).y);
            }
            spectating.alpha = 1f - Mathf.Clamp01((bottom + listHeight - low) / 20f);
        }

        // ---- making the parts

        static T Add<T>(string name, Transform parent) where T : Graphic
        {
            var part = Child(parent, name).gameObject.AddComponent<T>();
            part.raycastTarget = false;
            return part;
        }

        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            return rt;
        }

        static TextMeshProUGUI Words(Transform parent, TextAlignmentOptions alignment)
        {
            var words = Add<TextMeshProUGUI>("Words", parent);
            if (Panel.Font) words.font = Panel.Font;
            words.color = Color.white;
            words.alignment = alignment;
            words.enableWordWrapping = false;
            return words;
        }

        // Too long for its place, it gets a little smaller before it is cut short.
        static void Fit(TextMeshProUGUI words, float size, float wide)
        {
            words.fontSize = size;
            float needs = words.GetPreferredValues(words.text, 10000f, 0f).x;
            if (needs > wide) words.fontSize = size * Mathf.Clamp(wide / needs * 0.99f, 0.72f, 1f);
        }

        static T Fill<T>(T part) where T : Graphic
        {
            Stretch(part.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return part;
        }

        static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        // Measured from its parent's top left corner.
        static void Place(RectTransform rt, float x, float y, float wide, float tall)
        {
            var corner = new Vector2(0f, 1f);
            Stretch(rt, corner, corner, new Vector2(x, -y - tall), new Vector2(x + wide, -y));
        }
    }
}
