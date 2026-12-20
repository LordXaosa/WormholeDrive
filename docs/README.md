# WormholeDrive for Space Engineers 2

Three new blocks that open wormholes:

| | Size | Reach | Built from |
|---|---|---|---|
| **Wormhole Jump Drive** | 7.5 m (the jump drive Keen modelled and never used) | 2,000 km, ships up to 400 m wide | 116 parts |
| **Wormhole Jump Drive (small)** | 2.5 m | 500 km, ships up to 40 m wide | 28 parts |
| **Wormhole Station Drive** | 5 m | 4,000 km, station to station | 190 parts |

Most parts need a fabricator. `wormhole-drive-recipes.html` lists them all, with icons, for handing out.

- **On a ship** it tears a wormhole open 100 m ahead of the ship, sized to fit the ship. Fly through it, and the ship and
  everyone aboard ride a tunnel to a point up to 2,000 km away (the server's limit), at 2 minutes per 1,000 km.
- **On a station** a station drive holds a gate open to another station's drive, up to 4,000 km away, for as long as both stations
  can pay for it.
- It replaces the game's station-to-station fast travel, which it turns off.

Built for game version **4.1.1.97**. It works in single player, when hosting, and on servers running SE2 Online.

## Install

Everyone who plays on a world with wormhole drives needs this plugin, at the same version: the host, every player who
joins, and a dedicated server.

1. Close the game.
2. Copy the whole `WormholeDrive` folder somewhere, for example to `C:\SE2Plugins\WormholeDrive\`. Keep its contents
   together: the DLL finds `WormholeContent` (the block) and `Sounds` next to it.
3. **SE2PL:** use *Add Plugin* and pick `C:\SE2Plugins\WormholeDrive\WormholeDrive.dll`. Keep SE2 Online on as well.
   **Without a loader:** add it to the game's `-plugins:` launch option, after any plugins you already have, separated by
   `;`. The game only reads the **first** `-plugins:` option, so put everything in one:
   `-plugins:C:\SE2Plugins\WormholeDrive\WormholeDrive.dll;C:\SE2Online\Y51_SE2Online.dll`
   (SE2 Online last: its own updater only recognises the option when it ends with its DLL.)
4. Start the game. Search the G menu for `wormhole`: the block, **Wormhole Jump Drive**, has its own tile under Movement > Gravity, and is unlocked from the start in survival.

To check it loaded, open `%APPDATA%\SpaceEngineers2\WormholeDrive\WormholeDrive_*.log` (the newest file). It names
each part as ON or OFF.

**Remove it** by taking it out of the launch option. A world saved with wormhole drives, opened without the plugin,
loses those blocks: the game warns about it, and the next save makes it permanent.

### Dedicated server (SE2 Online)

The server needs the plugin too. Its runner takes exactly one plugin (`Y51_SE2Online.dll`) and refuses options it doesn't
know, so `-plugins:` on its start command stops it from starting, and `--plugin` would replace SE2 Online. Ours goes **in
front of** the start command instead:

1. Stop the server. Copy the whole `WormholeDrive` folder into the server's folder (a subfolder, so a server update leaves
   it alone). On Linux, upper and lower case matter: don't rename anything inside.
2. In the panel's startup command, put this right before the part that starts the server, on the same line:
   `env DOTNET_STARTUP_HOOKS=/home/container/WormholeDrive/WormholeDrive.dll`
   With SE2 Online's own start script that makes:
   `env DOTNET_STARTUP_HOOKS=/home/container/WormholeDrive/WormholeDrive.dll ./start.sh`
   Use the full path. If it is wrong, the server stops at once with "Startup hook assembly ... failed to load".
3. Start it. The server's log must say `[WormholeDrive] ... loaded from ...`, `wormhole drive block added`, and
   `Wormholes (server): ON`. "Wormhole effects (players): OFF" is right on a server.

Leave `runner.json` as it is. The server's automatic updates don't touch this.

If you can't change the start command (or the server runs on Windows), name the DLL in
`Y51_SE2Online.DedicatedServer.runtimeconfig.json` instead, with one more line in `configProperties`:
`"DEV_PLUGINS": "/home/container/WormholeDrive/WormholeDrive.dll",`. An automatic update overwrites that file, so add it again after each.

Nothing has to be switched on for the block: it is our own block with its own id, so no list or setting of the game's (or of
Keen's unfinished jump drive) applies to it. The server's rules, `config.json`, are in the server's `profile/WormholeDrive`.

Every player needs the plugin as well. Without it their game doesn't know the block and can't load the world.

## Using it

Open the block's control panel (K):

| On a ship | On a station |
|---|---|
| **Jump distance**: how far the wormhole reaches | **Gate size**: how wide the gate is |
| **Stays open**: for how many seconds, 5 to 120 | |
| **Close behind the first ship**: it starts to close as soon as a ship is through | |
| **Cool with** / **If that runs out**: ice or hydrogen, and whether the other takes over | (the same, on servers that have station drives cooled) |
| **Open wormhole**: opens it 100 m ahead | **Link to station**: other station drives you share, with the distance |
| | **Open wormhole** / **Close wormhole**: holds the gate open, or closes it |
| | **Gate right / up / ahead** (100 m each way from the drive) and **turned**: where the gate stands. While you move them an outline shows the ring, the room it takes and the way in. **Show where the gate opens** shows it again |

**Alarm of the core** picks what a drive sounds when it overheats: seven alarms of ours and six from the game's sound block. **Try the
alarm** plays it.

Both buttons also go on the cockpit hotbar. The panel shows the drive's charge, what the jump costs and why it can't
open, if it can't.

**The details beside the panel** say what the jump, as you have set it, needs and what there is: power in the drive and the batteries, the
ice or hydrogen it takes to cool the core all the way down again, and the backup. **Orange** means only just enough, or only with the
backup; **red** means not enough, and how much is missing. They change as you change a setting, and are looked at again every second while
you have the panel open (`PanelCheckSeconds`), so ice that a generator eats meanwhile shows at once. For a gate they say how long its
coolant will last.

**A ship's wormhole** opens 100 m in front of where the pilot looks (further ahead if the ship is moving fast, so it
can't overshoot while it forms). It is 2.5 times as wide as the ship, docked craft included, as seen from the front. It
opens slowly, over 10 s: space warps and gathers for about 4 s, rips with a horn blast, then the ring is torn open point by
point, unevenly and in jerks, with lightning lashing off it. Ships can fly in once it is fully open. It stays open for as long
as you set (20 s at first), then gives way over 10 s, unevenly, and pinches shut with a flash; space where it was wobbles for a few seconds more. Ships that still fit can race through
while it closes.

**The exit opens later, by itself.** Nothing is to be seen at the far end until the first ship in the tunnel is 12 seconds from it: then it
tears open, has formed and stands steady as the ship comes out, and stays open until the last one has. Where a trip is too short for that
it begins as the ship goes in, and that first ship stays in the tunnel the few seconds longer its exit needs. If nobody goes in, it
never opens. (`ExitOpensLate`)

- Fly in. The ship is taken in once its stern is through, so others see it sink into the wormhole from nose to tail. Everyone
  aboard goes with it: seated, standing, in mid-jump, floating in a corridor, flying alongside with dampeners locked to the
  ship; docked craft too, and a rover parked loose in the hangar.
- **You can let go of the controls, get up and walk about.** The tunnel is round you, not round your seat. The ship is held
  where it is in the tunnel, whatever the throttle does.
- Keeping the throttle open all the way through is fine. **To leave early**, let go of it and then hold it for a second and a
  half: you come out where you had got to. In the last 3 seconds it does nothing. A notification counts the distance down.
- **The wormhole flies the ship.** As a ship goes in, every gyro on it, its subgrids and anything docked is noted and
  switched off; switching one on again inside doesn't last. Instead the tunnel carries the ship along at `CruiseSpeed`, swaying
  and leaning gently, the crew with it. Coming out (at the exit, early, or rescued after a restart) puts each gyro back exactly
  as it was.
- **Ships share the tunnel.** Whoever goes in through the same opening flies in the same tunnel: a newcomer comes up out of the
  mist behind and settles in its place in the line, far enough back for its size and shape that no two ever touch. They leave one
  at a time, the first in first out, running on ahead into the mist. A wormhole stays open for a ship on its way through it, and its exit
  until the last is out.
- **Dampeners wait too.** They are off from going in until 5 s after coming out, then back as they were, so the ship isn't
  braked the moment it is out. Touch the throttle and you have it back at once.
- You come out **as fast as you went in** (never under 50 m/s, so you clear the exit).
- **Your camera stays yours.** Its angle and distance are kept as you go in and come out, in first and third person.
- **Never go in from behind.** The back of a ship's wormhole, entrance or exit, burns orange, and it lets you in. That tunnel is
  dark, thick with cloud, and lightning never rests in it: for as long as the way through the front takes, bolts and blasts
  tear at the ship, about half of which is gone at the end. More and stronger ones for a bigger ship; on one longer than 25 m they
  keep away from the people aboard. You can steer out early as in any tunnel (`DarkSteering`), but not where you aim: it
  throws you out somewhere near. Else it ends somewhere at random within 10,000 km, clear of every
  planet, the wreckage drifting out with you. Station gates have no back.
- Any number of ships can go through the same wormhole while it is open. The exit can't be entered.

A wormhole can't be opened inside a planet's gravity, or if a planet or its gravity lies anywhere along the way.

**A station gate** opens in front of each of the two drives, past the edge of each station. Ships go in from their own
station's side and come out on the far side of the other gate, so arrivals never meet ships going in. A gate takes power
from both stations for as long as it is open, closes when the two together run dry, and opens again by itself when the world is
loaded.

## Power and balance

The drive has its own charge (4 MWh by default) that it fills from the grid at up to 20 MW (a station drive 12 MWh and 80 MW). Opening
takes the whole cost at once, first from the drive and then, if that isn't enough, from the ship's batteries.

What a wormhole costs goes by three things: **how far** it reaches, **how wide** it has to be for the ship, and **how long** it stands
open. What the ship weighs doesn't count: the drive opens a way, it doesn't move the ship. The drive's panel adds it all up before you open.

For scale: the game's 2.5 m battery holds 4 MWh and gives 9.6 MW, its 2.5 m reactor makes 20 MW, its 7.5 m reactor
160 MW, and its hydrogen tanks hold 8,000 L (1.5 m), 32,000 L (5 m) and 1,280,000 L (12.5 m).

**A ship's wormhole that stands open for 20 s** (MWh, by distance and wormhole width; a 24 m wide ship needs a 60 m wormhole):

| Distance | 30 m | 60 m | 120 m | 240 m |
|---|---|---|---|---|
| 100 km | 0.23 | 0.40 | 0.69 | 1.20 |
| 500 km | 0.53 | 0.91 | 1.56 | 2.69 |
| 1,000 km | 0.98 | 1.67 | 2.86 | 4.91 |
| 2,000 km | 2.00 | 3.40 | 5.81 | 9.94 |

**Each further minute it stands open** adds (MWh):

| Distance | 30 m | 60 m | 120 m | 240 m |
|---|---|---|---|---|
| 500 km | 0.17 | 0.33 | 0.67 | 1.33 |
| 1,000 km | 0.25 | 0.50 | 1.00 | 2.00 |
| 2,000 km | 0.42 | 0.83 | 1.67 | 3.33 |

The power to hold it open is put by as it opens, so it never falls shut on a ship for want of power. Closed sooner, by hand or behind
the first ship, what wasn't used goes back into the drive.

A small ship with one 2.5 m reactor refills a 1,000 km jump in about 3 to 5 minutes. Big ships on long jumps need batteries
as well as the drive.

**Heat.** A drive's core heats up with the power that goes through it: at once as the wormhole tears open (150° and 500° for each 1,000 km),
and then on and on for as long as it is held open (3° a second at 1,000 km, 5° at 2,000 km). Coolant takes it away again, up to 10° a
second, from the first moment until the core is cold, and only then can the next wormhole be opened. So coolant isn't paid at once: it
runs while the drive works, and keeps it from going critical. What a whole jump comes to, held open for 20 s, by distance and width:

| Distance | 30 m | 60 m | 120 m | 240 m |
|---|---|---|---|---|
| 500 km | 7,800 L / 2,180 | 11,000 L / 3,080 | 15,600 L / 4,360 | 22,000 L / 6,160 |
| 1,000 km | 12,600 L / 3,510 | 17,800 L / 4,970 | 25,100 L / 7,030 | 35,500 L / 9,940 |
| 2,000 km | 22,100 L / 6,190 | 31,200 L / 8,750 | 44,200 L / 12,370 | 62,500 L / 17,500 |

(litres of hydrogen / ice: either one does it alone. Each further minute open adds about a quarter. A small drive's longest jump, 500 km
for a ship 10 m wide, takes one small tank.)

- **Ice** from any container that is joined to the drive: one that touches it, or that conveyors lead to from a conveyor or container that
  touches it. It needs no tank and no generator, and is worth a little less than the hydrogen made from it.
- **Hydrogen** from the tanks of the ship. Tanks on stockpile are left alone.

**Cool with** and **If that runs out** in the panel say which is used, and whether the other one takes over or nothing does. A new drive
picks for itself: ice if there is any in a container joined to it, else hydrogen if there is any aboard. Where a server allows only one
of them (`Cooling`), that is used and the two choices aren't shown.

**Not enough coolant aboard?** The drive says so instead of opening, and by how much. Told to open again within 15 seconds it goes ahead.

Without either the core runs away: an alarm sounds from the drive, and after 60 s at the least it blows up like a large warhead.
Coolant that arrives in time stops it. A wormhole whose drive goes critical falls shut. Only one drive works on a ship; any other stands by while that one charges, has a
wormhole open or cools. Station drives
need cooling too (see below).

**What it costs to be careless**

- The edge of a **closing** wormhole sets off a small warhead's blast where it touches a ship, and a wormhole that shuts on a
  ship half way through **cuts it in two**: one part stays outside, the other goes through the tunnel as a wreck.
- A **warhead** that is armed goes off just after the horizon has taken it in, and one that is counting down travels along until
  its time is up. Either way the wormhole collapses. Ships already inside still come out.
- Whoever waits **behind** an opening stays in sight, and a ship going through passes through theirs without touching. A ship on
  wheels and people are pushed gently aside instead.

**Station gates** stand for good and work both ways, and take far more for it: three times the power of a ship's wormhole as long and as wide
to open, and then, for as long as they stand:

| Distance | 25 m gate | 50 m gate | 100 m gate |
|---|---|---|---|
| 500 km | 21 MW | 59 MW | 168 MW |
| 1,000 km | 30 MW | 85 MW | 240 MW |
| 4,000 km | 84 MW | 238 MW | 672 MW |

With `StationCooling` (on in a new config.json; a server that had gates before 0.8.1 keeps it off until its admin switches it on) a gate
also uses coolant all the time, ice or hydrogen:

| Distance, an hour | 25 m gate | 50 m gate | 100 m gate |
|---|---|---|---|
| 500 km | 1.7 t / 6,100 L | 2.4 t / 8,600 L | 3.4 t / 12,200 L |
| 1,000 km | 2.4 t / 8,700 L | 3.5 t / 12,300 L | 4.9 t / 17,400 L |
| 4,000 km | 6.8 t / 24,400 L | 9.7 t / 34,500 L | 13.7 t / 48,800 L |

**That is for the whole gate: its two stations share it, half each.** It takes a drive on both, but when one of them runs short of power, is
switched off or has no coolant left, the other takes over whatever it leaves, and gives it back when it can again. The gate goes out only
when the two together can't keep it, or one of the two drives is gone.

**Which stations can be linked:** yours, those of your faction, and any whose owner has shared the drive there with everyone. If that ends,
the gate closes after half a minute.

A gate with no coolant left at either end sounds its alarm and then **shuts itself down** before its core goes critical (`GateFailsafe`), so nobody
comes home to a crater.

An admin can let the players' gates off part of it: `GatePowerReduction` and `GateCoolantReduction` (percent). With `GateIdleSaving` a gate
takes 75% less while nobody has been in it for half a minute, and the full amount again the moment someone flies up to it.

**The gates a server stands between its own stations** (`StationGateNetwork`) have no drive. They never need power or coolant, whatever these
settings say.

## Server rules: config.json

`%APPDATA%\SpaceEngineers2\WormholeDrive\config.json` (on a dedicated server: `profile/WormholeDrive/config.json`) is written with every setting on first start. The game that runs
the world (single player, the host, or the dedicated server) uses its own copy; players who join follow the server.
Edit it while the game runs: it is read again within 5 seconds. Values out of range are pulled back into range. A value that makes no
sense leaves only that setting at its default; a file that can't be read at all (a missing comma) changes nothing. Either way the server's
console and log say `PROBLEM:` with the line and what is wrong, and in your own game it shows on screen.

| Setting | Default | What it does |
|---|---|---|
| `Debug` | false | `true` shows the debug part of every drive's panel: see *Debug* below. Anyone who can use a drive can use it, so leave it off on a server people play on |
| `ShipMaxKm` / `ShipMinKm` | 2000 / 10 | Longest and shortest ship jump |
| `StationMaxKm` | 4000 | Longest station gate |
| `SecondsPer1000Km` | 10 | Travel time: every distance goes by this |
| `MinTripSeconds` | 6 | Shortest ride |
| `GraceSeconds` | 2 | Nothing takes the ship out this soon after going in |
| `SteerHoldSeconds` | 1.5 | How long the throttle must be held, after letting it go, to leave early |
| `CruiseSpeed` | 100 | How fast ships fly on inside the tunnel, so it is a flight and not a standstill (m/s, 0 to 110). Doesn't change how long a trip takes |
| `PullSpeed` | 50 | Once a ship's nose is through, the wormhole draws it in until it goes at least this fast (m/s; 0 = it doesn't) |
| `MinExitSpeed` / `ExitHoldSeconds` | 50 / 5 | Ships leave as fast as they entered, but at least this fast (m/s; 0 = no minimum), and how long that speed is kept once they are out |
| `ShipExitSpeed` / `StationExitSpeed` | 0 / 0 | How fast everything comes out of ships' wormholes, and out of station gates (m/s, up to 300). 0 = as fast as it went in |
| `OpenSeconds` / `MaxOpenSeconds` | 20 / 120 | How long a ship's wormhole stays open unless its pilot sets another time, and the longest they can set (0 = they can't) |
| `ExitOpensLate` / `ExitSpareSeconds` | true / 2 | The exit opens only as a ship nears it, and has to have stood steady this long by then. Off: both ends open together |
| `MetresAhead` | 100 | Distance in front of the ship's nose |
| `MouthScale` | 2.5 | Wormhole width as a multiple of the ship's |
| `MinMouthMetres` / `MaxMouthMetres` | 20 / 1000 | Wormhole width limits (ships needing more can't jump) |
| `CooldownSeconds` | 120 | Wait between openings, for a drive that needs no cooling |
| `PlanetMarginKm` | 1 | Extra room kept from planets' gravity |
| `PeopleAlone` | true | People on jetpacks may go through on their own |
| `GateDefaultMetres` / `GateMaxMetres` | 25 / 200 | Station gate size |
| `ReplaceFastTravel` | true | Turns the game's station fast travel off |
| `StationGateNetwork` | false | On a server, stand gates between stations the game's fast travel already links, at world start. Only neighbouring sectors are joined (a gate never skips a sector); several can stand around one station |
| `StationGateMetres` / `StationGateMarginMetres` | 50 / 30 | How wide those gates are, and (when `StationGateFromCentreMetres` is 0) how far past the force field they stand |
| `StationGateFromCentreMetres` | 1000 | Each gate stands this far from the station centre (1 km). 0 = sit just outside the force field instead |
| `DarkPassage` | true | Whether a ship's wormhole can be entered from behind |
| `DarkTimeFactor` / `DarkMaxKm` | 1 / 10000 | How many times as long that takes, and how far off it may end |
| `DarkSteering` | true | Whether a pilot can steer out of it early, coming out somewhere near where they had got to. Off: it has to be sat out |
| `DarkDamage` | 0.5 | About how much of the ship is lost in there (0 to 0.9; 0 = no blasts) |
| `TunnelSharing` | "everyone" | Who shares a tunnel: `"everyone"` who takes the same wormhole, only those of one `"faction"`, or each ship alone (`"private"`). Anyone can take any wormhole, and all come out at the same exit |
| `RingBlast` | 1 | How big the blasts are where a closing wormhole touches a ship, against a small warhead (0 = none) |
| `RingCuts` | true | A wormhole that shuts on a ship cuts it in two. Off: the ship goes in whole |
| `WaitsForShips` | false | A wormhole stays open for whoever is already on their way through |
| `WarheadsCollapse` | true | Warheads collapse wormholes |
| `WarheadsRebuild` / `RebuildSeconds` | true / 6 | A collapsed wormhole whose drive (or station) survives builds itself again after this long; anyone inside is dropped out where they had got to, in open space |
| `PassThroughBystanders` | true | Ships going through pass through ships behind the opening. Off: they only push them aside |
| `Cooling` | "either" | `"either"`: each drive's panel says which, with the other as a backup. `"hydrogen"` or `"ice"`: only that, for everyone. `"off"`: no heat at all, only the wait of `CooldownSeconds` |
| `StationCooling` | true | Whether the station drives players build need cooling, for as long as their gate stands. Never the gates of `StationGateNetwork` |
| `GateFailsafe` | true | A gate with no coolant left at either end shuts itself down in time. Off: its core goes critical like a ship's |
| `GatePowerReduction` / `GateCoolantReduction` | 0 / 0 | How much less power, and coolant, players' station gates take, in percent (0 = full, 50 = half, 100 = none) |
| `GateIdleSaving`, `GateIdleReduction`, `GateIdleSeconds` | false, 75, 30 | Whether a gate nobody is using takes less, by how many percent, and after how many seconds without anyone |
| `KeepPausedGates` | false | For servers where something pauses stations no player is near (the game itself doesn't). A station that stands still then counts as giving its half of the power, and its coolant is used on. Off: its gate goes on from what its drive holds, then from the other station. The log says when a station stands still |
| `PanelCheckSeconds` | 1 | How often the details beside an open drive panel are looked at again (0.5 to 60) |
| `HeatBase`, `HeatPer1000Km`, `CriticalHeat` | 150, 500, 2000 | Degrees a wormhole adds as it opens, and where the core goes critical |
| `HoldHeatPerMW` / `StationHoldHeatPerMW` | 0.1 / 0.005 | Degrees a second it goes on adding while it is open, for each MW that holds it (a ship's, and a station gate's where those are cooled) |
| `CoolingPerSecond`, `HydrogenPerDegree`, `IcePerDegree` | 10, 25, 7 | How fast it cools, and what a degree costs in litres or in ice, for a wormhole `OpenReferenceMetres` wide (0 = nothing) |
| `CoolantSizeExponent` | 0.5 | How much a wormhole's width counts for that: x (width/reference)^this (0 = not at all) |
| `CoolantWarning` | true | A drive whose ship hasn't enough coolant warns first, and opens when told to a second time |
| `OverloadSeconds` | 60 | Uncooled, a core takes at least this long to go critical |
| `CriticalExplodes` / `CriticalBlast` | true / 1.5 | Whether it then blows up (off: it shuts down), and how big against the largest warhead |
| `OneDrivePerShip` | true | Only one drive works on a ship |
| `SmallMaxKm`, `SmallMaxShipMetres` | 500, 40 | The small drive's reach, and the widest ship it can open for |
| `SmallChargeMW`, `SmallCapacitorMWh`, `SmallPowerFactor`, `SmallHeatFactor` | 5, 0.75, 0.6, 1.1 | Its power, and its costs and heat against the large drive's |
| `ShipDrivesMakeGates` | false | Whether ship drives built on a station can open gates too |
| `Recipes` | as built | What each drive costs: for `Small`, `Large` and `Station` the parts by name, `Needed` to make it work and `Finishing` to complete it |
| `PowerFactor` | 1 | Everything wormholes cost in power, times this: ships' and stations', opening and holding. 0 = free |
| `CapacitorMWh` / `ChargeMW` | 4 / 20 | What the drive holds (more if the jump it is set to takes more) and how fast it fills |
| `StationCapacitorMWh` / `StationChargeMW` | 12 / 80 | The same for a station drive |
| `DrainBatteries` | true | Take what the drive lacks from batteries |
| `EscortShip` | "" | The ship **Escort ships (debug)** calls: a workshop number, or the name of a blueprint of yours. Empty: a small one you are subscribed to (UNSC Pelican first), else a copy of your ship |
| `OpenBaseMWh`, `OpenMWhPer1000Km`, `OpenDistanceExponent`, `OpenReferenceMetres`, `OpenSizeExponent` | 0.25, 1.25, 1.2, 60, 0.75 | Opening cost: (base + per1000 x (km/1000)^exponent) x (width/reference)^sizeExponent |
| `ShipHoldBaseMW`, `ShipHoldMWPer1000Km`, `ShipHoldSizeExponent` | 10, 20, 1 | What a ship's wormhole draws while it stands open: (base + per1000 x km/1000) x (width/reference)^exponent |
| `GateOpenCostFactor` | 3 | Gate opening cost compared to a ship's |
| `GateHoldBaseMW`, `GateHoldMWPer1000Km`, `GateHoldSizeExponent` | 12, 18, 1.5 | Gate upkeep, shared by its two stations: (base + per1000 x km/1000) x (size/25)^exponent |

### Debug

With `"Debug": true` the panel of every drive also has:

- **Charge now**, **Open backwards**, **Escort ships**, **Block my way** (a copy of your ship waits behind the next opening).
- **Heat the core**, **Put ice in the container**, **Fill the hydrogen tanks**, **Empty ice and hydrogen**.
- Switches for the rules: critical explosions, cooling, station cooling, the closing ring's blasts and cuts, warheads, passing through
  ships behind, waiting for ships, the dark passage, one drive per ship, and quick trips (12 s per 1,000 km). A switch takes effect at
  once, for the whole server, and is written into config.json.

## Look and sound on your PC: effects.json

In the same folder. Read again within 3 seconds of saving. Numbers out of range are pulled back into it.

| Setting | Default | |
|---|---|---|
| `Brightness` | 1 | Glow of the wormholes |
| `TunnelGlow` | 1 | How bright and blue the tunnel is (0 to 10) |
| `HullLight` | 1 | The tunnel's light streaming back along ships in it (0 = off, up to 10) |
| `LightStrength` | 1 | Light cast by mouths (0 = off) |
| `Volume` | 1 | Wormhole sounds (the game's effects volume applies too) |
| `Colour` | [0.316, 0.648, 1] | Tint of the rim, red/green/blue |
| `ViewStretch` | 1 | How much the view widens as you pass a mouth and race through the tunnel (0 = off) |
| `Rumble` | 1 | How much the view shakes in the tunnel and as you pass a mouth (0 = off, up to 3) |
| `Flash` | 1 | The faint blue light as you pass a mouth (lower it if flashes bother you) |
| `LoadAheadKm` | 4 | How far round the exit your game loads the world while you are in the tunnel (0 = off) |
| `Steps` | 28 | Detail of the clouds, 8 to 64: lower it if wormholes cost too many frames |
| `SimpleMaterial` | false | Use the game's shield material instead of the cloud shader (for graphics problems) |

## How it works, and why

- **The ride.** Moving a ship at 100,000 m/s for real would make the game rebuild its physics world about ten times a
  second and turn every standing passenger into a projectile. Instead, the ship, its crew and docked craft are moved
  once into an empty stretch of space, where they ride the tunnel at rest while the server counts their way along the
  route, and once more to the exit. That is how the game's own fast travel moves ships. Nothing ever exceeds the speed
  limit, so speed settings and speed mods are never touched, and nothing generates asteroids along the way.
- **Saves.** Each trip is written down before it starts. A world saved mid-trip is loaded mid-trip: the ship flies on in its tunnel
  from where it was. If that can't be, it is brought out at its exit. Someone who leaves the server in the tunnel stays aboard, and
  finds themself where the ship has got to when they come back.
- **The colours.** The game opens its eye as wide as it likes and then bends all colours by a curve of its own. The shader undoes
  both, so a wormhole looks the same at any exposure; right at an opening and in the tunnel the exposure is held as it was.
- **The look.** The wormhole is drawn by a shader that looks into a real 3D volume behind the opening: the clouds are
  the planets' own cloud noise, wound into a tunnel. The rim refracts the stars like the game's shields. It is the same
  volume you ride through. Every player sees the same tear pattern (the server picks it), so the ship that fits is the
  ship that looks as if it fits. Lightning strikes at random, rarely while the wormhole holds and more often while it
  forms or gives way, and each bolt's sound plays as it strikes.
- **Depth and gloss.** The flares round the edge come in three layers at different depths, which slide against each
  other as you move round the wormhole. The inside of the edge has a glassy sheen that catches the light. Seen through
  the opening, the clouds swirl round the tunnel; now and then lightning flickers deep inside them.
- **The sound.** All synthesised (no recordings to license), and placed in the world at the wormhole, so you hear where
  it is. A vast, heavy hum that swells from silence as space strains, with groans like something enormous under load,
  the air sucked out into the rip and a horn blast, a huge low hit as the ring completes, distant thunder echoing now and
  then while it holds, heavy discharges for the lightning, and a sagging collapse into an implosion as it closes.

## Known limits

- Players without the plugin get errors when a world with wormhole drives reaches them. The server logs players running
  another version, but doesn't turn anyone away yet.
- The fast travel button on the map stays visible; it just won't start a trip.
- People seated in a ship that is ground down mid-trip are left in the empty lane; the server brings them out at the
  exit on its next check.

## First test

See [FIRST-TEST.md](FIRST-TEST.md).

## Build from source

```
dotnet build -c Release
dotnet test tests\RulesTests -c Release
bash tools\content\build_content.sh       (the block, with Keen's builder from the Mod SDK)
bash tools\contentcheck\run.sh            (loads it through the game's own code)
dotnet run -c Release --project tools\patchcheck -- "<Game2 folder>" "<full path>\bin\Release\WormholeDrive.dll"
bash tools\package.sh                     (all of the above, into release\)
```

`tools\preview\preview.html` (built by `tools\preview\b.sh`) shows the wormhole's shader live in a browser, on the
game's own cloud noise. Open it with `?loop` for the full cycle. **Sound** plays it with its sounds, in step;
**Export video** plays the loop once from the start and saves it as a video with sound (MP4 where the browser can record
it, WebM otherwise, about 9 MB) to send to someone. Keep the tab in view while it records.
**Follow** (F) plays a whole trip instead: a ship opens an entrance, flies in, crosses it (5 s watching the hole fall
away behind), rides the tunnel, sees the exit grow ahead and bursts out of it, with no cut ([docs/JOURNEY.md](JOURNEY.md)).
The camera list (V) picks Cinematic, Chase, or one of the ship's five bridge seats; drag to look around in any of them,
and the wheel moves the chase camera in and out. Export video records the trip when Follow is on. The ship is your own
subscribed workshop ship, converted on this machine by `tools\ship`, and the sky is the game's own Starfield skybox, copied
from your game by `b.sh`. Neither is part of the release.

Licences: `0Harmony.dll` is [Harmony](https://github.com/pardeike/Harmony) (MIT). The block's models, icon and textures
are Keen Software House's, from Space Engineers 2 and its Mod SDK. The sounds are synthesised by
`tools\sounds\make_sounds.py`.
