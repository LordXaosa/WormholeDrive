using Keen.VRage.Library.Utils; using Keen.VRage.Library.Definitions; using System.Reflection; using System.Runtime.CompilerServices;
using Keen.VRage.Library.Filesystem;
static class GameServices {
  static Keen.VRage.Core.Worlds.DefaultWorldsComponent _worlds;
  // The object GameDataServicesComponent provides to the World set, built without its scene.
  public static void Add(Host host, ref ServiceLocatorContext.Builder b) {
    if (_worlds == null) {
      FileSystem.AppData.RegisterContainerType<Keen.VRage.Core.Worlds.WorldSessionSaveGameMetaData>("SaveGames", singleton: false, new Keen.VRage.Library.Filesystem.StorageManagers.MaxCountBackupPolicy(5));
      _worlds = new Keen.VRage.Core.Worlds.DefaultWorldsComponent();
      typeof(Keen.VRage.Core.Worlds.DefaultWorldsComponent).GetField("_projectManager", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_worlds, host.Engine.Get<Keen.VRage.Core.EngineComponents.ProjectManagerEngineComponent>());
      typeof(Keen.VRage.Core.Worlds.DefaultWorldsComponent).GetMethod("Init", BindingFlags.Instance | BindingFlags.NonPublic, Type.EmptyTypes).Invoke(_worlds, null);
    }
    ((IDefinitionLoadingServiceProvider)_worlds).AddServices(ref b);
    var t = Type.GetType("Keen.Game2.Simulation.RuntimeSystems.CoreScenes.GameDataServicesComponent, Game2.Simulation", true);
    var o = RuntimeHelpers.GetUninitializedObject(t);
    var f = BindingFlags.Instance | BindingFlags.NonPublic;
    var pf = t.GetField("_physicsEngine", f); pf.SetValue(o, host.Engine.Components.First(c => pf.FieldType.IsInstanceOfType(c)));
    t.GetMethod("Init", f, Type.EmptyTypes).Invoke(o, null);
    ((IDefinitionLoadingServiceProvider)o).AddServices(ref b);
  }
}
