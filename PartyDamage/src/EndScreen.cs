// The Damage tab on the game's end screen. The Stats heading becomes two tabs, and Damage puts a page over each of the game's two
// panels: everyone's totals and the run's graph on the left, and what the chosen player's damage came from on the right.
// The game's own parts are only made invisible, never moved or taken out, so other mods still find them.
// It is hooked where the game fills that screen, so it works the same for RainCheck's Checkpoint & End, which opens it by itself.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace PartyDamage
{
    class EndScreen : MonoBehaviour
    {
        // Tune the colours here.
        public static readonly Color Grey = new Color32(173, 184, 199, 255);
        static readonly Color TabOff = new Color32(21, 18, 27, 255), TabHover = new Color32(44, 38, 54, 255), TabOn = new Color32(92, 74, 128, 255), TabOnHover = new Color32(108, 88, 148, 255);
        static readonly Color FrameOff = new Color32(90, 80, 104, 255), FrameOn = new Color32(196, 176, 226, 255), TabOffWords = new Color32(154, 148, 166, 255);
        static readonly Color RowOff = new Color32(29, 33, 43, 255), RowHover = new Color32(44, 51, 67, 255), RowOn = new Color32(13, 71, 69, 255), RowOnHover = new Color32(18, 88, 86, 255);
        static readonly Color EdgeOff = new Color32(61, 70, 87, 255), EdgeOn = new Color32(105, 207, 204, 255);
        static readonly Color TrackColour = new Color32(43, 48, 59, 255), UnknownColour = new Color32(120, 128, 142, 255);

        const float PageGap = 6f, Side = 12f, TabGap = 6f, FrameWidth = 7f;
        // The white outline under the pointer: how far outside a button its line goes, and the clear margin the game's picture of it has
        // on each side. That is wider at the right and the bottom, where the line's shadow falls.
        const float OutlineOut = 1.5f, OutlineNear = 1f, OutlineFar = 8f;
        const float RowPitch = 50f, LeastRowPitch = 26f, RowsShare = 0.42f;     // the players take at most this much of the page
        const float SourcePitch = 41f, HeadHeight = 48f, BestHeight = 160f;
        const int SourcesShown = 10;

        class PlayerRow
        {
            public HGButton Button;
            public Bar Edge;
            public Face Face;
            public TextMeshProUGUI Name, Class, Total, Share;
            public Bar Track, Fill;
            public EndPlayer Player;
        }

        class SourceRow
        {
            public GameObject Root;
            public Picture Picture;
            public TextMeshProUGUI Name, Amount, Share;
            public Bar Track, Fill;
        }

        // A source's icon, which can turn up a moment after its name.
        class Picture
        {
            public Image Icon;
            public RawImage Portrait;
            SourceLook look;

            public Picture(Transform parent)
            {
                Icon = Parts.Add<Image>("Icon", parent);
                Icon.preserveAspect = true;
                Portrait = Parts.Add<RawImage>("Portrait", parent);
            }

            public void Show(SourceLook newLook) { look = newLook; Update(); }

            public void Update()
            {
                Icon.enabled = look != null && look.Icon;
                Portrait.enabled = look != null && look.Portrait && !look.Icon;
                if (look == null) return;
                Icon.sprite = look.Icon;
                Icon.color = look.Tint;
                Portrait.texture = look.Portrait;
            }

            public void Place(float x, float y, float size)
            {
                Parts.Box(Icon.rectTransform, x, y, size, size);
                Parts.Box(Portrait.rectTransform, x, y, size, size);
            }
        }

        class Tab
        {
            public HGButton Button;
            public Image Frame;
            public TextMeshProUGUI Words;
        }

        class BeforePart
        {
            public Picture Picture;
            public TextMeshProUGUI Count;
        }

        public static bool Failed;      // for the rest of this run

        GameEndReportPanelController panel;
        EndRun run;
        EndPlayer picked;
        bool damage;

        GameObject statsHeader, tabsRoot;
        readonly List<CanvasGroup> hidden = new List<CanvasGroup>();
        Tab statsTab, damageTab;
        RectTransform left, right;
        Vector2 leftSize, rightSize;
        TextMeshProUGUI like;

        readonly List<PlayerRow> rows = new List<PlayerRow>();
        TextMeshProUGUI team, hint, tooShort;
        HGButton whole;
        RunGraph graph;

        Face face;
        TextMeshProUGUI playerName, split, playerTotal, bestAmount, bestWords, beforeWords;
        Image sourceBox, bestBox;
        RectTransform sourceHead, bestHead;
        readonly List<SourceRow> sourceRows = new List<SourceRow>();
        readonly List<Picture> pictures = new List<Picture>();
        readonly List<BeforePart> before = new List<BeforePart>();
        Picture bestPicture;
        float nextPictures;

        public static void Apply(Harmony harmony)
        {
            try
            {
                var target = AccessTools.Method(typeof(GameEndReportPanelController), "SetDisplayData");
                if (target == null) { Plugin.Log.LogWarning("The game's end screen has changed, so it has no Damage tab."); return; }
                harmony.Patch(target, null, new HarmonyMethod(typeof(EndScreen).GetMethod("After", BindingFlags.NonPublic | BindingFlags.Static)), null, null, null);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not add the Damage tab to the end screen: " + e.Message); }
        }

        // Runs when the screen opens and every time another player is chosen on it.
        static void After(GameEndReportPanelController __instance)
        {
            if (Failed) return;
            EndScreen made = null;
            try
            {
                made = __instance.GetComponent<EndScreen>();
                if (!made)
                {
                    if (Plugin.EndTabs.Value == EndScreenTabs.Off || !NetworkServer.active) return;
                    var run = Tracker.EndOfRun(__instance.displayData.runReport);
                    if (run == null) return;
                    made = __instance.gameObject.AddComponent<EndScreen>();
                    made.Build(__instance, run);
                }
                made.Pick();
            }
            catch (Exception e)
            {
                if (made) made.Fail(e);
                else { Failed = true; Plugin.Log.LogError("The end screen's Damage tab failed and is off for this run: " + e); }
            }
        }

        // Puts the game's own screen back.
        public void Fail(Exception e)
        {
            Failed = true;
            Plugin.Log.LogError("The end screen's Damage tab failed and is off for this run: " + e);
            foreach (var group in hidden) if (group) { group.alpha = 1f; group.interactable = group.blocksRaycasts = true; }
            if (statsHeader) statsHeader.SetActive(true);
            if (tabsRoot) Destroy(tabsRoot);
            if (left) Destroy(left.gameObject);
            if (right) Destroy(right.gameObject);
            Destroy(this);
        }

        static Transform Part(Transform parent, string name)
        {
            var found = parent ? parent.Find(name) : null;
            if (!found) throw new Exception("the end screen has no " + name);
            return found;
        }

        void Build(GameEndReportPanelController controller, EndRun data)
        {
            panel = controller;
            run = data;
            like = panel.playerUsernameLabel;
            // Everything is looked up before anything is changed.
            Transform bar = panel.playerNavigationController.transform.parent, stats = bar.parent;
            Transform infoBody = panel.playerBodyPortraitImage.transform.parent.parent, info = infoBody.parent;
            var heading = Part(bar, "Stats Header");
            var statsBody = Part(stats, "Stats Body");
            var game = new[] { statsBody, Part(stats, "Stats Footer"), Part(info, "Info Header"), infoBody };
            var back = statsBody.GetComponent<Image>();
            var frame = heading.GetComponent<Image>();
            if (!back || !frame) throw new Exception("the end screen's panels have changed");

            foreach (var part in game)
            {
                var group = part.GetComponent<CanvasGroup>();
                hidden.Add(group ? group : part.gameObject.AddComponent<CanvasGroup>());
            }
            BuildTabs(heading, frame);
            left = Page("PartyDamage Left", stats, back);
            right = Page("PartyDamage Right", info, null);
            BuildLeft();
            BuildRight(game[2], back);
            Open(Plugin.EndTabs.Value == EndScreenTabs.DamageFirst);
        }

        // Fills a panel without taking part in its layout, so the game's parts stay where they are.
        static RectTransform Page(string name, Transform parent, Image back)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            if (back) Copy(back, Parts.Add<Image>("Back", go.transform));
            return (RectTransform)go.transform;
        }

        static void Copy(Image from, Image to)
        {
            to.sprite = from.sprite;
            to.type = from.type;
            to.color = from.color;
            to.pixelsPerUnitMultiplier = from.pixelsPerUnitMultiplier;
            Parts.Stretch(to.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public TextMeshProUGUI Words(string name, Transform parent, float size, TextAlignmentOptions alignment)
        {
            var made = Parts.Add<TextMeshProUGUI>(name, parent);
            made.font = like.font;
            made.fontSharedMaterial = like.fontSharedMaterial;
            made.fontSize = size;
            made.color = Color.white;
            made.enableWordWrapping = false;
            made.alignment = alignment;
            return made;
        }

        // The game's own button type, so a controller can reach it and it makes the menu's sounds.
        // It finds the player's input through the locator, which has to be there first.
        public HGButton Button(string name, Transform parent, Color normal, Color hover, Action press)
        {
            // A bar, because its long edges are smooth on a tilted panel.
            var fill = Parts.Add<Bar>(name, parent);
            fill.raycastTarget = true;
            fill.gameObject.AddComponent<MPEventSystemLocator>();
            var made = fill.gameObject.AddComponent<HGButton>();
            made.targetGraphic = fill;
            made.requiredTopLayer = panel.continueButton ? panel.continueButton.requiredTopLayer : null;
            Paint(made, normal, hover);
            // The outline the game's own arrows get. With a controller it is what shows where you are.
            var arrow = panel.playerNavigationController.leftButton as HGButton;
            if (arrow && arrow.imageOnHover)
            {
                var outline = Parts.Add<Image>("Outline", fill.transform);
                Copy(arrow.imageOnHover, outline);
                outline.color = new Color(1f, 1f, 1f, 0f);
                Parts.Stretch(outline.rectTransform, Vector2.zero, Vector2.one,
                    new Vector2(-OutlineOut - OutlineNear, -OutlineOut - OutlineFar), new Vector2(OutlineOut + OutlineFar, OutlineOut + OutlineNear));
                made.imageOnHover = outline;
                made.showImageOnHover = true;
            }
            fill.gameObject.AddComponent<LetGo>();
            made.onClick.AddListener(() =>
            {
                try { press(); }
                catch (Exception e) { Fail(e); }
            });
            return made;
        }

        static void Paint(HGButton button, Color normal, Color hover)
        {
            var colours = button.colors;
            colours.normalColor = normal;
            colours.highlightedColor = colours.selectedColor = colours.pressedColor = hover;
            colours.disabledColor = normal;
            colours.colorMultiplier = 1f;
            colours.fadeDuration = 0.05f;
            button.colors = colours;
        }

        void BuildTabs(Transform heading, Image frame)
        {
            statsHeader = heading.gameObject;
            tabsRoot = new GameObject("PartyDamage Tabs", typeof(RectTransform), typeof(LayoutElement));
            tabsRoot.layer = statsHeader.layer;
            tabsRoot.transform.SetParent(heading.parent, false);
            tabsRoot.transform.SetSiblingIndex(heading.GetSiblingIndex());
            var room = heading.GetComponent<LayoutElement>();
            var mine = tabsRoot.GetComponent<LayoutElement>();
            if (room)
            {
                mine.minWidth = room.minWidth;
                mine.minHeight = room.minHeight;
                mine.preferredWidth = room.preferredWidth;
                mine.preferredHeight = room.preferredHeight;
                mine.flexibleWidth = room.flexibleWidth;
                mine.flexibleHeight = room.flexibleHeight;
            }
            statsHeader.SetActive(false);
            statsTab = MakeTab("Stats", frame, 0f, () => Open(false));
            damageTab = MakeTab("Damage", frame, 0.5f, () => Open(true));
            // The game has nothing to select here with a controller, only a button each for the players and Continue. This gets
            // selected when nothing else is, and the stick goes on from it to the players and the stages.
            damageTab.Button.defaultFallbackButton = true;
        }

        Tab MakeTab(string words, Image frame, float at, Action press)
        {
            var made = new Tab { Frame = Parts.Add<Image>(words + " Tab", tabsRoot.transform) };
            Copy(frame, made.Frame);
            Parts.Stretch(made.Frame.rectTransform, new Vector2(at, 0f), new Vector2(at + 0.5f, 1f),
                new Vector2(at > 0f ? TabGap / 2f : 0f, 0f), new Vector2(at > 0f ? 0f : -TabGap / 2f, 0f));
            made.Button = Button("Fill", made.Frame.transform, TabOff, TabHover, press);
            Parts.Stretch((RectTransform)made.Button.transform, Vector2.zero, Vector2.one, new Vector2(FrameWidth, FrameWidth), new Vector2(-FrameWidth, -FrameWidth));
            made.Words = Words("Words", made.Button.transform, 30f, TextAlignmentOptions.Center);
            Parts.Stretch(made.Words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            made.Words.text = words;
            return made;
        }

        static void Mark(Tab tab, bool on)
        {
            Paint(tab.Button, on ? TabOn : TabOff, on ? TabOnHover : TabHover);
            tab.Frame.color = on ? FrameOn : FrameOff;
            tab.Words.color = on ? Color.white : TabOffWords;
        }

        void Open(bool showDamage)
        {
            damage = showDamage;
            Mark(statsTab, !damage);
            Mark(damageTab, damage);
            foreach (var group in hidden)
            {
                group.alpha = damage ? 0f : 1f;
                group.interactable = group.blocksRaycasts = !damage;
            }
            left.gameObject.SetActive(damage);
            right.gameObject.SetActive(damage);
            leftSize = rightSize = Vector2.zero;    // so both are laid out again
        }

        void BuildLeft()
        {
            foreach (var p in run.Players)
            {
                var player = p;
                var row = new PlayerRow { Player = p, Edge = Parts.Add<Bar>("Player", left) };
                row.Button = Button("Fill", row.Edge.transform, RowOff, RowHover, () => Choose(player));
                Parts.Stretch((RectTransform)row.Button.transform, Vector2.zero, Vector2.one, new Vector2(1.5f, 1.5f), new Vector2(-1.5f, -1.5f));
                row.Face = new Face(row.Button.transform);
                row.Name = Words("Name", row.Button.transform, 21f, TextAlignmentOptions.Left);
                row.Name.richText = false;
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                row.Class = Words("Class", row.Button.transform, 18f, TextAlignmentOptions.Left);
                row.Class.color = Grey;
                row.Class.overflowMode = TextOverflowModes.Ellipsis;
                row.Track = Parts.Add<Bar>("Track", row.Button.transform);
                row.Track.color = TrackColour;
                row.Fill = Parts.Add<Bar>("Bar", row.Track.transform);
                row.Total = Words("Total", row.Button.transform, 21f, TextAlignmentOptions.Right);
                row.Share = Words("Share", row.Button.transform, 21f, TextAlignmentOptions.Right);
                row.Share.color = Grey;
                rows.Add(row);
            }
            team = Words("Team", left, 18f, TextAlignmentOptions.Left);
            team.color = Grey;
            team.text = "Team " + Tracker.Short((ulong)run.Total);
            hint = Words("Hint", left, 18f, TextAlignmentOptions.Right);
            hint.color = Grey;
            if (run.End - run.Start < 1f)
            {
                tooShort = Words("Too Short", left, 20f, TextAlignmentOptions.Center);
                tooShort.color = Grey;
                tooShort.text = "The run was too short for a graph.";
                return;
            }
            whole = Button("Whole Run", left, RowOff, RowHover, () => graph.ShowWhole());
            var words = Words("Words", whole.transform, 18f, TextAlignmentOptions.Center);
            Parts.Stretch(words.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            words.text = "Whole Run";
            graph = RunGraph.Make(this, left, run);
            Zoomed(false);
        }

        public void Zoomed(bool zoomed)
        {
            if (whole.gameObject.activeSelf != zoomed) whole.gameObject.SetActive(zoomed);
            var events = damageTab.Button.eventSystem;
            bool pad = events && events.currentInputSource == MPEventSystem.InputSource.Gamepad;
            string words = pad ? (zoomed ? "" : "Press a stage to zoom") : zoomed ? "Drag to move" : "Scroll to zoom, or press a stage";
            if (hint.text != words) hint.text = words;
        }

        void BuildRight(Transform header, Image box)
        {
            sourceHead = Heading(header, "Sources");
            face = new Face(right);
            playerName = Words("Name", right, 25f, TextAlignmentOptions.Left);
            playerName.richText = false;
            playerName.overflowMode = TextOverflowModes.Ellipsis;
            split = Words("Split", right, 18f, TextAlignmentOptions.Left);
            split.color = Grey;
            split.overflowMode = TextOverflowModes.Ellipsis;
            playerTotal = Words("Total", right, 25f, TextAlignmentOptions.Right);
            sourceBox = Parts.Add<Image>("Sources", right);
            Copy(box, sourceBox);
            for (int i = 0; i < SourcesShown; i++)
            {
                var go = new GameObject("Source", typeof(RectTransform));
                go.layer = right.gameObject.layer;
                go.transform.SetParent(sourceBox.transform, false);
                var row = new SourceRow { Root = go, Picture = Pictured(go.transform) };
                row.Name = Words("Name", go.transform, 20f, TextAlignmentOptions.Left);
                Shrinks(row.Name);
                row.Track = Parts.Add<Bar>("Track", go.transform);
                row.Track.color = TrackColour;
                row.Fill = Parts.Add<Bar>("Bar", row.Track.transform);
                row.Amount = Words("Amount", go.transform, 20f, TextAlignmentOptions.Right);
                row.Share = Words("Share", go.transform, 20f, TextAlignmentOptions.Right);
                row.Share.color = Grey;
                sourceRows.Add(row);
            }
            bestHead = Heading(header, "Biggest Hit");
            bestBox = Parts.Add<Image>("Biggest Hit", right);
            Copy(box, bestBox);
            bestPicture = Pictured(bestBox.transform);
            bestAmount = Words("Amount", bestBox.transform, 25f, TextAlignmentOptions.Left);
            bestWords = Words("Cause", bestBox.transform, 20f, TextAlignmentOptions.Left);
            bestWords.color = Grey;
            Shrinks(bestWords);
            beforeWords = Words("Before", bestBox.transform, 19f, TextAlignmentOptions.Left);
            beforeWords.color = Grey;
            beforeWords.text = "Just Before It";
        }

        // A long name gets a little smaller before it is cut short.
        static void Shrinks(TextMeshProUGUI words)
        {
            words.enableAutoSizing = true;
            words.fontSizeMax = words.fontSize;
            words.fontSizeMin = words.fontSize * 0.75f;
            words.overflowMode = TextOverflowModes.Ellipsis;
        }

        Picture Pictured(Transform parent)
        {
            var made = new Picture(parent);
            pictures.Add(made);
            return made;
        }

        // A copy of one of the game's own headings.
        RectTransform Heading(Transform header, string words)
        {
            var made = Instantiate(header.gameObject, right);
            made.name = words + " Heading";
            foreach (var extra in made.GetComponentsInChildren<LanguageTextMeshController>(true)) DestroyImmediate(extra);
            foreach (var extra in made.GetComponentsInChildren<CanvasGroup>(true)) DestroyImmediate(extra);
            made.GetComponentInChildren<TMP_Text>(true).text = words;
            return (RectTransform)made.transform;
        }

        // From a press on a player here. The game then shows their stats and name too, and Pick follows from that.
        void Choose(EndPlayer player)
        {
            var report = panel.displayData.runReport;
            for (int i = 0; i < report.playerInfoCount; i++)
                if (report.GetPlayerInfo(i) == player.Info)
                    panel.SetDisplayData(new GameEndReportPanelController.DisplayData { runReport = report, playerIndex = i });
        }

        void Pick()
        {
            var shown = panel.displayData.runReport.GetPlayerInfoSafe(panel.displayData.playerIndex);
            var player = run.Players.FirstOrDefault(p => p.Info == shown) ?? run.Players[0];
            if (picked == player) return;
            picked = player;
            if (graph) graph.Pick(picked);
            leftSize = rightSize = Vector2.zero;
        }

        void LateUpdate()
        {
            if (!damage) return;
            try
            {
                // The game lays its panels out after this screen is made, and again when the chat comes or goes.
                var size = ((RectTransform)left.parent).rect.size;
                if (size != leftSize && size.x > 1f) { leftSize = size; ArrangeLeft(size); }
                size = ((RectTransform)right.parent).rect.size;
                if (size != rightSize && size.x > 1f) { rightSize = size; ArrangeRight(); }
                if (graph) Zoomed(!graph.Whole);
                if (Time.unscaledTime < nextPictures) return;
                nextPictures = Time.unscaledTime + 0.25f;
                foreach (var picture in pictures) picture.Update();
            }
            catch (Exception e) { Fail(e); }
        }

        void ArrangeLeft(Vector2 size)
        {
            float top = ((RectTransform)tabsRoot.transform.parent).rect.height + 2f * PageGap;
            Parts.Stretch(left, Vector2.zero, Vector2.one, new Vector2(PageGap, PageGap), new Vector2(-PageGap, -top));
            float width = size.x - 2f * PageGap, height = size.y - PageGap - top;

            // In a big party the rows get thinner, and past that only those with the most damage are listed. The one chosen always is.
            float room = height * RowsShare, pitch = Mathf.Clamp(room / rows.Count, LeastRowPitch, RowPitch);
            int fit = Mathf.Clamp(Mathf.FloorToInt(room / pitch + 0.01f), 1, rows.Count);
            float k = pitch / RowPitch, y = 8f;
            double most = run.Players[0].Total;
            var listed = rows.Take(fit).ToList();
            var chosen = rows.First(r => r.Player == picked);
            if (!listed.Contains(chosen)) listed[fit - 1] = chosen;
            foreach (var row in rows)
            {
                bool shown = listed.Contains(row);
                row.Edge.gameObject.SetActive(shown);
                if (!shown) continue;
                ArrangeRow(row, y, width - 2f * Side, pitch - 6f * k, k, most);
                y += pitch;
            }

            Parts.Box(team.rectTransform, Side + 4f, y, 250f, 32f);
            Parts.Box(hint.rectTransform, width - Side - 304f, y, 300f, 32f);
            y += 34f;
            if (tooShort) { Parts.Box(tooShort.rectTransform, Side, y, width - 2f * Side, height - y - 4f); return; }
            Parts.Box((RectTransform)whole.transform, width / 2f - 73f, y - 33f, 146f, 31f);
            Parts.Box((RectTransform)graph.transform, Side, y, width - 2f * Side, height - y - 6f);
            graph.Redraw();
        }

        void ArrangeRow(PlayerRow row, float y, float width, float height, float k, double most)
        {
            var p = row.Player;
            bool on = p == picked;
            Parts.Box(row.Edge.rectTransform, Side, y, width, height);
            row.Edge.color = on ? EdgeOn : EdgeOff;
            Paint(row.Button, on ? RowOn : RowOff, on ? RowOnHover : RowHover);
            float face = height - 10f * k, middle = height / 2f - 1.5f;
            Parts.Box(row.Face.Back.rectTransform, 5f * k, middle - face / 2f, face, face);
            row.Face.Show(p.Portrait, p.Colour, p.Shared);
            row.Face.Box(p.Colour, 2f);
            // The words shrink less than the row, so they can still be read in a big party.
            foreach (var words in new[] { row.Name, row.Total, row.Share }) words.fontSize = Mathf.Min(21f, height * 0.7f);
            row.Class.fontSize = Mathf.Min(18f, height * 0.6f);

            const float NameX = 52f, BarX = 300f, TotalWidth = 125f, ShareWidth = 62f;
            row.Name.text = p.Name;
            float room = BarX - NameX - 12f, named = Mathf.Min(room, row.Name.preferredWidth + 2f), rest = room - named - 10f;
            Parts.Box(row.Name.rectTransform, NameX, 0f, named, height - 3f);
            row.Class.text = p.Class;
            row.Class.gameObject.SetActive(rest >= Mathf.Min(row.Class.preferredWidth, 60f));
            Parts.Box(row.Class.rectTransform, NameX + named + 10f, 0f, rest, height - 3f);
            float right = width - 14f;
            Parts.Box(row.Share.rectTransform, right - ShareWidth, 0f, ShareWidth, height - 3f);
            Parts.Box(row.Total.rectTransform, right - ShareWidth - TotalWidth, 0f, TotalWidth, height - 3f);
            row.Total.text = Tracker.Short((ulong)p.Total);
            row.Share.text = run.Total > 0 ? Percent(p.Total / run.Total) : "";
            Fill(row.Track, row.Fill, BarX, middle - 5f * k, right - ShareWidth - TotalWidth - 12f - BarX, 10f * k, most > 0 ? p.Total / most : 0, p.Colour);
        }

        static void Fill(Bar track, Bar fill, float x, float y, float width, float height, double share, Color colour)
        {
            Parts.Box(track.rectTransform, x, y, width, height);
            Parts.Stretch(fill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp01((float)share), 1f), Vector2.zero, Vector2.zero);
            fill.color = colour;
            // Drawn to fit the screen's pixels, which change with where it is.
            track.SetVerticesDirty();
            fill.SetVerticesDirty();
        }

        static string Percent(double share) { return share > 0 && share < 0.01 ? "<1%" : (100 * share).ToString("0") + "%"; }

        // The biggest, then one row for the rest and Other, then what wasn't recorded.
        static List<EndSource> Listed(EndPlayer p, int count)
        {
            if (p.Sources.Count <= count) return p.Sources;
            var unknown = p.Sources.Where(s => !s.Known).ToList();
            var known = p.Sources.Where(s => s.Known).ToList();
            int kept = count - unknown.Count - 1;
            var list = known.Take(kept).ToList();
            list.Add(new EndSource { Look = new SourceLook { Name = "Other" }, Amount = known.Skip(kept).Sum(s => s.Amount), Known = true });
            list.AddRange(unknown);
            return list;
        }

        void ArrangeRight()
        {
            Parts.Stretch(right, Vector2.zero, Vector2.one, new Vector2(PageGap, PageGap), new Vector2(-PageGap, -PageGap));
            float width = rightSize.x - 2f * PageGap, height = rightSize.y - 2f * PageGap, inside = width - 2f * Side;
            var p = picked;
            Parts.Box(sourceHead, 0f, 0f, width, HeadHeight);
            Parts.Box(face.Back.rectTransform, Side + 2f, 60f, 58f, 58f);
            face.Show(p.Portrait, p.Colour, p.Shared);
            face.Box(p.Colour, 3f);
            playerName.text = p.Name;
            playerTotal.text = Tracker.Short((ulong)p.Total);
            split.text = p.Split;
            float words = Side + 76f;
            Parts.Box(playerTotal.rectTransform, width - Side - 154f, 60f, 150f, 32f);
            Parts.Box(playerName.rectTransform, words, 60f, width - words - Side - 160f, 32f);
            Parts.Box(split.rectTransform, words, 92f, width - words - Side, 28f);

            float bestTop = height - Side - BestHeight, headTop = bestTop - HeadHeight - 4f, boxTop = 130f, boxHeight = headTop - 10f - boxTop;
            Parts.Box(sourceBox.rectTransform, Side, boxTop, inside, boxHeight);
            float pitch = Mathf.Min(SourcePitch, (boxHeight - 10f) / SourcesShown);
            var list = Listed(p, SourcesShown);
            double all = Math.Max(p.Total, p.Sources.Sum(s => s.Amount)), most = list.Count > 0 ? list.Max(s => s.Amount) : 0;
            for (int i = 0; i < sourceRows.Count; i++)
            {
                var row = sourceRows[i];
                row.Root.SetActive(i < list.Count);
                if (i >= list.Count) continue;
                var s = list[i];
                Parts.Box((RectTransform)row.Root.transform, 10f, 5f + i * pitch, inside - 20f, pitch);
                float wide = inside - 20f, icon = pitch - 7f;
                row.Picture.Show(s.Look);
                row.Picture.Place(0f, 3.5f, icon);
                Parts.Box(row.Name.rectTransform, pitch, 0f, 190f, pitch);
                row.Name.text = s.Look.Name;
                row.Name.color = s.Known ? Color.white : Grey;
                Parts.Box(row.Share.rectTransform, wide - 60f, 0f, 56f, pitch);
                Parts.Box(row.Amount.rectTransform, wide - 160f, 0f, 100f, pitch);
                row.Share.text = all > 0 ? Percent(s.Amount / all) : "";
                row.Amount.text = Tracker.Short((ulong)s.Amount);
                float barX = pitch + 198f;
                Fill(row.Track, row.Fill, barX, pitch / 2f - 5f, wide - 168f - barX, 10f, most > 0 ? s.Amount / most : 0, s.Known ? p.Colour : UnknownColour);
            }

            Parts.Box(bestHead, Side, headTop, inside, HeadHeight);
            Parts.Box(bestBox.rectTransform, Side, bestTop, inside, BestHeight);
            bestPicture.Show(p.BestLook);
            bestPicture.Place(14f, 14f, 64f);
            float x = p.BestLook != null ? 92f : 18f;
            Parts.Box(bestAmount.rectTransform, x, 12f, inside - x - 14f, 34f);
            Parts.Box(bestWords.rectTransform, x, 46f, inside - x - 14f, 32f);
            bestAmount.text = ((ulong)p.Best).ToString("N0");
            bestWords.text = p.BestWords;

            const float First = 164f, Wide = 92f;
            int fit = Mathf.Min(p.Before.Count, Mathf.FloorToInt((inside - First) / Wide));
            beforeWords.gameObject.SetActive(fit > 0);
            Parts.Box(beforeWords.rectTransform, 18f, 100f, 150f, 44f);
            for (int i = 0; i < Mathf.Max(fit, before.Count); i++)
            {
                if (i == before.Count) before.Add(new BeforePart { Picture = Pictured(bestBox.transform), Count = Words("Count", bestBox.transform, 19f, TextAlignmentOptions.Left) });
                var part = before[i];
                bool used = i < fit;
                part.Picture.Show(used ? p.Before[i].Look : null);
                part.Count.gameObject.SetActive(used);
                if (!used) continue;
                part.Picture.Place(First + i * Wide, 102f, 40f);
                Parts.Box(part.Count.rectTransform, First + i * Wide + 45f, 100f, Wide - 45f, 44f);
                part.Count.text = "x" + p.Before[i].Count;
            }
        }
    }

    // The game keeps a button selected after the mouse has left it, so the last row it crossed would keep its white outline and look
    // like the picked one. With a controller the selection is where you are, so it stays.
    class LetGo : MonoBehaviour, IPointerExitHandler
    {
        public void OnPointerExit(PointerEventData data)
        {
            var events = GetComponent<HGButton>().eventSystem;
            if (events && events.currentInputSource != MPEventSystem.InputSource.Gamepad && events.currentSelectedGameObject == gameObject)
                events.SetSelectedGameObject(null);
        }
    }
}
