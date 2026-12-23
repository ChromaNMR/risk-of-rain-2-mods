// The list of your Steam friends, over the lobby's panel, for picking who Invite Default invites. Each press is saved at once.
using System.Collections.Generic;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    class FriendPicker : Overlay
    {
        // Tune the colours here. The rest are in Overlay.cs.
        static readonly Color ChosenFill = new Color(0.05f, 0.28f, 0.27f, 1f);      // a default friend
        static readonly Color ChosenHover = new Color(0.07f, 0.36f, 0.35f, 1f);
        static readonly Color NoteFill = new Color(0.45f, 0.27f, 0.05f, 1f);        // apart from the chosen rows right under it

        const float BarWidth = 8f, NoteHeight = 42f;

        class Row
        {
            public Friend Friend;
            public MPButton Button;
            public Image Fill, Hover, Tick;
        }

        readonly List<Row> rows = new List<Row>();
        ScrollRect scroll;
        GameObject lastSelected;
        TMP_Text note;                      // null unless the list opened with nobody chosen

        protected override List<MPButton> Fill(TMP_Text like)
        {
            rows.Clear();
            lastSelected = null;
            var friends = Friends.All();
            // Says what to do here, to someone who pressed the invite button before choosing anyone. It stays until the list
            // is closed, so the rows don't jump away from under the first press.
            note = null;
            float top = RowsTop;
            if (friends.Count > 0 && !friends.Exists(f => Friends.IsDefault(f.Id))) top += NoteHeight + RowGap;
            Frame(top - RowsTop + friends.Count * (RowHeight + RowGap) - RowGap);
            if (top > RowsTop) MakeNote(like);
            float length = Mathf.Max(friends.Count, 1) * (RowHeight + RowGap) - RowGap;
            float listHeight = Mathf.Min(length, Motion.Full - Around - (top - RowsTop));

            bool scrolls = length > listHeight;
            float rowWidth = Width - 2f * Edge - (scrolls ? BarWidth + 4f : 0f);
            var content = List(top, rowWidth, listHeight, length, scrolls);
            foreach (var friend in friends) rows.Add(MakeRow(content, like, friend, rowWidth, rows.Count * (RowHeight + RowGap)));
            if (friends.Count == 0)
            {
                var none = LobbyPanel.Words(transform, like, "Steam gave no friends", 19f, Dim, TextAlignmentOptions.Center);
                LobbyPanel.Place(none.rectTransform, new Vector2(0f, 1f), Edge, RowsTop, Width - 2f * Edge, RowHeight);
            }
            var stops = new List<MPButton>();
            foreach (var row in rows) stops.Add(row.Button);
            return stops;
        }

        void MakeNote(TMP_Text like)
        {
            const float size = 26f;
            var box = LobbyPanel.Box(transform, "Note", NoteFill);
            LobbyPanel.Place(box.rectTransform, new Vector2(0f, 1f), Edge, RowsTop, Width - 2f * Edge, NoteHeight);
            Icons.Picture(box.transform, "Picture", Icons.Invite, 9f, (NoteHeight - size) / 2f, size);
            note = LobbyPanel.Words(box.transform, like, "", 16f, Color.white, TextAlignmentOptions.Left);
            note.enableWordWrapping = true;
            LobbyPanel.Place(note.rectTransform, new Vector2(0f, 1f), 18f + size, 0f, Width - 2f * Edge - 26f - size, NoteHeight);
            SayNote();
        }

        void SayNote()
        {
            if (!note) return;
            int chosen = rows.FindAll(r => Friends.IsDefault(r.Friend.Id)).Count;
            note.text = chosen == 0 ? "No default friends yet. Tick the friends this button should invite."
                : "This button now invites " + (chosen == 1 ? "1 friend" : chosen + " friends") + ", if they are online.";
        }

        RectTransform List(float top, float width, float height, float length, bool scrolls)
        {
            // A Mask and not a RectMask2D, which cuts along the screen's own axes and this panel is tilted.
            var view = LobbyPanel.Box(transform, "List", Color.white);
            view.raycastTarget = true;      // so the wheel also works between the rows
            view.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            LobbyPanel.Place(view.rectTransform, new Vector2(0f, 1f), Edge, top, width, height);
            var content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
            content.SetParent(view.transform, false);
            LobbyPanel.Place(content, new Vector2(0f, 1f), 0f, 0f, width, length);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = RowHeight + RowGap;
            if (!scrolls) return content;

            var track = LobbyPanel.Box(transform, "Bar", BoxFill);
            track.raycastTarget = true;
            LobbyPanel.Place(track.rectTransform, new Vector2(0f, 1f), Width - Edge - BarWidth, top, BarWidth, height);
            var handle = LobbyPanel.Box(track.transform, "Handle", BoxEdge);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = Vector2.zero;      // the bar sets its size through its anchors
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroll.verticalScrollbar = bar;
            return content;
        }

        Row MakeRow(RectTransform content, TMP_Text like, Friend friend, float width, float y)
        {
            const float tick = 18f, line = 2f, state = 84f;
            var row = new Row { Friend = friend };
            row.Button = RowButton(content, "Friend", 0f, y, width, () =>
            {
                Friends.SetDefault(friend.Id, !Friends.IsDefault(friend.Id));
                Colour(row);
                SayNote();
                panel.NameCount();
            }, out row.Fill, out row.Hover);
            var area = row.Fill.transform;

            float middle = (RowHeight - tick) / 2f;
            var box = LobbyPanel.Box(area, "Tick", BoxEdge);
            LobbyPanel.Place(box.rectTransform, new Vector2(0f, 1f), 10f, middle, tick, tick);
            row.Tick = LobbyPanel.Box(box.transform, "Fill", BoxFill);
            LobbyPanel.Place(row.Tick.rectTransform, new Vector2(0f, 1f), line, line, tick - 2f * line, tick - 2f * line);

            float left = 10f + tick + 10f;
            var name = LobbyPanel.Words(area, like, friend.Name, 21f, Color.white, TextAlignmentOptions.Left);
            LobbyPanel.Place(name.rectTransform, new Vector2(0f, 1f), left, 0f, width - left - state - 14f, RowHeight);
            var doing = LobbyPanel.Words(area, like, StateName(friend.State), 18f, friend.State == FriendState.Offline ? Dim : Bright, TextAlignmentOptions.Right);
            LobbyPanel.Place(doing.rectTransform, new Vector2(0f, 1f), width - state - 10f, 0f, state, RowHeight);

            Colour(row);
            return row;
        }

        static void Colour(Row row)
        {
            bool on = Friends.IsDefault(row.Friend.Id);
            row.Fill.color = on ? ChosenFill : RowFill;
            row.Hover.color = on ? ChosenHover : RowHover;
            row.Tick.color = on ? Bright : BoxFill;
        }

        static string StateName(FriendState state)
        {
            return state == FriendState.InLobby ? "In Lobby" : state == FriendState.InGame ? "In Game" : state == FriendState.Online ? "Online" : "Offline";
        }

        // Keeps the friend a controller is on in view. A mouse scrolls for itself.
        void Update()
        {
            if (!scroll || !OnController()) return;
            var now = Events.currentSelectedGameObject;
            if (now == lastSelected) return;
            lastSelected = now;
            if (!now || now.transform.parent != scroll.content) return;
            float most = scroll.content.rect.height - scroll.viewport.rect.height;
            if (most <= 0f) return;
            float top = -((RectTransform)now.transform).anchoredPosition.y, at = scroll.content.anchoredPosition.y;
            at = Mathf.Clamp(at, top + RowHeight - scroll.viewport.rect.height, top);
            scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, most));
        }
    }
}
