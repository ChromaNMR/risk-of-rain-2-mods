// Lobby Setup: the settings of the skipped Create Multiplayer Game screen and Wait For Everyone, changed in the lobby that is
// already open. Each press applies at once, for everyone in it.
using System;
using System.Collections.Generic;
using HarmonyLib;
using RoR2;
using RoR2.Networking;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace RainCheck
{
    class LobbySetup : Overlay
    {
        const float HintHeight = 50f, FieldWidth = 150f;
        const int RowCount = 7;
        const int LongestPassword = 32;
        const string Hint = "Changes apply at once. All but the password are kept for next time.";

        class Row
        {
            public MPButton Button;
            public GameObject Hover;
            public TMP_Text Name, Value;
            public Func<string> Text, About;
            public Func<bool> On;           // null for a value that isn't on or off
            public Func<bool> Can;          // null when it can always be changed
        }

        static int typedOn = -10;

        readonly List<Row> rows = new List<Row>();
        TMP_Text hint;
        TMP_InputField password;
        MPButton passwordRow;

        // The settings are the host's, and a solo lobby, a server that doesn't listen, has no use for them.
        public static bool CanUse
        {
            get { return NetworkServer.active && !NetworkServer.dontListen && PreGameController.instance && PlatformSystems.lobbyManager.ownsLobby; }
        }

        protected override List<MPButton> Fill(TMP_Text like)
        {
            rows.Clear();
            Frame(RowCount * (RowHeight + RowGap) + HintHeight);

            // Once the run is starting, a new mode would reach only part of it.
            Func<bool> waiting = () => PreGameController.instance && PreGameController.instance.NetworkpregameStateInternal == 0;
            Add(like, "Game Mode", ModeName, () => "What kind of run this is. Difficulty and artifacts can change with it.", null, waiting, NextMode);
            Add(like, "Visibility", VisibilityName, AboutVisibility, null, null, NextVisibility);
            Add(like, "Wait For Everyone", null,
                () => ReadyWait.WaitForEveryone.Value ? "The run starts once every player has pressed Ready." : "The run starts when the countdown ends, ready or not.",
                () => ReadyWait.WaitForEveryone.Value, () => LobbyTools.WaitWorks, () => ReadyWait.WaitForEveryone.Value = !ReadyWait.WaitForEveryone.Value);
            Add(like, "Multiplayer Pause", null,
                () => PauseOn ? "Any player can pause, which stops the game for everyone." : "Nobody can stop the game. The menu opens over it.",
                () => PauseOn, null, () => Switch(PreGameController.cvSvAllowMultiplayerPause, Remembered.KeepPause));
            Add(like, "Remote Operation", null,
                () => RemoteOn ? "Dead players can pay to come back as a drone." : "Dead players can't pay to come back as a drone.",
                () => RemoteOn, null, () => Switch(PreGameController.cvSvAllowRemoteOperation, Remembered.KeepRemote));
            passwordRow = Add(like, "Password", () => "", () => "Players type it to join. Forgotten when you close the game.", null, null, Type).Button;
            MakeField(like);
            Add(like, "Open Host Screen", () => ">", () => "Takes everyone back to the menu and opens Create Multiplayer Game.", null, null, AskToLeave);

            var words = LobbyPanel.Words(transform, like, Hint, 17f, Dim, TextAlignmentOptions.Center);
            words.enableWordWrapping = true;
            LobbyPanel.Place(words.rectTransform, new Vector2(0f, 1f), Edge + 4f, RowsTop + RowCount * (RowHeight + RowGap) + 2f, Width - 2f * Edge - 8f, HintHeight);
            hint = words;

            Refresh();
            var stops = new List<MPButton>();
            foreach (var row in rows) stops.Add(row.Button);
            return stops;
        }

        Row Add(TMP_Text like, string name, Func<string> text, Func<string> about, Func<bool> on, Func<bool> can, Action press)
        {
            var row = new Row { Text = text, About = about, On = on, Can = can };
            float width = Width - 2f * Edge;
            Image fill, hover;
            row.Button = RowButton(transform, "Setup " + name, Edge, RowsTop + rows.Count * (RowHeight + RowGap), width, () => { press(); Refresh(); }, out fill, out hover);
            row.Hover = hover.gameObject;
            row.Name = LobbyPanel.Words(fill.transform, like, name, 21f, Color.white, TextAlignmentOptions.Left);
            LobbyPanel.Place(row.Name.rectTransform, new Vector2(0f, 1f), 10f, 0f, 160f, RowHeight);
            row.Value = LobbyPanel.Words(fill.transform, like, "", 21f, Bright, TextAlignmentOptions.Right);
            LobbyPanel.Place(row.Value.rectTransform, new Vector2(1f, 1f), width - 10f, 0f, 112f, RowHeight);
            rows.Add(row);
            return row;
        }

        void Update()
        {
            if (!IsOpen) return;        // the lobby itself may be gone
            if (Typing) typedOn = Time.frameCount;
            Refresh();
        }

        // Every frame, because another mod or the console can change these too.
        void Refresh()
        {
            string about = Hint;
            foreach (var row in rows)
            {
                bool can = row.Can == null || row.Can();
                if (row.Button.interactable != can) row.Button.interactable = can;
                row.Name.color = can ? Color.white : Dim;
                bool on = row.On == null || row.On();
                Say(row.Value, row.On == null ? row.Text() : on ? "On" : "Off");
                row.Value.color = can && on ? Bright : Dim;
                if (row.Hover.activeSelf) about = row.About();
            }
            Say(hint, about);
        }

        static void Say(TMP_Text words, string text) { if (words.text != text) words.text = text; }

        // Game mode

        static string ModeName()
        {
            var mode = GameModeCatalog.GetGameModePrefabComponent(PreGameController.instance.gameModeIndex);
            return mode ? Language.GetString(mode.nameToken) : "";
        }

        static void NextMode()
        {
            var lobby = PreGameController.instance;
            var modes = Remembered.PickableModes();
            if (modes.Count == 0) return;
            var now = GameModeCatalog.GetGameModePrefabComponent(lobby.gameModeIndex);
            var next = modes[(modes.IndexOf(now) + 1) % modes.Count];
            if (next == now) return;
            Remembered.KeepMode(next.name);
            // What the lobby does as it opens: the run's seed comes from its mode, and the mode decides which rules can be picked.
            lobby.gameModeIndex = GameModeCatalog.FindGameModeIndex(next.name);
            lobby.runSeed = next.GenerateSeedForNewRun();
            lobby.RecalculateModifierAvailability();
            Announce();
        }

        // Visibility

        public static string VisibilityName()
        {
            var type = PlatformSystems.lobbyManager.currentLobbyType;
            return type == LobbyType.Public ? Language.GetString("STEAM_LOBBY_PUBLIC")
                : type == LobbyType.FriendsOnly ? Language.GetString("STEAM_LOBBY_FRIENDSONLY")
                : type == LobbyType.Private ? Language.GetString("STEAM_LOBBY_PRIVATE") : "";
        }

        static string AboutVisibility()
        {
            var type = PlatformSystems.lobbyManager.currentLobbyType;
            return type == LobbyType.Public ? "Anyone can find this lobby and join."
                : type == LobbyType.FriendsOnly ? "Friends can join without an invite. Nobody else can." : "Only people who are invited can join.";
        }

        static void NextVisibility()
        {
            var type = PlatformSystems.lobbyManager.currentLobbyType;
            var next = type == LobbyType.Private ? LobbyType.FriendsOnly : type == LobbyType.FriendsOnly ? LobbyType.Public : LobbyType.Private;
            // What the game's own console setting calls. Its property for this does nothing, on Steam or Epic.
            ((PCLobbyManager)PlatformSystems.lobbyManager).SetLobbyTypeConVarString(next.ToString());
            Remembered.KeepVisibility(next);
        }

        // On and off

        static bool PauseOn { get { return PreGameController.cvSvAllowMultiplayerPause.value; } }
        static bool RemoteOn { get { return PreGameController.cvSvAllowRemoteOperation.value; } }

        static void Switch(RoR2.ConVar.BoolConVar setting, Action<bool> keep)
        {
            bool on = !setting.value;
            setting.SetString(on ? "1" : "0");
            keep(on);
            Announce();
        }

        static readonly System.Reflection.FieldInfo NextUpdate = AccessTools.Field(typeof(PreGameController), "lobbyBackgroundTimeToRefresh");

        // The game sends the mode, pause and Remote Operation to everyone in the lobby every four seconds. This makes that now.
        // It also tells Steam or Epic, which describe the lobby to people who aren't in it yet.
        static void Announce()
        {
            if (NextUpdate != null) NextUpdate.SetValue(PreGameController.instance, 0f);
            if (PlatformSystems.lobbyManager is SteamworksLobbyManager) SteamworksLobbyDataGenerator.SetDirty();
            else EOSLobbyDataGenerator.SetDirty();
        }

        // Password

        void MakeField(TMP_Text like)
        {
            var row = passwordRow.transform;
            var edge = LobbyPanel.Box(row, "Field", BoxEdge);
            LobbyPanel.Place(edge.rectTransform, new Vector2(1f, 1f), Width - 2f * Edge - 6f, 4f, FieldWidth, RowHeight - 8f);
            edge.gameObject.SetActive(false);       // so the field starts with its parts in place
            var view = LobbyPanel.Box(edge.transform, "View", BoxFill);
            LobbyPanel.Place(view.rectTransform, new Vector2(0f, 1f), 1.5f, 1.5f, FieldWidth - 3f, RowHeight - 11f);
            view.gameObject.AddComponent<Mask>();
            var none = LobbyPanel.Words(view.transform, like, "None", 19f, Dim, TextAlignmentOptions.Left);
            var words = LobbyPanel.Words(view.transform, like, "", 19f, Bright, TextAlignmentOptions.Left);
            words.overflowMode = TextOverflowModes.Overflow;
            foreach (var t in new[] { none, words })
            {
                t.rectTransform.anchorMin = Vector2.zero;
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = new Vector2(8f, 0f);
                t.rectTransform.offsetMax = new Vector2(-8f, 0f);
            }

            password = edge.gameObject.AddComponent<TMP_InputField>();
            password.transition = Selectable.Transition.None;
            password.navigation = new Navigation { mode = Navigation.Mode.None };
            password.textViewport = view.rectTransform;
            password.textComponent = words;
            password.placeholder = none;
            password.fontAsset = words.font;
            password.pointSize = 19f;
            password.contentType = TMP_InputField.ContentType.Password;     // stars, as on the host screen
            password.characterLimit = LongestPassword;
            password.richText = false;
            password.customCaretColor = true;
            password.caretColor = Color.white;
            password.caretWidth = 2;
            password.selectionColor = new Color(0.07f, 0.36f, 0.35f, 1f);
            password.text = NetworkManagerSystem.SvPasswordConVar.instance.value;
            password.onEndEdit.AddListener(SetPassword);
            edge.gameObject.SetActive(true);
        }

        bool Typing { get { return password && password.isFocused; } }

        void Type()
        {
            var events = Events;
            if (!events) return;
            events.SetSelectedGameObject(password.gameObject);
            password.ActivateInputField();
        }

        // On Enter or a press anywhere else. After Escape the field has already put the old one back.
        void SetPassword(string text)
        {
            typedOn = Time.frameCount;
            var setting = NetworkManagerSystem.SvPasswordConVar.instance;
            if (text != setting.value)
            {
                setting.SetString(text);
                Announce();
                Plugin.Log.LogInfo(text == "" ? "Lobby password removed." : "Lobby password set.");
            }
            Select(passwordRow);
        }

        protected override bool CancelInside()
        {
            if (!JustTyped) return false;
            if (Typing) password.DeactivateInputField();
            return true;
        }

        // Ends the typing, which sets the password, at once and not when the box is gone.
        protected override void Leaving() { if (Typing) password.DeactivateInputField(); }

        // Also for the frame after, because the field can end before whatever else reads the same key.
        static bool JustTyped { get { return Time.frameCount - typedOn <= 1; } }

        // Enter opens the lobby's chat, so the chat doesn't look at keys that are meant for the password.
        public static bool BeforeChatUpdate() { return !JustTyped; }

        // Host screen

        void AskToLeave()
        {
            int others = NetworkUser.readOnlyInstancesList.Count - NetworkUser.readOnlyLocalPlayersList.Count;
            if (others <= 0) { Close(); Skip.OpenHostScreen(); return; }
            if (SimpleDialogBox.instancesList.Count > 0) return;
            Close();
            Ask();
        }

        void Ask()
        {
            var box = SimpleDialogBox.Create(Events);
            // Plain words work as tokens: one the game doesn't know shows as itself.
            box.headerToken = new SimpleDialogBox.TokenParamsPair("Open The Host Screen?", new object[0]);
            box.descriptionToken = new SimpleDialogBox.TokenParamsPair("Everyone in the lobby goes back to the menu.", new object[0]);
            box.AddActionButton(() => Skip.OpenHostScreen(), "Open", true, new object[0]);
            box.AddCancelButton("Stay", new object[0]);
        }
    }
}
