// What shows while the lobby holds at zero: a line that says who isn't ready, or a bar that climbs to HAHAHA.
// The line sits under the countdown box, or under RainCheck's own strip (LobbyStatus.cs) when that is there, so the two stack instead
// of overlapping. It is a clipped container, so its text never spills outside the box's width.
// The bar is the game's own (HahahaBar.cs) and takes the place of the Lobby title (LobbyPanel.cs). A press puts the title back until
// the next wait. It goes where the line does if the title isn't RainCheck's, and is only scrolling text if a game update takes the
// game's bar away.
using System.Collections.Generic;
using System.Text;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    static class WaitingLine
    {
        const float Speed = 5f;     // pixels per second; the scroll speed lives here
        const float Gap = 6f;       // space between the strip and whatever sits above it
        const float BarGap = 3f;    // the same for the bar, which is taller
        const float ArriveSeconds = 0.2f, Shift = 30f;      // sliding in from the right, like the rest of RainCheck's lobby
        const string Repeat = "HAHAHA";
        static GameObject strip;
        static RectTransform box;
        static RectTransform text;
        static TMPro.TMP_Text label;
        static bool scrolling;      // which of the two the strip was built for
        static bool asBar;          // HAHAHA in the game's own bar
        static CanvasGroup group;
        static float there;         // 0 to 1, how far it has arrived
        static LobbyPanel home;     // whose title it is over, or null under the lobby box
        static LobbyPanel builtFor; // the one there was at the time, even if it couldn't go over that
        static MPButton button;     // the bar itself, over the title
        static bool dismissed;      // pressed, for as long as this wait lasts
        static float unit;          // width of one repeat, so the scroll can loop seamlessly
        static readonly Vector3[] corners = new Vector3[4];

        public static void Show(VoteInfoPanelController panel, VoteController vote)
        {
            if (strip && (scrolling != ReadyWait.ShowHahaha.Value || scrolling && builtFor != LobbyPanel.Current)) Scrap();
            if (dismissed) { Leave(); return; }
            if (!strip) Build(panel);
            if (!strip) return;
            if (!strip.activeSelf) { there = 0f; strip.SetActive(true); HahahaBar.Restart(); }
            Slide(1f);
            bool you;
            var names = Waiting(vote, out you);
            ReadyFlash.Step(asBar && HahahaBar.OnGreenButton);
            if (asBar) HahahaBar.Step(names, you);
            else if (scrolling) text.anchoredPosition = new Vector2(-((Time.unscaledTime * Speed) % unit), 0f);
            else
            {
                string waiting = "Waiting for " + string.Join(", ", names.ToArray());
                if (label.text != waiting) label.text = waiting;
            }
        }

        // Every frame that nobody is waited for.
        public static void Hide()
        {
            dismissed = false;
            Leave();
        }

        // Over the title it slides away and the title comes back under it. The line is gone at once.
        static void Leave()
        {
            ReadyFlash.Step(false);
            if (!strip || !strip.activeSelf) return;
            if (home) Slide(0f); else there = 0f;
            if (there <= 0f) strip.SetActive(false);
        }

        static void Scrap()
        {
            if (home) home.Cover(0f, null);
            Object.Destroy(strip);
            strip = null;
        }

        static void Slide(float to)
        {
            there = Mathf.MoveTowards(there, to, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / ArriveSeconds);
            group.alpha = 1f - (1f - there) * (1f - there) * (1f - there);
            if (!home) { Place(); return; }
            group.blocksRaycasts = group.interactable = to > 0f;
            LobbyPanel.Place((RectTransform)strip.transform, new Vector2(0f, 1f), Shift * (1f - group.alpha), 0f, home.Width, LobbyTitle.Height);
            home.Cover(group.alpha, to > 0f ? button : null);
        }

        // `you`: this screen's own player is one of them.
        static List<string> Waiting(VoteController vote, out bool you)
        {
            you = false;
            var names = new List<string>();
            for (int i = 0; i < vote.GetVoteCount(); i++)
            {
                var v = vote.GetVote(i);
                if (!v.networkUserObject || v.receivedVote) continue;
                var user = v.networkUserObject.GetComponent<NetworkUser>();
                // A < in a name would start a text tag.
                if (user && !string.IsNullOrEmpty(user.userName)) names.Add(user.userName.Replace("<", "").Replace(">", ""));
                if (user && user.isLocalPlayer) you = true;
            }
            if (names.Count == 0) names.Add("everyone");
            return names;
        }

        // Every frame, since RainCheck's strip can appear or go after this one is built. Measured from corners in
        // the shared parent's space, so it holds whatever anchors either uses.
        static void Place()
        {
            if (!box) return;
            var parent = box.parent;
            var above = box;
            var rc = parent.Find(LobbyStatus.StripName) as RectTransform;
            if (rc && rc.gameObject.activeInHierarchy) above = rc;
            above.GetWorldCorners(corners);
            float bottom = Mathf.Min(parent.InverseTransformPoint(corners[0]).y, parent.InverseTransformPoint(corners[2]).y);
            box.GetWorldCorners(corners);
            Vector3 a = parent.InverseTransformPoint(corners[0]), b = parent.InverseTransformPoint(corners[2]);
            var rt = (RectTransform)strip.transform;
            float left = Mathf.Min(a.x, b.x), width = Mathf.Abs(b.x - a.x);
            rt.localPosition = new Vector3(left + rt.pivot.x * width + Shift * (1f - group.alpha), bottom - (asBar ? BarGap : Gap), 0f);
        }

        static void Build(VoteInfoPanelController panel)
        {
            // The green box is the whole vote panel; the timer panel is only its clock on the right.
            box = panel.transform as RectTransform;
            if (!box || !panel.timerLabel) return;
            scrolling = ReadyWait.ShowHahaha.Value;
            builtFor = LobbyPanel.Current;
            home = scrolling ? builtFor : null;
            if (home && BuildOver()) return;
            home = null;

            var go = new GameObject("RainCheckWaitingLine", typeof(RectTransform), typeof(CanvasGroup), typeof(LayoutElement));
            go.SetActive(false);
            go.layer = box.gameObject.layer;
            group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            go.GetComponent<LayoutElement>().ignoreLayout = true;   // the panel's layout must not move it
            var rt = (RectTransform)go.transform;
            rt.SetParent(box.parent, false);
            rt.anchorMin = box.anchorMin;
            rt.anchorMax = box.anchorMax;
            rt.pivot = new Vector2(box.pivot.x, 1f);
            Vector2 size = box.rect.size;
            rt.sizeDelta = size;
            rt.anchoredPosition = box.anchoredPosition + new Vector2(0f, -(size.y * box.pivot.y + Gap));

            float tall = scrolling ? HahahaBar.Build(rt, size.x, 0f) : 0f;
            asBar = tall > 0f;
            if (asBar)
            {
                rt.sizeDelta = new Vector2(size.x, tall);
                strip = go;
                return;
            }

            go.AddComponent<RectMask2D>();
            // A copy of the countdown label keeps the game's font and size. The copy lives on the strip,
            // so hiding the clock's own panel does not hide it.
            var copy = Object.Instantiate(panel.timerLabel.gameObject, rt, false);
            copy.name = "RainCheckWaitingText";
            copy.SetActive(true);
            label = copy.GetComponent<TMPro.TMP_Text>();
            label.enableWordWrapping = false;
            text = (RectTransform)copy.transform;
            if (scrolling) FillHahaha(size.x); else FillWaiting();
            strip = go;
        }

        // False when the game has no such bar any more, or a game update broke this. It is only tried once for each title.
        static bool BuildOver()
        {
            var back = LobbyPanel.Box(home.transform, "RainCheckHahaha", Color.clear);
            back.gameObject.SetActive(false);
            try
            {
                if (Fill(back)) return true;
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogError("HAHAHA could not go over the Lobby title, so it goes under Ready: " + e);
            }
            Object.Destroy(back.gameObject);
            return false;
        }

        // The bar as big as the title, and one button.
        static bool Fill(Image back)
        {
            var go = back.gameObject;
            back.raycastTarget = true;
            group = go.AddComponent<CanvasGroup>();
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            LobbyPanel.Place(back.rectTransform, new Vector2(0f, 1f), 0f, 0f, home.Width, LobbyTitle.Height);
            asBar = HahahaBar.Build(back.rectTransform, home.Width, LobbyTitle.Height) > 0f;
            if (!asBar) return false;

            var hover = LobbyPanel.Box(go.transform, "Hover", new Color(1f, 1f, 1f, 0.1f));
            LobbyPanel.Place(hover.rectTransform, new Vector2(0f, 1f), 0f, 0f, home.Width, LobbyTitle.Height);
            hover.gameObject.SetActive(false);
            // The game's button can't be set up on something switched off. It finds the player's input through the locator, which has to be
            // there first.
            go.SetActive(true);
            go.AddComponent<MPEventSystemLocator>();
            var made = go.AddComponent<HGButton>();
            made.transition = Selectable.Transition.None;
            made.hoverHighlightGameObject = hover.gameObject;
            made.requiredTopLayer = home.Bar.requiredTopLayer;
            LobbyPanel.OnClick(made, () => dismissed = true);
            go.SetActive(false);
            button = made;
            strip = go;
            return true;
        }

        static void FillHahaha(float width)
        {
            label.overflowMode = TMPro.TextOverflowModes.Overflow;
            label.alignment = TMPro.TextAlignmentOptions.Left;
            unit = label.GetPreferredValues(Repeat).x;
            if (unit < 1f) unit = 100f;
            int count = Mathf.CeilToInt(width / unit) + 3;
            var sb = new StringBuilder();
            for (int i = 0; i < count; i++) sb.Append(Repeat);
            label.text = sb.ToString();
            text.anchorMin = new Vector2(0f, 0f);
            text.anchorMax = new Vector2(0f, 1f);
            text.pivot = new Vector2(0f, 0.5f);
            text.sizeDelta = new Vector2(unit * count, 0f);
        }

        // Names that don't fit shrink a little, then end in dots.
        static void FillWaiting()
        {
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.5f;
            text.anchorMin = Vector2.zero;
            text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(8f, 0f);
            text.offsetMax = new Vector2(-8f, 0f);
        }
    }
}
