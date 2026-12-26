// What the Default Friends list and Lobby Setup share: a box over the lobby's panel, one open at a time, that Done, Escape, a
// controller's B or the panel's header closes.
using System;
using System.Collections.Generic;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    abstract class Overlay : MonoBehaviour
    {
        // Tune the colours here.
        static readonly Color PanelFill = new Color(0.05f, 0.055f, 0.08f, 1f);
        protected static readonly Color RowFill = new Color(0.114f, 0.13f, 0.17f, 1f);
        protected static readonly Color RowHover = new Color(0.19f, 0.22f, 0.285f, 1f);
        protected static readonly Color BoxEdge = new Color(0.52f, 0.54f, 0.575f, 1f);
        protected static readonly Color BoxFill = new Color(0.07f, 0.08f, 0.105f, 1f);
        protected static readonly Color Bright = new Color(0.42f, 0.9f, 0.82f, 1f);
        protected static readonly Color Dim = new Color(0.55f, 0.58f, 0.64f, 1f);

        protected const float Edge = 8f, RowHeight = 33f, RowGap = 2f, DoneHeight = 32f;
        protected const float RowsTop = Edge, Around = RowsTop + Edge + DoneHeight + Edge;     // all but the contents

        protected float Width { get { return panel.Width; } }

        static Overlay open;
        static int closedOn = -1;

        protected LobbyPanel panel;
        protected LobbyUserList list;
        protected MPButton template;
        MPButton openedFrom, done;

        public LobbyCascade Motion { get; private set; }

        // The size these contents asked for. The box can be a little taller, with Done at the bottom of it.
        public float Height { get; private set; }

        public void Grow(float extra)
        {
            if (Motion.Full == Height + extra) return;
            Motion.Full = Height + extra;
            PlaceDone();
        }

        void PlaceDone()
        {
            LobbyPanel.Place((RectTransform)done.transform, new Vector2(0f, 1f), Edge, Motion.Full - Edge - DoneHeight, Width - 2f * Edge, DoneHeight);
        }

        public static T Create<T>(LobbyPanel panel, LobbyUserList list, MPButton template) where T : Overlay
        {
            var root = LobbyPanel.Box(panel.transform, "RainCheck" + typeof(T).Name, PanelFill);
            root.raycastTarget = true;      // so a press between the rows doesn't reach what is behind
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var overlay = root.gameObject.AddComponent<T>();
            overlay.panel = panel;
            overlay.list = list;
            overlay.template = template;
            overlay.Motion = LobbyCascade.Add(root.gameObject);
            root.gameObject.SetActive(false);
            return overlay;
        }

        // Makes the contents afresh each time, and gives back the buttons above Done, from the top down.
        protected abstract List<MPButton> Fill(TMP_Text like);

        // True if the press only ended something inside, such as typing, so the box stays open.
        protected virtual bool CancelInside() { return false; }

        protected virtual void Leaving() { }

        // False while it is only still on its way out.
        public bool IsOpen { get { return open == this; } }

        public void Open(MPButton from)
        {
            if (open == this) return;
            if (open) open.Close(false);
            open = this;
            openedFrom = from;
            gameObject.SetActive(true);
            Layer();
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);      // destroyed only later, so not to be taken for one of the new parts
                Destroy(child.gameObject);
            }
            var stops = Fill(template.GetComponentInChildren<TMP_Text>(true));

            done = LobbyPanel.CopyButton(template, transform, "Done", () => Close());
            PlaceDone();
            stops.Add(done);
            Loop(stops);
            Select(stops[0]);
            Motion.Under = panel.DropdownShown;
            Motion.Open(panel.BoxHeight);
        }

        // animate: leaves the way it came, for a close the player asked for. It takes no more presses meanwhile.
        public void Close(bool animate = true)
        {
            if (open != this)
            {
                if (!animate && Motion.Closing) Motion.Drop();
                return;
            }
            open = null;
            bool hadController = OnController();
            Leaving();
            if (animate) Motion.Close();
            else Motion.Drop();
            if (hadController && openedFrom && openedFrom.isActiveAndEnabled) Select(openedFrom);
        }

        // For the saves screen, which slides the panel away. Left open, the box would close on the same Escape or B as the screen.
        public static void CloseOpen() { if (open) open.Close(); }

        // Escape or a controller's B, which would otherwise open the pause menu or leave the lobby. True if the press was for the
        // box. It stays true for the rest of that frame, so the same press doesn't do both.
        public static bool CloseOnCancel()
        {
            if (closedOn == Time.frameCount) return true;
            if (!open) return false;
            closedOn = Time.frameCount;
            if (!open.CancelInside()) open.Close();
            return true;
        }

        public static bool BeforeTogglePause() { return !CloseOnCancel(); }

        // Every frame for every button with a controller shortcut.
        public static bool BeforeGamepadInput(HGGamepadInputEvent __instance)
        {
            if (!open && closedOn != Time.frameCount) return true;
            if (__instance.actionName != "UICancel") return true;
            var events = open ? open.Events : null;
            if (events && events.player != null && events.player.GetButtonDown("UICancel")) CloseOnCancel();
            return false;
        }

        // The panel's parts are each drawn in an order of their own, so without one the box would be behind them. Only works on
        // something that is switched on.
        void Layer()
        {
            var canvas = GetComponent<Canvas>();
            if (!canvas)
            {
                canvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<GraphicRaycaster>();
            }
            var under = panel.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = (under ? under.sortingOrder : 0) + 5;
            canvas.additionalShaderChannels = under ? under.additionalShaderChannels : AdditionalCanvasShaderChannels.TexCoord1;
        }

        // The box itself, the first of the two sizes that these contents and Done fit in.
        protected void Frame(float contentHeight)
        {
            Height = Motion.Full = contentHeight + Around <= LobbyPanel.Small ? LobbyPanel.Small : LobbyPanel.Large;
            LobbyPanel.Place((RectTransform)transform, new Vector2(0f, 1f), 0f, LobbyPanel.BoxTop, Width, Motion.Full);
            // The outline of the panel it covers.
            var outline = list.contentArea.transform.Find("BorderImage");
            if (outline)
            {
                var copy = Instantiate(outline.gameObject, transform).GetComponent<Image>();
                copy.raycastTarget = false;
                copy.rectTransform.offsetMin = copy.rectTransform.offsetMax = Vector2.zero;     // the panel's may be on the move
            }
        }

        protected MPButton RowButton(Transform parent, string name, float x, float y, float width, Action onClick, out Image fill, out Image hover)
        {
            fill = LobbyPanel.Box(parent, name, RowFill);
            fill.raycastTarget = true;
            LobbyPanel.Place(fill.rectTransform, new Vector2(0f, 1f), x, y, width, RowHeight);
            hover = LobbyPanel.Box(fill.transform, "Hover", RowHover);
            LobbyPanel.Place(hover.rectTransform, new Vector2(0f, 1f), 0f, 0f, width, RowHeight);
            hover.gameObject.SetActive(false);
            // The button finds the player's input through the locator, which has to be there first. It shows and hides the hover
            // colour itself.
            fill.gameObject.AddComponent<MPEventSystemLocator>();
            var button = fill.gameObject.AddComponent<HGButton>();
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = hover.gameObject;
            button.requiredTopLayer = template.requiredTopLayer;
            LobbyPanel.OnClick(button, onClick);
            return button;
        }

        // Up and down only, from the first row to Done and round again, so a controller stays in the box.
        static void Loop(List<MPButton> stops)
        {
            for (int i = 0; i < stops.Count; i++)
                stops[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = stops[(i + stops.Count - 1) % stops.Count],
                    selectOnDown = stops[(i + 1) % stops.Count]
                };
        }

        protected MPEventSystem Events
        {
            get
            {
                var locator = panel.GetComponentInChildren<MPEventSystemLocator>();
                return locator ? locator.eventSystem : null;
            }
        }

        protected bool OnController()
        {
            var events = Events;
            return events && events.currentInputSource == MPEventSystem.InputSource.Gamepad;
        }

        protected void Select(MPButton button)
        {
            if (button && OnController()) Events.SetSelectedGameObject(button.gameObject);
        }

        void OnDestroy() { if (open == this) open = null; }
    }
}
