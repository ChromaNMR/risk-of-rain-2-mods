// RainCheck's screen, in three tabs. Runs: the saved runs on the left panel, and what is in the chosen one on the right, so a
// save can be told apart without loading it. Archive: the same for runs put away. Settings, which SettingsTab draws.
// In the lobby it opens from the strip under Ready, or from Load and RainCheck in the pause menu, and sits over the lobby's own
// two panels, turned the same few degrees towards the middle so it shares the lobby's lens. The chat, the strip and the game's
// Back stay in sight and working under it. During a run only Settings is there, drawn flat over the pause screen.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace RainCheck
{
    static class SavesScreen
    {
        public enum Tab { Runs, Archive, Settings }

        const float ScreenHeight = 1125f;   // the height everything here is measured for, during a run
        // Each panel, and the gap between them in the middle of the screen. Together they span the lobby's two panels.
        const float PanelWidth = 896f, Seam = 8f, Margin = 32f, Inside = PanelWidth - 2f * Margin;
        const float PanelCut = 26f;         // how far the cut reaches at the bottom corner where the panels meet, above Ready
        const float Top = 92f;              // where both panels start, under the tabs
        const float ListWidth = 830f, RunHeight = 98f, SaveHeight = 54f, RowGap = 8f;
        // A run's survivors, from the right edge of its row. The stage picture fills the row behind them.
        const float IconSize = 76f, IconStep = 82f, TextAt = 18f;
        const float ArtStrength = 0.95f, ArtCurve = 1.6f;   // higher curve: fainter under the words, for the brightest stages
        // Where the teal of the selected row has faded out, and over what distance.
        const float RunClearBy = 400f, RunFade = 300f, SaveClearBy = 600f, SaveFade = 410f;
        const float DetailsWidth = Inside;
        const float PictureHeight = 230f, ActionsTop = PictureHeight + 14f, ActionHeight = 46f, PlayersTop = ActionsTop + ActionHeight + 18f, SavesTop = PlayersTop + 178f;
        const float FootHeight = 50f, FootBelow = 24f, LoadWidth = 130f;
        const float RunHostHeight = 1000f;  // during a run, where there is no lobby to fit. Room for End After Stage above Back
        // The game's own lobbies hold four. Mods allow more: a run in the list then shows three and counts the rest, and the
        // details show them smaller.
        const int MostInList = 4, MostLarge = 4, MostSmall = 8;
        const float DoubleClickSeconds = 0.4f;
        const float ReadyDim = 0.35f;       // how much of Ready shows while the screen is open
        const float AboveReady = 14f;       // how far below Ready's top the panels' outer edge may reach

        class SavedRun
        {
            public string Id;
            public List<SaveFile> Saves;    // newest first
            public RunStatus Status;
            public SaveFile Newest { get { return Saves[0]; } }
            public bool Picked { get { return Saves.Any(IsPicked); } }
        }

        static GameObject root;
        static bool inLobby;                    // over the lobby, rather than the pause screen of a run
        static readonly List<GameObject> hidden = new List<GameObject>();      // the pause menu's own buttons
        static GameObject readyDimmed, tutorialHidden;      // the lobby's parts that wait while the screen is open
        static RectTransform gameLeft, gameRight;          // the lobby's own panels, which slide off the sides
        static RectTransform left, right, details;
        static float panelHeight, listHeight, footTop;
        static int closedOn = -1;               // the frame it was closed by Escape or a controller's B
        static Tab tab;
        static LazyRows runList;
        static List<SavedRun> runs;             // the tab's, last played first
        static Ui.Row[] runRows, saveRows;      // null until the list has made them
        static readonly List<MPButton> tabs = new List<MPButton>(), actions = new List<MPButton>(), foot = new List<MPButton>();
        static MPButton backButton, undoButton; // Back only during a run, where the screen sits in the pause menu
        static string chosenRun, chosenSave;    // a run id and a file
        static string nextRun;                  // the run the next one would load, by its id
        static string message;                  // what just happened, shown once in place of the hint
        static bool problem;
        static float lastClick;
        static MPButton armed;                  // the button waiting for its second press
        static string armedLabel;
        static bool armedDanger;
        static List<SaveFile> lastArchived;     // what Undo Archive brings back

        public static bool InLobby { get { return root && inLobby; } }

        // True for the rest of the frame in which Escape or B closed the screen, so that same press doesn't also open the pause
        // menu or leave the lobby.
        public static bool JustClosed { get { return closedOn == Time.frameCount; } }

        // Escape or a controller's B: closes the screen in the lobby. The next press does what it always does.
        public static bool CloseOnCancel()
        {
            if (JustClosed) return true;
            if (!InLobby) return false;
            Close(true);
            closedOn = Time.frameCount;
            return true;
        }

        // Over the lobby, next to the strip that opened it.
        public static void OpenInLobby(Tab first)
        {
            var ready = LobbyStatus.Ready;
            if (!ready) { Plugin.Log.LogWarning("Lobby: no Ready button found, so there are no saves to show"); return; }
            Close();
            inLobby = true;
            tab = first;
            Ui.Copy(ready.gameObject);
            var safe = SafeArea(ready.transform);
            root = MakeRoot(safe);

            // The lobby's own panels say where its frame is and how far it turns each side towards the middle.
            gameLeft = Find(safe, "LeftHandPanel");
            gameRight = Find(safe, "RightHandPanel");
            // From the left panel's outer edge to the right one's, so ours cover theirs.
            float outerLeft = gameLeft ? gameLeft.localPosition.x + gameLeft.rect.xMin * gameLeft.localScale.x : -safe.rect.width / 2f;
            float outerRight = gameRight ? gameRight.localPosition.x + gameRight.rect.xMax * gameRight.localScale.x : safe.rect.width / 2f;
            float scale = (outerRight - outerLeft) / (2f * PanelWidth + Seam);
            float top = gameLeft ? gameLeft.localPosition.y + gameLeft.rect.yMax * gameLeft.localScale.y : safe.rect.height * 0.45f;
            // Down to where the lobby's own left panel ends, just above the chat box, and never onto Ready. The panels turn away
            // towards the middle, where Ready is, so their edge is higher there than at the outside, where this is measured.
            var corners = new Vector3[4];
            ((RectTransform)ready.transform).GetWorldCorners(corners);
            float readyTop = safe.InverseTransformPoint(corners[1]).y, bottom = readyTop - AboveReady;
            if (gameLeft) bottom = Mathf.Max(bottom, gameLeft.localPosition.y + gameLeft.rect.yMin * gameLeft.localScale.y);
            panelHeight = Mathf.Clamp((top - bottom) / scale, 700f, 1000f);
            Plugin.Log.LogInfo("Saves screen: lobby frame " + outerLeft + " to " + outerRight + ", top " + top + ", Ready's top " + readyTop + ", bottom " + bottom + ", scale " + scale + ", panels " + panelHeight + " high");
            left = MakePanel(safe, "Left", new Vector2(outerLeft, top), 0f, gameLeft ? gameLeft.localRotation : Quaternion.identity, scale);
            right = MakePanel(safe, "Right", new Vector2(outerRight, top), 1f, gameRight ? gameRight.localRotation : Quaternion.identity, scale);

            // Ready stays in sight under the panels, dimmed: it can't start the run while a save is being picked. The tutorial box
            // is above it, where the panels go.
            readyDimmed = ready.gameObject;
            tutorialHidden = Lobby.TutorialBox;
            Dim.Set(readyDimmed, ReadyDim);
            Dim.Set(tutorialHidden, 0f);
            Begin();
        }

        // During a run: over the pause screen, in place of its buttons, flat in the middle.
        public static void OpenInPause(GameObject button, Tab first)
        {
            Close();
            inLobby = false;
            gameLeft = gameRight = null;
            tab = first;
            foreach (Transform child in button.transform.parent)
                if (child.gameObject.activeSelf) { hidden.Add(child.gameObject); child.gameObject.SetActive(false); }
            Ui.Copy(button);
            var canvas = (RectTransform)button.GetComponentInParent<Canvas>().transform;
            root = MakeRoot(canvas);
            panelHeight = RunHostHeight;
            float scale = Mathf.Min(canvas.rect.width / (2f * PanelWidth + Seam + 100f), canvas.rect.height / ScreenHeight);
            float top = panelHeight / 2f * scale, reach = (Seam / 2f + PanelWidth) * scale;
            left = MakePanel(canvas, "Left", new Vector2(-reach, top), 0f, Quaternion.identity, scale);
            right = MakePanel(canvas, "Right", new Vector2(reach, top), 1f, Quaternion.identity, scale);
            Begin();
        }

        static void Begin()
        {
            footTop = panelHeight - FootBelow - FootHeight;
            listHeight = footTop - 16f - Top;
            // Opens on the save that is already picked, if there is one.
            message = null;
            lastArchived = null;
            chosenRun = Loader.Session == null ? null : RunOf(Loader.Session);
            chosenSave = Loader.Session == null ? null : Loader.Session.FilePath;
            Endings.ReadHistory();
            Draw(false);
            Cascade.Open(root, left, right, panelHeight, gameLeft, gameRight);
            // A controller is still on the strip that opened it, which isn't part of the screen. From the strip, up leads into
            // the screen rather than to the dimmed Ready button.
            var start = left.GetComponentsInChildren<MPButton>().FirstOrDefault(b => b.defaultFallbackButton) ?? tabs.FirstOrDefault();
            Select(start);
            var strip = LobbyStatus.Button;
            if (inLobby && strip) strip.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = start };
        }

        // Takes no clicks itself, so the chat, the strip and the game's Back stay usable around the panels.
        static GameObject MakeRoot(RectTransform parent)
        {
            var go = new GameObject("RainCheckSaves", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            return go;
        }

        // A panel hung from its outer top corner, like the lobby's own, so turning it leaves that edge in place.
        static RectTransform MakePanel(RectTransform space, string name, Vector2 corner, float side, Quaternion turn, float scale)
        {
            var panel = Ui.Part(root.transform, name, 0f, 0f, PanelWidth, panelHeight);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(side, 1f);
            panel.position = space.TransformPoint(new Vector3(corner.x, corner.y, 0f));
            panel.localRotation = turn;
            panel.localScale = Vector3.one * scale;
            return panel;
        }

        static RectTransform SafeArea(Transform from)
        {
            for (var t = from; t; t = t.parent) if (t.name == "SafeArea") return (RectTransform)t;
            return (RectTransform)from.GetComponentInParent<Canvas>().transform;
        }

        static RectTransform Find(Transform parent, string start)
        {
            foreach (Transform child in parent) if (child.name.StartsWith(start)) return (RectTransform)child;
            return null;
        }

        static void Select(MPButton button)
        {
            var events = MPEventSystemManager.primaryEventSystem;
            if (button && events && events.currentInputSource == MPEventSystem.InputSource.Gamepad) events.SetSelectedGameObject(button.gameObject);
        }

        // Puts the lobby or the pause menu back as it was. animate: the screen leaves the way it came, for a close the player
        // asked for.
        public static void Close(bool animate = false)
        {
            bool wasLobby = InLobby;
            if (root)
            {
                var closing = root;
                if (animate) Cascade.Close(closing);
                else
                {
                    closing.SetActive(false);      // Destroy only takes effect at the end of the frame
                    UnityEngine.Object.Destroy(closing);
                    Cascade.Restore();
                }
            }
            root = null;
            foreach (var g in hidden) if (g) g.SetActive(true);
            hidden.Clear();
            if (wasLobby)
            {
                Dim.Set(readyDimmed, 1f);
                Dim.Set(tutorialHidden, 1f);
            }
            readyDimmed = tutorialHidden = null;
            Menu.RefreshLoad();
            var strip = LobbyStatus.Button;
            if (wasLobby && strip)
            {
                strip.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                Select(strip);
            }
        }

        // Back, during a run: to the pause menu.
        static void Back() { Close(); }

        // After loading or New Run: in the lobby, where the strip under Ready shows what the next run will be.
        static void Leave()
        {
            bool wasLobby = InLobby;
            Close(wasLobby);
            if (!wasLobby) PauseManager.ClosePauseScreen(true);
        }

        static string RunOf(SaveFile f) { return f.RunId ?? f.Id; }

        static bool IsPicked(SaveFile f) { return Loader.Session != null && Loader.Session.FilePath == f.FilePath; }

        static bool Multi { get { return !RoR2Application.isInSinglePlayer; } }

        static void Say(string text, bool isProblem = false) { message = text; problem = isProblem; }

        // You first and then by name. A save holds them in the order they joined, which differs from session to session.
        static List<PlayerState> Players(SaveFile f)
        {
            string key = YourKey;
            return f.Players.OrderBy(p => p.Key == key ? 0 : 1).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        static string YourKey
        {
            get
            {
                var you = NetworkUser.readOnlyLocalPlayersList.FirstOrDefault();
                return you ? Keys.User(you.id) : null;
            }
        }

        // Whether to mark a player as you. Alone there is nobody to tell you from.
        static bool Marked(SaveFile f, PlayerState p) { return f.Players.Count > 1 && p.Key == YourKey; }

        static List<SavedRun> Read(Tab which)
        {
            try
            {
                var list = (which == Tab.Archive ? Store.ListArchived(Multi) : Store.List(Multi)).GroupBy(RunOf)
                    .Select(g => new SavedRun { Id = g.Key, Saves = g.ToList() }).ToList();
                if (which != tab) return list;      // only counted
                foreach (var run in list) run.Status = Endings.Of(run.Saves);
                Endings.Write();
                return list;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Listing saves failed: " + e);
                Say("Your saves could not be read. See the log.", true);
                return new List<SavedRun>();
            }
        }

        // keepPlace: the list stays scrolled where it is, for a change on the tab that is showing.
        static void Draw(bool keepPlace)
        {
            float? scrolled = keepPlace && runList ? runList.Scrolled : (float?)null;
            Ui.Clear(left);
            Ui.Clear(right);
            tabs.Clear();
            actions.Clear();
            foot.Clear();
            backButton = undoButton = null;
            armed = null;
            // When the chosen run has gone, the one that took its place is chosen instead of jumping to the top.
            int place = keepPlace ? Mathf.Max(0, runs.FindIndex(r => r.Id == chosenRun)) : 0;
            runRows = saveRows = new Ui.Row[0];
            runs = new List<SavedRun>();
            bool lobby = !Run.instance && !OtherSaveMod.Blocked;
            if (lobby && tab != Tab.Settings) runs = Read(tab);
            var next = lobby && tab == Tab.Runs ? Loader.Next() : null;
            nextRun = next == null ? null : RunOf(next);

            // The outline takes the clicks that miss everything else, so they don't reach the lobby under the panels.
            foreach (var panel in new[] { left, right }) Ui.Frame(panel, PanelWidth, panelHeight, PanelCut, panel == left).raycastTarget = true;
            Ui.Words(left, "RainCheck", Margin, 22f, 220f, 50f, 38f, Ui.White);
            float x = Margin + 214f;
            if (lobby) foreach (Tab t in Enum.GetValues(typeof(Tab))) x = DrawTab(t, x);
            if (OtherSaveMod.Blocked) Say("Saving is off: RainCheck can't work with this " + OtherSaveMod.BlockedBy + ". Update both.", true);
            string hint = message ?? Hint();
            if (hint != null)
                Ui.Shrink(Ui.Words(right, hint, Margin, 26f, Inside, 44f, 20f, message == null ? Ui.Grey : problem ? Ui.Problem : Ui.Accent, TextAlignmentOptions.Right));
            message = null;
            problem = false;

            if (tab == Tab.Settings) SettingsTab.Draw(Ui.Part(left, "Settings", Margin, Top, Inside, SettingsHeight), Ui.Part(right, "Settings", Margin, Top, Inside, SettingsHeight), Inside, SettingsHeight);
            else if (runs.Count == 0) DrawEmpty();
            else
            {
                if (runs.All(r => r.Id != chosenRun)) { chosenRun = runs[Mathf.Min(place, runs.Count - 1)].Id; chosenSave = null; }
                runRows = new Ui.Row[runs.Count];
                runList = Ui.List(left, "Runs", Margin, Top, ListWidth, listHeight, runs.Count, RunHeight, RowGap, DrawRun);
                runList.Show(scrolled, runs.FindIndex(r => r.Id == chosenRun));
                details = Ui.Part(right, "Details", Margin, Top, DetailsWidth, DetailsHeight);
                ShowRun();
            }
            DrawFoot();
            Link();
        }

        // Down to the foot of the panel where there are no buttons: in the lobby, under the settings, and under a run's saves until
        // there is an archive to undo.
        static float SettingsHeight { get { return inLobby ? panelHeight - FootBelow - Top : listHeight; } }
        static float DetailsHeight { get { return inLobby && lastArchived == null ? panelHeight - FootBelow - Top : listHeight; } }

        static float DrawTab(Tab which, float x)
        {
            string label = which.ToString();
            if (which != Tab.Settings)
            {
                int count = which == tab ? runs.Count : Read(which).Count;
                label += Names.Sep + count;
            }
            const float width = 178f;
            if (which == tab) Ui.Highlight(left, x, 24f, width, 46f);
            var button = Ui.Button(left, label, x, 24f, width, 46f, () =>
            {
                if (tab == which) return;
                tab = which;
                chosenRun = chosenSave = null;
                Draw(false);
            }, which == tab ? Ui.ChosenFill : Ui.ButtonFill);
            if (which == tab) button.GetComponent<Image>().color = Ui.White;
            tabs.Add(button);
            return x + width + 16f;     // room for the highlight
        }

        static string Hint()
        {
            if (tab == Tab.Settings) return "Change the keys in Mod Options or your mod manager.";
            if (runs.Count == 0) return null;
            return (Multi ? "Multiplayer" : "Solo") + Names.Sep + "Last played first. " +
                (tab == Tab.Runs ? "Double-click a run to load its newest save." : "Restore a run to load it.");
        }

        static void DrawEmpty()
        {
            string kind = Multi ? "multiplayer" : "solo";
            bool putAway = tab == Tab.Runs && Read(Tab.Archive).Count > 0;
            Ui.Words(left, putAway ? "No " + kind + " runs here.\nYour archived ones are on the Archive tab, and can be restored."
                    : tab == Tab.Archive ? "No archived " + kind + " runs.\nArchive puts a run here, off the Runs tab, with its saves kept."
                    : "No " + kind + " saves yet.\n" + (Plugin.Autosave.Value ? "A run is saved at the start of every stage, or with Save in the pause menu." : "Save a run with Save in the pause menu."),
                Margin, Top + listHeight / 2f - 60f, Inside, 120f, 24f, Ui.Grey, TextAlignmentOptions.Center).enableWordWrapping = true;
        }

        // New Run and the archive buttons under the runs; Undo Archive, and Back during a run, at the bottom right.
        static void DrawFoot()
        {
            float x = Margin;
            if (tab == Tab.Runs && !OtherSaveMod.Blocked)
            {
                AddFoot(left, "New Run", ref x, 170f, () =>
                {
                    Loader.StartFresh();
                    Leave();
                });

                // The picked run is about to be played again, so it is not cleared away with the finished ones.
                var finished = runs.Where(r => !r.Status.Open && !r.Picked).ToList();
                if (runs.Count > 0)
                {
                    var button = AddFoot(left, "Archive Finished" + (finished.Count > 0 ? Names.Sep + finished.Count : ""), ref x, 280f, null);
                    if (finished.Count == 0) Ui.Disable(button);
                    else Twice(button, "Archive " + Count(finished.Count, "Run") + "?", () => Archive(finished));
                    Twice(AddFoot(left, "Archive All", ref x, 230f, null), "Archive " + Count(runs.Count, "Run") + "?", () => Archive(runs));
                }
            }

            float end = PanelWidth - Margin;
            if (!inLobby)
            {
                end -= LoadWidth;
                float at = end;
                backButton = AddFoot(right, "Back", ref at, LoadWidth, Back);
                if (runs.Count == 0 && tab != Tab.Settings) backButton.defaultFallbackButton = true;
                end -= 14f;
            }
            if (lastArchived != null && tab != Tab.Settings)
            {
                float at = end - 200f;
                undoButton = AddFoot(right, "Undo Archive", ref at, 200f, UndoArchive);
            }
        }

        static MPButton AddFoot(Transform panel, string label, ref float x, float width, Action onClick)
        {
            var button = Ui.Button(panel, label, x, footTop, width, FootHeight, onClick ?? (() => { }));
            foot.Add(button);
            x += width + 14f;
            return button;
        }

        // Asks on the first press and acts on the second, so one stray click can't clear the list.
        // danger: turns red while it asks, for what can't be undone.
        static void Twice(MPButton button, string ask, Action act, bool danger = false)
        {
            button.onClick.AddListener(() =>
            {
                if (armed == button) { act(); return; }
                Disarm();
                armed = button;
                armedLabel = button.GetComponentInChildren<TMP_Text>().text;
                armedDanger = danger;
                Ui.Relabel(button, ask);
                if (danger) Ui.Warn(button, true);
            });
        }

        static void Disarm()
        {
            if (armed)
            {
                Ui.Relabel(armed, armedLabel);
                if (armedDanger) Ui.Warn(armed, false);
            }
            armed = null;
        }

        static string Count(int n, string what) { return n + " " + what + (n == 1 ? "" : "s"); }

        static void Archive(List<SavedRun> which)
        {
            var saves = which.SelectMany(r => r.Saves).ToList();
            // The picked save is held in memory, so it would still load after its file moved.
            bool picked = saves.Any(IsPicked);
            string one = which.Count == 1 ? Title(which[0].Newest) : null;
            lastArchived = Store.Archive(saves, Multi);
            if (picked) Loader.Cancel();
            if (lastArchived.Count < saves.Count) Say(Count(saves.Count - lastArchived.Count, "save") + " could not be archived. See the log.", true);
            else Say("Archived " + (one ?? Count(which.Count, "run")) + (picked ? ". It is no longer picked to load." : "."));
            if (lastArchived.Count == 0) lastArchived = null;
            Draw(true);
        }

        static void UndoArchive()
        {
            Restored(Store.Unarchive(lastArchived, Multi), lastArchived.Count);
        }

        // Back among the runs, with it chosen.
        static void Restored(List<SaveFile> moved, int asked)
        {
            lastArchived = null;
            if (moved.Count < asked) Say(Count(asked - moved.Count, "save") + " could not be restored. See the log.", true);
            else Say("Restored " + Count(moved.Select(RunOf).Distinct().Count(), "run") + ".");
            if (moved.Count > 0)
            {
                tab = Tab.Runs;
                chosenRun = RunOf(moved[0]);
                chosenSave = null;
            }
            Draw(false);
        }

        static void Delete(SavedRun run)
        {
            bool picked = run.Picked;
            int deleted = Store.Delete(run.Saves);
            if (picked) Loader.Cancel();
            lastArchived = null;        // some of it may be gone
            if (deleted < run.Saves.Count) Say(Count(run.Saves.Count - deleted, "save") + " could not be deleted. See the log.", true);
            else Say("Deleted " + Title(run.Newest) + " and its " + Count(deleted, "save") + ".");
            Draw(true);
        }

        static void Abandon(SavedRun run, bool abandoned)
        {
            Endings.Abandon(run.Id, abandoned);
            if (abandoned && run.Picked) Loader.Cancel();
            Draw(true);
        }

        // Where a controller goes from each button. Left to itself the game picks the nearest one, which counts rows scrolled
        // out of sight and leaves no way down from a long list to the buttons under it.
        static void Link()
        {
            var bottom = foot.Where(b => b.interactable).ToList();
            MPButton into = bottom.FirstOrDefault(), lastRow = null;
            if (tab == Tab.Settings)
            {
                into = SettingsTab.Link(tabs.Count > 0 ? tabs[(int)tab] : null, backButton);
                lastRow = SettingsTab.Last;
            }
            else if (runs.Count > 0)
            {
                for (int i = 0; i < runRows.Length; i++) LinkRun(i);
                for (int i = 0; i < saveRows.Length; i++) LinkSave(i);
                var run = ChosenRow;
                into = run.Button;
                var save = saveRows.First(r => r != null);
                for (int i = 0; i < actions.Count; i++)
                    Ui.Link(actions[i], tabs[(int)tab], save.Button, i > 0 ? actions[i - 1] : run.Button, i < actions.Count - 1 ? actions[i + 1] : null);
            }
            for (int i = 0; i < tabs.Count; i++) Ui.Link(tabs[i], null, into, i > 0 ? tabs[i - 1] : null, i < tabs.Count - 1 ? tabs[i + 1] : null);
            for (int i = 0; i < bottom.Count; i++)
            {
                MPButton up = lastRow ?? (runs.Count == 0 ? (tabs.Count > 0 ? tabs[(int)tab] : null) : bottom[i] == backButton || bottom[i] == undoButton ? LastSave : ChosenRow.Button);
                Ui.Link(bottom[i], up, null, i > 0 ? bottom[i - 1] : null, i < bottom.Count - 1 ? bottom[i + 1] : null);
            }
        }

        static Ui.Row ChosenRow { get { return runRows.First(r => r != null && r.Id == chosenRun); } }

        static MPButton LastSave { get { var row = saveRows.Last(r => r != null); return row.Load ? row.Load : row.Button; } }

        static void LinkRun(int i)
        {
            if (i < 0 || i >= runRows.Length || runRows[i] == null) return;
            var save = saveRows.FirstOrDefault(r => r != null && r.Id == chosenSave);
            var first = foot.FirstOrDefault(b => b.interactable);
            Ui.Link(runRows[i].Button, i > 0 ? Button(runRows[i - 1]) : tabs[(int)tab], i < runRows.Length - 1 ? Button(runRows[i + 1]) : first, null, Button(save));
        }

        static void LinkSave(int i)
        {
            if (i < 0 || i >= saveRows.Length || saveRows[i] == null) return;
            var row = saveRows[i];
            var before = i > 0 ? saveRows[i - 1] : null;
            var after = i < saveRows.Length - 1 ? saveRows[i + 1] : null;
            var run = runRows.FirstOrDefault(r => r != null && r.Id == chosenRun);
            bool last = i == saveRows.Length - 1;
            Ui.Link(row.Button, i > 0 ? Button(before) : actions.FirstOrDefault(), last ? undoButton ?? backButton : Button(after), Button(run), row.Load);
            if (row.Load) Ui.Link(row.Load, i > 0 ? (before == null ? null : before.Load) : actions.LastOrDefault(), last ? undoButton ?? backButton : after == null ? null : after.Load, row.Button, null);
        }

        static MPButton Button(Ui.Row row) { return row == null ? null : row.Button; }

        // A run in the list: how far it got, where it stands and when it was last played, with its survivors on the right, unframed, and
        // the stage's picture behind it all.
        static void DrawRun(int index)
        {
            var run = runs[index];
            var newest = run.Newest;
            var row = Ui.MakeRow(runList.transform.GetChild(0), run.Id, 0f, index * (RunHeight + RowGap), ListWidth, RunHeight, () => ClickRun(run), RunClearBy, RunFade);
            row.Button.defaultFallbackButton = run.Id == chosenRun;      // where a controller starts
            row.Show(run.Id == chosenRun);
            runRows[index] = row;
            var area = row.Area;

            // Fades in from the left, so the words sit on the row's own dark colour.
            var picture = Picture(area, newest, 2f, 2f, ListWidth - 4f, RunHeight - 4f);
            picture.color = new Color(1f, 1f, 1f, ArtStrength);
            picture.gameObject.AddComponent<Feather>().Columns = 24;
            picture.gameObject.AddComponent<Fade>().Curve = ArtCurve;

            // Right-aligned, so the words start in the same place whatever the player count.
            int shown = newest.Players.Count > MostInList ? MostInList - 1 : newest.Players.Count;
            // Standing on the row's bottom edge, which hides where the portraits cut the bodies off.
            float top = RunHeight - 2f - IconSize, x = ListWidth - 11f - (shown < newest.Players.Count ? shown + 1 : shown) * IconStep;
            float iconsAt = x;
            foreach (var p in Players(newest).Take(shown))
            {
                Face(area, p.Body, x, top, IconSize);
                if (Marked(newest, p)) Ui.Diamond(area, x + IconSize / 2f, RunHeight - 14f);     // inside the row, which the list cuts off at
                x += IconStep;
            }
            if (shown < newest.Players.Count)
                Ui.Words(area, "+" + (newest.Players.Count - shown), x, top, IconSize, IconSize, 28f, Ui.White, TextAlignmentOptions.Center);
            x = TextAt;
            float width = iconsAt - x - 12f;
            Ui.Words(area, Title(newest), x, 6f, width, 32f, 25f, Ui.White);
            DrawStatus(area, run.Status, x, 36f, width, 28f, 20f);
            Ui.Words(area, Ui.Tint(Names.Ago(newest.SavedAt), Ui.Accent) + Names.Sep + Names.Clock(newest.Run.Stopwatch) + Names.Sep + Count(run.Saves.Count, "Save") +
                (run.Id == nextRun ? Names.Sep + Ui.Tint("Loads Next", Ui.Accent) : ""), x, 65f, width, 26f, 18f, Ui.Grey);

            for (int i = index - 1; i <= index + 1; i++) LinkRun(i);
        }

        static string Title(SaveFile f) { return Names.Stage(f) + Names.Sep + Names.Place(f); }

        static void ClickRun(SavedRun run)
        {
            Disarm();
            bool again = run.Id == chosenRun && (OnController() || Time.unscaledTime - lastClick < DoubleClickSeconds);
            lastClick = Time.unscaledTime;
            if (again && tab == Tab.Runs) { Load(run.Newest); return; }
            if (run.Id == chosenRun) return;
            chosenRun = run.Id;
            chosenSave = null;
            foreach (var row in runRows)
            {
                if (row == null) continue;
                row.Show(row.Id == chosenRun);
                row.Button.defaultFallbackButton = row.Id == chosenRun;
            }
            ShowRun();
            Link();
        }

        static bool OnController()
        {
            var events = root.GetComponentInChildren<MPEventSystemLocator>().eventSystem;
            return events && events.currentInputSource == MPEventSystem.InputSource.Gamepad;
        }

        // The right side: the chosen save above, what can be done with the run, and every save in it below.
        static void ShowRun()
        {
            Ui.Clear(details);
            var run = runs.First(r => r.Id == chosenRun);
            if (run.Saves.All(f => f.FilePath != chosenSave)) chosenSave = run.Newest.FilePath;

            Ui.Part(details, "Save", 0f, 0f, DetailsWidth, SavesTop);
            Ui.Box(details, "Line", 0f, SavesTop, DetailsWidth, 2f, Ui.RowEdge);
            Ui.Words(details, "Saves In This Run", 0f, SavesTop + 10f, 400f, 36f, 24f, Ui.White);

            // What can be done with the run. Always the same places, so Delete is never where another one was.
            // An Edit button goes first here once there is a save editor.
            actions.Clear();
            if (tab == Tab.Archive) AddAction(0, "Restore", () => Restored(Store.Unarchive(run.Saves, Multi), run.Saves.Count));
            else AddAction(0, "Archive", () => Archive(new List<SavedRun> { run }));
            if (run.Status.Abandoned) AddAction(1, "Mark In Progress", () => Abandon(run, false));
            // A run the game ended already says how. Loading one of its saves is what takes it back up.
            else AddAction(1, "Mark Abandoned", run.Status.Open ? () => Abandon(run, true) : (Action)null);
            Twice(AddAction(2, "Delete", () => { }), "Delete For Good?", () => Delete(run), true);

            float top = SavesTop + 54f;
            saveRows = new Ui.Row[run.Saves.Count];
            LazyRows list = null;
            list = Ui.List(details, "Saves", 0f, top, DetailsWidth, DetailsHeight - top, run.Saves.Count, SaveHeight, RowGap, i => DrawSave(list.transform.GetChild(0), run, i));
            list.Show(null, run.Saves.FindIndex(f => f.FilePath == chosenSave));
            ShowSave(run);
        }

        // onClick: null for one that can't be used on this run, which is dimmed.
        static MPButton AddAction(int place, string label, Action onClick)
        {
            const float gap = 10f, width = (DetailsWidth - 2f * gap) / 3f;
            var button = Ui.Button(details, label, place * (width + gap), ActionsTop, width, ActionHeight, onClick ?? (() => { }));
            if (onClick == null) Ui.Disable(button); else actions.Add(button);
            return button;
        }

        // Load sits beside the row and not inside it: the row only shows what is in the save.
        static void DrawSave(Transform parent, SavedRun run, int index)
        {
            var f = run.Saves[index];
            float y = index * (SaveHeight + RowGap), width = tab == Tab.Archive ? DetailsWidth : DetailsWidth - LoadWidth - 8f;
            var row = Ui.MakeRow(parent, f.FilePath, 0f, y, width, SaveHeight, () =>
            {
                Disarm();
                chosenSave = f.FilePath;
                ShowSave(run);
                Link();
            }, SaveClearBy, SaveFade);
            saveRows[index] = row;
            row.Show(f.FilePath == chosenSave);
            var area = row.Area;
            Ui.Shrink(Ui.Words(area, Title(f), 16f, 0f, 290f, SaveHeight, 22f, Ui.White));
            Ui.Words(area, Names.Clock(f.Run.Stopwatch), 312f, 0f, 86f, SaveHeight, 20f, Ui.Grey);
            Ui.Words(area, Names.Kind(f), 400f, 0f, 120f, SaveHeight, 20f, Ui.Grey);
            Ui.Shrink(Ui.Words(area, Names.Played(f.SavedAt), 520f, 0f, width - 536f, SaveHeight, 20f, Ui.Grey, TextAlignmentOptions.Right));

            if (tab == Tab.Runs)
            {
                bool picked = IsPicked(f);
                row.Load = Ui.Button(parent, picked ? "Clear" : "Load", width + 8f, y, LoadWidth, SaveHeight, () =>
                {
                    if (!picked) { Load(f); return; }
                    Loader.Cancel();
                    Say("Cleared. " + char.ToUpperInvariant(Loader.NextRunText()[0]) + Loader.NextRunText().Substring(1) + ".");
                    Draw(true);
                }, picked ? Ui.ChosenFill : Ui.ButtonFill);
            }
            for (int i = index - 1; i <= index + 1; i++) LinkSave(i);
        }

        static void ShowSave(SavedRun run)
        {
            foreach (var row in saveRows) if (row != null) row.Show(row.Id == chosenSave);
            var f = run.Saves.First(s => s.FilePath == chosenSave);
            var area = details.Find("Save");
            Ui.Clear(area);
            var page = area;
            area = Ui.Part(page, "Picture", 0f, 0f, DetailsWidth, PictureHeight);

            Ui.Box(area, "Edge", 0f, 0f, DetailsWidth, PictureHeight, Ui.RowEdge);
            Ui.Box(area, "Back", 2f, 2f, DetailsWidth - 4f, PictureHeight - 4f, Ui.RowFill);
            Picture(area, f, 2f, 2f, DetailsWidth - 4f, PictureHeight - 4f).gameObject.AddComponent<Feather>();
            var shade = Ui.Box(area, "Shade", 2f, 60f, DetailsWidth - 4f, PictureHeight - 62f, new Color(0f, 0f, 0f, 0.95f));
            shade.gameObject.AddComponent<Fade>().Towards = Fade.Side.Top;       // so the words read on a bright picture
            Ui.Words(area, Title(f), 22f, 128f, DetailsWidth - 44f, 52f, 40f, Ui.White);

            float x = 22f;
            var difficulty = Difficulty(f);
            if (difficulty != null && difficulty.GetIconSprite())
            {
                Ui.Icon(area, difficulty.GetIconSprite(), x, 183f, 32f);
                x += 40f;
            }
            ulong team = 0, most = 1;
            foreach (var p in f.Players) { team += p.Damage; if (p.Damage > most) most = p.Damage; }
            Ui.Words(area, (difficulty != null ? Language.GetString(difficulty.nameToken) + Names.Sep : "") +
                (f.Run.LoopClearCount > 0 ? "Loop " + f.Run.LoopClearCount : "First Loop") + Names.Sep + Names.Clock(f.Run.Stopwatch) +
                (f.Players.Count > 1 ? Names.Sep + Names.Number(team) + " Team Damage" : "") +
                (f.Players.Count > MostSmall ? Names.Sep + "+" + (f.Players.Count - MostSmall) + " More Players" : ""),
                x, 182f, DetailsWidth - x - 22f, 34f, 23f, Ui.White);

            var tag = Ui.Box(area, "Status", 14f, 14f, 0f, 44f, new Color(0.03f, 0.035f, 0.05f, 0.85f)).rectTransform;
            tag.sizeDelta = new Vector2(DrawStatus(tag, run.Status, 8f, 4f, 560f, 36f, 25f) + 22f, 44f);

            area = Ui.Part(page, "Players", 0f, PlayersTop, DetailsWidth, SavesTop - PlayersTop);
            var players = Players(f);
            if (players.Count > MostLarge)
            {
                const float small = DetailsWidth / 4f;
                for (int i = 0; i < players.Count && i < MostSmall; i++) DrawSmallPlayer(area, players[i], Marked(f, players[i]), i % 4 * small, i / 4 * 86f, small - 12f);
                return;
            }
            // Four across even for one, so a player looks the same size from run to run.
            float column = DetailsWidth / MostLarge, size = 80f;
            for (int i = 0; i < players.Count; i++) DrawPlayer(area, players[i], Marked(f, players[i]), i * column, column - 18f, size, most);
        }

        static void DrawSmallPlayer(Transform parent, PlayerState p, bool you, float x, float y, float width)
        {
            Portrait(parent, p.Body, you, x, y, 74f);
            float left = x + 84f, w = width - 84f;
            Ui.Shrink(Ui.Words(parent, Clean(p.Name), left, y - 3f, w, 28f, 21f, Ui.White));
            Ui.Shrink(Ui.Words(parent, Names.Survivor(p.Body), left, y + 23f, w, 26f, 18f, Ui.Grey));
            Ui.Shrink(Ui.Words(parent, Ui.Tint(Names.Number(p.Damage), Ui.Accent) + Names.Sep + Count(Items(p), "Item"), left, y + 49f, w, 26f, 18f, Ui.Grey));
        }

        static int Items(PlayerState p) { return p.Inventory.Items.Where(i => Counts(i.Name)).Sum(i => i.Permanent); }

        static void DrawPlayer(Transform parent, PlayerState p, bool you, float x, float width, float size, ulong most)
        {
            var area = Ui.Part(parent, "Player", x, 0f, width, 180f);
            Portrait(area, p.Body, you, 0f, 0f, size);
            float left = size + 14f, w = width - left;
            Ui.Shrink(Ui.Words(area, Clean(p.Name), left, -4f, w, 32f, 25f, Ui.White));
            Ui.Shrink(Ui.Words(area, Names.Survivor(p.Body), left, 26f, w, 28f, 20f, Ui.Grey));
            Ui.Shrink(Ui.Words(area, Count(Items(p), "Item"), left, 53f, w, 28f, 20f, Ui.Grey));
            Ui.Shrink(Ui.Words(area, p.Minions.Count + (p.Minions.Count == 1 ? " Ally" : " Allies"), left, 80f, w, 28f, 20f, Ui.Grey));

            Ui.Words(area, "Damage", 0f, 122f, width, 30f, 21f, Ui.Grey);
            Ui.Words(area, Names.Number(p.Damage), 0f, 122f, width, 30f, 21f, Ui.Accent, TextAlignmentOptions.Right);
            Ui.Box(area, "Bar", 0f, 156f, width, 8f, Ui.BarBack);
            Ui.Box(area, "Share", 0f, 156f, width * (float)((double)p.Damage / most), 8f, Ui.Accent);
        }

        // The ones a player can see in their inventory. The game also uses hidden items, such as the one for the difficulty.
        static bool Counts(string item)
        {
            var def = ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(item));
            return def && !def.hidden && def.tier != ItemTier.NoTier;
        }

        static DifficultyDef Difficulty(SaveFile f)
        {
            var choice = f.Run.Rules.Where(r => r.StartsWith("Difficulty.")).Select(r => RuleCatalog.FindChoiceDef(r)).FirstOrDefault(c => c != null);
            return choice == null ? null : DifficultyCatalog.GetDifficultyDef(choice.difficultyIndex);
        }

        // The icon and the words of where a run stands. Returns how wide it came out.
        static float DrawStatus(Transform parent, RunStatus status, float x, float y, float width, float height, float size)
        {
            float start = x;
            if (status.Icon)
            {
                Ui.Icon(parent, status.Icon, x, y, height);
                x += height + 8f;
            }
            var words = Ui.Words(parent, status.Text, x, y, width - (x - start), height, size, status.Colour);
            return x - start + Mathf.Min(words.preferredWidth, width - (x - start));
        }

        static void Load(SaveFile f)
        {
            try
            {
                Loader.Choose(f);
                Chat.Say("Selected " + Names.OneLine(f) + ". Start the run to continue it.");
                Leave();
            }
            catch (UserError e) { Say("Can't load that save. " + e.Message, true); Draw(true); }
        }

        // Players' names go into rich text, where a < would start a tag.
        static string Clean(string name) { return (name ?? "").Replace("<", "").Replace(">", ""); }

        // A survivor's icon in a frame. Empty for a survivor from a mod that is no longer installed. Yours has the yellow outline
        // and diamond the lobby puts on the survivor you picked.
        static void Portrait(Transform parent, string bodyName, bool you, float x, float y, float size)
        {
            const float reach = 5f, line = 2f;
            if (you)
            {
                var outline = Ui.Box(parent, "Outline", x - reach, y - reach, size + 2f * reach, size + 2f * reach, Ui.You).transform;
                Ui.Box(outline, "Gap", line, line, size + 2f * (reach - line), size + 2f * (reach - line), Ui.PageFill);
            }
            var frame = Ui.Box(parent, "Portrait", x, y, size, size, Ui.RowEdge).transform;
            Ui.Box(frame, "Back", 2f, 2f, size - 4f, size - 4f, Ui.ButtonFill);
            var texture = PortraitOf(bodyName);
            if (texture) Picture(frame, texture, 2f, 2f, size - 4f);
            if (you) Ui.Diamond(parent, x + size / 2f, y + size + reach - line / 2f);
        }

        // A survivor's icon straight on the stage picture, with no frame, so it sits in the row. A survivor from a mod that is no
        // longer installed shows as a question mark, so the row still counts everyone.
        static void Face(Transform parent, string bodyName, float x, float y, float size)
        {
            var texture = PortraitOf(bodyName);
            if (texture) Picture(parent, texture, x, y, size);
            else Ui.Words(parent, "?", x, y, size, size, size * 0.5f, Ui.Grey, TextAlignmentOptions.Center);
        }

        static Texture PortraitOf(string bodyName)
        {
            var prefab = BodyCatalog.FindBodyPrefab(bodyName);
            var body = prefab ? prefab.GetComponent<CharacterBody>() : null;
            return body ? body.portraitIcon : null;
        }

        static void Picture(Transform parent, Texture texture, float x, float y, float size)
        {
            var image = Ui.Part(parent, "Face", x, y, size, size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            image.gameObject.AddComponent<Feather>();
        }

        // The stage's picture, cut to fill the space. Hidden until it has loaded, since most are only addresses until asked for.
        static RawImage Picture(Transform parent, SaveFile f, float x, float y, float width, float height)
        {
            var image = Ui.Part(parent, "Stage", x, y, width, height).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            Action<Texture> show = t =>
            {
                if (!image || !t) return;
                float wide = width / height / ((float)t.width / t.height);
                image.uvRect = wide > 1f ? new Rect(0f, (1f - 1f / wide) / 2f, 1f, 1f / wide) : new Rect((1f - wide) / 2f, 0f, wide, 1f);
                image.texture = t;
                image.enabled = true;
            };
            var scene = SceneCatalog.GetSceneDefFromSceneName(f.Run.Scene);
            if (!scene) return image;
#pragma warning disable 618   // obsolete for the game itself, but still where other mods put their pictures
            var ready = scene.previewTexture;
#pragma warning restore 618
            var address = scene.previewTextureReference;
            if (ready) show(ready);
            else if (address != null && address.RuntimeKeyIsValid())
                Addressables.LoadAssetAsync<Texture>(address.RuntimeKey).Completed += h => show(h.Result);
            return image;
        }
    }
}
