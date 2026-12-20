namespace WormholeDrive.Game.Effects;

/// <summary>How the wormhole looks and sounds on this PC. Read from effects.json while the game runs, so it can be tuned in flight.</summary>
public sealed class EffectSettings
{
    /// <summary>Multiplies the glow of the mouths and the tunnel.</summary>
    public float Brightness { get; set; } = 1f;
    /// <summary>How bright the tunnel's clouds and its blue are, 0 to 10.</summary>
    public float TunnelGlow { get; set; } = 1f;
    /// <summary>The light of the tunnel streaming back along ships in it, 0 to 10. 0 turns it off.</summary>
    public float HullLight { get; set; } = 1f;
    /// <summary>The faint streamers of wind off the back corners of your ship in the tunnel, 0 to 3. 0 turns them off.</summary>
    public float Streamers { get; set; } = 1f;
    /// <summary>0 turns the lights that mouths cast off.</summary>
    public float LightStrength { get; set; } = 1f;
    public float Volume { get; set; } = 1f;
    /// <summary>Show a notice in the game when a newer release is out (looked for on GitHub every twelve hours).</summary>
    public bool CheckForUpdates { get; set; } = true;
    /// <summary>Red, green and blue, 0 to 1.</summary>
    public float[] Colour { get; set; } = [0.316f, 0.648f, 1f];
    /// <summary>How much the view kicks wider as you pass a mouth and while you race through the tunnel, 0 to 1. 0 keeps your own field of view.</summary>
    public float ViewStretch { get; set; } = 1f;
    /// <summary>How much the view shakes in the tunnel and as you pass a mouth, 0 to 3. 0 keeps it still.</summary>
    public float Rumble { get; set; } = 1f;
    /// <summary>The faint blue light as you pass a mouth, 0 to 1. Lower it if flashes bother you.</summary>
    public float Flash { get; set; } = 1f;
    /// <summary>How far round the exit this game loads the world while you are still in the tunnel, in km. 0 turns that off.</summary>
    public float LoadAheadKm { get; set; } = 4f;
    /// <summary>Steps of the march through the clouds, 8 to 64. Lower it if wormholes cost too many frames.</summary>
    public int Steps { get; set; } = 28;
    /// <summary>Uses the game's own safe-zone material instead of our cloud shader. For graphics problems.</summary>
    public bool SimpleMaterial { get; set; }
    /// <summary>
    /// Measures what wormholes cost on this PC: they blink once a second while you look at one or fly through it, until there is
    /// enough to go by. The result is in benchmark.txt beside this file.
    /// </summary>
    public bool Benchmark { get; set; }
}
