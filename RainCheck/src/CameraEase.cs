// Checkpoint & End removes every character at once. Each camera then loses its target, and with it any view the
// target's items gave it: Spinel Tonic's wider view snapped back to normal in a single frame. This holds the view
// each camera had just before the removal and eases it to the normal view over the time left before the end
// screen. Only cameras on this PC: other players' cameras run on their own game and still snap.
using System.Collections.Generic;
using RoR2;
using UnityEngine;

namespace RainCheck
{
    static class CameraEase
    {
        static readonly Dictionary<CameraRigController, float> startFov = new Dictionary<CameraRigController, float>();
        static float startTime, duration;

        // Called in the frame the characters are removed, before the cameras next update.
        public static void Begin(float seconds)
        {
            startFov.Clear();
            foreach (var rig in CameraRigController.readOnlyInstancesList)
                if (rig && rig.sceneCam) startFov[rig] = rig.sceneCam.fieldOfView;
            startTime = Time.unscaledTime;
            duration = Mathf.Max(0.1f, seconds);
            if (startFov.Count > 0) Plugin.Log.LogInfo("Checkpoint & End: easing " + startFov.Count + " camera view(s) back over " + duration.ToString("F1") + " s");
        }

        public static void End() { startFov.Clear(); }

        // After CameraRigController.SetCameraState has set the view the game wants: blend from the held view to it.
        public static void AfterSetCameraState(CameraRigController rig)
        {
            if (startFov.Count == 0 || !rig || !rig.sceneCam) return;
            float from;
            if (!startFov.TryGetValue(rig, out from)) return;
            float t = (Time.unscaledTime - startTime) / duration;
            if (t >= 1f) { startFov.Remove(rig); return; }
            rig.sceneCam.fieldOfView = Mathf.Lerp(from, rig.sceneCam.fieldOfView, Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
