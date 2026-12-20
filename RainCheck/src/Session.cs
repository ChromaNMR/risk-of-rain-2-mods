// What happens during a run: keeping the stage-start snapshot, writing saves, and loading one.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;
using Path = System.IO.Path;

namespace RainCheck
{
    // The state at the start of the current stage, which a save replays from.
    static class Tracker
    {
        public static string RunId;
        public static bool Multiplayer;
        static RunState stageRun;
        // The scene the game was last told to load. Run.Start and a ProperSave load both ask for the stage before announcing
        // the run, so by then this is the stage the run starts on.
        public static string RequestedScene;
        static bool playersPending;
        static readonly Dictionary<string, PlayerState> stagePlayers = new Dictionary<string, PlayerState>();

        public static bool CanSave(Run run)
        {
            string mode = GameModeCatalog.GetGameModeName(run.gameModeIndex);
            return mode == "ClassicRun" || mode == "EclipseRun";
        }

        // Called before Run.Start, because players are restored (and remapped) inside it.
        public static void BeginLoaded(SaveFile loaded)
        {
            stagePlayers.Clear();
            Multiplayer = loaded.Multiplayer;
            RunId = loaded.RunId;
            stageRun = loaded.Run.Clone();
            foreach (var p in loaded.Players) stagePlayers[p.Key] = p;
            Store.MarkRun(RunId, false);
            Endings.Reopened(RunId);
        }

        // A defeat or an ending: the run is over, so the next run starts fresh instead of resuming it. Checkpoint & End
        // ends a run without going through here, so a run it ended stays resumable.
        public static void OnGameOver(Run run, GameEndingDef ending)
        {
            if (!NetworkServer.active || run.isGameOverServer || CheckpointEnd.Ending || RunId == null) return;
            Store.MarkRun(RunId, true);
            Endings.Ended(RunId, ending);
        }

        public static void OnRunStart(Run run, bool loadedByOther)
        {
            // With no run id, nothing is tracked or marked as the last run, so the run RainCheck would resume is still
            // there once the two mods work together again.
            if (Loader.Restoring != null || OtherSaveMod.Blocked) return;
            stagePlayers.Clear();
            Multiplayer = !RoR2Application.isInSinglePlayer;
            RunId = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            // ProperSave restores the stage after the one it loads as the next stage, so a run it loaded is on the scene it
            // asked for. Taking the next stage would make every save on this stage skip ahead by one.
            var scene = loadedByOther && RequestedScene != null ? SceneCatalog.GetSceneDefFromSceneName(RequestedScene) : null;
            stageRun = Capture.Run(run, scene ? scene : (SceneDef)Game.RunNextStageScene.GetValue(run));
            SnapshotPlayers();
            playersPending = loadedByOther;
            Store.MarkRun(RunId, false);
        }

        // ProperSave gives players their items only after the run is announced, so they are read again once the stage is up.
        public static void OnStageBegin()
        {
            if (!playersPending) return;
            playersPending = false;
            if (Run.instance && RunId != null) SnapshotPlayers();
        }

        public static void OnStageAdvanced(Run run, SceneDef next)
        {
            if (OtherSaveMod.Blocked) return;
            stageRun = Capture.Run(run, next);
            SnapshotPlayers();
        }

        static void SnapshotPlayers()
        {
            foreach (var pc in PlayerCharacterMasterController.instances)
            {
                if (!pc || !pc.master || !pc.networkUser) continue;
                var p = Capture.Player(pc);
                stagePlayers[p.Key] = p;
            }
        }

        // A loaded character now belongs to whoever took it over; later saves file it under them.
        public static void Remap(string savedKey, PlayerCharacterMasterController pc)
        {
            PlayerState p;
            if (!stagePlayers.TryGetValue(savedKey, out p)) return;
            stagePlayers.Remove(savedKey);
            p.Key = Keys.User(pc.networkUser.id);
            p.Name = pc.networkUser.userName;
            stagePlayers[p.Key] = p;
        }

        public static void OnRunEnd()
        {
            RunId = null;
            playersPending = false;
            stageRun = null;
            stagePlayers.Clear();
        }

        // At each new stage, just before it loads: the stage-start snapshot has just been taken, so what everyone
        // holds now is what they start the stage with. A failure is logged and the run carries on.
        public static void Autosave(Run run)
        {
            if (OtherSaveMod.Blocked || !Plugin.Autosave.Value || !CanSave(run) || run.isGameOverServer) return;
            try
            {
                var f = Save(true);
                Plugin.Log.LogInfo("Autosaved: " + f.FilePath);
            }
            catch (Exception e) { Plugin.Log.LogError("Autosave failed: " + e); }
        }

        public static SaveFile Save(bool autosave = false)
        {
            var run = Run.instance;
            if (OtherSaveMod.Blocked) throw new UserError(OtherSaveMod.Why);
            if (!NetworkServer.active) throw new UserError("Only the host can save.");
            if (!run || stageRun == null) throw new UserError("No run to save.");
            if (!CanSave(run)) throw new UserError("Only classic and Eclipse runs can be saved.");
            if (run.isGameOverServer) throw new UserError("The run is over.");

            // Time, team level and event flags as they are now; the stage and its random number
            // generators from the stage start, so the loaded stage is built the same way again.
            var r = Capture.Run(run, null);
            r.Scene = stageRun.Scene;
            r.Rngs = stageRun.Rngs;
            r.TrialArtifact = stageRun.TrialArtifact;
            var now = DateTime.Now;
            var f = new SaveFile
            {
                RunId = RunId,
                // With Keep Every Stage, an autosave gets a time like a manual save, so it never replaces another,
                // and keeps the suffix so the saves screen still marks it as an autosave.
                Id = RunId + (autosave && !Plugin.KeepEveryStage.Value ? SaveFile.AutosaveSuffix
                    : "_" + now.ToString("yyyyMMdd-HHmmss") + (autosave ? SaveFile.AutosaveSuffix : "")),
                Multiplayer = Multiplayer,
                SavedAt = now,
                Run = r.Clone(),
                Extras = Api.Collect(),
            };
            var seen = new HashSet<string>();
            foreach (var pc in PlayerCharacterMasterController.instances)
            {
                if (!pc || !pc.master || !pc.networkUser) continue;
                string key = Keys.User(pc.networkUser.id);
                PlayerState start;
                stagePlayers.TryGetValue(key, out start);
                PlayerState p = Plugin.ItemsAtStageStart.Value && start != null ? start : Capture.Player(pc);
                // Stats are always as they are now, so kills and time on this stage count.
                if (p == start)
                    p = new PlayerState
                    {
                        Key = start.Key, Name = start.Name, Body = start.Body, Money = start.Money,
                        VoidCoins = start.VoidCoins, Inventory = start.Inventory, Minions = start.Minions,
                        Stats = Capture.Player(pc).Stats,
                    };
                f.Players.Add(p);
                seen.Add(key);
            }
            // Players who left mid-run keep their character in the save so they can take it back.
            foreach (var kv in stagePlayers)
                if (!seen.Contains(kv.Key)) f.Players.Add(kv.Value);

            Store.Write(f);
            return f;
        }
    }

    static class Loader
    {
        public static SaveFile Session;     // chosen in the lobby, waiting for the run to start
        public static SaveFile Restoring;   // the save the current run was loaded from
        // Start Fresh Run: the next run ignores Auto Resume, once. Never written to the config, so the setting itself
        // stays on and the run after that resumes as usual.
        public static bool FreshOnce;
        // True while the current run was loaded by another save mod.
        public static bool LoadedByOther { get; private set; }
        static Run hookedRun;       // the run whose start went through BeforeRunStart
        static bool pickFirstStage;
        static List<PlayerState> unclaimed = new List<PlayerState>();
        static ulong? pendingTeamExp;
        static readonly List<PendingMinions> minionQueue = new List<PendingMinions>();

        class PendingMinions
        {
            public CharacterMaster Owner;
            public List<MinionState> Minions;
            public float BodySeenAt = -1f;
        }

        public static void Choose(SaveFile f)
        {
            if (OtherSaveMod.Blocked) throw new UserError(OtherSaveMod.Why);
            var pgc = PreGameController.instance;
            if (!NetworkServer.active || !pgc || Run.instance) throw new UserError("Open a lobby as host first.");
            string mode = GameModeCatalog.GetGameModeName(pgc.gameModeIndex);
            if (mode != f.Run.GameMode) throw new UserError("This save is for " + f.Run.GameMode + "; the lobby is " + mode + ".");
            if (f.Multiplayer == RoR2Application.isInSinglePlayer)
                throw new UserError(f.Multiplayer ? "This is a multiplayer save; open a multiplayer lobby." : "This is a solo save; open a solo lobby.");
            try { f = Store.Fresh(f); }
            catch (Exception e)
            {
                Plugin.Log.LogError("Reading the picked save failed: " + e);
                throw new UserError("That save could not be read. See the log.");
            }
            Session = f;
            FreshOnce = false;
            ShowInLobby(pgc, f);
        }

        // Puts the save's survivors on matching players in the lobby so everyone sees what they will play.
        // The rules and seed are applied when the run starts.
        static void ShowInLobby(PreGameController pgc, SaveFile f)
        {
            foreach (var user in NetworkUser.readOnlyInstancesList)
            {
                var p = f.Players.FirstOrDefault(x => x.Key == Keys.User(user.id));
                if (p == null) continue;
                var index = BodyCatalog.FindBodyIndex(p.Body);
                if (Restore.IsLobbySurvivor(index)) user.NetworkbodyIndexPreference = index;
            }
        }

        public static void Cancel() { Session = null; }

        // Drops a picked save too, since that would otherwise still load. With Auto Resume off that alone is enough.
        public static void StartFresh()
        {
            Session = null;
            FreshOnce = AutoResumes;
        }

        // Auto Resume guesses what the player wants, so beside another save mod it only does so when told to.
        public static bool AutoResumes
        {
            get { return Plugin.AutoResume.Value && (!OtherSaveMod.Installed || Plugin.PreferRainCheck.Value); }
        }

        // ProperSave's load replaces Run.Start, and it hooks in above RainCheck, so BeforeRunStart and AfterRunStart never
        // run for it. It still announces the run, which is when RainCheck starts keeping track of it.
        public static void OnRunStartEvent(Run run)
        {
            if (!NetworkServer.active || hookedRun == run) return;
            string other = OtherSaveMod.LoadingNow();
            if (other == null) return;
            StepAside(other);
            Tracker.OnRunStart(run, true);
        }

        // The other mod's save goes into this run, so RainCheck's pick is dropped rather than kept for the next run.
        static void StepAside(string other)
        {
            bool picked = Session != null;
            Session = null;
            Restoring = null;
            FreshOnce = false;
            LoadedByOther = true;
            Plugin.Log.LogInfo(other + " is loading its save, so RainCheck loads nothing" + (picked ? " and drops the picked save." : "."));
            if (picked) Chat.Say(other + " loaded its own save, so the RainCheck save you picked was skipped.");
        }

        // For the chat line after a pick is undone: Auto Resume may still carry the last run on.
        public static string NextRunText()
        {
            var pgc = PreGameController.instance;
            bool resumes = pgc && !FreshOnce && Resumable(GameModeCatalog.GetGameModeName(pgc.gameModeIndex)) != null;
            return resumes ? "the next run continues your last run" : "the next run starts fresh";
        }

        public static void BeforeRunStart(Run run)
        {
            Restoring = null;
            LoadedByOther = false;
            hookedRun = run;
            if (!NetworkServer.active) return;
            string other = OtherSaveMod.LoadingNow();
            if (other != null) { StepAside(other); return; }
            // Used up by this run whatever happens next, so Auto Resume works again from here on.
            bool fresh = FreshOnce;
            FreshOnce = false;
            // A save picked in the lobby wins; otherwise a run that was left unfinished is picked up again, unless
            // the host chose Start Fresh Run.
            if (Session == null && !fresh)
            {
                Session = Resumable(GameModeCatalog.GetGameModeName(run.gameModeIndex), true);
                if (Session != null)
                    Chat.Say("Continuing your last run from stage " + (Session.Run.StageClearCount + 1) + ". To start over instead, click the strip under Ready before starting and use Start Fresh Run.");
            }
            if (Session == null) return;
            var f = Session;
            Session = null;
            if (GameModeCatalog.GetGameModeName(run.gameModeIndex) != f.Run.GameMode)
            {
                Chat.Say("The lobby's game mode changed, so the save was not loaded.");
                return;
            }
            Restoring = f;
            pickFirstStage = true;
            unclaimed = new List<PlayerState>(f.Players);
            Tracker.BeginLoaded(f);
            // Before Run.Start, so the stage snapshot it takes already has the trial artifact.
            Restore.TrialArtifact(f.Run);
            run.SetRuleBook(Restore.Rules(run.ruleBook, f.Run.Rules));
            run.seed = f.Run.Seed;
            Plugin.Log.LogInfo("Loading " + f.Id);
        }

        // The newest save of the last run, if that run did not end in a defeat or an ending. Nothing if that run
        // never reached a save, or its save is for another mode. The lobby indicator asks too, to show what starting
        // the run will do.
        public static SaveFile Resumable(string gameMode, bool forLoading = false)
        {
            if (OtherSaveMod.Blocked || !AutoResumes) return null;
            try
            {
                string id = Store.OpenRunId();
                if (id == null) return null;
                var f = Store.List(!RoR2Application.isInSinglePlayer).FirstOrDefault(s => s.RunId == id);
                if (f == null || gameMode != f.Run.GameMode) return null;
                return forLoading ? Store.Fresh(f) : f;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Looking for a run to resume failed, so the run starts fresh: " + e);
                return null;
            }
        }

        // Run.Start picks the first stage at random; a loaded run goes to the saved stage instead.
        public static bool BeforePickStage(Run run)
        {
            if (Restoring == null || !pickFirstStage) return true;
            pickFirstStage = false;
            var scene = SceneCatalog.GetSceneDefFromSceneName(Restoring.Run.Scene);
            if (!scene)
            {
                Chat.Say("Saved stage " + Restoring.Run.Scene + " not found; starting on a random stage.");
                return true;
            }
            Game.RunNextStageScene.SetValue(run, scene);
            return false;
        }

        public static void AfterRunStart(Run run)
        {
            if (Restoring == null) return;
            Restore.RunState(run, Restoring.Run);
            pendingTeamExp = Restoring.Run.TeamExp;
            Api.Restore(Restoring.Extras);
        }

        // Runs as each player's master is created, inside Run.Start, before the stage loads and before
        // the player's stats are first sent to them.
        public static void OnPlayerCreated(Run run, PlayerCharacterMasterController pc)
        {
            if (Restoring == null || !NetworkServer.active || !pc || !pc.master || !pc.networkUser) return;
            string key = Keys.User(pc.networkUser.id);
            var p = unclaimed.FirstOrDefault(x => x.Key == key) ?? unclaimed.FirstOrDefault();
            if (p == null) return;
            unclaimed.Remove(p);
            string savedKey = p.Key;

            Restore.Body(pc, p.Body);
            Restore.Inventory(pc.master.inventory, p.Inventory);
            pc.master.money = p.Money;
            pc.master.voidCoins = p.VoidCoins;
            StatTools.AddInto(pc.master, p.Stats);
            if (p.Minions.Count > 0) minionQueue.Add(new PendingMinions { Owner = pc.master, Minions = p.Minions });
            Tracker.Remap(savedKey, pc);
            Plugin.Log.LogInfo("Restored " + pc.networkUser.userName + " as " + p.Body + " (saved as " + p.Name + ")");
        }

        public static void OnRunEnd()
        {
            Restoring = null;
            LoadedByOther = false;
            hookedRun = null;
            pendingTeamExp = null;
            minionQueue.Clear();
            unclaimed.Clear();
        }

        public static void Update()
        {
            if (!NetworkServer.active || !Run.instance || !Stage.instance) return;

            if (pendingTeamExp.HasValue && TeamManager.instance)
            {
                ulong have = TeamManager.instance.GetTeamExperience(TeamIndex.Player);
                if (pendingTeamExp.Value > have) TeamManager.instance.GiveTeamExperience(TeamIndex.Player, pendingTeamExp.Value - have);
                pendingTeamExp = null;
            }

            // Allies are summoned next to their owner a moment after the owner's body appears on the stage.
            for (int i = minionQueue.Count - 1; i >= 0; i--)
            {
                var q = minionQueue[i];
                if (!q.Owner) { minionQueue.RemoveAt(i); continue; }
                var body = q.Owner.GetBody();
                if (!body) continue;
                if (q.BodySeenAt < 0f) { q.BodySeenAt = Time.unscaledTime; continue; }
                if (Time.unscaledTime - q.BodySeenAt < 1f) continue;
                minionQueue.RemoveAt(i);
                foreach (var m in q.Minions)
                {
                    try { Restore.Minion(body, m); }
                    catch (Exception e) { Plugin.Log.LogError("Ally " + m.Master + " not restored: " + e); }
                }
            }
        }
    }

    static class Store
    {
        public static string Root;
        // Counts writes, archives and run marks, so the lobby indicator knows when the saves it read are out of date.
        public static int Changes;

        public static void Init()
        {
            Root = Path.Combine(BepInEx.Paths.BepInExRootPath, "RainCheck");
            Directory.CreateDirectory(Dir(false));
            Directory.CreateDirectory(Dir(true));
        }

        public static string Dir(bool multiplayer)
        {
            return Path.Combine(Path.Combine(Root, "Saves"), multiplayer ? "Multiplayer" : "Solo");
        }

        static string LastRunPath { get { return Path.Combine(Root, "LastRun.txt"); } }

        // Remembers the last run started and whether it ended in a defeat or an ending. It lives on disk so it
        // survives quitting the game. A failure is logged and only costs the auto resume.
        public static void MarkRun(string runId, bool ended)
        {
            Changes++;
            try { File.WriteAllLines(LastRunPath, new[] { runId, ended ? "ended" : "open" }); }
            catch (Exception e) { Plugin.Log.LogError("Could not record the run state: " + e); }
        }

        // The last run's id if it was left unfinished, otherwise null.
        public static string OpenRunId()
        {
            if (!File.Exists(LastRunPath)) return null;
            var lines = File.ReadAllLines(LastRunPath);
            return lines.Length >= 2 && lines[1].Trim() == "open" && lines[0].Trim().Length > 0 ? lines[0].Trim() : null;
        }

        public static void Write(SaveFile f)
        {
            Changes++;
            string path = Path.Combine(Dir(f.Multiplayer), f.Id + ".xml");
            // The run's single autosave replaces the last one; any other save, kept stage autosaves included, never overwrites.
            for (int n = 2; f.Id != f.RunId + SaveFile.AutosaveSuffix && File.Exists(path); n++) path = Path.Combine(Dir(f.Multiplayer), f.Id + "-" + n + ".xml");
            // Temp file first so a crash mid-write can't leave a broken save.
            string tmp = path + ".tmp";
            f.ToXml().Save(tmp);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            f.FilePath = path;
        }

        // Reads a save back from disk and checks it can restore the given stage and everyone playing.
        // Checkpoint & End ends the run only if this passes.
        public static void Verify(SaveFile f, string scene)
        {
            SaveFile d;
            try { d = SaveFile.FromXml(XDocument.Load(f.FilePath)); }
            catch (Exception e)
            {
                Plugin.Log.LogError("Save check: " + f.FilePath + " could not be read: " + e);
                throw new UserError("The save could not be read back, so the run was not ended.");
            }
            Check(d.Id == f.Id && d.RunId == Tracker.RunId, "its run id does not match");
            Check(d.Run.Scene == scene, "it is not for stage " + scene);
            Check(SceneCatalog.GetSceneDefFromSceneName(d.Run.Scene), "its stage does not exist");
            Check(d.Run.StageClearCount == Run.instance.stageClearCount, "its stage count does not match");
            Check(Mathf.Abs(d.Run.Stopwatch - f.Run.Stopwatch) < 1f, "its run timer does not match");
            Check(d.Run.Rules.Count > 0 && d.Run.Rules.Count == f.Run.Rules.Count, "its rules are incomplete");
            Check(d.Run.Rngs.Count == f.Run.Rngs.Count, "its random number generators are incomplete");
            Check(d.Players.Count == f.Players.Count, "a player is missing");
            foreach (var pc in PlayerCharacterMasterController.instances)
            {
                if (!pc || !pc.master || !pc.networkUser) continue;
                string name = pc.networkUser.userName;
                var p = d.Players.FirstOrDefault(x => x.Key == Keys.User(pc.networkUser.id));
                Check(p != null, name + " is missing");
                Check(p.Stats != null, name + " has no stats");
                Check(BodyCatalog.FindBodyIndex(p.Body) != BodyIndex.None, name + " has no survivor");
            }
        }

        static void Check(bool ok, string problem)
        {
            if (ok) return;
            Plugin.Log.LogError("Save check failed: " + problem);
            throw new UserError("The save failed its check (" + problem + "), so the run was not ended.");
        }

        // Where Archive All Saves puts them. RainCheck never reads this folder, so archived saves are out of the
        // saves screen and Auto Resume, but they stay on disk and can be moved back by hand.
        public static string ArchiveDir(bool multiplayer)
        {
            return Path.Combine(Path.Combine(Root, "Archive"), multiplayer ? "Multiplayer" : "Solo");
        }

        // Moves every save of one kind into its own dated folder under the archive, so clearing twice never
        // overwrites an earlier batch. Returns how many were moved; a file that can't be moved is logged and left.
        public static int ArchiveAll(bool multiplayer)
        {
            Changes++;
            var files = Directory.GetFiles(Dir(multiplayer), "*.xml");
            if (files.Length == 0) return 0;
            string dest = Path.Combine(ArchiveDir(multiplayer), DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            for (int n = 2; Directory.Exists(dest); n++) dest = Path.Combine(ArchiveDir(multiplayer), DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + n);
            Directory.CreateDirectory(dest);
            int moved = 0;
            foreach (var file in files)
            {
                try { File.Move(file, Path.Combine(dest, Path.GetFileName(file))); moved++; }
                catch (Exception e) { Plugin.Log.LogError("Could not archive " + Path.GetFileName(file) + ": " + e); }
            }
            Plugin.Log.LogInfo("Archived " + moved + " of " + files.Length + " " + (multiplayer ? "multiplayer" : "solo") + " saves to " + dest);
            return moved;
        }

        class Read
        {
            public DateTime Written;
            public long Size;
            public SaveFile Save;       // null when the file could not be read, so it is reported once and not on every click
        }

        static readonly Dictionary<string, Read> read = new Dictionary<string, Read>();

        // Newest first, for showing. Every change on the saves screen asks again, and a late save takes long enough to read that
        // reading them all each time froze the game, so each file is read once and again only when it changes.
        // To load one, take it through Fresh: a loaded run changes its players in place.
        public static List<SaveFile> List(bool multiplayer)
        {
            var list = new List<SaveFile>();
            var files = new DirectoryInfo(Dir(multiplayer)).GetFiles("*.xml");
            foreach (var file in files)
            {
                Read known;
                if (!read.TryGetValue(file.FullName, out known) || known.Written != file.LastWriteTimeUtc || known.Size != file.Length)
                {
                    known = new Read { Written = file.LastWriteTimeUtc, Size = file.Length };
                    try
                    {
                        known.Save = FromDisk(file.FullName);
                        known.Save.Extras = null;       // other mods' data is most of a big save, and no list shows it
                    }
                    catch (Exception e) { Plugin.Log.LogWarning("Unreadable save " + file.Name + ": " + e.Message); }
                    read[file.FullName] = known;
                }
                if (known.Save != null) list.Add(known.Save);
            }
            // Archived or deleted saves are let go of.
            var here = new HashSet<string>(files.Select(f => f.FullName));
            string dir = new DirectoryInfo(Dir(multiplayer)).FullName;
            foreach (var gone in read.Keys.Where(p => Path.GetDirectoryName(p) == dir && !here.Contains(p)).ToList()) read.Remove(gone);
            return list.OrderByDescending(f => f.SavedAt).ToList();
        }

        // A copy of its own for a run to load.
        public static SaveFile Fresh(SaveFile f) { return FromDisk(f.FilePath); }

        static SaveFile FromDisk(string path)
        {
            var f = SaveFile.FromXml(XDocument.Load(path));
            f.FilePath = path;
            return f;
        }
    }

    class UserError : Exception
    {
        public UserError(string message) : base(message) { }
    }

    static class Chat
    {
        const string Prefix = "<color=#8fc6ff>[RainCheck]</color> ";

        // Reaches players without the mod too: an unknown language token displays as its own text.
        public static void SayToAll(string text)
        {
            RoR2.Chat.SendBroadcastChat(new RoR2.Chat.SimpleChatMessage { baseToken = Prefix + text });
            UnityEngine.Debug.Log("RainCheck: " + text);
        }

        public static void Say(string text)
        {
            RoR2.Chat.AddMessage(Prefix + text);
            // Also to the console, where the rc_ commands are typed.
            UnityEngine.Debug.Log("RainCheck: " + text);
        }
    }
}
