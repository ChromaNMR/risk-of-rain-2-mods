// PartyDamage: shows every player's damage live and records what caused each player's biggest single hit.
// Host side: the server is the only place that sees every hit. Written in C# 5 (built with the .NET Framework csc.exe).
// Totals come from the game's own stat sheet, so they survive a RainCheck load. The game keeps a survivor's damage and their
// minions' damage as two stats, and the total here is both added up.
// The cause of the best hit, and any best hit by a minion, are only kept here, so they cover hits since the run started or was loaded.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using RoR2.Stats;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace PartyDamage
{
    // The names are what the setting shows, with spaces put in.
    public enum PanelStyle { BarsAndYourSources, Short, Classic }
    public enum EndScreenTabs { DamageFirst, StatsFirst, Off }
    public enum ColourBlindMode { Off, Protanopia, Deuteranopia, Tritanopia, Achromatopsia }

    [BepInDependency("droppod.lookingglass", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("chroma.raincheck", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "PartyDamage", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.partydamage";
        public const string Version = "1.4.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<KeyboardShortcut> ReportKey, HudKey, GraphKey;
        internal static ConfigEntry<bool> ShowHud, ShowSplit, ShowMostDamage, ShowGraph, ExportTopHits, UnderObjective, SourcesInPlay, HideCrosshair;
        internal static ConfigEntry<int> TopHitsKept, GraphMinutes;
        internal static ConfigEntry<PanelStyle> Style;
        internal static ConfigEntry<ColourBlindMode> ColourBlind;
        internal static ConfigEntry<EndScreenTabs> EndTabs;
        internal static bool Integrated;
        internal static ConfigEntry<float> GraphInterval, WindowSeconds, HudX, HudY, HudSize;

        void Awake()
        {
            Log = Logger;
            ShowHud = Config.Bind("Panel", "Show Panel", true,
                "Show the damage section while you host a run. It goes into the LookingGlass stats panel when that mod is installed, and into its own panel otherwise. Off hides it; the report key and the text file still work.");
            Style = Config.Bind("Panel", "Panel Style", PanelStyle.BarsAndYourSources,
                "Bars And Your Sources shows each player's icon, total, share of the team's damage and a bar, then the live graph. With the scoreboard open it also lists what dealt most of your own damage, or of any player's you press, and the graph moves under the scoreboard and gets much bigger. Short is only the players, and takes the least of the screen. Classic lists the totals as text, with the live graph under them. It is the only one that shows survivor and minion damage and Most Damage Dealt.");
            ColourBlind = Config.Bind("Panel", "Colour Blind Mode", ColourBlindMode.Off,
                "Changes the players' colours in the panel and the graphs to a set that is easier to tell apart. Only your screen changes. " +
                "Deuteranopia: green looks weak, the most common kind. Protanopia: red looks weak and dark. Both mix up red and green. " +
                "Tritanopia: mixes up blue with green, and yellow with pink. Achromatopsia: no colour, so players get shades of grey. " +
                "Any of them also puts each player's portrait beside their line on the live graph, which makes the graph a little narrower. " +
                "Off keeps the usual colours, some of which look alike with any of these.");
            ShowSplit = Config.Bind("Panel", "Show Survivor And Minion Damage", true,
                "Only in the Classic style. Under each player's total, show how much the survivor dealt and how much their minions dealt: drones, turrets and other allies. Costs one line for each player who has minion damage. Off shows only the total, which counts both either way.");
            ShowMostDamage = Config.Bind("Panel", "Show Most Damage Dealt", false,
                "Only in the Classic style. Show each player's biggest single hit and its cause under Total Damage, counting hits by their minions. Off keeps the panel short. The report key and the text file have it either way.");
            ShowGraph = Config.Bind("Panel", "Show Live Graph", true,
                "Show a graph of each player's damage per minute, minions included, in every style but Short. It rises in a fight and falls after it. Each line is in the same colour as that player's bar or name. In Bars And Your Sources it gets shorter to stay above your skill icons, and hides when there is too little room.");
            SourcesInPlay = Config.Bind("Panel", "Show Top Sources During Play", false,
                "Only in Bars And Your Sources. On lists what dealt most of your damage all the time, which takes the room of about four of LookingGlass's stats. Off lists it only while the scoreboard is open.");
            GraphMinutes = Config.Bind("Panel", "Live Graph Minutes", 5,
                new ConfigDescription("How many minutes of the run the live graph covers. More shows a longer trend; fewer shows recent fights in more detail.",
                    new AcceptableValueRange<int>(1, 20)));
            HideCrosshair = Config.Bind("Panel", "Hide Crosshair On Tab", true,
                "On fades the crosshair out while the scoreboard is open, so it doesn't cover the graph or show through the scoreboard. Off keeps it, for aiming with the scoreboard open.");
            HudKey = Config.Bind("Panel", "Panel Key", new KeyboardShortcut(KeyCode.F7), "Shows or hides the panel during a run.");
            HudX = Config.Bind("Panel", "Panel X", 1536f, new ConfigDescription("Distance of the panel from the left edge, in UI pixels on a 1920 by 1080 screen. Only with Panel Under Objective off, and without LookingGlass.",
                new AcceptableValueRange<float>(0f, 1900f)));
            HudY = Config.Bind("Panel", "Panel Y", 375f, new ConfigDescription("Distance of the panel from the top edge, in UI pixels on a 1920 by 1080 screen. Only with Panel Under Objective off, and without LookingGlass.",
                new AcceptableValueRange<float>(0f, 1060f)));
            HudSize = Config.Bind("Panel", "Text Size", 14f, new ConfigDescription("Text size of the panel. Bigger is easier to read and covers more of the screen. Only with Panel Under Objective off, and without LookingGlass.",
                new AcceptableValueRange<float>(10f, 40f)));
            // Before 1.2.0 the panel started left of centre. Those numbers are in every older settings file, moved or not.
            if (HudX.Value == 430f && HudY.Value == 200f && HudSize.Value == 22f)
                foreach (var old in new[] { HudX, HudY, HudSize }) old.Value = (float)old.DefaultValue;
            // Someone who has already moved the panel to a place of their own keeps it there.
            bool moved = HudX.Value != (float)HudX.DefaultValue || HudY.Value != (float)HudY.DefaultValue || HudSize.Value != (float)HudSize.DefaultValue;
            UnderObjective = Config.Bind("Panel", "Panel Under Objective", !moved,
                "Put the panel on the right of the screen, under the objective, where it follows the size of the game's HUD and hides with it. The game's prompts, such as chest prices, move left to make room. Off lets you place it yourself with Panel X, Panel Y and Text Size, starting from the same side. It then stays put when objectives are added, so it can cover them. Only without LookingGlass, whose panel it joins.");
            StatPriority.Bind(Config);
            EndTabs = Config.Bind("End Screen", "End Screen Tabs", EndScreenTabs.StatsFirst,
                "Host only. Adds a Damage tab beside Stats on the screen at the end of a run, with every player's total, a graph of the whole run that you can zoom, what each player's damage came from and their biggest hit. " +
                "Stats First opens on the game's own screen. Damage First opens on Damage, so items and unlocks are one press away under Stats. Off leaves that screen as the game made it.");
            ReportKey = Config.Bind("Report", "Report Key", new KeyboardShortcut(KeyCode.None),
                "Not set by default. Prints every player's damage and best hit, with its cause, to your chat and to the text file. Host only.");
            WindowSeconds = Config.Bind("Report", "Chain Window Seconds", 1f, new ConfigDescription(
                "How many seconds of that player's earlier hits are kept with their best hit, to show what led up to it. " +
                "Higher shows more of the chain and costs a little memory.", new AcceptableValueRange<float>(0.5f, 5f)));
            GraphKey = Config.Bind("Graph", "Open Graph Key", new KeyboardShortcut(KeyCode.None),
                "Not set by default. Host only. Writes the damage graph and opens it in your browser. It is also written when the run ends.");
            GraphInterval = Config.Bind("Graph", "Sample Seconds", 5f, new ConfigDescription(
                "How often every player's total damage is sampled for the graph, in run seconds. A sample is also taken at the start of each stage. " +
                "Lower gives a finer graph and a bigger file; 5 is about 1,400 samples for a two hour run.", new AcceptableValueRange<float>(1f, 60f)));
            ExportTopHits = Config.Bind("Export", "Export Top Hits", true,
                "Host only. Keeps the biggest single hits from every run in BepInEx/PartyDamage/top-hits.json and top-hits.csv, each with the " +
                "chain of hits just before it, so you can see what causes the biggest numbers. On costs a small file write at each stage start " +
                "and when a run ends. Off stops adding hits; the files already there stay as they are.");
            TopHitsKept = Config.Bind("Export", "Top Hits Kept", 100, new ConfigDescription(
                "How many hits the top hits files keep. When the list is full, a bigger hit pushes the smallest one out. " +
                "Higher keeps more history and makes the files bigger.", new AcceptableValueRange<int>(10, 1000)));
            try
            {
                Tracker.Init();
                Ledger.Init();
                RainCheckLink.Register();
                var harmony = new Harmony(Guid);
                Tracker.WatchBlasts(harmony);
                Integrated = LookingGlassHook.Apply(harmony);
                EndScreen.Apply(harmony);
                SettingsPage.Add(this, Config, Log, "Every player's damage, live, and what caused their biggest hit. For the host.");
                GlobalEventManager.onServerDamageDealt += OnDamage;
                // What failed in the last run is tried again in this one.
                Run.onRunStartGlobal += run => { Tracker.Reset(); LookingGlassHook.Failed = EndScreen.Failed = false; };
                Run.onServerGameOver += (run, ending) => Tracker.OnGameOver();
                Run.onRunDestroyGlobal += run => { Tracker.OnRunEnd(); Hud.Hide(); };
                Log.LogInfo("PartyDamage loaded. Panel: " + (Integrated ? "inside the LookingGlass stats panel" : "own panel") + ". Text file: " + Tracker.FilePath);
            }
            catch (Exception e)
            {
                Log.LogError("PartyDamage failed to start and is off: " + e);
            }
        }

        // The panel's text, made here on the game's main thread. LookingGlass asks for its text from a worker thread, where
        // reading the game's objects isn't safe. Null while there is nothing to show.
        internal static volatile string Section;
        float nextSection;

        // A failure here must never break the game's own damage code.
        static void OnDamage(DamageReport report)
        {
            try { Tracker.Record(report); }
            catch (Exception e) { Log.LogError("PartyDamage record failed: " + e); }
        }

        // Set when the panel throws. Show Panel is left alone, since turning that off would be saved and keep the panel off in
        // every later run. The next run tries again, and so does the panel key.
        bool panelFailed;

        void Update()
        {
            bool live = NetworkServer.active && Run.instance != null;
            try
            {
                if (!live) { Hud.Hide(); HideParts(); Section = null; panelFailed = false; return; }
                Tracker.Tick();
                bool show = ShowHud.Value && !panelFailed;
                if (show && Time.unscaledTime >= nextSection)
                {
                    nextSection = Time.unscaledTime + 0.5f;
                    Section = Tracker.PanelText();
                    LiveGraph.Refresh();
                    PlayerBars.Refresh();
                }
                if (show) PlayerBars.Animate();
                Crosshair.Animate(show && HideCrosshair.Value);
                if (!show) { Section = null; nextSection = 0f; HideParts(); }
                if (show && !Integrated) Hud.Refresh(); else Hud.Hide();
            }
            catch (Exception e)
            {
                if (!panelFailed) Log.LogError("PartyDamage update failed and the panel is off for this run: " + e);
                panelFailed = true;
                Section = null;
                Hud.Hide();
                HideParts();
            }
            if (!live) return;
            try { Keys(); }
            catch (Exception e) { Log.LogError("PartyDamage key press failed: " + e); }
        }

        void Keys()
        {
            if (Pressed(GraphKey.Value))
            {
                string path = Tracker.WriteGraph();
                if (path == null) RoR2.Chat.AddMessage("<color=#8fc6ff>[PartyDamage]</color> No samples yet.");
                else
                {
                    Application.OpenURL(new Uri(path).AbsoluteUri);
                    RoR2.Chat.AddMessage("<color=#8fc6ff>[PartyDamage]</color> Graph saved and opened in your browser. Alt-tab if it is behind the game: " + path);
                }
            }
            if (Pressed(ReportKey.Value))
            {
                string text = Tracker.Report(true);
                RoR2.Chat.AddMessage(text);
                Tracker.WriteFile(text + Tracker.SourceReport());
                Ledger.Flush();
            }
            if (Pressed(HudKey.Value))
            {
                ShowHud.Value = panelFailed || LookingGlassHook.Failed || !ShowHud.Value;
                panelFailed = LookingGlassHook.Failed = false;
            }
        }

        // Not KeyboardShortcut.IsDown: that refuses the press while any other key is held, such as a movement key.
        static bool Pressed(KeyboardShortcut shortcut)
        {
            if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey)) return false;
            foreach (var modifier in shortcut.Modifiers)
                if (!Input.GetKey(modifier)) return false;
            // The key can be a letter, which must do nothing while it is typed in chat.
            foreach (var events in RoR2.UI.MPEventSystem.readOnlyInstancesList)
            {
                var selected = events ? events.currentSelectedGameObject : null;
                if (selected && selected.GetComponent<TMPro.TMP_InputField>()) return false;
            }
            return true;
        }

        static void HideParts()
        {
            LiveGraph.Hide();
            PlayerBars.Hide();
        }
    }

    // A late-game run deals thousands of hits a second, so a hit keeps only the raw facts and builds
    // its text the first time something reads it: a new best hit, a top hit, the report or a save.
    class Hit
    {
        public float Time;      // on the run timer
        public float At;        // in seconds since the game opened. The run timer can be stopped while hits land
        public float Amount;
        public string MinionToken;
        public string Inflictor;
        public string Source;   // what dealt it, as an id. Null in a save from before 1.3.0
        public bool Crit;
        public DamageTypeCombo Type;
        public ProcChainMask Procs;
        public float Coefficient = 1f;
        string cause, brief;

        public string Cause
        {
            get { return cause ?? (cause = Tracker.Describe(this)); }
            set { cause = value; }
        }

        public string Brief
        {
            get { return brief ?? (brief = Tracker.Brief(this)); }
            set { brief = value; }
        }
    }

    class Peak
    {
        public float Amount;
        public float Time;
        public string Victim;
        public string Cause;
        public string Brief;
        public string Source;
        public List<Hit> Before = new List<Hit>();
    }

    class Record
    {
        public Peak Best;
        public Queue<Hit> Recent = new Queue<Hit>();
    }

    static partial class Tracker
    {
        static readonly Dictionary<CharacterMaster, Record> records = new Dictionary<CharacterMaster, Record>();
        static readonly ProcType[] procTypes = (ProcType[])Enum.GetValues(typeof(ProcType));
        // Reading a Unity object's name crosses into native code and allocates, so each inflictor is read once.
        static readonly Dictionary<int, string> inflictorNames = new Dictionary<int, string>();
        static FieldInfo statsCurrent;
        public static string FilePath;

        public static void Init()
        {
            statsCurrent = AccessTools.Field(typeof(PlayerStatsComponent), "currentStats");
            if (statsCurrent == null) throw new Exception("PlayerStatsComponent.currentStats not found");
            FilePath = System.IO.Path.Combine(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "PartyDamage"), "last-report.txt");
        }

        public static void Reset()
        {
            records.Clear();
            ResetSources();
            inflictorNames.Clear();
            pending.Clear();
            samples.Clear();
            sampleNames.Clear();
            names.Clear();
            keys.Clear();
            oldSamples = false;
            stopped = 0f;
            closed = false;
            lastHitAt = float.NegativeInfinity;
            lastSampleTime = float.NegativeInfinity;
            lastStage = -1;
            graphStem = "run-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        }

        class Sample
        {
            public float Time;      // on the graph's clock
            public float Timer;     // on the run timer
            public int Stage;
            public Dictionary<string, ulong> Totals = new Dictionary<string, ulong>();
        }

        static readonly List<Sample> samples = new List<Sample>();
        static readonly List<string> sampleNames = new List<string>();
        static float lastSampleTime = float.NegativeInfinity;
        static int lastStage = -1;
        static bool closed;     // the last sample has been taken
        static string graphStem = "run-unknown";

        // The run timer stops in places like the Void Fields and in some boss fights, but the damage there still counts. So the graph
        // has its own clock: the run timer, plus the time spent fighting while that was stopped. Only fighting, or a visit to the
        // shop would be a long flat line.
        const float FightSeconds = 5f;   // how long after a player's last hit still counts as fighting
        static float stopped, lastHitAt = float.NegativeInfinity;

        static float Now() { return Run.instance.GetRunStopwatch() + stopped; }

        // Called every frame while hosting. Samples every player's total damage on a timer and at each stage start.
        public static void Tick()
        {
            var run = Run.instance;
            // OnGameOver took the last sample. More would add a flat line for as long as the end screen is open.
            if (run.isGameOverServer || closed) return;
            if (run.isRunStopwatchPaused && UnityEngine.Time.time - lastHitAt < FightSeconds) stopped += UnityEngine.Time.deltaTime;
            float now = Now();
            int stage = run.stageClearCount + 1;
            ClaimPending();
            if (oldSamples) AddOldMinions(Rows());
            // A RainCheck load puts the run clock back; sample again straight away.
            if (now < lastSampleTime) lastSampleTime = float.NegativeInfinity;
            if (stage == lastStage && now - lastSampleTime < Math.Max(1f, Plugin.GraphInterval.Value)) return;
            bool stageChanged = lastStage != -1 && stage != lastStage;
            if (!AddSample()) return;
            // Written at every stage start too, so a crash or quit never loses the graph.
            if (stageChanged) { WriteGraph(); Ledger.Flush(); }
        }

        static bool AddSample()
        {
            var sample = new Sample { Time = Now(), Timer = Run.instance.GetRunStopwatch(), Stage = Run.instance.stageClearCount + 1 };
            foreach (var row in Rows())
            {
                if (row.Key == null) continue;
                sample.Totals[row.Key] = row.Total;
                if (sampleNames.Contains(row.Key)) continue;
                sampleNames.Add(row.Key);
                // Someone who joins during the run has often dealt damage by their first sample. They had none at the one before, and
                // without that their line would start from what they have now, leaving out how they got there.
                if (samples.Count > 0) samples[samples.Count - 1].Totals[row.Key] = 0;
            }
            if (sample.Totals.Count == 0) return false;
            samples.Add(sample);
            lastSampleTime = sample.Time;
            lastStage = sample.Stage;
            return true;
        }

        // The game has just settled everyone's final stats, so this is where the graph meets the numbers on the end screen.
        public static void OnGameOver()
        {
            closed = true;
            try { if (NetworkServer.active && Run.instance != null) AddSample(); }
            catch (Exception e) { Plugin.Log.LogError("PartyDamage could not take the run's last sample: " + e); }
        }

        static string Esc(string v)
        {
            return "\"" + v.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("<", "\\u003c") + "\"";
        }

        // Writes BepInEx/PartyDamage/graphs/run-<start>.csv and .html. Returns the html path, or null with no samples.
        public static string WriteGraph()
        {
            if (samples.Count == 0) return null;
            try
            {
                string dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(FilePath), "graphs");
                Directory.CreateDirectory(dir);

                var csv = new StringBuilder("Time (s),Stage,Timer Stopped (s)");
                foreach (var n in sampleNames) csv.Append(",").Append(Ledger.Cell(n));
                csv.Append("\r\n");
                var json = new StringBuilder("{\"names\":[");
                json.Append(string.Join(",", sampleNames.Select(Esc).ToArray())).Append("],\"pts\":[");
                bool first = true;
                foreach (var sm in samples)
                {
                    string timer = sm.Timer.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                    csv.Append(timer).Append(",").Append(sm.Stage).Append(",").Append((sm.Time - sm.Timer).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                    if (!first) json.Append(",");
                    first = false;
                    json.Append("[").Append(sm.Time.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(timer).Append(",").Append(sm.Stage);
                    foreach (var n in sampleNames)
                    {
                        ulong v;
                        bool has = sm.Totals.TryGetValue(n, out v);
                        csv.Append(",").Append(has ? v.ToString() : "");
                        json.Append(",").Append(has ? v.ToString() : "null");
                    }
                    csv.Append("\r\n");
                    json.Append("]");
                }
                json.Append("]}");

                File.WriteAllText(System.IO.Path.Combine(dir, graphStem + ".csv"), csv.ToString());
                string html = System.IO.Path.Combine(dir, graphStem + ".html");
                File.WriteAllText(html, GraphPage.Replace("__COLOURS__", "'" + string.Join("','", GraphColours) + "'").Replace("__DATA__", json.ToString()));
                return html;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("PartyDamage could not write the graph: " + e);
                return null;
            }
        }

        // One self-contained page: no files or network needed. It has no double quotes so it can be a verbatim string.
        const string GraphPage = @"<!doctype html><html><head><meta charset='utf-8'><title>PartyDamage</title>
<style>
body{margin:0;background:#12141a;color:#e6e6e6;font:14px Segoe UI,sans-serif}
#bar{padding:10px 16px;display:flex;gap:18px;align-items:center;flex-wrap:wrap}
canvas{display:block;width:100%;height:calc(100vh - 52px)}
.k{display:inline-flex;align-items:center;gap:6px;margin-right:10px}
.k i{width:16px;height:4px;display:inline-block;border-radius:2px}
</style></head><body>
<div id='bar'><b>Total Damage by Time</b><span id='legend'></span><label><input type='checkbox' id='log'> Log scale</label></div>
<canvas id='c'></canvas>
<script>
var D=__DATA__;
var cols=[__COLOURS__];
var cv=document.getElementById('c'),cx=cv.getContext('2d');
function fmt(v){if(v<999.5)return String(Math.round(v));var u=['','K','M','B','T'],i=0;while(v>=999.995&&i<4){v/=1000;i++;}return v.toFixed(2)+' '+u[i];}
function clock(t){t=Math.floor(t);var h=Math.floor(t/3600),m=Math.floor(t%3600/60),s=t%60;return (h?h+':'+('0'+m).slice(-2):m)+':'+('0'+s).slice(-2);}
function timer(t){var p=D.pts,i=1;while(i<p.length-1&&p[i][0]<t)i++;var a=p[i-1],b=p[i];return b[0]>a[0]?a[1]+(b[1]-a[1])*(t-a[0])/(b[0]-a[0]):b[1];}
var lg='';
D.names.forEach(function(nm,k){var last=null;D.pts.forEach(function(p){if(p[k+3]!==null)last=p[k+3];});lg+='<span class=k><i style=background:'+cols[k%cols.length]+'></i>'+nm.replace(/&/g,'&amp;').replace(/</g,'&lt;')+' '+(last===null?'':fmt(last))+'</span>';});
document.getElementById('legend').innerHTML=lg;
function draw(){
var dpr=window.devicePixelRatio||1,w=cv.clientWidth,h=cv.clientHeight;cv.width=w*dpr;cv.height=h*dpr;cx.setTransform(dpr,0,0,dpr,0,0);
cx.clearRect(0,0,w,h);
var L=84,R=24,T=32,B=40,pw=w-L-R,ph=h-T-B,pts=D.pts;
if(pts.length<2){cx.fillStyle='#aaa';cx.fillText('Not enough samples yet',L,T+20);return;}
var t0=pts[0][0],t1=pts[pts.length-1][0];if(t1<=t0)t1=t0+1;
var log=document.getElementById('log').checked,lo=Infinity,hi=0;
pts.forEach(function(p){for(var i=3;i<p.length;i++){var v=p[i];if(v!==null&&v>0){if(v<lo)lo=v;if(v>hi)hi=v;}}});
if(!isFinite(lo)){lo=1;hi=10;}
if(hi<=lo){lo=lo*0.9;hi=hi*1.1+1;}
var a,b,ticks=[],e,m,v;
if(log){a=Math.log10(lo);b=Math.log10(hi);var pad=Math.max((b-a)*0.05,0.05);a-=pad;b+=pad;
[[1,2,5],[1,2,3,4,5,6,7,8,9]].forEach(function(ms){if(ticks.length>=3)return;ticks=[];for(e=Math.floor(a);e<=Math.ceil(b);e++)ms.forEach(function(mm){v=mm*Math.pow(10,e);var lv=Math.log10(v);if(lv>=a&&lv<=b)ticks.push(v);});});
if(ticks.length<2)ticks=[lo,hi];}
else{var pd=(hi-lo)*0.05;a=Math.max(0,lo-pd);b=hi+pd;var raw=(b-a)/7,pp=Math.pow(10,Math.floor(Math.log10(raw))),r=raw/pp,step=(r<=1?1:r<=2?2:r<=5?5:10)*pp;
for(v=Math.ceil(a/step)*step;v<=b;v+=step)ticks.push(v);}
function X(t){return L+(t-t0)/(t1-t0)*pw;}
function Y(v){var f=log?(Math.log10(Math.max(v,1e-9))-a)/(b-a):(v-a)/(b-a);f=Math.min(1,Math.max(0,f));return T+ph-f*ph;}
cx.font='12px Segoe UI';cx.textAlign='right';cx.textBaseline='middle';
ticks.forEach(function(v){var y=Y(v);cx.strokeStyle='#262a35';cx.beginPath();cx.moveTo(L,y);cx.lineTo(L+pw,y);cx.stroke();cx.fillStyle='#9aa';cx.fillText(fmt(v),L-8,y);});
cx.textAlign='center';cx.textBaseline='top';
var n=Math.max(2,Math.floor(pw/110)),j;
for(j=0;j<=n;j++){var t=t0+(t1-t0)*j/n;cx.fillStyle='#9aa';cx.fillText(clock(timer(t)),X(t),T+ph+8);}
cx.setLineDash([4,4]);
for(var i=0;i<pts.length;i++){if(i===0||pts[i][2]!==pts[i-1][2]){var x=X(pts[i][0]);cx.strokeStyle='#4a5066';cx.beginPath();cx.moveTo(x,T);cx.lineTo(x,T+ph);cx.stroke();cx.fillStyle='#c8cce0';cx.textAlign='left';cx.textBaseline='bottom';var edge=x>L+pw-70;cx.textAlign=edge?'right':'left';cx.fillText('Stage '+pts[i][2],edge?x-4:x+4,T-6);}}
cx.setLineDash([]);
D.names.forEach(function(nm,k){cx.strokeStyle=cols[k%cols.length];cx.lineWidth=2;cx.beginPath();var started=false;
pts.forEach(function(p){var v=p[k+3];if(v===null||v===undefined){started=false;return;}var x=X(p[0]),y=Y(v);if(!started){cx.moveTo(x,y);started=true;}else cx.lineTo(x,y);});cx.stroke();});
}
document.getElementById('log').onchange=draw;window.onresize=draw;draw();
</script></body></html>";

        public static void OnRunEnd()
        {
            if (NetworkServer.active) { WriteGraph(); Ledger.Flush(); }
            if (NetworkServer.active && records.Count > 0)
            {
                string text = Report(true) + SourceReport();
                Plugin.Log.LogInfo(text);
                WriteFile(text);
            }
            records.Clear();
        }

        public static void WriteFile(string text)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                    Regex.Replace(text, "<.*?>", "").Replace("\n", "\r\n") + "\r\n");
            }
            catch (Exception e) { Plugin.Log.LogError("PartyDamage could not write " + FilePath + ": " + e); }
        }

        public static StatSheet Sheet(CharacterMaster master)
        {
            var psc = master ? master.GetComponent<PlayerStatsComponent>() : null;
            return psc ? (StatSheet)statsCurrent.GetValue(psc) : null;
        }

        public static void Record(DamageReport r)
        {
            if (r == null || r.damageInfo == null || Run.instance == null) return;
            var owner = r.attackerOwnerMaster != null ? r.attackerOwnerMaster : r.attackerMaster;
            if (owner == null || owner.playerCharacterMasterController == null) return;
            bool minion = r.attackerMaster != null && r.attackerMaster != owner;

            ClaimPending();
            Record rec;
            if (!records.TryGetValue(owner, out rec))
            {
                rec = new Record();
                records[owner] = rec;
            }

            lastHitAt = UnityEngine.Time.time;
            float amount = r.damageDealt;
            float now = Run.instance.GetRunStopwatch();
            var d = r.damageInfo;
            var hit = new Hit
            {
                Time = now,
                At = lastHitAt,
                Amount = amount,
                MinionToken = minion && r.attackerBody != null ? r.attackerBody.baseNameToken : null,
                Inflictor = InflictorName(d.inflictor),
                Crit = d.crit,
                Type = d.damageType,
                Procs = d.procChainMask,
                Coefficient = d.procCoefficient
            };
            rec.Recent.Enqueue(hit);
            AddSource(owner, minion, r, hit);
            while (rec.Recent.Count > 0 && lastHitAt - rec.Recent.Peek().At > Plugin.WindowSeconds.Value) rec.Recent.Dequeue();

            if (Ledger.Wants(amount))
            {
                var body = owner.GetBody();
                Ledger.Add(new TopHit
                {
                    amount = amount,
                    player = PlayerName(owner),
                    character = body ? body.GetDisplayName() : "?",
                    victim = r.victimBody != null ? r.victimBody.GetDisplayName() : "?",
                    scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                    stage = Run.instance.stageClearCount + 1,
                    runTime = now,
                    run = graphStem,
                    when = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                    cause = hit.Cause,
                    brief = hit.Brief,
                    chain = Ledger.Compress(rec.Recent.Where(h => h != hit))
                });
            }

            // The biggest single hit, minions included. The game's own stat leaves minions out.
            if (rec.Best == null || amount > rec.Best.Amount)
            {
                rec.Best = new Peak
                {
                    Amount = amount,
                    Time = now,
                    Victim = r.victimBody != null ? r.victimBody.GetDisplayName() : "?",
                    Cause = hit.Cause,
                    Brief = hit.Brief,
                    Source = hit.Source,
                    Before = rec.Recent.Where(h => h != hit).ToList()
                };
            }
        }

        static string InflictorName(GameObject inflictor)
        {
            if (inflictor == null) return null;
            int id = inflictor.GetInstanceID();
            string name;
            if (inflictorNames.TryGetValue(id, out name)) return name;
            // Every projectile is a new object, so the cache would grow all run without a cap.
            if (inflictorNames.Count >= 4096) inflictorNames.Clear();
            name = inflictor.name.Replace("(Clone)", "").Replace("Projectile", "");
            inflictorNames[id] = name;
            return name;
        }

        public static string Describe(Hit h)
        {
            var parts = new List<string>();
            if (h.MinionToken != null) parts.Add(Language.GetString(h.MinionToken));
            if (h.Inflictor != null) parts.Add(h.Inflictor);
            if (h.Crit) parts.Add("crit");
            string type = Tidy(h.Type.ToString());
            if (type.Length > 0) parts.Add(type);
            var procs = procTypes.Where(p => h.Procs.HasProc(p)).Select(p => p.ToString()).ToArray();
            if (procs.Length > 0) parts.Add("procs " + string.Join(", ", procs));
            if (Math.Abs(h.Coefficient - 1f) > 0.001f) parts.Add("coeff " + h.Coefficient.ToString("0.##"));
            return string.Join(" | ", parts.ToArray());
        }

        // The one-line cause for the panel: source, crit and item procs only.
        public static string Brief(Hit h)
        {
            var parts = new List<string>();
            if (h.MinionToken != null) parts.Add(Language.GetString(h.MinionToken));
            if (h.Inflictor != null) parts.Add(Spaced(h.Inflictor));
            if (h.Crit) parts.Add("crit");
            var procs = procTypes.Where(p => h.Procs.HasProc(p)).Select(p => Spaced(p.ToString())).ToArray();
            if (procs.Length > 0) parts.Add(string.Join(", ", procs));
            return string.Join(", ", parts.ToArray());
        }

        static string Spaced(string s) { return Regex.Replace(s, "(?<=[a-z])(?=[A-Z])", " "); }

        // The game prints "DamageType: A, B, DamageTypeExtended: Generic, Source: Primary, DamageMacro: None".
        // Keep only what is set: "A, B, Primary".
        static string Tidy(string raw)
        {
            var keep = new List<string>();
            foreach (var piece in raw.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
            {
                string p = piece;
                if (p.StartsWith("DamageType: ")) p = p.Substring("DamageType: ".Length);
                else if (p.StartsWith("Source: ")) p = p.Substring("Source: ".Length);
                if (p == "Generic" || p == "0" || p == "None" || p == "NoneSpecified" ||
                    p.StartsWith("DamageTypeExtended:") || p.StartsWith("DamageMacro:")) continue;
                keep.Add(p);
            }
            return string.Join(", ", keep.ToArray());
        }

        public class Row
        {
            public string Name;
            public string Key;      // this player's name in the samples, null until the game knows it
            public ulong Survivor, Minions, Best;
            public Record Rec;
            public CharacterMaster Master;
            public ulong Total { get { return Survivor + Minions; } }
        }

        // One row per player, biggest first. The damage numbers are the game's own stats.
        public static List<Row> Rows()
        {
            var rows = new List<Row>();
            foreach (var pc in PlayerCharacterMasterController.instances)
            {
                if (!pc || !pc.master) continue;
                var sheet = Sheet(pc.master);
                if (sheet == null) continue;
                Record rec;
                records.TryGetValue(pc.master, out rec);
                // The game's best hit leaves out minions, so one of theirs counts when it is bigger.
                ulong best = sheet.GetStatValueULong(StatDef.highestDamageDealt);
                if (rec != null && rec.Best != null) best = Math.Max(best, (ulong)rec.Best.Amount);
                string name = PlayerName(pc.master);
                rows.Add(new Row
                {
                    Name = name,
                    Key = SampleKey(pc.master, name),
                    Survivor = sheet.GetStatValueULong(StatDef.totalDamageDealt),
                    Minions = sheet.GetStatValueULong(StatDef.totalMinionDamageDealt),
                    Best = best,
                    Rec = rec,
                    Master = pc.master
                });
            }
            return rows.OrderByDescending(x => x.Total).ToList();
        }

        public static string Report(bool detail)
        {
            var rows = Rows();
            var sb = new StringBuilder("<color=#8fc6ff>[PartyDamage]</color>");
            double all = rows.Sum(x => (double)x.Total);
            foreach (var row in rows)
            {
                sb.Append("\n").Append(row.Name).Append(": ").Append(Format(row.Total));
                if (all > 0) sb.Append(" (").Append((100 * row.Total / all).ToString("0")).Append("%)");
                if (row.Minions > 0) sb.Append(", survivor ").Append(Format(row.Survivor)).Append(", minions ").Append(Format(row.Minions));
                if (!detail) continue;
                var best = row.Rec != null ? row.Rec.Best : null;
                if (best == null || best.Amount + 0.5f < row.Best)
                {
                    sb.Append("\n   Best hit ").Append(Format(row.Best))
                      .Append(row.Best == 0 ? "" : " (cause not recorded, it was before this load)");
                }
                if (best == null) continue;
                sb.Append("\n   Best hit since start ").Append(Format((ulong)best.Amount)).Append(" on ").Append(best.Victim)
                  .Append(" at ").Append(Clock(best.Time)).Append(": ").Append(best.Cause);
                // Identical back-to-back hits become one line, and only the last few lines are shown.
                var lines = new List<string>();
                string lastKey = null;
                int run = 0;
                foreach (var h in best.Before)
                {
                    string key = Format((ulong)h.Amount) + ": " + h.Cause;
                    if (key == lastKey) { run++; lines[lines.Count - 1] = run + "x " + key; continue; }
                    lastKey = key;
                    run = 1;
                    lines.Add(key);
                }
                foreach (var line in lines.Skip(Math.Max(0, lines.Count - 8)))
                    sb.Append("\n      ").Append(line);
            }
            if (rows.Count == 0) sb.Append(" No players yet.");
            return sb.ToString();
        }

        public static string Format(ulong v) { return v.ToString("N0"); }

        // 1286321 becomes "1.29 M". The unit is grey, because every other colour here stands for a player.
        static readonly string[] unitNames = { "", "K", "M", "B", "T" };
        const string UnitColour = "#c3cad5";

        // `brief` keeps three digits, "531 K" instead of "530.87 K", for where there is little room.
        public static string Short(ulong v, bool brief = false)
        {
            if (v < 1000) return v.ToString();
            double d = v;
            int u = 0;
            while (d >= 1000 && u < unitNames.Length - 1) { d /= 1000; u++; }
            int places = !brief || d < 10 ? 2 : d < 100 ? 1 : 0;
            // 999,999 would round up to "1000.00 K", so step up a unit instead.
            if (Math.Round(d, places) >= 1000 && u < unitNames.Length - 1) { d /= 1000; u++; places = 2; }
            return d.ToString("F" + places) + " <color=" + UnitColour + ">" + unitNames[u] + "</color>";
        }

        // The section shown under the LookingGlass stats, or in the own panel.
        public static string PanelText()
        {
            // The other styles are drawn by PlayerBars.
            if (Plugin.Style.Value != PanelStyle.Classic) return "";
            var rows = Rows();
            var sb = new StringBuilder("<margin-left=0.6em><size=115%>Total Damage</size>");
            foreach (var row in rows)
            {
                // With the graph on, the names are its legend.
                string name = Plugin.ShowGraph.Value ? "<color=" + NameColour(row.Key) + ">" + row.Name + "</color>" : row.Name;
                sb.Append("\n").Append(name).Append(": ").Append(Short(row.Total));
                if (Plugin.ShowSplit.Value && row.Minions > 0)
                    sb.Append("\n<size=80%><color=#c4c4c4>Survivor ").Append(Short(row.Survivor))
                      .Append("   Minions ").Append(Short(row.Minions)).Append("</color></size>");
            }
            if (Plugin.ShowMostDamage.Value) sb.Append("\n\n<size=115%>Most Damage Dealt</size>");
            foreach (var row in rows.OrderByDescending(x => x.Best))
            {
                if (!Plugin.ShowMostDamage.Value) break;
                sb.Append("\n").Append(row.Name).Append(": ").Append(Short(row.Best));
                // The cause is only known when this mod saw that hit, not for one from before a load.
                var best = row.Rec != null ? row.Rec.Best : null;
                if (best != null && best.Amount + 0.5f >= row.Best && !string.IsNullOrEmpty(best.Brief))
                    sb.Append("\n<size=80%><color=#a8a8a8>").Append(best.Brief).Append("</color></size>");
            }
            sb.Append("\n</margin>");
            return sb.ToString();
        }

        static string Clock(float t)
        {
            int s = (int)t;
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }

    // Adds the damage section to LookingGlass's stats panel. LookingGlass builds that text in a private static
    // method, so a postfix on it covers the panel, the Tab version and its height calculation.
    static class LookingGlassHook
    {
        // Set when PartyDamage's part of the panel throws. The next run tries again, and so does the panel key.
        public static bool Failed;

        public static bool Apply(Harmony h)
        {
            try
            {
                var type = AccessTools.TypeByName("LookingGlass.StatsDisplay.StatsDisplayClass");
                if (type == null) return false;
                var target = AccessTools.Method(type, "GenerateStatsText");
                if (target == null || target.ReturnType != typeof(string))
                {
                    Plugin.Log.LogWarning("LookingGlass is installed but GenerateStatsText was not found; using PartyDamage's own panel.");
                    return false;
                }
                h.Patch(target, null, new HarmonyMethod(typeof(LookingGlassHook).GetMethod("After", BindingFlags.NonPublic | BindingFlags.Static)));
                HookGraph(h, type);
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Could not add to the LookingGlass panel; using PartyDamage's own panel. " + e.Message);
                return false;
            }
        }

        // Runs on a worker thread, so it only adds the text the main thread has ready.
        static void After(ref string __result)
        {
            string section = Plugin.Section;
            if (!string.IsNullOrEmpty(section)) __result = __result + "\n" + section;
        }

        // The graph goes inside the same panel, under the text. CalculateStuff is where LookingGlass makes and fills it.
        static void HookGraph(Harmony h, Type type)
        {
            var target = AccessTools.Method(type, "CalculateStuff");
            if (target == null || AccessTools.Field(type, "statTracker") == null || AccessTools.Field(type, "textComponent") == null)
            {
                Plugin.Log.LogWarning("This LookingGlass has no panel PartyDamage knows how to add to, so the live graph is off.");
                return;
            }
            try
            {
                h.Patch(target, new HarmonyMethod(typeof(LookingGlassHook).GetMethod("BeforePanel", BindingFlags.NonPublic | BindingFlags.Static)),
                    new HarmonyMethod(typeof(LookingGlassHook).GetMethod("AfterPanel", BindingFlags.NonPublic | BindingFlags.Static)));
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not add the live graph to the LookingGlass panel: " + e.Message); }
        }

        // Back on the main thread, just before the text goes into the panel.
        static void BeforePanel(ref string __0)
        {
            if (Failed) return;
            try { __0 = StatLines.Take(__0); }
            catch (Exception e) { Fail(e); }
        }

        static void Fail(Exception e)
        {
            Failed = true;
            LiveGraph.Hide();
            PlayerBars.Hide();
            Plugin.Log.LogError("PartyDamage's part of the LookingGlass panel failed and is off for this run: " + e);
        }

        static void AfterPanel(Transform ___statTracker, TextMeshProUGUI ___textComponent)
        {
            if (Failed) return;
            try { LiveGraph.Attach(___statTracker, ___textComponent); PlayerBars.Attach(___statTracker, ___textComponent); }
            catch (Exception e) { Fail(e); }
        }
    }

    // PartyDamage's own panel, for when LookingGlass isn't there. It goes under the objective in the game's HUD, or on an overlay
    // canvas of its own, wherever the player puts it.
    static class Hud
    {
        static GameObject root;
        static TextMeshProUGUI text;
        static LayoutElement textRoom;      // only under the objective
        static float hudSeen = float.PositiveInfinity;
        const float GiveUpAfter = 5f;       // seconds with a HUD that has no objective in it

        // The game's prompts, such as a chest's price, end up under the panel, so they move left while it is there.
        // LookingGlass moves them to the same place for its own. A panel placed by hand is over them from CoversPrompt on.
        const string PromptPath = "MainContainer/MainUIArea/SpringCanvas/RightCluster/ContextNotification";
        const float PromptX = -240f, CoversPrompt = 1400f;
        static Transform prompt;
        static Vector3 promptWas;

        public static void Hide()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            MovePrompt(false);
            root = null;
            text = null;
            textRoom = null;
            hudSeen = float.PositiveInfinity;
        }

        // Each stage has a new HUD, so a new prompt to move.
        static void MovePrompt(bool aside)
        {
            if (!aside)
            {
                if (prompt) prompt.localPosition = promptWas;
                prompt = null;
                return;
            }
            if (prompt) return;
            foreach (var hud in HUD.readOnlyInstanceList)
            {
                prompt = hud.transform.Find(PromptPath);
                if (!prompt) continue;
                promptWas = prompt.localPosition;
                prompt.localPosition = new Vector3(PromptX, promptWas.y, promptWas.z);
                return;
            }
        }

        public static void Refresh()
        {
            bool dock = Plugin.UnderObjective.Value;
            if (root != null && (dock ? !textRoom && Objective() : (bool)textRoom)) Hide();
            if (dock && root == null)
            {
                Dock();
                if (root == null && !(Time.unscaledTime - hudSeen > GiveUpAfter)) return;
            }
            if (root == null) Build();
            MovePrompt(textRoom || Plugin.HudX.Value >= CoversPrompt);
            if (textRoom)
            {
                text.text = Plugin.Section ?? "";
                float tall = text.text.Length > 0 ? text.preferredHeight : 0f;
                if (textRoom.preferredHeight != tall) textRoom.minHeight = textRoom.preferredHeight = tall;
                LiveGraph.Attach(root.transform, text);
                PlayerBars.Attach(root.transform, text);
                return;
            }
            text.fontSize = Plugin.HudSize.Value;
            var rt = text.rectTransform;
            rt.anchoredPosition = new Vector2(Plugin.HudX.Value, -Plugin.HudY.Value);
            text.text = Plugin.Section ?? "";
            LiveGraph.Attach(text.transform, text);
            PlayerBars.Attach(text.transform, text);
        }

        static ObjectivePanelController Objective()
        {
            foreach (var hud in HUD.readOnlyInstanceList)
            {
                var found = hud.GetComponentInChildren<ObjectivePanelController>();
                if (found) return found;
            }
            return null;
        }

        // A copy of the objective's own panel with the objectives taken out, so it has the same width, background and tilt.
        // LookingGlass makes its panel the same way.
        static void Dock()
        {
            // There is no HUD while a stage loads. The panel comes back with it.
            if (HUD.readOnlyInstanceList.Count == 0) { hudSeen = float.PositiveInfinity; return; }
            if (float.IsPositiveInfinity(hudSeen)) hudSeen = Time.unscaledTime;
            var objective = Objective();
            if (!objective) return;

            var strip = objective.transform.Find("StripContainer/ObjectiveStrip/Label");
            var stripText = strip ? strip.GetComponent<TextMeshProUGUI>() : null;
            var made = UnityEngine.Object.Instantiate(objective.gameObject, objective.transform.parent);
            made.name = "PartyDamagePanel";
            foreach (string extra in new[] { "StripContainer", "Minimap" })
            {
                var part = made.transform.Find(extra);
                if (part) UnityEngine.Object.DestroyImmediate(part.gameObject);
            }
            UnityEngine.Object.DestroyImmediate(made.GetComponent<ObjectivePanelController>());
            var setter = made.GetComponent<HudObjectiveTargetSetter>();
            if (setter) UnityEngine.Object.DestroyImmediate(setter);
            text = made.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!text) { UnityEngine.Object.Destroy(made); return; }
            var language = text.GetComponent<LanguageTextMeshController>();
            if (language) UnityEngine.Object.DestroyImmediate(language);

            root = made;
            hudSeen = float.PositiveInfinity;   // the next stage has a new HUD, and gets its own wait
            root.transform.SetAsLastSibling();
            text.gameObject.SetActive(true);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.enableWordWrapping = false;
            text.enableAutoSizing = false;
            text.color = Color.white;
            text.fontSize = stripText ? stripText.fontSize : 12f;
            textRoom = text.GetComponent<LayoutElement>();
            if (!textRoom) textRoom = text.gameObject.AddComponent<LayoutElement>();
        }

        static void Build()
        {
            root = new GameObject("PartyDamagePanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            UnityEngine.Object.DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            text = go.AddComponent<TextMeshProUGUI>();
            // Any font the game already loaded; the game's own HUD font if it is there.
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            var font = fonts.FirstOrDefault(f => f.name.IndexOf("Bomb", StringComparison.OrdinalIgnoreCase) >= 0)
                       ?? fonts.FirstOrDefault();
            if (font != null) text.font = font;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.color = Color.white;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(900f, 400f);
        }
    }
}
