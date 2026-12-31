// A strip under the lobby's vote box (the green box under Ready that shows who is ready), titled RainCheck, saying on its second
// line what starting the run will do: load the save that was picked, continue the last run through Auto Resume, or start
// fresh. It opens and closes the saves screen, so the menu always has the same name in the same place.
// Only the host runs RainCheck, so only the host sees it; chat already tells everyone when a save is picked.
// It has the Ready button's shape, and its text copies the Ready button's font and drop shadow, so it reads as part of the
// lobby rather than a pasted-on bar.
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
        // Tune the colours here. A save that will load is RainCheck's teal; a new run is the lobby's dark grey.
        static readonly Color FreshBorder = new Color(0.42f, 0.45f, 0.5f, 1f);
        static readonly Color FreshPanel = new Color(0.1f, 0.11f, 0.12f, 0.92f);
        static readonly Color FreshHover = new Color(0.22f, 0.25f, 0.29f, 1f);     // while the pointer or a controller is on it
        static readonly Color FreshDetail = new Color(0.62f, 0.66f, 0.71f, 1f);
        static readonly Color OpenBorder = Color.white;                            // while the saves screen is open
        static readonly Color ShadowColour = new Color(0f, 0f, 0f, 0.85f);        // drop shadow behind the text
        const float ShadowOffset = 0.035f;  // how far the shadow sits down and right, as a share of the strip's height
        const float CutShare = 0.22f;       // how far each cut corner reaches, as a share of the strip's height
        const float Gap = 6f;       // the same gap WaitingLine leaves, so the two look even
        public const string StripName = "RainCheckLobbyStatus";    // HostReady looks for it by this name too, so it stays

        static CharacterSelectController lobby;
        static VoteInfoPanelController votePanel;
        static float nextVoteLookup;
        static float nextLookup;
        static float opened;        // when the lobby was found
        static GameObject strip;
        static HGButton button;
        static Image border, panel, hover;
        static RectTransform titleArea, detailView, detailMoving;
        static TextMeshProUGUI title, titleShadow, detail, detailShadow;
        static Color fill, edge, glow, detailColour;
        static float shownHeight;
        static string shownKey;
        static bool shownOpen, disabled;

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
            if (SavesScreen.InLobby != shownOpen) Colour();
            Place(anchor, anchor != readyRt);
            // Otherwise a controller can wander from a menu onto the strip behind it.
            button.interactable = !PauseManager.PauseScreenIsOpen();
        }

        // "RainCheck" over "Loads Stage 22 · Wetland Aspect · 2:41:00", or "New Run" and why there is nothing to load.
        static void Show(string mode, string other)
        {
            // Another mod's save goes first, so RainCheck's pick is not what starting the run will load.
            SaveFile f = other == null ? Loader.Session : null;
            string verb = "Loads ";
            if (f == null && other == null && !Loader.FreshOnce)
            {
                f = Loader.Resumable(mode);
                verb = "Continues ";
            }
            bool loading = f != null;
            string text;
            detailColour = FreshDetail;
            if (OtherSaveMod.Blocked)
            {
                text = "Saving Off" + Names.Sep + "Can't work with this " + OtherSaveMod.BlockedBy;
                detailColour = Ui.Problem;
            }
            else if (other != null) text = other + " Will Load" + (Loader.Session != null ? Names.Sep + "RainCheck's pick is skipped" : "");
            else if (loading)
            {
                text = verb + Names.Stage(f) + Names.Sep + Names.Place(f) + Names.Sep + Names.Clock(f.Run.Stopwatch);
                detailColour = Ui.Accent;
            }
            else text = "New Run" + (Loader.FreshOnce ? Names.Sep + "Auto Resume skipped once"
                : Loader.AutoResumes ? Names.Sep + "No run to continue"
                : Plugin.AutoResume.Value ? Names.Sep + "Auto Resume off beside " + OtherSaveMod.Name : "");
            fill = loading ? Ui.ChosenFill : FreshPanel;
            edge = loading ? Ui.ChosenEdge : FreshBorder;
            glow = loading ? Ui.ChosenHover : FreshHover;
            detail.text = text;
            detailShadow.text = text;
            detail.color = detailColour;
            Colour();
            Plugin.Log.LogInfo("Lobby: " + text);
        }

        // The outline turns white while the saves screen is open, so the strip reads as the button that closes it.
        static void Colour()
        {
            shownOpen = SavesScreen.InLobby;
            border.color = shownOpen ? OpenBorder : edge;
            panel.color = fill;
            hover.color = glow;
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
            float width = Mathf.Abs(b.x - a.x), height = Mathf.Max(44f, isVoteBox ? h : h * 0.7f);
            var rt = (RectTransform)strip.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.localPosition = new Vector3((a.x + b.x) / 2f, Mathf.Min(a.y, b.y) - Gap, 0f);
            if (Mathf.Abs(height - shownHeight) > 0.5f) Draw(height);
        }

        // Outline, cuts and text sizes follow the strip's height, so the HUD scale setting keeps it in proportion.
        static void Draw(float height)
        {
            shownHeight = height;
            float rim = Mathf.Max(2f, Mathf.Round(height * 0.055f)), cut = Mathf.Round(height * CutShare);
            border.pixelsPerUnitMultiplier = Shape.CutPixels / cut;
            float inner = cut - rim * (2f - Mathf.Sqrt(2f));
            foreach (var image in new[] { panel, hover })
            {
                image.pixelsPerUnitMultiplier = Shape.CutPixels / inner;
                image.rectTransform.offsetMin = new Vector2(rim, rim);
                image.rectTransform.offsetMax = new Vector2(-rim, -rim);
            }
            // The title takes the top half and the second line the bottom, inside the cut corners.
            float side = cut * 0.6f + 4f, split = height * 0.52f;
            Fit(titleArea, side, height - split, -side, -2f);
            Fit(detailView, side, rim + 1f, -side, -(split - 3f));
            title.fontSize = titleShadow.fontSize = height * 0.37f;
            detail.fontSize = detailShadow.fontSize = height * 0.29f;
            float drop = Mathf.Max(1.5f, height * ShadowOffset);
            Nudge(titleShadow, drop);
            Nudge(detailShadow, drop);
        }

        static void Fit(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        // The shadow is the same text nudged down and right behind its label.
        static void Nudge(TMP_Text shadow, float drop)
        {
            shadow.rectTransform.offsetMin = new Vector2(drop, -drop);
            shadow.rectTransform.offsetMax = new Vector2(drop, -drop);
        }

        static void Build(RectTransform anchor, RectTransform ready)
        {
            if (strip) UnityEngine.Object.Destroy(strip);
            shownKey = null;
            shownHeight = -1f;
            strip = new GameObject(StripName, typeof(RectTransform));
            strip.transform.SetParent(anchor.parent, false);
            strip.AddComponent<LayoutElement>().ignoreLayout = true;
            border = Shaped(strip);
            border.raycastTarget = true;    // the border image spans the whole strip, so it takes the clicks
            panel = Shaped(Child(strip.transform, "Panel").gameObject);
            hover = Shaped(Child(strip.transform, "Hover").gameObject);
            hover.gameObject.SetActive(false);
            MakeClickable(ready);

            var readyText = ready.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.font);
            titleArea = Child(strip.transform, "Title");
            // The shadow is made first, so it draws behind the label.
            titleShadow = MakeText(titleArea, "Shadow", readyText, ShadowColour);
            title = MakeText(titleArea, "Text", readyText, Color.white);
            titleShadow.text = title.text = "RainCheck";

            // The second line scrolls when it is too long, rather than shrinking to a size that can't be read.
            detailView = Child(strip.transform, "Detail");
            detailView.gameObject.AddComponent<RectMask2D>();
            detailMoving = Child(detailView, "Moving");
            detailMoving.anchorMin = new Vector2(0f, 0f);
            detailMoving.anchorMax = new Vector2(0f, 1f);
            detailMoving.pivot = new Vector2(0f, 0.5f);
            detailShadow = MakeText(detailMoving, "Shadow", readyText, ShadowColour);
            detail = MakeText(detailMoving, "Text", readyText, FreshDetail);
            var marquee = detailView.gameObject.AddComponent<Marquee>();
            marquee.Moving = detailMoving;
            marquee.Words = detail;
            Plugin.Log.LogInfo("Lobby: save indicator built under " + (anchor == ready ? "the Ready button" : "the vote box") + " (" + anchor.rect.size + "), clickable " +
                (bool)strip.GetComponentInParent<GraphicRaycaster>());
        }

        static Image Shaped(GameObject go)
        {
            var image = go.AddComponent<Image>();
            image.sprite = Shape.Sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        // The game's own button type, so a controller can reach it and it makes the menu's hover and click sounds. It
        // finds the player's input through the locator, which has to be there first. The button shows and hides the
        // hover panel itself. A second press closes the screen the first one opened.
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
                try
                {
                    if (SavesScreen.InLobby) SavesScreen.Close(true);
                    else Menu.OpenFromLobby();
                }
                catch (Exception e) { Plugin.Log.LogError("Opening the saves screen from the lobby failed: " + e); }
            });
        }

        // The Ready label's font and material, so the strip's text matches the lobby's.
        static TextMeshProUGUI MakeText(RectTransform parent, string name, TMP_Text like, Color colour)
        {
            var t = Child(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            if (like)
            {
                t.font = like.font;
                t.fontSharedMaterial = like.fontSharedMaterial;
            }
            t.color = colour;
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            t.enableAutoSizing = false;
            t.overflowMode = TextOverflowModes.Overflow;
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
            Ready = null;
            shownKey = null;
            if (strip) UnityEngine.Object.Destroy(strip);
            strip = null;
        }
    }
}
