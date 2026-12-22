// Your Steam friends: which of them are your default ones, how each is doing, and inviting them.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using RoR2;
using Steam = Facepunch.Steamworks.Client;

namespace QuickLobby
{
    enum FriendState { InLobby, InGame, Online, Offline }

    class Friend
    {
        public ulong Id;
        public string Name;
        public FriendState State;
        public bool Invited;        // only after InviteDefaults: false for one Steam wouldn't send to, or who wasn't asked
    }

    static class Friends
    {
        static ConfigEntry<string> saved;
        static readonly List<ulong> chosen = new List<ulong>();

        public static void Load(ConfigFile file)
        {
            saved = file.Bind("Invite Default", "Default Friends", "", "The Steam IDs of the friends Invite Default invites, separated by commas. Default Friends in the lobby writes this.");
            foreach (var part in saved.Value.Split(','))
            {
                ulong id;
                if (ulong.TryParse(part.Trim(), out id) && !chosen.Contains(id)) chosen.Add(id);
            }
        }

        // With crossplay on, the lobby is Epic's, which Steam can't invite anyone to.
        public static bool CanInvite
        {
            get
            {
                var lobby = PlatformSystems.lobbyManager as SteamworksLobbyManager;
                return lobby != null && lobby.isInLobby && Steam.Instance != null;
            }
        }

        public static int Count { get { return chosen.Count; } }

        public static bool IsDefault(ulong id) { return chosen.Contains(id); }

        public static void SetDefault(ulong id, bool on)
        {
            chosen.Remove(id);
            if (on) chosen.Add(id);
            saved.Value = string.Join(",", chosen.Select(c => c.ToString()).ToArray());
        }

        // Your default friends first, then whoever is around, then by name.
        public static List<Friend> All()
        {
            var steam = Steam.Instance;
            steam.Friends.Refresh();
            return steam.Friends.AllFriends
                .Select(f => new Friend
                {
                    Id = f.Id,
                    Name = f.Name,
                    State = steam.Lobby.UserIsInCurrentLobby(f.Id) ? FriendState.InLobby
                        : f.IsPlayingThisGame ? FriendState.InGame
                        : f.IsOnline ? FriendState.Online : FriendState.Offline
                })
                .OrderBy(f => IsDefault(f.Id) ? 0 : 1).ThenBy(f => f.State).ThenBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        // Invites the default friends who are online and not here yet, and returns all of them. One who is offline is left out,
        // because the invite would sit in their chat and point at a lobby that is gone by the time they read it.
        public static List<Friend> InviteDefaults()
        {
            var friends = All().Where(f => IsDefault(f.Id)).ToList();
            foreach (var f in friends)
                if (f.State == FriendState.InGame || f.State == FriendState.Online) f.Invited = Steam.Instance.Lobby.InviteUserToLobby(f.Id);
            // Numbers only: players post this log in public.
            Plugin.Log.LogInfo("Invite Default: " + friends.Count(f => f.Invited) + " invited of " + chosen.Count + ", " +
                friends.Count(f => f.State == FriendState.Offline) + " offline, " + friends.Count(f => f.State == FriendState.InLobby) + " already here.");
            return friends;
        }
    }
}
