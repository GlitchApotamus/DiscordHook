using System;
using System.Collections;
using System.IO;
using BepInEx;
using DiscordHook.Utils;
using Newtonsoft.Json;
using UnityEngine;

namespace DiscordHook.Utils.Discord;

internal sealed class BotLink
{
    private static readonly string TokenPath = Path.Combine(Paths.ConfigPath, "glitchapotamus.discordhook.bot-token");
    private bool tokenLoaded;
    private string? token;

    internal bool IsLinking { get; private set; }

    internal string? Token
    {
        get
        {
            if (!tokenLoaded)
            {
                tokenLoaded = true;
                try
                {
                    if (File.Exists(TokenPath))
                    {
                        var storedToken = File.ReadAllText(TokenPath);
                        if (IsValidSecret(storedToken)) token = storedToken;
                        else DiscordHook.Logger.LogWarning("Stored bot token is invalid; account linking is required.");
                    }
                }
                catch (IOException e)
                {
                    DiscordHook.Logger.LogError($"Could not read the bot token: {e.Message}");
                }
                catch (UnauthorizedAccessException e)
                {
                    DiscordHook.Logger.LogError($"Could not read the bot token: {e.Message}");
                }
            }
            return token;
        }
    }

    internal void EnsureLinking()
    {
        if (Token != null || IsLinking) return;
        IsLinking = true;
        DiscordHook.Instance.StartCoroutine(Link());
    }

    internal void RejectToken(string rejectedToken)
    {
        if (Token != rejectedToken) return;
        token = null;
        try
        {
            if (File.Exists(TokenPath)) File.Delete(TokenPath);
        }
        catch (IOException e)
        {
            DiscordHook.Logger.LogError($"Could not remove the rejected bot token: {e.Message}");
        }
        catch (UnauthorizedAccessException e)
        {
            DiscordHook.Logger.LogError($"Could not remove the rejected bot token: {e.Message}");
        }
        DiscordHook.Logger.LogWarning("Bot token was rejected; link your Discord account again.");
        if (DiscordHook.BoundConfig?.DeliveryMode.Value == DeliveryMode.Bot &&
            DiscordHook.BoundConfig.GetValidationError() == null)
        {
            EnsureLinking();
        }
    }

    private IEnumerator Link()
    {
        try
        {
            var startTask = BotApiClient.PostAsync("/link/start", "{}");
            while (!startTask.IsCompleted) yield return null;
            if (startTask.IsFaulted)
            {
                DiscordHook.Logger.LogError($"Could not start Discord account linking: {startTask.Exception!.GetBaseException().Message}");
                yield break;
            }
            var start = startTask.Result;
            if (!start.IsSuccess)
            {
                DiscordHook.Logger.LogError($"Could not start Discord account linking (HTTP {start.StatusCode}).");
                yield break;
            }

            var link = ParseJson<LinkResponse>(start.Body);
            if (link == null || !IsValidVerificationUrl(link.VerificationUrl) ||
                !IsValidSecret(link.PollingToken) || link.ExpiresIn < 1 || link.ExpiresIn > 600 ||
                link.Interval < 1 || link.Interval > 30)
            {
                DiscordHook.Logger.LogError("Bot API returned an invalid account-linking response.");
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + link.ExpiresIn;
            DiscordHook.Logger.LogInfo("Opening the browser to link your Discord account.");
            Application.OpenURL(link.VerificationUrl!);
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return new WaitForSecondsRealtime(link.Interval);
                if (Time.realtimeSinceStartup >= deadline) break;

                var json = JsonConvert.SerializeObject(new { polling_token = link.PollingToken });
                var pollTask = BotApiClient.PostAsync("/link/poll", json);
                while (!pollTask.IsCompleted) yield return null;
                if (pollTask.IsFaulted)
                {
                    DiscordHook.Logger.LogError($"Discord account linking failed: {pollTask.Exception!.GetBaseException().Message}");
                    yield break;
                }
                var poll = pollTask.Result;
                if (!poll.IsSuccess)
                {
                    DiscordHook.Logger.LogError($"Discord account linking failed (HTTP {poll.StatusCode}).");
                    yield break;
                }

                var result = ParseJson<PollResponse>(poll.Body);
                if (result == null)
                {
                    DiscordHook.Logger.LogError("Discord account linking returned invalid JSON.");
                    yield break;
                }
                if (result.Status == "pending") continue;
                if (result.Status == "denied")
                {
                    DiscordHook.Logger.LogError("Discord account linking was denied by the API.");
                    yield break;
                }
                if (result.Status == "expired")
                {
                    DiscordHook.Logger.LogError("Discord account linking expired on the API.");
                    yield break;
                }
                if (result.Status != "authorized")
                {
                    DiscordHook.Logger.LogError("Discord account linking returned a missing or unsupported status.");
                    yield break;
                }
                if (string.IsNullOrEmpty(result.Token))
                {
                    DiscordHook.Logger.LogError("Discord account linking was authorized, but the API returned no token.");
                    yield break;
                }
                if (!IsValidSecret(result.Token))
                {
                    DiscordHook.Logger.LogError("Discord account linking was authorized, but the API returned a token in an invalid format.");
                    yield break;
                }

                try
                {
                    File.WriteAllText(TokenPath, result.Token!);
                }
                catch (IOException e)
                {
                    DiscordHook.Logger.LogError($"Could not save the bot token: {e.Message}");
                    yield break;
                }
                catch (UnauthorizedAccessException e)
                {
                    DiscordHook.Logger.LogError($"Could not save the bot token: {e.Message}");
                    yield break;
                }

                token = result.Token;
                tokenLoaded = true;
                DiscordHook.Logger.LogInfo("Discord account linked successfully.");
                yield break;
            }
            DiscordHook.Logger.LogError("Discord account linking expired. A later bot message will start a new link.");
        }
        finally
        {
            IsLinking = false;
        }
    }

    private static T? ParseJson<T>(string json) where T : class
    {
        try
        {
            return JsonConvert.DeserializeObject<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsValidVerificationUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host == "cc-haven.net" && uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo);

    private static bool IsValidSecret(string? value)
    {
        if (value == null || value.Length < 32 || value.Length > 256) return false;
        foreach (char character in value)
        {
            if (!((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') ||
                (character >= '0' && character <= '9') || character == '-' || character == '_')) return false;
        }
        return true;
    }

    private sealed class LinkResponse
    {
        [JsonProperty("verification_url")] public string? VerificationUrl { get; set; }
        [JsonProperty("polling_token")] public string? PollingToken { get; set; }
        [JsonProperty("expires_in")] public int ExpiresIn { get; set; }
        [JsonProperty("interval")] public int Interval { get; set; }
    }

    private sealed class PollResponse
    {
        [JsonProperty("status")] public string? Status { get; set; }
        [JsonProperty("token")] public string? Token { get; set; }
    }
}
