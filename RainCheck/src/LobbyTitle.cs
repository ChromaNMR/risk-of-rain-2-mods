// The Lobby title: the game's Lobby bar, drawn like the titles below it, Difficulty and the rest. Pressing it opens and closes
// the box under it, as before. The button at its left invites your default friends, with that box open or closed.
using System;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class LobbyTitle
    {
        // Tune the colours here. The invite button and the small words are shades of the title's.
        static readonly Color TitleFill = new Color(0.36f, 0.42f, 0.5f, 1f);            // the edge shines brighter than this, the rest darker
        static readonly Color InviteFill = Color.Lerp(Color.black, TitleFill, 0.3f);
        static readonly Color InviteHover = Color.Lerp(Color.black, TitleFill, 0.65f);
        static readonly Color SmallWords = Color.Lerp(Color.white, TitleFill, 0.25f);
        static readonly Color TickColour = new Color(0.42f, 0.9f, 0.82f, 1f);
        static readonly Color Off = new Color(1f, 1f, 1f, 0.35f);                       // the picture while it can't be pressed

        public const float Height = 60f;    // as the titles below
        public const string PictureName = "Picture";
        const float ButtonSize = 42f, Inset = (Height - ButtonSize) / 2f;
        const float FadeSeconds = 0.08f;    // words going out, and the new ones coming in

        readonly MPButton header;
        readonly GameObject fill, words, gameWords, gameArrow;
        readonly TMP_Text title, small;
        readonly Image picture;
        readonly Arrow arrow;
        readonly TooltipProvider tip;
        readonly string lobbyWord;
        string titleNext, smallNext;

        public MPButton Invite { get; private set; }

        // like: a title of one of the sections below, for its look.
        public LobbyTitle(LobbyPanel panel, MPButton header, MPButton template, Image like, Action invite)
        {
            this.header = header;
            var label = header.GetComponentInChildren<TMP_Text>(true);
            lobbyWord = titleNext = label.text;
            smallNext = "";
            gameWords = label.gameObject;
            gameArrow = header.transform.Find("Icon Area").gameObject;

            // Its own grey fill makes way for one like theirs, which takes the presses instead.
            var back = LobbyPanel.Box(header.transform, "RainCheck Fill", TitleFill);
            back.sprite = like.sprite;
            back.type = like.type;
            back.material = like.material;
            back.raycastTarget = true;
            back.transform.SetAsFirstSibling();
            Fill(back.rectTransform);
            fill = back.gameObject;

            words = new GameObject("RainCheck Words", typeof(RectTransform));
            words.layer = header.gameObject.layer;
            words.transform.SetParent(header.transform, false);
            Fill((RectTransform)words.transform);
            title = LobbyPanel.Words(words.transform, label, lobbyWord, 24f, Color.white, TextAlignmentOptions.Center);
            small = LobbyPanel.Words(words.transform, label, "", 17f, SmallWords, TextAlignmentOptions.Center);
            float room = panel.Width - 2f * (Inset + ButtonSize + 4f);
            LobbyPanel.Place(title.rectTransform, new Vector2(0.5f, 1f), panel.Width / 2f, 8f, room, 28f);
            LobbyPanel.Place(small.rectTransform, new Vector2(0.5f, 1f), panel.Width / 2f, 35f, room, 18f);
            arrow = NewArrow(words.transform, panel.Width);

            // Beside the bar and not in it, so that pressing it doesn't also press the bar.
            Invite = LobbyPanel.CopyButton(template, panel.transform, "Invite Default", invite);
            Invite.GetComponent<LayoutElement>().ignoreLayout = true;
            Invite.GetComponentInChildren<TMP_Text>(true).gameObject.SetActive(false);
            LobbyPanel.Place((RectTransform)Invite.transform, new Vector2(0f, 1f), Inset, Inset, ButtonSize, ButtonSize);
            LobbyPanel.Recolour(Invite, InviteFill, InviteHover);
            picture = Icons.Picture(Invite.transform, PictureName, Icons.Invite, (ButtonSize - Icons.Size) / 2f, (ButtonSize - Icons.Size) / 2f);
            tip = Invite.gameObject.AddComponent<TooltipProvider>();
            tip.overrideTitleText = "Invite Default";
            tip.titleColor = TitleFill;
            tip.bodyColor = new Color(0.8f, 0.8f, 0.8f, 1f);

            header.GetComponent<LayoutElement>().ignoreLayout = true;
            LobbyPanel.Place((RectTransform)header.transform, new Vector2(0f, 1f), 0f, 0f, panel.Width, Height);
            header.GetComponent<Image>().enabled = false;
            gameWords.SetActive(false);
            gameArrow.SetActive(false);
        }

        // At the right end of the title, closed.
        public static Arrow NewArrow(Transform parent, float width) { return new Arrow(parent, width - Inset - ButtonSize / 2f, Height / 2f, false); }

        static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Every frame. big: null for "Lobby".
        public void Step(string big, string under, bool open, bool canInvite, bool ticked)
        {
            titleNext = big ?? lobbyWord;
            smallNext = under;
            Swap(title, titleNext);
            Swap(small, smallNext);
            arrow.Step(open);
            if (Invite.interactable != canInvite) Invite.interactable = canInvite;
            var now = ticked ? Icons.Tick : Icons.Invite;
            if (picture.sprite != now) picture.sprite = now;
            picture.color = ticked ? TickColour : canInvite ? Color.white : Off;
            tip.overrideBodyText = !canInvite ? "Not with crossplay on: Steam can't invite anyone to an Epic lobby."
                : Friends.Count == 0 ? "Invites the friends you always play with. None chosen yet, so press to choose them."
                : "Sends a Steam invite to your default friends who are online.";
        }

        static void Swap(TMP_Text words, string next)
        {
            bool there = words.text == next;
            if (there && words.alpha >= 1f) return;
            words.alpha = Mathf.MoveTowards(words.alpha, there ? 1f : 0f, LobbyCascade.Step / FadeSeconds);
            if (!there && words.alpha <= 0f) words.text = next;
        }

        public void Remove()
        {
            UnityEngine.Object.Destroy(fill);
            UnityEngine.Object.Destroy(words);
            UnityEngine.Object.Destroy(Invite.gameObject);
            if (!header) return;
            header.GetComponent<LayoutElement>().ignoreLayout = false;
            header.GetComponent<Image>().enabled = true;
            gameWords.SetActive(true);
            gameArrow.SetActive(true);
        }
    }
}
