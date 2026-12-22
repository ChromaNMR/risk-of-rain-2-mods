// The list of your Steam friends, over the lobby's panel, for picking who Invite Default invites. Each press is saved at once.
using System.Collections.Generic;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    class FriendPicker : MonoBehaviour
    {
        // Tune the colours here.
        static readonly Color PanelFill = new Color(0.05f, 0.055f, 0.08f, 1f);
        static readonly Color RowFill = new Color(0.114f, 0.13f, 0.17f, 1f);
        static readonly Color RowHover = new Color(0.19f, 0.22f, 0.285f, 1f);
        static readonly Color ChosenFill = new Color(0.05f, 0.28f, 0.27f, 1f);      // a default friend
        static readonly Color ChosenHover = new Color(0.07f, 0.36f, 0.35f, 1f);
        static readonly Color TickEdge = new Color(0.52f, 0.54f, 0.575f, 1f);
        static readonly Color TickOff = new Color(0.07f, 0.08f, 0.105f, 1f);
        static readonly Color TickOn = new Color(0.42f, 0.9f, 0.82f, 1f);
        static readonly Color Here = new Color(0.42f, 0.9f, 0.82f, 1f);             // in the lobby, in the game or online
        static readonly Color Away = new Color(0.55f, 0.58f, 0.64f, 1f);

        const float Width = 384f, Edge = 8f, TitleHeight = 36f, RowHeight = 34f, RowGap = 2f, DoneHeight = 32f, BarWidth = 8f;
        const int MostRows = 11;            // shown at once; the rest scroll

        class Row
        {
            public Friend Friend;
            public MPButton Button;
            public Image Fill, Hover, Tick;
        }

        static FriendPicker open;
        static int closedOn = -1;

        LobbyPanel panel;
        LobbyUserList list;
        MPButton template, openedFrom;
        readonly List<Row> rows = new List<Row>();
        ScrollRect scroll;
        GameObject lastSelected;

        public static FriendPicker Create(LobbyPanel panel, LobbyUserList list, MPButton template)
        {
            var root = LobbyPanel.Box(panel.transform, "QuickLobbyFriends", PanelFill);
            root.raycastTarget = true;      // so a press between the rows doesn't reach what is behind
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var picker = root.gameObject.AddComponent<FriendPicker>();
            picker.panel = panel;
            picker.list = list;
            picker.template = template;
            root.gameObject.SetActive(false);
            return picker;
        }

        public void Open(MPButton from)
        {
            if (open == this) return;
            open = this;
            openedFrom = from;
            gameObject.SetActive(true);
            Layer();
            Fill(Friends.All());
            Select(rows.Count > 0 ? rows[0].Button : null);
        }

        public void Close()
        {
            if (open != this) return;
            open = null;
            bool hadController = OnController();
            gameObject.SetActive(false);
            if (hadController && openedFrom && openedFrom.isActiveAndEnabled) Select(openedFrom);
        }

        // Escape or a controller's B, which would otherwise open the pause menu or leave the lobby. True if the press was for the
        // list. It stays true for the rest of that frame, so the same press doesn't do both.
        public static bool CloseOnCancel()
        {
            if (closedOn == Time.frameCount) return true;
            if (!open) return false;
            closedOn = Time.frameCount;
            open.Close();
            return true;
        }

        public static bool BeforeTogglePause() { return !CloseOnCancel(); }

        // Every frame for every button with a controller shortcut.
        public static bool BeforeGamepadInput(HGGamepadInputEvent __instance)
        {
            if (!open && closedOn != Time.frameCount) return true;
            if (__instance.actionName != "UICancel") return true;
            var events = open ? open.Events : null;
            if (events && events.player != null && events.player.GetButtonDown("UICancel")) CloseOnCancel();
            return false;
        }

        // The panel's parts are each drawn in an order of their own, so without one the list would be behind them. Only works on
        // something that is switched on.
        void Layer()
        {
            var canvas = GetComponent<Canvas>();
            if (!canvas)
            {
                canvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<GraphicRaycaster>();
            }
            var under = panel.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = (under ? under.sortingOrder : 0) + 5;
            canvas.additionalShaderChannels = under ? under.additionalShaderChannels : AdditionalCanvasShaderChannels.TexCoord1;
        }

        void Fill(List<Friend> friends)
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            rows.Clear();
            lastSelected = null;
            var like = template.GetComponentInChildren<TMP_Text>(true);
            int shown = Mathf.Clamp(friends.Count, 1, MostRows);
            float listHeight = shown * (RowHeight + RowGap) - RowGap, listTop = Edge + TitleHeight;
            float height = listTop + listHeight + Edge + DoneHeight + Edge;
            LobbyPanel.Place((RectTransform)transform, new Vector2(0f, 1f), 0f, 38f, Width, height);

            // The outline of the panel it covers.
            var outline = list.contentArea.transform.Find("BorderImage");
            if (outline) Instantiate(outline.gameObject, transform).GetComponent<Image>().raycastTarget = false;

            var title = LobbyPanel.Words(transform, like, "Default Friends", 24f, Color.white, TextAlignmentOptions.Center);
            LobbyPanel.Place(title.rectTransform, new Vector2(0f, 1f), Edge, Edge - 2f, Width - 2f * Edge, TitleHeight);

            bool scrolls = friends.Count > shown;
            float rowWidth = Width - 2f * Edge - (scrolls ? BarWidth + 4f : 0f);
            var content = List(listTop, rowWidth, listHeight, friends.Count * (RowHeight + RowGap) - RowGap, scrolls);
            foreach (var friend in friends) rows.Add(MakeRow(content, like, friend, rowWidth, rows.Count * (RowHeight + RowGap)));
            if (friends.Count == 0)
            {
                var none = LobbyPanel.Words(transform, like, "Steam gave no friends", 19f, Away, TextAlignmentOptions.Center);
                LobbyPanel.Place(none.rectTransform, new Vector2(0f, 1f), Edge, listTop, Width - 2f * Edge, RowHeight);
            }

            var done = LobbyPanel.CopyButton(template, transform, "Done", Close);
            LobbyPanel.Place((RectTransform)done.transform, new Vector2(0f, 1f), Edge, height - Edge - DoneHeight, Width - 2f * Edge, DoneHeight);

            // Up and down only, from the first friend to Done and round again, so a controller stays in the list.
            var stops = new List<MPButton>();
            foreach (var row in rows) stops.Add(row.Button);
            stops.Add(done);
            for (int i = 0; i < stops.Count; i++)
                stops[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = stops[(i + stops.Count - 1) % stops.Count],
                    selectOnDown = stops[(i + 1) % stops.Count]
                };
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

            var track = LobbyPanel.Box(transform, "Bar", TickOff);
            track.raycastTarget = true;
            LobbyPanel.Place(track.rectTransform, new Vector2(0f, 1f), Width - Edge - BarWidth, top, BarWidth, height);
            var handle = LobbyPanel.Box(track.transform, "Handle", TickEdge);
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
            row.Fill = LobbyPanel.Box(content, "Friend", RowFill);
            row.Fill.raycastTarget = true;
            var area = row.Fill.transform;
            LobbyPanel.Place(row.Fill.rectTransform, new Vector2(0f, 1f), 0f, y, width, RowHeight);
            row.Hover = LobbyPanel.Box(area, "Hover", RowHover);
            LobbyPanel.Place(row.Hover.rectTransform, new Vector2(0f, 1f), 0f, 0f, width, RowHeight);
            row.Hover.gameObject.SetActive(false);

            float middle = (RowHeight - tick) / 2f;
            var box = LobbyPanel.Box(area, "Tick", TickEdge);
            LobbyPanel.Place(box.rectTransform, new Vector2(0f, 1f), 10f, middle, tick, tick);
            row.Tick = LobbyPanel.Box(box.transform, "Fill", TickOff);
            LobbyPanel.Place(row.Tick.rectTransform, new Vector2(0f, 1f), line, line, tick - 2f * line, tick - 2f * line);

            float left = 10f + tick + 10f;
            var name = LobbyPanel.Words(area, like, friend.Name, 21f, Color.white, TextAlignmentOptions.Left);
            LobbyPanel.Place(name.rectTransform, new Vector2(0f, 1f), left, 0f, width - left - state - 14f, RowHeight);
            var doing = LobbyPanel.Words(area, like, StateName(friend.State), 18f, friend.State == FriendState.Offline ? Away : Here, TextAlignmentOptions.Right);
            LobbyPanel.Place(doing.rectTransform, new Vector2(0f, 1f), width - state - 10f, 0f, state, RowHeight);

            // The button finds the player's input through the locator, which has to be there first. It shows and hides the hover
            // colour itself.
            row.Fill.gameObject.AddComponent<MPEventSystemLocator>();
            var button = row.Fill.gameObject.AddComponent<HGButton>();
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = row.Hover.gameObject;
            button.requiredTopLayer = template.requiredTopLayer;
            LobbyPanel.OnClick(button, () =>
            {
                Friends.SetDefault(friend.Id, !Friends.IsDefault(friend.Id));
                Colour(row);
                panel.NameCount();
            });
            row.Button = button;
            Colour(row);
            return row;
        }

        static void Colour(Row row)
        {
            bool on = Friends.IsDefault(row.Friend.Id);
            row.Fill.color = on ? ChosenFill : RowFill;
            row.Hover.color = on ? ChosenHover : RowHover;
            row.Tick.color = on ? TickOn : TickOff;
        }

        static string StateName(FriendState state)
        {
            return state == FriendState.InLobby ? "In Lobby" : state == FriendState.InGame ? "In Game" : state == FriendState.Online ? "Online" : "Offline";
        }

        MPEventSystem Events
        {
            get
            {
                var locator = panel.GetComponentInChildren<MPEventSystemLocator>();
                return locator ? locator.eventSystem : null;
            }
        }

        bool OnController()
        {
            var events = Events;
            return events && events.currentInputSource == MPEventSystem.InputSource.Gamepad;
        }

        void Select(MPButton button)
        {
            if (button && OnController()) Events.SetSelectedGameObject(button.gameObject);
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

        void OnDestroy() { if (open == this) open = null; }
    }
}
