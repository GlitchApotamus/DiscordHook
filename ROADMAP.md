# Discord Hook roadmap

This roadmap describes the current code and possible future work, not a release schedule.

## Implemented

- [x] Load as a BepInEx plugin, bind configuration, and apply Harmony patches.
- [x] Send Discord messages as plain text or embeds, with configurable webhook username and avatar.
- [x] Select direct Discord webhook delivery (the default) or a hosted bot API. Bot mode sends an HTTPS POST with a channel ID, a bearer token, and a Discord-style message payload; the API itself is not part of this repository.
- [x] Provide the mod side of browser-based Discord account linking, token storage, and relinking after a token is rejected. This requires the future hosted service.
- [x] Validate the selected delivery configuration and log request failures. Bot requests do not follow redirects or retry automatically.
- [x] Send notifications for starting the game, hosting a lobby, locking and unlocking it, members joining and leaving, and the local player leaving or closing a lobby.
- [x] Include a Steam lobby join link and, when available, the next level number when a lobby is unlocked.
- [x] Announce transitions to numbered gameplay levels, shops, and the disposal arena in either delivery mode.
- [x] Send notifications for player deaths and successful revivals.
- [x] Provide Thunderstore packaging configuration and release/version scripts.

### Partial work and limitations

- Player deaths and revives are not counted by the tracker. The tracker is a stub: its death, revive, and kill increment methods only log their current values; its damage methods update counters, but no gameplay hooks use them.
- Valuable placement, player attribution, pad extraction totals, and level totals are not implemented.
- Crash notifications are unavailable: the current Steam lobby manager no longer has the old destruction hook, and a process crash cannot reliably send a message from the crashed process.
- The hosted bot and its API still need to be developed and deployed. See the [bot API contract](README.md#bot-api-contract).
- The README notes a minor incompatibility with the Serverlist mod.

## Phase 1: Verify game events and tracking rules

- [ ] Investigate the current game APIs and multiplayer behavior for valuable pickup, release, pad entry/removal, extraction, and level transitions. Identify which events and values are authoritative before choosing patches.
- [ ] Define how to identify a run, level, pad, valuable, and player for the lifetime of a level, including repeated extractions from the same pad.
- [ ] Agree on attribution rules for shared carrying, thrown or moved items, items already on a pad, disconnects, and items whose placer cannot be determined. Record unknown attribution rather than guessing.
- [ ] Define which in-game value counts as money extracted, including damaged valuables and any game-applied adjustments. Confirm how failed or interrupted extractions and incomplete levels should be reported.
- [ ] Decide which client is responsible for tracking and publishing in multiplayer, and verify how it observes other players' actions. Avoid duplicate reports when multiple players have the mod.

**Milestone:** Document the observed game hooks, attribution rules, and authoritative value source, and verify them in multiplayer.

## Phase 2: Track valuables and pad totals

- [ ] Create per-level tracking state for each pad and each valuable: identity, name, placer or unknown, and the relevant value at extraction.
- [ ] Track placement, removal, movement between pads, and re-placement according to the agreed rules. Keep placement separate from a confirmed extraction.
- [ ] On confirmed extraction, record the valuables and money actually extracted for that pad. Accumulate repeated extractions without counting the same extraction twice.
- [ ] Sum all confirmed pad totals into the level total; retain unattributed valuables in the money totals.
- [ ] Finalize and reset state at the correct level/run boundaries. Handle zero-value pads, failed extractions, disconnects, and interrupted levels without treating unconfirmed items as extracted.
- [ ] Add focused tests for attribution, value changes, removal and re-placement, repeated extractions, duplicate events, multiple pads, and level reset. Validate totals against the game in solo and multiplayer sessions.

**Milestone:** For every completed level, each pad has an accurate extraction total and item list, and the level total equals the sum of confirmed pad totals.

## Phase 3: Report extraction results

- [ ] Add a readable per-pad summary listing extracted valuables, their values and attributed players, followed by the pad total.
- [ ] Add an end-of-level summary containing each pad total and the overall level total. Distinguish incomplete or interrupted results from completed levels.
- [ ] Support both plain-text and embed output in webhook and bot modes. Handle Discord message/embed size limits without losing totals.
- [ ] Add configuration for extraction reporting and document the expected output, privacy implications, and multiplayer installation requirements.
- [ ] Test both delivery modes and message formats, including long item lists and unknown placers.

**Milestone:** Players can see who placed extracted valuables and compare each pad's earnings with the level total in Discord.

## Phase 4: Hosted bot and API

- [ ] Implement and deploy the TypeScript service separately on the owner's server at the hardcoded base URL.
- [ ] Implement the documented linking and message POST contracts, authenticate server-issued per-user tokens, authorize the requested channel, and post using the Discord bot's permissions.
- [ ] Add input validation, rate limiting, safe logging, token issuance/revocation, and operational monitoring. Treat all mod-supplied data as untrusted.
- [ ] Test accepted requests, invalid credentials, unauthorized channels, malformed payloads, Discord failures, and server availability.
- [ ] If structured extraction events are needed beyond the current message payload, design and document a versioned API contract before changing the mod and service; preserve existing clients or provide a migration path.
- [ ] Consider bounded retries and duplicate prevention together so transient failures do not produce repeated Discord messages.

**Milestone:** A configured user can send a message through the deployed bot to an authorized channel, with failures surfaced clearly.

## Phase 5: Additional statistics and polish

- [ ] Implement and verify death, revive, kill, and damage tracking instead of relying on the current stub; define whether totals are per player, per level, or per run.
- [ ] Decide which additional stats should appear in Discord and provide appropriate opt-in controls.
- [ ] Improve diagnostics, compatibility testing, and release documentation as game and dependency versions change.
