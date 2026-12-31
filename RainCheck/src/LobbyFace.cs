// What RainCheck's button under Ready shows (LobbyStatus.cs decides which): the drop, then either the raincheck logo with a line
// under it, or the stage's picture with its name, number and time. A change rolls in: the background turns once, and everything
// written slots in after it, a word or a number at a time, across the button's whole height.
// Names and numbers are pictures made by scripts/raincheck-art.py. A name without one, from another language or another mod's
// stage, is written in the game's font.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RainCheck
{
    // Everything in here is placed in the pixels of a 4K screen, y counted downwards, and scaled to the button's real width.
    class LobbyFace : MonoBehaviour
    {
        public const float Width = 508f, Height = 128f;

        // Tune the colours here. The colours of the names are in scripts/raincheck-art.py, since they are part of the pictures.
        static readonly Color Corner = new Color32(0x5f, 0x64, 0x82, 255);
        static readonly Color LitCorner = Color.white;                      // under the pointer, and while the saves screen is open
        static readonly Color Lit = new Color(1f, 1f, 1f, 0.012f);          // over the whole button, under the pointer
        static readonly Color[] Plain = { new Color32(0x2a, 0x2d, 0x34, 255), new Color32(0x21, 0x23, 0x28, 255), new Color32(0x14, 0x15, 0x18, 255) };   // top, just above the middle, bottom
        static readonly Color Dark = new Color(0.25f, 0.26f, 0.3f, 0.1f);   // over a stage's picture, all of it, so that its black end is the plain one's dark grey
        static readonly Color White = Color.white, Blue = new Color32(0x5b, 0x93, 0xff, 255);

        // And the motion, in seconds.
        const float TurnSeconds = 0.43f, SlotSeconds = 0.4f, First = 0.13f, WordGap = 0.095f, NumberGap = 0.048f;

        const float Left = 108f, Right = 486f, Pad = 12f, Tall = 72f;       // Pad and Tall are the pictures' own margin and height
        const float LogoTop = 20f, LogoTall = 50f, LogoCut = 0.392f;        // LogoCut: where its white word ends and its blue one starts
        const float ArtScale = 4f, LogoMargin = 4f;                         // how large the pictures are drawn, and the logo's own margin

        delegate float Curve(float t);
        static readonly Curve turn = t => Bezier(t, 0.45f, 0.05f, 0.3f, 1f), slotUp = t => Bezier(t, 0.2f, 1.22f, 0.4f, 1f),
            slotDown = t => Bezier(t, 0.2f, 1.1f, 0.4f, 1f), leave = t => Bezier(t, 0.5f, 0f, 0.9f, 0.5f), land = t => Bezier(t, 0.3f, 1.35f, 0.45f, 1f);

        class Piece
        {
            public RectTransform Rect;
            public float Y, Gap;        // where it belongs, and how long the one after it waits
        }

        class Motion
        {
            public Piece Piece;
            public float From, To, Wait, Seconds, Clock;
            public Curve Curve;
            public bool Last;           // it is gone once this ends
        }

        // One background and everything written on it.
        class Layer
        {
            public Piece All, Back;
            public bool Logo, Open;
            public Paint Paint;
            public List<Piece> Written = new List<Piece>();
        }

        readonly List<Motion> motions = new List<Motion>();
        readonly RawImage[] corners = new RawImage[4];
        RawImage drop;
        RectTransform page, box;
        Mask mask;
        Cutout cutout;
        Layer layer, leaving;
        string shown;
        SaveFile lastSave;
        string lastNote;
        Color lastColour;
        bool lastOpen;
        float asked, askedSince;        // a size the button has just become, and when

        // What the button switches on under the pointer.
        public GameObject Hover { get; private set; }

        public static LobbyFace Add(GameObject button)
        {
            var face = button.AddComponent<LobbyFace>();
            face.page = Ui.Part(button.transform, "Face", 0f, 0f, Width, Height);
            // A Mask, since the lobby's panels are turned. Only while something moves: it cuts hard, which would show as steps on
            // the button's edge.
            face.box = Ui.Part(face.page, "Box", 0f, 0f, Width, Height);
            face.cutout = face.box.gameObject.AddComponent<Cutout>();
            face.cutout.raycastTarget = false;
            face.cutout.Height = Height;
            face.mask = face.box.gameObject.AddComponent<Mask>();
            face.mask.showMaskGraphic = false;
            face.Cut(false);
            face.drop = Blank(face.page);
            var lit = Ui.Box(face.page, "Hover", 0f, 0f, Width, Height, Lit);
            face.Hover = lit.gameObject;
            face.Hover.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                bool right = i % 2 == 1, low = i > 1;
                var image = face.corners[i] = Blank(face.page);
                image.rectTransform.anchoredPosition = new Vector2(right ? Width : 0f, low ? -Height : 0f);
                image.rectTransform.localScale = new Vector3(right ? -1f : 1f, low ? -1f : 1f, 1f);
            }
            return face;
        }

        // To the button's own width, with everything on whole pixels of the screen, or its edges would be soft. `there`: the
        // button's top left corner and `pixelsWide` its width, both on the screen.
        public void Fit(float width, Vector2 there, float pixelsWide)
        {
            float scale = width / Width, now = pixelsWide / Width;
            page.localScale = new Vector3(scale, scale, 1f);
            if (now <= 0f) return;
            page.anchoredPosition = new Vector2(Mathf.Round(there.x) - there.x, Mathf.Round(there.y) - there.y) * (width / pixelsWide);
            if (drop.texture && Mathf.Abs(now - pixels) * Width < 0.5f) return;
            // The pictures are cut to size again for another screen size or HUD scale, once it has settled.
            if (drop.texture)
            {
                if (Mathf.Abs(now - asked) * Width > 0.5f) { asked = now; askedSince = Time.unscaledTime; }
                if (Time.unscaledTime - askedSince < 0.3f) return;
            }
            pixels = now;
            foreach (var old in art.Values) if (old) Destroy(old);
            art.Clear();
            Fill(drop, "drop", 25f - 16f, 22f - 16f, 112f);
            foreach (var corner in corners)
            {
                var t = Art("corner", 32f);
                corner.texture = t;
                corner.rectTransform.sizeDelta = new Vector2(t.width, t.height) / pixels;
            }
            if (shown == null) return;
            motions.Clear();
            if (leaving != null) Gone(leaving.All.Rect);
            Gone(layer.All.Rect);
            leaving = layer = null;
            shown = null;
            Cut(false);
            Show(lastSave, lastNote, lastColour, lastOpen);
        }

        // A save, or without one the logo with `note` under it. open: raindrop on paint, in place of the logo.
        public void Show(SaveFile save, string note, Color noteColour, bool open)
        {
            string place = save == null ? null : Names.Place(save), clock = save == null ? null : Names.Clock(save.Run.Stopwatch);
            int stage = save == null ? 0 : save.Run.StageClearCount + 1;
            string now = save == null ? note + "|" + open : save.Run.Scene + "|" + place + "|" + stage + "|" + clock;
            if (now == shown) return;
            bool roll = shown != null, logo = save == null;
            lastSave = save;
            lastNote = note;
            lastColour = noteColour;
            lastOpen = open;
            shown = now;

            // From logo to logo it stays still, and only the line under it changes, by way of the edge nearest to it.
            if (roll && logo && layer.Logo)
            {
                float edge = Height - 72f, start = 0.23f;
                int i = 0;
                if (open != layer.Open) { Become(open); start = 0.32f; }
                foreach (var old in layer.Written.Skip(2)) Move(old, Offset(old), edge, 0.035f * i++, 0.22f, leave, true);
                layer.Written.RemoveRange(2, layer.Written.Count - 2);
                var line = Line(layer.All.Rect, note, noteColour);
                layer.Written.AddRange(line);
                i = 0;
                foreach (var piece in line) Move(piece, edge, 0f, start + 0.07f * i++, 0.34f, slotUp, false);
                Cut(true);
                return;
            }

            var before = layer;
            layer = new Layer { Logo = logo, Open = open };
            layer.All = new Piece { Rect = Ui.Part(box, "Layer", 0f, 0f, Width, Height) };
            layer.Back = new Piece { Rect = Ui.Part(layer.All.Rect, "Back", 0f, 0f, Width, Height) };
            var inside = layer.All.Rect;
            Background(layer.Back.Rect, save);
            if (logo)
            {
                if (open) layer.Paint = Paint.Add(layer.Back.Rect, true);
                layer.Written.Add(open ? Raindrop(inside, 0) : Half(inside, 0f, LogoCut));
                layer.Written.Add(open ? Raindrop(inside, 1) : Half(inside, LogoCut, 1f));
                layer.Written.AddRange(Line(inside, note, noteColour));
            }
            else
            {
                layer.Written.AddRange(Written(inside, place, Left, 17f, 46f, 40f, Right - Left, i => i > 0 ? Blue : White));
                layer.Written.AddRange(Numbers(inside, "Stage", stage.ToString(CultureInfo.InvariantCulture), clock));
            }
            if (!roll) return;

            // Nothing written ever crosses anything else. A stage comes up from below, the top line first. The logo comes down from
            // above, so there the line under it goes first.
            if (leaving != null) Drop(leaving);
            leaving = before;
            float way = logo ? -Height : Height, wait = First;
            Move(before.All, 0f, -way, 0f, TurnSeconds, turn, true);
            Move(layer.Back, way, 0f, 0f, TurnSeconds, turn, false);
            foreach (var piece in logo ? layer.Written.Skip(2).Concat(layer.Written.Take(2)) : layer.Written)
            {
                Move(piece, way, 0f, wait, SlotSeconds, logo ? slotDown : slotUp, false);
                wait += piece.Gap;
            }
            Cut(true);
        }

        // "rain" never moves. What is after it lifts out, the other half drops into its place, and the paint spreads or goes.
        void Become(bool open)
        {
            layer.Open = open;
            var old = layer.Written[1];
            Move(old, Offset(old), -Height, 0f, 0.24f, leave, true);
            layer.Written[1] = open ? Raindrop(layer.All.Rect, 1) : Half(layer.All.Rect, LogoCut, 1f);
            Move(layer.Written[1], -Height, 0f, 0.23f, 0.46f, land, false);
            if (!layer.Paint) layer.Paint = Paint.Add(layer.Back.Rect, false);
            layer.Paint.Going = !open;
        }

        void Update()
        {
            bool lit = SavesScreen.InLobby || Hover.activeSelf;
            foreach (var corner in corners) corner.color = lit ? LitCorner : Corner;
            if (motions.Count == 0) return;
            foreach (var m in motions.ToArray())
            {
                if (!m.Piece.Rect) { motions.Remove(m); continue; }
                m.Clock += LobbyCascade.Step;
                float t = Mathf.Clamp01((m.Clock - m.Wait) / m.Seconds);
                Put(m.Piece, Mathf.LerpUnclamped(m.From, m.To, m.Curve(t)));
                if (t < 1f) continue;
                motions.Remove(m);
                if (!m.Last) continue;
                Gone(m.Piece.Rect);
                if (leaving != null && leaving.All == m.Piece) leaving = null;
            }
            if (motions.Count == 0) Cut(false);
        }

        void Cut(bool on) { cutout.enabled = mask.enabled = on; }

        void Move(Piece piece, float from, float to, float wait, float seconds, Curve curve, bool last)
        {
            motions.RemoveAll(m => m.Piece == piece);
            motions.Add(new Motion { Piece = piece, From = from, To = to, Wait = wait, Seconds = seconds, Curve = curve, Last = last });
            Put(piece, from);
        }

        static void Put(Piece piece, float offset) { piece.Rect.anchoredPosition = new Vector2(piece.Rect.anchoredPosition.x, -piece.Y - offset); }

        static float Offset(Piece piece) { return -piece.Rect.anchoredPosition.y - piece.Y; }

        void Drop(Layer old)
        {
            motions.RemoveAll(m => m.Piece == old.All || m.Piece == old.Back || old.Written.Contains(m.Piece));
            Gone(old.All.Rect);
        }

        static void Gone(RectTransform part)
        {
            if (!part) return;
            part.gameObject.SetActive(false);
            Destroy(part.gameObject);
        }

        static Piece PieceOf(RectTransform rect, float gap) { return new Piece { Rect = rect, Y = -rect.anchoredPosition.y, Gap = gap }; }

        // ---- What is on it ----

        static void Background(RectTransform parent, SaveFile save)
        {
            if (save != null)
            {
                Ui.Box(parent, "Black", 0f, 0f, Width, Height, Color.black);
                SavesScreen.Picture(parent, save, 0f, 0f, Width, Height).gameObject.AddComponent<Shading>();
                Ui.Box(parent, "Dark", 0f, 0f, Width, Height, Dark);
                return;
            }
            var plain = Ui.Part(parent, "Plain", 0f, 0f, Width, Height).gameObject.AddComponent<RawImage>();
            plain.texture = PlainTexture();
            plain.raycastTarget = false;
            plain.gameObject.AddComponent<Feather>();
        }

        static Piece Half(Transform parent, float from, float to)
        {
            var t = Art("logo", LogoTall + 2f * LogoMargin);
            float wide = t.width / pixels, whole = wide - 2f * LogoMargin;
            return Slice(parent, t, Left - LogoMargin, LogoTop - LogoMargin, from > 0f ? LogoMargin + from * whole : 0f, to < 1f ? LogoMargin + to * whole : wide, WordGap);
        }

        // raindrop, before its cut or after it. It is the logo's size, and stands where that does.
        static Piece Raindrop(Transform parent, int half)
        {
            var entry = Entries()["raindrop"];
            var t = Art(entry.File, Tall);
            float cut = entry.Cuts[0] + Pad;
            return Slice(parent, t, Left - Pad, entry.Top, half == 0 ? 0f : cut, half == 0 ? cut : t.width / pixels, WordGap);
        }

        static List<Piece> Line(Transform parent, string note, Color colour) { return Written(parent, note, Left + 2f, 76f, 38f, 27f, Right - Left - 2f, i => colour); }

        // A picture of these exact words, cut up between them, or the words in the game's font, which is all that top, tall, size
        // and colour are for. colour is asked with 0 for every word but the last.
        static List<Piece> Written(Transform parent, string words, float x, float top, float tall, float size, float room, Func<int, Color> colour)
        {
            Entry entry;
            if (Entries().TryGetValue(words, out entry))
            {
                var t = Art(entry.File, Tall);
                var cuts = new List<float> { 0f };
                cuts.AddRange(entry.Cuts.Select(c => c + Pad));
                cuts.Add(t.width / pixels);
                var made = new List<Piece>();
                for (int i = 0; i + 1 < cuts.Count; i++) made.Add(Slice(parent, t, x - Pad, entry.Top, cuts[i], cuts[i + 1], WordGap));
                return made;
            }

            var each = words.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var labels = each.Select((w, i) => Ui.Words(parent, w, x, top, room, tall, size, colour(i == each.Length - 1 ? i : 0))).ToList();
            foreach (var label in labels) label.overflowMode = TextOverflowModes.Overflow;
            float space = size * 0.3f, all = labels.Sum(l => l.preferredWidth) + space * (each.Length - 1), share = Mathf.Min(1f, room / Mathf.Max(1f, all));
            foreach (var label in labels)
            {
                label.fontSize = size * share;
                label.rectTransform.anchoredPosition = new Vector2(x, -top);
                x += label.preferredWidth + space * share;
            }
            return labels.Select(l => PieceOf(l.rectTransform, WordGap)).ToList();
        }

        // The stage at the left and the time at the right, with every number a piece of its own.
        static List<Piece> Numbers(Transform parent, string word, string stage, string clock)
        {
            var made = new List<Piece> { Number(parent, word, Left, WordGap) };
            float x = Left + Entries()[word].Width;
            foreach (char c in stage) { made.Add(Number(parent, c.ToString(), x, NumberGap)); x += Entries()[c.ToString()].Width; }
            made[made.Count - 1].Gap = WordGap;
            x = Right - clock.Sum(c => Entries()[c.ToString()].Width);
            // The colon comes with the number after it.
            foreach (char c in clock) { made.Add(Number(parent, c.ToString(), x, c == ':' ? 0f : NumberGap)); x += Entries()[c.ToString()].Width; }
            return made;
        }

        static Piece Number(Transform parent, string words, float x, float gap)
        {
            var entry = Entries()[words];
            // "Stage" is as wide as its cell, less the space after it, which its width has.
            float from = entry.Cuts[0], wide = words.Length > 1 ? Entries()["0"].Cuts[0] : entry.Width + 2f * Pad;
            return Slice(parent, Art(entry.File, Tall), x - Pad - from, entry.Top, from, from + wide, gap);
        }

        // The part of a picture between `from` and `to`, where it belongs when the whole picture's corner is at x, y. On whole pixels.
        static Piece Slice(Transform parent, Texture2D t, float x, float y, float from, float to, float gap)
        {
            int first = Mathf.RoundToInt(from * pixels), last = Mathf.Min(t.width, Mathf.RoundToInt(to * pixels));
            var image = Blank(parent);
            image.texture = t;
            image.uvRect = new Rect((float)first / t.width, 0f, (float)(last - first) / t.width, 1f);
            var rt = image.rectTransform;
            rt.anchoredPosition = new Vector2(Mathf.Round(x * pixels) + first, -Mathf.Round(y * pixels)) / pixels;
            rt.sizeDelta = new Vector2(last - first, t.height) / pixels;
            return new Piece { Rect = rt, Y = -rt.anchoredPosition.y, Gap = gap };
        }

        static void Fill(RawImage image, string name, float x, float y, float tall)
        {
            var t = Art(name, tall);
            image.texture = t;
            image.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x * pixels), -Mathf.Round(y * pixels)) / pixels;
            image.rectTransform.sizeDelta = new Vector2(t.width, t.height) / pixels;
        }

        static RawImage Blank(Transform parent)
        {
            var image = Ui.Part(parent, "Picture", 0f, 0f, 0f, 0f).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        // ---- The pictures, which are inside the dll ----

        class Entry
        {
            public string File;
            public float Top, Width;
            public float[] Cuts;
        }

        static Dictionary<string, Entry> entries;
        static readonly Dictionary<string, Texture2D> art = new Dictionary<string, Texture2D>();
        static Texture2D plainTexture;
        static float pixels = 1f;       // of the screen, for each one of a 4K screen

        static byte[] Read(string file)
        {
            using (var from = Assembly.GetExecutingAssembly().GetManifestResourceStream("art." + file))
            using (var to = new MemoryStream())
            {
                if (from == null) throw new FileNotFoundException("art/" + file + " is not in the dll");
                from.CopyTo(to);
                return to.ToArray();
            }
        }

        static Dictionary<string, Entry> Entries()
        {
            if (entries != null) return entries;
            var found = new Dictionary<string, Entry>();
            Func<string, float> number = s => float.Parse(s, CultureInfo.InvariantCulture);
            foreach (string line in System.Text.Encoding.UTF8.GetString(Read("names.txt")).Split('\n'))
            {
                var p = line.Trim().Split('|');
                if (p.Length != 5 || line[0] == '#') continue;
                found[p[0]] = new Entry { File = p[1], Top = number(p[2]), Width = number(p[3]), Cuts = p[4].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(number).ToArray() };
            }
            return entries = found;
        }

        // Cut to the very pixels it covers on this screen, `tall` of a 4K screen's, and kept. The game would otherwise shrink it as it
        // draws, which is blurred, more so with a lower texture quality.
        public static Texture2D Art(string name, float tall)
        {
            Texture2D t;
            if (art.TryGetValue(name, out t) && t) return t;
            var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!full.LoadImage(Read(name + (name == "paint" ? ".jpg" : ".png")), false)) throw new InvalidDataException("art/" + name + " can't be read");
                int high = Mathf.Max(1, Mathf.RoundToInt(tall * pixels)), wide = Mathf.Max(1, Mathf.RoundToInt((float)full.width / full.height * tall * pixels));
                t = new Texture2D(wide, high, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                t.SetPixels32(Shrink(full.GetPixels32(), full.width, full.height, wide, high));
                t.Apply(false, true);
            }
            finally { Destroy(full); }
            return art[name] = t;
        }

        // Every new pixel is the average of the old ones under it, by how much of each is, and a clear one has no say in the colour.
        static Color32[] Shrink(Color32[] from, int wide, int high, int newWide, int newHigh)
        {
            // Across first, into red, green, blue and alpha, then down.
            var row = new float[newWide * high * 4];
            float step = (float)wide / newWide;
            for (int x = 0; x < newWide; x++)
            {
                float start = x * step, end = Mathf.Min(wide, start + step);
                for (int sx = (int)start; sx < end; sx++)
                {
                    float share = (Mathf.Min(end, sx + 1) - Mathf.Max(start, sx)) / step;
                    for (int y = 0; y < high; y++)
                    {
                        var c = from[y * wide + sx];
                        if (c.a == 0) continue;
                        float a = share * c.a;
                        int i = (y * newWide + x) * 4;
                        row[i] += a * c.r;
                        row[i + 1] += a * c.g;
                        row[i + 2] += a * c.b;
                        row[i + 3] += a;
                    }
                }
            }
            var made = new Color32[newWide * newHigh];
            step = (float)high / newHigh;
            for (int y = 0; y < newHigh; y++)
            {
                float start = y * step, end = Mathf.Min(high, start + step);
                for (int x = 0; x < newWide; x++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int sy = (int)start; sy < end; sy++)
                    {
                        float share = (Mathf.Min(end, sy + 1) - Mathf.Max(start, sy)) / step;
                        int i = (sy * newWide + x) * 4;
                        r += share * row[i];
                        g += share * row[i + 1];
                        b += share * row[i + 2];
                        a += share * row[i + 3];
                    }
                    if (a > 0f) made[y * newWide + x] = new Color32((byte)(r / a + 0.5f), (byte)(g / a + 0.5f), (byte)(b / a + 0.5f), (byte)(a + 0.5f));
                }
            }
            return made;
        }

        static Texture2D PlainTexture()
        {
            if (plainTexture) return plainTexture;
            const int tall = 128;
            plainTexture = new Texture2D(1, tall, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < tall; y++)
            {
                float down = 1f - (y + 0.5f) / tall;
                plainTexture.SetPixel(0, y, down < 0.45f ? Color.Lerp(Plain[0], Plain[1], down / 0.45f) : Color.Lerp(Plain[1], Plain[2], (down - 0.45f) / 0.55f));
            }
            plainTexture.Apply(false, true);
            return plainTexture;
        }

        // The curve a stylesheet calls cubic-bezier. It may go past 1 on the way.
        public static float Bezier(float t, float x1, float y1, float x2, float y2)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float low = 0f, high = 1f, s = t;
            for (int i = 0; i < 18; i++)
            {
                s = (low + high) / 2f;
                if (Along(s, x1, x2) < t) low = s; else high = s;
            }
            return Along(s, y1, y2);
        }

        static float Along(float s, float a, float b) { float r = 1f - s; return 3f * r * r * s * a + 3f * r * s * s * b + s * s * s; }
    }

    // Darkens a stage's picture towards the left, where the words start, and a little along the bottom, for the time. It is the
    // picture's own colour that gets darker, since the game rounds how see-through a thing is, which shows as bands. The edge is
    // soft, as Feather's is.
    class Shading : BaseMeshEffect
    {
        const int Columns = 25, Rows = 9;
        public bool ForPaint;       // which is dark enough already, and only dims behind the words

        // How bright the picture is, from how far across and how far down, 0 to 1. Tune it here.
        float Bright(float across, float down)
        {
            if (ForPaint) return across < 0.45f ? Mathf.Lerp(0.5f, 0.82f, across / 0.45f) : Mathf.Lerp(0.82f, 1f, (across - 0.45f) / 0.55f);
            float side = across < 0.16f ? 0f : across < 0.5f ? 0.28f * (across - 0.16f) / 0.34f : across < 0.8f ? Mathf.Lerp(0.28f, 0.5f, (across - 0.5f) / 0.3f) : Mathf.Lerp(0.5f, 0.56f, (across - 0.8f) / 0.2f);
            float under = down < 0.45f ? 1f : 1f - 0.5f * (down - 0.45f) / 0.55f;
            return side * under;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4) return;
            UIVertex from = new UIVertex(), to = new UIVertex();      // bottom left and top right
            mesh.PopulateUIVertex(ref from, 0);
            mesh.PopulateUIVertex(ref to, 2);
            mesh.Clear();
            Vector2 size = to.position - from.position;
            int wide = Columns + 2, tall = Rows + 2;
            for (int row = 0; row < tall; row++)
                for (int col = 0; col < wide; col++)
                {
                    // The first and last of each are half a unit outside, and clear.
                    bool edge = row == 0 || col == 0 || row == tall - 1 || col == wide - 1;
                    float x = Along(col, wide, size.x), y = Along(row, tall, size.y);
                    var v = from;
                    float u = Mathf.Clamp01(x / size.x), up = Mathf.Clamp01(y / size.y);
                    v.position = from.position + new Vector3(x, y, 0f);
                    v.uv0 = new Vector2(Mathf.Lerp(from.uv0.x, to.uv0.x, u), Mathf.Lerp(from.uv0.y, to.uv0.y, up));
                    byte bright = (byte)Mathf.RoundToInt(255f * Bright(u, 1f - up));
                    v.color = new Color32(bright, bright, bright, edge ? (byte)0 : (byte)255);
                    mesh.AddVert(v);
                }
            for (int row = 0; row < tall - 1; row++)
                for (int col = 0; col < wide - 1; col++)
                {
                    int a = row * wide + col, b = a + 1, c = a + wide, d = c + 1;
                    mesh.AddTriangle(a, c, d);
                    mesh.AddTriangle(d, b, a);
                }
        }

        static float Along(int i, int count, float size) { return i == 0 ? -0.5f : i == count - 1 ? size + 0.5f : Mathf.Lerp(0.5f, size - 0.5f, (i - 1f) / (count - 3f)); }
    }

    // The paint behind raindrop. It spreads out of the drop, in the shape of a blot, and goes back into it, and drifts while it is there.
    class Paint : MonoBehaviour
    {
        // Tune it here. Sizes are in the pixels of a 4K screen, like the rest of the button.
        const float SpreadSeconds = 0.68f, GatherSeconds = 0.42f, DriftSeconds = 38f;   // DriftSeconds: from one end to the other
        const float Whole = 2300f, FromX = 57f, FromY = 62f;            // how wide the blot is once it covers everything, and its middle, in the drop
        const float PictureTall = 346f, DriftX = 22f;                   // DriftY is whatever is left of the picture under the button

        public bool Going;
        RectTransform blot, picture;
        RawImage shape, image;
        Mask mask;
        float grown, clock;

        // covered: at once, for when it comes in with the whole background.
        public static Paint Add(Transform parent, bool covered)
        {
            var blot = Ui.Part(parent, "Paint", 0f, 0f, 0f, 0f);
            var paint = blot.gameObject.AddComponent<Paint>();
            paint.blot = blot;
            paint.shape = blot.gameObject.AddComponent<RawImage>();
            paint.shape.texture = LobbyFace.Art("blot", 512f);
            paint.shape.raycastTarget = false;
            paint.mask = blot.gameObject.AddComponent<Mask>();
            paint.mask.showMaskGraphic = false;
            paint.picture = Ui.Part(blot, "Picture", 0f, 0f, LobbyFace.Width, LobbyFace.Height);
            paint.image = paint.picture.gameObject.AddComponent<RawImage>();
            paint.image.texture = LobbyFace.Art("paint", PictureTall);
            paint.image.raycastTarget = false;
            paint.picture.gameObject.AddComponent<Shading>().ForPaint = true;
            paint.grown = covered ? 1f : 0f;
            paint.Draw();
            return paint;
        }

        void Update()
        {
            float step = LobbyCascade.Step;
            clock += step;
            grown = Mathf.MoveTowards(grown, Going ? 0f : 1f, step / (Going ? GatherSeconds : SpreadSeconds));
            if (Going && grown <= 0f) { Destroy(gameObject); return; }
            Draw();
        }

        void Draw()
        {
            // Not cut to the blot once it is past every edge, so that the button's own edge stays soft.
            bool cut = grown < 1f;
            if (mask.enabled != cut) mask.enabled = shape.enabled = cut;
            float size = Whole * LobbyFace.Bezier(grown, 0.45f, 0.02f, 0.55f, 1f), x = FromX - size / 2f, y = FromY - size / 2f;
            blot.sizeDelta = new Vector2(size, size);
            blot.anchoredPosition = new Vector2(x, -y);
            picture.anchoredPosition = new Vector2(-x, y);

            // There and back, slowest at each end.
            float at = 0.5f - 0.5f * Mathf.Cos(clock / DriftSeconds * Mathf.PI);
            float wide = PictureTall * image.texture.width / image.texture.height, w = LobbyFace.Width / wide, h = LobbyFace.Height / PictureTall;
            image.uvRect = new Rect(at * DriftX / wide, (1f - h) * (1f - at), w, h);
        }
    }
}
