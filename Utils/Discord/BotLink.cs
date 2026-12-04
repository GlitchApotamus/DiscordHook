using System;
using System.Collections;
using System.IO;
using System.Text;
using BepInEx;
using DiscordHook.Utils;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace DiscordHook.Utils.Discord;

internal sealed class BotLink
{
    internal const string ApiBaseUrl = "https://cc-haven.net/api/discord-hook";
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
            using var start = CreateRequest("/link/start", "{}");
            yield return start.SendWebRequest();
            if (!IsSuccessful(start))
            {
                DiscordHook.Logger.LogError($"Could not start Discord account linking (HTTP {start.responseCode}): {start.error}");
                yield break;
            }

            var link = ParseJson<LinkResponse>(start.downloadHandler.text);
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
                using var poll = CreateRequest("/link/poll", json);
                yield return poll.SendWebRequest();
                if (!IsSuccessful(poll))
                {
                    DiscordHook.Logger.LogError($"Discord account linking failed (HTTP {poll.responseCode}): {poll.error}");
                    yield break;
                }

                var result = ParseJson<PollResponse>(poll.downloadHandler.text);
                if (result?.Status == "pending") continue;
                if (result?.Status != "authorized" || !IsValidSecret(result.Token))
                {
                    DiscordHook.Logger.LogError("Discord account linking was denied or returned an invalid response.");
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

    private static UnityWebRequest CreateRequest(string path, string json)
    {
        var request = new UnityWebRequest(ApiBaseUrl + path, "POST")
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
            downloadHandler = new DownloadHandlerBuffer(),
            redirectLimit = 0,
            timeout = 15
        };
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
    }

    private static bool IsSuccessful(UnityWebRequest request) =>
        request.result == UnityWebRequest.Result.Success && request.responseCode >= 200 && request.responseCode < 300;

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
