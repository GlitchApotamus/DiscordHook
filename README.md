# Discord Hook  [![Github All Releases](https://img.shields.io/github/downloads/GlitchApotamus/DiscordHook/total.svg)]()

[![GitHub](https://img.shields.io/badge/GitHub-DiscordHook-brightgreen?style=for-the-badge&logo=GitHub)](https://github.com/GlitchApotamus/DiscordHook/)
[![Thunderstore Version](https://img.shields.io/thunderstore/v/GlitchApotamus/DiscordHook?style=for-the-badge&logo=thunderstore&logoColor=white)](https://thunderstore.io/c/repo/p/GlitchApotamus/DiscordHook/)
[![Thunderstore Downloads](https://img.shields.io/thunderstore/dt/GlitchApotamus/DiscordHook?style=for-the-badge&logo=thunderstore&logoColor=white)](https://thunderstore.io/c/repo/p/GlitchApotamus/DiscordHook/)

This mod sends messages to Discord during certain in-game events directly through a Discord webhook. If you want more features, just open an issue or see my channel in the Discord below.

When a run transitions to a numbered gameplay level, the mod announces the level number and destination name when available. Shop transitions include the ordinal of the completed level (for example, "first shop" after level 1); disposal arena transitions are also announced. Menus and game-over transitions are not announced. Player deaths and successful revivals are also announced. Each installed client sends its own notifications, so clients configured for the same channel may post duplicates.

See the [roadmap](ROADMAP.md) for current features and planned extraction tracking.

## Prerequisites

This version targets the Steam game version that uses `SteamLobbyManager` and `Platforms.PlatformManager`. Older versions using `SteamManager` are not supported by these patches.

## Configuration

Launch the game once to generate the config in `BepInEx/config`. In `[Settings]`, set `WebhookUrl` to your Discord webhook URL and optionally customize `WebhookUsername` and WebhookAvatarUrl. `SendAsEmbed` controls whether messages are sent as embeds in webhook mode (default: `false`).

This mod is intentionally webhook-only to comply with Thunderstore rules for Discord webhook-based mods.

> [!IMPORTANT]
> If you use a mod manager like Gale, you can change the .cfg settings in the launcher itself.\
> In order for the .cfg file to appear, you must launch the game once after installing the mod!

## Publishing

Release builds publish to Thunderstore using the local `.tcli-auth` file. Add your Thunderstore token there and keep it out of source control. The repo includes `.tcli-auth.example` as a template with the placeholder `replace_me`.

```text
.tcli-auth
```

Create a service account under your Thunderstore team's settings if you need a new token. The build checks that the file contains a non-empty token value, but it does not validate that the token is otherwise correct. Do not commit or share the token.

## Any Problems?

**If you need help, or it doesn't work the right way, feel free to contact me in the [R.E.P.O. Modding Discord](https://discord.com/channels/1344557689979670578/1360386549996458227) or create an issue on [GitHub](https://github.com/GlitchApotamus/DiscordHook/issues).**

# Credits

- [LinkedIn's plugin templates](https://github.com/linkoid/Repo.Sdks/tree/main/Plugin.Templates#readme) for making it easy to scaffold a plugin
- [LucydDemon's DisableItemsInShop Mod](https://github.com/lucyd-dev/DisableItemsInShop/) for mod structure inspiration