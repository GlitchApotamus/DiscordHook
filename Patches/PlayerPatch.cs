using DiscordHook.Utils.Discord;
using HarmonyLib;

namespace DiscordHook.Patches;

[HarmonyPatch(typeof(PlayerAvatar))]
public static class PlayerAvatarPatches
{
    [HarmonyPatch("PlayerDeathRPC")]
    [HarmonyPrefix]
    static void PlayerDeath_Prefix(PlayerAvatar __instance, out bool __state) => __state = __instance.deadSet;

    [HarmonyPatch("PlayerDeathRPC")]
    [HarmonyPostfix]
    static void PlayerDeath_Postfix(PlayerAvatar __instance, bool __state)
    {
        if (__state || !__instance.deadSet) return;
        string name = string.IsNullOrWhiteSpace(__instance.playerName) ? "A player" : __instance.playerName;
        string message = $"{name} has died.";
        new DiscordMessage().PostDiscordMessage(message, new DiscordEmbed
        {
            Description = message,
            Color = 16711680,
        });
    }

    [HarmonyPatch("ReviveRPC")]
    [HarmonyPrefix]
    static void PlayerRevive_Prefix(PlayerAvatar __instance, out bool __state) => __state = __instance.deadSet;

    [HarmonyPatch("ReviveRPC")]
    [HarmonyPostfix]
    static void PlayerRevive_Postfix(PlayerAvatar __instance, bool _revivedByTruck, bool __state)
    {
        if (!__state || __instance.deadSet) return;
        string name = string.IsNullOrWhiteSpace(__instance.playerName) ? "A player" : __instance.playerName;
        string message = _revivedByTruck ? $"{name} was revived by the truck." : $"{name} has been revived.";
        new DiscordMessage().PostDiscordMessage(message, new DiscordEmbed
        {
            Description = message,
            Color = 65280,
        });
    }
}


