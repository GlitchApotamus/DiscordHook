using BepInEx;
using BepInEx.Logging;
using DiscordHook.Utils;
using DiscordHook.Utils.Discord;
using HarmonyLib;
using System;
using UnityEngine;

namespace DiscordHook;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(REPOLib.MyPluginInfo.PLUGIN_GUID, BepInDependency.DependencyFlags.HardDependency)]
internal sealed class DiscordHook : BaseUnityPlugin
{
    internal static DiscordHook Instance { get; private set; } = null!;
    internal new static ManualLogSource Logger => Instance._logger;
    private ManualLogSource _logger => base.Logger;
    internal Harmony? Harmony { get; set; }
    internal static DiscordHookConfig? BoundConfig { get; private set; }
    private bool _webhookValidationNotified;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        BoundConfig = new DiscordHookConfig(base.Config);
        BoundConfig.WebhookUrl.SettingChanged += (_, _) => HandleWebhookConfigChanged();

        this.gameObject.transform.parent = null;
        this.gameObject.hideFlags = HideFlags.HideAndDontSave;
        Patch();
        HandleWebhookConfigChanged();
        Logger.LogInfo($"{MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION} has loaded!");
    }

    private void HandleWebhookConfigChanged()
    {
        if (BoundConfig == null)
        {
            return;
        }

        var validationError = BoundConfig.GetValidationError();
        if (validationError != null)
        {
            _webhookValidationNotified = false;
            Logger.LogWarning($"{validationError}{Environment.NewLine}You can find the config file in the BepInEx/config folder.{Environment.NewLine}Waiting for a valid WebhookUrl before sending notifications.");
            return;
        }

        if (_webhookValidationNotified)
        {
            return;
        }

        _webhookValidationNotified = true;
        Logger.LogInfo("Webhook URL is valid. Sending a confirmation message.");
        new DiscordMessage().PostDiscordMessage(
            message: "Discord Hook is configured and ready!",
            embed: new DiscordEmbed
            {
                Description = "Discord Hook is configured and ready!",
                Color = 65280,
            });
    }

    internal void Patch()
    {
        if (Harmony == null)
        {
            Harmony val = new Harmony(MyPluginInfo.PLUGIN_GUID);
            Harmony val2 = val;
            Harmony = val;
        }
        Harmony.PatchAll();
    }
    internal void Unpatch()
    {
        Harmony? harmony = Harmony;
        if (harmony != null)
        {
            harmony.UnpatchSelf();
        }
    }
    private void Update()
    {

    }
    private void OnDestroy()
    {
        Unpatch();
        Logger.LogInfo($"{MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION} has been unloaded!");
    }

    
}



