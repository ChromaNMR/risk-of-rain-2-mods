// Save file model and its XML form. Items, equipment, bodies and masters are stored by catalog name,
// not index, so a save survives other mods adding or removing content (unknown names are skipped on load).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using RoR2.Stats;

namespace RainCheck
{
    class SaveFile
    {
        public const int FormatVersion = 1;

        public string FilePath;         // where it was written or read from; not stored in the file
        public string Id;               // "<run id>_<saved at>", unique per save
        public string RunId;            // shared by every save of one run
        public bool Multiplayer;
        public DateTime SavedAt;
        public RunState Run = new RunState();
        public List<PlayerState> Players = new List<PlayerState>();
        public XElement Extras;         // other mods' data, see Api; null when there is none

        // A run's autosave has a fixed id, so each stage's autosave replaces the last one. With Keep Every Stage
        // the id also carries the save time, so each stage's autosave is kept.
        public const string AutosaveSuffix = "_autosave";
        public bool IsAutosave { get { return Id != null && Id.EndsWith(AutosaveSuffix); } }

        public XDocument ToXml()
        {
            var root = new XElement("rainCheck",
                new XAttribute("version", FormatVersion),
                new XAttribute("id", Id),
                new XAttribute("runId", RunId),
                new XAttribute("multiplayer", Multiplayer),
                new XAttribute("savedAt", SavedAt.ToString("o", CultureInfo.InvariantCulture)),
                Run.ToXml());
            foreach (var p in Players) root.Add(p.ToXml());
            if (Extras != null) root.Add(Extras);
            return new XDocument(root);
        }

        public static SaveFile FromXml(XDocument doc)
        {
            var root = doc.Root;
            var f = new SaveFile
            {
                Id = Xml.Str(root, "id"),
                RunId = Xml.Str(root, "runId"),
                Multiplayer = Xml.Bool(root, "multiplayer"),
                SavedAt = DateTime.Parse(Xml.Str(root, "savedAt"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                Run = RunState.FromXml(root.Element("run")),
                Extras = root.Element("extras"),
            };
            foreach (var p in root.Elements("player")) f.Players.Add(PlayerState.FromXml(p));
            return f;
        }
    }

    // Run-wide state as it was at the start of the saved stage. Loading replays that stage from its start.
    class RunState
    {
        public string GameMode;
        public ulong Seed;
        public string Scene;
        public int StageClearCount;
        public int LoopClearCount;
        public int StageClearCountAtLoopStart;
        public int ShopPortalCount;
        public int PrestigeMountainValue;
        public float Stopwatch;
        public ulong TeamExp;
        public string TrialArtifact = "";   // the artifact on trial when the stage is Bulwark's Ambry
        public List<string> Rules = new List<string>();
        public List<string> EventFlags = new List<string>();
        public Dictionary<string, ulong[]> Rngs = new Dictionary<string, ulong[]>();

        public RunState Clone()
        {
            var r = (RunState)MemberwiseClone();
            r.Rules = new List<string>(Rules);
            r.EventFlags = new List<string>(EventFlags);
            r.Rngs = Rngs.ToDictionary(kv => kv.Key, kv => (ulong[])kv.Value.Clone());
            return r;
        }

        public XElement ToXml()
        {
            var e = new XElement("run",
                new XAttribute("gameMode", GameMode ?? ""),
                new XAttribute("seed", Seed),
                new XAttribute("scene", Scene ?? ""),
                new XAttribute("stageClearCount", StageClearCount),
                new XAttribute("loopClearCount", LoopClearCount),
                new XAttribute("stageClearCountAtLoopStart", StageClearCountAtLoopStart),
                new XAttribute("shopPortalCount", ShopPortalCount),
                new XAttribute("prestigeMountainValue", PrestigeMountainValue),
                new XAttribute("stopwatch", Stopwatch.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("teamExp", TeamExp));
            if (!string.IsNullOrEmpty(TrialArtifact)) e.Add(new XAttribute("trialArtifact", TrialArtifact));
            e.Add(new XElement("rules", Rules.Select(r => new XElement("rule", r))));
            e.Add(new XElement("eventFlags", EventFlags.Select(f => new XElement("flag", f))));
            e.Add(new XElement("rngs", Rngs.Select(kv => new XElement("rng",
                new XAttribute("name", kv.Key), new XAttribute("s0", kv.Value[0]), new XAttribute("s1", kv.Value[1])))));
            return e;
        }

        public static RunState FromXml(XElement e)
        {
            var r = new RunState
            {
                GameMode = Xml.Str(e, "gameMode"),
                Seed = Xml.ULong(e, "seed"),
                Scene = Xml.Str(e, "scene"),
                StageClearCount = Xml.Int(e, "stageClearCount"),
                LoopClearCount = Xml.Int(e, "loopClearCount"),
                StageClearCountAtLoopStart = Xml.Int(e, "stageClearCountAtLoopStart"),
                ShopPortalCount = Xml.Int(e, "shopPortalCount"),
                PrestigeMountainValue = Xml.Int(e, "prestigeMountainValue"),
                Stopwatch = Xml.Float(e, "stopwatch"),
                TeamExp = Xml.ULong(e, "teamExp"),
                TrialArtifact = Xml.Str(e, "trialArtifact"),
            };
            r.Rules = e.Element("rules").Elements("rule").Select(x => x.Value).ToList();
            r.EventFlags = e.Element("eventFlags").Elements("flag").Select(x => x.Value).ToList();
            foreach (var x in e.Element("rngs").Elements("rng"))
                r.Rngs[Xml.Str(x, "name")] = new[] { Xml.ULong(x, "s0"), Xml.ULong(x, "s1") };
            return r;
        }
    }

    class PlayerState
    {
        public string Key;              // see Keys.User
        public string Name;
        public string Body;
        public uint Money;
        public uint VoidCoins;
        public InvState Inventory = new InvState();
        public List<MinionState> Minions = new List<MinionState>();
        public StatSheet Stats;         // as at the start of the saved stage
        public ulong Damage;            // dealt in the whole run, allies included; only filled in by Brief, which has no Stats

        public XElement ToXml()
        {
            var e = new XElement("player",
                new XAttribute("key", Key),
                new XAttribute("name", Name ?? ""),
                new XAttribute("body", Body ?? ""),
                new XAttribute("money", Money),
                new XAttribute("voidCoins", VoidCoins),
                Inventory.ToXml());
            foreach (var m in Minions) e.Add(m.ToXml());
            if (Stats != null)
            {
                var s = new XElement("stats");
                StatSheet.ToXml(s, Stats);
                e.Add(s);
            }
            return e;
        }

        public static PlayerState FromXml(XElement e)
        {
            var p = new PlayerState
            {
                Key = Xml.Str(e, "key"),
                Name = Xml.Str(e, "name"),
                Body = Xml.Str(e, "body"),
                Money = (uint)Xml.ULong(e, "money"),
                VoidCoins = (uint)Xml.ULong(e, "voidCoins"),
                Inventory = InvState.FromXml(e.Element("inventory")),
                Minions = e.Elements("minion").Select(MinionState.FromXml).ToList(),
            };
            var s = e.Element("stats");
            if (s != null) p.Stats = StatTools.FromXml(s);
            return p;
        }
    }

    // Allies that stay between stages: purchased drones and turrets, and similar.
    class MinionState
    {
        public string Master;
        public InvState Inventory = new InvState();

        public XElement ToXml()
        {
            return new XElement("minion", new XAttribute("master", Master), Inventory.ToXml());
        }

        public static MinionState FromXml(XElement e)
        {
            return new MinionState { Master = Xml.Str(e, "master"), Inventory = InvState.FromXml(e.Element("inventory")) };
        }
    }

    class ItemState
    {
        public string Name;
        public int Permanent, Channeled, Rented;
        public float Temp;
    }

    class EquipState
    {
        public string Name;
        public uint Slot, Set;
        public int Charges;
    }

    class InvState
    {
        public List<ItemState> Items = new List<ItemState>();
        public List<EquipState> Equipment = new List<EquipState>();
        public byte ActiveSlot;
        public uint Infusion;
        public float BeadHealth, BeadShield, BeadRegen, BeadDamage;
        public string KeyItem;

        public XElement ToXml()
        {
            var e = new XElement("inventory",
                new XAttribute("activeSlot", ActiveSlot),
                new XAttribute("infusion", Infusion),
                new XAttribute("beadHealth", Xml.F(BeadHealth)),
                new XAttribute("beadShield", Xml.F(BeadShield)),
                new XAttribute("beadRegen", Xml.F(BeadRegen)),
                new XAttribute("beadDamage", Xml.F(BeadDamage)),
                new XAttribute("keyItem", KeyItem ?? ""));
            foreach (var i in Items)
                e.Add(new XElement("item", new XAttribute("name", i.Name), new XAttribute("permanent", i.Permanent),
                    new XAttribute("channeled", i.Channeled), new XAttribute("rented", i.Rented), new XAttribute("temp", Xml.F(i.Temp))));
            foreach (var q in Equipment)
                e.Add(new XElement("equipment", new XAttribute("name", q.Name), new XAttribute("slot", q.Slot),
                    new XAttribute("set", q.Set), new XAttribute("charges", q.Charges)));
            return e;
        }

        public static InvState FromXml(XElement e)
        {
            var s = new InvState
            {
                ActiveSlot = (byte)Xml.Int(e, "activeSlot"),
                Infusion = (uint)Xml.ULong(e, "infusion"),
                BeadHealth = Xml.Float(e, "beadHealth"),
                BeadShield = Xml.Float(e, "beadShield"),
                BeadRegen = Xml.Float(e, "beadRegen"),
                BeadDamage = Xml.Float(e, "beadDamage"),
                KeyItem = Xml.Str(e, "keyItem"),
            };
            foreach (var x in e.Elements("item"))
                s.Items.Add(new ItemState { Name = Xml.Str(x, "name"), Permanent = Xml.Int(x, "permanent"),
                    Channeled = Xml.Int(x, "channeled"), Rented = Xml.Int(x, "rented"), Temp = Xml.Float(x, "temp") });
            foreach (var x in e.Elements("equipment"))
                s.Equipment.Add(new EquipState { Name = Xml.Str(x, "name"), Slot = (uint)Xml.Int(x, "slot"),
                    Set = (uint)Xml.Int(x, "set"), Charges = Xml.Int(x, "charges") });
            return s;
        }
    }

    static class Xml
    {
        public static string F(float v) { return v.ToString("R", CultureInfo.InvariantCulture); }
        public static string Str(XElement e, string name) { var a = e.Attribute(name); return a == null ? "" : a.Value; }
        public static bool Bool(XElement e, string name) { return Bool(Str(e, name)); }
        public static int Int(XElement e, string name) { return Int(Str(e, name)); }
        public static ulong ULong(XElement e, string name) { return ULong(Str(e, name)); }
        public static float Float(XElement e, string name) { return Float(Str(e, name)); }
        public static bool Bool(string s) { bool v; return bool.TryParse(s, out v) && v; }
        public static int Int(string s) { int v; int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); return v; }
        public static ulong ULong(string s) { ulong v; ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); return v; }
        public static float Float(string s) { float v; float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v); return v; }
    }
}
