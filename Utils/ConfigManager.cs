using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace DiscordHook.Utils;

enum DeliveryMode
{
    Webhook,
    Bot
}

class DiscordHookConfig
{
    public readonly ConfigEntry<bool> SendAsEmbed;
    public readonly ConfigEntry<DeliveryMode> DeliveryMode;
    public readonly ConfigEntry<string> WebhookUrl;
    public readonly ConfigEntry<string> WebhookUsername;
    public readonly ConfigEntry<string> WebhookAvatarUrl;
    public readonly ConfigEntry<string> WebhookImageUrl;
    public readonly ConfigEntry<string> BotChannelId;
    public DiscordHookConfig(ConfigFile cfg)
    {
        cfg.SaveOnConfigSet = false;

        SendAsEmbed = cfg.Bind(
            "Settings",
            "SendAsEmbed",
            false,
            new ConfigDescription("Whether to send this message as an embed.")
        );

        DeliveryMode = cfg.Bind(
            "Settings",
            "DeliveryMode",
            Utils.DeliveryMode.Webhook,
            new ConfigDescription("Send messages directly with Webhook or through the hosted Bot API.")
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
            "Webhook Bot",
            new ConfigDescription("The username that will be displayed when the webhook sends a message.")
        );

        WebhookAvatarUrl = cfg.Bind(
            "Settings",
            "WebhookAvatarUrl",
            "https://example.com/avatar.png",
            new ConfigDescription("The avatar URL that will be displayed when the webhook sends a message. Don't want an image? Just leave it blank and discord will give a random default.")
        );

        WebhookImageUrl = cfg.Bind(
            "Settings",
            "WebhookImageUrl",
            "https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/3241660/extras/00_title_repo.png?t=1740578354",
            new ConfigDescription("The image URL that will be displayed when the webhook sends a message. Don't want an image? Just leave it blank.")
        );

        BotChannelId = cfg.Bind(
            "Bot",
            "ChannelId",
            string.Empty,
            new ConfigDescription("Discord channel ID the bot should post to.")
        );

        ClearOrphanedEntries(cfg);
        cfg.Save();
        cfg.SaveOnConfigSet = true;
    }

    internal string? GetValidationError()
    {
        if (DeliveryMode.Value == Utils.DeliveryMode.Webhook)
        {
            var webhookUrl = WebhookUrl.Value;
            if (string.IsNullOrEmpty(webhookUrl) || !Uri.TryCreate(webhookUrl, UriKind.Absolute, out var uriResult) ||
                uriResult.Scheme != Uri.UriSchemeHttps || !webhookUrl.Contains("discord.com/api/webhooks/"))
            {
                return "Please set a valid WebhookUrl in the [Settings] config section.";
            }
        }
        else if (DeliveryMode.Value == Utils.DeliveryMode.Bot)
        {
            var channelId = BotChannelId.Value;
            if (string.IsNullOrWhiteSpace(channelId) || !IsDecimalId(channelId))
            {
                return "Bot delivery requires a numeric ChannelId in the [Bot] config section.";
            }
        }
        else
        {
            return "Invalid DeliveryMode in the config. Choose Webhook or Bot.";
        }
        return null;
    }

    private static bool IsDecimalId(string value)
    {
        foreach (char character in value)
        {
            if (character < '0' || character > '9') return false;
        }
        return true;
    }

    static void ClearOrphanedEntries(ConfigFile cfg)
    {
        PropertyInfo orphanedEntriesProp = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
        var orphanedEntries = (Dictionary<ConfigDefinition, string>)orphanedEntriesProp.GetValue(cfg);
        orphanedEntries.Clear();
    }
}