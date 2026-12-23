// Keeps the mouse free while this mod moves between the menu and a lobby. The game locks it to the middle of the screen
// whenever no menu is asking for a pointer, which includes the moment after one scene's menus go and before the next one's
// open, so it jumped there each time.
using System.Collections;
using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuickLobby
{
    static class Pointer
    {
        const float LoadWithin = 10f;       // seconds for the next scene to load before the game has its mouse back
        const float MenuWithin = 3f;        // and then for its menus to open

        static bool holding, loaded;
        static float until;

        public static void KeepFree()
        {
            loaded = false;
            until = Time.realtimeSinceStartup + LoadWithin;
            if (!holding) Plugin.Instance.StartCoroutine(Hold());
        }

        // Counts as one more open menu until the new scene has one of its own. The game reads both of these for the lock, and
        // both outlive the scene. They are the same one except with several local players, and that must count once, or
        // this takes its own hold for the new scene's menu and lets go too soon.
        static IEnumerator Hold()
        {
            var mouse = MPEventSystemManager.kbmEventSystem;
            var combined = MPEventSystemManager.combinedEventSystem;
            if (!mouse || !combined) yield break;
            if (combined == mouse) combined = null;
            holding = true;
            mouse.cursorOpenerCount++;
            if (combined) combined.cursorOpenerCount++;
            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                while (Time.realtimeSinceStartup < until && !(loaded && mouse && mouse.cursorOpenerCount > 1)) yield return null;
            }
            finally
            {
                SceneManager.sceneLoaded -= OnLoaded;
                if (mouse) mouse.cursorOpenerCount--;
                if (combined) combined.cursorOpenerCount--;
                holding = false;
            }
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            loaded = true;
            until = Time.realtimeSinceStartup + MenuWithin;
        }
    }
}
