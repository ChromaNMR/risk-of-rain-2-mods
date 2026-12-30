// What RainCheck does to the lobby's own panel at the top right. Its bar becomes a title with Invite Default in it (LobbyTitle.cs),
// and inside it are Default Friends, which opens the list to pick them in, and for the host Lobby Setup.
// The buttons are copies of one of the panel's own, so they keep the game's look and sounds and a controller can reach them.
using System;
using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using RoR2.UI.SkinControllers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class LobbyPanel : MonoBehaviour
    {
        // The only two heights of the box under the title, so what is below stays put between menus of the same size. The lobby
        // menu is small, and the others are too when what is in them fits. Folding.Extra adds a little to either.
        // At Small, a player with 8 artifacts and no Karma, or 4 and Karma, still has nothing folded.
        public const float Small = 316f, Large = 440f;

        public const float BoxTop = LobbyTitle.Height + 2f;
        const float ResultSeconds = 5f;     // and until it can be pressed again, so a double press doesn't send everyone two invites

        static bool failed;

        // The one on screen, if there is one.
        public static LobbyPanel Current { get; private set; }

        LobbyUserList list;
        MPButton header, choose, setUp;
        LobbyTitle title;
        FriendPicker picker;
        LobbySetup setup;
        LobbyCascade dropdown;
        PushDown space;
        Folding folding;                    // null if the game's column has changed
        readonly List<GameObject> hidden = new List<GameObject>();
        UIJuice gameMotion;                 // what slid the dropdown in before
        float closedHeight, gameWidth, resultUntil, asked, dropdownHeight = Small;
        string result;                      // what the last press of Invite Default did, for a few seconds
        bool resultTicked, contentShown, afkWas;
        CanvasGroup covered, inviteGroup;   // the bar, once something has been over it, and its invite button
        MPButton cover;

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

        public MPButton Bar { get { return header; } }

        // Something of the title's own is open under it, or still on its way out, which it only finishes with the space to itself.
        public bool BoxOpen { get { return list.contentArea.activeSelf || picker.gameObject.activeSelf || setup.gameObject.activeSelf; } }

        // The AFK panel is out, or on its way, and the column makes room for the part of it that is under the title.
        public bool AfkOpen { get; set; }

        // What the last press of Invite Default did, for a few seconds, and null the rest of the time.
        public string Result { get { return result; } }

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

            var side = transform.parent.parent;
            var rules = side ? side.GetComponentInChildren<RuleBookViewer>() : null;
            var like = SectionTitle(rules);
            if (!like || !header.transform.Find("Icon Area")) throw new MissingMemberException("The titles in the lobby have changed.");

            // The panel stacks its parts, so the title is placed by hand, and the space it stood in is kept for what is below.
            GetComponent<VerticalLayoutGroup>().padding.top = (int)BoxTop;
            title = new LobbyTitle(this, header, template, like, Invite);
            HideVisibility();

            choose = CopyButton(template, template.transform.parent, "", () => Open(picker, choose));
            choose.transform.SetAsFirstSibling();

            setUp = CopyButton(template, template.transform.parent, "Lobby Setup", () => Open(setup, setUp));
            setUp.transform.SetSiblingIndex(1);

            picker = Overlay.Create<FriendPicker>(this, list, template);
            setup = Overlay.Create<LobbySetup>(this, list, template);
            NameCount();
            dropdown = LobbyCascade.Add(list.contentArea);
            space = new PushDown(transform, rules, BoxTop);
            if (rules) folding = new Folding(rules, template);
            gameMotion = list.contentArea.GetComponent<UIJuice>();
            if (gameMotion) gameMotion.enabled = false;
            OnClick(header, AfterHeader);
            contentShown = list.contentArea.activeSelf;
            Update();
            Current = this;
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

        // From what each section is made of, because the sections themselves aren't there yet.
        static Image SectionTitle(RuleBookViewer rules)
        {
            var made = rules && rules.categoryPrefab ? rules.categoryPrefab.transform.Find("Header") : null;
            return made ? made.GetComponent<Image>() : null;
        }

        // The line over the players, which only says Private or Public. The title says it now, and the players get the room.
        void HideVisibility()
        {
            // Not the first list there, which belongs to a menu that this line can open elsewhere.
            var players = Array.Find(list.contentArea.GetComponentsInChildren<ScrollRect>(true), s => s.transform.parent.GetComponent<VerticalLayoutGroup>());
            if (!players) return;
            foreach (Transform part in players.transform.parent)
            {
                if (part == players.transform) return;
                if (!part.gameObject.activeSelf) continue;
                part.gameObject.SetActive(false);
                hidden.Add(part.gameObject);
            }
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
            Show(title.Invite.gameObject, inLobby);
            Show(choose.gameObject, inLobby);
            Show(setUp.gameObject, hosting);
            choose.interactable = can;
            var rt = (RectTransform)transform;
            var size = new Vector2(Width, BoxTop + dropdownHeight);
            if (rt.sizeDelta != size) rt.sizeDelta = size;

            // The header opens and closes the panel under the list, so pressing it puts whatever is over it away.
            bool shown = DropdownShown;
            if (shown != contentShown) { picker.Close(); setup.Close(); }
            if (!can) picker.Close(false);
            if (!hosting) setup.Close(false);
            Stretch();
            contentShown = shown;
            if (resultUntil > 0f && Time.unscaledTime > resultUntil) ShowResult(null, false);
            title.Step(result ?? (picker.IsOpen ? "Default Friends" : setup.IsOpen ? "Lobby Setup" : null),
                picker.IsOpen ? (Friends.Count == 0 ? "None Chosen" : Friends.Count + " Chosen") : inLobby ? About() : "",
                space.Target > 0f, can, resultTicked);
        }

        // The AFK panel in the bar's place, or null for the bar again. A controller that was on one is put on the other.
        public void Cover(MPButton by)
        {
            if (cover == by) return;
            if (!covered)
            {
                covered = header.GetComponent<CanvasGroup>();
                if (!covered) covered = header.gameObject.AddComponent<CanvasGroup>();
            }
            var was = cover ? cover : header;
            var now = by ? by : header;
            cover = by;
            covered.alpha = by ? 0f : 1f;
            covered.interactable = covered.blocksRaycasts = !by;
            var events = header.eventSystem;
            if (events && events.currentInputSource == MPEventSystem.InputSource.Gamepad && events.currentSelectedGameObject == was.gameObject)
                events.SetSelectedGameObject(now.gameObject);
        }

        public MPButton InviteButton { get { return title.Invite; } }

        // Out of sight while the AFK panel rolls a picture of it, but a controller that is on it stays there.
        public void ShowInvite(bool on)
        {
            if (!inviteGroup)
            {
                if (on) return;
                inviteGroup = title.Invite.GetComponent<CanvasGroup>();
                if (!inviteGroup) inviteGroup = title.Invite.gameObject.AddComponent<CanvasGroup>();
            }
            inviteGroup.alpha = on ? 1f : 0f;
            inviteGroup.blocksRaycasts = on;
        }

        public void PutUnderInvite(Transform part) { part.SetSiblingIndex(title.Invite.transform.GetSiblingIndex()); }

        // "Private, 1 of 4"
        static string About()
        {
            string who = LobbySetup.VisibilityName();
            return (who == "" ? "" : who + ", ") + PlayerCount();
        }

        // "1 of 4"
        public static string PlayerCount()
        {
            var lobby = PlatformSystems.lobbyManager;
            var data = lobby.newestLobbyData;
            int most = data != null && data.totalMaxPlayers > 0 ? data.totalMaxPlayers : RoR2Application.maxPlayers;
            return lobby.calculatedTotalPlayerCount + " of " + most;
        }

        // One box for all three: it goes to the height of what is open, and whatever is on screen is drawn at the height it has.
        void Stretch()
        {
            var over = picker.IsOpen ? picker : setup.IsOpen ? (Overlay)setup : null;
            bool afk = !over && !contentShown && AfkOpen;
            float ask = over ? over.Height : contentShown ? Small : afk ? AfkPanel.Drop : 0f;
            float seconds = PushDown.BoxSeconds, wait = 0f;
            if (ask != asked)
            {
                asked = ask;
                bool closing = ask < space.Height && (dropdown.Closing || picker.Motion.Closing || setup.Motion.Closing);
                if (closing) seconds /= LobbyCascade.CloseSpeed;
                wait = Mathf.Max(dropdown.LeavingFirst, picker.Motion.LeavingFirst, setup.Motion.LeavingFirst);
                if (afk && wait <= 0f) wait = AfkPanel.DropWait;
                if (afk || afkWas && ask == 0f) seconds = AfkPanel.DropSeconds;
                afkWas = afk;
                if (folding != null) folding.Decide(ask > 0f, afk, space.Room(ask), space.Room(0f), seconds, wait);
            }
            float extra = folding != null ? folding.Extra : 0f;
            // Each keeps the height it had while it leaves, so nothing in it jumps.
            if (over) over.Grow(extra);
            else if (contentShown) dropdownHeight = Small + extra;
            dropdown.Full = dropdownHeight;
            if (ask + extra != space.Target) space.To(ask + extra, seconds, wait);

            space.Advance();
            Vector3 above;
            bool raised = LeaveMenu.Floor(out above);
            bool lifting = space.Raise(raised, above);
            if (folding != null) folding.Step(space.Room(space.Height), space.Lift);
            space.Step(lifting || folding != null && folding.Moving);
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
            // Default Friends, opened by the invite button with the dropdown closed. The press closes it, and opens nothing.
            if (open && picker.IsOpen && !dropdown.Closing)
            {
                list.contentArea.SetActive(false);
                picker.Close();
                return;
            }
            list.contentArea.SetActive(true);
            if (open) dropdown.Open(space.Height);
            else dropdown.Close();
        }

        // For the menu over Back, which needs the room.
        public void CloseMenus()
        {
            if (!setup) return;
            picker.Close();
            setup.Close();
            if (!DropdownShown) return;
            list.contentArea.SetActive(false);      // what a press of the header does
            AfterHeader();
        }

        void Invite()
        {
            if (resultUntil > 0f) return;
            var friends = Friends.Count == 0 ? null : Friends.InviteDefaults();
            // None chosen, or none who are still on the friends list.
            if (friends == null || friends.Count == 0) { Open(picker, title.Invite); return; }
            int here = friends.FindAll(f => f.State == FriendState.InLobby).Count, offline = friends.FindAll(f => f.State == FriendState.Offline).Count;
            if (friends.Exists(f => f.Invited)) ShowResult("Invited", true);
            else if (here == friends.Count) ShowResult("All Here", true);
            else if (here + offline < friends.Count) ShowResult("Invite Failed", false);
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

        // In the title for a few seconds. Null puts its own words back.
        void ShowResult(string words, bool ticked)
        {
            result = words;
            resultTicked = ticked;
            resultUntil = words == null ? 0f : Time.unscaledTime + ResultSeconds;
        }

        void OnDestroy() { if (folding != null) folding.LetGo(); }

        void Remove()
        {
            if (closedHeight > 0f) ((RectTransform)transform).sizeDelta = new Vector2(gameWidth, closedHeight);
            GetComponent<VerticalLayoutGroup>().padding.top = 0;
            if (title != null) title.Remove();
            foreach (var part in hidden) if (part) part.SetActive(true);
            if (choose) Destroy(choose.gameObject);
            if (setUp) Destroy(setUp.gameObject);
            if (picker) Destroy(picker.gameObject);
            if (setup) Destroy(setup.gameObject);
            if (dropdown) dropdown.Remove();
            if (space != null) space.Remove();
            if (folding != null) folding.Remove();
            if (gameMotion) gameMotion.enabled = true;
            Destroy(this);
        }

        // The rest is what the boxes over it are made of too.

        public static MPButton CopyButton(MPButton template, Transform parent, string label, Action onClick)
        {
            var go = Instantiate(template.gameObject, parent);
            go.name = "RainCheck " + label;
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

        // In colours of its own. The game's would come back with every change of its look.
        public static void Recolour(MPButton button, Color normal, Color hover)
        {
            foreach (var skin in button.GetComponents<ButtonSkinController>()) DestroyImmediate(skin);
            var colours = button.colors;
            colours.normalColor = colours.selectedColor = normal;
            colours.highlightedColor = colours.pressedColor = hover;
            colours.disabledColor = new Color(normal.r, normal.g, normal.b, 0.5f);
            colours.colorMultiplier = 1f;
            button.colors = colours;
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
