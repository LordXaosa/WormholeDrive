# WormholeDrive — a jump-drive mod for Space Engineers 2

**Tear open a wormhole, fly your ship through a living tunnel, and come out thousands of kilometres away.**
WormholeDrive adds three buildable blocks that open cinematic wormholes — on a ship, between stations, and as a
prebuilt gate network across the map — and it works in single player, when hosting, and on dedicated servers running
SE2 Online.

🌐 **Website / install guide:** https://skyehosting.github.io/WormholeDrive/
📖 **Wiki, with every setting explained:** https://skyehosting.github.io/WormholeDrive/wiki.html
📦 **Latest build:** see [Releases](https://github.com/skyehosting/WormholeDrive/releases)

![A wormhole mouth](docs/look/1-mouth.jpg)

---

## The blocks

| Block | Size | Reach |
|---|---|---|
| **Wormhole Jump Drive** | 7.5 m | up to 2,000 km, ships up to 400 m wide |
| **Wormhole Jump Drive (small)** | 2.5 m | up to 500 km, ships up to 40 m wide |
| **Wormhole Station Drive** | 5 m | station-to-station, up to 4,000 km |

- **On a ship** it tears a wormhole open just ahead, sized to fit. Fly through and the whole ship — and everyone
  aboard — rides a tunnel to the far end. Travel time is configurable.
- **On a station** a station drive holds a gate open to another station's drive for as long as both can power it.
- **A prebuilt gate network** (optional, server setting) stands wormholes between neighbouring NPC sectors on startup.
- It can replace the game's station-to-station fast travel.

Built for game version **4.1.1.97**.

---

## Requirements

- **Space Engineers 2** (4.1.1.97).
- **[SE2 Plugin Loader](https://se2pl.dev/)** — the recommended way to load plugins, by the author of SE2 Online.
- **[SE2 Online](https://se2pl.dev/plugins/se2online)** — only for multiplayer (hosting or a dedicated server). Not needed for single player.

Everyone on a world with wormhole drives needs this plugin **at the same version** — the host, every player who joins,
and the dedicated server.

## Install

### Single player
1. Close the game.
2. Download the latest `WormholeDrive-x.y.z.zip` from [Releases](https://github.com/skyehosting/WormholeDrive/releases)
   and unzip the whole `WormholeDrive` folder somewhere, e.g. `C:\SE2Plugins\WormholeDrive\`. Keep its contents
   together — the DLL loads `WormholeContent` and `Sounds` from next to it.
3. In **[SE2 Plugin Loader](https://se2pl.dev/)**, choose **Add Plugin** and pick
   `C:\SE2Plugins\WormholeDrive\WormholeDrive.dll`.
4. Launch the game. Search the **G menu** for `wormhole` — the **Wormhole Jump Drive** has its own tile under Movement.

### Multiplayer (hosting or joining, SE2 Online)
1. Do the single-player install above (SE2 Plugin Loader + the WormholeDrive plugin).
2. Keep **SE2 Online** enabled in the loader as well — WormholeDrive runs alongside it.
3. **Every player** on the world needs the same WormholeDrive version, loaded the same way.

### Dedicated server (SE2 Online's runner)
SE2 Online's dedicated runner loads exactly one plugin (its own), so WormholeDrive goes in through a .NET startup hook.
1. Stop the server. Copy the whole `WormholeDrive` folder into the server's folder. On Linux, case matters — don't
   rename anything inside.
2. Start the runner with `DOTNET_STARTUP_HOOKS` set to the **full path** of `WormholeDrive.dll` (no spaces):
   - **Linux, by hand** (official package in `/opt/y51-se2online`):
     ```
     DOTNET_STARTUP_HOOKS=/opt/y51-se2online/WormholeDrive/WormholeDrive.dll ./start.sh
     ```
   - **Linux, systemd** — add under `[Service]` in `y51-se2online.service`, then `systemctl daemon-reload`:
     ```
     Environment=DOTNET_STARTUP_HOOKS=/opt/y51-se2online/WormholeDrive/WormholeDrive.dll
     ```
   - **Game panels** (Pterodactyl and similar) — in front of the startup command:
     ```
     env DOTNET_STARTUP_HOOKS=/home/container/WormholeDrive/WormholeDrive.dll ./Y51_SE2Online.DedicatedServer start
     ```
   - **Windows** — see below: the Windows runner replaces this variable with its own hook.
3. Start it. The log should show `[WormholeDrive] ... loaded`, the blocks added, and `Wormholes running in this world.`
   A wrong path stops the server at once with "Startup hook assembly ... failed to load".

#### Windows dedicated servers
SE2 Online's Windows runner starts the game with `DOTNET_STARTUP_HOOKS` set to **its own** hook
(`Y51_SE2Online.StartupHook.dll`), replacing anything you set, so the variable above is lost on Windows (Linux keeps it).
.NET also reads startup hooks from the game's `runtimeconfig.json` and runs them after the variable's, which works:

- **Server running from its own SE2 game files** (`"GameDirectory"` in `runner.json` points at a Steam install):
  in that install's `Game2\SpaceEngineers2.runtimeconfig.json`, add inside `"configProperties"` (create it if missing):
  ```json
  "STARTUP_HOOKS": "C:\\SE2Server\\WormholeDrive\\WormholeDrive.dll"
  ```
  Use your real path, with doubled backslashes and no spaces. A game update or a Steam "verify files" puts the file back,
  so check it after updates.
- **The standalone package (bundled `runtime\` folder)**: the runner checks every bundled runtime file's size before it
  starts, so editing that `runtimeconfig.json` makes it refuse to start. Not supported until SE2 Online's runner passes
  existing startup hooks along instead of replacing them.

The server's console (and each player's game) says when a newer release is out; set `"CheckForUpdates": false` to turn
that off.

The server's rules live in `profile/WormholeDrive/config.json` and can be edited live.

### What does it cost? (benchmark)

Off by default. To measure it on your own PC, set `"Benchmark": true` in `%APPDATA%\SpaceEngineers2\WormholeDrive\effects.json`
(it is read while the game runs). Then look at a wormhole from far off, from close by and from right in front of it, holding still
for half a minute each time, and fly through one. Wormholes blink once a second while they are measured, and stop by themselves.
The result is in `benchmark.txt` beside that file: the graphics card time of each frame with and without the wormhole, from the
game's own timer. Use a fixed resolution scale, and no frame limit or vertical sync, so that the card runs at full speed.

On a server, `"Benchmark": true` in `config.json` logs once a minute how long the mod's own work takes of each tick.

To check any install, open the newest `WormholeDrive_*.log` in the plugin's data folder; it lists each feature as ON or OFF.

---

## Contributing

Contributions are welcome — issues and pull requests both. By contributing you agree your work is released under the
same license as this project.

## License & credits

Released under the [GNU General Public License v3.0](LICENSE) (see also [NOTICE](NOTICE)). In short: you may use, study, modify, fork and
redistribute it freely, **but** any fork or redistribution must **stay open source under the GPL**, must keep the
copyright notice — which credits the original author (**skyehosting**) and links back to this project — and may not be
presented as your own work.

If you fork it, please keep that link to the original project visible.
