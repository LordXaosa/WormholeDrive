using System.Collections.ObjectModel;
using Keen.Game2.Simulation.StreamedUI.Terminal.ControlPanel.BlockDetails;
using Keen.VRage.Library.UI;
using Keen.VRage.Library.UI.PropertyInspector;
using Keen.VRage.Library.UI.PropertyInspector.Visibility;
using Keen.VRage.Multiplayer.Annotations;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Toolbar;

using RangeAttribute = Keen.VRage.Library.Serialization.Validation.RangeAttribute<float>;

namespace WormholeDrive.Game.Drive;

/// <summary>
/// The wormhole drive's page in the control panel, shared by the server and the players' games. Ships see a jump distance;
/// stations see a gate size and a list of stations to link to. Both buttons also go on cockpit hotbars.
/// </summary>
[Replicate]
[BlockDetailDisplayMode(DisplayMode.Controls | DisplayMode.StatusInfo)]
[NoTextKeyValidation]
public partial class WormholeDriveDetailModel : BlockDetailModel
{
    [Notify, InheritAllToProperty, Label("Wormhole drive"), Multiline, ReadOnlyInInspector]
    private string _status = "";

    // The details beside the panel (Game/Client/DriveStatusView.cs): what it needs and what there is, each with how it stands (Rules/Need.cs).
    [Notify, InheritAllToProperty, HideInInspector]
    private string _detailTitle = "";
    [Notify, InheritAllToProperty, HideInInspector]
    private string _detail1 = "";
    [Notify, InheritAllToProperty, HideInInspector]
    private int _level1;
    [Notify, InheritAllToProperty, HideInInspector]
    private string _detail2 = "";
    [Notify, InheritAllToProperty, HideInInspector]
    private int _level2;
    [Notify, InheritAllToProperty, HideInInspector]
    private string _detail3 = "";
    [Notify, InheritAllToProperty, HideInInspector]
    private int _level3;
    [Notify, InheritAllToProperty, HideInInspector]
    private string _detail4 = "";
    [Notify, InheritAllToProperty, HideInInspector]
    private int _level4;

    [Notify, InheritAllToProperty, HideInInspector]
    private bool _isStation;

    [Notify, InheritAllToProperty, HideInInspector]
    private float _maxJumpKm = 2000f;

    [Notify, InheritAllToProperty, HideInInspector]
    private float _maxGateMetres = 200f;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Jump distance (km)"), Slider, Range(1f, nameof(MaxJumpKm)), ShowInInspectorWhen(nameof(IsStation), ShowWhen.False)]
    private float _jumpKm = 500f;

    [Notify, InheritAllToProperty, HideInInspector]
    private float _maxOpenSeconds = 120f;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Stays open (s)"), Slider, Range(5f, nameof(MaxOpenSeconds)), ShowInInspectorWhen(nameof(IsStation), ShowWhen.False)]
    private float _openSeconds = 20f;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Close behind the first ship"), ShowInInspectorWhen(nameof(IsStation), ShowWhen.False)]
    private bool _closeBehind;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Gate size (m)"), Slider, Range(10f, nameof(MaxGateMetres)), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    private float _gateMetres = 25f;

    // Where the gate stands, against the drive. All at 0: ahead of the station, where there is room.
    [Notify, SyncFromClients, InheritAllToProperty, Label("Gate: right / left (m)"), Slider, Range(-100f, 100f), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    private float _gateRight;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Gate: up / down (m)"), Slider, Range(-100f, 100f), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    private float _gateUp;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Gate: ahead / behind (m)"), Slider, Range(-100f, 100f), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    private float _gateAhead;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Gate: turned (degrees)"), Slider, Range(-180f, 180f), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    private float _gateTurn;

    [Label("Link to station"), CollectionConfig("", CollectionDisplayMode.NameOnly, CollectionAccessOptions.None, CollectionLayoutMode.Dropdown, enableEmptyItem: true),
     ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    public ObservableCollection<string> Destinations { get; } = [];

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction, SelectedItemOf(nameof(Destinations))]
    private string? _destination;

    /// <summary>Whether the drive's own choice of coolant counts: the server allows either, and this drive needs cooling at all.</summary>
    [Notify, InheritAllToProperty, HideInInspector]
    private bool _picksCoolant;

    [Label("Cool with"), CollectionConfig("", CollectionDisplayMode.NameOnly, CollectionAccessOptions.None, CollectionLayoutMode.Dropdown, enableEmptyItem: false),
     ShowInInspectorWhen(nameof(PicksCoolant), ShowWhen.True)]
    public ObservableCollection<string> CoolantChoices { get; } = [];

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction, SelectedItemOf(nameof(CoolantChoices))]
    private string? _coolant;

    [Label("If that runs out"), CollectionConfig("", CollectionDisplayMode.NameOnly, CollectionAccessOptions.None, CollectionLayoutMode.Dropdown, enableEmptyItem: false),
     ShowInInspectorWhen(nameof(PicksCoolant), ShowWhen.True)]
    public ObservableCollection<string> BackupChoices { get; } = [];

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction, SelectedItemOf(nameof(BackupChoices))]
    private string? _backupCoolant;

    [Label("Alarm of the core"), CollectionConfig("", CollectionDisplayMode.NameOnly, CollectionAccessOptions.None, CollectionLayoutMode.Dropdown, enableEmptyItem: false)]
    public ObservableCollection<string> AlarmChoices { get; } = [];

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction, SelectedItemOf(nameof(AlarmChoices))]
    private string? _alarm;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Critical core explodes"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _criticalExplodes;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Drives need cooling"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _cooling;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Station drives need cooling"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _stationCooling;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Closing ring sets off blasts"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _ringBlast;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Closing ring cuts ships"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _ringCuts;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Warheads collapse wormholes"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _warheadsCollapse;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Pass through ships behind"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _passThroughBystanders;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Wormhole waits for ships"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _waitsForShips;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Dark passage from behind"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _darkPassage;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Only one drive per ship"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _oneDrivePerShip;

    [Notify, SyncFromClients, InheritAllToProperty, Label("Debug: Quick trips (12 s per 1,000 km)"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), NoToolbarAction]
    private bool _quickTrips;

    [Notify, InheritAllToProperty, HideInInspector]
    private bool _canOpen;

    [Notify, InheritAllToProperty, HideInInspector]
    private bool _canClose;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _openPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _closePresses;

    [Notify, InheritAllToProperty, HideInInspector]
    private bool _debugOn;

    [Notify, InheritAllToProperty, HideInInspector]
    private bool _canOpenBackwards;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _chargePresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _escortPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _blockPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _backwardsPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _showPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _heatPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _icePresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _hydrogenPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _drainPresses;

    [Notify, SyncFromClients, InheritAllToProperty, HideInInspector, NoToolbarAction]
    private int _alarmPresses;

    // Runs in the player's game: the press travels to the server as a counter that went up.
    [Button("Open wormhole"), Label("Open wormhole"), ActionIcon("ActionIconButton"), WritableInInspectorWhen(nameof(CanOpen), WritableWhen.True)]
    public void Open() => OpenPresses++;

    [Button("Close wormhole"), Label("Close wormhole"), ActionIcon("ActionIconButton"), WritableInInspectorWhen(nameof(CanClose), WritableWhen.True)]
    public void Close() => ClosePresses++;

    [Button("Show where the gate opens"), Label("Show where the gate opens"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(IsStation), ShowWhen.True)]
    public void ShowGate() => ShowPresses++;

    [Button("Try the alarm"), Label("Try the alarm"), ActionIcon("ActionIconButton")]
    public void TryAlarm() => AlarmPresses++;

    [Button("Charge now (debug)"), Label("Charge now (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void ChargeNow() => ChargePresses++;

    [Button("Open backwards (debug)"), Label("Open backwards (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True), WritableInInspectorWhen(nameof(CanOpenBackwards), WritableWhen.True)]
    public void OpenBackwards() => BackwardsPresses++;

    [Button("Escort ships (debug)"), Label("Escort ships (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void CallEscorts() => EscortPresses++;

    [Button("Block my way (debug)"), Label("Block my way (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void BlockTheWay() => BlockPresses++;

    [Button("Heat the core (debug)"), Label("Heat the core (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void HeatUp() => HeatPresses++;

    [Button("Put ice in the container (debug)"), Label("Put ice in the container (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void StockIce() => IcePresses++;

    [Button("Fill the hydrogen tanks (debug)"), Label("Fill the hydrogen tanks (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void StockHydrogen() => HydrogenPresses++;

    [Button("Empty ice and hydrogen (debug)"), Label("Empty ice and hydrogen (debug)"), ActionIcon("ActionIconButton"), ShowInInspectorWhen(nameof(DebugOn), ShowWhen.True)]
    public void Drain() => DrainPresses++;
}
