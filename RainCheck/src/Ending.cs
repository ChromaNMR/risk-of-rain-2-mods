// Checkpoint & End: save, check the save, then end the run with the game's end screen. The End key arms
// End After Stage, which waits for the next stage exit, then stops the new stage loading and saves at its start,
// so the next session begins there. With the safety off, the End key is End Now instead: a countdown, then the
// run ends on the current stage.
//
// Run.BeginGameOver both shows the end screen and records a result. Recording is what awards coins, adds
// wins, grants unlocks and writes run history, and every Fate Unknown ending counts as a win. Each player's
// game acts on that when it receives RpcClientGameOver, so a host-only mod can't undo it afterwards. This
// repeats only BeginGameOver's end screen half and never sends that message, so the Obliterate card shows
// for everyone, modded or not, and nothing is recorded.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using EntityStates.Interactables.MSObelisk;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;

namespace RainCheck
{
    static class CheckpointEnd
    {
        const float CountdownSeconds = 5f;
        const float LingerSeconds = 5f;
        const float GlowSeconds = 1.9f;     // the game's glow ends at 2 seconds
        const float RepeatPressSeconds = 0.75f;
        const float ChatCooldownSeconds = 5f;  // so two players typing a chat word together don't cancel each other out
        // Either one, alone in a message and in any case, so "save me" does nothing.
        static readonly string[] ChatWords = { "raincheck", "save" };

        enum Phase { Idle, Countdown, Vanish, Linger }

        class Fading
        {
            public GameObject Target;
            public GameObject Glow;
        }

        static readonly List<Fading> fading = new List<Fading>();

        static Phase phase;
        static Run run;
        static Stage stage;
        static float timer;
        static float elapsed;
        static bool warnedNoEffect;
        static bool loggedRunning;
        static float lastSafetyAt = -100f;
        static float lastEndAt = -100f;
        static bool safetyOff;
        static bool afterStage;
        static bool pivoting;
        static bool skippedExit;    // End After Stage replaced a teleporter or portal exit, so the vanish shows
        static bool quiet;          // no glow or obelisk effect, after an exit that played its own
        static string blockedScene;
        static int lastCountShown;
        static float lastToggleAt = -100f;
        static float lastRefusalAt = -100f;
        // Each lock lasts for the stage it was set on, so a new stage clears it without any reset.
        static Stage hostLockedStage;
        static string hostLockedBy;
        static Stage exitStartedStage;

        public static bool AfterStage { get { return afterStage; } }
        public static bool SafetyOff { get { return safetyOff; } }
        public static bool Ending { get { return phase != Phase.Idle; } }

        public static void OnRunEnd()
        {
            CameraEase.End();
            phase = Phase.Idle;
            lastToggleAt = -100f;
            lastRefusalAt = -100f;
            hostLockedStage = exitStartedStage = null;
            hostLockedBy = null;
            run = null;
            stage = null;
            safetyOff = false;
            afterStage = false;
            pivoting = false;
            skippedExit = false;
            quiet = false;
            blockedScene = null;
        }

        public static void Update()
        {
            if (!loggedRunning)
            {
                loggedRunning = true;
                Plugin.Log.LogInfo("Checkpoint & End: watching for Safety " + Plugin.SafetyKey.Value + " and End " + Plugin.EndKey.Value);
            }
            bool safety = Pressed(Plugin.SafetyKey.Value, "Safety", ref lastSafetyAt);
            bool end = Pressed(Plugin.EndKey.Value, "End", ref lastEndAt);
            if (!NetworkServer.active) return;
            if (phase != Phase.Idle && (!Run.instance || Run.instance != run)) { OnRunEnd(); return; }
            if ((safety || end) && Run.instance && (phase == Phase.Idle || phase == Phase.Countdown))
            {
                string blocked = WhyBlocked();
                if (blocked != null)
                {
                    Plugin.Log.LogInfo("Checkpoint & End: key ignored: " + blocked);
                    Chat.Say("Key ignored: " + blocked + ".");
                }
                else if (safety) ToggleSafety();
                // With the safety on, the End key can only arm End After Stage, which waits for a stage exit.
                else if (safetyOff || phase == Phase.Countdown) OnKey();
                else ToggleAfterStage(HostName(), false, true);
            }
            switch (phase)
            {
                case Phase.Countdown: UpdateCountdown(); break;
                case Phase.Vanish: UpdateVanish(); break;
                case Phase.Linger: UpdateLinger(); break;
            }
        }

        // Not KeyboardShortcut.IsDown: that refuses the press while any other key is held, such as a movement key.
        static bool Pressed(KeyboardShortcut shortcut, string name, ref float lastAt)
        {
            if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey)) return false;
            foreach (var modifier in shortcut.Modifiers)
                if (!Input.GetKey(modifier)) return false;
            Plugin.Log.LogInfo("Checkpoint & End: " + name + " pressed at " + DateTime.Now.ToString("HH:mm:ss.fff") + " (host " + NetworkServer.active +
                               ", run " + (bool)Run.instance + ", phase " + phase + ", after stage " + afterStage + ", time scale " + Time.timeScale + ")");
            // A double tap or a bouncing key must not undo what the first press just did.
            if (Time.unscaledTime - lastAt < RepeatPressSeconds)
            {
                Plugin.Log.LogInfo("Checkpoint & End: repeat press ignored.");
                return false;
            }
            lastAt = Time.unscaledTime;
            return true;
        }

        // Shown only to the host: the safety changes what the host's End key does, not what anyone else sees.
        static void ToggleSafety()
        {
            if (!safetyOff)
            {
                safetyOff = true;
                Chat.Say("Armed, safety off. " + Plugin.EndKey.Value + " ends the run now.");
                Sound.Play(Sound.SafetyOff);
                return;
            }
            safetyOff = false;
            if (phase == Phase.Countdown)
            {
                phase = Phase.Idle;
                Chat.SayToAll("End Now cancelled. Save kept.");
            }
            Chat.Say("Safety on.");
            Sound.Play(Sound.SafetyOn);
        }

        // From the pause menu's End After Stage row.
        public static void ToggleFromMenu()
        {
            if (!NetworkServer.active || !Run.instance || phase != Phase.Idle) return;
            ToggleAfterStage(HostName(), false, true);
        }

        public static bool IsChatWord(string text) { return ChatWords.Contains(text, StringComparer.OrdinalIgnoreCase); }

        // A player typed one of the chat words. Runs on the host for every player's message, the host's included.
        public static void OnChatWord(NetworkUser user)
        {
            if (!NetworkServer.active || !Run.instance || phase != Phase.Idle || !user) return;
            // The host's own input always goes through: no wait, no locks.
            if (user.isLocalPlayer) { ToggleAfterStage(user.userName, true, true); return; }
            if (!Plugin.TeammatesCanToggle.Value) return;
            // Silent: whoever typed first already got the answer in chat.
            if (Time.unscaledTime - lastToggleAt < ChatCooldownSeconds) return;
            var stage = Stage.instance;
            string locked = null;
            if (Plugin.ExitLock.Value && stage && exitStartedStage == stage) locked = "Locked: the stage exit has started.";
            else if (Plugin.HostLock.Value && stage && hostLockedStage == stage) locked = "Locked by " + hostLockedBy + " until the next stage.";
            if (locked != null)
            {
                // At most once per wait, so several players typing it don't flood chat.
                if (Time.unscaledTime - lastRefusalAt < ChatCooldownSeconds) return;
                lastRefusalAt = Time.unscaledTime;
                Chat.SayToAll(locked);
                return;
            }
            ToggleAfterStage(user.userName, true, false);
        }

        static string HostName()
        {
            var u = NetworkUser.readOnlyLocalPlayersList.FirstOrDefault();
            return u ? u.userName : "the host";
        }

        // fromChat: a refusal goes to everyone, since the player who typed it can't see host-only lines.
        // byHost: the host's change locks it against teammates for the rest of the stage, when Host Lock is on.
        static void ToggleAfterStage(string who, bool fromChat, bool byHost)
        {
            if (afterStage)
            {
                afterStage = false;
                if (byHost) LockForHost(who);
                lastToggleAt = Time.unscaledTime;
                Chat.SayToAll("Disabled by " + who);
                Sound.Play(Sound.Disabled);
                return;
            }
            // Ending into a save that can't be loaded would lose the run.
            string refused = OtherSaveMod.Blocked ? OtherSaveMod.Why
                : Run.instance.isGameOverServer ? "The run is over."
                : !Tracker.CanSave(Run.instance) ? "Only classic and Eclipse runs can be saved." : null;
            if (refused != null)
            {
                if (fromChat) Chat.SayToAll(refused); else Chat.Say(refused);
                return;
            }
            afterStage = true;
            if (byHost) LockForHost(who);
            lastToggleAt = Time.unscaledTime;
            Chat.SayToAll("Enabled by " + who);
            Sound.Play(Sound.Enabled);
        }

        // Only after a change that went through. Set on a refused one, it told teammates the host had locked it instead of why it
        // can't be turned on.
        static void LockForHost(string who)
        {
            hostLockedStage = Stage.instance;
            hostLockedBy = who;
        }

        // A teleporter or portal exit first turns gold into experience, then enters TeleportOut: a 4 second glow that
        // removes everyone, then a fade and Run.AdvanceStage. With End After Stage on, TeleportOut is skipped and the
        // stage advances at once, so the vanish below replaces the game's own. The exit is marked Finished so it
        // never tries TeleportOut again. The Colossus portal uses its own controller and still plays its exit.
        public static bool BeforeExitState(SceneExitController exit, SceneExitController.ExitState next)
        {
            // Any step past Idle means everyone is on their way out, which is what Exit Lock watches for.
            if (next != SceneExitController.ExitState.Idle && NetworkServer.active) exitStartedStage = Stage.instance;
            if (next != SceneExitController.ExitState.TeleportOut) return true;
            if (!afterStage || phase != Phase.Idle || !NetworkServer.active) return true;
            if (!Run.instance || Run.instance.isGameOverServer || !exit.destinationScene) return true;
            Game.ExitState.SetValue(exit, SceneExitController.ExitState.Finished);
            skippedExit = true;
            Plugin.Log.LogInfo("Checkpoint & End: skipping the teleport exit to " + exit.destinationScene.cachedName);
            Run.instance.AdvanceStage(exit.destinationScene);
            return false;
        }

        // Every normal stage exit ends in Run.AdvanceStage, which readies the next stage and then changes scene
        // as its last step. Only that step is blocked, so everything before it still happens. The Moon and Void
        // endings use AdvanceStage during their game over, so those pass through.
        public static void BeforeAdvanceStage(Run r)
        {
            pivoting = afterStage && phase == Phase.Idle && NetworkServer.active && !r.isGameOverServer;
            blockedScene = null;
        }

        public static bool BeforeChangeScene(string scene)
        {
            if (!pivoting) return true;
            blockedScene = scene;
            return false;
        }

        // Runs after the stage snapshot, so the save holds the start of the stage that was about to load.
        // If anything fails, the blocked load goes ahead and the run simply carries on.
        public static void AfterAdvanceStage(Run r)
        {
            bool skipped = skippedExit;
            skippedExit = false;
            if (!pivoting) return;
            pivoting = false;
            if (blockedScene == null) return;
            string scene = blockedScene;
            blockedScene = null;
            afterStage = false;
            try
            {
                var f = Tracker.Save();
                Store.Verify(f, scene);
                Plugin.Log.LogInfo("Checkpoint & End: save verified for " + scene + ": " + f.FilePath);
                run = r;
                // The exit's fade to black follows this time, so resetting it clears the fade for everyone.
                Stage.instance.Network_stageAdvanceTime = Run.FixedTimeStamp.positiveInfinity.t;
                // Only an exit this mod skipped gets the glow and obelisk effect. Any other, such as the Colossus
                // portal, has already played its own, so its characters are removed without a second one.
                BeginVanish(!skipped);
                Chat.SayToAll("Saved. Load it to start on the next stage.");
            }
            catch (UserError e) { MoveOn(scene, e.Message); }
            catch (Exception e)
            {
                Plugin.Log.LogError("Checkpoint & End: ending after the stage failed: " + e);
                MoveOn(scene, "Something failed. See the host's log.");
            }
        }

        static void MoveOn(string scene, string why)
        {
            Chat.SayToAll("Not ended, so the run carries on. " + why);
            NetworkManager.singleton.ServerChangeScene(scene);
        }

        // Not while paused, or while typing in the console or chat.
        static string WhyBlocked()
        {
            if (OtherSaveMod.Blocked) return "saving is off beside this version of " + OtherSaveMod.BlockedBy;
            if (PauseScreenController.instancesList.Count > 0) return "the game is paused";
            if (ConsoleWindow.instance) return "the console is open";
            var es = EventSystem.current;
            var selected = es ? es.currentSelectedGameObject : null;
            if (selected && selected.GetComponent<TMP_InputField>()) return "a text box is selected";
            return null;
        }

        static void OnKey()
        {
            if (phase == Phase.Countdown)
            {
                phase = Phase.Idle;
                Chat.SayToAll("End Now cancelled. Save kept.");
                return;
            }
            if (!Run.instance) return;
            try
            {
                var r = Run.instance;
                if (r.isGameOverServer) throw new UserError("The run is over.");
                if (!Stage.instance || !Stage.instance.stageAdvanceTime.isInfinity)
                    throw new UserError("The stage is ending, so the run was not ended. Try again on the next stage.");
                var f = Tracker.Save();
                Store.Verify(f, Stage.instance.sceneDef.cachedName);
                Plugin.Log.LogInfo("Checkpoint & End: save verified: " + f.FilePath);
                run = r;
                stage = Stage.instance;
                timer = CountdownSeconds;
                lastCountShown = (int)CountdownSeconds + 1;     // so the count starts at 5, not 4
                phase = Phase.Countdown;
                Chat.SayToAll("Saved. Ending the run.");
                Chat.Say(Plugin.EndKey.Value + " cancels.");
            }
            catch (UserError e) { Chat.Say(e.Message); }
            catch (Exception e)
            {
                Plugin.Log.LogError("Checkpoint & End: saving failed: " + e);
                Chat.Say("The save failed, so the run was not ended. See the log.");
            }
        }

        static void UpdateCountdown()
        {
            if (run.isGameOverServer) { phase = Phase.Idle; return; }
            if (Stage.instance != stage || !stage.stageAdvanceTime.isInfinity)
            {
                phase = Phase.Idle;
                Chat.SayToAll("End Now cancelled: the stage changed. Save kept.");
                return;
            }
            // Scaled time, so pausing holds the countdown.
            timer -= Time.deltaTime;
            if (timer <= 0f) { BeginVanish(false); return; }
            int left = Mathf.CeilToInt(timer);
            if (left != lastCountShown)
            {
                lastCountShown = left;
                Chat.SayToAll(left + "...");
            }
        }

        static void BeginVanish(bool withoutEffects)
        {
            quiet = withoutEffects;
            // Stops the stage's all-players-gone check turning this into a Defeat, and stops anyone leaving the stage.
            // Characters that are already gone, such as players dead and spectating, simply have nothing to remove.
            Game.RunSetIsGameOverServer.Invoke(run, new object[] { true });
            elapsed = 0f;
            fading.Clear();
            foreach (var member in PlayerTeam()) fading.Add(quiet ? new Fading { Target = member } : StartFade(member));
            if (quiet) elapsed = GlowSeconds;     // nothing to wait for
            phase = Phase.Vanish;
        }

        // Everyone glows together, then the obelisk's effect removes them all in the same frame, just before the
        // glow would end. Each player's camera follows their own character, and once that is gone it spectates
        // whoever is left. Removing everyone at once leaves nobody to spectate, so every camera holds still, the
        // same as after a teleporter exit. Players already dead and spectating lose their target at that moment
        // too. Removed, not killed, so no deaths are counted and revive items don't trigger.
        static void UpdateVanish()
        {
            elapsed += Time.deltaTime;
            if (elapsed < GlowSeconds) return;
            foreach (var f in fading) Remove(f);
            fading.Clear();
            // Late arrivals are swept from the next frame on, once this frame's removals have taken effect.
            timer = EndingGame.timeUntilEndGame > 0f ? Mathf.Min(EndingGame.timeUntilEndGame, LingerSeconds) : 2f;
            CameraEase.Begin(timer);
            phase = Phase.Linger;
        }

        // A character that turns up after the glow started, such as a player revived by Dio's Best Friend or a
        // drone finishing its spawn, is removed straight away so nobody has a body to stand in or spectate.
        static void RemoveLateArrivals()
        {
            foreach (var member in PlayerTeam()) Remove(new Fading { Target = member });
        }

        // A copy, because removing a character changes the game's own list.
        static List<GameObject> PlayerTeam()
        {
            var list = new List<GameObject>();
            foreach (var member in TeamComponent.GetTeamMembers(TeamIndex.Player))
                if (member) list.Add(member.gameObject);
            return list;
        }

        // The game's own networked teleport-out glow, so players without the mod see it too. Its destroyTarget
        // stays off because Remove does that. A failure only skips the glow.
        static Fading StartFade(GameObject target)
        {
            var f = new Fading { Target = target };
            var body = target.GetComponent<CharacterBody>();
            if (!body) return f;
            try
            {
                // Dying mid-glow would add a death to the saved-over stats and the end screen.
                if (body.healthComponent) body.healthComponent.godMode = true;
                var prefab = LegacyResourcesAPI.Load<GameObject>("Prefabs/NetworkedObjects/TeleportOutController");
                var go = UnityEngine.Object.Instantiate(prefab, target.transform.position, Quaternion.identity);
                var controller = go.GetComponent<TeleportOutController>();
                controller.Networktarget = target;
                Game.TeleportOutDestroyTarget.SetValue(controller, false);
                NetworkServer.Spawn(go);
                f.Glow = go;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Checkpoint & End: no teleport glow: " + e.Message); }
            return f;
        }

        static void Remove(Fading f)
        {
            if (f.Glow) NetworkServer.Destroy(f.Glow);
            if (!f.Target) return;
            var body = f.Target.GetComponent<CharacterBody>();
            if (body && !quiet) PlayVanishEffect(body);
            UnityEngine.Object.Destroy(f.Target);
        }

        // The effect is only for show, so a failure here must not stop the run ending.
        static void PlayVanishEffect(CharacterBody body)
        {
            try
            {
                var prefab = EndingGame.destroyEffectPrefab;
                GameObject effect = prefab != null ? (GameObject)prefab : null;
                if (!effect) throw new InvalidOperationException("the obelisk's effect is not loaded");
                EffectManager.SpawnEffect(effect, new EffectData { origin = body.corePosition, scale = body.radius }, true);
            }
            catch (Exception e)
            {
                if (warnedNoEffect) return;
                warnedNoEffect = true;
                Plugin.Log.LogWarning("Checkpoint & End: characters vanish without the effect: " + e.Message);
            }
        }

        static void UpdateLinger()
        {
            RemoveLateArrivals();
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            phase = Phase.Idle;
            try { ShowEndScreen(); }
            catch (Exception e)
            {
                Plugin.Log.LogError("Checkpoint & End: the end screen failed: " + e);
                Chat.SayToAll("The end screen failed, but the save is safe. Quit to the menu to continue.");
            }
        }

        // BeginGameOver without its coins, its server event or RpcClientGameOver. The game over object's own
        // state machine shows the report and runs the Continue vote; none of that needs the message.
        static void ShowEndScreen()
        {
            CameraEase.End();
            Game.StatManagerForceUpdate.Invoke(null, null);
            var go = UnityEngine.Object.Instantiate(run.gameOverPrefab);
            go.GetComponent<GameOverController>().SetRunReport(RunReport.Generate(run, RoR2Content.GameEndings.ObliterationEnding));
            NetworkServer.Spawn(go);
            run.isRunning = false;
            Plugin.Log.LogInfo("Checkpoint & End: end screen shown, no result recorded.");
        }
    }
}
