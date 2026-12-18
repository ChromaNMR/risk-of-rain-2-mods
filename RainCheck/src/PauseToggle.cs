// The game's Pause button as a live toggle. In multiplayer any player can pause or unpause, from their own menu,
// while anyone's menu is open, so the button has to follow the game's state rather than its own clicks: "Pause"
// while the game runs, "Unpause" while it is paused, in the game's own button colour. Resume gets a green fill, so it
// is the one button that stands out. The game itself greys the button out once paused and, when Pause On Escape paused on open,
// misses its own label change, leaving a dead "Pause" button: the confusion this replaces.
using System;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RainCheck
{
    class PauseToggle : MonoBehaviour
    {
        // Tune the colour here: a solid fill drawn inside Resume's frame, behind its label.
        static readonly Color ResumeFill = new Color(0.15f, 0.6f, 0.2f, 1f);      // Resume: green
        const float Inset = 4f;     // keeps the game's frame and hover outline visible around the fill

        PauseScreenController psc;
        HGButton pauseButton;
        LanguageTextMeshController pauseLabel;
        bool? shownPaused;

        public static void Attach(PauseScreenController psc)
        {
            if (!psc || psc.GetComponent<PauseToggle>()) return;
            var t = psc.gameObject.AddComponent<PauseToggle>();
            t.psc = psc;
            var tr = Traverse.Create(psc);
            var resume = tr.Field("resumeButton").GetValue<HGButton>();
            if (resume) AddFill(resume.gameObject, ResumeFill);

            var pauseObject = tr.Field("pauseButtonObject").GetValue<GameObject>();
            t.pauseButton = tr.Field("pauseButton").GetValue<HGButton>();
            t.pauseLabel = tr.Field("pauseLabel").GetValue<LanguageTextMeshController>();
            if (!pauseObject || !pauseObject.activeSelf || !t.pauseButton)
            {
                Plugin.Log.LogInfo("Pause menu: no Pause button to turn into a toggle (single player, or multiplayer pause not allowed)");
                return;
            }
            // The button's own click only ever pauses. Its saved listener is switched off and replaced by one that
            // does whatever the button currently shows.
            var click = t.pauseButton.onClick;
            for (int i = 0; i < click.GetPersistentEventCount(); i++) click.SetPersistentListenerState(i, UnityEventCallState.Off);
            click.AddListener(new UnityAction(t.OnClick));
            Plugin.Log.LogInfo("Pause menu: Pause button is now a Pause/Unpause toggle");
        }

        void OnClick()
        {
            try
            {
                var stop = PauseStopController.instance;
                if (!stop) return;
                stop.Pause(!stop.isPaused);
            }
            catch (Exception e) { Plugin.Log.LogError("Pause toggle failed: " + e); }
        }

        // After the game's own handlers, which disable the button and set its label whenever anyone pauses or unpauses.
        void LateUpdate()
        {
            if (!pauseButton) return;
            var stop = PauseStopController.instance;
            if (!stop) return;
            bool paused = stop.isPaused;
            bool canControl = stop.canControlPause;
            if (pauseButton.interactable != canControl) pauseButton.interactable = canControl;
            if (shownPaused == paused) return;
            shownPaused = paused;
            string text = paused ? "Unpause" : "Pause";
            // Plain text works as a token: an unknown token displays as itself.
            if (pauseLabel) pauseLabel.token = text;
            foreach (var tmp in pauseButton.GetComponentsInChildren<TMPro.TMP_Text>(true)) tmp.text = text;
        }

        // A solid fill as the button's first child, so it sits behind the label and any hover outline.
        internal static Image AddFill(GameObject button, Color colour)
        {
            var existing = button.transform.Find("RainCheckFill");
            if (existing) { var img = existing.GetComponent<Image>(); img.color = colour; return img; }
            var go = new GameObject("RainCheckFill", typeof(RectTransform));
            go.transform.SetParent(button.transform, false);
            go.transform.SetAsFirstSibling();
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(Inset, Inset);
            rt.offsetMax = new Vector2(-Inset, -Inset);
            var image = go.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }
    }
}
