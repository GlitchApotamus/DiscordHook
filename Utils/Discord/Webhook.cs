using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;
using System.Text;
using DiscordHook.Utils;

namespace DiscordHook.Utils.Discord;
public class DiscordWebhook : MonoBehaviour
{

    public IEnumerator SendWebhook(IDiscordWebhook webhook)
    {
        if (string.IsNullOrEmpty(webhook.Message) && webhook.Embed == null)
        {
            Debug.LogError("Error: Either a message or an embed must be provided.");
            yield break;
        }

        if (webhook.Embed != null)
        {
            webhook.Embed.Image ??= new EmbedImage();

            webhook.Embed.Image.Url = webhook.ImageUrl;
        }

        var config = DiscordHook.BoundConfig!;
        var validationError = config.GetValidationError();
        if (validationError != null)
        {
            Debug.LogError($"Discord Hook configuration error: {validationError}");
            yield break;
        }
        bool useBot = config.DeliveryMode.Value == DeliveryMode.Bot;
        string? token = null;
        if (useBot)
        {
            var link = DiscordHook.Instance.BotLink;
            link.EnsureLinking();
            while (link.IsLinking) yield return null;
            token = link.Token;
            if (token == null)
            {
                Debug.LogError("Discord Hook bot message was not sent because account linking failed.");
                yield break;
            }
            if (config.DeliveryMode.Value != DeliveryMode.Bot || config.GetValidationError() != null)
            {
                Debug.LogError("Discord Hook bot message was not sent because the configuration changed while linking.");
                yield break;
            }
        }
        object payload = useBot
            ? new
            {
                channel_id = config.BotChannelId.Value,
                content = webhook.Message,
                embeds = webhook.Embed != null ? new[] { webhook.Embed } : null
            }
            : new
            {
                username = webhook.Username,
                avatar_url = webhook.AvatarUrl,
                content = webhook.Message,
                embeds = webhook.Embed != null ? new[] { webhook.Embed } : null
            };

        var jsonPayload = JsonConvert.SerializeObject(payload, Formatting.Indented);
        if (useBot)
        {
            var task = BotApiClient.PostAsync("/messages", jsonPayload, token);
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                Debug.LogError($"Discord Hook bot API request failed: {task.Exception!.GetBaseException().Message}");
                yield break;
            }
            var result = task.Result;
            if (!result.IsSuccess)
            {
                Debug.LogError($"Discord Hook bot API request failed (HTTP {result.StatusCode}).");
                if (result.StatusCode == 401) DiscordHook.Instance.BotLink.RejectToken(token!);
            }
            yield break;
        }

        byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonPayload);

        using UnityWebRequest request = new(config.WebhookUrl.Value, "POST");
        request.uploadHandler = new UploadHandlerRaw(jsonBytes);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"Discord Hook Error: {request.downloadHandler.text}");
        }
    }
    public class IDiscordWebhook
    {
        public string? Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; } = string.Empty;
        public DiscordEmbed? Embed { get; set; } = null!;
        public string? Message { get; set; } = string.Empty;
        public string? ImageUrl { get; set; } = string.Empty;
    }
}
