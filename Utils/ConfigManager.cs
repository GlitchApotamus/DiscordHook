using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace DiscordHook.Utils;

class DiscordHookConfig
{
    public readonly ConfigEntry<bool> SendAsEmbed;
    public readonly ConfigEntry<string> WebhookUrl;
    public readonly ConfigEntry<string> WebhookUsername;
    public readonly ConfigEntry<string> WebhookAvatarUrl;

    public bool IsReady => GetValidationError() == null;
    public DiscordHookConfig(ConfigFile cfg)
    {
        cfg.SaveOnConfigSet = false;

        SendAsEmbed = cfg.Bind(
            "Settings",
            "SendAsEmbed",
            false,
            new ConfigDescription("Whether to send this message as an embed.")
        );

        WebhookUrl = cfg.Bind(
            "Settings",
            "WebhookUrl",
            string.Empty,
            new ConfigDescription("Where to send content to in discord. Should look like this: https://discord.com/api/webhooks/1349793699168518255/WLPhkQcHHH0DoFfVpmL-feS4TsfnfgiChEMJMWOXnVnfPtJgN8-mq7-dvx")
        );

        WebhookUsername = cfg.Bind(
            "Settings",
            "WebhookUsername",
            "Discord Hook",
            new ConfigDescription("The username that will be displayed when the webhook sends a message.")
        );

        WebhookAvatarUrl = cfg.Bind(
            "Settings",
            "WebhookAvatarUrl",
            "https://example.com/avatar.png",
            new ConfigDescription("The avatar URL that will be displayed when the webhook sends a message. Don't want an image? Just leave it blank and discord will give a random default.")
        );

        ClearOrphanedEntries(cfg);
        cfg.Save();
        cfg.SaveOnConfigSet = true;
    }

    internal string? GetValidationError()
    {
        var webhookUrl = WebhookUrl.Value;
        if (string.IsNullOrEmpty(webhookUrl) || !Uri.TryCreate(webhookUrl, UriKind.Absolute, out var uriResult) ||
            uriResult.Scheme != Uri.UriSchemeHttps || !webhookUrl.Contains("discord.com/api/webhooks/"))
        {
            return "Please set a valid WebhookUrl in the [Settings] config section.";
        }

        return null;
    }

    static void ClearOrphanedEntries(ConfigFile cfg)
    {
        PropertyInfo orphanedEntriesProp = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
        var orphanedEntries = (Dictionary<ConfigDefinition, string>)orphanedEntriesProp.GetValue(cfg);
        orphanedEntries.Clear();
    }
}