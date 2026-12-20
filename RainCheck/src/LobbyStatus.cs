// A strip under the lobby's vote box (the green box under Ready that shows who is ready) saying what starting the
// run will do: load the save that was picked, continue the last run through Auto Resume, or start fresh.
// Clicking it opens the saves screen, to pick another save or start fresh.
// Only the host runs RainCheck, so only the host sees it; chat already tells everyone when a save is picked.
// It is drawn like the vote box above it, a solid border round a panel, and its text copies the Ready button's font
// and drop shadow, so it reads as part of the lobby rather than a pasted-on bar.
using System;
using System.Linq;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace RainCheck
{
    static class LobbyStatus
    {
        // Tune the colours here. A save that will load is orange throughout; a fresh run is the lobby's dark grey.
        static readonly Color SaveBorder = new Color(1f, 0.55f, 0f, 1f);
        static readonly Color SavePanel = new Color(0.45f, 0.24f, 0.02f, 0.96f);
        static readonly Color SaveTitle = new Color(1f, 0.86f, 0.62f, 1f);
        static readonly Color SaveDetail = Color.white;
        static readonly Color FreshBorder = new Color(0.42f, 0.45f, 0.5f, 1f);
        static readonly Color FreshPanel = new Color(0.1f, 0.11f, 0.12f, 0.92f);
        static readonly Color FreshTitle = new Color(0.9f, 0.92f, 0.95f, 1f);
        static readonly Color FreshDetail = new Color(0.62f, 0.66f, 0.71f, 1f);
        // The panel while the pointer or a controller is on the strip.
        static readonly Color SaveHover = new Color(0.68f, 0.37f, 0.03f, 1f);
        static readonly Color FreshHover = new Color(0.22f, 0.25f, 0.29f, 1f);
        static readonly Color ShadowColour = new Color(0f, 0f, 0f, 0.85f);  // drop shadow behind the text
        const float ShadowOffset = 0.035f;  // how far the shadow sits down and right, as a share of the strip's height
        const float Gap = 6f;       // the same gap HostReady leaves, so the stacked strips look even

        static CharacterSelectController lobby;
        static VoteInfoPanelController votePanel;
        static float nextVoteLookup;
        static float nextLookup;
        static GameObject strip;
        static HGButton button;
        static Image border, panel, hover;
        static TextMeshProUGUI label, shadow;
        static string title, detail;
        static Color titleColour, detailColour;
        static float shownHeight;
        static string shownKey;
        static bool disabled;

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
            if (!NetworkServer.active || Run.instance || !pgc) { Hide(); return; }
            if (!lobby)
            {
                if (Time.unscaledTime < nextLookup) return;
                nextLookup = Time.unscaledTime + 1f;
                lobby = UnityEngine.Object.FindObjectOfType<CharacterSelectController>();
                if (!lobby) return;
                Store.Warm(!RoR2Application.isInSinglePlayer);
            }
            // A fraction of a second. The strip needs the saves for Auto Resume, and opens the screen that shows them.
            if (Store.Warming && !strip) return;
            var ready = Traverse.Create(lobby).Field("readyButton").GetValue<MPButton>();
            if (!ready) return;
            var readyRt = (RectTransform)ready.transform;
            if (!votePanel && Time.unscaledTime >= nextVoteLookup)
            {
                nextVoteLookup = Time.unscaledTime + 1f;
                votePanel = UnityEngine.Object.FindObjectsOfType<VoteInfoPanelController>()
                    .FirstOrDefault(v => v.voteController && v.voteController.GetComponent<PreGameController>());
            }
            // Under the vote box when there is one; under Ready otherwise. HostReady puts its HAHAHA strip under this one.
            var anchor = votePanel ? (RectTransform)votePanel.transform : readyRt;
            if (!strip || strip.transform.parent != anchor.parent) Build(anchor, readyRt);

            // What starting the run does, worked out only when something it depends on changes: Store.List reads the
            // save folder, which is too slow for every frame.
            string mode = GameModeCatalog.GetGameModeName(pgc.gameModeIndex);
            bool multi = !RoR2Application.isInSinglePlayer;
            string other = OtherSaveMod.LoadingNow();
            string key = other + "|" + OtherSaveMod.BlockedBy + "|" + (Loader.Session != null ? Loader.Session.Id : "-") + "|" + Loader.AutoResumes + "|" + Loader.FreshOnce + "|" + mode + "|" + multi + "|" + Store.Changes;
            if (key != shownKey)
            {
                shownKey = key;
                Show(mode, other);
            }
            Place(anchor, anchor != readyRt);
            // Otherwise a controller can wander from a menu onto the strip behind it.
            button.interactable = !PauseManager.PauseScreenIsOpen();
        }

        // "Loading Save" over "Stage 22 · Wetland Aspect · 2:41:00", and the same for Auto Resume. A fresh run says
        // why there is nothing to load.
        static void Show(string mode, string other)
        {
            // Another mod's save goes first, so RainCheck's pick is not what starting the run will load.
            SaveFile f = other == null ? Loader.Session : null;
            if (f != null) title = "Loading Save";
            else if (other == null && !Loader.FreshOnce)
            {
                f = Loader.Resumable(mode);
                if (f != null) title = "Continuing Last Run";
            }
            bool loading = f != null;
            if (OtherSaveMod.Blocked)
            {
                title = "RainCheck Saving Off";
                detail = "Can't work with this " + OtherSaveMod.BlockedBy;
            }
            else if (other != null)
            {
                title = other + " Will Load";
                detail = Loader.Session != null ? "RainCheck's pick is skipped" : "Its save was picked";
            }
            else if (loading) detail = Names.Stage(f) + Names.Sep + Names.Place(f) + Names.Sep + Names.Clock(f.Run.Stopwatch);
            else
            {
                title = "Fresh Run";
                detail = Loader.FreshOnce ? "Next run only" + Names.Sep + "Auto Resume stays on"
                    : Loader.AutoResumes ? "No save picked or run to continue"
                    : "No save picked" + Names.Sep + (Plugin.AutoResume.Value ? "Auto Resume off beside " + OtherSaveMod.Name : "Auto Resume off");
            }
            border.color = loading ? SaveBorder : FreshBorder;
            panel.color = loading ? SavePanel : FreshPanel;
            hover.color = loading ? SaveHover : FreshHover;
            titleColour = loading ? SaveTitle : FreshTitle;
            detailColour = loading ? SaveDetail : FreshDetail;
            shownHeight = -1f;      // redraw the text at the current size
            Plugin.Log.LogInfo("Lobby: " + title + " (" + detail + ")");
        }

        // Under the anchor and as wide as it: as tall as the vote box, or a little over half the Ready button.
        static void Place(RectTransform anchor, bool isVoteBox)
        {
            // Measured in the parent's space from the anchor's corners, so it holds whatever anchors that uses.
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            var parent = anchor.parent;
            Vector3 a = parent.InverseTransformPoint(corners[0]), b = parent.InverseTransformPoint(corners[2]);
            float h = Mathf.Abs(b.y - a.y);
            float width = Mathf.Abs(b.x - a.x), height = Mathf.Max(40f, isVoteBox ? h : h * 0.7f);
            var rt = (RectTransform)strip.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.localPosition = new Vector3((a.x + b.x) / 2f, Mathf.Min(a.y, b.y) - Gap, 0f);
            if (Mathf.Abs(height - shownHeight) > 0.5f) Draw(height);
        }

        // Border width and text sizes follow the strip's height, so the HUD scale setting keeps it in proportion.
        static void Draw(float height)
        {
            shownHeight = height;
            float edge = Mathf.Max(2f, Mathf.Round(height * 0.055f));
            foreach (var prt in new[] { panel.rectTransform, hover.rectTransform })
            {
                prt.offsetMin = new Vector2(edge, edge);
                prt.offsetMax = new Vector2(-edge, -edge);
            }
            // Text sizes: the title is this share of the strip's height, the detail line this share of the title.
            label.fontSize = height * 0.4f;
            label.text = "<color=#" + ColorUtility.ToHtmlStringRGB(titleColour) + ">" + title + "</color>\n" +
                         "<size=75%><color=#" + ColorUtility.ToHtmlStringRGB(detailColour) + ">" + detail + "</color></size>";
            // The same text in the shadow colour, nudged down and right behind the label.
            shadow.fontSize = label.fontSize;
            shadow.text = title + "\n<size=75%>" + detail + "</size>";
            float drop = Mathf.Max(1.5f, height * ShadowOffset);
            var srt = shadow.rectTransform;
            srt.offsetMin = label.rectTransform.offsetMin + new Vector2(drop, -drop);
            srt.offsetMax = label.rectTransform.offsetMax + new Vector2(drop, -drop);
        }

        // Named so HostReady can find it and put its HAHAHA strip underneath.
        static void Build(RectTransform anchor, RectTransform ready)
        {
            if (strip) UnityEngine.Object.Destroy(strip);
            shownKey = null;
            shownHeight = -1f;
            strip = new GameObject("RainCheckLobbyStatus", typeof(RectTransform));
            strip.transform.SetParent(anchor.parent, false);
            strip.AddComponent<LayoutElement>().ignoreLayout = true;
            border = strip.AddComponent<Image>();
            border.raycastTarget = true;    // the border image spans the whole strip, so it takes the clicks
            panel = Child(strip.transform, "Panel").gameObject.AddComponent<Image>();
            panel.raycastTarget = false;
            hover = Child(strip.transform, "Hover").gameObject.AddComponent<Image>();
            hover.raycastTarget = false;
            hover.gameObject.SetActive(false);
            MakeClickable(ready);

            // The shadow is made first, so it draws behind the label.
            var readyText = ready.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.font);
            shadow = MakeText("Shadow", readyText);
            shadow.color = ShadowColour;
            label = MakeText("Text", readyText);
            Plugin.Log.LogInfo("Lobby: save indicator built under " + (anchor == ready ? "the Ready button" : "the vote box") + " (" + anchor.rect.size + "), clickable " +
                (bool)strip.GetComponentInParent<GraphicRaycaster>());
        }

        // The game's own button type, so a controller can reach it and it makes the menu's hover and click sounds. It
        // finds the player's input through the locator, which has to be there first. The button shows and hides the
        // hover panel itself.
        static void MakeClickable(RectTransform ready)
        {
            strip.AddComponent<MPEventSystemLocator>();
            button = strip.AddComponent<HGButton>();
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = hover.gameObject;
            var readyButton = ready.GetComponent<MPButton>();
            if (readyButton) button.requiredTopLayer = readyButton.requiredTopLayer;
            button.onClick.AddListener(() =>
            {
                try { Menu.OpenFromLobby(); }
                catch (Exception e) { Plugin.Log.LogError("Opening the saves screen from the lobby failed: " + e); }
            });
        }

        // The Ready label's font and material, so the strip's text matches the lobby's.
        static TextMeshProUGUI MakeText(string name, TMP_Text like)
        {
            var trt = Child(strip.transform, name);
            trt.offsetMin = new Vector2(12f, 4f);
            trt.offsetMax = new Vector2(-12f, -4f);
            var t = trt.gameObject.AddComponent<TextMeshProUGUI>();
            if (like)
            {
                t.font = like.font;
                t.fontSharedMaterial = like.fontSharedMaterial;
            }
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            t.enableAutoSizing = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.lineSpacing = -8f;
            t.raycastTarget = false;
            return t;
        }

        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Hide()
        {
            lobby = null;
            votePanel = null;
            shownKey = null;
            if (strip) UnityEngine.Object.Destroy(strip);
            strip = null;
        }
    }
}
