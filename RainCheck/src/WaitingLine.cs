// The line shown while the lobby holds at zero: who isn't ready, or a bar that climbs to HAHAHA. It sits under the countdown box, or
// under RainCheck's own strip (LobbyStatus.cs) when that is there, so the two stack instead of overlapping.
// It is a clipped container, so its text never spills outside the box's width. The bar is the game's own (HahahaBar.cs), and
// only scrolling text if a game update takes that away. It goes in place of the Lobby title when that is RainCheck's (AfkPanel.cs).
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
        static AfkPanel afk;        // null when it couldn't be made
        static LobbyPanel afkFor;   // the title it was made for, or that it was tried with
        static RectTransform box;
        static RectTransform text;
        static TMPro.TMP_Text label;
        static bool scrolling;      // which of the two the strip was built for
        static bool asBar;          // HAHAHA in the game's own bar
        static CanvasGroup group;
        static float there;         // 0 to 1, how far it has arrived
        static float unit;          // width of one repeat, so the scroll can loop seamlessly
        static readonly Vector3[] corners = new Vector3[4];

        public static void Show(VoteInfoPanelController panel, VoteController vote)
        {
            bool you;
            var names = Waiting(vote, out you);
            if (ReadyWait.ShowHahaha.Value && LobbyPanel.Current)
            {
                if (afkFor != LobbyPanel.Current || afk != null && !afk.Here)
                {
                    afkFor = LobbyPanel.Current;
                    afk = AfkPanel.Create(afkFor);
                }
                if (afk != null)
                {
                    if (strip) strip.SetActive(false);
                    afk.Step(names, you);
                    return;
                }
            }
            if (afk != null && afk.Here) afk.Step(null, false);
            if (strip && scrolling != ReadyWait.ShowHahaha.Value) { Object.Destroy(strip); strip = null; }
            if (!strip) Build(panel);
            if (!strip) return;
            if (!strip.activeSelf) { there = 0f; strip.SetActive(true); HahahaBar.Restart(); }
            there = Mathf.Min(1f, there + Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / ArriveSeconds);
            group.alpha = 1f - (1f - there) * (1f - there) * (1f - there);
            Place();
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
            if (strip) strip.SetActive(false);
            if (afk != null && afk.Here) afk.Step(null, false);
            else ReadyFlash.Step(false);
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

            float tall = scrolling ? HahahaBar.Build(rt, size.x, false) : 0f;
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
