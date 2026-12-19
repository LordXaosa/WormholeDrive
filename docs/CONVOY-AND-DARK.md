# Convoys and the dark passage: the request and the plan

## The operator's words (2026-12-18)

> what happens if multiple ships enter a tunnel? Do you make sure the ones previous will appear behind so it can look like they are in the same tunnel? One thing I wanted to see if we could achieve, is to have the ships gyro's override while in the tunnel, with set movement and force, so it looks like they are actually flying through it. with multiple ships, I had the though of after another ship enters the same wormhole another did, once they go in, to the user behind it would look like they are catching up to other ships in the wormhole, like a meeting point also ensuring optimal distance between based on size and shape to ensure their bubbles never collide over one another (bubbles being an artificial shape using code to get the size and shape thats light weight like a bubble shield that smoothly wraps around a ship like an egg or sphere, etc, but tighter so it contours around the ships blocks. and to the front ship, it would look like anyone entering after them would smoothly show up from behind. so maybe ships would move a little while in it to achieve this, but the effects would still follow each users client. and exiting wormholes, would be staggered, a closing wormhole would remain open until all users passed through.
>
> Also, going through the reverse end of a wormhole would let them enter, but everything would look dark inside this type of tunnel with more clouds, lightning that would strike the ship and cause multiple explosions. they would stay in this tunnel for 4x the time it would take, with explosions (similar to small tiny warheads exploding intermittently around the ship. Depending on the ships size would depend on how many warheads within the time. Instead of leaving out the other side, it would send them somewhere entirely random within 10000km of the wormhole they entered from the backside. and half their ship would be damaged. Locations of the ship where the explosion can occur can be random and even outside it just around it so it still causes damage to the exterior. You may have to look into how much damage small warheads can do so it won't always kill them if they are in a larger vessel, but they will have systems badly damaged and even missing, and it should also teleport that ships debris out with the ship when exiting and have them continue to float in the direction of exit or continue their drift direction.

## Plan

**Convoy (0.3.0)**
1. `Rules/Bubble.cs`: a hull's reach in some 100 directions from its blocks, smoothed, plus a margin; least gap along the axis so two never touch.
2. `Rules/Convoy.cs`: one tunnel (lane) per wormhole and way; a place for each ship; a newcomer starts far behind in the mist and glides up to its place; whoever leaves runs ahead into the mist first.
3. Server: `TripRunner` gives trips of one wormhole the same lane; ships are steered to their moving place with a little sway and bank (gyros stay off, the server does it).
4. Client: `RideView` measures from the real ship, which now moves in its lane. Shader: solid things far off in the tunnel fade into the mist.
5. Exit one at a time; a mouth stays open until every ship is through and clear.

**Dark passage (0.4.0)**: in by the back of a ship's wormhole (a station gate has no back).
1. Four times the time; darker tunnel, more cloud, lightning; bolts strike the ship.
2. Blasts round the hull, their number by size, about half of the blocks hurt, spared: the people aboard a larger ship.
3. Out at a random free place within 10,000 km, clear of planets and their gravity; debris comes along and drifts on.
4. Config: on/off, distance, share of damage.

## Progress
- Done: Rules/Bubble.cs, Rules/Convoy.cs (Course) + ConvoyTests.
- Decided: lane per wormhole+entrance, frame of the lane cruises at CruiseSpeed (100 m/s) so the HUD shows speed; glide capped at 240 m/s; server steers root by velocity (Travellers.Steer), loose people get the same velocity change; client measures the tunnel from the real ship (RideNews.Start, Middle), lateral sway stays visible; shader veil hides solids past Course.Mist; mouth stays open while a ship is in it or coming out; News version 4.
- ALSO (operator, screenshot): ragged pale patches inside the ring at the tunnel ends, looking back after going in or when leaving. Fix in the shader with the convoy work.
- ALSO (operator): use the game's own speed lines (speed particles round the player) inside the wormhole. See CameraMovementEffectsComponent.
- ALSO (operator): a pass over all shaders and effects with the in-game camera in mind, so everything is fluid.
- 0.3.0 RELEASED: shared tunnel, glide, bubbles, sway, speed lines, waiting mouths, staggered exits, upscaler masks (rags in the ring), dither by FrameId (fabric grain), veil. 467 tests. Not yet seen in game.
- NEXT: dark passage (0.4.0).
- Dark design decided: back = a second server-side Mouth (Dark, reversed door, same cycle, key ~Id) on both mouths of a ship's wormhole (entrance back: -Axis, exit back: +Axis; gates have none). First ship in digs a "dark hole": back mouth + a new exit at a random clear spot (500..DarkMaxKm), shared by later ones. Time 4x, no early exit. Damage paced: lost share L(t)=DarkDamageShare*t/T; a blast hits the hull while under it, else goes off outside. Warhead50 definition 613fb81e-..., via IExplosions (damage) + IExplosionEffects (look). Never within the blast wave of people on ships over ~25 m. Debris keeps its own drift (strays not held at exit speed). Client: RideNews/BoardingNews.Dark flips the axis and uses a dark tunnel material (HighlightFalloffPower 3 -> static STORM in the field shader via #define, preview untouched); shroud mesh both sides, size bit 11 = mirrored.
- Dark, done (server compiles, not released): Rules/Ordeal.cs + tests, Game/Server/DarkPassage.cs (storm), Mouth.AddBack/Key/Beyond, Wormhole.Beneath/DarkSeconds, TripRunner dark voyages, Travellers.Move(adrift)/Leave, config DarkPassage/DarkTimeFactor/DarkMaxKm/DarkDamage, News v5 (Boarding.Dark, Passing.Dark, RideNews.Dark, StrikeNews), Wake.PackSize bit 11 backwards.
- Dark, to do (client): RideView axis flip + dark text, dark tunnel material (STORM), bolts (surface 4), shroud both sides + mirrored GoneIn, strike shake/sound, docs, release 0.4.0.
- 0.4.0 RELEASED 2026-12-18: dark passage complete. Neither 0.3.0 nor 0.4.0 seen in game yet.

## 0.5.0 polish (2026-12-18, after the operator flew 0.4.0: both trips and the dark passage ran clean in the log)
- The step: the renderer holds the last picture 4 frames and restarts upscaler/exposure/probes on a "non smooth" camera move, which we asked for. Now Game/RenderCarryOn.cs (prefix on SettingsManager.SetCameraParameters) + no SetNextTransitionNonSmooth when the view moves WITH its ship. RideView.Slip carries the entrance on over late news/a still frame. Kick of the view eased, jolt 5 -> 2. Log "View: ... longest frame".
- Standing players thrown out: the run-on at the end (+180 m/s) and the speed change at each move; a walker keeps the floor's old speed for a moment. Course.SpeedIn/SpeedOut: no speed change at a move; runs on only if someone is behind. Crew.cs + Rules/Footing.cs put anyone thrown back, each step, until 4 s after the exit.
- Two entering 0.5 s apart could touch (found by a test): Join's glide is never shorter than the others'.
- The closing wave: game used the shield's refraction; now the demo's own displacement (warp * 3 radii).
- Hidden ship: shroud + Passing told 1.2 s before an arrival and kept 0.7 s after; lens no longer vanishes while passing. Clearway.cs/Rules/Sidestep.cs push whoever waits on the far side out of the way; no dark entry while someone comes out.
- Dark: red sky in SkyAlong, RenderSettings background tint and light.
- 50 m ahead, 2.5x wide (config FileVersion 3 moves untouched values).
- Escorts.cs, Shipyard.cs, Rules/Formation.cs: "Escort ships (testing)". Blueprint read from the workshop folder by the game's loader; contentcheck proves it ("ESCORT OK").

## 0.5.1 (after the operator's 0.5.0 flight)
- Their log: "View" held, longest frames 35 and 28 ms (usually 17); one 0.4 m nudge of a standing player put back at each move; trip clean.
- Escorts: the Pelican failed on a .NET pool thread (BumpAllocator: ThreadStaticServices.EnsureServices), the second copy failed (DeepClone shares entity stubs: CloneBundle), the first was flung 2.5 km (speed read back with the swing of its turning in it: now the last given speed, Formation.AtOrigin). contentcheck now reads on a pool thread and checks two copies share nothing.

## 0.6.0 (after the operator's 0.5.1 flight: convoy of three and a dark trip with a follower, both clean)
- Escorts sideways: the first seat found was a passenger's. ShipOpener.Facing/SeatRule: the seat the thrusters push along; occupied ones first. The player's own wormhole goes by it too.
- People on jetpacks: Floaters.cs, Drift.cs. Free against the tunnel; aboard another ship they join its trip (RideNews.Changed); beyond 85 m from any ship their dampeners are off and the tunnel brakes them (the game lets go at 100 m and would brake against space); when their ship leaves they stay with the next; the last takes them along, set down beside it.
- Overlap: every tunnel has its own lane, 250 km apart (TransitLanes, 4096 of them), shared only by those who use the same mouth. New: Apart.cs, no opening stands in another (ship wormholes, gates, dark exits).
- An exit shift ("moved 67 m") is now kept only for something that never moves (Clearway.Blocked).
- Dark exit: MouthNews.Dark, flow -2, EMBER. Into the back of a mouth one sees the dark tunnel itself (FROM_BEHIND), so going in changes nothing. StormTints: black-red. The sky seen back through an exit was turned half round: fixed.

## 0.6.1 (the operator compared the game with the demo video)
- Measured: game blue/red 2.0, demo 5.5. The demo weighs the sky at 0.16 and compresses it; the game drew it at full strength. Now AsInTheDemo() and TunnelGain (material AnimationSpeed.x = 3 * TunnelGlow) lift both together; also seen through an opening, so the crossing has no seam.
- HullLight(): the demo ship's light formula, laid over ships from the depth buffer (place and facing of every pixel). No GBuffer is bound in that pass. AnimationSpeed.y = HullLight. Faded out near the eye; bit 12 of the tunnel's size = viewer inside a ship (fades within 18-30 m). TunnelLight.Glow 0.05 -> 0.08.
- 0.6.2: ships seen much deeper inside an opening (Doorway.Deep 60 -> 160 m at most, fading from 30% of it) and lit there; 100 m ahead again (the operator: 50 still looks too close; config v4).
