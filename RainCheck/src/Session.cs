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
        // ends a run without going through here, so a run it ended stays resumable. A defeat during End Now's countdown is the
        // game's own, so it counts.
        public static void OnGameOver(Run run, GameEndingDef ending)
        {
            if (!NetworkServer.active || run.isGameOverServer || RunId == null) return;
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
        // New Run: the next run ignores Auto Resume, once. Never written to the config, so the setting itself
        // stays on and the run after that resumes as usual.
        public static bool FreshOnce;
        // True while the current run was loaded by another save mod.
        public static bool LoadedByOther { get; private set; }
        static Run hookedRun;       // the run whose start went through BeforeRunStart
        static bool pickFirstStage;
        static List<PlayerState> unclaimed = new List<PlayerState>();
        static ulong? pendingTeamExp;
        static bool rebirthItemsKept;
        // Who each restored character was saved as, for mods that keep data by player name.
        static readonly Dictionary<CharacterMaster, string> savedNames = new Dictionary<CharacterMaster, string>();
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
            if (mode != f.Run.GameMode) throw new UserError("This save is for " + Names.Mode(f.Run.GameMode) + "; the lobby is " + Names.Mode(mode) + ".");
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

        // A pick outlives its lobby, so it can meet one of the other kind. Loading it there would also autosave the solo run over
        // the multiplayer one, or the other way round.
        static void DropMisfit()
        {
            if (Session == null || Session.Multiplayer != RoR2Application.isInSinglePlayer) return;
            Plugin.Log.LogInfo("Dropped the picked save " + Session.Id + ", since this lobby is " + (Session.Multiplayer ? "solo." : "multiplayer."));
            Session = null;
        }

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

        // The save the next run would load: the picked one, or else Auto Resume's. Null when it starts fresh or another mod's save
        // is the one that loads.
        public static SaveFile Next()
        {
            if (OtherSaveMod.LoadingNow() != null) return null;
            var pgc = PreGameController.instance;
            if (Session != null || FreshOnce || !pgc) return Session;
            return Resumable(GameModeCatalog.GetGameModeName(pgc.gameModeIndex));
        }

        // For the line after a pick is undone: Auto Resume may still carry the last run on.
        public static string NextRunText() { return Next() != null ? "the next run continues your last run" : "the next run starts fresh"; }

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
            DropMisfit();
            // A save picked in the lobby wins; otherwise a run that was left unfinished is picked up again, unless
            // the host chose New Run.
            if (Session == null && !fresh)
            {
                Session = Resumable(GameModeCatalog.GetGameModeName(run.gameModeIndex), true);
                if (Session != null)
                    Chat.Say("Continuing your last run from stage " + (Session.Run.StageClearCount + 1) + ". To start over instead, click the RainCheck button under Ready before starting and press New Run.");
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

        // With the Artifact of Rebirth the game gives everyone an item at the end of Run.Start. In a loaded run they already have
        // theirs, so it is skipped.
        public static bool BeforeRebirthItems()
        {
            if (Restoring == null) return true;
            rebirthItemsKept = true;
            return false;
        }

        // Every player's game empties the Rebirth item waiting in its own profile as the run starts, used or not. The host still
        // knows what it was and sends it back, the same way the game stores one, so it reaches players without RainCheck too.
        static void ReturnRebirthItems()
        {
            foreach (var user in NetworkUser.readOnlyInstancesList)
            {
                if (!user || user.rebirthItem == ItemIndex.None) continue;
                user.CallRpcStoreRebirthItems(user.rebirthItem);
                Plugin.Log.LogInfo("Gave " + user.userName + " back the Rebirth item waiting for their next run");
            }
        }

        public static string SavedName(CharacterMaster master)
        {
            string name;
            return master && savedNames.TryGetValue(master, out name) ? name : null;
        }

        // Runs as each player's master is created, inside Run.Start, before the stage loads and before
        // the player's stats are first sent to them.
        public static void OnPlayerCreated(Run run, PlayerCharacterMasterController pc)
        {
            if (Restoring == null || !NetworkServer.active || !pc || !pc.master || !pc.networkUser) return;
            string key = Keys.User(pc.networkUser.id);
            // Players are created in the order they joined, so someone new can come before a returning player. A character
            // whose owner is in the lobby is left for them.
            var p = unclaimed.FirstOrDefault(x => x.Key == key)
                ?? unclaimed.FirstOrDefault(x => !NetworkUser.readOnlyInstancesList.Any(u => u && Keys.User(u.id) == x.Key));
            if (p == null) return;
            unclaimed.Remove(p);
            string savedKey = p.Key;
            savedNames[pc.master] = p.Name;     // before Remap, which puts the new player's name on it

            Restore.Body(pc, p.Body);
            Restore.Inventory(pc.master.inventory, p.Inventory);
            pc.master.money = p.Money;
            pc.master.voidCoins = p.VoidCoins;
            StatTools.AddInto(pc.master, p.Stats);
            if (p.Minions.Count > 0) minionQueue.Add(new PendingMinions { Owner = pc.master, Minions = p.Minions });
            Tracker.Remap(savedKey, pc);
            Plugin.Log.LogInfo("Restored " + pc.networkUser.userName + " as " + p.Body + " (saved as " + p.Name + ")");
        }

        // Saved allies that have not been summoned yet. A save made before they are has to take them from here.
        public static IEnumerable<MinionState> WaitingMinions(CharacterMaster owner)
        {
            return minionQueue.Where(q => q.Owner == owner).SelectMany(q => q.Minions);
        }

        public static void OnRunEnd()
        {
            Restoring = null;
            LoadedByOther = false;
            hookedRun = null;
            pendingTeamExp = null;
            rebirthItemsKept = false;
            savedNames.Clear();
            minionQueue.Clear();
            unclaimed.Clear();
        }

        public static void Update()
        {
            if (!NetworkServer.active) return;
            if (!Run.instance)
            {
                if (PreGameController.instance) DropMisfit();
                return;
            }
            if (!Stage.instance) return;

            // Not until the stage is up, when every player's game is past the start of the run.
            if (rebirthItemsKept)
            {
                rebirthItemsKept = false;
                ReturnRebirthItems();
            }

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

        // Changes the mark of a run only if it is the last one, so Auto Resume follows a run being abandoned or taken back up.
        public static void MarkIfLast(string runId, bool ended)
        {
            if (File.Exists(LastRunPath) && File.ReadAllLines(LastRunPath).Take(1).Any(id => id.Trim() == runId)) MarkRun(runId, ended);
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

        // RainCheck only looks in the archive to show it, so an archived save is out of the run list and Auto Resume but is
        // still on disk.
        static string ArchiveDir(bool multiplayer)
        {
            return Path.Combine(Path.Combine(Root, "Archive"), multiplayer ? "Multiplayer" : "Solo");
        }

        // Moves saves into one dated folder under the archive. Returns the ones that moved; a file that can't be moved is
        // logged and left where it is.
        public static List<SaveFile> Archive(IEnumerable<SaveFile> saves, bool multiplayer)
        {
            return Move(saves, Path.Combine(ArchiveDir(multiplayer), DateTime.Now.ToString("yyyyMMdd-HHmmss")), "Archived");
        }

        public static List<SaveFile> Unarchive(IEnumerable<SaveFile> saves, bool multiplayer) { return Move(saves, Dir(multiplayer), "Restored"); }

        // For good. Returns how many went; one that can't be deleted is logged and left.
        public static int Delete(IEnumerable<SaveFile> saves)
        {
            Changes++;
            int deleted = 0;
            foreach (var f in saves)
            {
                try
                {
                    File.Delete(f.FilePath);
                    deleted++;
                    lock (read) read.Remove(f.FilePath);
                    RemoveIfEmpty(f.FilePath);
                }
                catch (Exception e) { Plugin.Log.LogError("Could not delete " + f.FilePath + ": " + e); }
            }
            Plugin.Log.LogInfo("Deleted " + deleted + " saves.");
            return deleted;
        }

        // The last save out of one of the archive's dated folders takes the folder with it.
        static void RemoveIfEmpty(string savePath)
        {
            var folder = new DirectoryInfo(Path.GetDirectoryName(savePath));
            if (folder.Parent.Parent.Name == "Archive" && !folder.EnumerateFileSystemInfos().Any()) folder.Delete();
        }

        static List<SaveFile> Move(IEnumerable<SaveFile> saves, string to, string what)
        {
            Changes++;
            Directory.CreateDirectory(to);
            var moved = new List<SaveFile>();
            var all = saves.ToList();
            foreach (var f in all)
            {
                try
                {
                    string from = f.FilePath, name = Path.GetFileNameWithoutExtension(from), path = Path.Combine(to, name + ".xml");
                    // A run that went on after its saves were archived can have an autosave of the same name in both places.
                    for (int n = 2; File.Exists(path); n++) path = Path.Combine(to, name + "-" + n + ".xml");
                    File.Move(from, path);
                    f.FilePath = path;
                    moved.Add(f);
                    // What was read still holds, so the file isn't read again.
                    lock (read)
                    {
                        Read known;
                        if (read.TryGetValue(from, out known)) { read.Remove(from); read[path] = known; }
                    }
                    RemoveIfEmpty(from);
                }
                catch (Exception e) { Plugin.Log.LogError("Could not move " + f.FilePath + ": " + e); }
            }
            Plugin.Log.LogInfo(what + " " + moved.Count + " of " + all.Count + " saves, now in " + to);
            return moved;
        }

        class Read
        {
            public DateTime Written;
            public long Size;
            public SaveFile Save;       // null when the file could not be read, so it is reported once and not on every click
        }

        static readonly Dictionary<string, Read> read = new Dictionary<string, Read>();

        // True while the saves are being read ahead of the lobby needing them.
        public static bool Warming { get { return warming; } }
        static volatile bool warming;

        // Reads everything the saves screen shows on another thread as the lobby opens. Read when the screen was opened instead,
        // it froze the game for as long as the reading took.
        public static void Warm(bool multiplayer) { Warm(true, multiplayer); }

        // The same as the game starts, solo and multiplayer, so the lobby has only what is new since then to read, and its strip
        // comes up with the rest of it.
        public static void WarmAtStart() { Warm(false, false, true); }

        static void Warm(bool archive, params bool[] kinds)
        {
            if (warming) return;
            warming = true;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    int count = kinds.Sum(multiplayer => List(multiplayer).Count);
                    Endings.ReadHistory();
                    Plugin.Log.LogInfo("Read " + count + " saves ahead in " + watch.ElapsedMilliseconds + " ms.");
                }
                catch (Exception e) { Plugin.Log.LogWarning("Reading the saves ahead failed, so they are read when asked for: " + e); }
                finally { warming = false; }
                if (!archive) return;
                try { foreach (bool multiplayer in kinds) ListArchived(multiplayer); }
                catch (Exception e) { Plugin.Log.LogWarning("Reading the archive ahead failed, so it is read when asked for: " + e); }
            });
        }

        // Newest first, for showing. Each file is read once and again only when it changes. They hold what Brief reads, so to
        // load one, take it through Fresh.
        public static List<SaveFile> List(bool multiplayer) { return ReadAll(Dir(multiplayer), SearchOption.TopDirectoryOnly); }

        public static List<SaveFile> ListArchived(bool multiplayer)
        {
            string dir = ArchiveDir(multiplayer);
            return Directory.Exists(dir) ? ReadAll(dir, SearchOption.AllDirectories) : new List<SaveFile>();
        }

        static List<SaveFile> ReadAll(string dir, SearchOption depth)
        {
            var list = new List<SaveFile>();
            var files = new DirectoryInfo(dir).GetFiles("*.xml", depth);
            foreach (var file in files)
            {
                // Locked one file at a time, so asking while they are read ahead waits for one file and not for all of them.
                lock (read)
                {
                    Read known;
                    if (!read.TryGetValue(file.FullName, out known) || known.Written != file.LastWriteTimeUtc || known.Size != file.Length)
                    {
                        known = new Read { Written = file.LastWriteTimeUtc, Size = file.Length };
                        try { known.Save = Brief.Read(file.FullName); }
                        catch (Exception e) { Plugin.Log.LogWarning("Unreadable save " + file.Name + ": " + e.Message); }
                        read[file.FullName] = known;
                    }
                    if (known.Save != null) list.Add(known.Save);
                }
            }
            // Moved or deleted saves are let go of.
            var here = new HashSet<string>(files.Select(f => f.FullName));
            string under = new DirectoryInfo(dir).FullName + Path.DirectorySeparatorChar;
            lock (read)
                foreach (var gone in read.Keys.Where(p => p.StartsWith(under) && !here.Contains(p)).ToList()) read.Remove(gone);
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
