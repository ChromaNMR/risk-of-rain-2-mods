// The sections below the Lobby title, Difficulty, Expansions, Artifacts and Karma, each folding down to its title. An arrow in
// the title does it by hand, which is kept for the next lobby. Opening the box under Lobby folds them by itself, from the bottom
// up and only as many as it takes for the rest to fit, and closing it opens those again. The box under a title is what shrinks,
// so its bottom edge travels up under the title and covers what is in it on the way.
using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class Folding
    {
        // Tune the arrows here.
        static readonly Color ArrowHover = new Color(1f, 1f, 1f, 0.18f);
        const float ButtonSize = 42f;

        const float LineHeight = 4f;        // the bottom line of a box, which is see-through, so what is in the box stops above it
        const string EdgeName = "RainCheck Edge";
        const float OverHeight = 10f;       // what is drawn over a box fades out over the first few pixels of its fold

        const float FillingSeconds = 3f;    // the game fills the sections over the first frames of a lobby

        // One thing under a title: the framed box with the choices in it, or the line that says there are none.
        class Part
        {
            readonly LayoutElement hold;
            readonly RectMask2D cut;            // cuts what is in the box, and not the box's own outline
            readonly Image outline, edge;       // edge stands in for the outline while it moves
            readonly RectTransform window;      // what the edge is seen through: as big as the box
            readonly float least;               // the height the outline needs to be drawn at its full thickness
            readonly CanvasGroup group;
            readonly ILayoutElement[] own;
            readonly GridLayoutGroup grid;      // null when the choices aren't in rows
            readonly TextAnchor alignment;
            readonly RectTransform text;        // the line that says there are none, which has its box a little further in
            readonly float inset;
            readonly Vector2 textMin, textFrom, textTo;
            readonly List<CanvasGroup> over = new List<CanvasGroup>();
            bool pinned;

            public Part(Transform t)
            {
                own = t.GetComponents<ILayoutElement>();
                hold = t.gameObject.AddComponent<LayoutElement>();
                hold.layoutPriority = 2;
                hold.enabled = false;
                group = GroupOn(t.gameObject);
                grid = t.GetComponent<GridLayoutGroup>();
                if (grid) alignment = grid.childAlignment;

                var image = t.GetComponentInChildren<Image>(true);
                var box = image ? image.transform : t;
                if (box != t)
                {
                    inset = -((RectTransform)box).sizeDelta.y;
                    var words = box.GetComponentInChildren<TMP_Text>(true);
                    if (words)
                    {
                        text = words.rectTransform;
                        textMin = text.anchorMin;
                        textFrom = text.offsetMin;
                        textTo = text.offsetMax;
                    }
                }
                if (image && image.enabled && image.sprite)
                {
                    outline = image;
                    var border = image.sprite.border;
                    least = (border.y + border.w) / (image.pixelsPerUnit * image.pixelsPerUnitMultiplier);
                    window = MakeWindow((RectTransform)box, box == t);
                    edge = MakeEdge(window);
                }
                cut = box.GetComponent<RectMask2D>();
                if (!cut) cut = box.gameObject.AddComponent<RectMask2D>();
                cut.padding = new Vector4(0f, edge ? LineHeight : 0f, 0f, 0f);
                cut.enabled = false;
            }

            // The game squashes an outline that is shorter than its own corners, which thins the bottom line away before it gets to
            // the title, and draws the choices over it. This one is never shorter than that: it hangs from the bottom of the box,
            // and its top goes out of sight behind the title instead.
            Image MakeEdge(RectTransform window)
            {
                var go = new GameObject("Outline", typeof(RectTransform));
                go.layer = window.gameObject.layer;
                go.transform.SetParent(window, false);
                var copy = go.AddComponent<Image>();
                copy.sprite = outline.sprite;
                copy.type = outline.type;
                copy.pixelsPerUnitMultiplier = outline.pixelsPerUnitMultiplier;
                copy.material = outline.material;
                copy.raycastTarget = false;
                var rt = copy.rectTransform;
                rt.anchorMin = rt.pivot = Vector2.zero;
                rt.anchorMax = new Vector2(1f, 0f);
                rt.anchoredPosition = Vector2.zero;
                return copy;
            }

            // Beside the box and not in it, where the box would cut the line off with the rest.
            static RectTransform MakeWindow(RectTransform box, bool fromBottom)
            {
                var go = new GameObject(EdgeName, typeof(RectTransform));
                go.layer = box.gameObject.layer;
                go.SetActive(false);
                go.transform.SetParent(box.parent, false);
                go.AddComponent<LayoutElement>().ignoreLayout = true;
                go.AddComponent<RectMask2D>();
                var rt = (RectTransform)go.transform;
                rt.pivot = Vector2.zero;
                rt.anchorMin = fromBottom ? Vector2.zero : box.anchorMin;
                rt.anchorMax = fromBottom ? new Vector2(1f, 0f) : box.anchorMax;
                rt.offsetMin = fromBottom ? Vector2.zero : box.offsetMin;
                rt.offsetMax = fromBottom ? Vector2.zero : box.offsetMax;
                return rt;
            }

            void ShowEdge(bool on, float height)
            {
                if (!edge) return;
                // Only one thing under a title shows at a time, and the bottom of the section is the bottom of that one.
                bool shown = on && hold.gameObject.activeSelf;
                if (window.gameObject.activeSelf != shown)
                {
                    window.gameObject.SetActive(shown);
                    window.SetAsLastSibling();
                }
                outline.enabled = !on;
                if (!shown) return;
                edge.color = outline.color;
                edge.rectTransform.sizeDelta = new Vector2(0f, Mathf.Max(height, least));
                if (window.anchorMax.y == 0f) window.sizeDelta = new Vector2(0f, height);
            }

            static CanvasGroup GroupOn(GameObject go)
            {
                var found = go.GetComponent<CanvasGroup>();
                return found ? found : go.AddComponent<CanvasGroup>();
            }

            // open: 1 open, 0 folded. Returns the height it takes.
            public float Shrink(float open, bool moving)
            {
                bool held = moving || open < 1f;
                float full = Full, height = full * open;
                Pin(held, full);
                hold.minHeight = hold.preferredHeight = height;
                hold.enabled = held;
                // Only while it moves: what the game opens or outlines past the edge of the box would be cut too.
                if (moving && !cut.enabled) FindOver();
                cut.enabled = moving;
                ShowEdge(moving, height - inset);
                group.alpha = height > inset ? 1f : 0f;
                group.blocksRaycasts = group.interactable = !held;      // a controller would walk into them
                foreach (var g in over) if (g) g.alpha = held ? Mathf.Clamp01(1f - (full - height) / OverHeight) : 1f;
                return height;
            }

            // The outline and lock of a choice are drawn over everything else in the lobby, so no box can cut them.
            void FindOver()
            {
                over.Clear();
                foreach (var o in hold.GetComponentsInChildren<RefreshCanvasDrawOrder>(true)) over.Add(GroupOn(o.gameObject));
            }

            // Left to the game, what is in the box moves as it shrinks: it centres the rows that fit, so they bob up and down, and
            // squeezes the text. Held from the top, it stays put.
            void Pin(bool on, float full)
            {
                if (pinned == on) return;
                pinned = on;
                if (grid) grid.childAlignment = on ? (TextAnchor)((int)alignment % 3) : alignment;
                if (!text) return;
                text.anchorMin = on ? new Vector2(textMin.x, text.anchorMax.y) : textMin;
                text.offsetMin = on ? new Vector2(textFrom.x, textTo.y - (full - inset + textTo.y - textFrom.y)) : textFrom;
                text.offsetMax = textTo;
            }

            public void Remove()
            {
                Shrink(1f, false);
                Object.Destroy(hold);
                Object.Destroy(cut);
                if (window) Object.Destroy(window.gameObject);
            }

            // The height the game gives it, whatever Hold says.
            public float Full
            {
                get
                {
                    float height = 0f;
                    int priority = int.MinValue;
                    foreach (var e in own)
                    {
                        float wants = Mathf.Max(e.minHeight, e.preferredHeight);
                        if (wants < 0f || e.layoutPriority < priority) continue;
                        height = e.layoutPriority > priority ? wants : Mathf.Max(height, wants);
                        priority = e.layoutPriority;
                    }
                    return height;
                }
            }
        }

        class Section
        {
            public RuleCategoryController Rules;
            public RectTransform Title;
            public TMP_Text Words;
            public readonly Dictionary<Transform, Part> Parts = new Dictionary<Transform, Part>();
            readonly List<Transform> found = new List<Transform>();
            public LayoutElement Hold;          // the height while folded or moving. Off while open, so the game's own holds
            public Arrow Arrow;
            public Glide Open;                  // 1 open, 0 folded
            public bool ByHand, ByItself, KeptOpen, Counted;

            public bool Folded { get { return ByHand || ByItself; } }
            public bool Shown { get { return Rules && Rules.gameObject.activeSelf; } }
            public string Name { get { return Rules.categoryHeaderLanguageController.token; } }
            public float Full
            {
                get
                {
                    float sum = LobbyTitle.Height;
                    foreach (var p in Parts) if (p.Key && p.Key.gameObject.activeSelf) sum += p.Value.Full;
                    return sum;
                }
            }

            // Everything under the title. The game makes some of it anew, such as the line that says there are no artifacts.
            public void FindParts()
            {
                found.Clear();      // each one adds its edge beside it, so they are not made while going through them
                foreach (Transform t in Rules.transform)
                    if (t != Title && t.name != EdgeName && !Parts.ContainsKey(t)) found.Add(t);
                foreach (var t in found) Parts.Add(t, new Part(t));
            }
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
            Go(s, open ? PushDown.BoxSeconds : PushDown.BoxSeconds / LobbyCascade.CloseSpeed, 0f);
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
                s.Open.Step(LobbyCascade.Step);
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
                Words = made.categoryHeaderLanguageController.GetComponent<TMP_Text>()
            };
            s.Title.GetComponent<LayoutElement>().minHeight = LobbyTitle.Height;    // or the game squeezes the title first
            s.Hold = made.gameObject.AddComponent<LayoutElement>();
            s.Hold.layoutPriority = 2;
            s.Hold.enabled = false;
            s.FindParts();

            // Over the game's edit button, which fills the whole title.
            float inset = (LobbyTitle.Height - ButtonSize) / 2f;
            var area = LobbyPanel.Box(s.Title, "RainCheck Fold", Color.clear);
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
            s.Arrow = new Arrow(area.transform, ButtonSize / 2f, ButtonSize / 2f, !s.ByHand);
            sections.Add(s);
        }

        static void Apply(Section s)
        {
            s.FindParts();
            bool held = s.Open.Moving || s.Open.Value < 1f;
            if (!held && !s.Hold.enabled) return;
            float height = LobbyTitle.Height;
            foreach (var pair in s.Parts)
            {
                if (!pair.Key) continue;
                float part = pair.Value.Shrink(s.Open.Value, s.Open.Moving);
                if (pair.Key.gameObject.activeSelf) height += part;
            }
            s.Hold.minHeight = s.Hold.preferredHeight = height;
            s.Hold.enabled = held;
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
                foreach (var pair in s.Parts) if (pair.Key) pair.Value.Remove();
                Object.Destroy(s.Hold);
                foreach (var link in s.Title.GetComponentsInChildren<Beside>(true)) Object.Destroy(link);
                var fold = s.Title.Find("RainCheck Fold");
                if (fold) Object.Destroy(fold.gameObject);
            }
        }
    }
}
