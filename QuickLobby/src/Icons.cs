// The two pictures the game has none of, someone being added and a tick, drawn as the lobby is made, and the game's own arrow.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace QuickLobby
{
    static class Icons
    {
        const int Pixels = 128;
        const float Units = 24f;            // each is drawn on a square of 24 by 24, y counted downwards

        static Sprite invite, tick;

        public static Sprite Invite
        {
            get
            {
                if (!invite) invite = Paint(p => Min(
                    (p - new Vector2(9f, 7.4f)).magnitude - 4.1f,
                    Mathf.Max(Rounded(p, new Vector2(9f, 19f), new Vector2(7.6f, 6f), 5.2f), p.y - 21f),
                    Line(p, new Vector2(19.4f, 7f), new Vector2(19.4f, 13.4f), 1.2f),
                    Line(p, new Vector2(16.2f, 10.2f), new Vector2(22.6f, 10.2f), 1.2f)));
                return invite;
            }
        }

        public static Sprite Tick
        {
            get
            {
                if (!tick) tick = Paint(p => Min(
                    Line(p, new Vector2(4.5f, 12.5f), new Vector2(9.8f, 17.8f), 1.7f),
                    Line(p, new Vector2(9.8f, 17.8f), new Vector2(19.8f, 6.6f), 1.7f)));
                return tick;
            }
        }

        // shape: how far outside its edge a point is, less than nothing inside. Half a pixel either way is the soft edge.
        static Sprite Paint(Func<Vector2, float> shape)
        {
            var colours = new Color32[Pixels * Pixels];
            float unit = Units / Pixels;
            for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    float outside = shape(new Vector2((x + 0.5f) * unit, Units - (y + 0.5f) * unit)) / unit;
                    colours[y * Pixels + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(0.5f - outside)));
                }
            var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.SetPixels32(colours);
            texture.Apply(true, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Pixels, Pixels), new Vector2(0.5f, 0.5f));
            texture.hideFlags = sprite.hideFlags = HideFlags.HideAndDontSave;       // kept for the next lobby
            return sprite;
        }

        static float Min(params float[] all) { return Mathf.Min(all); }

        static float Line(Vector2 p, Vector2 a, Vector2 b, float halfThick)
        {
            var along = b - a;
            return (p - a - along * Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude)).magnitude - halfThick;
        }

        static float Rounded(Vector2 p, Vector2 middle, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x - middle.x) - half.x + radius, Mathf.Abs(p.y - middle.y) - half.y + radius);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        public static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float size)
        {
            var image = LobbyPanel.Box(parent, name, Color.white);
            image.sprite = sprite;
            LobbyPanel.Place(image.rectTransform, new Vector2(0f, 1f), x, y, size, size);
            var shadow = image.gameObject.AddComponent<Shadow>();       // as the words beside it have
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            return image;
        }
    }

    // The arrow of the game's own lobby bar: left while what is under it is closed, down while it is open.
    class Arrow
    {
        const float TurnSeconds = 0.2f, ClosedAngle = 270f;

        public static Sprite Sprite;        // the bar's own, set as the lobby is made
        readonly Image image;

        public Arrow(Transform parent, float x, float y, float size, Color colour, bool open)
        {
            image = Icons.Picture(parent, "Arrow", Sprite, 0f, 0f, size);
            image.color = colour;
            // Round its own middle.
            LobbyPanel.Place(image.rectTransform, new Vector2(0.5f, 0.5f), x + size / 2f, y + size / 2f, size, size);
            Set(open ? 360f : ClosedAngle);
        }

        public void Step(bool open)
        {
            float now = image.rectTransform.localEulerAngles.z, to = open ? 360f : ClosedAngle;
            if (now < 1f) now = 360f;       // which Unity gives back as 0
            if (now != to) Set(Mathf.MoveTowards(now, to, 90f * Cascade.Step / TurnSeconds));
        }

        void Set(float angle) { image.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle); }
    }
}
