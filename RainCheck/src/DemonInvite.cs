// The invite button on the AFK panel, turning into a demon as the bar climbs: it grows horns, goes red, opens its eyes and glows
// from HAHAHA on. It goes over the button and its picture, so once the title is back they are as they were.
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    class DemonInvite
    {
        // Tune it here. When: how far along the bar, from 0 to 8, one for each line, and HAHAHA at 8.
        const float HornsFrom = 2f, HornsTo = 7f, RedFrom = 4.3f, RedTo = 7.7f, EyesFrom = 6f, EyesTo = 6.6f, Lines = 8f;
        const float BeatSpeed = 5f, ShakeSpeed = 31f, ShakeBy = 0.3f;       // the glow, under once a second, and the trembling
        static readonly Color Red = new Color(1f, 0.2f, 0.16f, 1f), Back = new Color(0.19f, 0.02f, 0.035f, 1f), Edge = new Color(0.84f, 0.15f, 0.13f, 1f);
        static readonly Color Light = new Color(1f, 0.16f, 0.08f, 1f), EyesShut = new Color(0.1f, 0.012f, 0.024f, 1f), EyesLit = new Color(1f, 0.89f, 0.36f, 1f);
        const float GlowLeast = 0.25f, GlowMost = 0.45f;    // how strong the glow is, at each end of its beat
        const float BackMost = 0.9f;        // so the button still lights up under the mouse

        const float Scale = Icons.Size / 64f, EyeLine = 20f;

        readonly Image picture, back, edge, glow, horned, eyes;
        readonly Color edgeWas;
        readonly Vector2 home;

        // picture: the button's own, which this takes the place of.
        public DemonInvite(Transform button, Image picture)
        {
            this.picture = picture;
            if (!picture) return;
            var fill = button.GetComponent<Image>();
            edge = button.GetComponentsInChildren<Image>(true).FirstOrDefault(p => p.name == "BaseOutline");
            if (edge) edgeWas = edge.color;

            back = LobbyPanel.Box(button, "Demon Back", Color.clear);
            if (fill) { back.sprite = fill.sprite; back.type = fill.type; back.material = fill.material; }
            var rt = back.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsFirstSibling();

            float room = Icons.GlowRoom, tall = 64f + Icons.HornRoom;
            var corner = picture.rectTransform.anchoredPosition;
            glow = Over("Demon Glow", Icons.Glow, corner, -room, -Icons.HornRoom - room, 64f + 2f * room, tall + 2f * room, 1f);
            horned = Over("Demon", Icons.Horned(0), corner, 0f, -Icons.HornRoom, 64f, tall, 1f);
            home = horned.rectTransform.anchoredPosition;
            var shadow = horned.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Icons.ShadowColour;
            shadow.effectDistance = new Vector2(Icons.ShadowBy, -Icons.ShadowBy);
            // They open from their middle.
            eyes = Over("Demon Eyes", Icons.Eyes, corner, 0f, EyeLine, 64f, tall, 1f - (EyeLine + Icons.HornRoom) / tall);
            Step(0f);
        }

        // x, y: where the pivot goes, in the pixels the icons are drawn in, from the picture's top left corner.
        Image Over(string name, Sprite sprite, Vector2 corner, float x, float y, float wide, float tall, float pivot)
        {
            var image = LobbyPanel.Box(picture.transform.parent, name, Color.clear);
            image.sprite = sprite;
            LobbyPanel.Place(image.rectTransform, new Vector2(0f, pivot), corner.x + x * Scale, -corner.y + y * Scale, wide * Scale, tall * Scale);
            return image;
        }

        // along: how far it is to HAHAHA, 0 to 1. At 0 the button is as it was.
        public void Step(float along)
        {
            if (!picture) return;
            float at = along * Lines, red = Mathf.InverseLerp(RedFrom, RedTo, at);
            // A tick for a sent invite is left alone, and comes with no horns.
            bool person = picture.sprite == Icons.Invite, demon = person && at >= HornsFrom, end = demon && along >= 1f;
            picture.enabled = !demon;
            horned.enabled = demon;
            back.color = new Color(Back.r, Back.g, Back.b, BackMost * red);
            if (edge) edge.color = Color.Lerp(edgeWas, Edge, red);

            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * BeatSpeed), open = Mathf.InverseLerp(EyesFrom, EyesTo, at);
            glow.enabled = end;
            glow.color = new Color(Light.r, Light.g, Light.b, Mathf.Lerp(GlowLeast, GlowMost, beat) * picture.color.a);
            eyes.enabled = demon && open > 0f;
            eyes.color = end ? EyesLit : EyesShut;
            eyes.rectTransform.localScale = new Vector3(1f, open, 1f);
            if (!demon) return;
            horned.sprite = Icons.Horned(Mathf.FloorToInt(Mathf.InverseLerp(HornsFrom, HornsTo, at) * Icons.HornSteps));
            var colour = Color.Lerp(picture.color, Red, red);
            colour.a = picture.color.a;     // fainter while it can't be pressed
            horned.color = colour;
            var shake = new Vector2(end ? Mathf.Sin(Time.unscaledTime * ShakeSpeed) * ShakeBy : 0f, 0f);
            horned.rectTransform.anchoredPosition = home + shake;
            eyes.rectTransform.anchoredPosition = new Vector2(home.x + shake.x, eyes.rectTransform.anchoredPosition.y);
        }
    }
}
