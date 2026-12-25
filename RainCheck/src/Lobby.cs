// Small changes to the lobby itself: Back closes RainCheck's screen first and asks before it leaves a lobby with others in it, with
// Quit beside it (LeaveMenu.cs); the Enable Tutorial box can be hidden; and the difficulty picked last time is picked again.
// Back and Quit are also there for a friend who has RainCheck. The rest is the host's.
using System;
using System.IO;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;

namespace RainCheck
{
    static class Lobby
    {
        const string BackPath = "SafeArea/FooterPanel/NakedButton (Quit)";
        const float DifficultyDelay = 1f;   // after the lobby opens, so the game has set its own choices first

        static CharacterSelectController lobby;
        static HGButton back;
        static bool leaving;
        static GameObject tutorial;
        static readonly System.Reflection.FieldInfo TutorialField = AccessTools.Field(typeof(CharacterSelectController), "tutorialContainer");
        static PreGameController keptFor;
        static float keepAt;
        static string written;     // what the kept difficulty file holds
        static bool disabled;

        // The tutorial box, while it is shown, for the saves screen to hide while it is open.
        public static GameObject TutorialBox { get { return tutorial && tutorial.activeSelf ? tutorial : null; } }

        public static void Update()
        {
            if (disabled) return;
            try { Step(); }
            catch (Exception e)
            {
                disabled = true;
                Plugin.Log.LogError("RainCheck's lobby changes failed and are off until the next launch: " + e);
            }
        }

        static void Step()
        {
            if (!NetworkServer.active && !NetworkClient.active || Run.instance || !PreGameController.instance) { lobby = null; back = null; tutorial = null; keptFor = null; keepAt = 0f; return; }
            if (!lobby)
            {
                lobby = UnityEngine.Object.FindObjectOfType<CharacterSelectController>();
                if (!lobby) return;
                var found = lobby.transform.Find(BackPath);
                back = found ? found.GetComponent<HGButton>() : null;
                if (back)
                {
                    TakeOverBack();
                    try { LeaveMenu.Build(lobby, back); }
                    catch (Exception e) { Plugin.Log.LogError("Quit could not be added beside Back, which asks in the game's own box instead: " + e); }
                }
                else Plugin.Log.LogWarning("Lobby: Back button not found, so it won't close RainCheck's screen or ask before leaving");
                tutorial = TutorialField == null ? null : TutorialField.GetValue(lobby) as GameObject;
            }
            LeaveMenu.Step();
            SurvivorGrid.Update(lobby);
            if (NetworkServer.active) KeepDifficulty();
        }

        // Back runs RainCheck's own call first. The game's calls, which leave the lobby and slide its panels away, are switched
        // off and run from here once leaving is what was meant. A controller's B presses this same button.
        static void TakeOverBack()
        {
            for (int i = 0; i < back.onClick.GetPersistentEventCount(); i++) back.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            back.onClick.AddListener(() => Hooks.Safe("pressing Back in the lobby", OnBack));
        }

        static void OnBack()
        {
            if (leaving) return;
            if (SavesScreen.InLobby) { SavesScreen.Close(true); return; }
            if (!Plugin.ConfirmLeaving.Value || !OthersHere) { Leave(); return; }
            LeaveMenu.Ask("Leave The Lobby?", NetworkServer.active ? "You're the host, so everyone gets kicked." : null, "Leave", Leave);
        }

        // Anyone but the players on this PC, in the lobby or still joining it. A friend always has at least the host there.
        public static bool OthersHere
        {
            get
            {
                if (!NetworkServer.active) return NetworkClient.active;
                if (NetworkUser.readOnlyInstancesList.Count > NetworkUser.readOnlyLocalPlayersList.Count) return true;
                var network = RoR2.Networking.NetworkManagerSystem.singleton;
                return !NetworkServer.dontListen && network && network.GetConnectingClientCount() > 0;
            }
        }

        // The game's own calls, as they were.
        static void Leave()
        {
            if (!back) return;
            int count = back.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++) back.onClick.SetPersistentListenerState(i, UnityEventCallState.RuntimeOnly);
            leaving = true;
            try { back.onClick.Invoke(); }
            finally
            {
                leaving = false;
                if (back) for (int i = 0; i < count; i++) back.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            }
        }

        // Straight after the lobby's own update, which shows or hides the box every frame. Hidden here, with the tutorial turned off
        // so it can't start unseen. With the setting off the game shows it as it always does.
        public static void AfterLobbyUpdate(CharacterSelectController controller)
        {
            if (!Plugin.HideTutorialBox.Value || TutorialField == null) return;
            var box = TutorialField.GetValue(controller) as GameObject;
            if (!box || !box.activeSelf) return;
            var carousel = box.GetComponent<CarouselController>();
            if (carousel && Traverse.Create(carousel).Method("IsSettingEnabled").GetValue<bool>())
                Traverse.Create(carousel).Method("SetSettingState", false).GetValue();
            box.SetActive(false);
        }

        // Picks the difficulty that was picked last, then notes each change the host makes, for the next lobby. It goes by the host's
        // own vote, because the lobby's difficulty is what most players voted for.
        static void KeepDifficulty()
        {
            var pgc = PreGameController.instance;
            var rule = RuleCatalog.FindRuleDef("Difficulty");
            if (rule == null) return;
            var user = LocalUserManager.GetFirstLocalUser();
            var votes = user != null && user.currentNetworkUser ? PreGameRuleVoteController.FindForUser(user.currentNetworkUser) : null;
            if (!votes) return;
            if (keptFor != pgc)
            {
                if (keepAt == 0f) keepAt = Time.unscaledTime + DifficultyDelay;
                if (Time.unscaledTime < keepAt) return;
                keepAt = 0f;
                keptFor = pgc;
                written = Kept;
                string kept = Plugin.KeepDifficulty.Value ? written : null;
                var choice = kept == null ? null : RuleCatalog.FindChoiceDef(kept);
                if (choice != null && choice.ruleDef == rule)
                {
                    votes.SetVote(rule.globalIndex, choice.localIndex);
                    Plugin.Log.LogInfo("Lobby: picked " + kept + " again");
                }
                return;
            }
            if (!Plugin.KeepDifficulty.Value) return;
            // Also when the setting is first turned on, so a difficulty already picked is kept. With no vote, the last pick stays.
            foreach (var picked in rule.choices)
            {
                if (!votes.IsChoiceVoted(picked)) continue;
                if (picked.globalName == written) return;
                Kept = picked.globalName;
                written = picked.globalName;
                return;
            }
        }

        // In its own small file rather than the settings, where it would show as a setting to type into.
        static string KeptFile { get { return System.IO.Path.Combine(Store.Root, "Difficulty.txt"); } }

        static string Kept
        {
            get
            {
                try { return File.Exists(KeptFile) ? File.ReadAllText(KeptFile).Trim() : null; }
                catch (Exception e) { Plugin.Log.LogWarning("Could not read the kept difficulty: " + e.Message); return null; }
            }
            set
            {
                try { File.WriteAllText(KeptFile, value); }
                catch (Exception e) { Plugin.Log.LogWarning("Could not keep the difficulty: " + e.Message); }
            }
        }
    }
}
