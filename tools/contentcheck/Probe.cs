using Keen.VRage.Core.EngineComponents; using Keen.VRage.Library.Definitions; using Keen.VRage.Library.Utils; using Keen.VRage.Library.Filesystem; using Keen.VRage.Library.Localization;
using Keen.VRage.DCS.ObjectBuilders; using Keen.Game2.Simulation.StreamedUI.Categories; using Keen.Game2.Simulation.GameSystems.Progression;
static class Probe {
  static readonly Guid Kind = new("7c8287e9-245d-528a-a52e-08caaf6c47f5"), Icon = new("16613c85-ff2f-5902-9fea-b1f0e0acc9b9"), Power = new("c669c459-2221-5805-8a6e-1c88c00051d0"), ServerPrefab = new("79b66adb-326f-5271-8891-5c82d8894afb"), ClientPrefab = new("c0e949ea-d2ab-5c3d-bc64-085889734dec"), Unlock = new("c7b8e669-e76b-4edb-aa18-8067d0340b96"), Group = new("4d56007b-e484-45a4-bf78-8e0226d535aa");
  public static void Merged(DefinitionSetManagerEngineComponent m) {
    foreach (var s in m.AvailableDefinitionSets) {
      var t = m.GetDefinitionLocator(s).GetDefinitionsAsync(); var d = t.GetAwaiter().GetResult();
      Console.WriteLine($"  {s}: {d.Count} definitions");
      foreach (var g in new[] { Kind, Power, Unlock }) if (d.TryGetValue(g, out var x)) Console.WriteLine($"    {g} {x.Type.Name} partial={x.PartialKind} flags={x.Flags} prio=[{string.Join(",", x.PriorityOverrides)}] partials={x.PartialDefinitions.Length}");
      foreach (var g in new[] { "e5a38bd7-892b-46b3-a4ac-e8bc4f3f2a3c" }) if (d.TryGetValue(new Guid(g), out var x)) Console.WriteLine($"    jumpdrive rotor1 model def in {s}");
    }
    var cc = Singleton<FileSystem>.Instance.ContentCache;
    Console.WriteLine("  icon -> " + (cc.TryTranslateResourceHandle(new ResourceHandle(in Icon), out var fh) ? fh.ToString() + " exists=" + fh.Exists() : "MISSING"));
  }
  public static void Core() { TextManager tm = Singleton<TextManager>.Instance; tm.InitializeBaseCulture(); Console.WriteLine("  text WormholeDrive = '" + tm.GetText(LocKey.FromString("WormholeDrive")) + "', vanilla GravityGenerator = '" + tm.GetText(LocKey.FromString("GravityGenerator")) + "'"); }
  static void Block() {
    var dm = Singleton<DefinitionManager>.Instance;
    if (!dm.TryGetDefinition(ServerPrefab, out Keen.VRage.Core.Game.Definitions.PrefabDefinition sp)) return;
    var cube = sp.Composition.TryGetDefinition<Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockComponent, Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockDefinition>();
    Console.WriteLine($"  block '{cube.UIData.Name}' size={cube.DisplaySize} pcu={cube.PCU} kind={cube.BlockKind?.Name} items={string.Join("; ", cube.Items.Select(i => i.Item.DebugName + " x" + i.Amount))}");
    foreach (var m in cube.GetType().GetProperties().Where(x => x.Name.Contains("Occup") || x.Name.Contains("Mass") || x.Name.Contains("Health") || x.Name.Contains("Bound"))) { try { Console.WriteLine("    " + m.Name + " = " + m.GetValue(cube)); } catch { } }
    foreach (var (name, id) in new[] { ("server", ServerPrefab), ("client", ClientPrefab) }) {
      if (!dm.TryGetDefinition(id, out Keen.VRage.Core.Game.Definitions.PrefabDefinition pf)) { Console.WriteLine("  " + name + " prefab MISSING"); continue; }
      Console.WriteLine("  " + name + " components: " + string.Join(", ", pf.Composition.Types.Select(t => t.Name)));
      Console.WriteLine("  " + name + " drive component present=" + pf.Composition.Types.Any(t => t.FullName == "WormholeDrive.Game.Drive.WormholeDriveComponent"));
    }
    Console.WriteLine("  unlocked at start in survival=" + dm.GetPostProcessor<ProgressionInitialUnlockPostProcessor>().AllBlocks.Contains(sp.Composition));
    dm.TryGetDefinition(Group, out BlockGroupDefinition g); Console.WriteLine("  subcategories: " + string.Join(", ", g.Subcategories.Select(x => x.Name + " tiles=" + x.Tiles.Length)));
  }
  /// What the G menu does (GScreen BlockGroupTileModel, TilesPanelViewModel): a tile per group, searched by the group's name and the block names of its first kind.
  public static bool Menu() {
    var dm = Singleton<DefinitionManager>.Instance; var tm = Singleton<TextManager>.Instance; bool good = true;
    string NamesOf(BlockGroupDefinition t) => tm.GetText(t.Name) + " " + string.Join(" ", t.BlockKinds[0].Blocks.Select(b => b.Definition<Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockComponent, Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockDefinition>().UIData.Name.ToString()));
    var tiles = dm.GetDefinitionsOfTypeAndDescendants<CategoryDefinition>().SelectMany(c => c.Subcategories.SelectMany(s => s.Tiles.OfType<BlockGroupDefinition>().Where(t => t.BlockKinds.Length > 0).Select(t => (Where: tm.GetText(c.Name) + " > " + tm.GetText(s.Name), Tile: t)))).ToList();
    foreach (string search in new[] { "wormhole", "jump", "jump drive", "gravity" }) {
      var hits = tiles.Where(t => NamesOf(t.Tile).Contains(search, StringComparison.InvariantCultureIgnoreCase)).ToList();
      Console.WriteLine($"  search '{search}': " + string.Join("; ", hits.Select(h => h.Where + " > " + tm.GetText(h.Tile.Name))));
      good &= hits.Any(h => (h.Tile.BlockKinds[0].Guid == Kind) == (search != "gravity"));
    }
    dm.TryGetDefinition(Group, out BlockGroupDefinition g); good &= g.BlockKinds.Length == 1; // the gravity generator's tile is its own again
    Console.WriteLine(good ? "G MENU OK" : "FAIL|the block can't be found in the G menu"); return good;
  }
  /// What the dark passage asks the game for (Game/Server/DarkPassage.cs).
  static void Blast() {
    var dm = Singleton<DefinitionManager>.Instance;
    bool a = dm.TryGetDefinition(new Guid("613fb81e-fe8d-40a7-9058-61c93c7cca4a"), out Keen.Game2.Simulation.GameSystems.Explosions.ExplosionDefinition blast);
    bool b = dm.TryGetDefinition(new Guid("84bbadcf-c97b-4a26-81b2-941d35e4dd3b"), out Keen.VRage.DCS.Definitions.EntityCompositeDefinition look);
    Console.WriteLine(a && b && blast.CollisionMaterial == null ? $"BLASTS OK: {blast.ExplosionRadius} m, wave x{blast.BlastWaveCoefficient}, {look.DebugName}" : $"FAIL|the small warhead: blast={a} look={b} material={blast?.CollisionMaterial}");
  }
  static void Jump() {
    var dm = Singleton<DefinitionManager>.Instance; var cc = Singleton<FileSystem>.Instance.ContentCache;
    foreach (var d in dm.GetDefinitionsOfTypeAndDescendants<Definition>()) if (cc.TryTranslateResourceHandle(new ResourceHandle(d.Guid), out var f) && f.Path.Contains("jumpdrive", StringComparison.OrdinalIgnoreCase)) Console.WriteLine($"  JD {d.Guid} {d.GetType().Name} {f.GetName()}");
  }
  public static void World() { Jump(); Block(); Menu(); Blast();
    var dm = Singleton<DefinitionManager>.Instance;
    Console.WriteLine("  kind found=" + dm.TryGetDefinition(Kind, out BlockKindDefinition k) + " blocks=" + k?.Blocks.Length);
    dm.TryGetDefinition(Group, out BlockGroupDefinition g); Console.WriteLine("  vanilla gravity group kinds: " + string.Join(", ", g.BlockKinds.Select(x => x.Name)));
    dm.TryGetDefinition(Power, out Definition p); Console.WriteLine("  powerable copy: " + p);
    var u = dm.GetConfiguration<ProgressionInitialUnlockConfiguration>(); Console.WriteLine("  initial unlock kinds=" + u.BlockKinds.Count + " contains ours=" + (k != null && u.BlockKinds.Contains(k)));
    Console.WriteLine("  initial unlock blocks total=" + dm.GetPostProcessor<ProgressionInitialUnlockPostProcessor>().AllBlocks.Count);
  }
}
/// The ship that comes as a test escort, read by the plugin's own code from this PC's workshop folder (Game/Server/Shipyard.cs).
static class EscortProbe {
  public static void Run(System.Reflection.Assembly plugin) {
    var yard = plugin.GetType("WormholeDrive.Game.Server.Shipyard", true); var any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    string shop = Path.GetFullPath(Path.Combine(Entry.G, @"..\..\..\workshop\content\1133870"));
    foreach (string id in new[] { "3759515974", "3837457715", "3826894160", "3664853177", "3649990662" }) {
      string folder = Path.Combine(shop, id); if (!File.Exists(Path.Combine(folder, "grid.json.vrb"))) { Console.WriteLine($"  escort {id}: not installed"); continue; }
      try { var b = (Keen.VRage.Core.Game.Systems.EntityBundle)System.Threading.Tasks.Task.Run(() => yard.GetMethod("Read", any).Invoke(null, new object[] { folder })).GetAwaiter().GetResult(); // on an ordinary thread, as in the game
        var r = (Keen.VRage.Core.Game.Systems.EntityBundle)yard.GetMethod("Ready", any).Invoke(null, new object[] { b, new Keen.VRage.Library.Mathematics.Vector3D(1000, 2000, 3000), new Keen.VRage.Library.Mathematics.Vector3(1, 2, 3), "test" });
        var r2 = (Keen.VRage.Core.Game.Systems.EntityBundle)yard.GetMethod("Ready", any).Invoke(null, new object[] { b, default(Keen.VRage.Library.Mathematics.Vector3D), default(Keen.VRage.Library.Mathematics.Vector3), "test 2" });
        if (r.Entities.Any(x => x != null && (r2.Entities.Contains(x) || b.Entities.Contains(x)))) throw new Exception("two copies share an entity: only one could be spawned");
        var g = r.RootBuilders[0].ObjectBuilders.Select(x => ((dynamic)x) is object v && v.GetType().GetProperty("Value") is { } vp ? vp.GetValue(v) : (object)x).Where(c => c != null).Select(c => c.GetType().Name + (c is Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss.GridPhysicsObjectBuilder p ? $" {p.MotionType} {p.LinearVelocity}" : c is Keen.VRage.Core.Game.Components.WorldTransformComponentObjectBuilder w ? $" {w.Transform.Position}" : c is Keen.Game2.Simulation.WorldObjects.CubeGrids.CubeGridObjectBuilder n ? $" \"{n.DisplayName}\"" : ""));
        Console.WriteLine($"ESCORT OK {id}: {r.Roots} grids, {r.Builders.Count} entities: {string.Join(", ", g)}"); }
      catch (Exception e) { Console.WriteLine($"FAIL|escort {id}: {(e.InnerException ?? e).ToString()[..Math.Min(1500, (e.InnerException ?? e).ToString().Length)]}"); }
    }
  }
}
/// The three drives as the game sees them: size, cost (exactly the recipe), tile, and the plugin's part on both sides.
static class DriveProbe {
  public static void Run() {
    var dm = Singleton<DefinitionManager>.Instance; var tm = Singleton<TextManager>.Instance;
    using var wanted = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory.Split("tools")[0], "tools", "content", "recipes.json")));
    foreach (var (name, key, server, client) in new[] { ("large", "Large", "79b66adb-326f-5271-8891-5c82d8894afb", (string)null), ("small", "Small", "6d3463ab-a799-51eb-af2d-65174a75a7ae", null), ("station", "Station", "7be2c7b1-8340-5658-99bd-9d287bc7e67f", null) }) {
      if (!dm.TryGetDefinition(new Guid(server), out Keen.VRage.Core.Game.Definitions.PrefabDefinition sp)) { Console.WriteLine($"FAIL|{name} drive: its prefab is missing"); continue; }
      var cube = sp.Composition.TryGetDefinition<Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockComponent, Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockDefinition>();
      var r = wanted.RootElement.GetProperty(key); double recipe = r.GetProperty("critical").EnumerateObject().Concat(r.GetProperty("optional").EnumerateObject()).Sum(p => p.Value.GetDouble()), cost = cube.Items.Sum(i => double.Parse(i.Amount.ToString()));
      bool ours = sp.Composition.Types.Any(t => t.FullName == "WormholeDrive.Game.Drive.WormholeDriveComponent"), old = sp.Composition.Types.Any(t => t.Name is "GyroscopeComponent" or "GravityGeneratorComponent");
      bool good = ours && !old && Math.Abs(recipe - cost) < 0.5;
      Console.WriteLine($"{(good ? "DRIVE OK" : "FAIL|drive")} {name}: '{tm.GetText(cube.UIData.Name)}' {cube.DisplaySize} m, {cost} parts (recipe {recipe}), tile {tm.GetText(cube.BlockKind.Name)}, plugin part={ours}, old function={old}");
    }
    // What a server's config asks for is what the block costs from then on.
    var plugin = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("WormholeDrive.Game.BlockCosts")).FirstOrDefault(t => t != null);
    if (plugin == null) { Console.WriteLine("FAIL|costs: the plugin isn't loaded"); return; }
    var config = plugin.Assembly.GetType("WormholeDrive.Rules.WormholeConfig");
    var parse = config.GetMethods().Single(m => m.Name == "Parse" && m.GetParameters().Length == 1);
    void Use(string json) => plugin.GetMethod("Apply").Invoke(null, new[] { config.GetProperty("Recipes").GetValue(parse.Invoke(null, new object[] { json })) });
    Use("{ \"Recipes\": { \"Small\": { \"Needed\": { \"Steel Plate\": 30, \"Motor\": 10 }, \"Finishing\": { \"Glass\": 10 } } } }");
    dm.TryGetDefinition(new Guid("6d3463ab-a799-51eb-af2d-65174a75a7ae"), out Keen.VRage.Core.Game.Definitions.PrefabDefinition small);
    var now = small.Composition.TryGetDefinition<Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockComponent, Keen.Game2.Simulation.WorldObjects.CubeBlocks.CubeBlockDefinition>();
    Console.WriteLine($"{(now.Items.Length == 3 && now.TotalItemAmount == 50 && now.OptionalItemAmount == 10 && now.MinFunctionalBuildProgress is > 0.79f and < 0.81f ? "DRIVE OK" : "FAIL|drive")} cost from the config: {now.Items.Length} kinds, {now.TotalItemAmount} parts, works at {now.MinFunctionalBuildProgress:0.000}");
    Use("{}");
  }
}
