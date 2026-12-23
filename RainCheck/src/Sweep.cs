// The way from the main menu into the lobby. The game's own camera move to the multiplayer menu plays while the screen goes
// black, and the lobby loads behind the black. The game stops for half a second there, so nothing that moves may be in sight.
using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using RoR2.UI.MainMenu;
using UnityEngine;

namespace RainCheck
{
    static class Sweep
    {
        // Tune the way out here, in seconds. Black by 0.6: after that the camera passes glowing specks on its way into the room
        // behind the multiplayer menu, and they show up against the black.
        const float ClearSeconds = 0.25f;   // the camera moving with nothing over it
        const float FadeSeconds = 0.35f;    // going black
        const float SmoothFrame = 0.04f;    // a frame no longer than this counts as the lobby running smoothly
        const float SmoothWithin = 1f;      // and how long to wait for that before showing the lobby anyway

        static FieldInfo cameraTimer, blackness, slideTime, slideLength;
        static FadeToBlackOffset veil;
        static Canvas[] pointer = new Canvas[0];

        public static void FindFields()
        {
            cameraTimer = Find(typeof(MainMenuController), "camTransitionTimer");
            blackness = Find(typeof(FadeToBlackManager), "alpha");
            slideTime = Find(typeof(UIJuice), "transitionStopwatch");
            slideLength = Find(typeof(UIJuice), "transitionDuration");
        }

        static FieldInfo Find(Type type, string name)
        {
            var field = AccessTools.Field(type, name);
            if (field == null) throw new MissingFieldException("The game changed: " + type.Name + "." + name + " not found");
            return field;
        }

        // The game moves the camera by itself, since the press asked for the multiplayer menu.
        public static IEnumerator Out(MainMenuController menu)
        {
            // Added on top of the game's own fade, which goes black too soon for the move to be seen.
            var go = new GameObject("RainCheckFade");
            UnityEngine.Object.DontDestroyOnLoad(go);
            veil = go.AddComponent<FadeToBlackOffset>();
            for (float t = 0f; t < ClearSeconds + FadeSeconds && menu; t += Time.deltaTime)
            {
                veil.value = Mathf.SmoothStep(0f, 1f, (t - ClearSeconds) / FadeSeconds);
                KeepMenuShut(menu);
                yield return null;
            }
            veil.value = 1f;
            KeepMenuShut(menu);
            yield return null;      // so that a black frame has been drawn
            var events = MPEventSystemManager.kbmEventSystem;
            var indicator = events ? events.GetComponentInChildren<CursorIndicatorController>(true) : null;
            if (indicator) pointer = indicator.GetComponentsInChildren<Canvas>(true);
            foreach (var c in pointer) c.enabled = false;
        }

        // The multiplayer menu opens when this runs out, and would make a Steam lobby of its own.
        public static void KeepMenuShut(MainMenuController menu)
        {
            if (menu) cameraTimer.SetValue(menu, 1f);
        }

        // The game is fully black by itself from the moment the lobby loads, and stays so for a second after it is ready. This
        // cuts that short once the lobby has stopped stuttering.
        public static IEnumerator In()
        {
            DropVeil();
            float until = Time.realtimeSinceStartup + SmoothWithin;
            for (int smooth = 0; smooth < 3 && Time.realtimeSinceStartup < until; )
            {
                yield return null;
                smooth = Time.unscaledDeltaTime < SmoothFrame ? smooth + 1 : 0;
            }
            FinishSlides();
            yield return null;      // the panels move on their next update
            blackness.SetValue(null, Mathf.Min((float)blackness.GetValue(null), 1f));
        }

        // The lobby's side panels slide in when it opens. The game's own second of black hides nearly all of that, but this shows
        // the lobby sooner, so they are put where they end up while it is still black.
        static void FinishSlides()
        {
            var lobby = UnityEngine.Object.FindObjectOfType<CharacterSelectController>();
            if (!lobby) return;
            foreach (var slide in lobby.GetComponentsInChildren<UIJuice>())
                if (slide.enabled) slideTime.SetValue(slide, slideLength.GetValue(slide));
        }

        // Always runs last, also when hosting failed, or the screen would stay black.
        public static void End()
        {
            DropVeil();
            foreach (var c in pointer) if (c) c.enabled = true;
            pointer = new Canvas[0];
        }

        static void DropVeil()
        {
            if (!veil) return;
            veil.value = 0f;
            UnityEngine.Object.Destroy(veil.gameObject);
            veil = null;
        }
    }
}
