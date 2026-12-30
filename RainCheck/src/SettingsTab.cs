// The Settings tab of RainCheck's screen: the switches that change how saving, ending and the lobby behave, each with what it does.
// The keys are not here, because Mod Options and the mod manager already have a way to press one.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using RoR2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RoR2.UI;

namespace RainCheck
{
    static class SettingsTab
    {
        const float HeadHeight = 44f, SwitchWidth = 96f;
        const float FullColumn = 814f;      // the left column in the lobby. The right one is longer and scrolls
        static float RowHeight, RowGap, GroupGap;

        class Setting
        {
            public MPButton Button;
            public Action Refresh;      // shows its value again
        }

        static readonly List<Setting> left = new List<Setting>(), right = new List<Setting>();
        static List<Setting> column;    // the one being filled
        static Transform area;
        static ScrollRect scroll;
        static float y, width;

        // One column in each of the screen's two panels.
        public static void Draw(Transform leftArea, Transform rightArea, float columnWidth, float height)
        {
            width = columnWidth;
            // A little closer together when the longest column wouldn't fit.
            bool tight = height < FullColumn;
            RowHeight = tight ? 88f : 96f;
            RowGap = tight ? 4f : 6f;
            GroupGap = tight ? 8f : 18f;
            left.Clear();
            right.Clear();

            Begin(left, leftArea, height);
            if (!OtherSaveMod.Blocked)
            {
                Head("Saving", null);
                Add("Autosave", "Saves the run at the start of every stage.\nOff: only Save and Checkpoint & End write saves.", Plugin.Autosave);
                Add("Keep Every Stage", "Keeps every stage's autosave, so you can go back to any of them.\nCosts up to 1 MB a stage late in a run. Off: each run keeps the newest.", Plugin.KeepEveryStage, () => Plugin.Autosave.Value);
                Add("Save Items At Stage Start", "A save holds what you had when the stage began.\nOff: it holds what you have now, so loading lets you loot the stage twice.", Plugin.ItemsAtStageStart);
                // Changing the setting itself replaces the one-run choice, New Run.
                Add("Auto Resume", "Starting a run carries on your last unfinished one.\nOff: every run starts fresh unless you pick a save.",
                    () => Plugin.AutoResume.Value, () => { Plugin.AutoResume.Value = !Plugin.AutoResume.Value; Loader.FreshOnce = false; });
                // Changes whether Auto Resume acts. Only shown when it does something.
                if (OtherSaveMod.Installed)
                    Add("Prefer RainCheck", "Keeps Auto Resume working beside " + OtherSaveMod.Name + ".\nOff: Auto Resume steps aside for it.",
                        () => Plugin.PreferRainCheck.Value, () => { Plugin.PreferRainCheck.Value = !Plugin.PreferRainCheck.Value; Loader.FreshOnce = false; }, () => Plugin.AutoResume.Value);

                y += GroupGap;
                Head("Checkpoint & End", "End " + Plugin.EndKey.Value + Names.Sep + "Safety " + Plugin.SafetyKey.Value);
                if (Run.instance)
                    Add("End After Stage", "Saves and ends this run at the next stage exit.\nFor this run only.", () => CheckpointEnd.AfterStage, () => CheckpointEnd.ToggleFromMenu());
                Add("Teammates Can Toggle", "Anyone can type raincheck or save in chat to turn End After Stage on or off.\nOff: only you can.", Plugin.TeammatesCanToggle);
                Func<bool> shared = () => Plugin.TeammatesCanToggle.Value;
                Add("Host Lock", "Once you change End After Stage, teammates can't until the next stage.\nOff: they can change it back.", Plugin.HostLock, shared);
                Add("Exit Lock", "Teammates can't change it once a teleporter or portal exit starts.\nOff: they can until the stage loads.", Plugin.ExitLock, shared);
            }
            else DrawMenu();
            End();

            Begin(right, rightArea, height);
            Head("Lobby", null);
            Add("Keep Difficulty", "The difficulty you pick, such as Monsoon, is picked again in every new lobby.\nOff: each lobby starts on the game's own choice.", Plugin.KeepDifficulty);
            Add("Hide Tutorial Box", "Hides the Enable Tutorial box above Ready, and keeps the tutorial off.\nOff: the box is there, as in the game.", Plugin.HideTutorialBox);
            Add("Confirm Leaving", "Back asks before it leaves a lobby with others in it. A host who leaves kicks everyone.\nOff: one press of Back leaves at once.", Plugin.ConfirmLeaving);
            Add("Skip To Lobby", "Multiplayer on the main menu opens a lobby straight away, set up as your last one.\nOff: it opens the multiplayer menu first.", Plugin.SkipToLobby, () => LobbyTools.SkipWorks);
            Add("Wait For Everyone", "The run starts only when every player has pressed Ready.\nOff: it starts when the countdown ends, as in the game.", ReadyWait.WaitForEveryone, () => LobbyTools.WaitWorks);
            Add("Hide Countdown Clock", "Hides your lobby's countdown while Wait For Everyone is on.\nOff: it shows, and stops at zero.", ReadyWait.HideClock, () => LobbyTools.WaitWorks && ReadyWait.WaitForEveryone.Value);
            // Not tied to Wait For Everyone, because it also shows in a friend's lobby that waits.
            Add("Show Waiting Line", "Names who isn't ready once the countdown has ended.\nOff: nothing is shown.", ReadyWait.ShowLine, () => LobbyTools.WaitWorks);
            Add("Show HAHAHA", "The Lobby title becomes an AFK panel that gets ruder as you wait. Press it to go back.\nOff: the waiting line names who isn't ready.", ReadyWait.ShowHahaha, () => LobbyTools.WaitWorks && ReadyWait.ShowLine.Value);
            if (!OtherSaveMod.Blocked)
            {
                y += GroupGap;
                DrawMenu();
            }
            End();
        }

        // Last on the right, or alone on the left when saving is off and nothing else there works.
        static void DrawMenu()
        {
            Head("Menu", null);
            Add("Pause On Escape", "Opening the pause menu pauses a multiplayer run for everyone.\nNeeds the lobby's Allow Multiplayer Pause.", Plugin.PauseOnEscape);
            Add("Mark All Seen", "Clears every NEW tag on your profile and keeps them clear.\nTags already cleared don't come back.", () => Plugin.MarkAllSeen.Value, Seen.Toggle);
        }

        static void Begin(List<Setting> into, Transform inside, float height)
        {
            column = into;
            scroll = Ui.Scroller(inside, "Column", 0f, 0f, width, height);
            area = scroll.content;
            y = 0f;
        }

        static void End() { Ui.Fit(scroll, y - RowGap, HeadHeight); }

        static void Head(string name, string keys)
        {
            Ui.Words(area, name, 0f, y, width, HeadHeight - 10f, 26f, Ui.White);
            if (keys != null) Ui.Words(area, keys, 0f, y, width, HeadHeight - 10f, 20f, Ui.Grey, TextAlignmentOptions.Right);
            y += HeadHeight;
        }

        static void Add(string name, string what, ConfigEntry<bool> entry, Func<bool> works = null)
        {
            Add(name, what, () => entry.Value, () => entry.Value = !entry.Value, works);
        }

        // works: false while another setting means this one does nothing, which dims it. It can still be changed.
        static void Add(string name, string what, Func<bool> get, Action flip, Func<bool> works = null)
        {
            var row = Ui.MakeRow(area, name, 0f, y, width, RowHeight, () => { flip(); Refresh(); });
            var inside = row.Area;
            var title = Ui.Words(inside, name, 18f, RowHeight / 2f - 37f, width - SwitchWidth - 56f, 32f, 24f, Ui.White);
            var text = Ui.Words(inside, what, 18f, RowHeight / 2f - 6f, width - SwitchWidth - 56f, 50f, 18f, Ui.Grey, TextAlignmentOptions.TopLeft);
            float at = width - SwitchWidth - 18f;
            var edge = Ui.Box(inside, "Switch", at, (RowHeight - 46f) / 2f, SwitchWidth, 46f, Ui.RowEdge);
            var fill = Ui.Box(edge.transform, "Fill", 2f, 2f, SwitchWidth - 4f, 42f, Ui.OffFill);
            var state = Ui.Words(edge.transform, "", 0f, 0f, SwitchWidth, 46f, 24f, Ui.White, TextAlignmentOptions.Center);
            Action refresh = () =>
            {
                bool on = get(), active = works == null || works();
                state.text = on ? "On" : "Off";
                state.color = !active ? Ui.Faint : on ? Ui.White : Ui.Grey;
                fill.color = on && active ? Ui.OnFill : Ui.OffFill;
                edge.color = on && active ? Ui.ChosenEdge : Ui.RowEdge;
                title.color = active ? Ui.White : Ui.Faint;
                text.color = active ? Ui.Grey : Ui.Faint;
            };
            refresh();
            column.Add(new Setting { Button = row.Button, Refresh = refresh });
            y += RowHeight + RowGap;
        }

        // All of them, since one can change whether another does anything.
        static void Refresh()
        {
            foreach (var s in left) s.Refresh();
            foreach (var s in right) s.Refresh();
        }

        // Where a controller goes: down each column, across to the row beside it, up to the tabs and down to Back, during a run.
        // Returns the one to come down to from the tabs.
        public static MPButton Link(MPButton above, MPButton below)
        {
            foreach (var side in new[] { left, right })
            {
                var other = side == left ? right : left;
                for (int i = 0; i < side.Count; i++)
                {
                    MPButton across = other.Count == 0 ? null : other[Mathf.Min(i, other.Count - 1)].Button;
                    Ui.Link(side[i].Button, i > 0 ? side[i - 1].Button : above, i < side.Count - 1 ? side[i + 1].Button : below,
                        side == left ? null : across, side == left ? across : null);
                }
            }
            left[0].Button.defaultFallbackButton = true;
            return left[0].Button;
        }

        public static MPButton Last { get { return (right.Count > 0 ? right[right.Count - 1] : left[left.Count - 1]).Button; } }
    }
}
