// Writing saved state back into the game. All of this runs on the host.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RoR2;
using RoR2.Stats;
using UnityEngine;

namespace RainCheck
{
    static class Restore
    {
        public static void RunState(Run run, RunState s)
        {
            run.NetworkstageClearCount = s.StageClearCount;
            run.Network_loopClearCount = s.LoopClearCount;
            run.NetworkstageClearCountAtLoopStart = s.StageClearCountAtLoopStart;
            run.shopPortalCount = s.ShopPortalCount;
            Game.RunPrestige.SetValue(run, s.PrestigeMountainValue);

            // Event flags record one-off progress in the run, such as which secrets are already done.
            var current = Game.RunEventFlags.GetValue(run) as IEnumerable;
            if (current != null)
                foreach (var f in current.Cast<string>().ToList()) run.ResetEventFlag(f);
            foreach (var f in s.EventFlags) run.SetEventFlag(f);

            // The random number generators decide the stage layout, chests and the next stages.
            // Putting them back exactly makes the loaded stage generate the same as when it was saved.
            foreach (var kv in s.Rngs)
            {
                System.Reflection.FieldInfo field;
                if (!Game.RunRngs.TryGetValue(kv.Key, out field)) continue;
                var rng = field.GetValue(run);
                if (rng == null) continue;
                Game.RngState0.SetValue(rng, kv.Value[0]);
                Game.RngState1.SetValue(rng, kv.Value[1]);
            }

            run.SetRunStopwatch(s.Stopwatch);
            run.RecalculateDifficultyCoefficent();
        }

        // Hands the saved trial artifact to Bulwark's Ambry the way its portal does: the trial reads it as the stage loads.
        public static void TrialArtifact(RunState s)
        {
            if (string.IsNullOrEmpty(s.Scene) || !s.Scene.StartsWith(Capture.TrialScene)) return;
            var def = string.IsNullOrEmpty(s.TrialArtifact) ? null : ArtifactCatalog.FindArtifactDef(s.TrialArtifact);
            if (!def)
            {
                Chat.Say("This save has no artifact on trial, so Bulwark's Ambry loads without one.");
                return;
            }
            ArtifactTrialMissionController.trialArtifact = def;
        }

        // Applies saved rules on top of the current ones, by name; rules a mod removed are skipped.
        public static RuleBook Rules(RuleBook baseBook, List<string> choices)
        {
            var book = new RuleBook();
            book.Copy(baseBook);
            foreach (var name in choices)
            {
                var choice = RuleCatalog.FindChoiceDef(name);
                if (choice != null) book.ApplyChoice(choice);
            }
            return book;
        }

        public static void Inventory(Inventory inv, InvState s)
        {
            if (!inv) return;
            // Start from empty: a new master already has the difficulty's helper items, which are in the save too.
            for (int i = 0; i < ItemCatalog.itemCount; i++)
            {
                var idx = (ItemIndex)i;
                int n = inv.GetItemCountPermanent(idx);
                if (n > 0) inv.RemoveItemPermanent(idx, n);
                n = inv.GetItemCountChanneled(idx);
                if (n > 0) inv.RemoveItemChanneled(idx, n);
                if (inv.GetItemCountRented(idx) > 0) inv.ResetItemRented(idx);
                if (inv.GetTempItemRawValue(idx) != 0f) inv.ResetItemTemp(idx);
            }
            foreach (var item in s.Items)
            {
                var idx = ItemCatalog.FindItemIndex(item.Name);
                if (idx == ItemIndex.None) { Plugin.Log.LogWarning("Unknown item skipped: " + item.Name); continue; }
                if (item.Permanent > 0) inv.GiveItemPermanent(idx, item.Permanent);
                if (item.Channeled > 0) inv.GiveItemChanneled(idx, item.Channeled);
                if (item.Rented > 0) inv.GiveItemRented(idx, item.Rented);
                if (item.Temp > 0f) inv.GiveItemTemp(idx, item.Temp);
            }

            // Every slot has the same number of sets. EquipmentLocation is an `in` parameter, which C# 5 passes as ref.
            int slots = inv.GetEquipmentSlotCount();
            uint sets = (uint)inv.GetEquipmentSetCount();
            for (uint slot = 0; slot < slots; slot++)
                for (uint set = 0; set < sets; set++)
                {
                    var clear = new EquipmentLocation { slot = slot, set = set };
                    inv.SetEquipmentIndex(EquipmentIndex.None, ref clear);
                }
            foreach (var q in s.Equipment)
            {
                var idx = EquipmentCatalog.FindEquipmentIndex(q.Name);
                if (idx == EquipmentIndex.None) { Plugin.Log.LogWarning("Unknown equipment skipped: " + q.Name); continue; }
                try
                {
                    var at = new EquipmentLocation { slot = q.Slot, set = q.Set };
                    inv.SetEquipmentIndex(idx, ref at);
                    int now = inv.GetEquipment(ref at).charges;
                    if (q.Charges < now) inv.DeductEquipmentCharges(ref at, now - q.Charges);
                    else if (q.Charges > now) inv.RestockEquipmentCharges(ref at, q.Charges - now);
                }
                catch (Exception e) { Plugin.Log.LogWarning("Equipment " + q.Name + " not restored: " + e.Message); }
            }
            if (s.ActiveSlot < inv.GetEquipmentSlotCount()) inv.SetActiveEquipmentSlot(s.ActiveSlot);

            if (s.Infusion > inv.infusionBonus) inv.AddInfusionBonus(s.Infusion - inv.infusionBonus);
            Game.BeadHealth.SetValue(inv, s.BeadHealth);
            Game.BeadShield.SetValue(inv, s.BeadShield);
            Game.BeadRegen.SetValue(inv, s.BeadRegen);
            Game.BeadDamage.SetValue(inv, s.BeadDamage);
            if (!string.IsNullOrEmpty(s.KeyItem))
            {
                var key = KeyItemCatalog.FindKeyItemIndex(s.KeyItem);
                if (key != KeyItemIndex.None) inv.GiveKeyItem(key);
            }
        }

        public static void Body(PlayerCharacterMasterController pc, string bodyName)
        {
            var index = BodyCatalog.FindBodyIndex(bodyName);
            var prefab = BodyCatalog.GetBodyPrefab(index);
            if (!prefab) { Plugin.Log.LogWarning("Unknown survivor " + bodyName + ", keeping the lobby pick."); return; }
            // Saves from before 0.6.2 could hold the drone a dead player was flying. Their own character is not in
            // the save, so the lobby pick stands in for it.
            if (bodyName.EndsWith("RemoteOp")) { Plugin.Log.LogWarning("Saved as drone " + bodyName + ", keeping the lobby pick."); return; }
            pc.master.bodyPrefab = prefab;
            // The lobby pick decides the body at each respawn, so it has to match too. A body the lobby can't show,
            // such as Heretic (a transformation, which the restored items bring back), keeps the player's own pick:
            // as their pick it would leave them with no model in the lobby after the run.
            if (IsLobbySurvivor(index)) pc.networkUser.NetworkbodyIndexPreference = index;
        }

        // A survivor the character select can show. Heretic has a survivor entry but no lobby model.
        public static bool IsLobbySurvivor(BodyIndex index)
        {
            var def = SurvivorCatalog.GetSurvivorDef(SurvivorCatalog.GetSurvivorIndexFromBodyIndex(index));
            return def && def.displayPrefab;
        }

        public static CharacterMaster Minion(CharacterBody owner, MinionState m)
        {
            var prefab = MasterCatalog.FindMasterPrefab(m.Master);
            if (!prefab) { Plugin.Log.LogWarning("Unknown ally skipped: " + m.Master); return null; }
            var offset = UnityEngine.Random.insideUnitSphere * 3f;
            offset.y = Mathf.Abs(offset.y) + 1f;
            var master = new MasterSummon
            {
                masterPrefab = prefab,
                position = owner.footPosition + offset,
                rotation = Quaternion.identity,
                summonerBodyObject = owner.gameObject,
                ignoreTeamMemberLimit = true,
            }.Perform();
            if (!master) return null;
            Inventory(master.inventory, m.Inventory);
            // Bought allies are kept between stages by this component; a summoned copy needs it too.
            if (!master.GetComponent<SetDontDestroyOnLoad>()) master.gameObject.AddComponent<SetDontDestroyOnLoad>();
            return master;
        }
    }

    static class StatTools
    {
        public static StatSheet Copy(StatSheet src)
        {
            var s = StatSheet.New();
            StatSheet.Copy(src, s);
            return s;
        }

        public static StatSheet FromXml(XElement e)
        {
            var args = new object[] { e, StatSheet.New() };
            return (bool)Game.SheetFromXml.Invoke(null, args) ? (StatSheet)args[1] : null;
        }

        // Must run before the player's stats are first sent to them. The game takes the first update a
        // player receives as their starting point and only adds later changes to their lifetime profile,
        // so restored numbers count toward the run but not twice toward anyone's lifetime totals.
        public static void AddInto(CharacterMaster master, StatSheet saved)
        {
            var current = Game.CurrentStats(master);
            if (current == null || saved == null) return;
            var delta = Copy(saved);
            var deltaFields = (Array)Game.SheetFields.GetValue(delta);
            var touched = new List<int>();
            for (int i = 0; i < deltaFields.Length; i++)
            {
                object f = deltaFields.GetValue(i);
                bool set = !(bool)Game.FieldIsDefault.Invoke(f, null);
                Game.FieldHasChanged.SetValue(f, set);
                deltaFields.SetValue(f, i);
                if (set) touched.Add(i);
            }
            current.ApplyDelta(delta);

            // ApplyDelta clears the changed flag, but the host only sends changed fields to the player.
            // Marking them makes the restored values part of the first update the player receives.
            var currentFields = (Array)Game.SheetFields.GetValue(current);
            foreach (int i in touched)
            {
                object f = currentFields.GetValue(i);
                Game.FieldHasChanged.SetValue(f, true);
                currentFields.SetValue(f, i);
            }
        }
    }
}
