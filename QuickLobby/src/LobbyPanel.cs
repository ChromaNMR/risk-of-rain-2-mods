// What QuickLobby adds to the lobby's own panel at the top right: Invite Default beside its header, where it works with the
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
        // Tune the colours here.
        static readonly Color ResultFill = new Color(0.05f, 0.055f, 0.08f, 0.95f);
        static readonly Color Good = new Color(0.42f, 0.9f, 0.82f, 1f);
        static readonly Color Quiet = new Color(0.68f, 0.72f, 0.78f, 1f);
        static readonly Color Bad = new Color(1f, 0.5f, 0.45f, 1f);

        const float InviteWidth = 220f, Gap = 6f, LineHeight = 28f;
        const float AddedHeight = 34f;      // one button and the space under it, which the panel grows by for each
        const float ResultSeconds = 8f;
        const float AgainAfter = 5f;        // so a double press doesn't send everyone two invites

        static bool failed;

        LobbyUserList list;
        MPButton invite, choose, setUp;
        FriendPicker picker;
        LobbySetup setup;
        GameObject result;
        float closedHeight, resultUntil, inviteAgainAt;
        bool contentShown;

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
            closedHeight = ((RectTransform)transform).sizeDelta.y;

            invite = CopyButton(template, transform, "Invite Default", Invite);
            invite.GetComponent<LayoutElement>().ignoreLayout = true;
            Place((RectTransform)invite.transform, new Vector2(1f, 1f), -Gap, 0f, InviteWidth, 36f);

            choose = CopyButton(template, template.transform.parent, "", () => Open(picker, choose));
            choose.transform.SetAsFirstSibling();

            setUp = CopyButton(template, template.transform.parent, "Lobby Setup", () => Open(setup, setUp));
            setUp.transform.SetSiblingIndex(1);

            picker = Overlay.Create<FriendPicker>(this, list, template);
            setup = Overlay.Create<LobbySetup>(this, list, template);
            NameCount();
            contentShown = list.contentArea.activeSelf;
            Update();
            Plugin.Log.LogInfo("Invite Default added to the lobby, for " + Friends.Count + " default friends.");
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
            Show(choose.gameObject, inLobby);
            Show(setUp.gameObject, hosting);
            invite.interactable = choose.interactable = can;
            var rt = (RectTransform)transform;
            float height = closedHeight + (inLobby ? AddedHeight : 0f) + (hosting ? AddedHeight : 0f);
            if (rt.sizeDelta.y != height) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);

            // The header opens and closes the panel under the list, so pressing it puts whatever is over it away.
            bool shown = list.contentArea.activeSelf;
            if (shown != contentShown || !can) picker.Close();
            if (shown != contentShown || !hosting) setup.Close();
            contentShown = shown;
            if (result && Time.unscaledTime > resultUntil) Destroy(result);
        }

        void OnDisable()
        {
            if (picker) picker.Close();
            if (setup) setup.Close();
        }

        void Invite()
        {
            if (Friends.Count == 0) { Open(picker, invite); return; }
            if (Time.unscaledTime < inviteAgainAt) return;
            inviteAgainAt = Time.unscaledTime + AgainAfter;
            ShowResult(Friends.InviteDefaults());
        }

        void Open(Overlay overlay, MPButton from)
        {
            if (result) Destroy(result);
            overlay.Open(from);
        }

        public void NameCount()
        {
            choose.GetComponentInChildren<TMP_Text>(true).text = "Default Friends" + (Friends.Count > 0 ? " (" + Friends.Count + ")" : "");
        }

        // Who was invited and who wasn't, under the button for a few seconds.
        void ShowResult(List<Friend> friends)
        {
            if (result) Destroy(result);
            resultUntil = Time.unscaledTime + ResultSeconds;
            var box = Box(transform, "QuickLobbyResult", ResultFill);
            result = box.gameObject;
            result.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(box.rectTransform, new Vector2(1f, 1f), -Gap, 36f + Gap, InviteWidth, Mathf.Max(1, friends.Count) * LineHeight + 8f);
            var like = invite.GetComponentInChildren<TMP_Text>(true);
            if (friends.Count == 0) Line(like, 0, "Not on your friends list", "", Quiet);
            for (int i = 0; i < friends.Count; i++)
            {
                var f = friends[i];
                if (f.State == FriendState.InLobby) Line(like, i, f.Name, "In Lobby", Quiet);
                else if (f.State == FriendState.Offline) Line(like, i, f.Name, "Offline", Quiet);
                else if (f.Invited) Line(like, i, f.Name, "Invited", Good);
                else Line(like, i, f.Name, "Failed", Bad);
            }
        }

        void Line(TMP_Text like, int row, string name, string state, Color colour)
        {
            float y = 4f + row * LineHeight, stateWidth = state == "" ? 0f : 82f;
            var left = Words(result.transform, like, name, 19f, Color.white, TextAlignmentOptions.Left);
            Place(left.rectTransform, new Vector2(0f, 1f), 8f, y, InviteWidth - 20f - stateWidth, LineHeight);
            var right = Words(result.transform, like, state, 19f, colour, TextAlignmentOptions.Right);
            Place(right.rectTransform, new Vector2(0f, 1f), InviteWidth - 8f - stateWidth, y, stateWidth, LineHeight);
        }

        void Remove()
        {
            if (list) ((RectTransform)transform).sizeDelta = new Vector2(((RectTransform)transform).sizeDelta.x, closedHeight);
            if (invite) Destroy(invite.gameObject);
            if (choose) Destroy(choose.gameObject);
            if (setUp) Destroy(setUp.gameObject);
            if (picker) Destroy(picker.gameObject);
            if (setup) Destroy(setup.gameObject);
            if (result) Destroy(result);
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
