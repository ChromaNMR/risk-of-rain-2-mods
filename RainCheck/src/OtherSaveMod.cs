// Shares a game with the other save mods. They keep their saves in their own folders, so the only clash is two mods restoring
// a save into the same run, which can add items and experience twice. This asks the other mod whether it is loading a save,
// and RainCheck leaves that run alone if it is: whichever Load the player used wins. A mod that can no longer be asked, such
// as after an update renames something, turns RainCheck's saving and loading off instead of guessing.
// RainCheck steps aside rather than stopping the other mod, because Thunderstore's rules leave that choice to the player.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace RainCheck
{
    static class OtherSaveMod
    {
        public const string ProperSave = "com.KingEnderBrine.ProperSave";
        public const string CheepSave = "user.cheepsave";

        class Other
        {
            public string Name;
            public Func<bool> Loading;
        }

        static readonly List<Other> others = new List<Other>();

        // The first one found, for text. Null when RainCheck is the only save mod.
        public static string Name { get; private set; }
        public static bool Installed { get { return Name != null; } }

        // The mod that could not be asked, or null. While set, RainCheck neither saves nor loads.
        public static string BlockedBy { get; private set; }
        public static bool Blocked { get { return BlockedBy != null; } }

        public static string Why
        {
            get { return "This version of RainCheck can't work beside this version of " + BlockedBy + ", so its saving and loading are off. Update both, or remove one."; }
        }

        // Once, at startup. The soft dependencies on Plugin make sure these have loaded by then.
        public static void Find()
        {
            Add(ProperSave, "ProperSave", AskProperSave);
            Add(CheepSave, "CheepSave", AskCheepSave);
        }

        static void Add(string guid, string name, Func<Func<bool>> ask)
        {
            if (!Chainloader.PluginInfos.ContainsKey(guid)) return;
            if (Name == null) Name = name;
            try
            {
                others.Add(new Other { Name = name, Loading = ask() });
                Plugin.Log.LogInfo(name + " is installed. Whichever mod's save the player loads is used.");
            }
            catch (Exception e) { Block(name, e); }
        }

        static void Block(string name, Exception e)
        {
            BlockedBy = name;
            Plugin.Log.LogWarning(Why + " " + e.Message);
        }

        // The name of the mod that is loading a save into the run about to start, or null.
        public static string LoadingNow()
        {
            foreach (var other in others)
            {
                try { if (other.Loading()) return other.Name; }
                catch (Exception e)
                {
                    others.Remove(other);
                    Block(other.Name, e);
                    return other.Name;      // not known, so this run is left alone
                }
            }
            return null;
        }

        // ProperSave's own public flag: on from the press of its Load button until everything is restored.
        static Func<bool> AskProperSave()
        {
            var loading = Need(AccessTools.PropertyGetter(Need(AccessTools.TypeByName("ProperSave.Loading"), "Loading"), "IsLoading"), "Loading.IsLoading");
            return (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), loading);
        }

        // CheepSave's save is picked in the lobby (Session). As the run starts it moves to restoring.
        static Func<bool> AskCheepSave()
        {
            var loader = Need(AccessTools.TypeByName("CheepSave.Loader"), "Loader");
            var session = Need(AccessTools.PropertyGetter(loader, "Session"), "Loader.Session");
            var restoring = Need(AccessTools.Field(loader, "restoring"), "Loader.restoring");
            return () => session.Invoke(null, null) != null || restoring.GetValue(null) != null;
        }

        static T Need<T>(T found, string what) where T : class
        {
            if (found == null) throw new MissingMemberException("Not found: " + what);
            return found;
        }
    }
}
