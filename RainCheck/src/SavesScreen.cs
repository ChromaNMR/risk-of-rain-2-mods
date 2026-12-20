// The lobby's saves screen: the saved runs on the left, and what is in the chosen one on the right, so a save can be told
// apart without loading it. Opened from the strip under Ready, or from Load in the pause menu.
// It is drawn over the pause screen, which already gives it the pointer, controller input and a blurred lobby behind it.
// Everything is placed by hand on a page of fixed size, which is then scaled to the screen. Positions are from the top left
// corner of whatever a part is in, y counted downwards.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.Stats;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace RainCheck
{
    static class SavesScreen
    {
        // Tune the colours here.
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);                        // over the lobby
        static readonly Color PageFill = new Color(0.05f, 0.055f, 0.08f, 0.97f);
        static readonly Color PageEdge = new Color(0.34f, 0.38f, 0.46f, 1f);
        static readonly Color RowFill = new Color(0.114f, 0.13f, 0.17f, 1f);            // a run or a save
        static readonly Color RowEdge = new Color(0.24f, 0.275f, 0.34f, 1f);
        static readonly Color RowHover = new Color(0.19f, 0.22f, 0.285f, 1f);
        static readonly Color ChosenFill = new Color(0.29f, 0.17f, 0.04f, 1f);          // the one shown on the right
        static readonly Color ChosenEdge = new Color(1f, 0.705f, 0.35f, 1f);
        static readonly Color ChosenHover = new Color(0.38f, 0.23f, 0.06f, 1f);
        static readonly Color ButtonFill = new Color(0.145f, 0.165f, 0.21f, 1f);        // every button: neutral slate
        static readonly Color ButtonEdge = new Color(0.545f, 0.59f, 0.66f, 1f);
        static readonly Color ButtonHover = new Color(0.27f, 0.31f, 0.39f, 1f);
        static readonly Color FreshChosenFill = new Color(0.15f, 0.6f, 0.2f, 1f);       // Fresh Run Selected: green
        static readonly Color White = Color.white;
        static readonly Color Grey = new Color(0.68f, 0.72f, 0.78f, 1f);
        static readonly Color Amber = new Color(1f, 0.705f, 0.35f, 1f);                 // when it was played, and damage
        static readonly Color Problem = new Color(1f, 0.5f, 0.45f, 1f);
        static readonly Color BarBack = new Color(0.17f, 0.19f, 0.23f, 1f);

        const float ScreenWidth = 2000f, ScreenHeight = 1125f;      // the size everything here is measured for
        const float PageWidth = 1860f, PageHeight = 1078f, Margin = 32f;
        const float Top = 92f;              // where both sides start, under the title
        const float ListWidth = 830f, RunHeight = 98f, SaveHeight = 62f, RowGap = 8f;
        const float ListHeight = 8f * (RunHeight + RowGap) - RowGap;
        const float DetailsLeft = Margin + ListWidth + 26f, DetailsWidth = PageWidth - Margin - DetailsLeft;
        const float PictureHeight = 230f, PlayersTop = PictureHeight + 20f, SavesTop = PlayersTop + 190f;
        const int MostPlayers = 4;          // shown one by one; the rest are only counted
        const float DoubleClickSeconds = 0.4f;

        // A row that is either chosen or not.
        class Row
        {
            public string Id;
            public Image Edge, Fill, Hover;
            public MPButton Button, Load;       // Load: only a save has one

            public void Show(bool chosen)
            {
                Edge.color = chosen ? ChosenEdge : RowEdge;
                Fill.color = chosen ? ChosenFill : RowFill;
                Hover.color = chosen ? ChosenHover : RowHover;
            }
        }

        static GameObject template, root;       // template: the pause menu button whose font and input layer are used
        static bool fromLobby;
        static readonly List<GameObject> hidden = new List<GameObject>();      // the pause menu's own buttons
        static RectTransform page, details;
        static ScrollRect runList, saveList;
        static List<List<SaveFile>> runs;       // newest first, and each run's saves newest first
        static List<Row> runRows, saveRows;
        static MPButton freshButton, archiveButton, settingsButton, backButton;
        static string chosenRun, chosenSave, message;
        static float lastClick;
        static bool archiveArmed;

        // leaveOnBack: Back returns to the lobby instead of the pause menu.
        public static void Open(GameObject button, bool leaveOnBack)
        {
            Close();
            template = button;
            fromLobby = leaveOnBack;
            foreach (Transform child in button.transform.parent)
                if (child.gameObject.activeSelf) { hidden.Add(child.gameObject); child.gameObject.SetActive(false); }

            var canvas = (RectTransform)button.GetComponentInParent<Canvas>().transform;
            root = new GameObject("RainCheckSaves", typeof(RectTransform));
            root.layer = button.layer;
            root.transform.SetParent(canvas, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = root.AddComponent<Image>();
            dim.color = Dim;                    // also takes every click that misses the page
            root.AddComponent<LayoutElement>().ignoreLayout = true;

            page = Part(root.transform, "Page", 0f, 0f, PageWidth, PageHeight);
            page.anchorMin = page.anchorMax = page.pivot = new Vector2(0.5f, 0.5f);
            page.anchoredPosition = Vector2.zero;
            page.localScale = Vector3.one * Mathf.Min(canvas.rect.width / ScreenWidth, canvas.rect.height / ScreenHeight);

            // Opens on the save that is already picked, if there is one.
            message = null;
            archiveArmed = false;
            chosenRun = Loader.Session == null ? null : RunOf(Loader.Session);
            chosenSave = Loader.Session == null ? null : Loader.Session.Id;
            Draw();
            Plugin.Log.LogInfo("Saves screen: " + runs.Count + " run(s) on a " + canvas.rect.size + " canvas, scale " + page.localScale.x);
        }

        // Puts the pause menu back as it was.
        static void Close()
        {
            if (root)
            {
                root.SetActive(false);      // Destroy only takes effect at the end of the frame
                UnityEngine.Object.Destroy(root);
            }
            root = null;
            foreach (var g in hidden) if (g) g.SetActive(true);
            hidden.Clear();
            Menu.RefreshLoad();
        }

        static void Back()
        {
            Close();
            if (fromLobby) PauseManager.ClosePauseScreen(true);
        }

        static string RunOf(SaveFile f) { return f.RunId ?? f.Id; }

        // You first and then by name. A save holds them in the order they joined, which differs from session to session.
        static List<PlayerState> Players(SaveFile f)
        {
            var you = NetworkUser.readOnlyLocalPlayersList.FirstOrDefault();
            string key = you ? Keys.User(you.id) : null;
            return f.Players.OrderBy(p => p.Key == key ? 0 : 1).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        static void Draw()
        {
            float scrolled = runList ? runList.verticalNormalizedPosition : 1f;
            bool redraw = page.childCount > 0;
            Clear(page);

            bool multi = !RoR2Application.isInSinglePlayer;
            var saves = new List<SaveFile>();
            try { saves = Store.List(multi); }
            catch (Exception e) { Plugin.Log.LogError("Listing saves failed: " + e); message = "Your saves could not be read. See the log."; }
            runs = saves.GroupBy(RunOf).Select(g => g.ToList()).ToList();

            Box(page, "Edge", 0f, 0f, PageWidth, PageHeight, PageEdge);
            Box(page, "Fill", 2f, 2f, PageWidth - 4f, PageHeight - 4f, PageFill);
            Words(page, "Saved Runs", Margin, 22f, 300f, 50f, 38f, White);
            string kind = multi ? "Multiplayer" : "Solo";
            Words(page, message ?? (runs.Count == 0 ? kind : kind + Names.Sep + runs.Count + (runs.Count == 1 ? " run" : " runs, last played first") +
                ". Double-click a run to load its newest save."), Margin + 250f, 30f, PageWidth - 2f * Margin - 250f, 36f, 22f, message == null ? Grey : Problem);

            runRows = new List<Row>();
            saveRows = new List<Row>();
            if (runs.Count == 0)
                Words(page, "No " + (multi ? "multiplayer" : "solo") + " saves yet.\n" + (Plugin.Autosave.Value ? "A run is saved at the start of every stage, or with Save in the pause menu." : "Save a run with Save in the pause menu."),
                    Margin, 420f, PageWidth - 2f * Margin, 100f, 26f, Grey, TextAlignmentOptions.Center);
            else
            {
                if (runs.All(r => RunOf(r[0]) != chosenRun)) { chosenRun = RunOf(runs[0][0]); chosenSave = null; }
                runList = Scroller(page, "Runs", Margin, Top, ListWidth, ListHeight, runs.Count * (RunHeight + RowGap) - RowGap);
                for (int i = 0; i < runs.Count; i++) DrawRun(runs[i], i);
                runList.verticalNormalizedPosition = redraw ? scrolled : 1f;
                if (!redraw) ScrollTo(runList, runs.FindIndex(r => RunOf(r[0]) == chosenRun) * (RunHeight + RowGap), RunHeight);
                details = Part(page, "Details", DetailsLeft, Top, DetailsWidth, ListHeight);
                ShowRun();
            }
            DrawFooter(multi, saves.Count);
            Link();
            message = null;
        }

        static void DrawFooter(bool multi, int count)
        {
            const float height = 56f;
            float y = PageHeight - 24f - height;
            // What the next run would load if nothing is changed.
            bool loads = Menu.NextSave() != null;
            string label = Loader.FreshOnce ? "Fresh Run Selected" : loads ? "Start Fresh Run" : "Next Run Starts Fresh";
            freshButton = Button(page, label, Margin, y, 310f, height, () =>
            {
                if (Loader.FreshOnce) Loader.FreshOnce = false; else Loader.StartFresh();
                Draw();
            }, Loader.FreshOnce ? FreshChosenFill : ButtonFill);
            if (!Loader.FreshOnce && !loads)
            {
                freshButton.interactable = false;
                freshButton.GetComponent<Image>().color = RowEdge;
                freshButton.GetComponentInChildren<TMP_Text>().color = Grey;
            }

            // Two presses, so one stray click can't empty the list.
            archiveButton = count == 0 ? null :
                Button(page, archiveArmed ? "Archive " + count + (count == 1 ? " Save" : " Saves") + "? Press Again" : "Archive All", Margin + 326f, y, 400f, height, () => Archive(multi));

            settingsButton = Button(page, "Settings", PageWidth - Margin - 356f, y, 180f, height, () =>
            {
                var button = template;
                bool leave = fromLobby;
                Close();
                Menu.OpenSettings(button, () => Open(button, leave));
            });
            backButton = Button(page, "Back", PageWidth - Margin - 160f, y, 160f, height, Back);
            if (count == 0) backButton.defaultFallbackButton = true;
        }

        // Where a controller goes from each button. Left to itself the game picks the nearest one, which counts rows scrolled
        // out of sight and leaves no way down from a long list to the buttons under it.
        static void Link()
        {
            var bottom = new[] { freshButton, archiveButton, settingsButton, backButton }.Where(b => b && b.interactable).ToList();
            var run = runRows.FirstOrDefault(r => r.Id == chosenRun);
            var save = saveRows.FirstOrDefault(r => r.Id == chosenSave);
            for (int i = 0; i < runRows.Count; i++)
                Link(runRows[i].Button, i > 0 ? runRows[i - 1].Button : null, i < runRows.Count - 1 ? runRows[i + 1].Button : bottom[0], null, save.Button);
            for (int i = 0; i < saveRows.Count; i++)
            {
                bool last = i == saveRows.Count - 1;
                Link(saveRows[i].Button, i > 0 ? saveRows[i - 1].Button : null, last ? settingsButton : saveRows[i + 1].Button, run.Button, saveRows[i].Load);
                Link(saveRows[i].Load, i > 0 ? saveRows[i - 1].Load : null, last ? backButton : saveRows[i + 1].Load, saveRows[i].Button, null);
            }
            for (int i = 0; i < bottom.Count; i++)
            {
                MPButton up = saveRows.Count == 0 ? null : bottom[i] == backButton ? saveRows.Last().Load : bottom[i] == settingsButton ? saveRows.Last().Button : run.Button;
                Link(bottom[i], up, null, i > 0 ? bottom[i - 1] : null, i < bottom.Count - 1 ? bottom[i + 1] : null);
            }
        }

        static void Link(MPButton button, MPButton up, MPButton down, MPButton left, MPButton right)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }

        static void Archive(bool multi)
        {
            if (!archiveArmed) { archiveArmed = true; Draw(); return; }
            archiveArmed = false;
            try
            {
                int moved = Store.ArchiveAll(multi);
                // The picked save is held in memory, so it would still load after its file moved.
                if (Loader.Session != null && Loader.Session.Multiplayer == multi) Loader.Cancel();
                Chat.Say("Archived " + moved + " " + (multi ? "multiplayer" : "solo") + (moved == 1 ? " save" : " saves") +
                         " to BepInEx/RainCheck/Archive. The next run starts fresh.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Archiving saves failed: " + e);
                message = "Archiving failed. See the log.";
            }
            Draw();
        }

        // A run in the list: its survivors, then how far it got, how it ended and when it was last played.
        static void DrawRun(List<SaveFile> run, int index)
        {
            var newest = run[0];
            string id = RunOf(newest);
            var row = MakeRow(runList.content, id, 0f, index * (RunHeight + RowGap), ListWidth, RunHeight, () => ClickRun(id));
            row.Button.defaultFallbackButton = index == 0;      // where a controller starts
            runRows.Add(row);
            var area = row.Edge.transform;

            var picture = Picture(area, newest, ListWidth - 332f, 2f, 330f, RunHeight - 4f);
            picture.color = new Color(1f, 1f, 1f, 0.5f);
            picture.gameObject.AddComponent<Fade>();

            float x = 12f;
            int shown = newest.Players.Count > MostPlayers ? MostPlayers - 1 : newest.Players.Count;
            foreach (var p in Players(newest).Take(shown)) { Portrait(area, p.Body, x, 13f, 72f); x += 80f; }
            if (shown < newest.Players.Count)
            {
                Words(area, "+" + (newest.Players.Count - shown), x, 13f, 72f, 72f, 26f, Grey, TextAlignmentOptions.Center);
                x += 80f;
            }
            x += 12f;
            float width = ListWidth - x - 14f;
            Words(area, Names.Stage(newest) + Names.Sep + Names.Place(newest), x, 6f, width, 32f, 25f, White);
            Ending(area, Endings.Of(run), x, 36f, width, 28f, 20f);
            bool picked = Loader.Session != null && RunOf(Loader.Session) == id;
            Words(area, Tint(Names.Ago(newest.SavedAt), Amber) + Names.Sep + Names.Clock(newest.Run.Stopwatch) + Names.Sep + run.Count + (run.Count == 1 ? " Save" : " Saves") +
                (picked ? Names.Sep + Tint("Selected", Amber) : ""), x, 65f, width, 26f, 18f, Grey);
        }

        static void ClickRun(string id)
        {
            bool again = id == chosenRun && (OnController() || Time.unscaledTime - lastClick < DoubleClickSeconds);
            lastClick = Time.unscaledTime;
            if (again) { Load(runs.First(r => RunOf(r[0]) == id)[0]); return; }
            if (id == chosenRun) return;
            chosenRun = id;
            chosenSave = null;
            ShowRun();
            Link();
        }

        static bool OnController()
        {
            var events = root.GetComponentInChildren<MPEventSystemLocator>().eventSystem;
            return events && events.currentInputSource == MPEventSystem.InputSource.Gamepad;
        }

        // The right side: the chosen save above, every save of the run below.
        static void ShowRun()
        {
            foreach (var row in runRows) row.Show(row.Id == chosenRun);
            Clear(details);
            var run = runs.First(r => RunOf(r[0]) == chosenRun);
            if (run.All(f => f.Id != chosenSave)) chosenSave = run[0].Id;

            Part(details, "Save", 0f, 0f, DetailsWidth, SavesTop);
            Box(details, "Line", 0f, SavesTop, DetailsWidth, 2f, RowEdge);
            Words(details, "Saves In This Run", 0f, SavesTop + 10f, DetailsWidth, 34f, 24f, White);
            float top = SavesTop + 52f;
            saveRows = new List<Row>();
            saveList = Scroller(details, "Saves", 0f, top, DetailsWidth, ListHeight - top, run.Count * (SaveHeight + RowGap) - RowGap);
            for (int i = 0; i < run.Count; i++) DrawSave(run[i], i);
            ScrollTo(saveList, run.FindIndex(f => f.Id == chosenSave) * (SaveHeight + RowGap), SaveHeight);
            ShowSave();
        }

        // Load sits beside the row and not inside it: the row only shows what is in the save.
        static void DrawSave(SaveFile f, int index)
        {
            const float load = 130f;
            float y = index * (SaveHeight + RowGap), width = DetailsWidth - load - 24f;
            var row = MakeRow(saveList.content, f.Id, 0f, y, width, SaveHeight, () => { chosenSave = f.Id; ShowSave(); Link(); });
            saveRows.Add(row);
            var area = row.Edge.transform;
            Words(area, Names.Stage(f) + Names.Sep + Names.Place(f), 16f, 0f, 330f, SaveHeight, 22f, White);
            Words(area, Names.Clock(f.Run.Stopwatch), 352f, 0f, 90f, SaveHeight, 20f, Grey);
            Words(area, Names.Kind(f), 440f, 0f, 124f, SaveHeight, 20f, Grey);
            Words(area, Names.Played(f.SavedAt), 568f, 0f, width - 584f, SaveHeight, 20f, Amber, TextAlignmentOptions.MidlineRight);

            bool picked = Loader.Session != null && Loader.Session.Id == f.Id;
            row.Load = Button(saveList.content, picked ? "Clear" : "Load", width + 8f, y, load, SaveHeight, () =>
            {
                if (!picked) { Load(f); return; }
                Loader.Cancel();
                Chat.Say("Loading cancelled; " + Loader.NextRunText() + ".");
                Draw();
            }, picked ? ChosenFill : ButtonFill);
        }

        static void ShowSave()
        {
            foreach (var row in saveRows) row.Show(row.Id == chosenSave);
            var run = runs.First(r => RunOf(r[0]) == chosenRun);
            var f = run.First(s => s.Id == chosenSave);
            var area = details.Find("Save");
            Clear(area);

            Box(area, "Edge", 0f, 0f, DetailsWidth, PictureHeight, PageEdge);
            Box(area, "Back", 2f, 2f, DetailsWidth - 4f, PictureHeight - 4f, RowFill);
            Picture(area, f, 2f, 2f, DetailsWidth - 4f, PictureHeight - 4f);
            var shade = Box(area, "Shade", 2f, 60f, DetailsWidth - 4f, PictureHeight - 62f, new Color(0f, 0f, 0f, 0.95f));
            shade.gameObject.AddComponent<Fade>().Upwards = true;       // so the words read on a bright picture
            Words(area, Names.Stage(f) + Names.Sep + Names.Place(f), 22f, 128f, DetailsWidth - 44f, 52f, 40f, White);

            float x = 22f;
            var difficulty = Difficulty(f);
            if (difficulty != null)
            {
                var sprite = difficulty.GetIconSprite();
                if (sprite)
                {
                    var icon = Box(area, "Difficulty", x, 183f, 32f, 32f, White);
                    icon.sprite = sprite;
                    icon.preserveAspect = true;
                    x += 40f;
                }
            }
            ulong team = 0, most = 1;
            foreach (var p in f.Players) { ulong d = Damage(p); team += d; if (d > most) most = d; }
            Words(area, (difficulty != null ? Language.GetString(difficulty.nameToken) + Names.Sep : "") +
                (f.Run.LoopClearCount > 0 ? "Loop " + f.Run.LoopClearCount : "First Loop") + Names.Sep + Names.Clock(f.Run.Stopwatch) +
                (f.Players.Count > 1 ? Names.Sep + Names.Number(team) + " Team Damage" : "") +
                (f.Players.Count > MostPlayers ? Names.Sep + "+" + (f.Players.Count - MostPlayers) + " More Players" : ""),
                x, 182f, DetailsWidth - x - 22f, 34f, 23f, White);

            var tag = Box(area, "Ending", 0f, 14f, 0f, 44f, new Color(0.03f, 0.035f, 0.05f, 0.85f)).rectTransform;
            float tagWidth = Ending(tag, Endings.Of(run), 12f, 4f, 560f, 36f, 25f) + 24f;
            tag.sizeDelta = new Vector2(tagWidth, 44f);
            tag.anchoredPosition = new Vector2(DetailsWidth - tagWidth - 14f, -14f);

            int count = Mathf.Min(f.Players.Count, MostPlayers);
            float column = DetailsWidth / Mathf.Max(3, count), size = count > 3 ? 88f : 112f;
            var players = Players(f);
            for (int i = 0; i < count; i++) DrawPlayer(area, players[i], i * column, column - 18f, size, most);
        }

        static void DrawPlayer(Transform parent, PlayerState p, float x, float width, float size, ulong most)
        {
            var area = Part(parent, "Player", x, PlayersTop, width, 180f);
            Portrait(area, p.Body, 0f, 0f, size);
            float left = size + 14f, w = width - left;
            int items = p.Inventory.Items.Where(i => Counts(i.Name)).Sum(i => i.Permanent);
            Shrink(Words(area, Clean(p.Name), left, -4f, w, 32f, 25f, White));
            Shrink(Words(area, Names.Survivor(p.Body), left, 26f, w, 28f, 20f, Grey));
            Words(area, items + (items == 1 ? " Item" : " Items"), left, 53f, w, 28f, 20f, Grey);
            Words(area, p.Minions.Count + (p.Minions.Count == 1 ? " Ally" : " Allies"), left, 80f, w, 28f, 20f, Grey);

            ulong damage = Damage(p);
            Words(area, "Damage", 0f, 122f, width, 30f, 21f, Grey);
            Words(area, Names.Number(damage), 0f, 122f, width, 30f, 21f, Amber, TextAlignmentOptions.MidlineRight);
            Box(area, "Bar", 0f, 156f, width, 8f, BarBack);
            Box(area, "Share", 0f, 156f, width * (float)((double)damage / most), 8f, Amber);
        }

        // A name too long for its space gets smaller before it is cut off.
        static void Shrink(TMP_Text words)
        {
            words.fontSizeMax = words.fontSize;
            words.fontSizeMin = words.fontSize * 0.65f;
            words.enableAutoSizing = true;
        }

        static ulong Damage(PlayerState p) { return p.Stats == null ? 0 : p.Stats.GetStatValueULong(StatDef.totalDamageDealt); }

        // The ones a player can see in their inventory. The game also uses hidden items, such as the one for the difficulty.
        static bool Counts(string item)
        {
            var def = ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(item));
            return def && !def.hidden && def.tier != ItemTier.NoTier;
        }

        static DifficultyDef Difficulty(SaveFile f)
        {
            var choice = f.Run.Rules.Where(r => r.StartsWith("Difficulty.")).Select(r => RuleCatalog.FindChoiceDef(r)).FirstOrDefault(c => c != null);
            return choice == null ? null : DifficultyCatalog.GetDifficultyDef(choice.difficultyIndex);
        }

        // The icon and the words of an ending in its own colour. Returns how wide it came out.
        static float Ending(Transform parent, GameEndingDef ending, float x, float y, float width, float height, float size)
        {
            float start = x;
            if (ending && ending.icon)
            {
                var icon = Box(parent, "EndingIcon", x, y, height, height, White);
                icon.sprite = ending.icon;
                icon.preserveAspect = true;
                x += height + 8f;
            }
            // Each ending has two colours, and which of them is dark differs, so the one that reads on a dark page is used.
            var colour = !ending ? White : Bright(ending.foregroundColor) > Bright(ending.backgroundColor) ? ending.foregroundColor : ending.backgroundColor;
            colour.a = 1f;
            var words = Words(parent, ending ? Language.GetString(ending.endingTextToken) : "In Progress", x, y, width - (x - start), height, size, colour);
            return x - start + Mathf.Min(words.preferredWidth, width - (x - start));
        }

        static float Bright(Color c) { return c.r * 0.3f + c.g * 0.6f + c.b * 0.1f; }

        static void Load(SaveFile f)
        {
            try
            {
                Loader.Choose(f);
                Chat.Say("Selected " + Names.OneLine(f) + ". Start the run to continue it.");
                // Straight back to the lobby, where the strip under Ready shows what was picked.
                Close();
                PauseManager.ClosePauseScreen(true);
            }
            catch (UserError e) { message = "Can't load that save. " + e.Message; Draw(); }
        }

        // Players' names go into rich text, where a < would start a tag.
        static string Clean(string name) { return (name ?? "").Replace("<", "").Replace(">", ""); }

        static string Tint(string text, Color colour) { return "<color=#" + ColorUtility.ToHtmlStringRGB(colour) + ">" + text + "</color>"; }

        // The parts everything above is made of.

        static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);     // gone now, so it can't be found or counted until the frame ends
                UnityEngine.Object.Destroy(child);
            }
        }

        static RectTransform Part(Transform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = root.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        static Image Box(Transform parent, string name, float x, float y, float width, float height, Color colour)
        {
            var image = Part(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI Words(Transform parent, string text, float x, float y, float width, float height, float size, Color colour,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var t = Part(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            var like = template.GetComponentInChildren<TMP_Text>(true);
            if (like)
            {
                t.font = like.font;
                t.fontSharedMaterial = like.fontSharedMaterial;
            }
            t.fontSize = size;
            t.color = colour;
            t.alignment = align;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        // A survivor's icon in a frame. Empty for a survivor from a mod that is no longer installed.
        static void Portrait(Transform parent, string bodyName, float x, float y, float size)
        {
            var frame = Box(parent, "Portrait", x, y, size, size, RowEdge).transform;
            Box(frame, "Back", 2f, 2f, size - 4f, size - 4f, ButtonFill);
            var prefab = BodyCatalog.FindBodyPrefab(bodyName);
            var body = prefab ? prefab.GetComponent<CharacterBody>() : null;
            if (!body || !body.portraitIcon) return;
            var image = Part(frame, "Face", 2f, 2f, size - 4f, size - 4f).gameObject.AddComponent<RawImage>();
            image.texture = body.portraitIcon;
            image.raycastTarget = false;
        }

        // The stage's picture, cut to fill the space. Hidden until it has loaded, since most are only addresses until asked for.
        static RawImage Picture(Transform parent, SaveFile f, float x, float y, float width, float height)
        {
            var image = Part(parent, "Stage", x, y, width, height).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
            Action<Texture> show = t =>
            {
                if (!image || !t) return;
                float wide = width / height / ((float)t.width / t.height);
                image.uvRect = wide > 1f ? new Rect(0f, (1f - 1f / wide) / 2f, 1f, 1f / wide) : new Rect((1f - wide) / 2f, 0f, wide, 1f);
                image.texture = t;
                image.enabled = true;
            };
            var scene = SceneCatalog.GetSceneDefFromSceneName(f.Run.Scene);
            if (!scene) return image;
#pragma warning disable 618   // obsolete for the game itself, but still where other mods put their pictures
            var ready = scene.previewTexture;
#pragma warning restore 618
            var address = scene.previewTextureReference;
            if (ready) show(ready);
            else if (address != null && address.RuntimeKeyIsValid())
                Addressables.LoadAssetAsync<Texture>(address.RuntimeKey).Completed += h => show(h.Result);
            return image;
        }

        static Row MakeRow(Transform parent, string id, float x, float y, float width, float height, Action onClick)
        {
            var row = new Row { Id = id, Edge = Box(parent, "Row", x, y, width, height, RowEdge) };
            row.Fill = Box(row.Edge.transform, "Fill", 2f, 2f, width - 4f, height - 4f, RowFill);
            row.Hover = Box(row.Edge.transform, "Hover", 2f, 2f, width - 4f, height - 4f, RowHover);
            row.Button = Clickable(row.Edge, row.Hover, onClick);
            return row;
        }

        static MPButton Button(Transform parent, string label, float x, float y, float width, float height, Action onClick, Color? fill = null)
        {
            var edge = Box(parent, "Button", x, y, width, height, ButtonEdge);
            Box(edge.transform, "Fill", 2f, 2f, width - 4f, height - 4f, fill ?? ButtonFill);
            var hover = Box(edge.transform, "Hover", 2f, 2f, width - 4f, height - 4f, ButtonHover);
            Words(edge.transform, label, 8f, 0f, width - 16f, height, 24f, White, TextAlignmentOptions.Center);
            return Clickable(edge, hover, onClick);
        }

        // The game's own button type, so a controller can reach it and it makes the menu's sounds. It finds the player's input
        // through the locator, which has to be there first, and shows and hides the hover fill itself.
        static MPButton Clickable(Image area, Image hover, Action onClick)
        {
            area.raycastTarget = true;
            hover.gameObject.SetActive(false);
            area.gameObject.AddComponent<MPEventSystemLocator>();
            var button = area.gameObject.AddComponent<HGButton>();
            button.transition = Selectable.Transition.None;
            button.hoverHighlightGameObject = hover.gameObject;
            var like = template.GetComponentInChildren<MPButton>(true);
            if (like) button.requiredTopLayer = like.requiredTopLayer;
            button.onClick.AddListener(() =>
            {
                try { onClick(); }
                catch (Exception e) { Plugin.Log.LogError("Saves screen button failed: " + e); }
            });
            return button;
        }

        // A list that scrolls when it is longer than its space, with a bar beside it.
        static ScrollRect Scroller(Transform parent, string name, float x, float y, float width, float height, float length)
        {
            var view = Part(parent, name, x, y, width, height);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear;      // so the wheel also works between the rows
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = Part(view, "Content", 0f, 0f, width, length);
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            if (length > height)
            {
                var track = Box(parent, name + "Bar", x + width + 6f, y, 8f, height, BarBack);
                track.raycastTarget = true;
                var handle = Box(track.transform, "Handle", 0f, 0f, 8f, height, ButtonEdge);
                handle.raycastTarget = true;
                handle.rectTransform.sizeDelta = Vector2.zero;      // the bar sets its size through its anchors
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = handle.rectTransform;
                bar.targetGraphic = handle;
                bar.navigation = new Navigation { mode = Navigation.Mode.None };
                scroll.verticalScrollbar = bar;
                view.gameObject.AddComponent<FollowSelection>().Scroll = scroll;
            }
            return scroll;
        }

        // Moves a list just far enough to show what is at `top`.
        internal static void ScrollTo(ScrollRect scroll, float top, float height)
        {
            float view = scroll.viewport.rect.height, most = scroll.content.rect.height - view;
            if (most <= 0f) return;
            float at = scroll.content.anchoredPosition.y;
            at = Mathf.Clamp(Mathf.Clamp(at, top + height - view, top), 0f, most);
            scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, at);
        }
    }

    // Keeps the row a controller is on in view. A mouse scrolls for itself, and would have the list move under it.
    class FollowSelection : MonoBehaviour
    {
        public ScrollRect Scroll;
        GameObject last;

        void Update()
        {
            var locator = GetComponentInChildren<MPEventSystemLocator>();
            var events = locator ? locator.eventSystem : null;
            if (!events || events.currentInputSource != MPEventSystem.InputSource.Gamepad) return;
            var now = events.currentSelectedGameObject;
            if (now == last) return;
            last = now;
            if (!now || now.transform.parent != Scroll.content) return;
            var rt = (RectTransform)now.transform;
            SavesScreen.ScrollTo(Scroll, -rt.anchoredPosition.y, rt.rect.height);
        }
    }

    // Makes a picture fade out towards its left edge, or towards its top.
    class Fade : BaseMeshEffect
    {
        public bool Upwards;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var area = graphic.rectTransform.rect;
            var v = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                float share = Upwards ? (area.yMax - v.position.y) / area.height : (v.position.x - area.xMin) / area.width;
                v.color.a = (byte)(v.color.a * Mathf.Clamp01(share));
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
