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
        FromBatteries(kj - own);
        return true;
    }

    /// <summary>Takes up to so many kJ out of the batteries. How many it got.</summary>
    public double FromBatteries(double kj)
    {
        double left = kj;
        foreach (ResourceContainerComponent battery in kj > 0 ? Batteries() : [])
        {
            FixedPoint take = FixedPoint.Min((FixedPoint)left, battery.CurrentChargeValue);
            if (take <= 0)
                continue;
            // Writing it marks it changed; the battery's own update then empties its cells to match.
            battery.ResourceEntity.GetWritePtr<ResourceContainerComponent.ResourceContainerData>().CurrentChargeValue -= take;
            left -= (double)take;
            if (left <= 0)
                break;
        }
        return Math.Max(0, kj - left);
    }

    /// <summary>Gives back what wasn't used after all, as far as there is room for it.</summary>
    public void Return(double kwh) => drive.StoredKj = Math.Max(drive.StoredKj, Math.Min(CapacityKj, drive.StoredKj + Math.Max(0, kwh) * PowerPrice.KilojoulesPerKwh));

    public void FillUp() => drive.StoredKj = Math.Max(drive.StoredKj, CapacityKj);

    /// <summary>Asks the grid for what it takes to fill up and to keep a gate open.</summary>
    public void Charge(double holdKw)
    {
        drive.StoredKj = Math.Max(drive.StoredKj, 0); // what it holds for a longer jump isn't lost when a shorter one is set
        double capacity = CapacityKj;
        bool full = drive.StoredKj >= capacity - 1;
        // (What it asks for to hold a gate may be more than it has to give, while the other station does its part after all: then it stops asking until that is used up.)
        drive.Brimful = holdKw > 0 && drive.StoredKj > (drive.Brimful ? 1 : 1.05) * capacity;
        drive.SetChargeRate(drive.Brimful ? 0 : (full ? 0 : config.ChargeMW * 1000) + holdKw);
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
