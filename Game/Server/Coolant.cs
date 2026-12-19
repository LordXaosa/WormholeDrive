using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.ResourceDistribution.Resources;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.Items;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using WormholeDrive.Game.Drive;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// What cools a drive: hydrogen out of the ship's tanks (those on stockpile are left alone), or ice out of any container that
/// stands against the drive. Hydrogen first, where the rules allow both.
/// </summary>
internal sealed class Coolant
{
    private static readonly StringId Hydrogen = StringId.Get("ResourceHydrogen"), Cargo = StringId.Get("Inventory");
    private static readonly Guid IceOre = new("6ae64849-8c10-4341-88da-dbe385cbb3bb");
    private const double LookAgain = 2; // seconds between looks at what the ship has

    private sealed class Found
    {
        public double At = double.NegativeInfinity;
        public List<ResourceContainerComponent> Tanks = [];
        public List<Entity> Containers = [];
        /// <summary>Ice comes in whole pieces: what was taken and not used up yet.</summary>
        public double Melting;
    }

    private readonly Dictionary<WormholeDriveComponent, Found> _known = new();
    private ItemDefinition? _ice;

    /// <summary>Takes so many degrees away, or as many as there is coolant for.</summary>
    /// <param name="with">What did it, for the panel.</param>
    public double Take(WormholeDriveComponent drive, double degrees, WormholeConfig rules, double now, out string with)
    {
        with = "";
        if (!_known.TryGetValue(drive, out Found? found))
            _known[drive] = found = new Found();
        if (now - found.At > LookAgain)
            Look(drive, found, now);
        double left = degrees;
        if (rules.Cooling != "ice")
        {
            double got = FromTanks(found, left * rules.HydrogenPerDegree);
            if (got > 0 || rules.HydrogenPerDegree <= 0)
            {
                left -= rules.HydrogenPerDegree > 0 ? got / rules.HydrogenPerDegree : left;
                with = "hydrogen";
            }
        }
        if (rules.Cooling != "hydrogen" && left > degrees * 1e-6)
        {
            double got = FromIce(found, left * rules.IcePerDegree);
            if (got > 0 || rules.IcePerDegree <= 0)
            {
                left -= rules.IcePerDegree > 0 ? got / rules.IcePerDegree : left;
                with = with.Length > 0 ? "hydrogen and ice" : "ice";
            }
        }
        return Math.Clamp(degrees - left, 0, degrees);
    }

    /// <summary>How many degrees what is at hand could take away in all.</summary>
    public double Holds(WormholeDriveComponent drive, WormholeConfig rules, double now)
    {
        if (!_known.TryGetValue(drive, out Found? found))
            _known[drive] = found = new Found();
        if (now - found.At > LookAgain)
            Look(drive, found, now);
        double litres = rules.Cooling == "ice" ? 0 : found.Tanks.Where(Open).Sum(t => (double)t.CurrentChargeValue);
        double ice = rules.Cooling == "hydrogen" || Ice() is not { } item ? 0 : Holds(found, item);
        return (rules.HydrogenPerDegree > 0 ? litres / rules.HydrogenPerDegree : 0) + (rules.IcePerDegree > 0 ? ice / rules.IcePerDegree : 0);
    }

    /// <summary>For testing: as much ice as fits, up to so much, into what touches the drive. How much went in, and into how many.</summary>
    public (double Ice, int Containers) StockIce(WormholeDriveComponent drive, double wanted)
    {
        double put = 0;
        List<Entity> beside = Beside(drive);
        if (Ice() is { } ice)
            foreach (Entity box in beside)
                // (In smaller lots as it fills: one that doesn't fit whole may be refused whole.)
                for (double lot = wanted - put; lot >= 1 && put < wanted;)
                {
                    double got = box.TryGet<InventoryComponent>(Cargo) is { } cargo ? (double)cargo.AddItem(new ItemStack(ice, (FixedPoint)Math.Floor(Math.Min(lot, wanted - put)))) : 0;
                    put += got;
                    if (got < Math.Floor(lot))
                        lot /= 2;
                }
        return (put, beside.Count);
    }

    /// <summary>For testing: fills every hydrogen tank of the ship. How many there are, and what they hold.</summary>
    public (double Litres, int Tanks) StockHydrogen(WormholeDriveComponent drive)
    {
        Found found = new();
        Look(drive, found, 0);
        foreach (ResourceContainerComponent tank in found.Tanks)
            tank.ResourceEntity.GetWritePtr<ResourceContainerComponent.ResourceContainerData>().CurrentChargeValue = tank.MaxChargeValue;
        return (found.Tanks.Sum(t => (double)t.MaxChargeValue), found.Tanks.Count);
    }

    /// <summary>For testing: no coolant left, neither in the tanks nor beside the drive.</summary>
    public void Drain(WormholeDriveComponent drive)
    {
        Found found = new();
        Look(drive, found, 0);
        foreach (ResourceContainerComponent tank in found.Tanks)
            tank.ResourceEntity.GetWritePtr<ResourceContainerComponent.ResourceContainerData>().CurrentChargeValue = 0;
        if (Ice() is { } ice)
            foreach (Entity box in found.Containers)
                box.TryGet<InventoryComponent>(Cargo)?.RemoveItemByDef(ice, null);
        Forget(drive);
    }

    public void Forget(WormholeDriveComponent drive) => _known.Remove(drive);

    private static void Look(WormholeDriveComponent drive, Found found, double now)
    {
        found.At = now;
        found.Tanks = [];
        foreach (Entity grid in drive.Grid.GetAllGridsInShip().Append(drive.Grid.Entity).Distinct())
            if (!grid.Gone())
                grid.TryGet<CubeGridComponent>()?.VisitAllBlocksWithComponent<ResourceContainerComponent>(tank =>
                {
                    if (tank.ResourceType.Name.Equals(Hydrogen) && !found.Tanks.Contains(tank))
                        found.Tanks.Add(tank);
                });
        found.Containers = Beside(drive);
    }

    /// <summary>Every container that touches the drive, whichever of its walls does.</summary>
    private static List<Entity> Beside(WormholeDriveComponent drive)
    {
        var beside = new HashSet<Entity>();
        BoundingBoxI box = drive.Block.AABB;
        CubeGridComponent grid = drive.Grid;
        void At(int x, int y, int z)
        {
            if (grid.GetBlock(new Vector3I(x, y, z)) is { } block && block != drive.Entity && block.TryGet<InventoryComponent>(Cargo) != null)
                beside.Add(block);
        }
        for (int x = box.Min.X; x <= box.Max.X; x++)
            for (int y = box.Min.Y; y <= box.Max.Y; y++)
            {
                At(x, y, box.Min.Z - 1);
                At(x, y, box.Max.Z + 1);
            }
        for (int x = box.Min.X; x <= box.Max.X; x++)
            for (int z = box.Min.Z; z <= box.Max.Z; z++)
            {
                At(x, box.Min.Y - 1, z);
                At(x, box.Max.Y + 1, z);
            }
        for (int y = box.Min.Y; y <= box.Max.Y; y++)
            for (int z = box.Min.Z; z <= box.Max.Z; z++)
            {
                At(box.Min.X - 1, y, z);
                At(box.Max.X + 1, y, z);
            }
        return beside.ToList();
    }

    private static bool Open(ResourceContainerComponent tank) => !tank.Entity.Gone() && tank.Mode != ContainerMode.Charge;

    private static double FromTanks(Found found, double litres)
    {
        double got = 0;
        foreach (ResourceContainerComponent tank in found.Tanks)
        {
            if (got >= litres)
                break;
            if (!Open(tank))
                continue;
            FixedPoint take = FixedPoint.Min((FixedPoint)(litres - got), tank.CurrentChargeValue);
            if (take <= 0)
                continue;
            // The same way the drive takes power out of batteries; the tank's own update then follows.
            tank.ResourceEntity.GetWritePtr<ResourceContainerComponent.ResourceContainerData>().CurrentChargeValue -= take;
            got += (double)take;
        }
        return got;
    }

    private double FromIce(Found found, double wanted)
    {
        if (found.Melting < wanted && Ice() is { } ice)
        {
            double fetch = Math.Max(Math.Ceiling(wanted - found.Melting), 25); // a handful at a time, not a crumb every frame
            foreach (Entity box in found.Containers)
            {
                if (fetch <= 0 || box.Gone() || box.TryGet<InventoryComponent>(Cargo) is not { } cargo)
                    continue;
                FixedPoint has = cargo.CountItem(ice);
                if (has <= 0)
                    continue;
                double got = (double)cargo.RemoveItemByDef(ice, FixedPoint.Min((FixedPoint)fetch, has)).Amount;
                found.Melting += got;
                fetch -= got;
            }
        }
        double used = Math.Min(wanted, found.Melting);
        found.Melting -= used;
        return used;
    }

    private static double Holds(Found found, ItemDefinition ice) => found.Melting + found.Containers.Where(c => !c.Gone()).Sum(c => c.TryGet<InventoryComponent>(Cargo) is { } cargo ? (double)cargo.CountItem(ice) : 0);

    private ItemDefinition? Ice() => _ice ??= Singleton<DefinitionManager>.Instance.TryGetDefinition<ItemDefinition>(IceOre, out ItemDefinition? item) ? item : null;
}
