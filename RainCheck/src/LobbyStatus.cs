// RainCheck's button under the lobby's vote box (the green box under Ready that shows who is ready). It shows what starting the run
// will do: the stage of the save that was picked, or of the run that Auto Resume continues, or the raincheck logo when there is
// nothing to load. It opens the saves screen, and closes it again. While that is open it says raindrop, on the paint the
// logo's drop is made of. LobbyFace.cs draws it.
// Only the host runs RainCheck, so only the host sees it; chat already tells everyone when a save is picked.
using System;
using System.Linq;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace RainCheck
{
    static class LobbyStatus
    {
        // Tune the colours of the line under the logo here, for when it has no picture. Those are coloured in scripts/raincheck-art.py.
        static readonly Color Calm = new Color32(0xb9, 0xc1, 0xd0, 255), Warning = new Color32(0xff, 0xd8, 0x73, 255), Pale = new Color32(0xf1, 0xe8, 0xff, 255);
        const float HintGap = 8f;
        const float Gap = 6f;       // the same gap WaitingLine leaves, so the two look even
        const string NoSave = "Choose A Save", Opened = "Risk Of Precipitation";     // each has a picture, made by scripts/raincheck-art.py
        public const string StripName = "RainCheckLobbyStatus";    // HostReady looks for it by this name too, so it stays

        static CharacterSelectController lobby;
        static VoteInfoPanelController votePanel;
        static float nextVoteLookup;
        static float nextLookup;
        static float opened;        // when the lobby was found
        static GameObject strip;
        static HGButton button;
        static LobbyFace face;
        static Transform hints;     // the row of what each controller button does; null if the game has changed
        static readonly Vector3[] corners = new Vector3[4];
        static string shownKey;
        static bool disabled;

        // The lobby's Ready button and this strip, for the saves screen, which sits over the lobby.
        public static MPButton Ready { get; private set; }
        public static MPButton Button { get { return strip ? button : null; } }

        public static void Update()
        {
            if (disabled) return;
            try { Step(); }
            catch (Exception e)
            {
                disabled = true;
                if (strip) UnityEngine.Object.Destroy(strip);
                Plugin.Log.LogError("Lobby save indicator failed and is off until the next launch: " + e);
            }
        }

        static void Step()
        {
            var pgc = PreGameController.instance;
            if (NetworkServer.active && lobby && strip && (Run.instance || !pgc))
            {
                // The run has begun, but the lobby is on screen until the game has faded out. The strip goes with it.
                button.interactable = false;
                return;
            }
            if (!NetworkServer.active || Run.instance || !pgc) { Hide(); return; }
            if (!lobby)
            {
                if (Time.unscaledTime < nextLookup) return;
                // The game fades the lobby in after most of a second of black, and the strip has to be there by then.
                nextLookup = Time.unscaledTime + 0.1f;
                lobby = UnityEngine.Object.FindObjectOfType<CharacterSelectController>();
                if (!lobby) return;
                opened = Time.unscaledTime;
                nextVoteLookup = 0f;
                Store.Warm(!RoR2Application.isInSinglePlayer);
            }
            // Next to nothing, since they were read as the game started. The strip needs the saves for Auto Resume, and opens the
            // screen that shows them.
            if (Store.Warming && !strip) return;
            Ready = Traverse.Create(lobby).Field("readyButton").GetValue<MPButton>();
            if (!Ready) return;
            var readyRt = (RectTransform)Ready.transform;
            if (!votePanel && Time.unscaledTime >= nextVoteLookup)
            {
                nextVoteLookup = Time.unscaledTime + (Time.unscaledTime - opened < 2f ? 0.1f : 1f);
                votePanel = UnityEngine.Object.FindObjectsOfType<VoteInfoPanelController>()
                    .FirstOrDefault(v => v.voteController && v.voteController.GetComponent<PreGameController>());
            }
            // Under the vote box when there is one; under Ready otherwise. WaitingLine puts who isn't ready under this one.
            var anchor = votePanel ? (RectTransform)votePanel.transform : readyRt;
            if (!strip || strip.transform.parent != anchor.parent) Build(anchor, readyRt);

            Place(anchor);
            // What starting the run does, worked out only when something it depends on changes: Store.List reads the
            // save folder, which is too slow for every frame.
            string mode = GameModeCatalog.GetGameModeName(pgc.gameModeIndex);
            bool multi = !RoR2Application.isInSinglePlayer;
            string other = OtherSaveMod.LoadingNow();
            string key = SavesScreen.InLobby + "|" + other + "|" + OtherSaveMod.BlockedBy + "|" + (Loader.Session != null ? Loader.Session.Id : "-") + "|" + Loader.AutoResumes + "|" + Loader.FreshOnce + "|" + mode + "|" + multi + "|" + Store.Changes;
            if (key != shownKey)
            {
                shownKey = key;
                Show(mode, other);
            }
            // Otherwise a controller can wander from a menu onto the strip behind it.
            button.interactable = !PauseManager.PauseScreenIsOpen();
        }

        static void Show(string mode, string other)
        {
            // Another mod's save goes first, so RainCheck's pick is not what starting the run will load.
            SaveFile f = other == null ? Loader.Session : null;
            bool picked = f != null;
            if (f == null && other == null && !Loader.FreshOnce) f = Loader.Resumable(mode);
            string note = NoSave, why = "";
            var colour = Calm;
            // While the saves screen is open. Closing it, or loading a save, moves the button on.
            if (SavesScreen.InLobby) { face.Show(null, Opened, Pale, true); return; }
            if (OtherSaveMod.Blocked)
            {
                f = null;
                note = "Saving Off";
                why = "can't work with this " + OtherSaveMod.BlockedBy;
                colour = Ui.Problem;
            }
            else if (other != null)
            {
                note = other + " Will Load";
                why = Loader.Session != null ? "RainCheck's pick is skipped" : "";
                colour = Warning;
            }
            else if (f == null)
                why = Loader.FreshOnce ? "Auto Resume skipped once" : Loader.AutoResumes ? "no run to continue" : Plugin.AutoResume.Value ? "Auto Resume off beside " + OtherSaveMod.Name : "";
            face.Show(f, note, colour, false);
            // The button only has room for the first of these, so the log says why as well.
            Plugin.Log.LogInfo("Lobby: " + (f != null ? (picked ? "loads " : "continues ") + Names.StagePlace(f) + ", " + Names.Clock(f.Run.Stopwatch) : note + (why == "" ? "" : ", " + why)));
        }

        // Under the anchor and as wide as it, or as far as the controller hints along the bottom, which the game draws over it.
        static void Place(RectTransform anchor)
        {
            // Measured in the parent's space from the anchor's corners, so it holds whatever anchors that uses.
            anchor.GetWorldCorners(corners);
            var parent = anchor.parent;
            Vector3 a = parent.InverseTransformPoint(corners[0]), b = parent.InverseTransformPoint(corners[2]);
            float left = Mathf.Min(a.x, b.x), width = Mathf.Min(Mathf.Abs(b.x - a.x), HintsStart(parent) - HintGap - left);
            var rt = (RectTransform)strip.transform;
            rt.sizeDelta = new Vector2(width, width * LobbyFace.Height / LobbyFace.Width);
            rt.localPosition = new Vector3(left, Mathf.Min(a.y, b.y) - Gap, 0f);
            // Where that is on the screen: the top left corner, and how wide.
            rt.GetWorldCorners(corners);
            var canvas = strip.GetComponentInParent<Canvas>();
            var camera = canvas ? canvas.rootCanvas.worldCamera : null;
            Vector2 from = RectTransformUtility.WorldToScreenPoint(camera, corners[1]), to = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            face.Fit(width, from, Vector2.Distance(from, to));
        }

        // Where the first of those hints starts, in the button's parent's space. Nowhere near without a controller.
        static float HintsStart(Transform parent)
        {
            if (!hints || !hints.gameObject.activeInHierarchy) return float.MaxValue;
            float start = float.MaxValue;
            foreach (Transform hint in hints)
            {
                if (!hint.gameObject.activeSelf) continue;
                ((RectTransform)hint).GetWorldCorners(corners);
                start = Mathf.Min(start, parent.InverseTransformPoint(corners[0]).x);
            }
            return start;
        }

        static void Build(RectTransform anchor, RectTransform ready)
        {
            if (strip) UnityEngine.Object.Destroy(strip);
            shownKey = null;
            strip = new GameObject(StripName, typeof(RectTransform));
            strip.transform.SetParent(anchor.parent, false);
            strip.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = (RectTransform)strip.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            // Clear, and there to take the clicks.
            strip.AddComponent<Image>().color = Color.clear;
            Ui.Copy(ready.gameObject);
            face = LobbyFace.Add(strip);
            MakeClickable(ready);
            hints = SavesScreen.SafeArea(ready).Find("FooterPanel/SubmenuLegend");
            Plugin.Log.LogInfo("Lobby: save indicator built under " + (anchor == ready ? "the Ready button" : "the vote box") + " (" + anchor.rect.size + "), clickable " +
                (bool)strip.GetComponentInParent<GraphicRaycaster>());
        }

        // The game's own button type, so a controller can reach it and it makes the menu's hover and click sounds. It
        // finds the player's input through the locator, which has to be there first. The button shows and hides the
        // hover panel itself. A second press closes the screen the first one opened.
        static void MakeClickable(RectTransform ready)
        {
            strip.AddComponent<MPEventSystemLocator>();
            button = strip.AddComponent<HGButton>();
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = face.Hover;
            var readyButton = ready.GetComponent<MPButton>();
            if (readyButton) button.requiredTopLayer = readyButton.requiredTopLayer;
            button.onClick.AddListener(() =>
            {
                try
                {
                    if (SavesScreen.InLobby) SavesScreen.Close(true);
                    else Menu.OpenFromLobby();
                }
                catch (Exception e) { Plugin.Log.LogError("Opening the saves screen from the lobby failed: " + e); }
            });
        }

        static void Hide()
        {
            lobby = null;
            votePanel = null;
            Ready = null;
            shownKey = null;
            if (strip) UnityEngine.Object.Destroy(strip);
            strip = null;
        }
    }
}
