// RainCheck's buttons in the pause menu, laid out like a classic RPG pause menu: Save during a run or Load in the
// lobby under Resume, and a RainCheck menu for its settings under the game's Settings. Only the host gets them. Load opens
// the saves screen, which is SavesScreen's.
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
                else first = loadButton = MakeButton(template, LoadLabel(), () => SavesScreen.Open(template, false));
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

        static GameObject loadButton;

        static string LoadLabel() { return Loader.Session == null ? "Load" : "Load: " + Names.StagePlace(Loader.Session); }

        // The pause menu is back on show after the saves screen, where the pick may have changed.
        public static void RefreshLoad() { SetLabel(loadButton, LoadLabel()); }

        // The lobby strip's click: the pause screen, already on the saves screen. Back leaves the pause screen altogether, so it
        // returns to the lobby the click came from.
        public static void OpenFromLobby()
        {
            // The game's call is a toggle, so with a menu already up it would close that one.
            if (PauseManager.PauseScreenIsOpen()) return;
            PauseManager.TogglePauseScreen();
            var psc = PauseScreenController.instancesList.LastOrDefault();
            var template = psc ? Template(psc) : null;
            if (!template)
            {
                Plugin.Log.LogWarning("Lobby: the pause screen did not open, so there are no saves to show");
                return;
            }
            // Normally added in the screen's Start, which would leave the list off centre for its first frame.
            Recentre(psc);
            // The menu is the one that says why saving is off beside another save mod.
            if (OtherSaveMod.Blocked) OpenSettings(template, () => PauseManager.ClosePauseScreen(true));
            else SavesScreen.Open(template, true);
        }

        // The game's menu is pinned at its top and grows downward, so RainCheck's extra buttons pushed it below the
        // middle. This moves it so its visible buttons sit centred on the screen; it measures each time, so the
        // RainCheck menu, which has a different number of buttons, is centred too. A one-off move when the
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
        internal static void OpenSettings(GameObject template, Action onClose)
        {
            var menu = new Submenu(template, onClose);
            if (OtherSaveMod.Blocked)
            {
                menu.AddTitle("Saving Is Off", "Can't work with this " + OtherSaveMod.BlockedBy + ". Update both", TitleLine);
                menu.AddSetting("Pause On Escape", Plugin.PauseOnEscape);
                menu.AddToggle("Mark All Seen", () => Plugin.MarkAllSeen.Value, Seen.Toggle);
                menu.AddBack();
                return;
            }
            if (Run.instance)
                menu.AddToggle("End After Stage", () => CheckpointEnd.Armed, () => CheckpointEnd.ToggleFromMenu());
            // Who can change End After Stage, then saving, then the menu itself.
            menu.AddSetting("Teammates Can Toggle", Plugin.TeammatesCanToggle);
            menu.AddSetting("Host Lock", Plugin.HostLock);
            menu.AddSetting("Exit Lock", Plugin.ExitLock);
            menu.AddSetting("Autosave", Plugin.Autosave);
            menu.AddSetting("Keep Every Stage", Plugin.KeepEveryStage);
            // Changing the setting itself replaces the one-run choice, Start Fresh Run on the saves screen.
            menu.AddToggle("Auto Resume", () => Plugin.AutoResume.Value, () =>
            {
                Plugin.AutoResume.Value = !Plugin.AutoResume.Value;
                Loader.FreshOnce = false;
            });
            // Changes whether Auto Resume acts. Only shown when it does something.
            if (OtherSaveMod.Installed)
                menu.AddToggle("Prefer RainCheck", () => Plugin.PreferRainCheck.Value, () =>
                {
                    Plugin.PreferRainCheck.Value = !Plugin.PreferRainCheck.Value;
                    Loader.FreshOnce = false;
                });
            menu.AddSetting("Save Items At Stage Start", Plugin.ItemsAtStageStart);
            menu.AddSetting("Pause On Escape", Plugin.PauseOnEscape);
            menu.AddToggle("Mark All Seen", () => Plugin.MarkAllSeen.Value, Seen.Toggle);
            menu.AddBack();
        }

        // Tune the colour here: the line under a title, amber.
        static readonly Color TitleLine = new Color(0.85f, 0.5f, 0.05f, 1f);

        // What the next run would load without Start Fresh Run: the picked save or Auto Resume's, or null.
        internal static SaveFile NextSave()
        {
            var pgc = PreGameController.instance;
            return Loader.Session ?? (pgc ? Loader.Resumable(GameModeCatalog.GetGameModeName(pgc.gameModeIndex)) : null);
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

            // The list's heading. Plain text over a line, with no box, so it can't be taken for a button.
            public void AddTitle(string top, string bottom, Color line) { shown.Add(MakeTitle(template, top, bottom, line)); }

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
