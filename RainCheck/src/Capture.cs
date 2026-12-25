// Reading run, player, inventory and ally state out of the game.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RoR2;
using RoR2.Stats;
using UnityEngine;

namespace RainCheck
{
    static class Keys
    {
        // Identifies a player across sessions: platform id, plus the split-screen sub id.
        public static string User(NetworkUserId id)
        {
            return id.value + "|" + (id.strValue ?? "") + "|" + id.subId;
        }
    }

    // Private game members, looked up once. A missing one throws at startup with its name,
    // so a game update that renames something fails loudly instead of saving half a run.
    static class Game
    {
        public static readonly string[] RngNames =
        {
            "runRNG", "loopRngGenerator", "nextStageRng", "rerollStageRng", "stageRngGenerator",
            "stageRng", "bossRewardRng", "treasureRng", "spawnRng", "randomSurvivorOnRespawnRng",
        };

        public static FieldInfo RunEventFlags, RunPrestige, RunNextStageScene, RngState0, RngState1;
        public static Dictionary<string, FieldInfo> RunRngs = new Dictionary<string, FieldInfo>();
        public static FieldInfo BeadHealth, BeadShield, BeadRegen, BeadDamage;
        public static FieldInfo StatsCurrent, SheetFields, FieldHasChanged, TeleportOutDestroyTarget, ExitState;
        public static MethodInfo FieldIsDefault, SheetFromXml, RunSetIsGameOverServer, StatManagerForceUpdate, MasterPermanentBodyConfig;

        public static void Init()
        {
            RunEventFlags = Need(typeof(Run), "eventFlags");
            RunPrestige = Need(typeof(Run), "prestiegeArtifactMountainValue");
            RunNextStageScene = Need(typeof(Run), "nextStageScene");
            RngState0 = Need(typeof(Xoroshiro128Plus), "state0");
            RngState1 = Need(typeof(Xoroshiro128Plus), "state1");
            foreach (var n in RngNames) RunRngs[n] = Need(typeof(Run), n);
            BeadHealth = Need(typeof(Inventory), "beadAppliedHealth");
            BeadShield = Need(typeof(Inventory), "beadAppliedShield");
            BeadRegen = Need(typeof(Inventory), "beadAppliedRegen");
            BeadDamage = Need(typeof(Inventory), "beadAppliedDamage");
            StatsCurrent = Need(typeof(PlayerStatsComponent), "currentStats");
            SheetFields = Need(typeof(StatSheet), "fields");
            FieldHasChanged = Need(typeof(StatField), "hasChanged");
            TeleportOutDestroyTarget = Need(typeof(TeleportOutController), "destroyTarget");
            ExitState = Need(typeof(SceneExitController), "exitState");
            FieldIsDefault = AccessTools.Method(typeof(StatField), "IsDefault");
            SheetFromXml = AccessTools.Method(typeof(StatSheet), "FromXml");
            if (FieldIsDefault == null || SheetFromXml == null) throw new GameChangedException("StatField.IsDefault / StatSheet.FromXml");
            RunSetIsGameOverServer = AccessTools.PropertySetter(typeof(Run), "isGameOverServer");
            // StatManager is internal, so it is found through a public type in the same assembly.
            var statManager = typeof(PlayerStatsComponent).Assembly.GetType("RoR2.Stats.StatManager");
            StatManagerForceUpdate = statManager == null ? null : AccessTools.Method(statManager, "ForceUpdate");
            if (RunSetIsGameOverServer == null || StatManagerForceUpdate == null) throw new GameChangedException("Run.isGameOverServer / StatManager.ForceUpdate");
            MasterPermanentBodyConfig = AccessTools.Method(typeof(CharacterMaster), "FindFirstPermanentBodyConfig");
            if (MasterPermanentBodyConfig == null) throw new GameChangedException("CharacterMaster.FindFirstPermanentBodyConfig");
        }

        static FieldInfo Need(System.Type t, string name)
        {
            var f = AccessTools.Field(t, name);
            if (f == null) throw new GameChangedException(t.Name + "." + name);
            return f;
        }

        public static StatSheet CurrentStats(CharacterMaster master)
        {
            var psc = master ? master.GetComponent<PlayerStatsComponent>() : null;
            return psc ? (StatSheet)StatsCurrent.GetValue(psc) : null;
        }
    }

    class GameChangedException : System.Exception
    {
        public GameChangedException(string what) : base("Game changed, not found: " + what) { }
    }

    static class Capture
    {
        // Bulwark's Ambry, where an artifact trial is played.
        public const string TrialScene = "artifactworld";

        public static RunState Run(Run run, SceneDef scene)
        {
            var r = new RunState
            {
                GameMode = GameModeCatalog.GetGameModeName(run.gameModeIndex),
                Seed = run.seed,
                Scene = scene ? scene.cachedName : "",
                StageClearCount = run.stageClearCount,
                LoopClearCount = run.loopClearCount,
                StageClearCountAtLoopStart = run.NetworkstageClearCountAtLoopStart,
                ShopPortalCount = run.shopPortalCount,
                PrestigeMountainValue = (int)Game.RunPrestige.GetValue(run),
                Stopwatch = run.GetRunStopwatch(),
                TeamExp = TeamManager.instance ? TeamManager.instance.GetTeamExperience(TeamIndex.Player) : 0,
            };
            // The artifact portal hands its artifact to the trial through a static the trial reads when its stage
            // loads. A stage snapshot is taken before that, so the artifact can be read here.
            if (scene && scene.cachedName.StartsWith(TrialScene) && ArtifactTrialMissionController.trialArtifact)
                r.TrialArtifact = ArtifactTrialMissionController.trialArtifact.cachedName;
            for (int i = 0; i < RuleCatalog.ruleCount; i++)
            {
                var choice = run.ruleBook.GetRuleChoice(i);
                if (choice != null) r.Rules.Add(choice.globalName);
            }
            var flags = Game.RunEventFlags.GetValue(run) as IEnumerable;
            if (flags != null) foreach (var f in flags) r.EventFlags.Add((string)f);
            foreach (var kv in Game.RunRngs)
            {
                var rng = kv.Value.GetValue(run);
                if (rng == null) continue;
                r.Rngs[kv.Key] = new[] { (ulong)Game.RngState0.GetValue(rng), (ulong)Game.RngState1.GetValue(rng) };
            }
            return r;
        }

        public static PlayerState Player(PlayerCharacterMasterController pc)
        {
            var master = pc.master;
            var p = new PlayerState
            {
                Key = Keys.User(pc.networkUser.id),
                Name = pc.networkUser.userName,
                Body = BodyName(master),
                Money = master.money,
                VoidCoins = master.voidCoins,
                Inventory = Inventory(master.inventory),
                Minions = Minions(master),
            };
            var stats = Game.CurrentStats(master);
            if (stats != null) p.Stats = StatTools.Copy(stats);
            return p;
        }

        // A dead player flying a drone (remote operation) has the drone as bodyPrefab, one of the bodies named
        // "...BodyRemoteOp". The drone is a temporary body config on the master, which the game drops at the next
        // stage start to put the player back in their own character: the first permanent config. That is the one
        // saved. originalBodyPrefab is not enough on its own, because the drone's respawn clears it.
        static string BodyName(CharacterMaster master)
        {
            var config = Game.MasterPermanentBodyConfig.Invoke(master, null) as BodyHandlingConfig;
            if (config != null && BodyCatalog.GetBodyPrefab(config.bodyIndex)) return BodyCatalog.GetBodyName(config.bodyIndex);
            var prefab = master.bodyPrefab;
            if (prefab && prefab.name.EndsWith("RemoteOp") && master.originalBodyPrefab) prefab = master.originalBodyPrefab;
            return prefab ? BodyCatalog.GetBodyName(BodyCatalog.FindBodyIndex(prefab)) : "";
        }

        public static InvState Inventory(Inventory inv)
        {
            var s = new InvState();
            if (!inv) return s;
            for (int i = 0; i < ItemCatalog.itemCount; i++)
            {
                var idx = (ItemIndex)i;
                var item = new ItemState
                {
                    Permanent = inv.GetItemCountPermanent(idx),
                    Channeled = inv.GetItemCountChanneled(idx),
                    Rented = inv.GetItemCountRented(idx),
                    Temp = inv.GetTempItemRawValue(idx),
                };
                if (item.Permanent == 0 && item.Channeled == 0 && item.Rented == 0 && item.Temp == 0f) continue;
                var def = ItemCatalog.GetItemDef(idx);
                if (!def) continue;
                item.Name = def.name;
                s.Items.Add(item);
            }
            // Every slot has the same number of sets. EquipmentLocation is an `in` parameter, which C# 5 passes as ref.
            int slots = inv.GetEquipmentSlotCount();
            int sets = inv.GetEquipmentSetCount();
            for (uint slot = 0; slot < slots; slot++)
            {
                for (uint set = 0; set < sets; set++)
                {
                    var at = new EquipmentLocation { slot = slot, set = set };
                    var st = inv.GetEquipment(ref at);
                    if (st.equipmentIndex == EquipmentIndex.None) continue;
                    var def = EquipmentCatalog.GetEquipmentDef(st.equipmentIndex);
                    if (!def) continue;
                    s.Equipment.Add(new EquipState { Name = def.name, Slot = slot, Set = set, Charges = st.charges });
                }
            }
            s.ActiveSlot = inv.activeEquipmentSlot;
            s.Infusion = inv.infusionBonus;
            s.BeadHealth = (float)Game.BeadHealth.GetValue(inv);
            s.BeadShield = (float)Game.BeadShield.GetValue(inv);
            s.BeadRegen = (float)Game.BeadRegen.GetValue(inv);
            s.BeadDamage = (float)Game.BeadDamage.GetValue(inv);
            if (inv.keyItemIndex != KeyItemIndex.None)
            {
                var key = KeyItemCatalog.GetKeyItemDef(inv.keyItemIndex);
                if (key) s.KeyItem = key.name;
            }
            return s;
        }

        // Only allies that the game keeps from stage to stage (it marks them SetDontDestroyOnLoad):
        // bought drones and turrets. Temporary ones such as Queen's Gland guards come back on their own.
        static List<MinionState> Minions(CharacterMaster owner)
        {
            var list = new List<MinionState>();
            foreach (var m in CharacterMaster.readOnlyInstancesList)
            {
                if (!m || m == owner || !m.minionOwnership || m.minionOwnership.ownerMaster != owner) continue;
                if (!m.GetComponent<SetDontDestroyOnLoad>()) continue;
                string name = MasterCatalog.GetMasterName(m.masterIndex);
                if (string.IsNullOrEmpty(name)) continue;
                list.Add(new MinionState { Master = name, Inventory = Inventory(m.inventory) });
            }
            list.AddRange(Loader.WaitingMinions(owner));
            return list;
        }
    }
}
