# Space Engineers 2 (4.1.1.97): components, costs, size variants, proposed drive recipes

Data was read through the game's own definition API (a copy of tools/contentcheck, extended; not in the project) so every number is what the game computes at load, not a guess from the .def files. Full machine-readable data: `recipes.json`. Icons (PNG, 128 px max, taken from the game's own PNGs): `icons/`.

## 1. Production chain

There are no ingots in SE2: ores go straight into recipes. Five production blocks exist; all use speed x1, efficiency x1.

| Block | Makes | Inputs |
|---|---|---|
| Smelter 2.5 m | 13 Simple components (plate, tube, wire, motor, glass, ...) | 1 ore type each |
| Refinery 7.5 m | 9 Refined components (silver rod, superconductor, titanium sheet, ...) | 1 ore type each |
| Assembler 5 m | 10 Complex components | Simple components |
| **Fabricator 10 m** | **7 Hi-Tech/Complex parts, fabricator-only** | Refined + Complex |
| Gearforge 2.5 m | 27 character tools, ammo, consumables (no block parts) | ores + components |

Fabricator-ONLY (nothing else can make them): **Mainframe, Ion Accelerator, Ultra-Resistant Plate, Advanced Compressor, Gravity Core, Titanium Blades, Laser**. All fabricator recipes take 4.2 s. No "printer" exists. Power Module and Power Cell have recipe files but no block lists them: not craftable (loot only).

Raw ores (all mass 1 kg/unit): Iron, Nickel, Silicon, Copper, Cobalt, Magnesium, Lead, Silver, Gold, Platinum, Titanium, Uranium, Chromium, Ice, Stone.

## 2. Components (guid prefix | tier | mass kg | where | recipe | raw ore per piece)

Volume does not exist in SE2 items (inventories are mass-based). Tier = Content/Components folder. Icon files are `icons/<name>.png`.

| Item (icon) | Guid | Tier | kg | Made in | Recipe (time) | Raw ore |
|---|---|---|---|---|---|---|
| Chemical Synthesizer (`chemical_synthesizer.png`) | c736b732 | Complex | 90 | Assembler | 3 Wire, 2 Chrome Coating (2.5s) | 90 (60 Copper, 30 Chromium) |
| Combustion Chamber (`combustion_chamber.png`) | 4e01c4bc | Complex | 35 | Assembler | 2 Turbine Blades, 1 Metal Grid, 1 Steel Tube (2s) | 40 (20 Nickel, 15 Cobalt, 5 Iron) |
| Compressor (`compressor.png`) | 119b310d | Complex | 90 | Assembler | 2 Motor, 2 Wire, 1 Steel Tube (2s) | 95 (50 Nickel, 40 Copper, 5 Iron) |
| Gravity Core (`gravity_core.png`) | 9acbe3d1 | Complex | 700 | Fabricator (ONLY) | 10 Silver Rod, 5 Permanent Magnet, 4 Superconductor (4.2s) | 700 (400 Gold, 250 Silver, 50 Cobalt) |
| Hard Drive (`hard_drive.png`) | 616013e6 | Complex | 80 | Assembler | 8 Electronic Parts, 8 Gold Thread (2.5s) | 80 (40 Silicon, 40 Gold) |
| Heavy-Duty Plate (`heavy_duty_plate.png`) | 471510bf | Complex | 120 | Assembler | 4 Steel Plate (1.5s) | 140 (140 Iron) |
| Ion Chamber (`ion_chamber.png`) | 1a7feb54 | Complex | 30 | Assembler | 1 Wire, 2 Gold Thread, 1 Steel Tube (2.5s) | 35 (20 Copper, 10 Gold, 5 Iron) |
| Laser (`laser.png`) | 6349a444 | Complex | 200 | Fabricator (ONLY) | 3 Ion Chamber, 5 Magnesium Bar (4.2s) | 230 (125 Magnesium, 60 Copper, 30 Gold, 15 Iron) |
| Motherboard (`motherboard.png`) | 828c2c1e | Complex | 40 | Assembler | 1 Electronic Parts, 7 Gold Thread (2s) | 40 (35 Gold, 5 Silicon) |
| Power Module (`power_module.png`) | c8f857ea | Complex | 250 | nowhere | none | - |
| Pressure Pipe (`pressure_pipe.png`) | 3f66c1a3 | Complex | 55 | Assembler | 2 Turbine Blades, 1 Lead Bar, 1 Steel Tube (2s) | 75 (50 Lead, 20 Nickel, 5 Iron) |
| Radio-Comm Module (`radio_comm_module.png`) | 8d182ce6 | Complex | 85 | Assembler | 5 Electronic Parts, 3 Wire (2s) | 85 (60 Copper, 25 Silicon) |
| Reactor Core (`reactor_core.png`) | 34ccd0d7 | Complex | 360 | Assembler | 4 Metal Grid, 5 Lead Bar, 10 Gold Thread (4s) | 360 (250 Lead, 60 Cobalt, 50 Gold) |
| Titanium Blades (`titanium_blades.png`) | e1e751c2 | Complex | 250 | Fabricator (ONLY) | 6 Titanium Sheet, 2 Stainless Steel (4.2s) | 250 (180 Titanium, 70 Iron) |
| Advanced Compressor (`advanced_compressor.png`) | b9597c67 | Hi-Tech | 420 | Fabricator (ONLY) | 1 Compressor, 2 Pressure Pipe, 8 Titanium Sheet (4.2s) | 485 (240 Titanium, 100 Lead, 90 Nickel, 40 Copper, 15 Iron) |
| Ion Accelerator (`ion_accelerator.png`) | 47c67c0d | Hi-Tech | 400 | Fabricator (ONLY) | 5 Platinum Electrode, 3 Silver Rod, 3 Superconductor (4.2s) | 400 (300 Gold, 75 Silver, 25 Platinum) |
| Mainframe (`mainframe.png`) | bfe7e4fb | Hi-Tech | 205 | Fabricator (ONLY) | 2 Motherboard, 2 Hard Drive (4.2s) | 240 (150 Gold, 90 Silicon) |
| Ultra-Resistant Plate (`ultra_resistant_plate.png`) | 62bca1f8 | Hi-Tech | 185 | Fabricator (ONLY) | 7 Titanium Sheet (4.2s) | 210 (210 Titanium) |
| Enriched Uranium (`enriched_uranium.png`) | 677cc316 | Refined | 75 | Refinery | 100 Uranium (1.2s) | 100 (100 Uranium) |
| Magnesium Bar (`magnesium_bar.png`) | 69839789 | Refined | 25 | Refinery | 25 Magnesium (1s) | 25 (25 Magnesium) |
| Permanent Magnet (`permanent_magnet.png`) | bbf8a94d | Refined | 10 | Refinery | 10 Cobalt (1s) | 10 (10 Cobalt) |
| Platinum Electrode (`platinum_electrode.png`) | a97511dc | Refined | 5 | Refinery | 5 Platinum (1.2s) | 5 (5 Platinum) |
| Radiation Shielding (`radiation_shielding.png`) | f40fb282 | Refined | 150 | Refinery | 150 Lead (1s) | 150 (150 Lead) |
| Silver Rod (`silver_rod.png`) | 4fce2b3e | Refined | 25 | Refinery | 25 Silver (1.2s) | 25 (25 Silver) |
| Stainless Steel (`stainless_steel.png`) | aeeaef61 | Refined | 35 | Refinery | 35 Iron (1s) | 35 (35 Iron) |
| Superconductor (`superconductor.png`) | 396fb13b | Refined | 100 | Refinery | 100 Gold (1.2s) | 100 (100 Gold) |
| Titanium Sheet (`titanium_sheet.png`) | 25708e8a | Refined | 30 | Refinery | 30 Titanium (1.2s) | 30 (30 Titanium) |
| Chrome Coating (`chrome_coating.png`) | 8d847ff1 | Simple | 15 | Smelter | 15 Chromium (0.7s) | 15 (15 Chromium) |
| Construction Component (`construction_component.png`) | 824e331b | Simple | 5 | Smelter | 5 Iron (0.2s) | 5 (5 Iron) |
| Electronic Parts (`electronic_parts.png`) | 3df97616 | Simple | 5 | Smelter | 5 Silicon (0.4s) | 5 (5 Silicon) |
| Glass (`glass.png`) | f882a509 | Simple | 20 | Smelter | 20 Silicon (0.2s) | 20 (20 Silicon) |
| Gold Thread (`gold_thread.png`) | d92a5083 | Simple | 5 | Smelter | 5 Gold (0.7s) | 5 (5 Gold) |
| Lead Bar (`lead_bar.png`) | 942cffbd | Simple | 50 | Smelter | 50 Lead (0.5s) | 50 (50 Lead) |
| Magnesium Powder (`magnesium_powder.png`) | 1441250f | Simple | 15 | Smelter | 15 Magnesium (0.5s) | 15 (15 Magnesium) |
| Metal Grid (`metal_grid.png`) | 17344722 | Simple | 15 | Smelter | 15 Cobalt (0.5s) | 15 (15 Cobalt) |
| Motor (`motor.png`) | 13fe6b89 | Simple | 25 | Smelter | 25 Nickel (0.4s) | 25 (25 Nickel) |
| Power Cell (`power_cell.png`) | 089240e7 | Simple | 25 | nowhere | none | - |
| Steel Plate (`steel_plate.png`) | 292eba9e | Simple | 35 | Smelter | 35 Iron (0.2s) | 35 (35 Iron) |
| Steel Tube (`steel_tube.png`) | b4216d5c | Simple | 5 | Smelter | 5 Iron (0.2s) | 5 (5 Iron) |
| Turbine Blades (`turbine_blades.png`) | cc7e3d12 | Simple | 10 | Smelter | 10 Nickel (0.5s) | 10 (10 Nickel) |
| Wire (`wire.png`) | e1f56096 | Simple | 20 | Smelter | 20 Copper (0.5s) | 20 (20 Copper) |

Ore guids: Chromium 272aa03a; Cobalt 9e3bf455; Copper b51dc4d7; Gold 4cd573d9; Ice 6ae64849; Iron cb651320; Lead 8b0ac095; Magnesium 34bac8be; Nickel 71914bb7; Platinum 187b275c; Silicon b07f5e41; Silver c584e5cf; Stone c1786331; Titanium 2c9196be; Uranium 8b4d767c.
Full guids, internal names, loc keys, icon resources: recipes.json.

## 3. How a block's cost is stated

The block definition (CubeBlockDefinition) has no item list of its own. It points to a `CubeBlockRecipeDefinition` (our `WormholeDrive_Recipe`) with `CriticalItems` (needed for the block to function) and `OptionalItems` (extra amount to reach 100% build; listed LAST in Items), plus `BuildTimePerItem` (microsecond ticks; 1669996 = 1.67 s).
At load: `scale = max(1, round(blockMass / sum(recipeAmount x itemMass)))` and `Items = every recipe amount x scale` (CubeBlockDefinition.ComputeRecipeAmounts, GeneratedBlockDataLoader). Block mass comes from the model's occupied cells and the Density definition, so it follows the model, not the recipe. Build time = BuildTimePerItem x total items.
Consequence: the large Reactor recipe is 8/4/1/1 + 6 optional and the game multiplies it by 3 (mass 14000 / 4205). Our block clones that recipe, so it costs the same as the large reactor. To state exact amounts, write them into our own recipe with a recipe item-mass at least about two thirds of the block mass (scale 1). The 'at least 1' floor is assumed from the method name RoundToIntStrictlyPositive: verify with contentcheck after changing the recipe.

Unlocking: there is no per-block research tree. `ProgressionInitialUnlockConfiguration` lists block kinds/categories open at game start; our partial def adds our BlockKind there, so **our block is unlocked from the start**, like the Smelter, Refinery, Assembler, Fabricator, Gearforge, small hydrogen thrusters and batteries, antennas and armour (260 blocks are). NOT unlocked at start: Reactors, Gravity Generator, Warheads, Ion Thrusters, Solar/Wind. Everything else unlocks through production checkpoints (Smelter/Refinery/Assembler/Fabricator progression definitions): a block whose recipe contains a part is gated by the production block that makes it, so a recipe with Fabricator-only parts is effectively gated by building a Fabricator. The dump's per-block progression-rule list came out empty, so that gating is read from code (BlockProgressionPostProcessor, ItemProgressionPostProcessor), not observed.

## 4. Costs for comparison (as the game lists them; optional share last)

| Block | Size m | Block kg | Start unlock | Cost | Items kg | Raw ore |
|---|---|---|---|---|---|---|
| Gravity Generator | 5 | 5172 | no | 18 Heavy-Duty Plate, 3 Gravity Core, 9 Heavy-Duty Plate (last 9 optional) | 5340 | 5880 |
| Reactor | 2.5 | 1902 | no | 8 Heavy-Duty Plate, 4 Reactor Core, 1 Motherboard, 1 Wire, 6 Heavy-Duty Plate (last 6 optional) | 3180 | 3460 |
| Reactor | 7.5 | 13999 | no | 24 Ultra-Resistant Plate, 12 Reactor Core, 3 Silver Rod, 3 Radiation Shielding, 18 Ultra-Resistant Plate (last 18 optional) | 12615 | 13665 |
| Battery | 1.5 | 523 | yes | 8 Steel Plate, 2 Construction Component, 4 Electronic Parts, 6 Steel Plate (last 6 optional) | 520 | 520 |
| Battery | 2.5 | 1902 | no | 8 Heavy-Duty Plate, 1 Lead Bar, 1 Motherboard, 4 Wire, 6 Heavy-Duty Plate (last 6 optional) | 1850 | 2130 |
| Hydrogen Thruster | 7.5 | 7096 | no | 20 Ultra-Resistant Plate, 2 Pressure Pipe, 4 Combustion Chamber, 2 Permanent Magnet, 12 Ultra-Resistant Plate (last 12 optional) | 6190 | 7050 |
| Ion Thruster | 7.5 | 6188 | no | 33 Ultra-Resistant Plate, 1 Ion Accelerator, 1 Platinum Electrode, 15 Ultra-Resistant Plate (last 15 optional) | 9285 | 10485 |
| Atmospheric Thruster | 10 | 8343 | no | 16 Ultra-Resistant Plate, 8 Advanced Compressor, 4 Combustion Chamber, 12 Ultra-Resistant Plate (last 12 optional) | 8680 | 9920 |
| Warhead | 0.5 | 56 | no | 2 Steel Plate, 1 Electronic Parts, 4 Magnesium Powder, 3 Steel Plate (last 3 optional) | 240 | 240 |
| Warhead | 2.5 | 1883 | no | 16 Steel Plate, 8 Electronic Parts, 32 Magnesium Powder, 24 Steel Plate (last 24 optional) | 1920 | 1920 |
| Gyroscope | 7.5 | 8942 | no | 32 Heavy-Duty Plate, 4 Mainframe, 12 Motor, 8 Laser, 24 Heavy-Duty Plate (last 24 optional) | 9440 | 10940 |
| Fabricator | 10 | 13577 | yes | 64 Heavy-Duty Plate, 16 Compressor, 2 Titanium Sheet, 2 Platinum Electrode, 36 Heavy-Duty Plate (last 36 optional) | 13510 | 15590 |
| Assembler | 5 | 4561 | yes | 64 Steel Plate, 32 Motor, 8 Electronic Parts, 8 Gold Thread, 48 Steel Plate (last 48 optional) | 4800 | 4800 |
| Refinery | 7.5 | 8696 | yes | 32 Heavy-Duty Plate, 8 Compressor, 1 Motherboard, 1 Chemical Synthesizer, 18 Heavy-Duty Plate (last 18 optional) | 6850 | 7890 |
| Wormhole Jump Drive | 7.5 | 11423 | yes | 24 Ultra-Resistant Plate, 12 Reactor Core, 3 Silver Rod, 3 Radiation Shielding, 18 Ultra-Resistant Plate (last 18 optional) | 12615 | 13665 |

Gravity generators: only ONE size exists in 4.1.1.97 (Blocks/GravityGenerator/GravityGenerator/500, 5 m: 2.5 x 5 x 2.5 m, power 1600). There is no small or sphere generator. No vanilla jump drive block exists: Blocks/JumpDrive/750 holds only the model our block uses. Warheads: 0.5 m and 2.5 m only. Thrusters go up to 7.5 m (hydrogen/ion) and 10 m (atmospheric). The only vanilla block that uses Mainframe and Laser is the Large Gyroscope (4 Mainframe, 8 Laser). The most expensive vanilla blocks are the Fabricator (15.6k ore), Large Reactor (13.7k) and Large Ion Thruster (10.5k). Our block today = the large reactor (13.7k ore: 8820 Titanium, 3450 Lead, 720 Cobalt, 600 Gold, 75 Silver) with only ONE fabricator-only part type (Ultra-Resistant Plate) plus Reactor Core, Silver Rod, Radiation Shielding.

## 5. Size variants in one G-menu tile

A tile is a `BlockGroupDefinition` (own name; search reads it) containing `BlockKindDefinition`s. A kind's block list is built by `BlockKindDefinitionPostProcessor`: every SERVER composition whose CubeBlockDefinition.BlockKind is that kind, ordered by DisplaySize, name, guid; each DISTINCT DisplaySize gets the next of the four `BlockSizeDefinition`s (BlockSize1..4, max four sizes; more are interpolated). DisplaySize = longest side in metres (bounding cells x 0.25) unless `DisplaySizeOverride` is set. So: give the small and station blocks `BlockKind = WormholeDrive_BlockKind`, each with its own recipe, CubeBlockDefinition, block-model component, prefab binding and server/client compositions (what block_defs.py already builds for the large one). Two blocks with the same DisplaySize would share one size slot: use different sizes or DisplaySizeOverride. Examples already in the game: Hydrogen Thruster (0.5/2/2.5/7.5), Reactor (2.5/7.5), Warhead (0.5/2.5), Battery (0.5/1.5/2.5).

Candidate models (clone the model, strip the function). Sizes in metres X x Y x Z. Models are `.vrm` under Vanilla/Content/Blocks/.

| Use | Block (guid prefix) | Size | kg | Model |
|---|---|---|---|---|
| Small ship | Reactor 2.5 (4bdfe1ac) | 2.5 x 2.5 x 2.5 | 1902 | reactor/reactor/250/models/nonfractured/base/reactor250_base.vrm |
| Small ship | Gyroscope 2.5 (eb548712) | 2.5 x 2.5 x 2.5 | 1902 | gyroscopes/gyroscopes/250/models/nonfractured/base/gyroscope250_base.vrm |
| Small ship | Hydrogen Thruster 2.5 (5b8af618) | 2.5 x 2.5 x 2.5 | 1005 | thrusters/hydrogen/250/models/nonfractured/hydrogenthruster250.vrm |
| Small ship | Battery 2.5 (a2eb43c3) | 2.5 x 2.5 x 2.5 | 1902 | batteries/battery/250/models/nonfractured/battery250.vrm |
| Smaller | Hydrogen Tank 1.5 (eeab6e4e) / Battery 1.5 (68ab6f18) | 1.5 x 1.5 x 1.5 / 1.5 x 1 x 1.5 | 382 / 523 | tanks/hydrogen/150/... ; batteries/battery/150/... |
| Smaller | Ion Thruster 1.5 (b62e29d1) | 1.5 x 1 x 1.5 | 290 | thrusters/ion/150/models/nonfractured/ionthruster150.vrm |
| Station | Gravity Generator 5 (7e25572d), the only gravity generator | 2.5 x 5 x 2.5 | 5172 | gravitygenerator/gravitygenerator/500/models/base/nonfractured/largegravitygenerator.vrm |
| Station | Reactor 7.5 (b3c2c4c7) | 7.5 x 7.5 x 7.5 | 13999 | reactor/reactor/750/models/nonfractured/base/reactor_750_base.vrm |
| Station | Antenna 12.5 (3e289c33), mast | 2.5 x 12.5 x 2.5 | 2166 | antennas/antennas/1250/models/nonfractured/antenna1250.vrm |
| Station | Wind Turbine 7.5 (f39f7ace) | 5 x 7.5 x 5 | 4098 | windturbine/750/models/nonfractured/base/windturbine_base.vrm |
| Station | Refinery 7.5 (9c76cfdc) / Fabricator 10 (ea6791bb) | 5x7.5x5 / 10x7.5x5 | 8696 / 13577 | refinery/refinery/750/... ; fabricator/1000/... |
| Large (now) | Jump Drive 750 body (ours, c669c459) | 5 x 7.5 x 7.5 | 11423 | jumpdrive/750/model/base/nonfractured/jumpdrive_750_body_nonfractured.vrm |

No smaller jump drive model exists (only JumpDrive/750 in the game and the SDK). The gravity generator is the nearest in function (two spinning sub-parts S1/S2, particle dummies, power block) and has the right look for a fixed station emitter.

## 6. Icons (docs/research/icons, PNG, max 128 px)

All 41 components (`<snake_name>.png`, e.g. `gravity_core.png`), 15 ores (`ore_<name>.png`), and block icons (`block_<name>_<size>m.png`) for gravity generator, reactors, warheads, batteries, thrusters, tanks, antennas, assembler, fabricator and our drive. The game ships them as ready PNGs (Content/MainMenuData/UI/Terminal/Components/..., Items/Ores/..., Blocks/.../*_icon.png); no DDS/BC7 conversion was needed. Our block's icon is the SDK's JumpDriveIcon.png. A gravity generator icon is `block_gravity_generator_5m.png`.

## 7. PROPOSED recipes (all use fabricator-only parts; scale 1)

Targets: small ship drive about as costly as a gravity generator plus a bit (7k ore); large ship drive about 2x the large reactor and above every vanilla block (26.7k); station drive the dearest thing in the game (45k) since it needs no fuel or cooldown. Build time at 3.0 s per item. Titanium and Gold dominate (Ultra-Resistant Plate = 210 Titanium, Gravity Core = 400 Gold + 250 Silver, Superconductor = 100 Gold), so a server needs Gold, Silver, Titanium, Platinum, Uranium supply.

### Small ship drive (model: Reactor 2.5 m cube (guid 4bdfe1ac, mass 1902 kg) or Gyroscope 2.5 m (eb548712); no small jump drive model exists; DisplaySize 2.5 m)
- Critical: 10 Ultra-Resistant Plate, 2 Gravity Core, 2 Mainframe, 1 Ion Accelerator, 1 Advanced Compressor, 2 Laser, 4 Superconductor
- Optional: 6 Ultra-Resistant Plate
- 28 items, item mass 6390 kg (3.36x the block mass), build time 84 s
- Fabricator-only parts: Advanced Compressor, Gravity Core, Ion Accelerator, Laser, Mainframe, Ultra-Resistant Plate
- Raw ore 6985: 3600 Titanium, 1860 Gold, 575 Silver, 250 Magnesium, 180 Silicon, 160 Copper, 100 Cobalt, 100 Lead, 90 Nickel, 45 Iron, 25 Platinum

### Large ship drive (model: Jump Drive 750 body (current model, block mass 11423 kg); DisplaySize 7.5 m)
- Critical: 36 Ultra-Resistant Plate, 7 Gravity Core, 6 Mainframe, 3 Ion Accelerator, 4 Advanced Compressor, 6 Laser, 20 Superconductor, 4 Titanium Blades, 6 Radiation Shielding, 6 Enriched Uranium
- Optional: 18 Ultra-Resistant Plate
- 116 items, item mass 24550 kg (2.15x the block mass), build time 348 s
- Fabricator-only parts: Advanced Compressor, Gravity Core, Ion Accelerator, Laser, Mainframe, Titanium Blades, Ultra-Resistant Plate
- Raw ore 26700: 13020 Titanium, 6780 Gold, 1975 Silver, 1300 Lead, 750 Magnesium, 600 Uranium, 540 Silicon, 520 Copper, 430 Iron, 360 Nickel, 350 Cobalt, 75 Platinum

### Station drive (model: Gravity Generator 5 m (7e25572d, 2.5x5x2.5 m, 5172 kg) with its model; or Jump Drive 750 body with DisplaySizeOverride so it gets its own size slot; DisplaySize 5 m)
- Critical: 50 Ultra-Resistant Plate, 12 Gravity Core, 10 Mainframe, 6 Ion Accelerator, 8 Advanced Compressor, 10 Laser, 32 Superconductor, 6 Titanium Blades, 10 Radiation Shielding, 12 Enriched Uranium, 4 Reactor Core
- Optional: 30 Ultra-Resistant Plate
- 190 items, item mass 41550 kg (8.03x the block mass), build time 570 s
- Fabricator-only parts: Advanced Compressor, Gravity Core, Ion Accelerator, Laser, Mainframe, Titanium Blades, Ultra-Resistant Plate
- Raw ore 45020: 19800 Titanium, 11800 Gold, 3450 Silver, 3300 Lead, 1250 Magnesium, 1200 Uranium, 920 Copper, 900 Silicon, 840 Cobalt, 720 Nickel, 690 Iron, 150 Platinum

Notes: per-item masses are 5 to 700 kg, so the large drive (24.5 t) and station drive (41.6 t) need cargo and several welder trips; that is the intended cost. Cut Gravity Cores first if too dear (each is 700 ore and 700 kg). Reactor Core, Enriched Uranium and Titanium Blades give the three drives a power/engine flavour, Advanced Compressors fit the hydrogen cooling idea, Lasers and Ion Accelerators the beam. Do not change recipe amounts and block model together without re-running contentcheck: mass moves with the model.

## 8. Not found / unverified

- No small or alternative-size jump drive or gravity generator model; only 5 m gravity generator, 7.5 m jump-drive body.
- No item volume (mass only), no ingots, no printer block.
- Per-block progression rules came out empty in the dump; gating by Fabricator is derived from the code, and the recipe floor of scale 1 is read from a method name, not exercised.
- Power use of the proposed blocks was not part of this research (gravity generator 1600, ours currently 50 in the definition).
- Mod SDK Assets hold the same data as source (.partialdef + .fbx/.model); tools/content/flat.py reads those. No separate recipe tool or texconv was needed.
