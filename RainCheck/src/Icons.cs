// The icons added to the lobby: someone being added, a tick, and the arrow that opens and folds. They sit beside the game's own Edit
// pencil, so they are drawn as the lobby is made to the same recipe: a 64 pixel picture shown at 37, white, flat with cut corners,
// and one hard shadow to the lower right. Any other number of pixels looks sharper or softer than the pencil next to it.
using System.Collections.Generic;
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

        // Room above Horned's picture for the horns, and round Glow's for the light, in the pixels the shapes are given in.
        public const float HornRoom = 12f, GlowRoom = 16f;
        public const int HornSteps = 25;

        static Sprite invite, tick, arrow, eject, eyes, glow;
        static readonly Sprite[] horned = new Sprite[HornSteps + 1];

        static readonly Vector2[][] person =
        {
            Shape(24, 11, 32, 11, 37, 16, 37, 25, 32, 30, 24, 30, 19, 25, 19, 16),                      // head
            Shape(9, 53, 9, 42, 17, 34, 39, 34, 47, 42, 47, 53),                                        // shoulders
            Shape(48, 11, 53, 11, 53, 17, 59, 17, 59, 22, 53, 22, 53, 28, 48, 28, 48, 22, 42, 22, 42, 17, 48, 17)
        };
        // The right one of each pair, from the head to the point. The head's middle is at 28.
        static readonly Vector2[] horn = Shape(34.8f, 16.1f, 40.5f, 11.6f, 42.8f, 3.6f, 39.9f, -4.3f, 34.8f, -10f);
        static readonly Vector2[] smallHorn = Shape(30.8f, 11.6f, 33.1f, 5.3f, 31.4f, -0.9f);

        // Corners in pixels from the top left, y counted downwards.
        public static Sprite Invite
        {
            get
            {
                if (!invite) invite = Paint(person);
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

        // Invite with horns, for the AFK panel: the big pair grows over the first four fifths of the steps, the small one over the
        // last half and a bit. HornRoom taller than the others.
        public static Sprite Horned(int step)
        {
            if (!horned[step]) horned[step] = Paint(Pixels, Pixels + (int)HornRoom, 1f, new Vector2(0f, -HornRoom), 0f, WithHorns((float)step / HornSteps));
            return horned[step];
        }

        // The light round it with its horns full grown. GlowRoom bigger than Horned on every side.
        public static Sprite Glow
        {
            get
            {
                if (!glow) glow = Paint(Pixels / 2 + (int)GlowRoom, (Pixels + (int)HornRoom) / 2 + (int)GlowRoom, 2f, new Vector2(-GlowRoom, -HornRoom - GlowRoom), GlowRoom, WithHorns(1f));
                return glow;
            }
        }

        // To go over Horned, as big as it is.
        public static Sprite Eyes
        {
            get
            {
                if (!eyes)
                {
                    var right = Shape(29.7f, 21.8f, 35.4f, 16.7f, 34.8f, 22.9f);
                    eyes = Paint(Pixels, Pixels + (int)HornRoom, 1f, new Vector2(0f, -HornRoom), 0f, right, Mirror(right));
                }
                return eyes;
            }
        }

        static Vector2[][] WithHorns(float grown)
        {
            var shapes = new List<Vector2[]>(person);
            Grow(shapes, horn, 7.4f, grown / 0.8f);
            Grow(shapes, smallHorn, 4.5f, (grown - 0.44f) / 0.56f);
            return shapes.ToArray();
        }

        // Both of a pair, as much of them as has grown, each always ending in a point. They start as stubs.
        static void Grow(List<Vector2[]> shapes, Vector2[] bones, float thick, float grown)
        {
            if (grown <= 0f) return;
            grown = Mathf.Clamp(grown, 0.2f, 1f);
            float all = 0f, run = 0f;
            for (int i = 1; i < bones.Length; i++) all += (bones[i] - bones[i - 1]).magnitude;
            float length = all * grown;
            var line = new List<Vector2> { bones[0] };
            for (int i = 1; i < bones.Length && run < length; i++)
            {
                float bone = (bones[i] - bones[i - 1]).magnitude;
                line.Add(Vector2.Lerp(bones[i - 1], bones[i], (length - run) / bone));
                run += bone;
            }
            var shape = new Vector2[2 * line.Count - 1];
            run = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                if (i > 0) run += (line[i] - line[i - 1]).magnitude;
                var way = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var side = new Vector2(-way.y, way.x) * thick / 2f * (1f - Mathf.Min(1f, run / length)) * Mathf.Min(1f, 0.45f + grown);
                shape[i] = line[i] + side;
                if (i < line.Count - 1) shape[shape.Length - 1 - i] = line[i] - side;
            }
            shape[line.Count - 1] = line[line.Count - 1];
            shapes.Add(shape);
            shapes.Add(Mirror(shape));
        }

        static Vector2[] Mirror(Vector2[] shape)
        {
            var other = new Vector2[shape.Length];
            for (int i = 0; i < shape.Length; i++) other[i] = new Vector2(56f - shape[i].x, shape[i].y);
            return other;
        }

        static Vector2[] Shape(params float[] xy)
        {
            var corners = new Vector2[xy.Length / 2];
            for (int i = 0; i < corners.Length; i++) corners[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return corners;
        }

        static Sprite Paint(params Vector2[][] shapes) { return Paint(Pixels, shapes); }

        // The shapes are given for Pixels, whatever size they are drawn at.
        static Sprite Paint(int size, params Vector2[][] shapes) { return Paint(size, size, (float)Pixels / size, Vector2.zero, 0f, shapes); }

        // each: how much of the shapes' own pixels one of the picture's covers. corner: where its top left is among them.
        // soft: how far it fades out round the shapes, or 0 for a clean edge.
        static Sprite Paint(int wide, int tall, float each, Vector2 corner, float soft, params Vector2[][] shapes)
        {
            var colours = new Color32[wide * tall];
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    float outside = float.MaxValue;
                    foreach (var shape in shapes) outside = Mathf.Min(outside, Outside(shape, new Vector2(x + 0.5f, tall - y - 0.5f) * each + corner));
                    float there = Mathf.Clamp01(soft > 0f ? 1f - outside / soft : 0.5f - outside / each);
                    colours[y * wide + x] = new Color32(255, 255, 255, (byte)(255f * (soft > 0f ? there * there : there)));
                }
            var texture = new Texture2D(wide, tall, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(colours);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, wide, tall), new Vector2(0.5f, 0.5f));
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
