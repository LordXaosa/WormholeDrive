# First test in the game

About 30 minutes. Do the parts in order and stop at the first thing that is wrong: later parts build on earlier ones. Use a
**new creative world**, not a world you care about.

When something is wrong, quit the game and send me the newest `WormholeDrive_*.log` from
`%APPDATA%\SpaceEngineers2\WormholeDrive\`, the number of the step, and a screenshot or clip if it was about the look.

## 0. Install

1. Close the game. Unzip `WormholeDrive-0.7.2.zip` into `C:\SE2Plugins\`, so that
   `C:\SE2Plugins\WormholeDrive\WormholeDrive.dll` exists.
2. In SE2PL, use *Add Plugin*, pick that DLL and switch it on. Start without any plugin you don't need.
3. Start the game and load a new creative world, in space, away from planets.
4. Open the newest log. These lines must say **ON**: `Wormholes (server)`, `Wormhole effects (players)`,
   `Wormhole drive hotbar actions`. If one says OFF, stop and send me the log: it names the reason.

5. To test faster, use **Charge now (debug)** in the drive's panel or on the toolbar: it fills the drive and ends the wait after
   the last wormhole. To make jumps cheap altogether, leave the world once, open `%APPDATA%\SpaceEngineers2\WormholeDrive\config.json` and set
   `"CooldownSeconds": 10`, `"OpenBaseMWh": 0.01` and `"OpenMWhPer1000Km": 0.01`. Delete the file afterwards to get the real
   prices back. (With the real prices a small ship charges for a 1000 km jump in about 4.5 minutes.)

## 0.7.0: look at these first

Set `"Debug": true` in config.json first: the buttons and switches named here are in the drive's panel then. **Quick trips** makes the rides
short.

| | Do | Should happen |
|---|---|---|
| 7.1 | Compare with the demo: the mouth from the front, from behind, the tunnel | The same colours and brightness, in sunlight and in shadow |
| 7.2 | **Open backwards (debug)** on the drive or the toolbar, then fly straight on | It opens ahead of you with its orange back to you, and takes you into the dark passage |
| 7.3 | **Block my way (debug)**, open a wormhole, fly in | A copy of your ship waits behind the opening. Looking in from the front you don't see it, only past the ring's edge; from behind you do. You go in without a bump |
| 7.4 | Jump 2,000 km with a hydrogen tank aboard | The core is hot afterwards and the tank goes down until it is cool |
| 7.5 | The same with the tank empty (a copy of the ship!) | Alarm from the drive, the time left on screen, then a big explosion |
| 7.6 | A container against any wall of the drive: **Put ice in the container (debug)**, then **Heat the core (debug)** | Cools with the ice, which goes down |
| 7.6b | **Alarm of the core**: pick one, **Try the alarm** | You hear it from the drive |
| 7.7 | Two drives on one ship | The second one says it stands by |
| 7.8 | Press **Close wormhole** while you are half way in (a copy!) | Blasts where the edge touches. If you are still half way when it shuts, the ship is cut: one part stays, the rest goes through as a wreck |
| 7.9 | Fly a ship with an **armed** warhead in; then one with a countdown of 20 s | The first goes off as it is taken in, the second in the tunnel. The wormhole closes both times |
| 7.10 | Save in the tunnel, quit, load | You are in the tunnel again and come out at the exit |
| 7.11 | A **Wormhole Station Drive** on a station: move the four sliders | An outline shows where the gate will open. It opens there |
| 7.12 | Look at the three drives in the G menu | Large and small under one tile, the station drive under its own |

## 1. The block

| | Do | Should happen |
|---|---|---|
| 1.1 | G menu, search for `wormhole` (or Movement > Gravity) | **Wormhole Jump Drive** has its own tile, with its icon |
| 1.2 | Build a small ship (about 30 m): cockpit, thrusters all ways, a gyro, a reactor or battery, the drive | The drive can be placed, has its model, and its rotors turn when it has power |
| 1.3 | Open the drive's panel (K) | Charge climbing, "Jump 500 km, about 60 s inside" |
| 1.4 | Set the jump distance to **1000 km** | Says about 10 s, and what it costs. Wait for some charge (at the real prices: 1.7 MWh for a 60 m wormhole) |

## 2. Summon one from the cockpit

| | Do | Should happen |
|---|---|---|
| 2.1 | Sit in the cockpit, open its toolbar (G), pick the drive, drag **Open wormhole** onto a slot | A tile with the drive's icon |
| 2.2 | Press that key | "Plotting the wormhole...", then "Wormhole open". 100 m ahead: dark, blood red, then orange, then blue, over 10 s, with the horn |
| 2.3 | Press it again at once | Only a message ("Already open" or "Recharging"). Nothing breaks |

## 3. Fly through

| | Do | Should happen |
|---|---|---|
| 3.1 | When it is blue, fly in at about 50 m/s, first person | The moment **you** pass the ring you are in the tunnel. No cut, no loading, only a faint blue breath and a whoosh. Look back: the hole falls away |
| 3.2 | Let go of everything | The tunnel races past, the view a little wider and drumming lightly, under blue light, no sun. A countdown with your speed (the HUD shows about 100 m/s, the game's speed lines stream past, and the ship sways and leans a little by itself) |
| 3.2b | Another time, **stop** with only your nose through the ring | The wormhole takes hold and draws you in, faster and faster, to 50 m/s |
| 3.3 | Wait it out | The exit grows ahead. You fly out of it as fast as you went in (at least 50 m/s), and are **not** braked at once. Dampeners come back after 5 s |
| 3.4 | Turn round | The exit closes behind you: orange, then the bang |
| 3.5 | Wait for the recharge. Again, in **third person** | You see your ship go on into the tunnel ahead of you; then you follow it through the ring |
| 3.5b | In third person, turn the camera to an odd angle and zoom out before you go in | The same angle and distance in the tunnel and after the exit: no snap. Behind the exit you see the tunnel until your camera is through the ring |
| 3.5c | Fly **two ships** through one after the other (a friend, or a second ship with someone in it), 2000 km | The second sees the first ahead come out of the mist as it catches up; the first sees the second come up from behind. They keep their distance, and leave one at a time |
| 3.6 | Get out, and send a ship through or look from the side as one goes (a friend, or a second ship) | What has gone through is seen only through the opening, fading into the mist. From the side and from behind it is gone |

## 4. What you asked me to make sure of

| | Do | Should happen |
|---|---|---|
| 4.1 | In the tunnel, **stand up** and walk about (set 2000 km for a longer ride) | Still in the tunnel, still on the ship. Never open space |
| 4.2 | Still in the tunnel, sit down again before the exit, or don't | Either way you come out with the ship |
| 4.3 | Jump or float inside the ship as it goes in | You come along |
| 4.4 | Hold the throttle open from before the ring to after the exit | Nothing odd; you fly on at speed |
| 4.5 | In the tunnel, let go, then hold the throttle for 2 s | You come out early, where you had got to |
| 4.6 | Have one gyro switched off beforehand | Afterwards it is still off and the others are on |
| 4.7 | Dampeners on before | On again after (5 s after the exit) |

**New in 0.5.0, please look at these first:**

| | Do | Should happen |
|---|---|---|
| 4.8 | Fly in and out, seated, first and third person | No step, freeze or snap, neither going in nor coming out. The log says how long the longest frame took ("View: ...") |
| 4.9 | **Stand** on the bridge on the way in, through, and out; walk about inside the tunnel | You stay where you stand |
| 4.10 | Watch a wormhole close from outside | The wave bends the stars softly, as in the demo: no hard glassy ring |
| 4.11 | Wait behind a wormhole in a small ship while the escort goes in | You see nothing of it from there, and it goes through you without a bump |

**With escorts** (open space, jump set to 2,000 km): press **Escort ships (debug)** in the drive's panel or on the toolbar. Two ships
come: one beside you, one behind. Open the wormhole and wait: the first flies in ahead of you. Follow it: you should come up on it from
behind. The other comes in after you: look back. They leave one at a time, then return to your side. Press again to send them away.

**New in 0.6.0:**

| | Do | Should happen |
|---|---|---|
| 4.12 | Escorts again | They fly nose first |
| 4.13 | With escorts, 2,000 km: leave your ship by jetpack in the tunnel, fly to the one ahead or behind, land on it | You move about freely, the tunnel doesn't leave you behind, its walls hold you in. The log says "someone crossed over to the ship of trip N", and you come out with that ship |
| 4.14 | The same, but stay afloat between the ships | When your ship leaves you stay in the tunnel, and come out of the exit beside the last ship |
| 4.15 | Two ships side by side both open a wormhole | The second is told another stands too near |

**New in 0.6.1:** in the tunnel, third person: it is as blue as the demo, and blue light streams back along the hull. In first person
the cabin itself stays as it is, and you see the light on the hull outside.

**New in 0.6.2:** watch an exit from in front as an escort comes out: you see it deep inside, lit by the tunnel, before it breaks the surface.

## 5. It says no when it should

| | Do | Should happen |
|---|---|---|
| 5.1 | Open towards a planet | Refuses, names the planet |
| 5.2 | Open with an empty drive and no batteries | Refuses, says how much is missing |
| 5.3 | Fly into an exit from the front | Nothing: you fly through |

## 6. Saving

Save during a ride, load that save: within about 5 seconds the ship comes out at its exit, gyros and dampeners as before.

## 7. Station gates

Two stations with a drive each, yours: pick the other in **Link to station**, open, fly through both ways, close.

## 8. With others, on SE2 Online

Only when 1 to 4 work alone. **Everyone and the server** need the same version. Server: the line for its start command is under *Dedicated server* in README.md;
its log must say `[WormholeDrive] Wormholes (server): ON`.

| | Do | Should happen |
|---|---|---|
| 8.1 | A opens a wormhole, B watches from outside | B sees and hears it form |
| 8.2 | B flies a second ship through A's wormhole | It works for B too |
| 8.3 | B watches A's ship go in | It sinks in from nose to tail |
| 8.4 | C waits at the exit | Sees the exit and the ship coming out |
| 8.5 | B stands in A's ship, unseated | Comes along and sees the tunnel |
| 8.6 | B disconnects in the tunnel and rejoins (2000 km) | Back in the tunnel, or out with the ship |

## 9. The dark passage (save first, or use a copy of your ship: it is meant to be wrecked)

| | Do | Should happen |
|---|---|---|
| 9.1 | Open a wormhole, fly round behind it (the orange side), and fly in from there | A warning, then it draws you in. A black, stormy tunnel under a dull blood red sky. From close by you see into it before you go in |
| 9.1b | Or, without flying round: press **Open backwards (debug)** on the drive (also a toolbar action), then just fly straight on | The wormhole opens ahead of you with its orange back to you |
| 9.2 | Hold on (as long as the jump would take from the front) | Lightning strikes the ship from the clouds, blasts on the hull and round it, the view is shaken. The crew of a larger ship lives |
| 9.3 | Come out | A red and orange exit, also when you look back at it. Somewhere unknown, up to 10,000 km away, about half the ship damaged or gone, the wreckage drifting along. The log says how much |

## How to judge the look

- Too dark, too bright, too many frames lost: `effects.json` in the same folder as the log; saved changes show within
  3 seconds. `Steps` 16 is faster; `Brightness` is the glow, `TunnelGlow` the blue of the tunnel, `HullLight` the light that runs
  along ships in it.
- Pink or plain surfaces instead of clouds: the shader didn't compile. Send the log and the game's own log.

## 0.7.3: newest, please look at these

| | Do | Should happen |
|---|---|---|
| A | Enter a wormhole at an angle (let an escort bump you in) | Inside, the ship gently turns to face the way it travels; it never gets stuck at the exit |
| B | Fly your ship through the **back** of a portal (first person) | Your own ship stays solid the whole way in — no flicker |
| C | In the dark passage, let go then hold the throttle | You leave early and drop out at a random spot near where you'd got to |
| D | Fly out of a wormhole, then try to fly away at once | No tether: you fly off freely, not pulled back to the ship |
| E | Set off an **armed warhead** at an open portal (a copy of your ship) | Both portals collapse; a few seconds later the wormhole builds itself again. Anyone inside is dropped out in open space at their distance along |
| F | Server with `"StationGateNetwork": true`, load a world with linked stations | Gates stand at the stations' force fields at start, only between neighbouring sectors. Fly one station to the next through a gate |
