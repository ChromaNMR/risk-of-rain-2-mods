// HAHAHA in place of the Lobby title: the panel a run has at the top right, for a lobby that is waiting. "Stage 0, Lv. AFK" and how
// long everybody has waited are on top, and the difficulty bar (HahahaBar.cs) is under them. The title rolls out of its row, invite
// button and all, and they roll in one after the other, the button first. Only the arrow stays, and turns. The rest of the column
// makes room (LobbyPanel.cs).
// A press rolls the title back, for as long as this wait lasts.
// The words, the clock and the frame are copies of the run's own.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class AfkPanel
    {
        // Tune the look and the motion here. Sizes are the lobby's, and 1.6 is the scale of the run's panel.
        public const float Height = 116f, Drop = Height - LobbyPanel.BoxTop;    // as tall as in a run, and what the column makes room for
        const float RollSeconds = 0.6f, SpinEvery = 0.045f;                     // the whole change, and each number the clock spins through
        public const float DropSeconds = 0.42f, DropWait = 0.06f;               // the bar dropping out, and the column with it
        const float Hurry = 2.5f;                                               // how much faster it makes way for a box under the title
        const float Row = LobbyTitle.Height, RunScale = 1.6f, Line = 24f;
        const float InviteRoom = 57f, WordsX = 59f, WordsWidth = 74f, ZoneX = 145f, ArrowRoom = 42f;
        static readonly Color Back = new Color(0.035f, 0.02f, 0.04f, 1f), Zone = new Color(0.095f, 0.004f, 0.095f, 1f);
        const string Stage = "<style=cSub>Stage</style> 0", Level = "<style=cSub>Lv.</style> AFK";

        readonly LobbyPanel panel;
        readonly GameObject root, hover;
        readonly RectTransform drawer, oldFace, newFace, clockRect;
        readonly RectTransform[] invites = new RectTransform[2];        // pictures of the invite button, on the title and on the panel
        readonly Image[] invitePictures = new Image[2];
        readonly DemonInvite[] demons = new DemonInvite[2];              // the picture on the panel, and the button itself
        readonly Image invitePicture;                                   // the button's own, which turns into a tick
        readonly RectTransform[] lineRects = new RectTransform[2];
        readonly TMP_Text[] lines = new TMP_Text[2], oldWords, titleWords;
        readonly Image frame;
        readonly TimerText clock;
        readonly Arrow arrow;
        readonly MPButton button;
        readonly float frameAlpha;
        float rolled, spinAt;                   // rolled: 0 the title, 1 the panel
        bool waiting, dismissed;

        // Null when the game no longer has the parts, or an update broke this.
        public static AfkPanel Create(LobbyPanel panel)
        {
            var root = LobbyPanel.Box(panel.transform, "RainCheckAfk", Color.clear);
            root.gameObject.SetActive(false);
            try { return new AfkPanel(panel, root); }
            catch (Exception e)
            {
                Plugin.Log.LogError("HAHAHA could not go over the Lobby title, so it goes under Ready: " + e);
                UnityEngine.Object.Destroy(root.gameObject);
                return null;
            }
        }

        AfkPanel(LobbyPanel panel, Image back)
        {
            this.panel = panel;
            root = back.gameObject;
            float width = panel.Width;
            var run = GameModeCatalog.FindGameModePrefabComponent("ClassicRun");
            var hud = run ? run.uiPrefab : null;
            if (!hud) throw new MissingMemberException("The run's HUD has changed.");

            back.raycastTarget = true;
            root.AddComponent<LayoutElement>().ignoreLayout = true;
            LobbyPanel.Place(back.rectTransform, new Vector2(0f, 1f), 0f, 0f, width, Height);

            // What drops out from behind the row, with the bar on its bottom edge.
            var drawerBack = LobbyPanel.Box(root.transform, "Drawer", Back);
            drawer = drawerBack.rectTransform;
            LobbyPanel.Place(drawer, new Vector2(0f, 1f), 0f, 0f, width, Row);
            var bar = (RectTransform)LobbyPanel.Box(drawer, "Bar", Color.clear).transform;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, Height - Row);
            if (HahahaBar.Build(bar, width, true) <= 0f) throw new MissingMemberException("The run's difficulty bar has changed.");

            // The row, which the two rolls are seen through.
            var row = Window(root.transform, "Row", 0f, 0f, width, Row);
            LobbyPanel.Place(LobbyPanel.Box(row, "Back", Back).rectTransform, new Vector2(0f, 1f), 0f, 0f, width, Row);     // the title's fill is see-through
            var title = UnityEngine.Object.Instantiate(panel.Bar.gameObject, row, false);
            foreach (var part in title.GetComponentsInChildren<MonoBehaviour>(true)) if (!(part is Graphic)) part.enabled = false;
            foreach (var picture in title.GetComponentsInChildren<Graphic>(true))
            {
                picture.raycastTarget = false;
                if (picture.name.StartsWith("Arrow")) picture.gameObject.SetActive(false);
            }
            // The copy looks as the title did at that moment, so with the mouse on it that would be lit up for good.
            var copied = title.GetComponent<HGButton>();
            if (copied && copied.imageOnHover) copied.imageOnHover.gameObject.SetActive(false);
            if (copied && copied.hoverHighlightGameObject) copied.hoverHighlightGameObject.SetActive(false);
            var plain = title.GetComponent<Image>();
            if (plain) plain.enabled = false;
            var hidden = title.GetComponent<CanvasGroup>();
            if (hidden) hidden.alpha = 1f;
            oldFace = (RectTransform)title.transform;
            LobbyPanel.Place(oldFace, new Vector2(0f, 1f), 0f, 0f, width, Row);
            oldWords = title.GetComponentsInChildren<TextMeshProUGUI>(true);
            titleWords = panel.Bar.GetComponentsInChildren<TextMeshProUGUI>(true);

            newFace = LobbyPanel.Box(row, "Stage", Back).rectTransform;
            LobbyPanel.Place(newFace, new Vector2(0f, 1f), 0f, 0f, width, Row);
            invitePicture = Picture(panel.InviteButton.gameObject);
            for (int i = 0; i < 2; i++)
            {
                invites[i] = CopyInvite(i == 0 ? oldFace : Window(newFace, "Invite Line", 0f, 0f, InviteRoom, Row));
                invitePictures[i] = Picture(invites[i].gameObject);
            }
            demons[0] = new DemonInvite(invites[1], invitePictures[1]);
            demons[1] = new DemonInvite(panel.InviteButton.transform, invitePicture);
            var zone = LobbyPanel.Box(newFace, "Zone", Zone);
            LobbyPanel.Place(zone.rectTransform, new Vector2(0f, 1f), ZoneX, 0f, width - ZoneX, Row - 3f);
            for (int i = 0; i < 2; i++)
            {
                var original = Named<TextMeshProUGUI>(hud, i == 0 ? "Stage Text" : "Level Text");
                var seen = Window(newFace, i == 0 ? "Stage Line" : "Level Line", WordsX, 5f + i * Line, WordsWidth, Line);
                lines[i] = UnityEngine.Object.Instantiate(original.gameObject, seen, false).GetComponent<TextMeshProUGUI>();
                lines[i].raycastTarget = false;
                lines[i].enableWordWrapping = false;
                lineRects[i] = Scaled(lines[i].rectTransform, 0f, 0f, WordsWidth, Line);
            }
            float clockWidth = width - ArrowRoom - ZoneX;
            var clockSeen = Window(newFace, "Clock Line", ZoneX, 0f, clockWidth, Row);
            var clockFrom = hud.GetComponentInChildren<TimerText>(true);
            if (!clockFrom) throw new MissingMemberException("The run's clock has changed.");
            var made = UnityEngine.Object.Instantiate(clockFrom.gameObject, clockSeen, false);
            foreach (var driver in made.GetComponentsInChildren<RunTimerUIController>(true)) UnityEngine.Object.DestroyImmediate(driver);
            clock = made.GetComponent<TimerText>();
            clock.enabled = true;
            clock.targetLabel.enabled = true;
            clock.targetLabel.raycastTarget = false;
            var size = ((RectTransform)clockFrom.transform).rect.size * RunScale;
            if (size.x < 1f) size = new Vector2(130f, 54f);
            clockRect = Scaled((RectTransform)made.transform, (clockWidth - size.x) / 2f, 0f, size.x, size.y);

            // Over both, so that the roll goes on inside it.
            var outline = Named<Image>(hud, "OutlineImage");
            frame = UnityEngine.Object.Instantiate(outline.gameObject, drawer, false).GetComponent<Image>();
            frame.transform.SetParent(root.transform, false);
            frame.gameObject.SetActive(true);
            frame.raycastTarget = false;
            frameAlpha = frame.color.a;
            frame.transform.localScale = Vector3.one;
            frame.transform.localRotation = Quaternion.identity;
            LobbyPanel.Place(frame.rectTransform, new Vector2(0f, 1f), 0f, 0f, width, Row);
            arrow = LobbyTitle.NewArrow(root.transform, width);
            foreach (var part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = panel.gameObject.layer;

            button = Pressable(back, width, Height, out hover);
            LobbyPanel.OnClick(button, () => dismissed = true);
            panel.PutUnderInvite(root.transform);
        }

        // False once the lobby has gone.
        public bool Here { get { return root; } }

        // Every frame. names: who isn't ready, or null while nobody is waited for.
        public void Step(List<string> names, bool you)
        {
            bool now = names != null;
            if (now && !waiting) HahahaBar.Restart();
            if (!now) dismissed = false;
            waiting = now;

            // Anything open under the title needs the title, and the panel comes back once that is closed.
            bool to = waiting && !dismissed && !panel.BoxOpen;
            panel.AfkOpen = to;
            if (!to && rolled <= 0f)
            {
                if (root.activeSelf) { root.SetActive(false); panel.Cover(null); panel.ShowInvite(true); demons[1].Step(0f); }
                ReadyFlash.Step(false);
                return;
            }
            if (!root.activeSelf) root.SetActive(true);
            rolled = Mathf.MoveTowards(rolled, to ? 1f : 0f, LobbyCascade.Step * (panel.BoxOpen ? Hurry : 1f) / RollSeconds);
            panel.Cover(button);
            panel.ShowInvite(rolled >= 1f);         // its pictures do the rolling, and it is there to be pressed once they have landed
            arrow.Step(to);
            if (waiting) HahahaBar.Step(names, you);
            ReadyFlash.Step(to && HahahaBar.OnGreenButton);
            Roll();
            foreach (var demon in demons) demon.Step(HahahaBar.Along);
            Write();
        }

        void Roll()
        {
            float up = Ease(Part(0f, 0.6f)) * Row;
            oldFace.anchoredPosition = new Vector2(0f, up);
            newFace.anchoredPosition = new Vector2(0f, up - Row);
            // Not every part of the game's title keeps to the row it is seen through, so it goes once it is out of it.
            bool seen = up < Row;
            if (oldFace.gameObject.activeSelf != seen) oldFace.gameObject.SetActive(seen);
            for (int i = 0; i < 2; i++) lineRects[i].anchoredPosition = new Vector2(0f, -(Line + 2f) * (1f - Land(Part(0.3f + 0.15f * i, 0.7f + 0.15f * i))));
            var home = ((RectTransform)panel.InviteButton.transform).anchoredPosition;
            invites[0].anchoredPosition = home;
            invites[1].anchoredPosition = home - new Vector2(0f, Row * (1f - Land(Part(0.2f, 0.65f))));
            for (int i = 0; i < 2; i++)
            {
                if (invites[i].gameObject.activeSelf != panel.InviteButton.gameObject.activeSelf) invites[i].gameObject.SetActive(!invites[i].gameObject.activeSelf);
                if (!invitePicture || !invitePictures[i]) continue;
                invitePictures[i].sprite = invitePicture.sprite;
                invitePictures[i].color = invitePicture.color;
            }
            clockRect.anchoredPosition = new Vector2(clockRect.anchoredPosition.x, -Row * (1f - Land(Part(0.5f, 1f))));

            // As far as the column has made room for it, unless that is for something else.
            float down = Row + (Height - Row) * Mathf.Min(Mathf.Clamp01(panel.BoxHeight / Drop), Part(0f, 0.55f));
            // What can be pressed, and its glow, are no bigger, or they would be over the title below on the way.
            var size = new Vector2(panel.Width, down);
            drawer.sizeDelta = frame.rectTransform.sizeDelta = ((RectTransform)root.transform).sizeDelta = ((RectTransform)hover.transform).sizeDelta = size;
            var colour = frame.color;
            colour.a = frameAlpha * Part(0f, 0.6f);
            frame.color = colour;
        }

        void Write()
        {
            for (int i = 0; i < oldWords.Length && i < titleWords.Length; i++)
                if (oldWords[i].text != titleWords[i].text) oldWords[i].text = titleWords[i].text;
            string said = panel.Result;
            bool lobby = said != null || hover.activeSelf;
            Say(lines[0], said ?? (lobby ? "Lobby" : Stage));
            Say(lines[1], lobby ? "<style=cSub>" + LobbyPanel.PlayerCount() + "</style>" : Level);
            if (rolled >= 1f) clock.seconds = HahahaBar.Waited;
            else if (Time.unscaledTime >= spinAt)
            {
                spinAt = Time.unscaledTime + SpinEvery;
                clock.seconds = UnityEngine.Random.Range(0f, 5999f);
            }
        }

        static void Say(TMP_Text line, string words) { if (line.text != words) line.text = words; }

        float Part(float from, float to) { return Mathf.Clamp01((rolled - from) / (to - from)); }
        static float Ease(float k) { return k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(2f - 2f * k, 3f) / 2f; }
        static float Land(float k) { return 1f + 2.4f * Mathf.Pow(k - 1f, 3f) + 1.4f * Mathf.Pow(k - 1f, 2f); }     // a little past, and back

        // What it looks like with no mouse on it.
        RectTransform CopyInvite(Transform parent)
        {
            var copy = UnityEngine.Object.Instantiate(panel.InviteButton.gameObject, parent, false);
            var pressed = copy.GetComponent<HGButton>();
            if (pressed.image) pressed.image.color = pressed.colors.normalColor;       // the button's own is tinted by it
            if (pressed.imageOnHover) pressed.imageOnHover.gameObject.SetActive(false);
            if (pressed.hoverHighlightGameObject) pressed.hoverHighlightGameObject.SetActive(false);
            foreach (var part in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (!(part is Graphic || part is Shadow)) part.enabled = false;
            foreach (var graphic in copy.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            var hidden = copy.GetComponent<CanvasGroup>();
            if (hidden) hidden.alpha = 1f;
            return (RectTransform)copy.transform;
        }

        static Image Picture(GameObject invite)
        {
            return invite.GetComponentsInChildren<Image>(true).FirstOrDefault(p => p.name == LobbyTitle.PictureName);
        }

        static RectTransform Window(Transform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
            go.transform.SetParent(parent, false);
            LobbyPanel.Place((RectTransform)go.transform, new Vector2(0f, 1f), x, y, width, height);
            return (RectTransform)go.transform;
        }

        // At the run's scale, in the lobby's sizes.
        static RectTransform Scaled(RectTransform rt, float x, float y, float width, float height)
        {
            rt.gameObject.SetActive(true);
            rt.localRotation = Quaternion.identity;
            rt.localScale = new Vector3(RunScale, RunScale, RunScale);
            LobbyPanel.Place(rt, new Vector2(0f, 1f), x, y, width / RunScale, height / RunScale);
            return rt;
        }

        static T Named<T>(GameObject hud, string name) where T : Component
        {
            var found = hud.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name);
            if (!found) throw new MissingMemberException("The run's HUD has no " + name + " any more.");
            return found;
        }

        // The game's button can't be set up on something switched off. It finds the player's input through the locator, which has to be
        // there first, and shows and hides the glow itself.
        MPButton Pressable(Image back, float width, float height, out GameObject glow)
        {
            var go = back.gameObject;
            var light = LobbyPanel.Box(go.transform, "Hover", new Color(1f, 1f, 1f, 0.012f));
            LobbyPanel.Place(light.rectTransform, new Vector2(0f, 1f), 0f, 0f, width, height);
            light.gameObject.SetActive(false);
            glow = light.gameObject;
            go.SetActive(true);
            go.AddComponent<MPEventSystemLocator>();
            var made = go.AddComponent<HGButton>();
            made.transition = Selectable.Transition.None;
            made.hoverHighlightGameObject = glow;
            made.requiredTopLayer = panel.Bar.requiredTopLayer;
            go.SetActive(false);
            return made;
        }
    }
}
