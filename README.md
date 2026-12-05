# Discord Hook  [![Github All Releases](https://img.shields.io/github/downloads/GlitchApotamus/DiscordHook/total.svg)]()

[![GitHub](https://img.shields.io/badge/GitHub-DiscordHook-brightgreen?style=for-the-badge&logo=GitHub)](https://github.com/GlitchApotamus/DiscordHook/)
[![Thunderstore Version](https://img.shields.io/thunderstore/v/GlitchApotamus/DiscordHook?style=for-the-badge&logo=thunderstore&logoColor=white)](https://thunderstore.io/c/repo/p/GlitchApotamus/DiscordHook/)
[![Thunderstore Downloads](https://img.shields.io/thunderstore/dt/GlitchApotamus/DiscordHook?style=for-the-badge&logo=thunderstore&logoColor=white)](https://thunderstore.io/c/repo/p/GlitchApotamus/DiscordHook/)

This mod sends messages to Discord during certain in-game events, either directly through a webhook or through a hosted bot API. If you want more features, just open an issue or see my channel in the Discord below.

When a run transitions to a numbered gameplay level, the mod announces the level number and destination name when available. Shop transitions include the ordinal of the completed level (for example, "first shop" after level 1); disposal arena transitions are also announced. Menus and game-over transitions are not announced. Player deaths and successful revivals are also announced. Each installed client sends its own notifications, so clients configured for the same channel may post duplicates.

See the [roadmap](ROADMAP.md) for current features and planned extraction tracking.
A user guide is being developed at the [Discord Hook wiki](https://cc-haven.net/discord-hook/wiki).

This mod does have a minor incompatibility with Serverlist mod that I will not make adjustments for.
If you like my mod, I would very appreciate if u leave a like 💜

## Prerequisites

This version targets the Steam game version that uses `SteamLobbyManager` and `Platforms.PlatformManager`. Older versions using `SteamManager` are not supported by these patches.

## Configuration

Launch the game once to generate the config in `BepInEx/config`. In `[Settings]`, set `DeliveryMode` to `Webhook` (default) or `Bot`. `SendAsEmbed` controls whether messages are sent as embeds in either mode (default: `false`).

- **Webhook:** Set `WebhookUrl` to your Discord webhook URL. `WebhookUsername` and `WebhookAvatarUrl` customize its appearance.
- **Bot:** Set `[Bot]` `ChannelId` to the numeric Discord channel ID. The first time you use bot mode, complete the Discord account-linking page opened in your browser. The hosted service must be set up separately before this works. The webhook username and avatar settings do not apply to bot messages.

The API address is built into the mod, but is not secret: it can be discovered from the mod or network traffic. The server issues the token after account linking; the mod saves it as plaintext in `BepInEx/config/glitchapotamus.discordhook.bot-token`. Do not share this file. The server must authenticate requests, authorize the requested channel, and protect itself against abuse.

If the server rejects the token with HTTP 401, the mod removes the local token and opens the linking flow again. The failed message is not retried. Editing a local token cannot itself revoke the original server-side token; revocation must be handled by the service.

### Bot API contract

The server is not implemented in this repository. The mod uses the hardcoded HTTPS base URL `https://cc-haven.net/discord-hook/api`. Bot API requests use Windows WinHTTP with certificate validation, are JSON POSTs, reject redirects, and use 15-second network operation timeouts. Webhook delivery still uses Unity networking. The TypeScript service needs to implement:

1. **`POST /link/start`** with `{}`. Return HTTP 200 and JSON:
   ```json
   {
     "verification_url": "https://cc-haven.net/link/example",
     "polling_token": "a-server-generated-base64url-secret",
     "expires_in": 300,
     "interval": 3
   }
   ```
   `verification_url` must be HTTPS on `cc-haven.net` using the default port. It should contain a separate, unpredictable, single-use link-session identifier; it must not contain the polling token. `polling_token` must be a cryptographically random base64url secret (letters, digits, `-`, `_`, no padding), 32-256 characters. `expires_in` is 1-600 seconds and `interval` is 1-30 seconds. The sample secret is illustrative, not a valid token.
2. The browser page authenticates the user with Discord OAuth and asks for explicit confirmation to link. Bind the confirmed Discord account to the link session. Implement OAuth state and callback validation, expiration, and CSRF protection.
3. **`POST /link/poll`** with `{"polling_token":"..."}`. Until confirmed, return HTTP 200 and `{"status":"pending"}`. Once confirmed, return HTTP 200 and `{"status":"authorized","token":"..."}` exactly once. The issued token must also be a cryptographically random base64url secret of 32-256 characters, distinct from both link-session secrets. Expired or denied sessions may return `{"status":"expired"}`, `{"status":"denied"}`, or a non-2xx error. Enforce expiry, single use, secure storage, and rate limits server-side. The mod must be the client that consumes the authorized response; do not poll the same session manually or from the browser.
4. **`POST /messages`** with `Authorization: Bearer <token>` and the JSON body:

```json
{
  "channel_id": "123456789012345678",
  "content": "Player has started playing REPO!",
  "embeds": null
}
```

In embed mode, `content` is an empty string and `embeds` is an array containing one Discord-style embed. Otherwise `embeds` is `null`. The channel ID is a string to avoid JavaScript number precision loss. Validate the token and authorize the linked account for the requested channel on every message; return HTTP 401 for an invalid or revoked token and HTTP 403 for a disallowed channel. Return a 2xx status only when the message is accepted. Do not log tokens or sensitive linking URLs. Delivery failures are logged in the game log; there is no automatic retry. Messages generated while linking wait for it to complete; if linking fails or expires, they are not sent.

> [!IMPORTANT]
> If you use a mod manager like Gale, you can change the .cfg settings in the launcher itself.\
>  In order for the .cfg file to appear, you must launch the game once after installing the mod!

## Any Problems?

**If you need help, or it doesn't work the right way, feel free to contact me in the [R.E.P.O. Modding Discord](https://discord.com/channels/1344557689979670578/1360386549996458227) or create an issue on [GitHub](https://github.com/GlitchApotamus/DiscordHook/issues).**

# Credits

- [LinkedIn's plugin templates](https://github.com/linkoid/Repo.Sdks/tree/main/Plugin.Templates#readme) for making it easy to scaffold a plugin
- [LucydDemon's DisableItemsInShop Mod](https://github.com/lucyd-dev/DisableItemsInShop/) for mod structure inspiration