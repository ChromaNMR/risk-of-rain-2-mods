// The icons added to the lobby: someone being added, a tick, and the arrow that opens and folds. They sit beside the game's own Edit
// pencil, so they are drawn as the lobby is made to the same recipe: a 64 pixel picture shown at 37, white, flat with cut corners,
// and one hard shadow to the lower right. Any other number of pixels looks sharper or softer than the pencil next to it.
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    static class Icons
    {
        public const float Size = 37f;
        public const float ShadowBy = 3f * Size / Pixels;
        public static readonly Color ShadowColour = new Color(0f, 0f, 0f, 0.7f);

        const int Pixels = 64;

        static Sprite invite, tick, arrow, eject;

        // Corners in pixels from the top left, y counted downwards.
        public static Sprite Invite
        {
            get
            {
                if (!invite) invite = Paint(
                    Shape(24, 11, 32, 11, 37, 16, 37, 25, 32, 30, 24, 30, 19, 25, 19, 16),                      // head
                    Shape(9, 53, 9, 42, 17, 34, 39, 34, 47, 42, 47, 53),                                        // shoulders
                    Shape(48, 11, 53, 11, 53, 17, 59, 17, 59, 22, 53, 22, 53, 28, 48, 28, 48, 22, 42, 22, 42, 17, 48, 17));
                return invite;
            }
        }

        public static Sprite Tick
        {
            get
            {
                if (!tick) tick = Paint(Shape(8, 33, 14, 27, 25, 38, 49, 14, 55, 20, 25, 50));
                return tick;
            }
        }

        public static Sprite Down
        {
            get
            {
                if (!arrow) arrow = Paint(Shape(23, 16, 41, 16, 41, 28, 49, 28, 32, 48, 15, 28, 23, 28));
                return arrow;
            }
        }

        // For Quit, which shows it at half the size of the others, so it is drawn at half the pixels.
        public static Sprite Eject
        {
            get
            {
                if (!eject) eject = Paint(Pixels / 2, Shape(32, 8, 60, 40, 4, 40), Shape(4, 48, 60, 48, 60, 60, 4, 60));
                return eject;
            }
        }

        static Vector2[] Shape(params float[] xy)
        {
            var corners = new Vector2[xy.Length / 2];
            for (int i = 0; i < corners.Length; i++) corners[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return corners;
        }

        static Sprite Paint(params Vector2[][] shapes) { return Paint(Pixels, shapes); }

        static Sprite Paint(int size, params Vector2[][] shapes)
        {
            var colours = new Color32[size * size];
            float each = (float)Pixels / size;      // the shapes are given for Pixels, whatever size they are drawn at
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float outside = float.MaxValue;
                    foreach (var shape in shapes) outside = Mathf.Min(outside, Outside(shape, new Vector2(x + 0.5f, size - y - 0.5f) * each) / each);
                    colours[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(0.5f - outside)));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(colours);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            texture.hideFlags = sprite.hideFlags = HideFlags.HideAndDontSave;       // kept for the next lobby
            return sprite;
        }

        // How far a point is from the nearest edge, less than nothing inside.
        static float Outside(Vector2[] shape, Vector2 p)
        {
            float nearest = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
            {
                Vector2 a = shape[i], b = shape[j], along = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude);
                nearest = Mathf.Min(nearest, (p - a - along * t).magnitude);
                if (a.y > p.y != b.y > p.y && p.x < along.x * (p.y - a.y) / along.y + a.x) inside = !inside;
            }
            return inside ? -nearest : nearest;
        }

        // x, y: the top left of the picture, which has some room round what is drawn in it.
        public static Image Picture(Transform parent, string name, Sprite sprite, float x, float y)
        {
            var image = LobbyPanel.Box(parent, name, Color.white);
            image.sprite = sprite;
            LobbyPanel.Place(image.rectTransform, new Vector2(0f, 1f), x, y, Size, Size);
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ShadowColour;
            shadow.effectDistance = new Vector2(ShadowBy, -ShadowBy);
            return image;
        }
    }

    // Left while what is under it is closed, down while it is open, as the arrow of the game's own lobby bar.
    class Arrow
    {
        const float TurnSeconds = 0.2f, ClosedAngle = 270f;

        // The shadow is a picture of its own, so that it still falls to the lower right when the arrow is turned.
        readonly RectTransform shadow, front;

        // x, y: the middle.
        public Arrow(Transform parent, float x, float y, bool open)
        {
            shadow = Half(parent, "Arrow Shadow", Icons.ShadowColour, x + Icons.ShadowBy, y + Icons.ShadowBy);
            front = Half(parent, "Arrow", Color.white, x, y);
            Set(open ? 360f : ClosedAngle);
        }

        static RectTransform Half(Transform parent, string name, Color colour, float x, float y)
        {
            var image = LobbyPanel.Box(parent, name, colour);
            image.sprite = Icons.Down;
            LobbyPanel.Place(image.rectTransform, new Vector2(0.5f, 0.5f), x, y, Icons.Size, Icons.Size);
            return image.rectTransform;
        }

        public void Step(bool open)
        {
            float now = front.localEulerAngles.z, to = open ? 360f : ClosedAngle;
            if (now < 1f) now = 360f;       // which Unity gives back as 0
            if (now != to) Set(Mathf.MoveTowards(now, to, 90f * LobbyCascade.Step / TurnSeconds));
        }

        void Set(float angle) { front.localEulerAngles = shadow.localEulerAngles = new Vector3(0f, 0f, angle); }
    }
}
