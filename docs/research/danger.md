# Danger research: warheads, cutting grids, collisions, hologram, sliders, factions

Game 4.1.1.97. Decompiled sources under `dec/` (scratchpad). Paths below are relative to `dec/Game2.Simulation/`
unless noted; block definitions come from the Mod SDK `GameData/Vanilla/Assets`.
"Unverified" means read in code but not exercised in game. Nothing here was run.

---------------------------------------------------------------------------------------------------------------
## 1. WARHEADS

The decompile has no class named "Warhead". A warhead block is a data composition (`Blocks/Warheads/50` and `/250`)
whose server side carries `TimerExplosiveBlockComponent` (+ `PowerableBlockComponent`).

- Warhead50 server composite `84bbadcf-...` (our `ItsLook`), explosion `613fb81e-...` (our `SmallWarhead`): radius 8, blast wave coefficient 3,
  30 s default timer (`DefaultTimeToExplosion` 300000000 ticks), `MinimumIntegrityForExplosion` 0.5, `DestroyInExplosionRange` true.
  (`Blocks/Warheads/50/Warhead50_TimerExplosiveBlockDefinition.def`, `..._ExplosionDefinition.def`)
- Warhead250: block def `7f4efd69-...`, explosion `e17de747-821c-419d-913f-d396302c2a12`, radius 18, coefficient 2.5.
  Use this one for the "large warhead" blast of an overloaded drive (damage 14000/80000 vs 4000/8000 for the 50).
- Both components are `[ServerOnly]` (`Keen.Game2.Simulation.WorldObjects.Weapons/ExplosiveBlockComponent.cs:24`): they exist only on the server copy.

### Armed / counting down / time left (all public, `TimerExplosiveBlockComponent.cs`, `ExplosiveBlockComponent.cs`)
```csharp
var w = block.Entity.TryGet<TimerExplosiveBlockComponent>();   // null for non-warhead blocks
bool armed   = w.Armed;                  // ExplosiveBlockComponent.cs:215  (sync property, private setter)
bool counting= w.CountdownActive;        // TimerExplosiveBlockComponent.cs:46   (_countdown != null)
TimeSpan left= w.GetCountdownTime();     // :128  _explosionTime - IGameTime.CurrentGameTime (only valid while counting)
TimeSpan set = w.CountdownTime;          // :48   the (re)start value
bool powered = w.IsPowered;              // :53   _block.Supplied; Arm() and StartCountdown() do nothing without power
```
Armed-but-not-counting is a valid state (the terminal has Arm and Start as separate steps; `TimerExplosiveBlockDetailModelServer.cs:591-614`).
Rule for "armed warhead hits the horizon": `Armed` true, counting or not.

Finding warheads: `session.GetEntitiesOfType<TimerExplosiveBlockComponent>()` (same call we already use for characters; DCS thread only,
`Session.cs:493`) then `e.Get<CubeBlockComponent>().Grid` for its grid. Or per grid:
`grid.Get<CubeGridComponent>().CubeBlockStorage.GetAllCubeBlocks()` then `block.Entity.TryGet<TimerExplosiveBlockComponent>()`.

### How it detonates
- `StartCountdown(TimeSpan)` (private, :104) calls `_timer.InvokeOnce(time, base.DestroyAndExplode)` (:108) on game time.
- `ExplosiveBlockComponent.DestroyAndExplode()` (protected, :283): `_explodeOnDestroyed=false; _spawner.DeleteEntity(Entity); Explode();`
- `Explode()` (protected, :268): once only (`_hasExploded`), then
  `_explosions.CreateExplosionAsync(new ExplosionHit(_definition.Explosion, position, fromProjectile:false, 1f, 1f, _definition.DestroyInExplosionRange), Entity, applyDamage:true, null, useExtendedLightRadius).SkipWait()`.
  The block's own entity is deleted first, so no `OnDestroyed` fires on this path.
- Other triggers: `OnSetBlockIntegrity` (:308) explodes an ARMED warhead when integrity falls to <= 0.5; `OnDestroyed` (:317) explodes an armed one destroyed by damage.
  A warhead removed with `grid.RemoveBlock` / `Entity` delete does NOT explode.

### Make one go off at once (pick by need)
1. Reflection, no power or armed requirement, deterministic (recommended for "horizon collapse" and "drive overload"):
   ```csharp
   static readonly MethodInfo Boom = typeof(ExplosiveBlockComponent).GetMethod("DestroyAndExplode", BindingFlags.Instance | BindingFlags.NonPublic)!;
   Boom.Invoke(w, null);          // deletes the block, creates the explosion with the block's own definition
   ```
2. Public only: `if (!w.Armed) w.Arm(); w.SetNewCountdownTime(TimeSpan.Zero);` and if not yet counting `w.StartCountdown();`.
   `SetNewCountdownTime` (:118) stops and restarts only when `CountdownActive`; `StartCountdown()` silently does nothing when unpowered
   (:95-102), so a dead-power warhead cannot be forced this way. Fires on the next timer tick, not the same call.
3. No block needed: `session.Get<IExplosions>().CreateExplosionAsync(new ExplosionHit(def, at, damageScalar:, radiusScalar:), (PhysicsMaterialDefinition)null!, applyDamage:true).SkipWait()`
   as `DarkPassage.cs` does (no visual without a material; add `IExplosionEffects.CreateExplosionEffect(at, normal, radius, compositeDef, null, false)` for the look).
   For a drive overload use def `e17de747-...` and composite of Warhead250 (`Warhead250_ServerComposition`; its id not read, take it from `Blocks/Warheads/250/Warhead250.partialdef` "ServerComposite").

### Detect an explosion near a point
`ExplosionsServerSessionComponent` (`GameSystems/Explosions/ExplosionsServerSessionComponent.cs`) fires a DCS signal after it has queried the physics sphere:
```csharp
// :34  public class OnBlastWaveSignal : SignalAttribute { delegate void ExternalApi(Entity entity, Vector3D center, float radius, ExplosionDefinition definition);
//                                                         static void Subscribe(Entity entity, ExternalApi) / Unsubscribe(...) }
ExplosionsServerSessionComponent.OnBlastWaveSignal.Subscribe(session.SessionComponents, OnBlast);   // SessionComponents is the entity holding the session components (Session.cs:60)
void OnBlast(Entity _, Vector3D center, float radius, ExplosionDefinition def) { /* radius = BlastWaveRadius = ExplosionRadius * BlastWaveCoefficient; def.Guid tells which blast */ }
```
- Fired from `ApplyExplosionAsync` (:176) for EVERY explosion that applies damage: our own `DarkPassage` blasts, grenades, block destruction. Filter by `def.Guid`
  (613fb81e = Warhead50, e17de747 = Warhead250) and ignore our own (set a flag around our `CreateExplosionAsync`, or tag by position/time).
- It runs after `await Scene.MoveToDCS<OnContactHitProcessing>()` (:175): do almost nothing in it, push `(center, radius, guid)` onto a queue and read the queue in our Session.Update postfix.
- The game's own client uses the same signal (`Game2.Client/.../ExplosionEffectsSessionComponent.cs:187`, `[Clients][OnBlastWaveSignal]`).
- For a warhead you were tracking: the block entity vanishes (`Gone()`) at the start of `DestroyAndExplode`, a frame or so before this signal; remember its last position.
- Unverified: whether `Subscribe` from plugin code is accepted when the session entity has `ExternalHandlers == EmptyExternalHandlers` (the Subscribe code upgrades it, `EntityInternalSignalsApi.cs:48-71`, so it should be).

---------------------------------------------------------------------------------------------------------------
## 2. CUTTING A SHIP IN TWO

### How the game splits
The game splits by itself, from block removal only. There is no public SplitGrid.
1. Anything that removes a block ends in `CubeGridComponent.RemoveBlock(block)` (`CubeGrids/CubeGridComponent.cs:1679`) which is
   `HierarchyComponent.RemoveChild(block.Entity)` (`VRage.Core.Game/.../HierarchyComponent.cs:160`; default `destroy:true` = `Session.MarkEntityForClose(child)`, so the block entity is closed at end of frame).
   Users: creative/admin delete (`GameSystems/BlockPlacement/BlockPlacerNetworkStories.cs:3852` DeleteBlocksInVolume, `:4834` DeleteBlockImpl), `CubeBlockComponent.KillBlock` (:4810),
   which `CubeBlockDestroyer` (`CubeBlocks/CubeBlockComponent.cs:3013`) calls for damage death (`Destroy`) and demolish (`Demolish`).
2. Closing the block runs `RemoveBlockInternal` (`CubeGridComponent.cs:1652`) which writes `BlocksChangedTag`; the job `CommitBlockChanges` (`:1795`, `[GridUpdateOrder.BlocksChanged.Job]`) then runs `CommitBlockChangesImpl` (:1834) which calls
   `_cubeBlockStorage.UpdateBlockChanges` = `BlockOctreeComponent.UpdateBlockChanges` (`BlockOctrees/BlockOctreeComponent.cs:1420`) then `UpdateGridConsistency` (:2070).
3. If connectivity (mount points, not mere adjacency) broke, `CollectDisconnectedBlocks` (:2596) keeps the group with the MOST blocks in the original grid (:2618, :2630) and returns the other groups; `SplitDisconnectedBlocks` (:2576) then:
   `BeforeSplitGrid` -> `CubeGridSplitterComponent.BeforeSplitGrid` (`CubeGrids/CubeGridSplitterComponent.cs:76`) serializes each group into an `EntityBundle` (clones blocks, new entity ids, `SpawnedFromSplit=true`),
   `_grid.RemoveBlock` for every moved block, then `AfterSplitGrid` (:139) does `_spawner.SpawnBundle(bundle)` and fires `SplitGridSpawnedSignal(newEntity)` (`CubeGridComponent.cs:145`).
   So: split happens inside the BlocksChanged job of the frame AFTER the removal is committed (blocks close at end of frame N, job runs N+1). The new grid exists at once (spawned in the job), its blocks are copies.
4. Respects `GridConsistencySessionComponent.AllowGridSplittingOnAdddition/AllowInitialGridSplitting` (additions/loading only). Removal always splits.

### Finding the resulting grids
- Before removing, subscribe on the ORIGINAL grid entity: `CubeGridComponent.SplitGridSpawnedSignal.Subscribe(gridEntity, (Entity old, Entity piece) => pieces.Add(piece));` (`CubeGridComponent.cs:145-157`), `Unsubscribe` after.
- Or diff `session.GetEntitiesOfType<CubeGridComponent>()` a frame or two later (new grids have `SpawnedFromSplit == true`, `CubeGridComponent.cs:1197`).
- Several pieces are possible if the cut leaves islands. The biggest group stays as the original entity (not necessarily the half you want to call "front").

### What carries over
- Transform, motion type, linear and angular velocity: `CubeGridComponent.CopyGridDataToNewEOB` (:1903) writes `WorldTransformComponent.Transform`; `GridPhysicsComponent.CloneGridPhysicsToNewGrid` (`Physicss/GridPhysicsComponent.cs:478`)
  and `RigidBodyComponent.Serialize` (`VRage.Physics/.../RigidBodyComponent.cs:282-287`) copy `LinearVelocity`/`AngularVelocity` verbatim from the parent body.
  They are NOT adjusted to the piece's centre of mass, so a spinning ship's pieces start with the parent's linear velocity and the same spin. Fix by writing `RigidBodyData` on each piece after the split if you want them to drift apart (we already do `e.Data.TryWrite(new RigidBodyData(v, w))`, `Travellers.cs:234`).
- Ownership (`OwnershipComponent.cs:162`), bone/armour deformation (`BoneStorageBaseComponent.cs:696`, `GridDamageReceiverComponent.cs:233`) are cloned. Mass, inertia, layer (Grids/HeavyGrids) are recomputed by `GridMassComputer`/`GridPhysicsComponent.OnGridMassChanged`.
- A piece split off a STATIC grid runs the anchoring test almost at once (`ConvertGridToDynamicWhenNotAnchoredComponent.cs:288-304`): relevant to stations only.
- Pilots: `SeatComponent.Serialize` stores the pilot in the seat's builder and `OnBundleAddedToScene` seats him again (`Pilotable/SeatComponent.cs:445-470`), so a seat that moves with a whole piece should keep its pilot. Unverified in play.
  A seat that is REMOVED (part of the seam) calls `UnsetPilotServer` (`SeatComponent.cs` `OnBeforeRemovedFromScene`): the pilot is thrown out, not killed (kill only if `EffectiveBuildProgress <= 0`).
- Subgrids (rotor/piston/hinge heads, connectors): they are separate entities referenced from blocks; the splitter keeps references to outside entities (`externalPairings`) but nothing in the code re-attaches mechanical constraints. Unverified; avoid putting the seam through mechanical or connector blocks, and move all of `Travellers.Members` as now.
- Characters standing inside are not bundled; they keep their own entity and fall with the physics.

### Removing chosen blocks from server code
```csharp
CubeGridComponent grid = gridEntity.Get<CubeGridComponent>();
grid.RemoveBlock(block);                                              // silent delete, no debris, no loot, no explosion, no CanDamage check (what creative delete does)
new CubeBlockComponent.CubeBlockDestroyer().Destroy(block, null, spawnFractures: true);   // damage death: loot spawn, OnDestroyed (armed warheads and fuel tanks go off), debris, BlockDestroyed signal, then KillBlock
gridEntity.Get<GridDamageReceiverComponent>().DestroyBlock(block);   // GridDamageReceiverComponent.cs:198 = DealDamage(float.MaxValue); refused in safe zones (IGameplayRules.CanDamage, :155-160)
```
`CubeBlockDestroyer` is stateless and public (`CubeBlockComponent.cs:3013`); the game also registers it as the `ICubeBlockDestroyer` external service (`InProcessGameServicesComponent.cs:80`), so `session.Get<ICubeBlockDestroyer>()` probably works (unverified).
Debris from `spawnFractures:true` costs physics objects: use it for 10 to 30 seam blocks, `RemoveBlock` for the rest.
No direct "split these blocks into a new grid" call exists. There is a private route (reflection into `CubeGridSplitterComponent.BeforeSplitGrid(PooledList<HashSet<CubeBlockComponent>>)` then `grid.RemoveBlock` each moved block then `AfterSplitGrid()`;
`__signalTableOffset` is public), which would split with NO kerf, but it bypasses the octree and leaves one frame with duplicate blocks. Unverified and fragile: use only if a kerf is unacceptable.

### Recipe for ~2000 blocks along a plane (kerf method, recommended)
Cell size is 0.25 m (`CubeGridCoords.CELL_SIZE`, `CubeGrids/CubeGridCoords.cs:17`). Block bounds are `block.AABB` (BoundingBoxI in cells, `CubeBlockComponent.cs:4074`); `CubeGridCoords.GridToLocal(BoundingBoxI)` gives metres in grid space.
1. Take the plane in grid-local space (transform the world plane with the grid's `WorldTransform` inverse).
2. For each grid in the ship (`Travellers.Grids`), for each block in `CubeBlockStorage.GetAllCubeBlocks()` (skip nulls): take the metre box of `block.AABB`, compute the min and max signed distance of its 8 corners; if `min <= k && max >= -k` it is a SEAM block.
   `k` must make the removed layer thick enough that no remaining pair can touch across the plane: axis-aligned plane on a cell boundary needs `k >= 0.125`; an oblique plane needs `k >= 0.22` (half of the cell diagonal 0.433). Use 0.25 and expect 1 to 2 layers of blocks (a few hundred of 2000) gone.
   Large blocks (up to 5x5x5 cells) straddling the plane are removed whole. Skip or accept mechanical blocks, connectors and seats on the seam (see above).
3. Subscribe `SplitGridSpawnedSignal` on each grid, then remove all seam blocks in the SAME frame (one batch = one octree update = one split): `RemoveBlock` for most, `Destroy(..., spawnFractures:true)` for a few random ones for debris.
   Blocks close at end of frame, the split runs in the next frame's BlocksChanged job: expect pieces 1 to 2 frames later. All in one frame is important: removing across several frames splits several times.
4. When the pieces arrive: classify each by which side of the plane its centre is on; write velocities per side (front half keeps going, back half drifts or is "wrecked"); then move/teleport them as our code does for travellers. Pieces on the far side of the horizon go to the tunnel with `Travellers.Move`.
5. Cost: the smaller half is serialized, cloned and spawned in one job. For 2000 blocks expect a visible hitch (single frame, size unmeasured); not splittable across frames. Do it at a moment a hitch is hidden (blast flash).
- Threading: do steps 2-3 from the same place the existing server code runs (after `Session.Update`, DCS thread; `GetEntitiesOfType` asserts it). The game's own network story does the same work on the server session thread. No job/phase attributes needed.

---------------------------------------------------------------------------------------------------------------
## 3. COLLISIONS (disable between grids for a few seconds)

Two mechanisms exist in `VRage.Physics`. Both are DCS data on the body entity, applied by `HavokSessionComponent.OnUpdateBodyCollisionFilterInfo`
(`VRage.Physics/.../HavokSessionComponent.cs:1511-1521`, runs on `OnChanged(EntityLayerData)` and `OnAdded/Changed/Removed(GroupCollisionFilterData)`, rebuilds collision caches, so live contacts are dropped).

### A. Entity layer: one grid against everything of a class (simplest)
```csharp
IPhysics physics = session.Get<IPhysics>();
physics.TryGetEntityLayer(grid.DEntity, out StringId before);   // IPhysics.cs:364   (usually "Grids" or "HeavyGrids")
physics.SetEntityLayer(grid.DEntity, new StringId("PistonSubpart") /* or StringId.Get */);   // IPhysics.cs:374; HavokSessionComponent.cs:1184 = Data.Set(EntityLayerData)
...later: physics.SetEntityLayer(grid.DEntity, before);
```
- Layer pair rules are in `System/Configurations/EntityLayerConfigurationOverride.partialdef`: `PistonSubpart` has interaction `None` with `Grids`, `HeavyGrids`, `PistonSubpart` and `Backpacks`.
  So a ship moved to layer `PistonSubpart` passes through every other ship (and through its own kind), but still collides with voxels (not listed) and, unverified, with characters. This is the cleanest "do not obstruct" switch.
- `GridPhysicsComponent.OnGridMassChanged` (`Physicss/GridPhysicsComponent.cs:965-985`) only flips Grids <-> HeavyGrids when the CURRENT layer is one of those two, so it will not fight a custom layer. Restore the saved layer yourself afterwards.
- Apply to every grid of the group (`Travellers.Grids`, which comes from `FindConnectedEntities` with constraints included), or a docked/rotor grid still collides with the target.
- Side effects to test: raycasts and damage use layer filters (`EntityLayerFilter`), so projectiles and the grinder may no longer find a ghosted ship; the block placer and "supported by" detection for characters may also use the Grids layer (not read). Test with a person standing on the ghosted ship.

### B. Group filter: one pair of grids (or one set against another)
`Keen.VRage.Physics.Data.GroupCollisionFilterData` (`VRage.Physics/Keen.VRage.Physics.Data/GroupCollisionFilterData.cs`), 3 ints packed: `SystemGroupId` (15 bits), `SubsystemId` (5), `SubsystemNotToCollideWith` (5).
Two bodies skip each other only if they share the same non-zero `SystemGroupId` and one's `SubsystemNotToCollideWith` equals the other's `SubsystemId`. Bodies without the data behave as all zero (normal rules).
```csharp
int g = physics.AllocateCollisionSystemGroupId();      // IPhysics.cs:396, HavokSessionComponent.cs:1222 (1..32767)
a.Data.Set(new GroupCollisionFilterData { SystemGroupId = g, SubsystemId = 1, SubsystemNotToCollideWith = 2 });
b.Data.Set(new GroupCollisionFilterData { SystemGroupId = g, SubsystemId = 2, SubsystemNotToCollideWith = 1 });
// undo: a.Data.TryRemove<GroupCollisionFilterData>();
```
Precedent in the game: `WheelCornerModuleComponent.SetupWheelGroupCollisionFilter` (`MechanicalBlocks.Wheels/WheelCornerModuleComponent.cs:1551-1571`) does exactly this for a grid and its wheel bodies.
Catch: a grid with wheels ALREADY has `GroupCollisionFilterData` for its wheel group; overwriting it makes its wheels collide with the hull. Check `Data.TryGet<GroupCollisionFilterData>` first, and if present fall back to A for that grid.
Group-A against group-B (many grids) works by giving every grid of the traveller group sub 1 / not-collide 2, every bystander within range sub 2 / not-collide 1 (only 31 subsystems: A-versus-everyone is not expressible, use A).

### Not recommended
- `IPhysics.SetBodyCollider(body, collider)` (`IPhysics.cs:100`): grids own a sparse composite collider (`GridPhysicsComponent._sparseCollider`); replacing it breaks the grid.
- `SetBodyMotionType` (:153): static/kinematic changes mass behaviour and drift.
- Constraint-level "no collision" and `HkBodyWithUserData` "do not collide body" (`HkCollisionFilter.CHECK_DO_NOT_COLLIDE_BODY_BIT`) are per-compound-instance (`ICompoundCollider.SetInstanceDoNotCollideWith`, `Colliders/ICompoundCollider.cs:92`): used for sub-colliders, not whole bodies. Not investigated further.

### People aboard and docked grids
- A and B only touch ship-versus-ship contacts. A character's own layer is `Characters`; A does not change it. People inside keep their floor if the ship keeps colliding with `Characters` (unverified, see side effects).
- Docked grids (connector, rotor, merge) are separate bodies joined by constraints: ghost the whole connected set (A) or they will bump the target while the root passes.
- A bystander that is itself in `Travellers` (inside the same lane) is already moved with the group.

---------------------------------------------------------------------------------------------------------------
## 4. HOLOGRAM (client, every frame, no debug mode)

Use the game's own 3D UI drawer: `Game2.Client/Keen.Game2.Client.GameSystems.UI3D/UI3DSessionComponent.cs`. It is what block placement outlines, the mission area box, copy selection and
voxel hand axes use (`BlockPlacerEntityComponent.cs:1654` DrawPlacementPreview, `MissionAreaBoxRenderComponent.cs:77` DrawSelectionOutline, `VoxelHandRenderComponent.cs:356` DrawLine).
It builds a camera-relative mesh each frame with the stock materials `UI3DMaterial` (cf2f28b4, in front of geometry) and `UI3DMaterialNondepth` (eee39281, behind), emissive, no mesh of our own.

World-space helpers (extension methods, `UI3DDefaultRendering.cs`; positions are world `Vector3D`, converted with `CameraTransform` inside):
```csharp
ui3d.DrawLine(Vector3D a, ColorSRGB ca, Vector3D b, ColorSRGB cb, float thicknessMetres, UI3DSessionComponent.DepthBehavior.Both);    // :504
ui3d.DrawHighlightOutline(OrientedBoundingBoxD box, ColorSRGB c, float thickness, float cornerRatio);                                 // :26  corner brackets
ui3d.DrawSelectionOutline(box, colorFront, thickFront, colorBehind, thickBehind, dashBehind);                                         // :48  full 12 edges + dashed part behind geometry
ui3d.DrawPlacementPreview(box, c, thickness, cornerRatio, dashRatio);                                                                 // :107 corners + dashed edges
ui3d.DrawSensorField(box, c, thickness, cornerRatio, dashRatio, faceTransparency);                                                    // :68  as above plus faint solid faces (a "hologram" cube)
ui3d.DrawQuad(...) / DrawTriangle(...)                                                                                                // :462/:434 filled faces
```
`DepthBehavior` is `InFront | Behind | Both` (`UI3DSessionComponent.cs`). A ring = N `DrawLine` segments (no circle call exists). The instance methods (`DrawLine` :492 with per-vertex colours,
`DrawDashedLine` :540, `AddText` :585 for labels) take camera-space metres.

### The timing rule (the one trap)
Draw calls assert `_readyForDrawing`, which is true only between `UpdateTransform()` (`[UpdateJob]`, `:314`, after `RenderCameraUpdate`) and `Draw()` (`[RenderJob]`, `:305`). Our code that runs from `Session.Update`
is outside that window. Recommended: a Harmony postfix on the public instance method `UI3DSessionComponent.UpdateTransform` (same style as `Hooks.cs`, `f.Postfix("Keen.Game2.Client.GameSystems.UI3D.UI3DSessionComponent", "UpdateTransform", ...)`)
that receives `__instance` and draws from state we keep (current slider values, drive transform). Wrap in try/catch (an assertion there would be per frame). Unverified: that the job invocation stub does not inline `UpdateTransform` (it calls it through `InstanceBind<>.Instance.UpdateTransform()`, so a Harmony patch should apply).
The state it needs is the local player's selected drive and its sliders; compute the box as `OrientedBoundingBoxD(centre, halfExtents(50,50,50), station orientation)` offset by the (x,y,z) sliders and rotated by the 4th slider.
`UI3DSessionComponent.SetUI3DEnabled(false)` hides everything (:300): do not call it.

### Alternative: our own mesh
`FieldMesh.cs` builds `RuntimeMeshData<VertexFormatPositionUV0Packed, VertexFormatNormalTangentPacked, VertexFormatNull>` and `FieldMaterial.cs` adds a `SafeZoneFieldMaterialDefinition` through `RenderEngineComponent.Instance.CommandBuffer.MaterialSystem_AddRuntimeMaterial`.
The stock unlit transparent state that suits a hologram on that path is the safe-zone material state `6566e25c-7571-4f2b-b74b-3298226a80e6` (`FieldMaterial.SafeZoneState`, used by the non-shader fallback with texture `6ce42f1a-...`).
A wire cube there means 12 thin quads (ribbons) and per-change mesh rebuilds; it is more work than UI3D and has no depth-aware dashed part. `IDrawBatch` (`VRage.Render/.../IDrawBatch.cs`) is 2D screen-space only (DrawLine takes `Vector2`): usable only by projecting by hand. The debug builder
(`IDebugDrawProvider.GetBuilder(entity).AddLine/AddAABB`, seen in `TimerExplosiveBlockComponent.cs:135`) is gated by the debug menu: not for players.

---------------------------------------------------------------------------------------------------------------
## 5. SLIDERS (BlockDetailModel)

- `[Slider]` is `SliderAttribute(Type? funcType = null)` (`VRage.Library/.../PropertyInspector/SliderAttribute.cs`), just "show a number as a slider with the range from `[Range]`".
- `RangeAttribute<T> where T : struct, INumber<T>` (`VRage.Library/.../Validation/RangeAttribute.cs`) has four constructors: `(T min, T max)`, `(string minMember, T max)`, `(T min, string maxMember)`, `(string minMember, string maxMember)`, plus `RangeMode` (`InIn` default, `ExIn`, ...).
  Nothing restricts it to positive numbers, so `[Range(-100f, 100f)]` works on a float. The game does it: `GravityGeneratorBlockDetailModel.cs:1059` `[Slider(null)][Range<float>("MinGravityStrength","MaxGravityStrength", RangeMode.InIn)]`,
  `HingeBlockDetailModel.cs:1730` `[Range<float>("VelocityMin","VelocityMax", RangeMode.InIn)]` (hinge speed runs negative). The member names are looked up on the same model (`GetRangeLimitMember`: `member.GetParent().GetMember(identifier)`).
  Our alias `RangeAttribute = RangeAttribute<float>` therefore allows `[Range(-100f, nameof(MaxOffset))]` or `[Range(nameof(MinOffset), nameof(MaxOffset))]` as long as the referenced properties are `[Notify][InheritAllToProperty][HideInInspector]` floats like `MaxJumpKm`.
- Shown only under a condition: `[ShowInInspectorWhen(memberName, ShowWhen.True|False)]` (`Visibility/ShowInInspectorWhenAttribute.cs`). The member must be a bool property of the same model or a public parameterless method returning bool
  (`ConditionalInspectorAttributeExtensions.TryGetPropertyResult/TryExecuteMethod`). `ShowWhen` has only `False` and `True`.
  ONE condition per property: `PropertyAttribute` has `AllowMultiple = false` (`PropertyAttribute.cs:8`). For "station AND something", add a computed bool (`[Notify][InheritAllToProperty][HideInInspector] bool _showHologram`) that the server sets, or a method:
  `public bool ShowStationOffsets() => IsStation && ...;` and `[ShowInInspectorWhen(nameof(ShowStationOffsets), ShowWhen.True)]`. Same for `WritableInInspectorWhen`.
- Slider precision/step: no step attribute was found on `SliderAttribute` (only the optional `funcType` with value/inverse functions for non-linear scales). Whole numbers need rounding in the server setter. A "rotation" slider can be `Range(-180f, 180f)` in degrees.
- The four station sliders therefore: `[Notify, SyncFromClients, InheritAllToProperty, Label("Offset X (m)"), Slider, Range(-100f, 100f), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)] private float _offsetX;` and the same for Y, Z and `Range(-180f,180f)` for rotation. Not run.

---------------------------------------------------------------------------------------------------------------
## 6. FACTIONS

- `IFactions` (`GameSystems/Factions/IFactions.cs`) has one method: `bool InSameFaction(IdentityId a, IdentityId b)`. `FactionsSessionComponent` also exposes `Faction? TryGetFactionOf(IdentityId)` (:35), `IsFactionIdentity` (:47).
  `InSameFaction` is true only if BOTH have a faction and it is the same one (:67-79). Today the world has ONE default faction that every player joins (`DefaultFaction`, `CreateDefaultFactionForExistingPlayers`, `OnPlayerCreated` :99-125),
  so in practice every pair of players is "same faction" and "faction" mode would equal "everyone" until the game adds real factions. A faction itself has an `IdentityId` (`Faction.Identity`) and can own entities.
- Grid to identity: `grid.Get<OwnershipComponent>().Owner` (`GameSystems/Ownership/OwnershipComponent.cs:129`, as `GateLinks.Shared` does). `IdentityId` default (0) means unowned: `InSameFaction` then false.
- Player/character to identity: the game's own helper is `GetOwnerOf(entity)` = `entity.GetTopLevelParent().TryGet<OwnershipComponent>()?.Owner` (`IdentitiesSessionComponent.cs:577`, private, used by `TryGetClientFromEntity` :474 which is public and gives the `ClientId`).
  Characters carry `OwnershipComponent`. Careful: `GetTopLevelParent()` of a SEATED character is the ship, so it yields the ship owner; for the pilot himself read `character.TryGet<OwnershipComponent>()?.Owner` directly.
  Reverse: `IdentitiesSessionComponent.GetIdentityFromClient(ClientId)` (:447), `TryGetClientFromIdentity` (:457), `GetPlayerIdentityIds()` (:493), `IsNPC(IdentityId)` (:518).
- Recommended "same group" check for tunnel sharing:
  ```csharp
  static IdentityId Who(Entity e) => e.TryGet<OwnershipComponent>()?.Owner ?? default;
  bool Same(Session s, Entity a, Entity b) { var x = Who(a); var y = Who(b); return x == y || s.Get<IFactions>().InSameFaction(x, y); }
  ```
  with `x == default` treated as "not shared".

---------------------------------------------------------------------------------------------------------------
## Not found / not verified
- No class named Warhead or a direct "detonate now" method; the protected `DestroyAndExplode` via reflection is the only no-power route. The Warhead250 server composite guid was not read.
- No public split API; a no-kerf split is only reachable by reflection into `CubeGridSplitterComponent`, untested.
- Not verified in play: pilots surviving a split inside a moved seat; mechanical subgrids across a split; cost of splitting 1000+ blocks; whether `Session.Get<ICubeBlockDestroyer>()` resolves.
- Layer defaults for pairs not listed (e.g. `PistonSubpart` with `Characters`/`Voxels`) were not found; the base layer config (guid `26c13b1c-...`) is not in the SDK index. Ghosting a ship needs a play test with a person aboard and a projectile hit.
- `LayerInteractionType` values are `None, APushesB, BPushesA, Both` (`VRage.Core.Game/.../LayerInteractionType.cs`); layer names for index 0 and the full list were not read.
- Slider step/precision attribute not found. Harmony patch on `UI3DSessionComponent.UpdateTransform` not tried.
