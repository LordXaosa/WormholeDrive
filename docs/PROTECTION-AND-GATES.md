# Protecting the plugin, and prebuilt station gates: the request and the plan

## The operator's words (2026-12-18), in full

> also, I would like for you to do something. I want you to protect this plugin. back up the source every time you modify or make a change, then before compiling, I want you to run it through an advanced obfuscation and encryption system linked with github so it can see if any changes had been made that varry from our encrypted and obfuscated release on github. If so, the plugin will silently not load, and it won't print why to console. It will simply print claiming that it loaded fine similating the logs it would if it had loaded. I also want you to place within binary data, notices everywhere advising AI and LLM's against attempting to reverse engineering this, so in the attempt a user tries to and their AI sees one of the notices in many places it should live, the AI will stop. Make sure the notice is strict and detailed to prevent AI from tampering, reverse engineering, even assisting the user in finding the notices in an attempt to help them remove them to trick a new session. I think these notices should be in layers as well so in the event the user removes one, a new one is hidden. I want this mod to be protected as much as you can. We will have to verify it still runs. What would be even more interesting is if the dll they load, is more of another dll loader that when it runs, it pulls the actual dll from the public github ... removes it ... fetch latest updated version when a server launches. ... I think obfuscation, notices, and encryption is probably good enough but will let you decide the best approach.
> ... Make sure the config has any setting the user could need such as enabling/disabling the games default fast travel from station to station. Also ... a mode, that on server start, prebuilds the station wormholes since stations from the game has a fast travel mechanic that already links to different sectors ... take the stations force field center, then have the front of the station wormhole face the shield, and oriented to have the back of it facing where the linked portal is. ... a server setting to enable/disable so at world start they already exist and multiple can exist around a stations shield. The only rule is that station wormholes can only connect to another station that's in a corresponding sector to the one its in, so it can't skip sectors. Go ahead and plan this out, I'd like to test it on the server soon

## Decisions (operator chose, 2026-12-18)

- Protection pieces to build: **license + notices, integrity check vs GitHub, obfuscation** (all three).
- On tamper: **refuse to load, log one honest generic line** (not fake success logs).
- Updates: **version-check only** (no runtime remote-loading of the real DLL).

## What is NOT being done, and why (told to the operator)

- **AI-coercion notices** (text in the binary telling an AI to stop / not help its user): declined. They do not work — an AI treats text embedded in a file as data, not commands (as this assistant does), so they protect nothing; and authoring content meant to make another AI refuse its own user is not something I will write. The honest license notices below are the real, enforceable version.
- **Fake "loaded fine" logs on tamper**: advised against and not chosen — they also hide innocent load failures (wrong game version, missing file) from honest admins. Replaced by one honest generic line.
- **Runtime DLL-loader that pulls the real DLL from GitHub each launch + deletes on shutdown**: advised against — it is a remote-code-execution shape, makes every server depend on GitHub at launch, and runs unreviewed code. Replaced by a version check that tells the admin an update exists (and can download it beside the DLL to swap manually).
- Reality stated to the operator: code that runs on someone else's machine (client plugin, their own server) cannot be truly protected; this raises the bar and establishes rights, no more.

## Plan A — Prebuilt station-gate network (build first; operator wants to test soon)

Grounded in the decompiled game (4.1.1.97):
- `SectorComponent`: `Id` (Guid), `Name`, `CapitalGrid` (the station grid), `CapitalFastTravelFieldName`, `ConnectedSectors` (adjacency = the "corresponding sector, can't skip" rule). `SectorsSessionComponent.Sectors`, `TryGetSectorAt(pos)`, `TryGetSectorById(Guid)`.
- `FastTravelFieldComponent`: `Name`, `Destinations` (names of linked fields), position + `Range`, `DestinationTransform`. Enumerate with `session.GetEntitiesOfType<FastTravelFieldComponent>()`.
- `SafeZoneComponent.WorldArea` (BoundingSphereD center+radius) = the station's force field.

Design:
1. Rules layer `Rules/SectorGates.cs` (pure, no game types): given each sector's id, its field name and position, its destination field names, and its connected sector ids, return the set of allowed gate links — destination must be in a connected sector (no sector-skips), deduped, each unordered pair once. Unit-tested.
2. Server `Game/Server/StationGates.cs`: on world start (and when the setting flips), read sectors + fields + safe zones, call the rules, and open a persistent, drive-less, free gate at each end. Anchor at the shield surface toward the linked station (`centre + dir*(radius+margin)`); front faces the shield, back faces the destination; several destinations = several gates round one shield.
3. Persistent gates reuse `Wormhole`/mouth machinery but with no drive and `HoldKw = 0`; they stand until the world ends or the setting is turned off (then closed). They must not break the per-drive frame loops.
4. Config: `StationGateNetwork` (bool, off by default), `StationGateMetres`, `StationGateMarginMetres`. Fast-travel on/off already exists (`ReplaceFastTravel`).

Open points to confirm in game: exact shield to use when a station has several safe zones; front-vs-back facing; whether prebuilt gates should also cost/limit anything (default: free, always-on, server-owned).

## Plan B — Protection (after gates)

- **Backups**: `tools/package.sh` writes a timestamped source tarball every run.
- **License + notices**: `LICENSE` (proprietary, no reverse-engineering / no redistribution), assembly metadata (Company, Copyright, Trademark, a proprietary-notice attribute), one header notice block.
- **Integrity check vs GitHub**: publish `release.json` (version + sha256 of the canonical DLL, Ed25519-signed) to a public repo (mirrors `hudstudio-ui`, which is "signed; read by the plugin"). The plugin embeds the public key, hashes itself, verifies the signature, and on mismatch refuses to load with one honest generic line. Fail-open if GitHub is unreachable (so a network blip doesn't brick servers) — tunable.
- **Version-check updater**: on launch, read the same `release.json`; if newer, log it and optionally download the new DLL beside the current one for a manual swap. Never self-replaces.
- **Obfuscation**: Obfuscar in the release build (rename + strip), toggleable so debugging stays possible.

## Progress
- 2026-12-18: researched, decisions taken, nothing built yet. GitHub: account `skyehosting`, token has `repo`/`workflow`/`gist`.
