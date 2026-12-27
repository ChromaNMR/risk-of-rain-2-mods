// What the end screen's Damage tab shows, copied out of the tracker when the screen opens, so it can't change or go away while it is up.
// The totals come from the game's own report of the run, so they match its Stats tab.
using System;
using System.Collections.Generic;
using System.Linq;
using RoR2;
using RoR2.Stats;
using UnityEngine;

namespace PartyDamage
{
    class EndSource
    {
        public SourceLook Look;
        public double Amount;
        public bool Known;      // false for the damage no source was recorded for
    }

    class EndBefore
    {
        public SourceLook Look;
        public int Count;
        public double Amount;
    }

    class EndPlayer
    {
        public RunReport.PlayerInfo Info;
        public string Name, Class;
        public Color Colour;
        public Texture Portrait;
        public bool Shared;             // another player has the same portrait
        public double Total;
        public double[] Values;         // the total at each sample, NaN before this player joined
        public List<EndSource> Sources = new List<EndSource>();     // most first, then Other and Not Recorded
        public string Split;            // how much was skills, items and so on
        public double Best;
        public SourceLook BestLook;     // null when it isn't known what dealt it
        public string BestWords;
        public List<EndBefore> Before = new List<EndBefore>();
    }

    class EndStage
    {
        public int Number;
        public float From, To;
    }

    class EndRun
    {
        public List<EndPlayer> Players = new List<EndPlayer>();     // most first
        public List<EndStage> Stages = new List<EndStage>();
        public float[] Time, Timer;     // of each sample, on the graph's clock and the run timer
        public double Total;

        public float Start { get { return Time.Length > 0 ? Time[0] : 0f; } }
        public float End { get { return Time.Length > 0 ? Time[Time.Length - 1] : 0f; } }

        // The first sample at or after `t`.
        public static int After(float[] times, float t)
        {
            int low = 0, high = times.Length;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (times[middle] < t) low = middle + 1; else high = middle;
            }
            return low;
        }

        public double At(EndPlayer player, float t)
        {
            int i = After(Time, t);
            if (i >= Time.Length) return player.Total;
            if (i == 0) return player.Values[0];
            double a = player.Values[i - 1], b = player.Values[i];
            return Time[i] > Time[i - 1] ? a + (b - a) * (t - Time[i - 1]) / (Time[i] - Time[i - 1]) : b;
        }

        // Turns a time on one of the two clocks into the other.
        public float Convert(float t, bool fromTimer)
        {
            float[] from = fromTimer ? Timer : Time, to = fromTimer ? Time : Timer;
            int i = After(from, t);
            if (i >= from.Length) return to[to.Length - 1];
            if (i == 0) return to[0];
            return from[i] > from[i - 1] ? Mathf.Lerp(to[i - 1], to[i], (t - from[i - 1]) / (from[i] - from[i - 1])) : to[i];
        }

        public EndStage StageAt(float t) { return Stages.LastOrDefault(s => s.From <= t) ?? Stages.FirstOrDefault(); }
    }

    static partial class Tracker
    {
        // Under this share of a player's total, what no source was recorded for is only rounding.
        const double LeastUnrecorded = 0.01;

        static readonly string[,] sourceKinds =
        {
            { SkillId, "Skills" }, { ItemId, "Items" }, { EquipmentId, "Equipment" }, { MinionId, "Minions" }, { DotId, "Over Time" }
        };

        // Null when the report is of another run, such as one from the run history.
        public static EndRun EndOfRun(RunReport report)
        {
            if (report == null || !Run.instance || report.runGuid != Run.instance.GetUniqueId()) return null;
            // RainCheck's Checkpoint & End opens this screen without the game's own game over.
            if (!closed) OnGameOver();
            ClaimPending();
            ClaimSources();

            var live = Rows();
            var run = new EndRun { Time = samples.Select(s => s.Time).ToArray(), Timer = samples.Select(s => s.Timer).ToArray() };
            for (int i = 0; i < report.playerInfoCount; i++)
            {
                var info = report.GetPlayerInfo(i);
                var row = live.FirstOrDefault(r => r.Master == info.master);
                if (row == null || info.statSheet == null) continue;
                run.Players.Add(EndPlayer(info, row));
            }
            if (run.Players.Count == 0) return null;
            foreach (var p in run.Players) p.Shared = run.Players.Count(o => o.Portrait == p.Portrait) > 1;
            run.Players = run.Players.OrderByDescending(p => p.Total).ToList();
            run.Total = run.Players.Sum(p => p.Total);

            for (int i = 0; i < samples.Count; i++)
            {
                if (i > 0 && samples[i].Stage == samples[i - 1].Stage) continue;
                if (run.Stages.Count > 0) run.Stages[run.Stages.Count - 1].To = samples[i].Time;
                run.Stages.Add(new EndStage { Number = samples[i].Stage, From = samples[i].Time, To = run.End });
            }
            return run;
        }

        static EndPlayer EndPlayer(RunReport.PlayerInfo info, Row row)
        {
            var body = row.Master.bodyPrefab ? row.Master.bodyPrefab.GetComponent<CharacterBody>() : null;
            var p = new EndPlayer
            {
                Info = info,
                Name = row.Name,
                Class = body ? Language.GetString(body.baseNameToken) : "",
                Colour = Colour(row.Key),
                Portrait = Portrait(row.Master),
                Total = (double)info.statSheet.GetStatValueULong(StatDef.totalDamageDealt) + info.statSheet.GetStatValueULong(StatDef.totalMinionDamageDealt),
                Values = new double[samples.Count]
            };

            double last = double.NaN;
            for (int i = 0; i < samples.Count; i++)
            {
                ulong v;
                if (row.Key != null && samples[i].Totals.TryGetValue(row.Key, out v)) last = Math.Min(v, p.Total);
                p.Values[i] = last;
            }
            if (samples.Count > 0) p.Values[samples.Count - 1] = p.Total;

            // Several kinds of burn share one name, so they are added up by name.
            var mine = SourcesOf(row.Master);
            double known = mine.Values.Sum(), all = Math.Max(known, p.Total), other;
            p.Sources = mine.Where(kv => kv.Key != OtherId && kv.Value > 0).GroupBy(kv => Look(kv.Key).Name)
                .Select(g => new EndSource { Look = Look(g.First().Key), Amount = g.Sum(kv => kv.Value), Known = true })
                .OrderByDescending(s => s.Amount).ToList();
            if (mine.TryGetValue(OtherId, out other) && other > 0) p.Sources.Add(new EndSource { Look = Look(OtherId), Amount = other, Known = true });
            if (all - known > all * LeastUnrecorded) p.Sources.Add(new EndSource { Look = new SourceLook { Name = "Not Recorded" }, Amount = all - known });

            var kinds = new List<KeyValuePair<string, double>>();
            for (int k = 0; k < sourceKinds.GetLength(0); k++)
                kinds.Add(new KeyValuePair<string, double>(sourceKinds[k, 1], mine.Where(kv => kv.Key.StartsWith(sourceKinds[k, 0], StringComparison.Ordinal)).Sum(kv => kv.Value)));
            p.Split = string.Join("   ", kinds.Where(k => all > 0 && k.Value / all >= 0.005).OrderByDescending(k => k.Value).Take(4)
                .Select(k => (100 * k.Value / all).ToString("0") + "% " + k.Key).ToArray());

            ulong stat = info.statSheet.GetStatValueULong(StatDef.highestDamageDealt);
            var best = row.Rec != null ? row.Rec.Best : null;
            if (best == null || best.Amount < stat && !Near(best.Amount, stat))
            {
                p.Best = stat;
                p.BestWords = stat > 0 ? "Not Recorded" : "";
                return p;
            }
            p.Best = best.Amount;
            p.BestWords = NameOf(best, out p.BestLook) + (string.IsNullOrEmpty(best.Victim) ? "" : ", on " + best.Victim);
            p.Before = best.Before.Where(h => h.Source != null && h.Source != OtherId).GroupBy(h => Look(h.Source).Name)
                .Select(g => new EndBefore { Look = Look(g.First().Source), Count = g.Count(), Amount = g.Sum(h => (double)h.Amount) })
                .OrderByDescending(b => b.Amount).ToList();
            return p;
        }

        // A save from before 1.3.0 only has the cause in words, and then there is no picture.
        static string NameOf(Peak best, out SourceLook look)
        {
            look = best.Source != null && best.Source != OtherId ? Look(best.Source) : null;
            return look != null ? look.Name : string.IsNullOrEmpty(best.Brief) ? "Other" : char.ToUpper(best.Brief[0]) + best.Brief.Substring(1);
        }

        // What dealt a player's biggest hit, or nothing when it was before a load and isn't known.
        public static string BestWords(Row row, out SourceLook look)
        {
            look = null;
            var best = row.Rec != null ? row.Rec.Best : null;
            return best == null || best.Amount + 0.5f < row.Best && !Near(best.Amount, row.Best) ? "" : NameOf(best, out look);
        }
    }
}
