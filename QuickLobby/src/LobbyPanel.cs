// What QuickLobby adds to the lobby's own panel at the top right: Invite Default in the left of its bar, where it works with the
// panel closed, and inside it Default Friends, which opens the list to pick them in, and for the host Lobby Setup.
// All are copies of one of the panel's own buttons, so they keep the game's look and sounds and a controller can reach them.
using System;
using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    class LobbyPanel : MonoBehaviour
    {
        // Tune the colours and the split here.
        static readonly Color TickColour = new Color(0.42f, 0.9f, 0.82f, 1f);
        const float InviteWidth = 144f;     // of the bar's 311; much less and its words shrink

        const string InviteLabel = "Invite Default";
        const float Gap = 2f, BarHeight = 36f, TickSpace = 28f;
        const float AddedHeight = 34f;      // one button and the space under it, which the panel grows by for each
        const float ResultSeconds = 5f;     // and until it can be pressed again, so a double press doesn't send everyone two invites

        static bool failed;

        LobbyUserList list;
        MPButton header, invite, choose, setUp;
        FriendPicker picker;
        LobbySetup setup;
        GameObject tick;
        Cascade dropdown;
        PushDown space;
        UIJuice gameMotion;                 // what slid the dropdown in before
        float closedHeight, gameWidth, resultUntil;
        bool contentShown;

        // The width of the column below, from Difficulty down, which the game's own panel is 73 wider than. Its own again if the
        // column is ever too narrow for the words.
        public float Width
        {
            get
            {
                float column = ((RectTransform)transform.parent).rect.width;
                return column >= 300f ? column : gameWidth;
            }
        }

        // The box under the bar, whatever is in it.
        public float BoxHeight { get { return space.Height; } }
        public bool DropdownShown { get { return list.contentArea.activeSelf && !dropdown.Closing; } }

        // Every frame for every such panel. The multiplayer menu has one too, and the pause menu; neither gets the buttons.
        public static void AfterListUpdate(LobbyUserList __instance)
        {
            if (failed || __instance.isPauseMenu || !PreGameController.instance || __instance.GetComponent<LobbyPanel>()) return;
            LobbyPanel panel = null;
            try
            {
                panel = __instance.gameObject.AddComponent<LobbyPanel>();
                panel.Build(__instance);
            }
            catch (Exception e)
            {
                failed = true;
                if (panel) panel.Remove();
                Plugin.Log.LogError("Invite Default and Lobby Setup could not be added and are off until the next launch: " + e);
            }
        }

        void Build(LobbyUserList lobbyList)
        {
            list = lobbyList;
            var template = WordedButton(list.contentArea);
            if (!template) throw new MissingMemberException("The lobby panel has changed.");
            header = Header();
            if (!header) throw new MissingMemberException("The lobby panel's bar has changed.");
            closedHeight = ((RectTransform)transform).sizeDelta.y;
            gameWidth = ((RectTransform)transform).sizeDelta.x;

            // The panel stacks its parts and gives each the full width, so the bar's two halves are placed by hand, and the
            // space they stood in is kept for what is below.
            header.GetComponent<LayoutElement>().ignoreLayout = true;
            GetComponent<VerticalLayoutGroup>().padding.top = (int)(BarHeight + Gap);
            invite = CopyButton(template, transform, InviteLabel, Invite);
            invite.GetComponent<LayoutElement>().ignoreLayout = true;
            Place((RectTransform)invite.transform, new Vector2(0f, 1f), 0f, 0f, InviteWidth, BarHeight);
            tick = Tick(invite.transform);

            choose = CopyButton(template, template.transform.parent, "", () => Open(picker, choose));
            choose.transform.SetAsFirstSibling();

            setUp = CopyButton(template, template.transform.parent, "Lobby Setup", () => Open(setup, setUp));
            setUp.transform.SetSiblingIndex(1);

            picker = Overlay.Create<FriendPicker>(this, list, template);
            setup = Overlay.Create<LobbySetup>(this, list, template);
            NameCount();
            dropdown = Cascade.Add(list.contentArea);
            space = new PushDown(transform, BarHeight + Gap);
            gameMotion = list.contentArea.GetComponent<UIJuice>();
            if (gameMotion) gameMotion.enabled = false;
            OnClick(header, AfterHeader);
            contentShown = list.contentArea.activeSelf;
            Update();
            Plugin.Log.LogInfo("Invite Default added to the lobby, for " + Friends.Count + " default friends.");
        }

        // The bar itself, which is one button. The panel's only other child is the part it opens.
        MPButton Header()
        {
            foreach (Transform child in transform)
            {
                var button = child.GetComponent<MPButton>();
                if (button && child.GetComponent<LayoutElement>()) return button;
            }
            return null;
        }

        // Any of the ones in the row at the bottom, shown or not. The panel's own fields for them are empty in the lobby.
        static MPButton WordedButton(GameObject content)
        {
            if (!content) return null;
            foreach (var words in content.GetComponentsInChildren<LanguageTextMeshController>(true))
            {
                var button = words.GetComponent<MPButton>();
                if (button && words.GetComponent<LayoutElement>()) return button;
            }
            return null;
        }

        void Update()
        {
            if (!setup) return;
            bool inLobby = PlatformSystems.lobbyManager.isInLobby, can = Friends.CanInvite, hosting = inLobby && LobbySetup.CanUse;
            Show(invite.gameObject, inLobby);
            float left = inLobby ? InviteWidth + Gap : 0f;
            Place((RectTransform)header.transform, new Vector2(0f, 1f), left, 0f, Width - left, BarHeight);
            Show(choose.gameObject, inLobby);
            Show(setUp.gameObject, hosting);
            invite.interactable = choose.interactable = can;
            var rt = (RectTransform)transform;
            float height = closedHeight + (inLobby ? AddedHeight : 0f) + (hosting ? AddedHeight : 0f);
            var size = new Vector2(Width, height);
            if (rt.sizeDelta != size) rt.sizeDelta = size;

            // The header opens and closes the panel under the list, so pressing it puts whatever is over it away.
            bool shown = DropdownShown;
            if (shown != contentShown) { picker.Close(); setup.Close(); }
            if (!can) picker.Close(false);
            if (!hosting) setup.Close(false);
            Stretch(height - BarHeight - Gap);
            contentShown = shown;
            if (resultUntil > 0f && Time.unscaledTime > resultUntil) ShowResult(null, false);
        }

        // One box for all three: it goes to the height of what is open, and whatever is on screen is drawn at the height it has.
        void Stretch(float dropdownHeight)
        {
            dropdown.Full = dropdownHeight;
            float target = picker.IsOpen ? picker.Motion.Full : setup.IsOpen ? setup.Motion.Full : contentShown ? dropdownHeight : 0f;
            if (target != space.Target)
            {
                bool closing = target < space.Height && (dropdown.Closing || picker.Motion.Closing || setup.Motion.Closing);
                space.To(target, closing, Mathf.Max(dropdown.LeavingFirst, picker.Motion.LeavingFirst, setup.Motion.LeavingFirst));
            }
            space.Step();
            dropdown.Aside(picker.Motion.Covers || setup.Motion.Covers);
            if (list.contentArea.activeSelf) dropdown.Stretch(space.Height);
            foreach (var box in new[] { picker.Motion, setup.Motion })
            {
                if (!box.gameObject.activeSelf) continue;
                box.Under = contentShown;
                box.Stretch(space.Height);
            }
        }

        void OnDisable()
        {
            if (picker) picker.Close(false);
            if (setup) setup.Close(false);
        }

        // The header's own press has just switched the dropdown on or off, so one that is leaving is switched back on to be seen
        // going. While it goes the press switched it off when it was meant to open.
        void AfterHeader()
        {
            bool open = list.contentArea.activeSelf || dropdown.Closing;
            list.contentArea.SetActive(true);
            if (open) dropdown.Open(space.Height);
            else dropdown.Close();
        }

        void Invite()
        {
            if (resultUntil > 0f) return;
            var friends = Friends.Count == 0 ? null : Friends.InviteDefaults();
            // None chosen, or none who are still on the friends list.
            if (friends == null || friends.Count == 0) { Open(picker, invite); return; }
            int here = friends.FindAll(f => f.State == FriendState.InLobby).Count, offline = friends.FindAll(f => f.State == FriendState.Offline).Count;
            if (friends.Exists(f => f.Invited)) ShowResult("Invited", true);
            else if (here == friends.Count) ShowResult("All Here", true);
            else if (here + offline < friends.Count) ShowResult("Failed", false);
            else ShowResult(here > 0 ? "Rest Offline" : "All Offline", false);
        }

        void Open(Overlay overlay, MPButton from)
        {
            overlay.Open(from);
        }

        public void NameCount()
        {
            choose.GetComponentInChildren<TMP_Text>(true).text = "Default Friends" + (Friends.Count > 0 ? " (" + Friends.Count + ")" : "");
        }

        // On the button itself for a few seconds. Null puts its own words back.
        void ShowResult(string words, bool ticked)
        {
            resultUntil = words == null ? 0f : Time.unscaledTime + ResultSeconds;
            var label = invite.GetComponentInChildren<TMP_Text>(true);
            label.text = words ?? InviteLabel;
            label.margin = Vector4.zero;
            float width = label.GetPreferredValues(label.text).x;       // before the margin, which it would count
            label.margin = new Vector4(ticked ? TickSpace : 0f, 0f, 0f, 0f);
            tick.SetActive(ticked);
            if (!ticked) return;
            float middle = (InviteWidth + TickSpace) / 2f;
            Place((RectTransform)tick.transform, new Vector2(1f, 0.5f), middle - width / 2f - 8f, BarHeight / 2f, 20f, 20f);
        }

        // Drawn from two strokes, since the game's font has no tick.
        static GameObject Tick(Transform parent)
        {
            var holder = Box(parent, "Tick", Color.clear);
            Stroke(holder.transform, 1f, 10f, 8f, 17f);
            Stroke(holder.transform, 7f, 17f, 19f, 3f);
            holder.gameObject.SetActive(false);
            return holder.gameObject;
        }

        static void Stroke(Transform parent, float x1, float y1, float x2, float y2)
        {
            const float thick = 4f;
            var line = Box(parent, "Stroke", TickColour);
            var along = new Vector2(x2 - x1, y1 - y2);
            Place(line.rectTransform, new Vector2(0.5f, 0.5f), (x1 + x2) / 2f, (y1 + y2) / 2f, along.magnitude + thick / 2f, thick);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            var shadow = line.gameObject.AddComponent<Shadow>();        // as the words beside it have
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        }

        void Remove()
        {
            if (closedHeight > 0f) ((RectTransform)transform).sizeDelta = new Vector2(gameWidth, closedHeight);
            if (header)
            {
                header.GetComponent<LayoutElement>().ignoreLayout = false;
                GetComponent<VerticalLayoutGroup>().padding.top = 0;
            }
            if (invite) Destroy(invite.gameObject);
            if (choose) Destroy(choose.gameObject);
            if (setUp) Destroy(setUp.gameObject);
            if (picker) Destroy(picker.gameObject);
            if (setup) Destroy(setup.gameObject);
            if (dropdown) dropdown.Remove();
            if (space != null) space.Remove();
            if (gameMotion) gameMotion.enabled = true;
            Destroy(this);
        }

        // The rest is what the boxes over it are made of too.

        public static MPButton CopyButton(MPButton template, Transform parent, string label, Action onClick)
        {
            var go = Instantiate(template.gameObject, parent);
            go.name = "QuickLobby " + label;
            // Before it is switched on: this would put the game's own words back.
            foreach (var words in go.GetComponentsInChildren<LanguageTextMeshController>(true)) DestroyImmediate(words);
            foreach (var shortcut in go.GetComponentsInChildren<HGGamepadInputEvent>(true)) DestroyImmediate(shortcut);
            var button = go.GetComponent<MPButton>();
            button.onClick = new Button.ButtonClickedEvent();       // drops what the copied one does
            OnClick(button, onClick);
            go.GetComponentInChildren<TMP_Text>(true).text = label;
            go.SetActive(true);
            return button;
        }

        public static void OnClick(MPButton button, Action onClick)
        {
            button.onClick.AddListener(() =>
            {
                try { onClick(); }
                catch (Exception e) { Plugin.Log.LogError("A lobby button failed: " + e); }
            });
        }

        public static Image Box(Transform parent, string name, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Words(Transform parent, TMP_Text like, string text, float size, Color colour, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = like.font;
            t.fontSharedMaterial = like.fontSharedMaterial;
            t.fontSize = size;
            t.color = colour;
            t.alignment = align;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.richText = false;             // a Steam name can hold anything, tags included
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        // From the parent's top left corner, y counted downwards. pivot: which corner of the part goes there.
        public static void Place(RectTransform rt, Vector2 pivot, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        static void Show(GameObject go, bool on) { if (go.activeSelf != on) go.SetActive(on); }
    }
}
