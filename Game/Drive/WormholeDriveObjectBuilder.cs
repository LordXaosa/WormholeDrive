using Keen.VRage.Library.Serialization;

namespace WormholeDrive.Game.Drive;

/// <summary>What a wormhole drive keeps in the save.</summary>
[Serialize]
public partial class WormholeDriveObjectBuilder
{
    public float JumpKm = 500f;
    public float GateMetres = 25f;
    /// <summary>Stable name of this drive, for station gates to find each other after a reload.</summary>
    public string GateId = "";
    /// <summary>The station drive this one is linked to, kept while the gate is open.</summary>
    public string PartnerId = "";
    public bool GateOpen;
    /// <summary>The drive's own charge, kJ.</summary>
    public double StoredKj;
    public float CooldownLeft;
    /// <summary>Where a station's gate stands against the drive (Rules/GatePlace.cs).</summary>
    public float GateRight;
    public float GateUp;
    public float GateAhead;
    public float GateTurn;
    /// <summary>The heat of its core (Rules/CoreHeat.cs).</summary>
    public double Heat;
    public double HeatClimb;
    public bool HeatTripped;
    /// <summary>Which alarm it sounds (Rules/AlarmSounds.cs).</summary>
    public string Alarm = "";
}
