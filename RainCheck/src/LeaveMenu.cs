// The bottom right of the lobby: Quit and Back in one row, turned with the panel above them, and the menu that asks before Back
// leaves or the host screen opens. The menu grows up out of the row and pushes the panel's bottom edge up. It is the motion of the
// Lobby menu, which comes down from the top of the same panel, so the two meet alike. PushDown and Folding make the room.
// A press anywhere off the menu, Escape or a controller's B is Stay.
using System;
using System.Collections.Generic;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RainCheck
{
    static class LeaveMenu
    {
        // Tune the row here, in the lobby's own units, which are pixels on a 1080p screen.
        const float QuitWidth = 105f, ButtonGap = 11f;
        const float UsualWidth = 311f;          // the panel's, should it not be found

        // And the menu.
        const float Gap = 8f;                   // between the row, the menu and the panel
        const float Edge = 18f, TitleHeight = 30f, TitleSize = 26f, LineSize = 20f, ButtonHeight = 44f, BetweenButtons = 12f;
        const float Rim = 3f, CornerReach = 12f;
        const float DimTo = 0.25f;              // how dark the lobby goes behind it
        static readonly Color YesHover = new Color(0.75f, 0.15f, 0.13f, 1f);

        // The motion, in seconds: the Lobby menu's, from LobbyCascade.cs.
        const float PartsAt = 0.12f, Spread = 0.22f, PartSeconds = 0.2f, Shift = 30f;
        const float Length = PartsAt + Spread + PartSeconds;
        const float DimSeconds = 0.2f;
        const float DoublePress = 0.3f;         // the second press of a fast double click on Back doesn't close it again

        class Part
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Home, Delay;
        }

        static CharacterSelectController lobby;
        static HGButton back;
        static RectTransform row, column, box, inner;
        static QuitButton quit;
        static Image dim;
        static CanvasGroup group;
        static Mask mask;
        static MPButton stay;
        static GameObject before;               // where a controller was
        static readonly List<Part> parts = new List<Part>();
        static float backHeight, clock, full, askedAt;
        static bool open;
        static int closedOn = -1, steppedOn = -1;

        static bool Shown { get { return box && box.gameObject.activeSelf; } }

        // Turns Back and puts Quit beside it. Throws if the lobby isn't as expected, and Back is then as it was.
        public static void Build(CharacterSelectController controller, HGButton button)
        {
            open = false;
            clock = 0f;
            var rt = (RectTransform)button.transform;
            Vector2 min = rt.anchorMin, max = rt.anchorMax, size = rt.sizeDelta;
            var place = rt.anchoredPosition3D;
            var turn = rt.localRotation;
            try { Make(controller, button); }
            catch
            {
                if (row) UnityEngine.Object.Destroy(row.gameObject);
                if (dim) UnityEngine.Object.Destroy(dim.gameObject);
                row = null;
                rt.anchorMin = min;
                rt.anchorMax = max;
                rt.sizeDelta = size;
                rt.anchoredPosition3D = place;
                rt.localRotation = turn;
                throw;
            }
        }

        static void Make(CharacterSelectController controller, HGButton button)
        {
            lobby = controller;
            back = button;
            Ui.Copy(back.gameObject);
            var rt = (RectTransform)back.transform;
            backHeight = rt.rect.height;
            var side = lobby.transform.Find("SafeArea/RightHandPanel");
            if (!side) Plugin.Log.LogWarning("Lobby: the right panel was not found, so Back and Quit stay flat");
            var rules = side ? side.GetComponentInChildren<RuleBookViewer>(true) : null;
            column = null;
            if (rules)
            {
                var t = rules.transform;
                while (t.parent != side) t = t.parent;
                column = (RectTransform)t;
            }

            // The game turns that panel about its right edge, and Back's right edge is on the same line, so turned about that by as
            // much, the row is in one plane with it.
            var foot = back.transform.parent;
            var corner = rt.localPosition + rt.localRotation * new Vector3(rt.rect.xMax, rt.rect.yMin, 0f);
            row = Ui.Part(foot, "RainCheckRow", 0f, 0f, UsualWidth, backHeight);
            row.SetAsFirstSibling();
            row.anchorMin = row.anchorMax = (rt.anchorMin + rt.anchorMax) / 2f;
            row.pivot = new Vector2(1f, 0f);
            row.localPosition = corner;
            row.localRotation = side ? side.localRotation : Quaternion.identity;

            quit = QuitButton.Create(back, row);
            Shape.SoftOutline(back);
            Shape.SoftOutline(quit.Button);
            MakeBox();
            Fit();
        }

        // The panel gets its width only once the game has laid the lobby out, and the game sizes its own buttons when it likes.
        static void Fit()
        {
            float width = column && column.rect.width >= 250f ? column.rect.width : UsualWidth;
            if (row.sizeDelta.x != width) row.sizeDelta = new Vector2(width, backHeight);
            quit.Place(0f, 0f, QuitWidth, backHeight);
            var rt = (RectTransform)back.transform;
            float wide = width - QuitWidth - ButtonGap;
            if (Mathf.Abs(rt.rect.width - wide) > 0.1f) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, wide);
            if (Mathf.Abs(rt.rect.height - backHeight) > 0.1f) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, backHeight);
            rt.localRotation = row.localRotation;
            var at = row.TransformPoint(new Vector3(-wide * (1f - rt.pivot.x), backHeight * rt.pivot.y, 0f));
            if ((rt.position - at).sqrMagnitude > 1e-8f) rt.position = at;
        }

        static void MakeBox()
        {
            // Over the whole lobby, and past its edges in case the camera moves.
            dim = Ui.Box(lobby.transform, "RainCheckOffMenu", 0f, 0f, 0f, 0f, Color.clear);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = new Vector2(-200f, -200f);
            dim.rectTransform.offsetMax = new Vector2(200f, 200f);
            dim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            dim.gameObject.AddComponent<OffMenu>();
            dim.gameObject.SetActive(false);

            var root = Ui.Box(row, "RainCheckLeave", 0f, 0f, UsualWidth, 0f, Ui.PageEdge);
            root.raycastTarget = true;          // so a press between the buttons isn't one off the menu
            box = root.rectTransform;
            box.anchorMin = new Vector2(0f, 1f);
            box.anchorMax = Vector2.one;
            box.pivot = Vector2.zero;
            box.anchoredPosition = new Vector2(0f, Gap);
            box.sizeDelta = Vector2.zero;
            group = box.gameObject.AddComponent<CanvasGroup>();
            Stretch(Ui.Shaped(Ui.Box(box, "Corners", 0f, 0f, 0f, 0f, Ui.PageCorner), Shape.Corners, CornerReach), 0f);
            Stretch(Ui.Box(box, "Fill", 0f, 0f, 0f, 0f, Ui.PageFill), Rim);
            // Its edge cuts what is in it while it moves. Not at rest.
            mask = box.gameObject.AddComponent<Mask>();
            mask.enabled = false;
            box.gameObject.SetActive(false);
        }

        static void Stretch(Image image, float inset)
        {
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        // line: null for none.
        public static void Ask(string title, string line, string yes, Action act)
        {
            if (!row)
            {
                AskInDialog(title, line, yes, act);
                return;
            }
            if (open) return;
            var panel = lobby.GetComponentInChildren<LobbyPanel>();
            before = OnController ? Events.currentSelectedGameObject : null;
            if (panel && panel.DropdownShown) before = panel.Bar.gameObject;     // what is in that menu goes with it
            if (panel) panel.CloseMenus();
            quit.Disarm();
            if (!Shown) clock = 0f;             // one that was still closing turns round where it is
            open = true;
            askedAt = Time.unscaledTime;
            dim.gameObject.SetActive(true);
            box.gameObject.SetActive(true);
            Layer();
            Fill(title, line, yes, act);
            dim.raycastTarget = group.blocksRaycasts = true;
            if (OnController) Events.SetSelectedGameObject(stay.gameObject);
            Draw();
        }

        // Should Back have changed too much for a row of our own.
        static void AskInDialog(string title, string line, string yes, Action act)
        {
            if (SimpleDialogBox.instancesList.Count > 0) return;     // already asking
            var dialog = SimpleDialogBox.Create(MPEventSystemManager.primaryEventSystem);
            // Plain words work as tokens: one the game doesn't know shows as itself.
            dialog.headerToken = new SimpleDialogBox.TokenParamsPair(title, new object[0]);
            dialog.descriptionToken = new SimpleDialogBox.TokenParamsPair(line ?? "", new object[0]);
            dialog.AddCancelButton("Stay", new object[0]);
            dialog.AddActionButton(() => Hooks.Safe("leaving the lobby", act), yes, true, new object[0]);
        }

        // The lobby's parts are each drawn in an order of their own, so without one the menu would be behind them. Only works on
        // something that is switched on.
        static void Layer()
        {
            if (dim.GetComponent<Canvas>()) return;
            var root = lobby.GetComponentInParent<Canvas>().rootCanvas;
            int over = 0;
            foreach (var canvas in lobby.GetComponentsInChildren<Canvas>(true)) over = Mathf.Max(over, canvas.sortingOrder);
            foreach (var part in new[] { dim.gameObject, box.gameObject })
            {
                var canvas = part.AddComponent<Canvas>();
                part.AddComponent<GraphicRaycaster>();
                canvas.overrideSorting = true;
                canvas.sortingLayerID = root.sortingLayerID;
                canvas.sortingOrder = over += 10;
                canvas.additionalShaderChannels = root.additionalShaderChannels | AdditionalCanvasShaderChannels.TexCoord1;
            }
        }

        static void Fill(string title, string line, string yes, Action act)
        {
            Ui.Copy(back.gameObject);           // the saves screen may have taken its look from another button since
            if (inner) Ui.Clear(inner);
            else inner = Ui.Part(box, "Inside", 0f, 0f, 0f, 0f);
            parts.Clear();
            float width = row.rect.width, room = width - 2f * Edge, y = Edge;

            var head = Hold("Title", y, room, TitleHeight);
            Ui.Shrink(Ui.Words(head, title, 0f, 0f, room, TitleHeight, TitleSize, Ui.White));
            y += TitleHeight + 14f;
            if (line != null)
            {
                var hold = Hold("Line", y, room, 0f);
                var words = Ui.Words(hold, line, 0f, 0f, room, 0f, LineSize, Ui.LightGrey, TextAlignmentOptions.TopLeft);
                words.enableWordWrapping = true;
                words.overflowMode = TextOverflowModes.Overflow;
                float high = Mathf.Ceil(words.GetPreferredValues(line, room, 0f).y);
                words.rectTransform.sizeDelta = hold.sizeDelta = new Vector2(room, high);
                y += high + 18f;
            }
            var choices = Hold("Choices", y, room, ButtonHeight);
            float each = (room - BetweenButtons) / 2f;
            stay = Ui.Button(choices, "Stay", 0f, 0f, each, ButtonHeight, () => Close());
            var go = Ui.Button(choices, yes, each + BetweenButtons, 0f, each, ButtonHeight, () => { Close(); act(); }, Ui.DangerFill);
            go.transform.Find("Hover").GetComponent<Image>().color = YesHover;
            Ui.Link(stay, null, null, null, go);
            Ui.Link(go, null, null, stay, null);
            full = y + ButtonHeight + Edge;

            // Stands on the bottom of the menu, which stays where it is, so the menu opens over what is in it.
            inner.anchorMin = inner.anchorMax = inner.pivot = Vector2.zero;
            inner.anchoredPosition = Vector2.zero;
            inner.sizeDelta = new Vector2(width, full);
            foreach (var p in parts) p.Delay = Spread * Mathf.Clamp01((full + p.Rect.anchoredPosition.y - p.Rect.sizeDelta.y - Edge) / full);
        }

        static RectTransform Hold(string name, float y, float width, float height)
        {
            var rt = Ui.Part(inner, name, Edge, y, width, height);
            parts.Add(new Part { Rect = rt, Group = rt.gameObject.AddComponent<CanvasGroup>(), Home = Edge });
            return rt;
        }

        static void Close()
        {
            if (!open) return;
            open = false;
            dim.raycastTarget = group.blocksRaycasts = false;
            // Not Back, which a controller can't move away from.
            if (OnController) Events.SetSelectedGameObject(before && before.activeInHierarchy ? before : null);
        }

        // A press off the menu.
        public static void PressedOff() { if (Time.unscaledTime - askedAt > DoublePress) Close(); }

        static MPEventSystem Events { get { return quit ? quit.Button.eventSystem : null; } }

        static bool OnController
        {
            get
            {
                var events = Events;
                return events && events.currentInputSource == MPEventSystem.InputSource.Gamepad;
            }
        }

        // Escape or B is for the menu or an armed Quit, and for the rest of the frame in which it was.
        public static bool TakesCancel { get { return row && (open || quit.Armed) || closedOn == Time.frameCount; } }

        public static bool CloseOnCancel()
        {
            if (!TakesCancel) return false;
            if (closedOn == Time.frameCount) return true;
            closedOn = Time.frameCount;
            if (open) Close();
            else quit.Disarm();
            return true;
        }

        // Once a frame, by whichever of the lobby's parts is first to need it.
        public static void Step()
        {
            if (!row || steppedOn == Time.frameCount) return;
            steppedOn = Time.frameCount;
            Fit();
            if (!Shown) return;
            clock = Mathf.MoveTowards(clock, open ? Length : 0f, LobbyCascade.Step * (open ? 1f : LobbyCascade.CloseSpeed));
            Draw();
            if (open || clock > 0f) return;
            dim.gameObject.SetActive(false);
            box.gameObject.SetActive(false);
        }

        static float Height { get { return full * Mathf.SmoothStep(0f, 1f, clock / PushDown.BoxSeconds); } }

        static void Draw()
        {
            box.sizeDelta = new Vector2(0f, Height);
            mask.enabled = clock < Length;
            dim.color = new Color(0f, 0f, 0f, DimTo * Mathf.Clamp01(clock / DimSeconds));
            foreach (var p in parts)
            {
                float rest = 1f - Mathf.Clamp01((clock - PartsAt - p.Delay) / PartSeconds);
                rest = rest * rest * rest;
                p.Rect.anchoredPosition = new Vector2(p.Home + Shift * rest, p.Rect.anchoredPosition.y);
                p.Group.alpha = 1f - rest;
            }
        }

        // What the panel above has to stay over, if the menu is there.
        public static bool Floor(out Vector3 above)
        {
            Step();
            above = Vector3.zero;
            if (!row || !Shown) return false;
            float height = Height;
            above = row.TransformPoint(new Vector3(0f, backHeight + Gap + height + Mathf.Min(height, Gap), 0f));
            return true;
        }
    }

    // Everywhere but the menu, while it is open. It takes the press, so nothing under it hears it.
    class OffMenu : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData press) { LeaveMenu.PressedOff(); }
    }
}
