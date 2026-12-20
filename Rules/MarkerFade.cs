namespace WormholeDrive.Rules;

/// <summary>
/// How much of the markers on the player's screen shows (places, signals, ore, blocks shown on the HUD). They stand in the world
/// the player has left, so they fade out as the player goes into a wormhole and fade back in as they come out of it.
/// Told every frame whether the player is inside; asked each time the game draws the markers.
/// Drawn again and again with no word in between, it takes the player to be outside: the markers never stay away only because
/// nobody says so. (Counted in drawings, not in seconds: a long frame, as when the ship is moved, draws nothing, and changes nothing.)
/// Times are in seconds, on a clock that only goes forward.
/// </summary>
public sealed class MarkerFade
{
    /// <summary>A whole fade, out or in, takes this long.</summary>
    public const double Seconds = 0.5;
    /// <summary>Drawn this many times without being told, the player is taken to be outside.</summary>
    public const int Lapse = 30;

    // Where the fade stood (_from, 1 = all shown) when it last turned (_at): from then on it falls while the player is inside, and
    // rises while they are not.
    private bool _inside;
    private double _from = 1, _at;
    private int _unheard;

    /// <param name="inside">Whether the player is inside a wormhole now.</param>
    public void Tell(double now, bool inside)
    {
        _unheard = 0;
        Turn(now, inside);
    }

    /// <summary>As the game draws the markers: how much of them shows, 1 all, 0 none. Eased at both ends, so they neither pop nor stop short.</summary>
    public double Drawn(double now)
    {
        if (++_unheard > Lapse)
            Turn(now, false);
        double k = Level(now);
        return k * k * (3 - 2 * k);
    }

    /// <summary>Whether the player counts as inside. For a game where the markers can only be drawn or left out, not faded.</summary>
    public bool Inside => _inside;

    private void Turn(double now, bool inside)
    {
        if (inside != _inside)
            (_from, _at, _inside) = (Level(now), now, inside); // it turns here, from wherever it had got to
    }

    /// <summary>Where the fade is now, evenly in time.</summary>
    private double Level(double now)
    {
        double gone = Math.Max(0, now - _at) / Seconds;
        return Math.Clamp(_inside ? _from - gone : _from + gone, 0, 1);
    }
}
