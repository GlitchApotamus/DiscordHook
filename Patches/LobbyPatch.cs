using DiscordHook.Utils.Discord;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;

namespace DiscordHook.Patches;

[HarmonyPatch]
public class SteamLobbyManagerPatches
{
    private static bool awakeCalled = false;
    private static string GetLobbyLink(SteamId lobbyId, SteamId ownerId)
    {
        var gameId = SteamClient.AppId;
        return $" https://linkoid.github.io/steamuri/{gameId}/{lobbyId}/{ownerId}";
    }


    [HarmonyPostfix]
    [HarmonyPatch("Platforms.PlatformManager, Assembly-CSharp", "Awake")]
    public static void OnPlatformAwake()
    {
        if (!awakeCalled)
        {
            if (!SteamClient.IsValid)
            {
                DiscordHook.Logger.LogWarning("Steam is not initialized; the game-start notification was not sent.");
                return;
            }
            new DiscordMessage().PostDiscordMessage(message: $"{SteamClient.Name} has started playing REPO!",
                embed: new DiscordEmbed
                {
                    Description = $"{SteamClient.Name} has started playing REPO!",
                    Color = 65280,
                });
            awakeCalled = true;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "LockLobby")]
    public static void OnLobbyLocked()
    {
        new DiscordMessage().PostDiscordMessage(message: $"The lobby is now locked.", embed: new DiscordEmbed
        {
            Description = "The lobby is now locked.",
            Color = 16711680,
        });
    }

    [HarmonyPostfix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "UnlockLobby")]
    public static void OnLobbyUnlocked(Lobby ___currentLobby)
    {
        var lobby = ___currentLobby;
        var owner = lobby.Owner;
        string message = $"[{owner.Name}'s Lobby]({GetLobbyLink(lobby.Id, owner.Id)}) is now open.";
        if (RunManager.instance != null)
        {
            message += $" We will be moving to level number {RunManager.instance.levelsCompleted + 1}!";
        }
        new DiscordMessage().PostDiscordMessage(message: message,
            embed: new DiscordEmbed
            {
                Description = message,
                Color = 65280,
            });
    }

    [HarmonyPostfix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "OnLobbyMemberJoined")]
    public static void OnLobbyJoined(Lobby _lobby, Friend _friend)
    {
        var lobby = _lobby;
        var friend = _friend;
        if (friend.Name == lobby.Owner.Name) return;
        new DiscordMessage().PostDiscordMessage(message: $"{friend.Name} has joined {lobby.Owner.Name}'s lobby. Lobby count: {lobby.MemberCount}/{lobby.MaxMembers}", embed: new DiscordEmbed
        {
            Description = $"{friend.Name} has joined {lobby.Owner.Name}'s lobby. Lobby count: {lobby.MemberCount}/{lobby.MaxMembers}",
            Color = 65280,
        });
    }

    [HarmonyPostfix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "OnLobbyMemberLeft")]
    public static void OnLobbyLeft(Lobby _lobby, Friend _friend)
    {
        var lobby = _lobby;
        var friend = _friend;
        if (friend.Name == lobby.Owner.Name) return;
        new DiscordMessage().PostDiscordMessage(message: $"{friend.Name} has left {lobby.Owner.Name}'s Lobby. Lobby count: {lobby.MemberCount}/{lobby.MaxMembers}", embed: new DiscordEmbed
        {
            Description = $"{friend.Name} has left {lobby.Owner.Name}'s Lobby. Lobby count: {lobby.MemberCount}/{lobby.MaxMembers}",
            Color = 16711680,
        });
    }

    [HarmonyPrefix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "LeaveLobby")]
    public static void OnLeaveLobby(Lobby ___currentLobby)
    {
        var lobby = ___currentLobby;
        if (!SteamClient.IsValid || (ulong)lobby.Id == 0) return;
        var owner = lobby.Owner;
        if (SteamClient.SteamId == owner.Id)
        {
            new DiscordMessage().PostDiscordMessage(message: $"{SteamClient.Name} has closed their lobby.", embed: new DiscordEmbed
            {
                Description = $"{SteamClient.Name} has closed their lobby.",
                Color = 16711680,
            });
            return;
        }
        new DiscordMessage().PostDiscordMessage(message: $"{SteamClient.Name} has left {owner.Name}'s Lobby.", embed: new DiscordEmbed
        {
            Description = $"{SteamClient.Name} has left {owner.Name}'s Lobby.",
            Color = 16711680,
        });
    }

    [HarmonyPostfix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "OnLobbyEntered")]
    public static void OnJoinLobby(Lobby _lobby)
    {
        var lobby = _lobby;
        if (lobby.Owner.Name == SteamClient.Name) return;
        new DiscordMessage().PostDiscordMessage(message: $"{SteamClient.Name} has joined {lobby.Owner.Name}'s lobby.", embed: new DiscordEmbed
        {
            Description = $"{SteamClient.Name} has joined {lobby.Owner.Name}'s lobby.",
            Color = 65280,
        });
    }

    [HarmonyPostfix]
    [HarmonyPatch("SteamLobbyManager, Assembly-CSharp", "HostLobby")]
    public static void OnHostLobby()
    {
        new DiscordMessage().PostDiscordMessage(message: $"{SteamClient.Name} is now hosting a lobby, please stand by for the invite link....", embed: new DiscordEmbed
        {
            Description = $"{SteamClient.Name} is now hosting a lobby, please stand by for the invite link....",
            Color = 65280,
        });
    }

}
