using Keen.Game2.Simulation.WorldObjects.CubeBlocks.ResourceDistribution.Resources;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.ResourceDistribution.Resources;
using Keen.VRage.Library.Mathematics;
using WormholeDrive.Game.Drive;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>A drive's energy: its own charge first, then, if the server allows, the batteries of the grids it is on.</summary>
internal sealed class DrivePower(WormholeDriveComponent drive, WormholeConfig config)
{
    public double CapacityKj => new PowerPrice(config).Capacity(drive.NeededKwh) * PowerPrice.KilojoulesPerKwh;
    public double OwnKwh => drive.StoredKj / PowerPrice.KilojoulesPerKwh;
    public double BatteryKwh => config.DrainBatteries ? Batteries().Sum(b => (double)b.CurrentChargeValue) / PowerPrice.KilojoulesPerKwh : 0;
    public double AvailableKwh => OwnKwh + BatteryKwh;

    /// <summary>Takes it all at once, or nothing if there isn't enough.</summary>
    public bool TryTake(double kwh)
    {
        if (AvailableKwh < kwh)
            return false;
        double kj = kwh * PowerPrice.KilojoulesPerKwh;
        double own = Math.Min(kj, drive.StoredKj);
        drive.StoredKj -= own;
        kj -= own;
        foreach (ResourceContainerComponent battery in kj > 0 ? Batteries() : [])
        {
            FixedPoint take = FixedPoint.Min((FixedPoint)kj, battery.CurrentChargeValue);
            if (take <= 0)
                continue;
            // Writing it marks it changed; the battery's own update then empties its cells to match.
            battery.ResourceEntity.GetWritePtr<ResourceContainerComponent.ResourceContainerData>().CurrentChargeValue -= take;
            kj -= (double)take;
            if (kj <= 0)
                break;
        }
        return true;
    }

    /// <summary>Uses up charge for the time that passed, at a power in kW. False once it ran dry.</summary>
    public bool Burn(double kilowatts, double seconds)
    {
        drive.StoredKj -= kilowatts * seconds;
        if (drive.StoredKj >= 0)
            return true;
        double missingKwh = -drive.StoredKj / PowerPrice.KilojoulesPerKwh;
        drive.StoredKj = 0;
        return config.DrainBatteries && TryTake(missingKwh);
    }

    /// <summary>Gives back what wasn't used after all, as far as there is room for it.</summary>
    public void Return(double kwh) => drive.StoredKj = Math.Max(drive.StoredKj, Math.Min(CapacityKj, drive.StoredKj + Math.Max(0, kwh) * PowerPrice.KilojoulesPerKwh));

    public void FillUp() => drive.StoredKj = Math.Max(drive.StoredKj, CapacityKj);

    /// <summary>Asks the grid for what it takes to fill up and to keep a gate open.</summary>
    public void Charge(double holdKw)
    {
        drive.StoredKj = Math.Max(drive.StoredKj, 0); // what it holds for a longer jump isn't lost when a shorter one is set
        bool full = drive.StoredKj >= CapacityKj - 1;
        drive.SetChargeRate((full ? 0 : config.ChargeMW * 1000) + holdKw);
    }

    private List<ResourceContainerComponent> Batteries()
    {
        var found = new List<ResourceContainerComponent>();
        drive.Grid.VisitAllBlocksWithComponent<ResourceContainerComponent>(b =>
        {
            if (b.ResourceType.Name.Equals(WormholeDriveComponent.Electricity))
                found.Add(b);
        });
        return found;
    }
}
