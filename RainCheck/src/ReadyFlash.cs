// Flashes the lobby's Ready button white, for the HAHAHA bar's line about it. A white copy of the button's own shape goes over the
// button and under its words, so the game's own colours for it are never touched.
using HarmonyLib;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    static class ReadyFlash
    {
        // Tune it here. Once a second is well under the 3 that can set off a seizure.
        const float Every = 1f, Brightest = 0.65f;
        const int Times = 10;       // and then it stays still, however long the line is up

        static Image over;
        static float clock, nextLookup;
        static bool was;
        static int left;

        // Every frame. One that is under way is finished, so it never cuts off.
        public static void Step(bool on)
        {
            if (on && !was) left = Times;
            was = on;
            on = on && left > 0;
            if (!over)
            {
                if (!on || Time.unscaledTime < nextLookup) return;
                nextLookup = Time.unscaledTime + 1f;
                over = Make();
                if (!over) return;
            }
            if (!over.gameObject.activeSelf)
            {
                if (!on) return;
                clock = 0f;
                over.gameObject.SetActive(true);
            }
            int flashes = Mathf.FloorToInt(clock / Every);
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (Mathf.FloorToInt(clock / Every) > flashes && (--left <= 0 || !on)) { over.gameObject.SetActive(false); return; }
            over.color = new Color(1f, 1f, 1f, Brightest * (0.5f - 0.5f * Mathf.Cos(clock / Every * 2f * Mathf.PI)));
        }

        static Image Make()
        {
            var lobby = Object.FindObjectOfType<CharacterSelectController>();
            var ready = lobby ? Traverse.Create(lobby).Field("readyButton").GetValue<MPButton>() : null;
            var shape = ready ? ready.GetComponent<Image>() : null;
            if (!shape) return null;
            var made = LobbyPanel.Box(ready.transform, "RainCheck Flash", Color.clear);
            made.sprite = shape.sprite;
            made.type = shape.type;
            made.pixelsPerUnitMultiplier = shape.pixelsPerUnitMultiplier;
            made.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            made.transform.SetAsFirstSibling();
            var rt = made.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            made.gameObject.SetActive(false);
            return made;
        }
    }
}
