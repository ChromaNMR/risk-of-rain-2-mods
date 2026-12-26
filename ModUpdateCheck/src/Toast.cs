// The notice on the title screen. It slides in from the right as soon as the menu opens, shows the check's progress,
// then the result. Out-of-date mods get Dismiss and Don't Show Again; any other result slides away on its own.
// Its buttons are copies of the title screen's own, so they look and click like the game's.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using RoR2;
using RoR2.UI;
using RoR2.UI.MainMenu;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModUpdateCheck
{
    static class Toast
    {
        static GameObject shown;
        // Set once the notice has been closed, by a button or by a result timing out; it stays away until the next launch.
        internal static bool ClosedThisLaunch;

        public static void OnMainMenu(MainMenuController m)
        {
            Plugin.Log.LogInfo("Main menu opened at " + Time.realtimeSinceStartup.ToString("F1") + "s after launch.");
            if (shown || ClosedThisLaunch) return;
            var screen = m.titleMenuScreen;
            var template = screen ? FindTemplate(screen) : null;
            if (!template)
            {
                Plugin.Log.LogWarning("Notice not shown: no title screen menu button to copy.");
                return;
            }
            // Parented to the title screen, so it hides with it when you open another menu.
            shown = NoticeView.Create(screen.transform, template.gameObject);
        }

        // A plain menu button such as Singleplayer. The title screen has others, like the profile name button,
        // that rewrite their own label every frame, so the first button found isn't safe to copy.
        static HGButton FindTemplate(BaseMainMenuScreen screen)
        {
            foreach (var b in screen.GetComponentsInChildren<HGButton>(true))
            {
                var label = b.GetComponentInChildren<LanguageTextMeshController>(true);
                if (label && label.token != null && label.token.StartsWith("TITLE_", StringComparison.Ordinal))
                {
                    Plugin.Log.LogInfo("Copying the " + label.token + " button: " +
                        string.Join(", ", b.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct().ToArray()));
                    return b;
                }
            }
            return null;
        }
    }

    class NoticeView : MonoBehaviour
    {
        const float Margin = 48f;
        // One title menu item wide and two tall.
        const float Width = 320f;
        const float Height = 92f;
        // How long a result with nothing to act on stays before sliding away.
        const float ResultSeconds = 4f;

        RectTransform rt;
        GameObject template;
        TextMeshProUGUI title, body;
        GameObject bar, buttons, dismiss;
        RectTransform fill;
        float targetX;
        bool resultShown, closing;
        float hideAt = -1f;

        public static GameObject Create(Transform parent, GameObject template)
        {
            var panel = new GameObject("ModUpdateCheckNotice", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            var view = panel.AddComponent<NoticeView>();
            view.template = template;
            view.Build();
            return panel;
        }

        void Build()
        {
            var font = template.GetComponentInChildren<TMP_Text>(true).font;

            gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(Width, Height);
            // Starts fully off the right edge and slides to its place.
            rt.anchoredPosition = new Vector2(Width + Margin, Margin);
            targetX = -Margin;
            gameObject.AddComponent<Image>().color = new Color(0.10f, 0.12f, 0.17f, 0.96f);
            var col = gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(12, 12, 6, 6);
            col.spacing = 4f;
            col.childControlWidth = col.childControlHeight = true;
            col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;
            // Centred, so results without the button row don't leave a gap underneath. With the buttons the rows
            // fill the box, so they don't move.
            col.childAlignment = TextAnchor.MiddleLeft;

            title = AddText(font, 18f, 22f, FontStyles.Bold);
            title.margin = new Vector4(0f, 0f, 26f, 0f); // keeps the title clear of the X
            body = AddText(font, 15f, 18f, FontStyles.Normal);
            body.color = new Color(0.80f, 0.83f, 0.89f);

            bar = new GameObject("Progress", typeof(RectTransform));
            bar.transform.SetParent(transform, false);
            Fix(bar, 6f);
            bar.AddComponent<Image>().color = new Color(0.22f, 0.25f, 0.32f);
            var f = new GameObject("Fill", typeof(RectTransform));
            f.transform.SetParent(bar.transform, false);
            f.AddComponent<Image>().color = new Color(0.55f, 0.75f, 0.95f);
            fill = (RectTransform)f.transform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            buttons = new GameObject("Buttons", typeof(RectTransform));
            buttons.transform.SetParent(transform, false);
            var h = buttons.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6f;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = false;
            Fix(buttons, 30f);
            MakeButton(buttons.transform, "Update Now", () => Queue(true));
            MakeButton(buttons.transform, "Update On Exit", () => Queue(false));

            // The X is Don't Show Again: hidden until a listed mod gets a newer update or another mod falls behind.
            // It sits in the corner, outside the layout, so the row keeps its room for the two actions. It is only there while
            // mods are listed: before that there is nothing to save, and once an update has started it would close the notice
            // and leave the updater waiting to reopen the game.
            var x = dismiss = MakeButton(transform, "X", () =>
            {
                Dismissed.Save(Checker.Results);
                Close("X (Don't Show Again)");
            });
            x.GetComponent<LayoutElement>().ignoreLayout = true;
            var xrt = (RectTransform)x.transform;
            xrt.anchorMin = xrt.anchorMax = xrt.pivot = new Vector2(1f, 1f);
            xrt.sizeDelta = new Vector2(24f, 22f);
            xrt.anchoredPosition = new Vector2(-6f, -6f);
            foreach (var tmp in x.GetComponentsInChildren<TMP_Text>(true))
            {
                // The menu buttons' labels sit left with padding; the X centres in its small square.
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.rectTransform.anchorMin = Vector2.zero;
                tmp.rectTransform.anchorMax = Vector2.one;
                tmp.rectTransform.offsetMin = tmp.rectTransform.offsetMax = Vector2.zero;
            }

            Choices(false);
            title.text = "Checking For Mod Updates";
            ShowProgress();
        }

        void Update()
        {
            // Eases toward its target: fast at first, settling gently. Unscaled, so a paused game doesn't freeze it.
            var p = rt.anchoredPosition;
            p.x = Mathf.Lerp(p.x, targetX, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            rt.anchoredPosition = p;
            if (closing)
            {
                if (Mathf.Abs(p.x - targetX) < 2f) Destroy(gameObject);
                return;
            }

            if (!resultShown)
            {
                if (Checker.Results == null) ShowProgress();
                else ShowResult();
            }
            if (hideAt > 0f && Time.unscaledTime >= hideAt) Close("result shown for " + ResultSeconds + "s");
            if (quitAt > 0f && Time.unscaledTime >= quitAt)
            {
                quitAt = -1f;
                Plugin.Log.LogInfo("Update Now: quitting the game.");
                Application.Quit();
            }
        }

        void Choices(bool shown)
        {
            buttons.SetActive(shown);
            dismiss.SetActive(shown);
        }

        void ShowProgress()
        {
            int total = Checker.Total, done = Checker.Done;
            body.text = total == 0 ? "Reading the mod list" : done + " of " + total + " mods checked";
            fill.anchorMax = new Vector2(total == 0 ? 0f : (float)done / total, 1f);
        }

        void ShowResult()
        {
            resultShown = true;
            bar.SetActive(false);
            var results = Checker.Results;
            string failedNote = Checker.Failed == 0 ? null
                : "Couldn't check " + Checker.Failed + (Checker.Failed == 1 ? " mod" : " mods") + ". See the log.";

            if (Checker.Crashed)
            {
                title.text = "Update Check Failed";
                body.text = "Something went wrong. See the log.";
                HideSoon();
            }
            else if (Checker.ReadFailed)
            {
                title.text = "Update Check Failed";
                body.text = "Couldn't read r2modman's mod list. See the log.";
                HideSoon();
            }
            else if (Checker.Total == 0)
            {
                title.text = "No Mods To Check";
                body.text = "This profile has none from Thunderstore.";
                HideSoon();
            }
            else if (results.Count == 0)
            {
                title.text = "All Mods Up To Date";
                body.text = failedNote ?? Checker.Total + " mods checked.";
                HideSoon();
            }
            else if (Dismissed.Covers(results))
            {
                title.text = "No New Updates";
                body.text = results.Count + " hidden until there's a newer update.";
                HideSoon();
            }
            else
            {
                title.text = results.Count == 1 ? "1 Mod Out Of Date" : results.Count + " Mods Out Of Date";
                body.text = FitNames(results.Select(o => o.Mod.DisplayName).ToList());
                Choices(true);
            }
            Plugin.Log.LogInfo("Notice result: " + title.text);
        }

        // Whole names only: as many as fit on the one line, then "+N more" for the rest, so no name is cut in half.
        // A single name too long for the line still ends in the text's ellipsis. The full list with versions is in the log.
        string FitNames(List<string> names)
        {
            float room = Width - 24f; // the box minus its side padding
            for (int count = names.Count; count > 1; count--)
            {
                string s = Join(names, count);
                if (body.GetPreferredValues(s).x <= room) return s;
            }
            return Join(names, 1);
        }

        static string Join(List<string> names, int count)
        {
            string s = string.Join(", ", names.Take(count).ToArray());
            return count < names.Count ? s + " +" + (names.Count - count) + " more" : s;
        }

        // Update Now quits the game a moment after the notice says so; the updater relaunches it when done.
        const float QuitDelay = 1.5f;
        float quitAt = -1f;

        void Queue(bool now)
        {
            string problem = Updater.Queue(Checker.Results, now);
            if (problem != null)
            {
                body.text = problem;
                return;
            }
            int n = Checker.Results.Count;
            Choices(false);
            if (now)
            {
                title.text = "Updating";
                body.text = "Closing the game. It reopens when done.";
                quitAt = Time.unscaledTime + QuitDelay;
            }
            else
            {
                title.text = "Updates Queued";
                body.text = n + (n == 1 ? " mod updates" : " mods update") + " when you exit.";
                HideSoon();
            }
        }

        void HideSoon() { hideAt = Time.unscaledTime + ResultSeconds; }

        void Close(string why)
        {
            Plugin.Log.LogInfo("Notice closed: " + why);
            Toast.ClosedThisLaunch = true;
            closing = true;
            hideAt = -1f;
            targetX = Width + Margin;
        }

        // Pins a row's height. Without a minimum, a box too short for its rows shrinks text rows to zero and they vanish.
        static LayoutElement Fix(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (!le) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = false;
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0f;
            return le;
        }

        TextMeshProUGUI AddText(TMP_FontAsset font, float size, float height, FontStyles style)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Fix(go, height);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = Color.white;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.richText = true;
            t.raycastTarget = false;
            return t;
        }

        GameObject MakeButton(Transform parent, string label, Action onClick)
        {
            var go = Instantiate(template, parent, false);
            go.name = "ModUpdateCheckButton";
            go.SetActive(true);

            // The copy carries the template's gamepad shortcut; without this, that button press would also click it.
            foreach (var e in go.GetComponentsInChildren<HGGamepadInputEvent>(true))
            {
                if (e.enabledObjectsIfActive != null)
                    foreach (var o in e.enabledObjectsIfActive)
                        if (o && o != go) DestroyImmediate(o);
                DestroyImmediate(e);
            }

            var le = Fix(go, 30f);
            le.minWidth = le.preferredWidth = -1f;
            le.flexibleWidth = 1f;

            var button = go.GetComponentInChildren<Button>(true);
            if (button)
            {
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(new UnityAction(() =>
                {
                    try { onClick(); }
                    catch (Exception e) { Plugin.Log.LogError("Notice button failed: " + e); }
                }));
                button.interactable = true;
                var hg = button as HGButton;
                if (hg) hg.hoverToken = "";
            }
            foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 10f;
                tmp.fontSizeMax = 18f;
            }
            // Language.GetString returns an unknown token unchanged, so plain text works as a token.
            foreach (var ltm in go.GetComponentsInChildren<LanguageTextMeshController>(true)) ltm.token = label;
            foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true)) tmp.text = label;
            return go;
        }
    }

    // Don't Show Again stores each listed mod with the version it was offered. The notice returns when the
    // current list has anything not stored: a newer version of a stored mod, or another mod out of date.
    static class Dismissed
    {
        static string FilePath { get { return System.IO.Path.Combine(Paths.ConfigPath, "chroma.modupdatecheck.dismissed.txt"); } }

        static string Key(OutdatedMod o) { return o.Mod.FullName + " " + o.Latest; }

        public static bool Covers(List<OutdatedMod> results)
        {
            try
            {
                if (!File.Exists(FilePath)) return false;
                var stored = new HashSet<string>(File.ReadAllLines(FilePath).Select(l => l.Trim()));
                return results.All(o => stored.Contains(Key(o)));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Could not read the Don't Show Again list: " + e.Message);
                return false;
            }
        }

        // Writes only the current list, so mods that have since been updated drop out of the file.
        public static void Save(List<OutdatedMod> results)
        {
            try { File.WriteAllLines(FilePath, results.Select(Key).ToArray()); }
            catch (Exception e) { Plugin.Log.LogError("Could not save the Don't Show Again list: " + e.Message); }
        }
    }
}
