// The live graph while the scoreboard is open: it unrolls from the scoreboard's bottom edge, as wide as the scoreboard. It stops
// above whatever the game or ActiveHexes has at the bottom of the screen.
using ChromaShared;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyDamage
{
    static class BigGraph
    {
        // Tune the look here. Sizes are in the scoreboard's own units.
        static readonly Color Back = new Color(0.04f, 0.05f, 0.07f, 0.78f);
        const float Tall = 400f, Gap = 6f, Side = 15f, Head = 40f, Foot = 4f, HeadSize = 18f, LabelSize = 13f, Scale = 1.6f;
        const float ShutHeight = 36f, Least = 120f;     // with less room than this only the title shows
        const float ChipWidth = 27f, ChipGap = 4f, ArrowRoom = 24f;
        static readonly int[] minutes = { 1, 5, 10, 20 };

        class Title
        {
            public TextMeshProUGUI Words;
            public Chevron Arrow;
            public Press[] Chips;
        }

        static readonly Board board = new Board();
        static SlideBox box;
        static GraphView view;
        static float room = -1f, shownRoom = -1f;
        static readonly Vector3[] corners = new Vector3[4];

        public static void Hide()
        {
            if (box != null && box.Rect) Object.Destroy(box.Rect.gameObject);
            box = null;
            view = null;
            room = shownRoom = -1f;
        }

        // Every frame, because the scoreboard moves as it opens and grows with what is in it.
        public static void Animate(float step)
        {
            var hud = HUD.readOnlyInstanceList.Count > 0 ? HUD.readOnlyInstanceList[0] : null;
            bool wanted = PlayerBars.WantsBigGraph && hud;
            if (!wanted && box == null) return;
            if (box != null && !box.Rect) Hide();
            // After the scoreboard has gone, the box rolls up where it last was.
            if (wanted && board.Find(hud))
            {
                if (box == null)
                {
                    box = new SlideBox("PartyDamageBigGraph", board.Space, Back);
                    // Behind the item pop-ups.
                    var popUps = hud.GetComponentInChildren<NotificationUIController>();
                    if (popUps && popUps.transform.parent == board.Space) box.Rect.SetSiblingIndex(popUps.transform.GetSiblingIndex());
                }
                room = Room(hud);
                if (Mathf.Abs(room - shownRoom) > 2f) Refresh();
            }
            if (box == null) return;
            if (!wanted && box.Height.Target > 0f) { box.Begin(); box.End(0f, box.Width.Target, false); shownRoom = -1f; }
            box.Step(step);
            box.Rect.localPosition = board.BottomLeft + board.Turn * new Vector3(0f, -Gap * board.Scale, 0f);
            box.Rect.localRotation = board.Turn;
            box.Rect.localScale = Vector3.one * board.Scale;
        }

        public static void Refresh()
        {
            if (box == null || !PlayerBars.WantsBigGraph || board.Width <= 0f || room < 0f) return;
            shownRoom = room;
            float width = board.Width / board.Scale, tall = Mathf.Min(Tall, room);
            bool shut = PlayerBars.GraphShut || tall < Least;
            if (shut) tall = Mathf.Min(ShutHeight, room);
            box.Begin();
            if (tall >= ShutHeight - 1f)
            {
                FillTitle(box.Put("Title", Side, 0f, width - 2f * Side, ShutHeight), PlayerBars.GraphShut);
                if (!shut)
                {
                    var part = box.Put("Plot", Side, Head, width - 2f * Side, tall - Head - Foot);
                    part.Still = true;
                    if (part.Holds == null) part.Holds = view = new GraphView(part.Rect, PlayerBars.Font, LabelSize, Scale);
                    ((GraphView)part.Holds).Refresh(tall - Head - Foot);
                }
            }
            else tall = 0f;
            box.End(tall, width, !box.Shown && box.Height.Target > 0f);
        }

        static void FillTitle(SlidePart part, bool shut)
        {
            var title = part.Holds as Title;
            part.Still = true;
            if (title == null)
            {
                part.Holds = title = new Title { Chips = new Press[minutes.Length] };
                var hit = Parts.Add<Image>("Hit", part.Rect);
                Parts.Stretch(hit.rectTransform, Vector2.zero, Vector2.one, new Vector2(-8f, 4f), new Vector2(8f, -4f));
                Press.On(hit, Color.clear, Widgets.Over, () => { PlayerBars.GraphShut = !PlayerBars.GraphShut; PlayerBars.Refresh(); });
                title.Words = Widgets.Words("Words", part.Rect, PlayerBars.Font, TextAlignmentOptions.Left, HeadSize, Color.white);
                Parts.Stretch(title.Words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                title.Arrow = Parts.Add<Chevron>("Arrow", part.Rect);
                Parts.Stretch(title.Arrow.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-16f, 8f), new Vector2(0f, -8f));
                float right = ArrowRoom;
                for (int i = minutes.Length - 1; i >= 0; i--)
                {
                    int chosen = minutes[i];
                    var place = new GameObject(chosen + " Minutes", typeof(RectTransform));
                    place.layer = part.Rect.gameObject.layer;
                    place.transform.SetParent(part.Rect, false);
                    Parts.Stretch((RectTransform)place.transform, new Vector2(1f, 0f), Vector2.one, new Vector2(-right - ChipWidth, 7.5f), new Vector2(-right, -7.5f));
                    title.Chips[i] = Widgets.Button(place.transform, PlayerBars.Font, 14.5f, chosen.ToString(), () => { Plugin.GraphMinutes.Value = chosen; PlayerBars.Refresh(); });
                    right += ChipWidth + ChipGap;
                }
            }
            title.Words.text = LiveGraph.Heading;
            title.Arrow.Shut = shut;
            for (int i = 0; i < minutes.Length; i++)
            {
                title.Chips[i].transform.parent.gameObject.SetActive(!shut);
                Widgets.Mark(title.Chips[i], minutes[i] == Plugin.GraphMinutes.Value, false);
            }
        }

        // ---- how far down it can go

        static float Room(HUD hud)
        {
            float start = board.BottomLeft.y - Gap * board.Scale, left = board.BottomLeft.x, right = left + board.Width;
            var space = (RectTransform)board.Space;
            float floor = space.rect.yMin + 0.06f * space.rect.height;
            foreach (var icon in hud.skillIcons) floor = Mathf.Max(floor, Above(icon, left, right));
            foreach (var icon in hud.equipmentIcons) floor = Mathf.Max(floor, Above(icon, left, right));
            // F, and what the game shows over it: the Cursed Book's spells.
            var key = hud.keyItemIcon;
            floor = Mathf.Max(floor, Above(key, left, right));
            if (key && key.gameObject.activeInHierarchy)
                foreach (var part in key.GetComponentsInChildren<CursedBookSpellSlotIcon>()) floor = Mathf.Max(floor, Above(part, left, right));
            // ActiveHexes keeps a box of that name where its list goes, from the moment it knows how long the list is.
            var hexes = space.Find("ActiveHexesRoom");
            if (hexes && hexes.gameObject.activeSelf) return Mathf.Max(0f, (start - Mathf.Max(floor, Above(hexes, left, right))) / board.Scale - Gap);
            // Item pop-ups, whether or not one is up, so the graph doesn't jump with each item. ActiveHexes moves them up on to its list.
            floor = Mathf.Max(floor, Above(hud.GetComponentInChildren<NotificationUIController>(), left, right));
            // Before 1.2.0 its list was under the scoreboard, and the graph goes under that.
            if (!hexes)
            {
                var list = space.Find("ActiveHexesList") as RectTransform;
                if (list && list.gameObject.activeSelf)
                {
                    list.GetWorldCorners(corners);
                    float under = space.InverseTransformPoint(corners[0]).y - Gap;
                    board.BottomLeft = new Vector3(board.BottomLeft.x, Mathf.Min(board.BottomLeft.y, under), board.BottomLeft.z);
                    start = board.BottomLeft.y - Gap * board.Scale;
                }
            }
            return Mathf.Max(0f, (start - floor) / board.Scale - Gap);
        }

        // The top of a part of the HUD that is under the graph, or a long way down when it isn't.
        static float Above(Component part, float left, float right)
        {
            if (!part || !part.gameObject.activeInHierarchy) return float.MinValue;
            var rt = part.transform as RectTransform;
            if (!rt || rt.rect.height < 1f) return float.MinValue;
            rt.GetWorldCorners(corners);
            float top = float.MinValue, low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = Board.Flat(board.Space, corners[i]);
                top = Mathf.Max(top, at.y);
                low = Mathf.Min(low, at.x);
                high = Mathf.Max(high, at.x);
            }
            return high > left && low < right ? top : float.MinValue;
        }
    }
}
