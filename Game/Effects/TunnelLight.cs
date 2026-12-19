using Keen.VRage.Library.Mathematics;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.EngineComponents;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// The light a ship stands in while its viewer is in the tunnel: no sunlight, only the blue glow of the walls. The sun itself
/// is turned down to that glow in the renderer's settings, and put back exactly as it was: ordinary lights reach no further
/// than 20 m in this game, far too little for a ship.
/// </summary>
internal sealed class TunnelLight : IDisposable
{
    private const int Steps = 32;            // sent on only when it has changed this much
    private const float Glow = 0.08f;        // of the sun's strength

    private readonly ColorSRGB _blue;
    private readonly float _glow;
    private static readonly ColorSRGB Blood = new(0.72f, 0.11f, 0.075f, 1f); // the sky over the dark passage, and all it lights and is mirrored in
    private (ColorSRGB Colour, ColorSRGB Shine, float Strength)? _sun;
    private ColorSRGB? _sky;
    private int _sent = Steps;
    private long _calls, _upSince;

    public TunnelLight(EffectSettings settings, bool dark = false)
    {
        Dark = dark;
        float[] c = dark ? [0.62f, 0.12f, 0.07f] : settings.Colour; // embers
        _blue = new ColorSRGB(c[0], c[1], c[2], 1f);
        _glow = Glow * Math.Clamp(settings.LightStrength, 0f, 10f);
    }

    public bool Dark { get; }

    /// <param name="daylight">1 outside, 0 deep in the tunnel.</param>
    public void Show(double daylight) => Sun((int)Math.Round(Math.Clamp(daylight, 0, 1) * Steps));

    public void Hide() => Sun(Steps);

    private void Sun(int strength)
    {
        // The game's weather writes the same settings back now and then, and may have read them while the sun was down: looked
        // after while it is down, and for a while after it is up again.
        bool look = ++_calls % 20 == 0 && _sun != null;
        if (strength == _sent && !look)
            return;
        RenderSettings render = RenderEngineComponent.Instance.RenderContracts.GetSettings();
        LightSettings light = render.LightSettings;
        _sun ??= (light.DirLightColor, light.DirLightSpecularColor, light.DirLightIntensity);
        var sun = _sun.Value;
        float day = strength / (float)Steps;
        ColorSRGB colour = Blend(_blue, sun.Colour, day), shine = Blend(_blue, sun.Shine, day);
        // Its strength, not only how much of it surfaces take: bounced light and haze go by that too.
        float power = sun.Strength * (_glow + (1f - _glow) * day);
        if (strength == Steps)
            (colour, shine, power) = sun; // exactly
        if (light.DirLightIntensity != power || light.DirLightColor.PackedValue != colour.PackedValue || light.DirLightSpecularColor.PackedValue != shine.PackedValue)
        {
            light.DirLightColor = colour;
            light.DirLightSpecularColor = shine;
            light.DirLightIntensity = power;
            render.LightSettings = light;
        }
        if (Dark)
            Sky(render, day, strength == Steps);
        if (strength != _sent)
            _upSince = _calls;
        _sent = strength;
        if (strength == Steps && _calls - _upSince > 300)
            (_sun, _sky) = (null, null); // back as it was for good: read afresh next time
    }

    private void Sky(RenderSettings render, float day, bool asItWas)
    {
        EnvironmentSettings around = render.EnvironmentSettings;
        _sky ??= around.BackgroundColor;
        ColorSRGB tint = asItWas ? _sky.Value : Blend(Blood, _sky.Value, day);
        if (around.BackgroundColor.PackedValue == tint.PackedValue)
            return;
        around.BackgroundColor = tint;
        render.EnvironmentSettings = around;
    }

    private static ColorSRGB Blend(ColorSRGB a, ColorSRGB b, float share)
    {
        byte Mix(byte from, byte to) => (byte)MathF.Round(from + (to - from) * share);
        return new ColorSRGB(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B), Mix(a.A, b.A));
    }

    public void Dispose()
    {
        _sent = -1;
        if (_sun != null)
            Sun(Steps);
    }
}
