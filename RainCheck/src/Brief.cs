// Reads only the part of a save that the lists show: the run, its rules, and each player's survivor, items, allies and damage.
// A late save is most of a megabyte, and nearly all of it is stats and other mods' data. Reading everything for a list froze
// the game for a second, so this steps through the file and stops where the other mods' data starts.
// What it returns can be shown but not loaded. Store.Fresh reads the whole save for that.
using System;
using System.Globalization;
using System.Xml;

namespace RainCheck
{
    static class Brief
    {
        public static SaveFile Read(string path)
        {
            var settings = new XmlReaderSettings { IgnoreWhitespace = true, IgnoreComments = true };
            using (var x = XmlReader.Create(path, settings))
            {
                x.MoveToContent();
                var f = new SaveFile
                {
                    FilePath = path,
                    Id = x.GetAttribute("id") ?? "",
                    RunId = x.GetAttribute("runId"),
                    Multiplayer = Xml.Bool(x.GetAttribute("multiplayer")),
                    SavedAt = DateTime.Parse(x.GetAttribute("savedAt"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                };
                PlayerState player = null;
                bool minion = false, run = false;
                string element = null;
                while (x.Read())
                {
                    if (x.NodeType == XmlNodeType.EndElement)
                    {
                        if (x.Name == "minion") minion = false;
                        continue;
                    }
                    if (x.NodeType == XmlNodeType.Text)
                    {
                        if (element == "rule") f.Run.Rules.Add(x.Value);
                        // The game counts what a player's drones and turrets deal separately.
                        else if ((element == "totalDamageDealt" || element == "totalMinionDamageDealt") && player != null)
                            player.Damage += Xml.ULong(x.Value);
                        continue;
                    }
                    if (x.NodeType != XmlNodeType.Element) continue;
                    element = x.Name;
                    switch (element)
                    {
                        case "run":
                            run = true;
                            f.Run.GameMode = x.GetAttribute("gameMode") ?? "";
                            f.Run.Seed = Xml.ULong(x.GetAttribute("seed"));
                            f.Run.Scene = x.GetAttribute("scene") ?? "";
                            f.Run.StageClearCount = Xml.Int(x.GetAttribute("stageClearCount"));
                            f.Run.LoopClearCount = Xml.Int(x.GetAttribute("loopClearCount"));
                            f.Run.Stopwatch = Xml.Float(x.GetAttribute("stopwatch"));
                            break;
                        case "player":
                            player = new PlayerState { Key = x.GetAttribute("key") ?? "", Name = x.GetAttribute("name") ?? "", Body = x.GetAttribute("body") ?? "" };
                            f.Players.Add(player);
                            break;
                        case "minion":
                            player.Minions.Add(new MinionState { Master = x.GetAttribute("master") ?? "" });
                            minion = !x.IsEmptyElement;
                            break;
                        case "item":
                            if (!minion) player.Inventory.Items.Add(new ItemState { Name = x.GetAttribute("name") ?? "", Permanent = Xml.Int(x.GetAttribute("permanent")) });
                            break;
                        case "extras":
                            return Checked(f, run);
                    }
                }
                return Checked(f, run);
            }
        }

        static SaveFile Checked(SaveFile f, bool run)
        {
            if (!run) throw new FormatException("It holds no run.");
            return f;
        }
    }
}
