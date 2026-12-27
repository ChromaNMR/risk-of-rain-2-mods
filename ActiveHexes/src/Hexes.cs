// Works out which Hexes are acting on the run, who holds them and what they do at their current stack.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RoR2;
using UnityEngine;
using Items = RoR2.DLC4Content.Items;

namespace ActiveHexes
{
    enum Reach
    {
        Team,     // the game adds up every player's stacks into one effect, and counts dead players too
        World,    // runs on the holder's living body, but what it does lands on everyone
        Holder    // only the holder feels it
    }

    class Held
    {
        public string Name;
        public bool You;
        public Texture Portrait;
    }

    class Row
    {
        public ItemDef Def;
        public int Stacks;
        public string Who;
        public string Effect;
        public string Short;    // the same in a few words
        public List<Held> Held;
        public bool Everyone;
        public bool InBar;      // false for another player's own Hex, which is only in the full list
    }

    static class Hexes
    {
        class Kind
        {
            public ItemDef Def;
            public Reach Reach;
            public Func<int, Holder, string> Effect;
            public Func<int, string> Short;
        }

        class Holder
        {
            public CharacterMaster Master;
            public string Name;
            public bool You, Alive;
            public string Near { get { return You ? "you" : Name; } }
            public string Whose { get { return You ? "Your" : Name + "'s"; } }
        }

        static List<Kind> kinds;

        // The numbers come from the game's code at 1.5.1, not its item descriptions. For Pain and Famine the two differ:
        // the descriptions say 30% and 40%, but the game divides by 1.3 and 1.4, which takes away 23% and 29%.
        static List<Kind> Kinds()
        {
            if (kinds != null) return kinds;
            var list = new List<Kind>();
            Action<ItemDef, Reach, Func<int, string>, Func<int, Holder, string>> add = (def, reach, brief, effect) =>
            {
                if (def) list.Add(new Kind { Def = def, Reach = reach, Short = brief, Effect = effect });
            };

            Func<int, string> climb = n => Percent(0.25f * n / Mathf.Pow(Mathf.Max(1, Run.instance.participatingPlayerCount), 0.75f)) + " faster";
            add(Items.IncreasedDifficulty, Reach.Team, n => "Difficulty " + climb(n), (n, h) => "Difficulty climbs " + climb(n));
            add(Items.HexMountain, Reach.Team, n => "Teleporter fight +" + n + (n == 1 ? " Shrine" : " Shrines"), (n, h) =>
                "Teleporter fight is harder by " + n + (n == 1 ? " Shrine" : " Shrines") + " of the Mountain, with no extra rewards");
            add(Items.OutOfTPRadius, Reach.Team, n => "Damage outside the zone", (n, h) =>
                "While the Teleporter charges, anyone outside its zone takes growing damage");
            add(Items.Mimicry, Reach.World, n => "Mimic chest every " + Seconds(30f * Reduced(0f, 10f, n)), (n, h) =>
                "A Mimic chest appears near " + h.Near + " about every " + Seconds(30f * Reduced(0f, 10f, n)));
            add(Items.HexHaunting, Reach.World, n => "Haunting every " + Seconds(30f * Reduced(0f, 25f, n)), (n, h) =>
                "An interactable near " + h.Near + " gets haunted about every " + Seconds(30f * Reduced(0f, 25f, n)));
            add(Items.BarrierEnemiesOnKill, Reach.World, n => "Enemy barrier on kill, " + (15 + 15 * n) + "m", (n, h) =>
                h.Whose + " kills give barrier to enemies within " + (15 + 15 * n) + "m");
            add(Items.ShareItemsWithEnemies, Reach.World, n => "Enemies copy " + n + (n == 1 ? " item" : " items"), (n, h) =>
                "Every 18s, enemies near " + h.Near + " get copies of " + n + (n == 1 ? " item" : " items"));

            Func<int, string> health = n => "Max health -" + Percent(1f - 1f / (1f + 0.3f * n)), healing = n => "Healing -" + Percent(1f - Reduced(40f, 40f, n));
            add(Items.HexCurse, Reach.Holder, health, (n, h) => health(n));
            add(Items.LowerHealing, Reach.Holder, healing, (n, h) => healing(n));
            add(Items.SlipperyGround, Reach.Holder, n => "Slippery, -" + Percent(1f - 1f / (1.1f + 0.3f * n)), (n, h) => "Acceleration -" + Percent(1f - 1f / (1.1f + 0.3f * n)) + ", so the ground is slippery");
            add(Items.WeakAssHamstring, Reach.Holder, n => "Jumps weaken for " + 6 * n + "s", (n, h) => "Each jump cuts jump height by 25%, back over " + 6 * n + "s. Falls hurt sooner");
            add(Items.Blindness, Reach.Holder, n => "Vision " + Number(100f / Mathf.Pow(2f, n - 1)) + "m", (n, h) => "Vision limited to " + Number(100f / Mathf.Pow(2f, n - 1)) + "m");
            add(Items.RoamingItemDisable, Reach.Holder, n => Math.Min(100, 10 * n) + "% of items off", (n, h) => Math.Min(100, 10 * n) + "% of items are off, changing every 30s");
            add(Items.RandomDebuffOnInteract, Reach.Holder, n => "50% debuff on use", (n, h) =>
                "Using an interactable has a 50% chance to give " + n + " random " + (n == 1 ? "debuff" : "debuffs"));

            // A Hex added by a later update or another mod still shows, with the game's own short description.
            for (int i = 0; i < ItemCatalog.itemCount; i++)
            {
                var def = ItemCatalog.GetItemDef((ItemIndex)i);
                if (!def || def.hidden || def.tier != ItemTier.Hex || list.Any(k => k.Def == def)) continue;
                var token = def.pickupToken;
                add(def, Reach.Holder, n => Language.GetString(token), (n, h) => Language.GetString(token));
                Plugin.Log.LogInfo("Hex not known to this version, listed with the game's own text: " + def.name);
            }
            return kinds = list;
        }

        public static List<Row> Read()
        {
            var holders = new List<Holder>();
            var user = LocalUserManager.GetFirstLocalUser();
            foreach (var player in PlayerCharacterMasterController.instances)
            {
                var master = player ? player.master : null;
                if (!master || !master.inventory) continue;
                var body = master.GetBody();
                holders.Add(new Holder
                {
                    Master = master,
                    Name = Clean(player.GetDisplayName()),
                    You = user != null && user.cachedMaster == master,
                    Alive = body && body.healthComponent && body.healthComponent.alive
                });
            }
            // Your own first, so the list reads the same way whoever hosts.
            holders = holders.OrderBy(h => h.You ? 0 : 1).ToList();

            var rows = new List<Row>();
            foreach (var kind in Kinds())
            {
                if (kind.Reach == Reach.Team)
                {
                    var held = holders.Select(h => new KeyValuePair<Holder, int>(h, Count(h, kind.Def))).Where(p => p.Value > 0).ToList();
                    if (held.Count == 0) continue;
                    int total = held.Sum(p => p.Value);
                    string who = string.Join(", ", held.Select(p =>
                        (p.Key.You ? "You" : p.Key.Name) + (held.Count > 1 && p.Value > 1 ? " x" + p.Value : "")).ToArray());
                    rows.Add(Make(kind, total, who, held[0].Key, held.Select(p => p.Key)));
                    continue;
                }
                foreach (var h in holders)
                {
                    if (!h.Alive) continue;
                    if (kind.Reach == Reach.Holder && (!Plugin.ShowPersonal.Value || !h.You && !Plugin.ShowOthersOwn.Value)) continue;
                    int n = Count(h, kind.Def);
                    if (n > 0) rows.Add(Make(kind, n, h.You ? "You" : h.Name, h, new[] { h }));
                }
            }
            return rows;
        }

        static Row Make(Kind kind, int stacks, string who, Holder holder, IEnumerable<Holder> holders)
        {
            return new Row
            {
                Def = kind.Def, Stacks = stacks, Who = who,
                Everyone = kind.Reach != Reach.Holder,
                InBar = kind.Reach != Reach.Holder || holder.You,
                Effect = kind.Effect(stacks, holder), Short = kind.Short(stacks),
                Held = holders.Select(h => new Held { Name = h.Name, You = h.You, Portrait = Portrait(h.Master) }).ToList()
            };
        }

        // From the prefab and not the body in the stage, so a dead player keeps theirs.
        static Texture Portrait(CharacterMaster master)
        {
            var body = master.bodyPrefab ? master.bodyPrefab.GetComponent<CharacterBody>() : null;
            return body ? body.portraitIcon : null;
        }

        // Effective stacks leave out items switched off by Hex of Loss or by the Clarity page, so a Hex disappears from
        // the list while it does nothing. Hex of Rain is the exception: the game counts it even while switched off.
        static int Count(Holder h, ItemDef def)
        {
            var inventory = h.Master.inventory;
            return def == Items.IncreasedDifficulty ? inventory.GetItemCountTotal(def) : inventory.GetItemCountEffective(def);
        }

        // What is left after the game's stacking reduction (Util.GetHyperbolicReductionCoefficient).
        static float Reduced(float first, float perStack, int stacks)
        {
            return 100f / (100f + first + perStack * (stacks - 1));
        }

        static string Percent(float fraction) { return Mathf.RoundToInt(fraction * 100f) + "%"; }
        static string Seconds(float s) { return Mathf.RoundToInt(s) + "s"; }
        static string Number(float f) { return f.ToString("0.#", CultureInfo.InvariantCulture); }

        // Names go into rich text, where a < would start a tag.
        static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name)) return "A player who left";
            name = name.Replace("<", "").Replace(">", "");
            return name.Length > 20 ? name.Substring(0, 19) + "…" : name;
        }
    }
}
