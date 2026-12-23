// A number on its way to another, slow at both ends. The box under the Lobby title and the sections below it all move by one, so
// what starts together lands together.
using UnityEngine;

namespace QuickLobby
{
    class Glide
    {
        float from, startSpeed, speed, clock, seconds, wait;

        public float Value { get; private set; }
        public float Target { get; private set; }
        public bool Moving { get; private set; }

        public Glide(float value) { Value = Target = value; }

        // wait: before it sets off.
        public void To(float target, float seconds, float wait)
        {
            Target = target;
            from = Value;
            startSpeed = wait > 0f ? 0f : speed;    // carries on at the speed it had, so a press halfway doesn't jolt it
            this.seconds = seconds;
            this.wait = wait;
            clock = 0f;
            Moving = true;
        }

        public void Step(float step)
        {
            if (!Moving) return;
            if (wait > 0f)
            {
                wait -= step;
                speed = 0f;
                return;
            }
            clock += step;
            float s = Mathf.Clamp01(clock / seconds), s2 = s * s, s3 = s2 * s;
            Value = Mathf.Max(0f, (2f * s3 - 3f * s2 + 1f) * from + (s3 - 2f * s2 + s) * seconds * startSpeed + (3f * s2 - 2f * s3) * Target);
            speed = ((6f * s2 - 6f * s) * (from - Target) + (3f * s2 - 4f * s + 1f) * seconds * startSpeed) / seconds;
            if (s < 1f) return;
            Value = Target;
            speed = 0f;
            Moving = false;
        }
    }
}
