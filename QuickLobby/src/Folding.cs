// The sections below the Lobby title, Difficulty, Expansions, Artifacts and Karma, each folding down to its title. An arrow in
// the title does it by hand, which is kept for the next lobby. Opening the box under Lobby folds them by itself, from the bottom
// up and only as many as it takes for the rest to fit, and closing it opens those again.
using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    class Folding
    {
        // Tune the arrows here.
        static readonly Color ArrowHover = new Color(1f, 1f, 1f, 0.18f);
        const float ArrowSize = 24f, ButtonSize = 42f;

        const float FillingSeconds = 3f;    // the game fills the sections over the first frames of a lobby

        class Section
        {
            public RuleCategoryController Rules;
            public RectTransform Title;
            public TMP_Text Words;
            public VerticalLayoutGroup Layout;
            public LayoutElement Hold;          // the height while folded or moving. Off while open, so the game's own holds
            public RectMask2D Cut;
            public Arrow Arrow;
            public Glide Open;                  // 1 open, 0 folded
            public bool ByHand, ByItself, KeptOpen, Counted;

            public bool Folded { get { return ByHand || ByItself; } }
            public bool Shown { get { return Rules && Rules.gameObject.activeSelf; } }
            public string Name { get { return Rules.categoryHeaderLanguageController.token; } }
            public float Full { get { return Mathf.Max(Layout.preferredHeight, LobbyTitle.Height); } }
        }

        readonly RuleBookViewer rules;
        readonly ScrollRect scroll;
        readonly MPButton template;
        readonly List<Section> sections = new List<Section>();
        readonly HashSet<Transform> known = new HashSet<Transform>();
        readonly float start = Time.unscaledTime;
        Section follow;                 // one being opened by hand, which is scrolled into view
        float room;
        bool boxOpen;

        public bool Moving { get; private set; }

        public Folding(RuleBookViewer rules, MPButton template)
        {
            this.rules = rules;
            this.template = template;
            scroll = rules.GetComponentInChildren<ScrollRect>();
            Canvas.willRenderCanvases += Follow;
        }

        // When the box under Lobby goes to another height, which leaves this much room. Not again while it stays there, so a new
        // game mode that brings other artifacts doesn't fold anything on its own.
        public void Decide(bool boxOpen, float room, float seconds, float wait)
        {
            this.boxOpen = boxOpen;
            this.room = room;
            foreach (var s in sections)
            {
                s.ByItself = false;
                if (!boxOpen) s.KeptOpen = false;
            }
            // Never the first, Difficulty.
            if (boxOpen)
                for (int i = sections.Count - 1; i > 0 && Needed() > room; i--)
                    if (sections[i].Shown && !sections[i].ByHand && !sections[i].KeptOpen) sections[i].ByItself = true;
            foreach (var s in sections) Go(s, seconds, wait);
        }

        float Needed()
        {
            float sum = 0f;
            foreach (var s in sections) if (s.Shown) sum += s.Folded ? LobbyTitle.Height : s.Full;
            return sum;
        }

        static void Go(Section s, float seconds, float wait)
        {
            float to = s.Folded ? 0f : 1f;
            if (s.Open.Target != to) s.Open.To(to, seconds, wait);
        }

        void Press(Section s)
        {
            bool open = s.Folded;
            s.ByItself = false;
            s.ByHand = !open;
            s.KeptOpen = open && boxOpen;
            Remembered.KeepFolded(s.Name, s.ByHand);
            follow = open ? s : null;
            Go(s, open ? PushDown.BoxSeconds : PushDown.BoxSeconds / Cascade.CloseSpeed, 0f);
        }

        public void Step()
        {
            int before = sections.Count;
            foreach (Transform child in rules.categoryContainer)
            {
                if (!child.gameObject.activeSelf || known.Contains(child)) continue;
                var made = child.GetComponent<RuleCategoryController>();
                // It has no name until the game has filled it.
                if (!made || string.IsNullOrEmpty(made.categoryHeaderLanguageController.token)) continue;
                known.Add(child);
                Add(made);
            }
            if (boxOpen && (sections.Count != before || Time.unscaledTime - start < FillingSeconds)) Decide(true, room, PushDown.BoxSeconds, 0f);

            Moving = false;
            foreach (var s in sections)
            {
                if (!s.Rules) continue;
                s.Open.Step(Cascade.Step);
                Moving |= s.Open.Moving;
                Apply(s);
                s.Arrow.Step(!s.Folded);
                Count(s);
            }
        }

        void Add(RuleCategoryController made)
        {
            var edit = made.editCategoryButtonObject ? made.editCategoryButtonObject.GetComponent<MPButton>() : null;
            var s = new Section
            {
                Rules = made,
                Title = (RectTransform)made.transform.Find("Header"),
                Words = made.categoryHeaderLanguageController.GetComponent<TMP_Text>(),
                Layout = made.GetComponent<VerticalLayoutGroup>()
            };
            s.Title.GetComponent<LayoutElement>().minHeight = LobbyTitle.Height;    // or the game squeezes the title first
            s.Hold = made.gameObject.AddComponent<LayoutElement>();
            s.Hold.layoutPriority = 2;
            s.Hold.enabled = false;
            s.Cut = made.GetComponent<RectMask2D>();
            if (!s.Cut) s.Cut = made.gameObject.AddComponent<RectMask2D>();
            s.Cut.enabled = false;

            // Over the game's edit button, which fills the whole title.
            float inset = (LobbyTitle.Height - ButtonSize) / 2f;
            var area = LobbyPanel.Box(s.Title, "QuickLobby Fold", Color.clear);
            area.raycastTarget = true;
            LobbyPanel.Place(area.rectTransform, new Vector2(1f, 1f), 0f, inset, ButtonSize, ButtonSize);
            area.rectTransform.anchorMin = area.rectTransform.anchorMax = Vector2.one;
            area.rectTransform.anchoredPosition = new Vector2(-inset, -inset);
            var hover = LobbyPanel.Box(area.transform, "Hover", ArrowHover);
            LobbyPanel.Place(hover.rectTransform, new Vector2(0f, 1f), 0f, 0f, ButtonSize, ButtonSize);
            hover.gameObject.SetActive(false);
            area.gameObject.AddComponent<MPEventSystemLocator>();
            var button = area.gameObject.AddComponent<HGButton>();
            button.targetGraphic = area;        // it finds this itself only once it is switched on, and the section may not be yet
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = hover.gameObject;
            button.requiredTopLayer = edit ? edit.requiredTopLayer : template.requiredTopLayer;
            LobbyPanel.OnClick(button, () => Press(s));

            if (edit) Beside.Link(edit, button);

            s.ByHand = Remembered.IsFolded(s.Name);
            s.Open = new Glide(s.ByHand ? 0f : 1f);
            s.Arrow = new Arrow(area.transform, (ButtonSize - ArrowSize) / 2f, (ButtonSize - ArrowSize) / 2f, ArrowSize, Color.white, !s.ByHand);
            sections.Add(s);
        }

        static void Apply(Section s)
        {
            bool still = !s.Open.Moving;
            float open = s.Open.Value;
            if (s.Hold.enabled != (!still || open < 1f))
            {
                s.Hold.enabled = !s.Hold.enabled;
                if (!s.Hold.enabled) Contents(s, 1f);
            }
            // Only while it moves: the list Edit opens beside the column could be cut too.
            if (s.Cut.enabled == still) s.Cut.enabled = !still;
            if (!s.Hold.enabled) return;
            s.Hold.minHeight = s.Hold.preferredHeight = LobbyTitle.Height + (s.Full - LobbyTitle.Height) * open;
            Contents(s, Mathf.Clamp01(open * 1.5f));
        }

        // Everything under the title. The game makes some of it anew, such as the line that says there are no artifacts.
        static void Contents(Section s, float alpha)
        {
            bool usable = alpha >= 1f;
            foreach (Transform part in s.Rules.transform)
            {
                if (part == s.Title) continue;
                var group = part.GetComponent<CanvasGroup>();
                if (!group) group = part.gameObject.AddComponent<CanvasGroup>();
                group.alpha = alpha;
                group.blocksRaycasts = group.interactable = usable;     // a controller would walk into them
            }
        }

        // A folded Artifacts says how many are on, which is otherwise only seen in what is folded away.
        static void Count(Section s)
        {
            bool count = s.Folded && s.Name == "RULE_HEADER_ARTIFACTS";
            if (!count && !s.Counted) return;
            int on = 0;
            if (count && PreGameController.instance)
                foreach (var choice in PreGameController.instance.readOnlyRuleBook.choices)
                    if (choice != null && choice.artifactIndex != ArtifactIndex.None) on++;
            s.Counted = count;
            string text = Language.GetString(s.Name) + (on > 0 ? " (" + on + ")" : "");
            if (s.Words.text != text) s.Words.text = text;
        }

        // Just before drawing, when its place is known. Its title stays in sight if it can't all be.
        void Follow()
        {
            if (follow == null || !scroll) return;
            if (!follow.Rules) { follow = null; return; }
            var section = (RectTransform)follow.Rules.transform;
            float top = -(section.anchoredPosition.y + section.rect.height * (1f - section.pivot.y));
            float view = scroll.viewport.rect.height, at = scroll.content.anchoredPosition.y;
            float to = Mathf.Min(Mathf.Max(at, top + section.rect.height - view), top);
            to = Mathf.Clamp(to, 0f, Mathf.Max(0f, scroll.content.rect.height - view));
            if (Mathf.Abs(to - at) > 0.1f) scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, to);
            if (!follow.Open.Moving) follow = null;
        }

        public void LetGo() { Canvas.willRenderCanvases -= Follow; }

        public void Remove()
        {
            LetGo();
            foreach (var s in sections)
            {
                if (!s.Rules) continue;
                Contents(s, 1f);
                Object.Destroy(s.Hold);
                Object.Destroy(s.Cut);
                foreach (var link in s.Title.GetComponentsInChildren<Beside>(true)) Object.Destroy(link);
                var fold = s.Title.Find("QuickLobby Fold");
                if (fold) Object.Destroy(fold.gameObject);
            }
        }
    }
}
