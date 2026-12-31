// LookingGlass's stats, with the ones that don't fit left out. The text stays LookingGlass's own. Only where each line of it is
// drawn changes, so a stat can fade in or out and the rest can close up behind it.
// While the scoreboard is open there is a button beside the title to choose which stats matter most.
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ChromaShared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartyDamage
{
    static class StatLines
    {
        // In lines of the stats' own text.
        const float TitleExtra = 0.125f;    // the title is a little bigger than the rest
        const float SwapLate = 0.12f;       // seconds more before the stats or their priorities arrive, when they swap places
        const float GapOpens = 0.08f;       // seconds more before a stat arrives between two others, so they have moved apart by then
        const float ShutHeight = 1.7f, EditHead = 2.35f, EditFoot = 0.35f, LeastRow = 0.8f;

        class Drawn
        {
            public string Key, Text;
            public int Rows = 1;
            public readonly Glide At = new Glide(0f);   // how many rows down
            public float There, Delay;
            public bool Leaving, Kept;
            public StatLine Line;
        }

        static TextMeshProUGUI text;
        static LayoutElement room;
        static List<StatLine> all = new List<StatLine>();       // as LookingGlass last wrote them
        static readonly List<string> inPlay = new List<string>(), onBoard = new List<string>();
        static List<Drawn> drawn = new List<Drawn>();           // the ones shown, then the ones on their way out
        static readonly Glide height = new Glide(0f);
        static float line = 13f;
        static bool moving, taking, rowsChanged;
        static SlideBox tools;
        static int hidden;
        static bool wasEditing, renamed;
        static float renameIn, titleEnd;    // when the title changes its words, and how far it reaches as LookingGlass wrote it

        public static bool Shut, Editing;

        public static bool Here { get { return text && all.Count > 0; } }
        public static List<StatLine> All { get { return all; } }
        public static float LineHeight { get { return line; } }

        // How tall the stats are with this many rows, in the panel's own units.
        public static float HeightOf(int rows) { return rows > 0 ? (rows + TitleExtra) * line : 0f; }

        public static void Attach(TextMeshProUGUI panelText)
        {
            if (text == panelText) return;
            Detach();
            text = panelText;
            text.OnPreRenderText += Place;
            // LookingGlass sets the height of its own LayoutElement to that of the whole text. The higher priority wins.
            room = text.gameObject.AddComponent<LayoutElement>();
            room.layoutPriority = 2;
            room.minHeight = room.preferredHeight = -1f;
            tools = new SlideBox("PartyDamageStatTools", text.transform, Color.clear);
        }

        // Leaves LookingGlass's panel as it was. The whole text comes back the next time LookingGlass writes it.
        public static void Detach()
        {
            if (text) text.OnPreRenderText -= Place;
            if (room) Object.Destroy(room);
            if (tools != null && tools.Rect) Object.Destroy(tools.Rect.gameObject);
            text = null;
            room = null;
            tools = null;
            drawn.Clear();
            moving = false;
        }

        // LookingGlass is about to show `full`. Returns what it shows instead.
        public static string Take(string full)
        {
            if (string.IsNullOrEmpty(full)) { all = new List<StatLine>(); return full; }
            var lines = StatPriority.Split(full);
            PlayerBars.LookForBoard();
            var names = PlayerBars.BoardOpen ? onBoard : inPlay;
            names.Clear();
            names.AddRange(lines.Where(l => l.Name != null).Select(l => l.Name).Distinct());
            bool same = lines.Count == all.Count;
            for (int i = 0; i < lines.Count; i++)
            {
                if (i < all.Count) lines[i].Rows = all[i].Name == lines[i].Name ? all[i].Rows : 1;
                same = same && lines[i].Name == all[i].Name;
            }
            all = lines;
            if (!text) return full;
            taking = true;
            if (same) foreach (var d in drawn) { var now = d.Leaving ? null : Find(d.Key); if (now != null) { d.Line = now; d.Text = now.Text; } }
            else PlayerBars.Refresh();
            taking = false;
            return drawn.Count > 0 ? Compose() : full;
        }

        static string KeyAt(int i)
        {
            string name = all[i].Name;
            if (name == null) return "#" + i;
            int before = 0;
            for (int j = 0; j < i; j++) if (all[j].Name == name) before++;
            return before == 0 ? name : name + "#" + before;
        }

        static StatLine Find(string key)
        {
            for (int i = 0; i < all.Count; i++) if (KeyAt(i) == key) return all[i];
            return null;
        }

        static string Compose()
        {
            return string.Join("\n", drawn.Select(d => renamed && d.Key == "#0" ? Renamed(d.Text) : d.Text).ToArray());
        }

        // The title's words without touching the tags around them, which set the margin of every line.
        static string Renamed(string title)
        {
            string plain = Regex.Replace(title, "<[^>]*>", "").Trim();
            return plain.Length > 0 ? title.Replace(plain, "Stat Priority") : title;
        }

        // How tall the stats have to be in the state they are in, or below 0 when that is up to how many of them fit.
        public static float FixedHeight(float most)
        {
            if (!Here) return 0f;
            if (Shut) return PlayerBars.BoardOpen ? ShutHeight * line : 0f;
            if (!Editing) return -1f;
            int count = StatPriority.Together(inPlay, onBoard).Count;
            return (EditHead + EditFoot) * line + count * EditRow(most, count);
        }

        static float EditRow(float most, int count)
        {
            return Mathf.Clamp((most - (EditHead + EditFoot) * line) / Mathf.Max(1, count), LeastRow * line, 1.1f * line);
        }

        // Shows `keep` and nothing else. `most` is all the room there is, for the list of priorities.
        public static void Show(List<StatLine> keep, float most, bool now)
        {
            if (!Here) return;
            bool open = PlayerBars.BoardOpen, editing = Editing && !Shut;
            if (Shut || editing) keep = all.Take(open && all[0].Name == null ? 1 : 0).ToList();
            float tall = Shut || editing ? FixedHeight(most) : HeightOf(keep.Sum(l => l.Rows));
            hidden = editing || Shut ? 0 : all.Count - keep.Count;

            bool leaves = false;
            foreach (var d in drawn) { d.Kept = false; d.Line = null; }
            var next = new List<Drawn>();
            int row = 0;
            float was = Mathf.Max(1f, drawn.Where(d => !d.Leaving).Sum(d => d.Rows));
            var arriving = new List<Drawn>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!keep.Contains(all[i])) continue;
                string key = KeyAt(i);
                var d = drawn.FirstOrDefault(x => x.Key == key);
                if (d == null) d = new Drawn { Key = key, Leaving = true };
                d.Kept = true;
                d.Text = all[i].Text;
                d.Rows = all[i].Rows;
                d.Line = all[i];
                next.Add(d);
                arriving.Add(d);
                row += d.Rows;
            }
            foreach (var d in drawn) if (!d.Kept && !d.Leaving) leaves = true;
            bool shrinks = tall < height.Target - 0.5f, swaps = editing != wasEditing && !Shut;
            // What leaves goes before the rest closes up over it.
            float seconds = shrinks ? Motion.BoxSeconds / Motion.CloseSpeed : Motion.BoxSeconds, wait = leaves || swaps && shrinks ? Motion.LeavingFirst : 0f, late = swaps ? SwapLate : wait;
            wasEditing = editing;
            if (editing && !renamed) renameIn = now ? 0f : Motion.LeavingFirst;
            if (!editing || now) renamed = editing;
            float span = Mathf.Max(1f, row);
            row = 0;
            foreach (var d in arriving)
            {
                if (d.Leaving)
                {
                    bool fresh = d.There <= 0f;
                    d.Leaving = false;
                    d.Delay = late + (swaps ? 0f : GapOpens) + Motion.PartsAt + Motion.Spread * row / span;
                    if (fresh) d.At.Set(row);
                }
                if (now) { d.There = 1f; d.Delay = 0f; d.At.Set(row); }
                else d.At.To(row, seconds, wait);
                row += d.Rows;
            }
            foreach (var d in drawn)
            {
                if (d.Kept) continue;
                if (!d.Leaving)
                {
                    d.Leaving = true;
                    // One by one when they all go. A few go at once, because the others are waiting to close up.
                    d.Delay = swaps ? Motion.Spread * (1f - Mathf.Clamp01(d.At.Value / was)) / Motion.CloseSpeed : 0f;
                }
                if (!now && d.There > 0f) next.Add(d);
            }
            drawn = next;
            if (now) height.Set(tall); else height.To(tall, seconds, wait);
            moving = true;
            Tools(tall, most, now, wait, late);
            if (!taking) text.text = Compose();
        }

        // ---- the button, what is hidden, and the list of priorities

        class Row
        {
            public TextMeshProUGUI Name;
            public Press[] Levels;
        }

        static readonly string[] levelNames = { "Pin", "1", "2", "3" };

        static void Tools(float tall, float most, bool now, float wait, float late)
        {
            bool open = PlayerBars.BoardOpen, editing = Editing && !Shut;
            float width = text.rectTransform.rect.width, size = text.fontSize, k = size / 14f, side = 10f * k;
            tools.Begin();
            if (open && width > 1f)
            {
                bool titled = all[0].Name == null;
                var title = tools.Put("title", 0f, 0f, width, 1.5f * line);
                if (title.Holds == null)
                {
                    var hit = Parts.Add<Image>("Hit", title.Rect);
                    Parts.Stretch(hit.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 1f), new Vector2(-3f, 0f));
                    Press.On(hit, Color.clear, Widgets.Over, () => { Shut = !Shut; PlayerBars.Refresh(); });
                    title.Holds = Parts.Add<Chevron>("Arrow", title.Rect);
                }
                var arrow = (Chevron)title.Holds;
                Parts.Box(arrow.rectTransform, width - side - 9f * k, 0.2f * line, 9f * k, 0.8f * line);
                arrow.Shut = Shut;
                if (titled && hidden > 0)
                {
                    float x = titleEnd + 5f * k;
                    var note = tools.Put("hidden", x, 0f, width - x, 1.15f * line);
                    note.GoesFirst = true;
                    if (note.Holds == null)
                    {
                        note.Holds = Widgets.Words("Hidden", note.Rect, text.font, TextAlignmentOptions.Left, 0.85f * size, Widgets.Quiet);
                        Parts.Stretch(((TextMeshProUGUI)note.Holds).rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    }
                    ((TextMeshProUGUI)note.Holds).text = hidden + " hidden";
                }
                if (!Shut)
                {
                    float wide = 40f * k;
                    var button = tools.Put(editing ? "done" : "priority", width - side - 14f * k - wide, 0.02f * line, wide, 1.12f * line);
                    button.GoesFirst = true;
                    if (button.Holds == null)
                    {
                        bool done = editing;
                        button.Holds = Widgets.Button(button.Rect, text.font, 0.8f * size, done ? "Done" : "Priority", () => { Editing = !done; PlayerBars.Refresh(); });
                        Widgets.Mark((Press)button.Holds, done, false);
                    }
                }
                if (editing)
                {
                    var hint = tools.Put("hint", side, 1.2f * line, width - 2f * side, line);
                    hint.GoesFirst = true;
                    if (hint.Holds == null)
                    {
                        var words = Widgets.Words("Hint", hint.Rect, text.font, TextAlignmentOptions.Left, 0.72f * size, Widgets.Quiet);
                        Parts.Stretch(words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                        PlayerBars.Shrinks(words, 0.6f);
                        words.text = "Pin stays. 3 goes first, then 2, then 1.";
                        hint.Holds = words;
                    }
                    var names = StatPriority.Together(inPlay, onBoard);
                    float pitch = EditRow(most, names.Count);
                    for (int i = 0; i < names.Count; i++)
                        EditStat(tools.Put("=" + names[i], side, EditHead * line + i * pitch, width - 2f * side, pitch), names[i], size, k);
                }
            }
            tools.End(open ? tall : 0f, width, now, wait, late);
        }

        static void EditStat(SlidePart part, string name, float size, float k)
        {
            var row = part.Holds as Row;
            if (row == null)
            {
                part.Holds = row = new Row { Levels = new Press[levelNames.Length] };
                row.Name = Widgets.Words("Name", part.Rect, text.font, TextAlignmentOptions.Left, size, Color.white);
                row.Name.richText = false;
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                PlayerBars.Shrinks(row.Name, 0.7f);
                row.Name.text = name;
                float right = 0f;
                for (int i = levelNames.Length - 1; i >= 0; i--)
                {
                    int level = i;
                    float wide = (i == 0 ? 20f : 14f) * k;
                    var place = new GameObject(levelNames[i], typeof(RectTransform));
                    place.layer = part.Rect.gameObject.layer;
                    place.transform.SetParent(part.Rect, false);
                    Parts.Stretch((RectTransform)place.transform, new Vector2(1f, 0f), Vector2.one, new Vector2(-right - wide, 0.6f * k), new Vector2(-right, -0.6f * k));
                    row.Levels[i] = Widgets.Button(place.transform, text.font, 0.78f * size, levelNames[i], () => { StatPriority.Set(name, level); PlayerBars.Refresh(); });
                    right += wide + 2f * k;
                }
                Parts.Stretch(row.Name.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-right - 2f * k, 0f));
            }
            int chosen = StatPriority.Of(name);
            for (int i = 0; i < row.Levels.Length; i++) Widgets.Mark(row.Levels[i], i == chosen, i == 0);
        }

        // ---- drawing

        public static void Step(float step)
        {
            if (!text) return;
            if (rowsChanged) { rowsChanged = false; PlayerBars.Refresh(); }
            if (tools != null) tools.Step(step);
            if (Editing && !Shut && !renamed && (renameIn -= step) <= 0f)
            {
                renamed = true;
                text.text = Compose();
            }
            if (!moving) return;
            moving = false;
            height.Step(step);
            moving |= height.Moving;
            bool gone = false;
            foreach (var d in drawn)
            {
                d.At.Step(step);
                float goal = d.Leaving ? 0f : 1f;
                if (d.There != goal) Motion.Move(ref d.There, ref d.Delay, d.Leaving, step);
                if (d.At.Moving || d.There != goal) moving = true;
                if (d.Leaving && d.There <= 0f) gone = true;
            }
            if (gone)
            {
                drawn.RemoveAll(d => d.Leaving && d.There <= 0f);
                text.text = Compose();
            }
            room.minHeight = room.preferredHeight = height.Value;
            text.ForceMeshUpdate();
        }

        // The height it is drawn at now, for a panel that isn't stacked by the game.
        public static float Height { get { return height.Value; } }

        // Called with the text laid out and not yet drawn: moves and fades each line.
        static void Place(TMP_TextInfo info)
        {
            if (info.lineCount > 1) line = info.lineInfo[1].lineHeight;
            if (!renamed && info.lineCount > 0) titleEnd = info.lineInfo[0].lineExtents.max.x - text.rectTransform.rect.xMin;
            if (drawn.Count == 0) return;
            int entry = 0, first = 0;
            float natural = 0f;
            for (int i = 0; i < info.characterCount && entry < drawn.Count; i++)
            {
                var c = info.characterInfo[i];
                var d = drawn[entry];
                if (c.isVisible)
                {
                    float there = Motion.Ease(d.There), y = (natural - d.At.Value) * line;
                    if (there < 1f || Mathf.Abs(y) > 0.001f)
                    {
                        var mesh = info.meshInfo[c.materialReferenceIndex];
                        var move = new Vector3(0f, y, 0f);
                        for (int v = c.vertexIndex; v < c.vertexIndex + 4; v++)
                        {
                            mesh.vertices[v] += move;
                            mesh.colors32[v].a = (byte)(mesh.colors32[v].a * there);
                        }
                    }
                }
                if (c.character != '\n' && i < info.characterCount - 1) continue;
                // A stat too long for the panel goes on to another row, which everything under it has to make room for.
                int rows = Mathf.Max(1, c.lineNumber - first + 1);
                if (d.Line != null && d.Line.Rows != rows) { d.Line.Rows = rows; rowsChanged = true; }
                natural += rows;
                first = c.lineNumber + 1;
                entry++;
            }
        }
    }
}
