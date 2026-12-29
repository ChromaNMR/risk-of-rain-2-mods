// Fades the crosshair out while the scoreboard is open. It is in the middle of the screen, so it shows through the scoreboard's rows,
// or lies on the big graph when there are three players or fewer.
using ChromaShared;
using RoR2;
using RoR2.UI;
using UnityEngine;

namespace PartyDamage
{
    static class Crosshair
    {
        static readonly Glide shown = new Glide(1f);
        static CanvasGroup group;       // only while it is faded, so the crosshair is left alone the rest of the time

        // Every frame while hosting. `wanted` is whether it may be hidden at all.
        public static void Animate(bool wanted)
        {
            var hud = HUD.readOnlyInstanceList.Count > 0 ? HUD.readOnlyInstanceList[0] : null;
            bool hide = wanted && Board.Open(hud);
            if (!group)
            {
                if (!hide) return;
                // What holds the crosshair, because the game makes a new one for each survivor and for sprinting.
                var aim = hud.GetComponentInChildren<CrosshairManager>();
                if (!aim || !aim.container) return;
                group = aim.container.GetComponent<CanvasGroup>();
                if (!group) group = aim.container.gameObject.AddComponent<CanvasGroup>();
                shown.Set(1f);
            }
            shown.To(hide ? 0f : 1f, Motion.PartSeconds, 0f);
            shown.Step(Motion.Step);
            group.alpha = shown.Value;
            if (!hide && !shown.Moving) group = null;
        }
    }
}
