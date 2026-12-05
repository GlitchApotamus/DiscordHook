using HarmonyLib;
using UnityEngine;

namespace DiscordHook.Patches;

[HarmonyPatch(typeof(PlayerAvatar))]
public static class PlayerAvatarPatches
{
    [HarmonyPatch("PlayerDeathRPC")]
    [HarmonyPrefix]
    static void PlayerDeath_Prefix(PlayerAvatar __instance) => Debug.Log($"Player {__instance.playerName} is about to die.");
    
    [HarmonyPatch("PlayerDeathRPC")]
    [HarmonyPostfix]
    static void PlayerDeath_Postfix(PlayerAvatar __instance) => Debug.Log($"Player {__instance.playerName} has died.");

    [HarmonyPatch("ReviveRPC")]
    [HarmonyPrefix]
    static void PlayerRevive_Prefix(PlayerAvatar __instance) => Debug.Log($"Player {__instance.playerName} is about to be revived.");
    
    [HarmonyPatch("ReviveRPC")]
    [HarmonyPostfix]
    static void PlayerRevive_Postfix(PlayerAvatar __instance) => Debug.Log($"Player {__instance.playerName} has been revived.");

}


