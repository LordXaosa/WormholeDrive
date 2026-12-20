using System.Text.Json;

namespace WormholeDrive.Rules;

/// <summary>
/// Every rule a server can change (config.json). The game that runs the world reads it; players who join follow what the
/// server decides, and their own file only counts in their own worlds.
/// </summary>
public sealed record WormholeConfig
{
    private const int Newest = 13;   // 11: TunnelFlight, 12: Benchmark, 13: exit speeds, DarkSteering
    /// <summary>Which defaults the file was written with. Leave it alone: without it, values that were never changed are brought up to date.</summary>
    public int FileVersion { get; init; } = Newest;
    /// <summary>For testing: every drive's panel shows buttons and switches that charge, heat, cool, call test ships and change these rules. Anyone who can use a drive can use them.</summary>
    public bool Debug { get; init; }
    /// <summary>Once a minute, says in the log how long the mod's own work takes the server each tick.</summary>
    public bool Benchmark { get; init; }
    /// <summary>Look on GitHub every twelve hours for a newer release, and say so in the server's console and log.</summary>
    public bool CheckForUpdates { get; init; } = true;

    // Travel
    public double ShipMaxKm { get; init; } = 2000;
    public double ShipMinKm { get; init; } = 10;
    public double StationMaxKm { get; init; } = 4000;
    public double SecondsPer1000Km { get; init; } = 10;
    public double MinTripSeconds { get; init; } = 6;
    /// <summary>Nothing the pilot does in the first moments of a trip takes the ship out of it.</summary>
    public double GraceSeconds { get; init; } = 2;
    /// <summary>The throttle must be let go and then held this long to leave the wormhole early, so nobody does it by accident.</summary>
    public double SteerHoldSeconds { get; init; } = 1.5;
    /// <summary>A ship comes out as fast as it went in, but never slower than this, so it clears the exit.</summary>
    public double MinExitSpeed { get; init; } = 50;
    /// <summary>How fast everything comes out of a ship's wormhole (m/s), however fast it went in. 0: as fast as it went in.</summary>
    public double ShipExitSpeed { get; init; }
    /// <summary>The same for station gates, prebuilt ones too.</summary>
    public double StationExitSpeed { get; init; }
    /// <summary>Once a ship's nose is through, the wormhole draws it in until it goes at least this fast, so none ever stalls in an opening. 0: it doesn't.</summary>
    public double PullSpeed { get; init; } = 50;
    /// <summary>The ship keeps its exit speed this long, its dampeners waiting, so it isn't braked the moment it is out. Steering takes over at once.</summary>
    public double ExitHoldSeconds { get; init; } = 5;

    /// <summary>How fast ships fly on in the tunnel, all alike, so it is a flight and not a standstill (m/s). The trip takes as long whatever it is.</summary>
    public double CruiseSpeed { get; init; } = 100;

    // Mouths
    public double OpenSeconds { get; init; } = 20;
    /// <summary>How far in front of the ship's nose the wormhole opens.</summary>
    public double MetresAhead { get; init; } = 100;
    /// <summary>A ship's wormhole is this many times as wide as the ship.</summary>
    public double MouthScale { get; init; } = 2.5;
    public double MinMouthMetres { get; init; } = 20;
    public double MaxMouthMetres { get; init; } = 1000;
    public double CooldownSeconds { get; init; } = 120;
    /// <summary>Extra room kept between a wormhole and the edge of a planet's gravity.</summary>
    public double PlanetMarginKm { get; init; } = 1;
    /// <summary>Lets people without a ship fly through on their jetpack.</summary>
    public bool PeopleAlone { get; init; } = true;

    // Station gates
    public double GateDefaultMetres { get; init; } = 25;
    public double GateMaxMetres { get; init; } = 200;
    /// <summary>The game's own station-to-station fast travel is turned off while this is true.</summary>
    public bool ReplaceFastTravel { get; init; } = true;

    /// <summary>
    /// On: ships fly the tunnel for real, turning and leaning into its bends, going over and under its bridges and wandering a
    /// little in it, seen the same by everyone. Off: they go straight down it and each player's view only turns as if they flew.
    /// </summary>
    public bool TunnelFlight { get; init; } = false;

    // The dark passage: going into a ship's wormhole from behind
    /// <summary>Off: the back of a wormhole does nothing.</summary>
    public bool DarkPassage { get; init; } = true;
    /// <summary>It lasts this many times as long as the way through the front would.</summary>
    public double DarkTimeFactor { get; init; } = 1;
    /// <summary>It comes out anywhere within this distance of where it went in.</summary>
    public double DarkMaxKm { get; init; } = 10_000;
    /// <summary>Whether a pilot can steer out of it early, as out of any other tunnel: out somewhere near where they had got to. Off: it has to be sat out.</summary>
    public bool DarkSteering { get; init; } = true;
    /// <summary>About how much of the ship is gone when it does, 0 to 0.9.</summary>
    public double DarkDamage { get; init; } = 0.5;

    // What a wormhole does to those who are careless with it
    /// <summary>How big the blast is where the edge of a closing wormhole touches a ship, against a small warhead. 0: none.</summary>
    public double RingBlast { get; init; } = 1;
    /// <summary>A wormhole that shuts on a ship half way through cuts it in two. Off: the ship goes in whole.</summary>
    public bool RingCuts { get; init; } = true;
    /// <summary>A wormhole stays open for whoever is already on their way through it.</summary>
    public bool WaitsForShips { get; init; }
    /// <summary>A warhead that goes off in a wormhole collapses it, and an armed one goes off as it is taken in.</summary>
    public bool WarheadsCollapse { get; init; } = true;
    /// <summary>A collapsed wormhole whose generator (the drive, or a station) is intact builds itself again after a short wait, dropping anyone inside at where they had got to.</summary>
    public bool WarheadsRebuild { get; init; } = true;
    /// <summary>How long after a collapse until it builds again.</summary>
    public double RebuildSeconds { get; init; } = 6;
    /// <summary>A ship going through passes unharmed through ships behind the opening, instead of only pushing them aside.</summary>
    public bool PassThroughBystanders { get; init; } = true;

    // Prebuilt station gates: on world start, stand gates between stations by the game's own fast-travel links
    /// <summary>On a server, stand wormhole gates between stations that the game's fast travel already links, at world start. Only stations in neighbouring sectors are joined.</summary>
    public bool StationGateNetwork { get; init; }
    /// <summary>How wide those gates are.</summary>
    public double StationGateMetres { get; init; } = 50;
    /// <summary>How far past the station's force field each gate stands.</summary>
    public double StationGateMarginMetres { get; init; } = 30;
    /// <summary>Each prebuilt gate stands this far from the station centre (1 km by default). Set it to 0 to sit just outside the force field instead.</summary>
    public double StationGateFromCentreMetres { get; init; } = 1000;

    // Who shares a tunnel
    /// <summary>"everyone" who takes the same wormhole, only those of one "faction", or each ship alone ("private"). Anyone can take any wormhole, and all come out at the same exit.</summary>
    public string TunnelSharing { get; init; } = Sharing.Everyone;

    // The small drive: everything not named here is as for the large one
    public double SmallMaxKm { get; init; } = 500;
    /// <summary>The widest ship it can open a wormhole for, as seen from the front, docked craft included.</summary>
    public double SmallMaxShipMetres { get; init; } = 40;
    public double SmallChargeMW { get; init; } = 5;
    public double SmallCapacitorMWh { get; init; } = 0.75;
    /// <summary>What a wormhole costs it, and how hot it gets, against what it would be for the large drive.</summary>
    public double SmallPowerFactor { get; init; } = 0.6;
    public double SmallHeatFactor { get; init; } = 1.5;
    /// <summary>Whether ship drives built on a station can open station gates too. Off: it takes a station drive.</summary>
    public bool ShipDrivesMakeGates { get; init; }

    // Heat: a ship's drive has to be cooled after each wormhole
    /// <summary>What cools it: "either", "hydrogen" (from the ship's tanks), "ice" (from a container joined to the drive), or "off": no heat, only the wait of CooldownSeconds.</summary>
    public string Cooling { get; init; } = "either";
    /// <summary>Whether station drives heat up too. Off: they pay in power, as long as the gate is open.</summary>
    public bool StationCooling { get; init; }
    /// <summary>Degrees a wormhole adds: to begin with, and for each 1,000 km.</summary>
    public double HeatBase { get; init; } = 200;
    public double HeatPer1000Km { get; init; } = 500;
    public double CriticalHeat { get; init; } = 2000;
    /// <summary>Degrees the coolant takes away each second.</summary>
    public double CoolingPerSecond { get; init; } = 10;
    /// <summary>What one degree costs, in litres of hydrogen or in kilograms of ice.</summary>
    public double HydrogenPerDegree { get; init; } = 25;
    public double IcePerDegree { get; init; } = 5;
    /// <summary>Uncooled, a core takes at least this long to become critical, and up to twice as long the cooler it was.</summary>
    public double OverloadSeconds { get; init; } = 60;
    /// <summary>A critical core blows up like a large warhead. Off: it only shuts down until it has cooled by itself.</summary>
    public bool CriticalExplodes { get; init; } = true;
    /// <summary>How big that blast is against the game's largest warhead.</summary>
    public double CriticalBlast { get; init; } = 1.5;
    /// <summary>Only one drive works on a ship, however many are built into it.</summary>
    public bool OneDrivePerShip { get; init; } = true;

    // Power
    public double CapacitorMWh { get; init; } = 4;
    public double ChargeMW { get; init; } = 20;
    /// <summary>When the drive's own charge isn't enough, take the rest from the ship's batteries.</summary>
    public bool DrainBatteries { get; init; } = true;
    /// <summary>The ship that comes with "Escort ships (testing)": a workshop number or the name of a blueprint of yours. Empty: a small one you have installed.</summary>
    public string EscortShip { get; init; } = "";
    public double OpenBaseMWh { get; init; } = 0.25;
    public double OpenMWhPer1000Km { get; init; } = 1.25;
    public double OpenDistanceExponent { get; init; } = 1.2;
    /// <summary>The mouth width the prices above are for, and how strongly other widths change them.</summary>
    public double OpenReferenceMetres { get; init; } = 60;
    public double OpenSizeExponent { get; init; } = 0.5;
    public double GateOpenCostFactor { get; init; } = 0.5;
    public double GateHoldBaseMW { get; init; } = 5;
    public double GateHoldMWPer1000Km { get; init; } = 7.5;
    public double GateHoldSizeExponent { get; init; } = 1.5;

    // Cost to build
    /// <summary>The parts of each drive, by the names the game shows them with. "Needed" makes it work, "Finishing" completes it.</summary>
    public Recipes Recipes { get; init; } = new();

    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, PropertyNameCaseInsensitive = true,
    };

    /// <summary>The rules as they are for one kind of drive.</summary>
    public WormholeConfig For(DriveSize size) => size != DriveSize.Small ? this : this with
    {
        ShipMaxKm = SmallMaxKm, ShipMinKm = Math.Min(ShipMinKm, SmallMaxKm), MaxMouthMetres = Math.Max(MinMouthMetres, Math.Min(MaxMouthMetres, SmallMaxShipMetres * MouthScale)),
        ChargeMW = SmallChargeMW, CapacitorMWh = SmallCapacitorMWh, OpenBaseMWh = OpenBaseMWh * SmallPowerFactor, OpenMWhPer1000Km = OpenMWhPer1000Km * SmallPowerFactor,
        HeatBase = HeatBase * SmallHeatFactor, HeatPer1000Km = HeatPer1000Km * SmallHeatFactor,
    };

    public bool NeedsCooling(bool station) => Cooling != "off" && (!station || StationCooling);

    /// <summary>How fast something comes out that went in at <paramref name="entered"/> m/s.</summary>
    /// <param name="gate">Out of a station gate.</param>
    public double ExitSpeedFor(double entered, bool gate) =>
        (gate ? StationExitSpeed : ShipExitSpeed) is var set and > 0 ? set : Math.Max(MinExitSpeed, double.IsFinite(entered) ? entered : 0);

    public static WormholeConfig Parse(string json) => Parse(json, out _);
    public static WormholeConfig Parse(string json, out bool updated) => Parse(json, out updated, out _);

    /// <param name="updated">The file is from an older version: some defaults changed since, and it should be written again.</param>
    /// <param name="wrong">Settings whose value makes no sense, and what is wrong with them: those are at their defaults, all the others count.</param>
    /// <exception cref="JsonException">It can't be read at all (a comma or a quote is missing): nothing of it counts.</exception>
    public static WormholeConfig Parse(string json, out bool updated, out IReadOnlyList<string> wrong)
    {
        WormholeConfig read = LenientJson.Read<WormholeConfig>(json, Format, out wrong);
        using JsonDocument text = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        int from = 1;
        if (text.RootElement.ValueKind == JsonValueKind.Object)
            foreach (JsonProperty p in text.RootElement.EnumerateObject())
                if (p.Name.Equals(nameof(FileVersion), StringComparison.OrdinalIgnoreCase) && p.Value.TryGetInt32(out int version))
                    from = version;
        updated = text.RootElement.ValueKind == JsonValueKind.Object && from < Newest;
        // (What the test buttons used to go by.)
        if (updated && from < 7 && text.RootElement.TryGetProperty("InstantCharge", out JsonElement instant) && instant.ValueKind == JsonValueKind.True)
            read = read with { Debug = true };
        // Every default is written out, so a file nobody touched would hold on to the old ones for ever.
        var d = new WormholeConfig();
        if (updated && from < 2 && read.MinExitSpeed == 10)
            read = read with { MinExitSpeed = d.MinExitSpeed };
        if (updated && from == 3 && read.MetresAhead == 50)
            read = read with { MetresAhead = d.MetresAhead };
        if (updated && from < 3 && read.MouthScale == 2)
            read = read with { MouthScale = d.MouthScale };
        if (updated && from < 6 && read.DarkTimeFactor == 4)
            read = read with { DarkTimeFactor = d.DarkTimeFactor };
        if (updated && from < 5 && read.SecondsPer1000Km == 10)
            read = read with { SecondsPer1000Km = d.SecondsPer1000Km };
        if (updated && from < 5 && read is { GateHoldBaseMW: 1, GateHoldMWPer1000Km: 3 })
            read = read with { GateHoldBaseMW = d.GateHoldBaseMW, GateHoldMWPer1000Km = d.GateHoldMWPer1000Km };
        return read.Sane();
    }

    public string ToJson() => JsonSerializer.Serialize(this, Format);

    /// <summary>Holds every number inside what the mod can work with, so a typing mistake can't break a world.</summary>
    public WormholeConfig Sane()
    {
        var d = new WormholeConfig();
        double shipMax = In(ShipMaxKm, 1, 100_000, d.ShipMaxKm);
        double gateMax = In(GateMaxMetres, 10, 1000, d.GateMaxMetres);
        double mouthMin = In(MinMouthMetres, 5, 1000, d.MinMouthMetres);
        return this with
        {
            ShipMaxKm = shipMax,
            ShipMinKm = Math.Min(shipMax, In(ShipMinKm, 1, 100_000, d.ShipMinKm)),
            StationMaxKm = In(StationMaxKm, 1, 100_000, d.StationMaxKm),
            SecondsPer1000Km = In(SecondsPer1000Km, 0.1, 3600, d.SecondsPer1000Km),
            MinTripSeconds = In(MinTripSeconds, 1, 60, d.MinTripSeconds),
            GraceSeconds = In(GraceSeconds, 0, 60, d.GraceSeconds),
            SteerHoldSeconds = In(SteerHoldSeconds, 0, 10, d.SteerHoldSeconds),
            FileVersion = Newest,
            EscortShip = EscortShip ?? "",
            TunnelSharing = Sharing.Known(TunnelSharing),
            Cooling = Cooling?.Trim().ToLowerInvariant() is "hydrogen" or "ice" or "off" ? Cooling.Trim().ToLowerInvariant() : "either",
            Recipes = (Recipes ?? new Recipes()).Sane(),
            RingBlast = In(RingBlast, 0, 3, d.RingBlast),
            RebuildSeconds = In(RebuildSeconds, 0, 120, d.RebuildSeconds),
            StationGateMetres = In(StationGateMetres, 5, 1000, d.StationGateMetres),
            StationGateMarginMetres = In(StationGateMarginMetres, 0, 5000, d.StationGateMarginMetres),
            StationGateFromCentreMetres = In(StationGateFromCentreMetres, 0, 100_000, d.StationGateFromCentreMetres),
            HeatBase = In(HeatBase, 0, 1e6, d.HeatBase),
            HeatPer1000Km = In(HeatPer1000Km, 0, 1e6, d.HeatPer1000Km),
            CriticalHeat = In(CriticalHeat, 1, 1e7, d.CriticalHeat),
            CoolingPerSecond = In(CoolingPerSecond, 0.01, 1e5, d.CoolingPerSecond),
            HydrogenPerDegree = In(HydrogenPerDegree, 0, 1e6, d.HydrogenPerDegree),
            IcePerDegree = In(IcePerDegree, 0, 1e6, d.IcePerDegree),
            SmallMaxKm = In(SmallMaxKm, 1, 100_000, d.SmallMaxKm),
            SmallMaxShipMetres = In(SmallMaxShipMetres, 2, 5000, d.SmallMaxShipMetres),
            SmallChargeMW = In(SmallChargeMW, 0.1, 10_000, d.SmallChargeMW),
            SmallCapacitorMWh = In(SmallCapacitorMWh, 0, 10_000, d.SmallCapacitorMWh),
            SmallPowerFactor = In(SmallPowerFactor, 0, 100, d.SmallPowerFactor),
            SmallHeatFactor = In(SmallHeatFactor, 0, 100, d.SmallHeatFactor),
            CriticalBlast = In(CriticalBlast, 0.1, 5, d.CriticalBlast),
            OverloadSeconds = In(OverloadSeconds, 5, 3600, d.OverloadSeconds),
            MinExitSpeed = In(MinExitSpeed, 0, 300, d.MinExitSpeed),
            ShipExitSpeed = In(ShipExitSpeed, 0, 300, d.ShipExitSpeed),
            StationExitSpeed = In(StationExitSpeed, 0, 300, d.StationExitSpeed),
            CruiseSpeed = In(CruiseSpeed, 0, 110, d.CruiseSpeed),
            PullSpeed = In(PullSpeed, 0, 300, d.PullSpeed),
            ExitHoldSeconds = In(ExitHoldSeconds, 0, 30, d.ExitHoldSeconds),
            OpenSeconds = In(OpenSeconds, 3, 600, d.OpenSeconds),
            MetresAhead = In(MetresAhead, 20, 5000, d.MetresAhead),
            MouthScale = In(MouthScale, 1.1, 10, d.MouthScale),
            MinMouthMetres = mouthMin,
            MaxMouthMetres = Math.Max(mouthMin, In(MaxMouthMetres, 5, 5000, d.MaxMouthMetres)),
            CooldownSeconds = In(CooldownSeconds, 0, 86_400, d.CooldownSeconds),
            PlanetMarginKm = In(PlanetMarginKm, 0, 1000, d.PlanetMarginKm),
            GateMaxMetres = gateMax,
            GateDefaultMetres = Math.Min(gateMax, In(GateDefaultMetres, 10, 1000, d.GateDefaultMetres)),
            DarkTimeFactor = In(DarkTimeFactor, 1, 20, d.DarkTimeFactor),
            DarkMaxKm = In(DarkMaxKm, 100, 100_000, d.DarkMaxKm),
            DarkDamage = In(DarkDamage, 0, 0.9, d.DarkDamage),
            CapacitorMWh = In(CapacitorMWh, 0, 10_000, d.CapacitorMWh),
            ChargeMW = In(ChargeMW, 0.1, 10_000, d.ChargeMW),
            OpenBaseMWh = In(OpenBaseMWh, 0, 10_000, d.OpenBaseMWh),
            OpenMWhPer1000Km = In(OpenMWhPer1000Km, 0, 10_000, d.OpenMWhPer1000Km),
            OpenDistanceExponent = In(OpenDistanceExponent, 0.1, 5, d.OpenDistanceExponent),
            OpenReferenceMetres = In(OpenReferenceMetres, 1, 5000, d.OpenReferenceMetres),
            OpenSizeExponent = In(OpenSizeExponent, 0, 3, d.OpenSizeExponent),
            GateOpenCostFactor = In(GateOpenCostFactor, 0, 100, d.GateOpenCostFactor),
            GateHoldBaseMW = In(GateHoldBaseMW, 0, 10_000, d.GateHoldBaseMW),
            GateHoldMWPer1000Km = In(GateHoldMWPer1000Km, 0, 10_000, d.GateHoldMWPer1000Km),
            GateHoldSizeExponent = In(GateHoldSizeExponent, 0, 5, d.GateHoldSizeExponent),
        };
    }

    private static double In(double value, double low, double high, double otherwise) =>
        double.IsFinite(value) ? Math.Clamp(value, low, high) : otherwise;
}
