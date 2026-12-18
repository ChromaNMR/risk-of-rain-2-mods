// RainCheck's buttons in the pause menu, laid out like a classic RPG pause menu: Save during a run or Load in the
// lobby under Resume, and a RainCheck menu for its settings under the game's Settings. Only the host gets them.
// Every button is a copy of the game's own menu button, so the menu keeps its look.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace RainCheck
{
    static class Menu
    {
        public static void AddButtons(PauseScreenController psc)
        {
            var resume = HarmonyLib.Traverse.Create(psc).Field("resumeButton").GetValue<HGButton>();
            GameObject template = Template(psc);
            if (!template || !NetworkServer.active)
            {
                Plugin.Log.LogInfo("Pause menu: no RainCheck button (button to copy " + (bool)template + ", host " + NetworkServer.active + ")");
                return;
            }

            if (Run.instance ? !Tracker.CanSave(Run.instance) : !PreGameController.instance) return;

            // Three groups split by spacers: Resume and Save or Load; the game's Inventory, Logbook and Settings, then
            // RainCheck; then the two Quit buttons. Anything not found falls back to just above the template.
            var panel = template.transform.parent;
            Transform afterResume = resume && resume.transform.parent == panel ? resume.transform : null;
            Transform settings = FindByAction(panel, "OpenSettingsMenu");

            // No Save or Load beside a save mod RainCheck can't work with; the RainCheck menu says why.
            if (!OtherSaveMod.Blocked)
            {
                GameObject first;
                if (Run.instance)
                {
                    GameObject save = null;
                    save = MakeButton(template, "Save", () => OnSave(save));
                    first = save;
                }
                else first = new LoadMenu(template).Add();
                Place(first, afterResume, template);
                Place(MakeSpacer(template), first.transform, template);
            }

            var rc = MakeButton(template, "RainCheck", () => OpenSettings(template, null));
            Place(rc, settings, template);
            Place(MakeSpacer(template), rc.transform, template);
            Plugin.Log.LogInfo("Pause menu: RainCheck buttons added (after Resume " + (bool)afterResume + ", after Settings " + (bool)settings + ")");
        }

        // The button every RainCheck button copies. The multiplayer pause menu may lack the Exit button; Resume is the
        // fallback.
        static GameObject Template(PauseScreenController psc)
        {
            if (psc.exitGameButton) return psc.exitGameButton;
            var resume = HarmonyLib.Traverse.Create(psc).Field("resumeButton").GetValue<HGButton>();
            return resume ? resume.gameObject : null;
        }

        // The lobby strip's click: the pause screen, already on the RainCheck menu. Back leaves the pause screen
        // altogether, so it returns to the lobby the click came from.
        public static void OpenFromLobby()
        {
            // The game's call is a toggle, so with a menu already up it would close that one.
            if (PauseManager.PauseScreenIsOpen()) return;
            PauseManager.TogglePauseScreen();
            var psc = PauseScreenController.instancesList.LastOrDefault();
            var template = psc ? Template(psc) : null;
            if (!template)
            {
                Plugin.Log.LogWarning("Lobby: the pause screen did not open, so there is no RainCheck menu to show");
                return;
            }
            // Normally added in the screen's Start, which would leave the list off centre for its first frame.
            Recentre(psc);
            OpenSettings(template, () => PauseManager.ClosePauseScreen(true));
        }

        // The game's menu is pinned at its top and grows downward, so RainCheck's extra buttons pushed it below the
        // middle. This moves it so its visible buttons sit centred on the screen; it measures each time, so the
        // RainCheck and Load lists, which have a different number of buttons, are centred too. A one-off move when the
        // menu opened was put back by the game, so the check runs every frame, after the game's own layout.
        public static void Recentre(PauseScreenController psc)
        {
            GameObject button = Template(psc);
            if (button && button.transform.parent && !button.transform.parent.GetComponent<MenuCentrer>())
                button.transform.parent.gameObject.AddComponent<MenuCentrer>();
        }

        // Puts go straight after anchor, or just above fallback when there is no anchor.
        static void Place(GameObject go, Transform anchor, GameObject fallback)
        {
            if (anchor) go.transform.SetSiblingIndex(anchor.GetSiblingIndex() + 1);
            else go.transform.SetSiblingIndex(fallback.transform.GetSiblingIndex());
        }

        // The game's menu buttons have no fields of their own, so Settings is found by what it calls when clicked.
        static Transform FindByAction(Transform panel, string method)
        {
            foreach (Transform child in panel)
            {
                var b = child.GetComponentInChildren<Button>(true);
                if (!b || !child.gameObject.activeSelf) continue;
                for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                    if (b.onClick.GetPersistentMethodName(i) == method) return child;
            }
            return null;
        }

        // An empty gap a quarter of a button high, on top of the menu's usual spacing. The height is set twice:
        // as a LayoutElement for a layout group that sizes its children, and as the object's own height for one
        // that doesn't. A new object is 100 units high by default, which made the first gaps far too big.
        static GameObject MakeSpacer(GameObject template)
        {
            var go = new GameObject("RainCheckSpacer", typeof(RectTransform));
            go.transform.SetParent(template.transform.parent, false);
            float button = ((RectTransform)template.transform).rect.height;
            float h = button > 1f ? button / 4f : 10f;
            ((RectTransform)go.transform).sizeDelta = new Vector2(0f, h);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
            le.flexibleHeight = 0f;
            if (!loggedLayout)
            {
                loggedLayout = true;
                var group = template.transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>();
                Plugin.Log.LogInfo("Pause menu: button " + button + " high, gap " + h + ", layout " +
                    (group ? group.GetType().Name + " spacing " + group.spacing + ", sizes children " + group.childControlHeight +
                             ", stretches " + group.childForceExpandHeight : "none"));
            }
            return go;
        }

        static bool loggedLayout;

        // Single-player style pausing in multiplayer: opening the menu pauses the game for everyone, as the menu's
        // own Pause button does, and the game already unpauses when the menu closes. Needs the lobby's
        // Allow Multiplayer Pause, which the game checks itself.
        public static void PauseOnOpen(PauseScreenController psc)
        {
            if (!Plugin.PauseOnEscape.Value || !NetworkServer.active || !Run.instance) return;
            if (RoR2Application.isInSinglePlayer || psc.isMinimallyPause) return;
            var stop = PauseStopController.instance;
            if (!stop || stop.isPaused) return;
            psc.ServerPauseGameButton();
            Plugin.Log.LogInfo("Pause menu: paused the game on open (allowed " + stop.allowMultiplayerPause + ")");
        }

        static void OnSave(GameObject go)
        {
            Plugin.Log.LogInfo("Pause menu: Save clicked");
            try
            {
                var f = Tracker.Save();
                Chat.Say("Saved: stage " + (f.Run.StageClearCount + 1) + " (" + f.Run.Scene + ").");
                // Chat is hidden behind the pause menu, so the button itself shows that it worked.
                SetLabel(go, "Saved " + f.SavedAt.ToString("HH:mm:ss"));
            }
            catch (UserError e) { Chat.Say(e.Message); SetLabel(go, "Not Saved"); }
            catch (Exception e)
            {
                Chat.Say("Save failed. See the log.");
                SetLabel(go, "Save Failed");
                Plugin.Log.LogError("Save from the pause menu failed: " + e);
            }
        }

        // The RainCheck menu: settings that change how saving and ending behave.
        static void OpenSettings(GameObject template, Action onClose)
        {
            var menu = new Submenu(template, onClose);
            if (OtherSaveMod.Blocked)
            {
                menu.AddTitle("Saving Is Off", "Can't work with this " + OtherSaveMod.BlockedBy + ". Update both", LoadMenu.TitleLine);
                menu.AddSetting("Pause On Escape", Plugin.PauseOnEscape);
                menu.AddToggle("Mark All Seen", () => Plugin.MarkAllSeen.Value, Seen.Toggle);
                menu.AddBack();
                return;
            }
            GameObject fresh = null;
            if (Run.instance)
                menu.AddToggle("End After Stage", () => CheckpointEnd.Armed, () => CheckpointEnd.ToggleFromMenu());
            else
            {
                fresh = menu.AddRow("", "", FreshFill, () => { OnFresh(); ShowFresh(fresh); });
                ShowFresh(fresh);
            }
            // Who can change End After Stage, then saving, then the menu itself.
            menu.AddSetting("Teammates Can Toggle", Plugin.TeammatesCanToggle);
            menu.AddSetting("Host Lock", Plugin.HostLock);
            menu.AddSetting("Exit Lock", Plugin.ExitLock);
            menu.AddSetting("Autosave", Plugin.Autosave);
            menu.AddSetting("Keep Every Stage", Plugin.KeepEveryStage);
            // Changing the setting itself replaces the one-run choice, and changes what the row above offers.
            menu.AddToggle("Auto Resume", () => Plugin.AutoResume.Value, () =>
            {
                Plugin.AutoResume.Value = !Plugin.AutoResume.Value;
                Loader.FreshOnce = false;
                if (fresh) ShowFresh(fresh);
            });
            // Changes whether Auto Resume acts, so it refreshes the same row. Only shown when it does something.
            if (OtherSaveMod.Installed)
                menu.AddToggle("Prefer RainCheck", () => Plugin.PreferRainCheck.Value, () =>
                {
                    Plugin.PreferRainCheck.Value = !Plugin.PreferRainCheck.Value;
                    Loader.FreshOnce = false;
                    if (fresh) ShowFresh(fresh);
                });
            menu.AddSetting("Save Items At Stage Start", Plugin.ItemsAtStageStart);
            menu.AddSetting("Pause On Escape", Plugin.PauseOnEscape);
            menu.AddToggle("Mark All Seen", () => Plugin.MarkAllSeen.Value, Seen.Toggle);
            menu.AddBack();
        }

        // Tune the colours here: solid fills for the Start Fresh Run row.
        static readonly Color FreshFill = new Color(0.17f, 0.24f, 0.34f, 1f);       // on offer: dark slate
        static readonly Color FreshChosenFill = new Color(0.15f, 0.6f, 0.2f, 1f);   // chosen: green
        static readonly Color FreshIdleFill = new Color(0.22f, 0.22f, 0.25f, 1f);   // nothing to skip: grey

        // What the next run would load without Start Fresh Run: the picked save or Auto Resume's, or null.
        static SaveFile NextSave()
        {
            var pgc = PreGameController.instance;
            return Loader.Session ?? (pgc ? Loader.Resumable(GameModeCatalog.GetGameModeName(pgc.gameModeIndex)) : null);
        }

        static void OnFresh()
        {
            if (Loader.FreshOnce) Loader.FreshOnce = false;
            else if (NextSave() != null) Loader.StartFresh();
            Plugin.Log.LogInfo("Lobby: Start Fresh Run " + (Loader.FreshOnce ? "chosen" : "not set"));
        }

        static void ShowFresh(GameObject b)
        {
            if (Loader.FreshOnce)
            {
                PauseToggle.AddFill(b, FreshChosenFill);
                SetRow(b, "Fresh Run Selected", "Next run only. Click to undo");
            }
            else if (NextSave() != null)
            {
                PauseToggle.AddFill(b, FreshFill);
                SetRow(b, "Start Fresh Run", Loader.AutoResumes ? "Just once. Auto Resume stays on" : "Clears the selected save");
            }
            else
            {
                PauseToggle.AddFill(b, FreshIdleFill);
                SetRow(b, "Next Run Starts Fresh", "No save to continue");
            }
        }

        // Hides the menu's own buttons and shows a list in their place, with Back at the end to restore them.
        class Submenu
        {
            readonly GameObject template;
            readonly Action onClose;
            readonly List<GameObject> hidden = new List<GameObject>();
            readonly List<GameObject> shown = new List<GameObject>();
            bool hasButton;

            public Submenu(GameObject template, Action onClose)
            {
                this.template = template;
                this.onClose = onClose;
                foreach (Transform child in template.transform.parent)
                    if (child.gameObject.activeSelf) { hidden.Add(child.gameObject); child.gameObject.SetActive(false); }
            }

            public GameObject Add(string label, Action onClick)
            {
                var b = MakeButton(template, label, onClick);
                // Where a controller starts: the game selects the fallback button when nothing is selected, and its
                // own, Resume, is hidden while this list is up.
                var mp = b.GetComponentInChildren<MPButton>(true);
                if (mp) mp.defaultFallbackButton = !hasButton;
                hasButton = true;
                shown.Add(b);
                return b;
            }

            // Two lines: the main label at full size, a dimmer detail line under it, on an optional solid fill.
            public GameObject AddRow(string top, string bottom, Color? fill, Action onClick)
            {
                var b = Add("", onClick);
                MakeTall(b, template);
                if (fill.HasValue) PauseToggle.AddFill(b, fill.Value);
                SetRow(b, top, bottom);
                return b;
            }

            // The list's heading. Plain text over a line, with no box, so it can't be taken for a button.
            public void AddTitle(string top, string bottom, Color line) { shown.Add(MakeTitle(template, top, bottom, line)); }

            public GameObject AddPager(string label, Color fill, Action onClick)
            {
                var b = Add(label, onClick);
                PauseToggle.AddFill(b, fill);
                return b;
            }

            public void AddToggle(string name, Func<bool> get, Action flip)
            {
                GameObject b = null;
                b = Add(ToggleLabel(name, get()), () => { flip(); SetLabel(b, ToggleLabel(name, get())); });
            }

            public void AddSetting(string name, BepInEx.Configuration.ConfigEntry<bool> entry)
            {
                AddToggle(name, () => entry.Value, () => entry.Value = !entry.Value);
            }

            static string ToggleLabel(string name, bool on) { return name + ": " + (on ? "On" : "Off"); }

            // Back is always added last, so the list is complete and can be centred.
            public void AddBack() { Add("Back", Close); }
            public void AddBack(string label, Action onClick) { Add(label, onClick); }

            // For moving to another view of the same list: no onClose, since the menu is not really closing.
            public void CloseQuietly()
            {
                foreach (var b in shown) if (b) UnityEngine.Object.DestroyImmediate(b);
                shown.Clear();
                foreach (var g in hidden) if (g) g.SetActive(true);
                hidden.Clear();
            }

            public void Close()
            {
                // DestroyImmediate, so the removed buttons don't count for a frame when the menu is centred again.
                foreach (var b in shown) if (b) UnityEngine.Object.DestroyImmediate(b);
                shown.Clear();
                foreach (var g in hidden) if (g) g.SetActive(true);
                hidden.Clear();
                if (onClose != null) onClose();
            }
        }

        // The Load button swaps the menu's own buttons for a list of runs, newest first. Picking a run swaps that for
        // the run's saves, newest first. Each list has a title saying what it is and what to pick, because runs and
        // saves are both rows of buttons and colour alone didn't tell them apart.
        class LoadMenu
        {
            // Rows are 1.4 buttons high, so 4 per page plus the page and Back buttons keep the list about as tall
            // as the old one of 8 single-line saves.
            const int RunsPerPage = 4;
            const int SavesPerPage = 4;
            // Tune the colours here.
            internal static readonly Color TitleLine = new Color(0.85f, 0.5f, 0.05f, 1f);         // line under a title: amber
            static readonly Color RunFill = new Color(0.17f, 0.24f, 0.34f, 1f);          // a run: dark slate
            static readonly Color PagerFill = new Color(0.22f, 0.22f, 0.25f, 1f);        // Newer / Older: grey

            readonly GameObject template;
            GameObject loadButton;

            public LoadMenu(GameObject template) { this.template = template; }

            public GameObject Add()
            {
                loadButton = MakeButton(template, LoadLabel(), () => Open(null, 0, 0));
                return loadButton;
            }

            static string LoadLabel()
            {
                return Loader.Session == null ? "Load" : "Load: " + Names.StagePlace(Loader.Session);
            }

            // openRun null: the list of runs at runPage. Otherwise that run's saves at savePage.
            void Open(string openRun, int runPage, int savePage)
            {
                Submenu menu = null;
                menu = new Submenu(template, () => SetLabel(loadButton, LoadLabel()));
                // Moving between views closes this list and opens another in the same frame, so nothing flickers.
                Action<string, int, int> go = (run, rp, sp) => { menu.CloseQuietly(); Open(run, rp, sp); };

                bool multi = !RoR2Application.isInSinglePlayer;
                List<SaveFile> saves;
                try { saves = Store.List(multi); }
                catch (Exception e) { Plugin.Log.LogError("Listing saves failed: " + e); saves = new List<SaveFile>(); }
                // Newest save first within each run, and runs ordered by their newest save.
                var runs = saves.GroupBy(f => f.RunId ?? f.Id).Select(g => g.ToList()).ToList();

                if (runs.Count == 0)
                    menu.AddTitle("Saved Runs", "No " + (multi ? "multiplayer" : "solo") + " saves yet", TitleLine);
                else if (openRun == null)
                {
                    menu.AddTitle("Saved Runs", "Pick a run to see its saves", TitleLine);
                    int pages = (runs.Count + RunsPerPage - 1) / RunsPerPage;
                    runPage = Mathf.Clamp(runPage, 0, pages - 1);
                    if (runPage > 0) menu.AddPager("Newer Runs", PagerFill, () => go(null, runPage - 1, 0));
                    foreach (var r in runs.Skip(runPage * RunsPerPage).Take(RunsPerPage))
                    {
                        var run = r;
                        AddRun(menu, run, () => go(run[0].RunId ?? run[0].Id, runPage, 0));
                    }
                    if (runPage < pages - 1)
                        menu.AddPager("Older Runs (" + (runs.Count - (runPage + 1) * RunsPerPage) + ")", PagerFill, () => go(null, runPage + 1, 0));
                }
                else
                {
                    var run = runs.FirstOrDefault(r => (r[0].RunId ?? r[0].Id) == openRun);
                    if (run == null) { go(null, runPage, 0); return; }     // its saves were archived meanwhile
                    string who = Names.Who(run[0]);
                    // The instruction comes first, so a long list of players cuts off names and not it.
                    menu.AddTitle(Names.RunStarted(run[0].RunId, run[0].SavedAt), "Pick a save to load" + (who.Length > 0 ? Names.Sep + who : ""), TitleLine);
                    int pages = (run.Count + SavesPerPage - 1) / SavesPerPage;
                    savePage = Mathf.Clamp(savePage, 0, pages - 1);
                    if (savePage > 0) menu.AddPager("Newer Saves", PagerFill, () => go(openRun, runPage, savePage - 1));
                    foreach (var f in run.Skip(savePage * SavesPerPage).Take(SavesPerPage))
                    {
                        var save = f;
                        GameObject b = null;
                        string top = Names.StagePlace(save) + (Loader.Session != null && Loader.Session.Id == save.Id ? "  (Selected)" : "");
                        b = menu.AddRow(top, Names.Kind(save) + Names.Sep + Names.Clock(save.Run.Stopwatch) + Names.Sep + Names.When(save.SavedAt),
                            null, () => Choose(save, b, menu));
                    }
                    if (savePage < pages - 1)
                        menu.AddPager("Older Saves (" + (run.Count - (savePage + 1) * SavesPerPage) + ")", PagerFill, () => go(openRun, runPage, savePage + 1));
                }

                if (Loader.Session != null)
                    menu.Add("Clear Selected Save", () => { Loader.Cancel(); Chat.Say("Loading cancelled; " + Loader.NextRunText() + "."); menu.Close(); });
                if (openRun == null && saves.Count > 0) AddArchive(menu, multi, saves.Count);
                // One step at a time: from a run's saves back to the runs, and from there back to the menu.
                if (openRun != null && runs.Count > 0) menu.AddBack("Back To Runs", () => go(null, runPage, 0));
                else menu.AddBack();
            }

            // "14 Nov Run · Stage 22" over "Chroma, Player 2 · 9 Saves". Clicking opens the run.
            static void AddRun(Submenu menu, List<SaveFile> run, Action onClick)
            {
                var newest = run[0];
                string top = Names.RunStarted(newest.RunId, newest.SavedAt) + Names.Sep + Names.Stage(newest);
                string who = Names.Who(newest);
                string bottom = (who.Length > 0 ? who + Names.Sep : "") + run.Count + (run.Count == 1 ? " Save" : " Saves");
                menu.AddRow(top, bottom, RunFill, onClick);
            }

            // Two presses, so one stray click can't empty the list. The first only changes the label.
            static void AddArchive(Submenu menu, bool multi, int count)
            {
                bool armed = false;
                GameObject b = null;
                b = menu.Add("Archive All Saves", () =>
                {
                    if (!armed)
                    {
                        armed = true;
                        SetLabel(b, "Archive " + count + (count == 1 ? " Save" : " Saves") + "? Press Again");
                        return;
                    }
                    int moved;
                    try { moved = Store.ArchiveAll(multi); }
                    catch (Exception e)
                    {
                        Plugin.Log.LogError("Archiving saves failed: " + e);
                        SetLabel(b, "Archive Failed: See Log");
                        return;
                    }
                    // The picked save is held in memory, so it would still load after its file moved.
                    if (Loader.Session != null && Loader.Session.Multiplayer == multi) Loader.Cancel();
                    Chat.Say("Archived " + moved + " " + (multi ? "multiplayer" : "solo") + (moved == 1 ? " save" : " saves") +
                             " to BepInEx/RainCheck/Archive. The next run starts fresh.");
                    menu.Close();
                });
            }

            static void Choose(SaveFile f, GameObject b, Submenu menu)
            {
                try
                {
                    Loader.Choose(f);
                    Chat.Say("Selected " + Names.OneLine(f) + ". Start the run to continue it.");
                    menu.Close();
                }
                catch (UserError e) { Chat.Say(e.Message); SetRow(b, "Can't Load: See Chat", null); }
            }
        }

        // "Stage 22, Wetland Aspect" for the lobby strip.
        internal static string StagePlace(SaveFile f) { return Names.StagePlace(f); }

        // Added at the end of the menu's list; Place moves it.
        static GameObject MakeButton(GameObject template, string label, Action onClick)
        {
            var go = UnityEngine.Object.Instantiate(template, template.transform.parent);
            go.name = "RainCheckButton";
            go.transform.SetAsLastSibling();
            go.SetActive(true);

            // The copy carries the template's gamepad shortcut; without this, that button press would also click it.
            foreach (var e in go.GetComponentsInChildren<HGGamepadInputEvent>(true))
            {
                if (e.enabledObjectsIfActive != null)
                    foreach (var o in e.enabledObjectsIfActive)
                        if (o && o != go) UnityEngine.Object.DestroyImmediate(o);
                UnityEngine.Object.DestroyImmediate(e);
            }

            var button = go.GetComponentInChildren<Button>(true);
            if (button)
            {
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(new UnityAction(() =>
                {
                    try { onClick(); }
                    catch (Exception e) { Plugin.Log.LogError("RainCheck button failed: " + e); }
                }));
                button.interactable = true;
                var hg = button as HGButton;
                if (hg) hg.hoverToken = "";
            }
            // A label longer than the game's own shrinks a little, then wraps onto a second line, instead of
            // shrinking until it is unreadable.
            foreach (var tmp in go.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMax = tmp.fontSize;
                tmp.fontSizeMin = tmp.fontSize * 0.8f;
                tmp.enableWordWrapping = true;
            }
            SetLabel(go, label);
            return go;
        }

        internal const string TitleName = "RainCheckTitle";

        // A heading the size of a two-line row, made from a copy of the button's text alone: no frame, no fill, nothing
        // to click, bigger text, and a coloured line along the bottom.
        static GameObject MakeTitle(GameObject template, string top, string bottom, Color line)
        {
            var from = (RectTransform)template.transform;
            var go = new GameObject(TitleName, typeof(RectTransform));
            go.layer = template.layer;
            go.transform.SetParent(from.parent, false);
            var rt = (RectTransform)go.transform;
            // The list places its rows by their own size, so this needs the same shape as a button.
            rt.anchorMin = from.anchorMin;
            rt.anchorMax = from.anchorMax;
            rt.pivot = from.pivot;
            rt.localScale = from.localScale;
            rt.sizeDelta = from.sizeDelta;

            var baseText = template.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (baseText)
            {
                var text = UnityEngine.Object.Instantiate(baseText.gameObject, go.transform);
                text.SetActive(true);
                var area = (RectTransform)text.transform;
                area.anchorMin = Vector2.zero;
                area.anchorMax = Vector2.one;
                area.offsetMin = area.offsetMax = Vector2.zero;
            }
            MakeTall(go, template);
            foreach (var tmp in go.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                tmp.fontSize = baseText.fontSize * 1.1f;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
            }
            SetRow(go, top, bottom);

            var bar = new GameObject("RainCheckTitleLine", typeof(RectTransform));
            bar.layer = template.layer;
            bar.transform.SetParent(go.transform, false);
            var barRect = (RectTransform)bar.transform;
            barRect.anchorMin = Vector2.zero;
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, 3f);
            var image = bar.AddComponent<Image>();
            image.color = line;
            image.raycastTarget = false;
            return go;
        }

        // Two lines at a fixed size: the label at the button's own size, the detail line smaller and dimmer.
        // Too long a line ends in an ellipsis rather than shrinking.
        static void SetRow(GameObject go, string top, string bottom)
        {
            SetLabel(go, bottom == null ? top : top + "\n<size=78%><color=#C9D3DE>" + bottom + "</color></size>");
        }

        // Room for two lines: the button is made taller and its text stops resizing itself.
        static void MakeTall(GameObject go, GameObject template)
        {
            float h = ((RectTransform)template.transform).rect.height;
            if (h < 1f) h = 60f;
            float tall = h * 1.4f;
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = tall;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, tall);
            var baseText = template.GetComponentInChildren<TMPro.TMP_Text>(true);
            foreach (var tmp in go.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                tmp.enableAutoSizing = false;
                if (baseText) tmp.fontSize = baseText.fontSize * 0.85f;
                tmp.enableWordWrapping = false;
                tmp.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                tmp.lineSpacing = -10f;
            }
        }

        // Language.GetString returns an unknown token unchanged, so plain text works as a token.
        static void SetLabel(GameObject go, string text)
        {
            if (!go) return;
            // Both, in case the language controller doesn't redraw: it only does when its token changes.
            foreach (var ltm in go.GetComponentsInChildren<LanguageTextMeshController>(true)) ltm.token = text;
            foreach (var tmp in go.GetComponentsInChildren<TMPro.TMP_Text>(true)) tmp.text = text;
        }
    }
}

namespace RainCheck
{
    // Sits on the pause menu's button list and keeps its visible buttons centred on the screen.
    class MenuCentrer : MonoBehaviour
    {
        // Moves are logged a few times only; many in a row would mean the game keeps moving it back.
        static int logged;
        readonly Vector3[] corners = new Vector3[4];

        void LateUpdate()
        {
            var panel = transform as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (!panel || !canvas || !panel.parent) return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            // The game lays the list out only after this runs, so on the frame a list is swapped the new buttons still
            // sit where they were made, and centring on them made the menu jump for one frame. Laying it out first fixes that.
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

            float min = float.MaxValue, max = float.MinValue;
            foreach (Transform child in panel)
            {
                var rt = child as RectTransform;
                if (!rt || !child.gameObject.activeSelf) continue;
                if (child.name != Menu.TitleName && !child.GetComponentInChildren<Button>(true)) continue;
                rt.GetWorldCorners(corners);
                foreach (var c in corners)
                {
                    float y = root.InverseTransformPoint(c).y;
                    if (y < min) min = y;
                    if (y > max) max = y;
                }
            }
            if (min > max) return;

            float shift = root.rect.center.y - (min + max) / 2f;
            if (Mathf.Abs(shift) < 0.5f) return;
            var local = panel.parent.InverseTransformVector(root.TransformVector(new Vector3(0f, shift, 0f)));
            panel.anchoredPosition += new Vector2(0f, local.y);
            if (logged < 5)
            {
                logged++;
                Plugin.Log.LogInfo("Pause menu: moved " + shift.ToString("F0") + " units to centre it.");
            }
        }
    }
}
