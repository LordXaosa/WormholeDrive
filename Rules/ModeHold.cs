using System.Runtime.CompilerServices;

namespace WormholeDrive.Rules;

/// <summary>
/// Keeps a yes or no of the game's as it was for the length of a trip. The game asks it of a seat or its camera, and those are
/// made anew when someone sits down: one first seen on the way has nothing from before, and what it says there is only what the
/// trip has made of it.
/// </summary>
/// <param name="usually">What one first seen on the way is taken to have said before, until another was seen outside a trip.
/// Null: nothing is made up, it counts from its first yes.</param>
public sealed class ModeHold(bool? usually)
{
    private readonly ConditionalWeakTable<object, StrongBox<bool>> _before = new();
    private bool? _usually = usually;

    /// <param name="who">Whom the game asks.</param>
    /// <param name="now">What it says by itself.</param>
    /// <param name="held">Whether a trip is under way, or only just over.</param>
    public bool Steady(object who, bool now, bool held)
    {
        if (!held)
        {
            if (_usually != null)
                _usually = now;
            _before.GetValue(who, _ => new StrongBox<bool>()).Value = now;
            return now;
        }
        StrongBox<bool> before = _before.GetValue(who, _ => new StrongBox<bool>(_usually ?? now));
        before.Value |= now; // a yes is the truth already; only a no may be the trip's doing
        return before.Value;
    }
}
