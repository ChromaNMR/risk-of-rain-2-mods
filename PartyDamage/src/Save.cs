// The RainCheck link: PartyDamage's per-run data goes into each RainCheck save and comes back when that save is loaded,
// so what dealt the damage, the cause of each best hit and the graph carry across a save and load instead of starting over.
// RainCheck is found by name and called by reflection, so PartyDamage still loads, and works as before, without it.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using RoR2;
using RoR2.Stats;
using UnityEngine;

namespace PartyDamage
{
    static class RainCheckLink
    {
        static Func<CharacterMaster, string> savedName;

        // The name a loaded character was saved under, or null when RainCheck didn't load it or is older than 1.0.2.
        public static string SavedName(CharacterMaster master) { return savedName != null ? savedName(master) : null; }

        public static void Register()
        {
            try
            {
                Type api = null;
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    api = a.GetType("RainCheck.Api", false);
                    if (api != null) break;
                }
                if (api == null) { Plugin.Log.LogInfo("RainCheck is not installed, so sources, best hits and the graph do not carry across a load."); return; }
                var register = api.GetMethod("Register", BindingFlags.Public | BindingFlags.Static);
                if (register == null)
                {
                    Plugin.Log.LogWarning("This RainCheck is too old to carry PartyDamage data in its saves. Update RainCheck to 0.5.0 or later.");
                    return;
                }
                register.Invoke(null, new object[] { Plugin.Guid, new Func<XElement>(Tracker.SaveState), new Action<XElement>(Tracker.LoadState) });
                var name = api.GetMethod("SavedName", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(CharacterMaster) }, null);
                if (name != null) savedName = (Func<CharacterMaster, string>)Delegate.CreateDelegate(typeof(Func<CharacterMaster, string>), name);
                else Plugin.Log.LogInfo("Update RainCheck to 1.0.2 or later to keep a player's damage together when their name changes or someone else takes over their character.");
                // Saves from when this mod was called DamageLog hold its data under that id. Read only, never written.
                register.Invoke(null, new object[] { "chroma.damagelog", null, new Action<XElement>(Tracker.LoadState) });
            }
            catch (Exception e) { Plugin.Log.LogError("PartyDamage could not link to RainCheck, so its data is not saved with RainCheck saves: " + e); }
        }
    }

    static partial class Tracker
    {
        class PendingBest
        {
            public string Name;
            public Peak Peak;
        }

        // Best hits read from a save, waiting for the loaded characters to exist so each can be matched to one.
        static readonly List<PendingBest> pending = new List<PendingBest>();

        // Saves from before 1.1.0 hold graph samples without minion damage. Beside totals that count it, the graph would show
        // everything the minions ever dealt as one jump at the load. So what they had dealt by then is added to each old sample,
        // which keeps the old lines' shape.
        static bool oldSamples;

        static void AddOldMinions(List<Row> rows)
        {
            // Waits for every name, because this only happens once.
            if (rows.Count == 0 || rows.Any(r => r.Key == null)) return;
            oldSamples = false;
            foreach (var row in rows)
                foreach (var s in samples)
                    if (s.Totals.ContainsKey(row.Key)) s.Totals[row.Key] += row.Minions;
        }

        // The game drops a player's name when they disconnect, and for everyone while a run closes. It keeps their character, and
        // gives it back if they rejoin, so the last name seen is kept with the character.
        static readonly Dictionary<CharacterMaster, string> names = new Dictionary<CharacterMaster, string>();
        // The name each character's samples are kept under. It is settled once, so two players who share a name never swap lines.
        static readonly Dictionary<CharacterMaster, string> keys = new Dictionary<CharacterMaster, string>();

        public static string PlayerName(CharacterMaster master)
        {
            if (!master) return "?";
            var pc = master.playerCharacterMasterController;
            string name = pc && pc.networkUser ? pc.networkUser.userName : null;
            // What the game gives while Steam is still looking a name up.
            if (!string.IsNullOrEmpty(name) && name != "???" && name != "[unknown]") names[master] = name;
            return names.TryGetValue(master, out name) ? name : "Player";
        }

        static string SampleKey(CharacterMaster master, string name)
        {
            string key;
            if (keys.TryGetValue(master, out key)) return key;
            if (!names.ContainsKey(master)) return null;
            string saved = RainCheckLink.SavedName(master);
            bool renamed = saved != null && saved != name;
            key = name;
            // Under a new name, a line already kept under that name is someone else's.
            for (int n = 2; keys.ContainsValue(key) || renamed && (sampleNames.Contains(key) || savedSources.ContainsKey(key)); n++) key = name + " (" + n + ")";
            if (renamed && !keys.ContainsValue(saved)) Rename(saved, key);
            keys[master] = key;
            return key;
        }

        // The player changed their name since the save, or took over someone else's character. What was saved goes on under the name
        // they have now, which is also the name RainCheck gives the character in its next save.
        static void Rename(string from, string to)
        {
            int i = sampleNames.IndexOf(from);
            if (i >= 0)
            {
                sampleNames[i] = to;
                foreach (var s in samples)
                {
                    ulong v;
                    if (!s.Totals.TryGetValue(from, out v)) continue;
                    s.Totals.Remove(from);
                    s.Totals[to] = v;
                }
            }
            Dictionary<string, double> saved;
            if (!savedSources.TryGetValue(from, out saved)) return;
            savedSources.Remove(from);
            savedSources[to] = saved;
        }

        // Everything a save needs: each player's best hit with the chain before it, the graph samples so far, and what each player's damage came from.
        public static XElement SaveState()
        {
            var e = new XElement("partyDamage", new XAttribute("version", 2));
            foreach (var kv in records)
            {
                var b = kv.Value.Best;
                if (!kv.Key || b == null) continue;
                e.Add(SavedBest(PlayerName(kv.Key), b));
            }
            // Players in the loaded save who haven't come back.
            foreach (var p in pending) e.Add(SavedBest(p.Name, p.Peak));
            if (samples.Count > 0)
            {
                e.Add(new XElement("names", sampleNames.Select(n => new XElement("n", n))));
                var list = new XElement("samples");
                foreach (var s in samples)
                {
                    var sb = new StringBuilder();
                    for (int i = 0; i < sampleNames.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        ulong v;
                        if (s.Totals.TryGetValue(sampleNames[i], out v)) sb.Append(v);
                    }
                    var el = new XElement("s", new XAttribute("time", s.Timer), new XAttribute("stage", s.Stage), new XAttribute("v", sb.ToString()));
                    if (s.Time > s.Timer) el.Add(new XAttribute("stopped", s.Time - s.Timer));
                    list.Add(el);
                }
                e.Add(list);
            }
            foreach (var s in SaveSources()) e.Add(s);
            return e.HasElements ? e : null;
        }

        static XElement SavedBest(string player, Peak b)
        {
            var el = new XElement("best",
                new XAttribute("player", player ?? ""), new XAttribute("amount", b.Amount), new XAttribute("time", b.Time),
                new XAttribute("victim", b.Victim ?? ""), new XAttribute("cause", b.Cause ?? ""), new XAttribute("brief", b.Brief ?? ""), FromSource(b.Source));
            foreach (var h in b.Before)
                el.Add(new XElement("hit", new XAttribute("time", h.Time), new XAttribute("amount", h.Amount),
                    new XAttribute("cause", h.Cause ?? ""), new XAttribute("brief", h.Brief ?? ""), FromSource(h.Source)));
            return el;
        }

        // Null adds nothing.
        static XAttribute FromSource(string id) { return id != null ? new XAttribute("source", id) : null; }

        static string SourceIn(XElement hit)
        {
            string id = (string)hit.Attribute("source");
            return id != null && id.Length >= 2 ? id : null;
        }

        // Runs right after the loaded run has started and been reset, so it replaces the empty state.
        public static void LoadState(XElement e)
        {
            pending.Clear();
            oldSamples = false;
            keys.Clear();   // settled again, now the saved names are known
            LoadSources(e);
            foreach (var b in e.Elements("best"))
            {
                var peak = new Peak
                {
                    Amount = (float)b.Attribute("amount"),
                    Time = (float)b.Attribute("time"),
                    Victim = (string)b.Attribute("victim"),
                    Cause = (string)b.Attribute("cause"),
                    Brief = (string)b.Attribute("brief"),
                    Source = SourceIn(b),
                };
                foreach (var h in b.Elements("hit"))
                    peak.Before.Add(new Hit
                    {
                        Time = (float)h.Attribute("time"), Amount = (float)h.Attribute("amount"),
                        Cause = (string)h.Attribute("cause"), Brief = (string)h.Attribute("brief"), Source = SourceIn(h),
                    });
                pending.Add(new PendingBest { Name = (string)b.Attribute("player"), Peak = peak });
            }

            var namesEl = e.Element("names");
            var samplesEl = e.Element("samples");
            if (namesEl == null || samplesEl == null) return;
            var saved = namesEl.Elements("n").Select(n => n.Value).ToList();
            samples.Clear();
            sampleNames.Clear();
            sampleNames.AddRange(saved);
            foreach (var s in samplesEl.Elements("s"))
            {
                float timer = (float)s.Attribute("time");
                var sample = new Sample { Time = timer + ((float?)s.Attribute("stopped") ?? 0f), Timer = timer, Stage = (int)s.Attribute("stage") };
                var parts = ((string)s.Attribute("v") ?? "").Split(',');
                for (int i = 0; i < parts.Length && i < saved.Count; i++)
                {
                    ulong v;
                    if (parts[i].Length > 0 && ulong.TryParse(parts[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out v))
                        sample.Totals[saved[i]] = v;
                }
                samples.Add(sample);
            }
            if (samples.Count > 0)
            {
                lastSampleTime = samples[samples.Count - 1].Time;
                stopped = lastSampleTime - samples[samples.Count - 1].Timer;
                lastStage = samples[samples.Count - 1].Stage;
                oldSamples = ((int?)e.Attribute("version") ?? 1) < 2;
            }
            Plugin.Log.LogInfo("PartyDamage restored " + pending.Count + " best hit(s) and " + samples.Count + " graph sample(s) from the RainCheck save.");
        }

        // A float holds about seven digits, so a big hit and the stat's whole number can differ a little.
        static bool Near(float amount, ulong stat)
        {
            return Math.Abs((double)amount - stat) <= Math.Max(1.0, stat * 0.001);
        }

        // Gives each loaded character the best hit that was saved for it: the same player name first, then any saved
        // hit equal to the character's own best-hit stat (RainCheck can hand a character to a different player), then the same
        // name with a bigger hit, which is one by a minion: the game's stat leaves those out.
        static void ClaimPending()
        {
            if (pending.Count == 0) return;
            foreach (var pc in PlayerCharacterMasterController.instances)
            {
                if (pending.Count == 0) return;
                if (!pc || !pc.master || records.ContainsKey(pc.master)) continue;
                var sheet = Sheet(pc.master);
                if (sheet == null) continue;
                ulong best = sheet.GetStatValueULong(StatDef.highestDamageDealt);
                string name = RainCheckLink.SavedName(pc.master) ?? PlayerName(pc.master);
                var match = pending.FirstOrDefault(p => p.Name == name && Near(p.Peak.Amount, best))
                         ?? pending.FirstOrDefault(p => Near(p.Peak.Amount, best))
                         ?? pending.FirstOrDefault(p => p.Name == name && p.Peak.Amount > best);
                if (match == null) continue;
                pending.Remove(match);
                records[pc.master] = new Record { Best = match.Peak };
            }
        }
    }
}
