// Names what did each hit, in the game's own words, and adds up every player's damage by it: a skill, an item, an equipment, a
// minion or a damage over time.
// The game doesn't say which item made a hit, but each leaves its own marks: the object that hit, the procs it is part of, its proc
// coefficient and its damage type. Those were read from the game's code (GlobalEventManager, HealthComponent and the orbs). A guess
// only counts when the player holds that item, so a wrong match is hard to get. What fits nothing is counted as Other.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using HarmonyLib;
using RoR2;
using RoR2.Skills;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace PartyDamage
{
    // How a source looks on the panel. An icon is a Sprite, or a Texture for a body's portrait.
    class SourceLook
    {
        public string Name;
        public Sprite Icon;
        public Texture Portrait;
        public Color Tint = Color.white;
    }

    class SourceShare
    {
        public SourceLook Look;
        public float Share;      // of everything this player dealt, 0 to 1
    }

    static partial class Tracker
    {
        // Totals are kept under short ids, which a save can hold: a letter for the kind, then the game's own code name.
        const string ItemId = "I:", EquipmentId = "E:", SkillId = "S:", MinionId = "M:", DotId = "D:", OtherId = "O:";

        // Items whose damage comes from an object of its own, by that object's name without "Projectile" and "(Clone)".
        static readonly Dictionary<string, string> itemObjects = new Dictionary<string, string>
        {
            { "StickyBomb", "StickyBomb" }, { "StunAndPierceBoomerang", "StunAndPierce" }, { "Dagger", "Dagger" },
            { "FireMeatBall", "FireballsOnHit" }, { "FireTornado", "FireRing" }, { "ElementalRingVoidBlackHole", "ElementalRingVoid" },
            { "Firework", "Firework" }, { "WispOnKill", "ExplodeOnDeath" }, { "WilloWispDelay", "ExplodeOnDeath" }, { "ExplodeOnDeathVoidExplosion", "ExplodeOnDeathVoid" },
            { "BleedOnHitAndExplodeDelay", "BleedOnHitAndExplode" }, { "BleedOnHitAndExplode_Explosion", "BleedOnHitAndExplode" },
            { "SiphonNearbyBodyAttachment", "SiphonOnLowHealth" }, { "IcicleAura", "Icicle" }, { "Shuriken", "PrimarySkillShuriken" },
            { "LunarSun", "LunarSun" }, { "LaserTurbineBomb", "LaserTurbine" }, { "LaserTurbineController", "LaserTurbine" },
            { "VagrantNovaItemBodyAttachment", "NovaOnLowHealth" }, { "GoldenGooseAura", "GoldenGoose" },
            { "HeadstompersController", "FallBoots" },
            { "RunicMeteorStrikeImpact", "MeteorAttackOnHighDamage" }, { "BossMissile", "BarrageOnBoss" }
        };

        // The same for equipment.
        static readonly Dictionary<string, string> equipmentObjects = new Dictionary<string, string>
        {
            { "BeamSphere", "BFG" }, { "FireballVehicle", "FireBallDash" }, { "MeteorStorm", "Meteor" }, { "MolotovCluster", "Molotov" },
            { "MolotovSingle", "Molotov" }, { "MolotovDotZone", "Molotov" }, { "Sawmerang", "Saw" }, { "VendingMachine", "VendingMachine" }
        };

        // Some skills leave an object whose later hits don't say which skill they are from, so its first hits say it for them.
        // Learned again each run, because another survivor's skill can leave an object of the same name.
        static readonly Dictionary<string, string> skillObjects = new Dictionary<string, string>();

        // Will-o'-the-wisp, Shatterspleen, Voidsent Flame and Luminous Shot wait before they go off, and by then their hits say nothing
        // about the object they come from. So its name is noted while it goes off.
        static string blastObject;

        public static void WatchBlasts(Harmony h)
        {
            var target = AccessTools.Method(typeof(DelayBlast), "Detonate");
            if (target == null) { Plugin.Log.LogWarning("DelayBlast.Detonate not found, so Will-o'-the-wisp and items like it count as Other."); return; }
            h.Patch(target, new HarmonyMethod(AccessTools.Method(typeof(Tracker), "BeforeBlast")), null, null, new HarmonyMethod(AccessTools.Method(typeof(Tracker), "AfterBlast")), null);
        }

        static void BeforeBlast(DelayBlast __instance)
        {
            try { blastObject = InflictorName(__instance.gameObject); }
            catch (Exception) { blastObject = null; }
        }

        static void AfterBlast() { blastObject = null; }

        static readonly string[] dotNames = { "Bleed", "Burn", "Helfire", "Burn", "Poison", "Blight", "Hemorrhage", "Burn", "Collapse", "Lunar Ruin", "Frost", "Electrocution" };

        static readonly Dictionary<string, ItemIndex> itemIndexes = new Dictionary<string, ItemIndex>();
        static readonly Dictionary<SkillDef, string> skillIds = new Dictionary<SkillDef, string>();
        static readonly Dictionary<BodyIndex, string> minionIds = new Dictionary<BodyIndex, string>();
        static readonly Dictionary<string, string> itemIds = new Dictionary<string, string>();
        static readonly Dictionary<EquipmentIndex, string> equipmentIds = new Dictionary<EquipmentIndex, string>();
        static readonly Dictionary<string, SourceLook> looks = new Dictionary<string, SourceLook>();

        static readonly Dictionary<CharacterMaster, Dictionary<string, double>> sources = new Dictionary<CharacterMaster, Dictionary<string, double>>();
        // From a save, by the name each player's samples are kept under, until their character is here to take them.
        static readonly Dictionary<string, Dictionary<string, double>> savedSources = new Dictionary<string, Dictionary<string, double>>();

        // What the unnamed hits looked like, for the report. Describing a hit is slow, so only the first few are.
        const int DescribeUnnamed = 2000;
        static readonly Dictionary<string, double> unnamed = new Dictionary<string, double>();
        static int unnamedSeen;

        static void ResetSources()
        {
            sources.Clear();
            skillObjects.Clear();
            looks.Clear();   // the language may have changed
            savedSources.Clear();
            unnamed.Clear();
            unnamedSeen = 0;
        }

        static Dictionary<string, double> SourcesOf(CharacterMaster master)
        {
            Dictionary<string, double> mine;
            if (!sources.TryGetValue(master, out mine)) sources[master] = mine = new Dictionary<string, double>();
            return mine;
        }

        // Adds what a save held to what each player has done since. Not done for every hit, because looking a name up is slow.
        static void ClaimSources()
        {
            if (savedSources.Count == 0) return;
            foreach (var row in Rows())
            {
                Dictionary<string, double> saved;
                if (row.Key == null || !savedSources.TryGetValue(row.Key, out saved)) continue;
                savedSources.Remove(row.Key);
                var mine = SourcesOf(row.Master);
                foreach (var kv in saved) AddTo(mine, kv.Key, kv.Value);
            }
        }

        static void AddTo(Dictionary<string, double> totals, string id, double amount)
        {
            double had;
            totals.TryGetValue(id, out had);
            totals[id] = had + amount;
        }

        static void AddSource(CharacterMaster owner, bool minion, DamageReport r, Hit hit)
        {
            string id = hit.Source = Source(owner, minion, r, hit.Inflictor);
            AddTo(SourcesOf(owner), id, hit.Amount);
            if (id == OtherId && unnamedSeen++ < DescribeUnnamed) AddTo(unnamed, hit.Cause, hit.Amount);
        }

        static string Item(string item)
        {
            string id;
            if (!itemIds.TryGetValue(item, out id)) itemIds[item] = id = ItemId + item;
            return id;
        }

        static bool Has(Inventory inventory, string item)
        {
            ItemIndex index;
            if (!itemIndexes.TryGetValue(item, out index)) itemIndexes[item] = index = ItemCatalog.FindItemIndex(item);
            return index != ItemIndex.None && inventory && inventory.GetItemCountEffective(index) > 0;
        }

        static bool Is(float a, float b) { return Math.Abs(a - b) < 0.005f; }

        static string Source(CharacterMaster owner, bool minion, DamageReport r, string inflictor)
        {
            if (minion) return Minion(r.attackerBodyIndex);
            var d = r.damageInfo;
            var procs = d.procChainMask;
            var bag = owner.inventory;

            if (procs.HasProc(ProcType.SharedSuffering)) return Item("SharedSuffering");
            if (d.damageType.attackIdentityIndex == AttackIdentityIndex.MidasTouch) return Item("GoldenGoose");
            if (r.dotType != DotController.DotIndex.None) return DotId + (int)r.dotType;

            string item;
            if (inflictor != null)
            {
                // The Disposable Missile Launcher fires the same missiles.
                if (inflictor == "Missile") return Has(bag, "Missile") ? Item("Missile") : EquipmentId + "CommandMissile";
                if (itemObjects.TryGetValue(inflictor, out item)) return Item(item);
                if (equipmentObjects.TryGetValue(inflictor, out item))
                {
                    // Drifter's Cleanup throws the same molotovs.
                    if (item == "Molotov" && Equipment(bag) != EquipmentId + item) return Skill(r.attackerBody, bag, DamageSource.Secondary) ?? OtherId;
                    return EquipmentId + item;
                }
            }

            var source = d.damageType.damageSource;
            float power = d.procCoefficient;
            bool blast = (d.damageType.damageType & DamageType.AOE) != 0;
            bool electric = (d.damageType.damageTypeExtended & DamageTypeExtended.Electrical) != 0;
            // Everything below has no object of its own.
            bool bare = !d.inflictor || d.inflictor == r.attacker;
            if (bare)
            {
                if (blastObject != null && blast && !Is(power, 0f))
                {
                    if (itemObjects.TryGetValue(blastObject, out item)) return Item(item);
                    if (blastObject == "GenericDelayBlast" && electric && Has(bag, "IncreasePrimaryDamage")) return Item("IncreasePrimaryDamage");
                }
                // Brilliant Behemoth copies the type of the hit that set it off, skill and all, so it goes before the skills. Gasoline
                // leaves the same kind of blast, but on its own.
                if (blast && Is(power, 0f))
                {
                    bool copied = source != DamageSource.NoneSpecified || procs.mask != 0;
                    if (!copied && Has(bag, "IgniteOnKill")) return Item("IgniteOnKill");
                    if (Has(bag, "Behemoth")) return Item("Behemoth");
                }
                if (Is(power, 0.2f) && !blast)
                {
                    // Plasma Shrimp's missiles aren't electric. Both can be in one chain.
                    if (!electric && procs.HasProc(ProcType.Missile) && Has(bag, "MissileVoid")) return Item("MissileVoid");
                    if (procs.HasProc(ProcType.ChainLightning))
                    {
                        if (Has(bag, "ChainLightningVoid")) return Item("ChainLightningVoid");
                        if (Has(bag, "ChainLightning")) return Item("ChainLightning");
                    }
                }
                if (Is(power, 0.33f) && procs.HasProc(ProcType.BounceNearby) && Has(bag, "BounceNearby")) return Item("BounceNearby");
                if (blast && procs.HasProc(ProcType.LightningStrikeOnHit) && Has(bag, "LightningStrikeOnHit")) return Item("LightningStrikeOnHit");
                if (!blast && procs.HasProc(ProcType.Thorns) && Has(bag, "Thorns")) return Item("Thorns");
                if (!blast && procs.HasProc(ProcType.HealNova)) return Item("NovaOnHeal");
                if (!blast && Is(power, 1f) && source == DamageSource.NoneSpecified && procs.HasProc(ProcType.Rings) && Has(bag, "IceRing")) return Item("IceRing");
            }

            if ((source & DamageSource.Equipment) != 0) return Equipment(bag);
            string skill = Skill(r.attackerBody, bag, source);
            if (skill != null)
            {
                if (!bare && inflictor != null && !skillObjects.ContainsKey(inflictor)) skillObjects[inflictor] = skill;
                return skill;
            }
            if (!bare && inflictor != null && skillObjects.TryGetValue(inflictor, out skill)) return skill;

            if (bare)
            {
                if (blast && Is(power, 1f))
                {
                    if (electric && (d.damageType.damageType & DamageType.Shock5s) != 0 && Has(bag, "ShieldBooster")) return Item("ShieldBooster");
                    if (electric && (d.damageType.damageType & DamageType.Stun1s) != 0 && Equipment(bag) == EquipmentId + "Lightning") return Equipment(bag);
                    if (electric && Has(bag, "JumpDamageStrike")) return Item("JumpDamageStrike");
                    if (procs.HasProc(ProcType.WyrmOnHit) && Has(bag, "WyrmOnHit")) return Item("WyrmOnHit");
                }
                if (!blast && electric && Is(power, 0.1f) && Equipment(bag) == EquipmentId + "BFG") return Equipment(bag);
                if (!blast && Is(power, 0.3f) && d.damageColorIndex != DamageColorIndex.Default && Has(bag, "ShockNearby")) return Item("ShockNearby");
                if (!blast && electric && Is(power, 1f) && Has(bag, "SprintWisp")) return Item("SprintWisp");
                // An Operator's nano-bugs hit for whoever is damaging the enemy they are on.
                if (!blast && Is(power, 0.5f) && r.victimBody && r.victimBody.HasBuff(DLC3Content.Buffs.NanoBug)) return SkillId + "DroneBall";
            }
            return OtherId;
        }

        static string Minion(BodyIndex body)
        {
            string id;
            if (!minionIds.TryGetValue(body, out id)) minionIds[body] = id = MinionId + BodyCatalog.GetBodyName(body);
            return id;
        }

        static string Equipment(Inventory bag)
        {
            if (!bag) return OtherId;
            string id;
            var index = bag.currentEquipmentIndex;
            if (equipmentIds.TryGetValue(index, out id)) return id;
            var def = EquipmentCatalog.GetEquipmentDef(index);
            equipmentIds[index] = id = def ? EquipmentId + def.name : OtherId;
            return id;
        }

        // The skill the player picked for that slot, not one standing in for it for a moment, like a scope or a supply beacon.
        // The four Heresy items do replace a skill.
        static string Skill(CharacterBody body, Inventory bag, DamageSource source)
        {
            var slot = (source & DamageSource.Primary) != 0 ? SkillSlot.Primary : (source & DamageSource.Secondary) != 0 ? SkillSlot.Secondary :
                       (source & DamageSource.Utility) != 0 ? SkillSlot.Utility : (source & DamageSource.Special) != 0 ? SkillSlot.Special : SkillSlot.None;
            if (slot == SkillSlot.None || !body || !body.skillLocator) return null;
            var skill = body.skillLocator.GetSkill(slot);
            if (!skill) return null;
            string heresy = slot == SkillSlot.Primary ? "LunarPrimaryReplacement" : slot == SkillSlot.Secondary ? "LunarSecondaryReplacement" :
                            slot == SkillSlot.Utility ? "LunarUtilityReplacement" : "LunarSpecialReplacement";
            var def = Has(bag, heresy) || !skill.baseSkill ? skill.skillDef : skill.baseSkill;
            if (!def) return null;
            string id;
            if (!skillIds.TryGetValue(def, out id)) skillIds[def] = id = SkillId + SkillCatalog.GetSkillName(def.skillIndex);
            return id;
        }

        static SourceLook Look(string id)
        {
            SourceLook look;
            if (!looks.TryGetValue(id, out look)) looks[id] = look = FindLook(id);
            return look;
        }

        static SourceLook FindLook(string id)
        {
            string kind = id.Substring(0, 2), name = id.Substring(2);
            int index;
            if (kind == ItemId)
            {
                var item = ItemCatalog.GetItemDef(ItemCatalog.FindItemIndex(name));
                if (item) return Pictured(item.nameToken, item.GetIcon(), item.GetIconReference());
            }
            else if (kind == EquipmentId)
            {
                var equipment = EquipmentCatalog.GetEquipmentDef(EquipmentCatalog.FindEquipmentIndex(name));
                if (equipment) return Pictured(equipment.nameToken, equipment.GetIcon(), equipment.GetIconReference());
            }
            else if (kind == SkillId)
            {
                var skill = SkillCatalog.GetSkillDef(SkillCatalog.FindSkillIndex(name));
                if (skill) return new SourceLook { Name = Language.GetString(skill.skillNameToken), Icon = skill.icon };
            }
            else if (kind == MinionId)
            {
                var body = BodyCatalog.GetBodyPrefabBodyComponent(BodyCatalog.FindBodyIndex(name));
                if (body) return new SourceLook { Name = Language.GetString(body.baseNameToken), Portrait = body.portraitIcon };
            }
            // Not a number only in a damaged save, which then shows what it holds.
            else if (kind == DotId && int.TryParse(name, out index))
            {
                // Helfire Tincture's fire has no icon of its own.
                if (index == (int)DotController.DotIndex.Helfire) return FindLook(EquipmentId + "BurnNearby");
                var look = new SourceLook { Name = index >= 0 && index < dotNames.Length ? dotNames[index] : Spaced(((DotController.DotIndex)index).ToString()) };
                var dot = DotController.GetDotDef((DotController.DotIndex)index);
                var buff = dot != null ? dot.associatedBuff : null;
                if (buff) { look.Icon = buff.iconSprite; look.Tint = buff.buffColor; }
                return look;
            }
            return new SourceLook { Name = id == OtherId ? "Other" : Spaced(name) };
        }

        // The game loads its own icons only when it shows them, so the picture can turn up a moment after the name.
        static SourceLook Pictured(string nameToken, Sprite icon, AssetReferenceT<Sprite> address)
        {
            var look = new SourceLook { Name = Language.GetString(nameToken), Icon = icon };
            if (!icon && address != null && address.RuntimeKeyIsValid())
                Addressables.LoadAssetAsync<Sprite>(address.RuntimeKey).Completed += h => { if (h.Result) look.Icon = h.Result; };
            return look;
        }

        // The sources with the most damage, biggest first. Several kinds of burn share one name, so they are added up here.
        // Other still counts in the shares, but it isn't a source anyone can look for, so it is left out of the list.
        public static List<SourceShare> TopSources(CharacterMaster master, int count)
        {
            ClaimSources();
            var mine = SourcesOf(master);
            double all = mine.Values.Sum();
            if (all <= 0) return new List<SourceShare>();
            return mine.Where(kv => kv.Key != OtherId).GroupBy(kv => Look(kv.Key).Name)
                .Select(g => new SourceShare { Look = Look(g.First().Key), Share = (float)(g.Sum(kv => kv.Value) / all) })
                .OrderByDescending(s => s.Share).Take(count).ToList();
        }

        // Every source of every player, for the text file.
        public static string SourceReport()
        {
            ClaimSources();
            var sb = new StringBuilder();
            foreach (var row in Rows())
            {
                var mine = SourcesOf(row.Master);
                double all = mine.Values.Sum();
                if (all <= 0) continue;
                sb.Append("\n\n").Append(row.Name).Append("'s sources");
                foreach (var g in mine.GroupBy(kv => Look(kv.Key).Name).OrderByDescending(g => g.Sum(kv => kv.Value)))
                {
                    double amount = g.Sum(kv => kv.Value);
                    sb.Append("\n   ").Append((100 * amount / all).ToString("0.0")).Append("%  ").Append(g.Key).Append("  ").Append(Format((ulong)amount));
                }
            }
            if (unnamed.Count > 0)
            {
                sb.Append("\n\nCounted as Other");
                foreach (var kv in unnamed.OrderByDescending(kv => kv.Value).Take(15))
                    sb.Append("\n   ").Append(Format((ulong)kv.Value)).Append("  ").Append(kv.Key.Length > 0 ? kv.Key : "no marks at all");
            }
            return sb.ToString();
        }

        static IEnumerable<XElement> SaveSources()
        {
            ClaimSources();
            foreach (var kv in sources)
                if (kv.Key && kv.Value.Count > 0) yield return SavedSources(SampleKey(kv.Key, PlayerName(kv.Key)) ?? PlayerName(kv.Key), kv.Value);
            // Players in the loaded save who haven't come back.
            foreach (var kv in savedSources) yield return SavedSources(kv.Key, kv.Value);
        }

        static XElement SavedSources(string player, Dictionary<string, double> totals)
        {
            return new XElement("sources", new XAttribute("player", player),
                totals.Select(s => new XElement("d", new XAttribute("id", s.Key), new XAttribute("amount", s.Value))));
        }

        static void LoadSources(XElement e)
        {
            ResetSources();
            foreach (var s in e.Elements("sources"))
            {
                var totals = new Dictionary<string, double>();
                foreach (var d in s.Elements("d"))
                {
                    string id = (string)d.Attribute("id");
                    if (id != null && id.Length >= 2) AddTo(totals, id, (double)d.Attribute("amount"));
                }
                savedSources[(string)s.Attribute("player") ?? ""] = totals;
            }
        }
    }
}
