using Keen.VRage.Render.Contracts;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.EngineComponents;
using Keen.VRage.Render.OutputContracts;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// Makes wormholes look on screen as they were made in the preview. The game opens its eye wider or narrower by what is in view
/// and then bends every colour by its own curve: the shader undoes both (WormholePixel.hlsl, AsMade), for which it has to know
/// how far the eye is open. That number travels in the renderer's contrast setting, which nothing in the game reads.
/// Right before an opening and in the tunnel, where ours is nearly all there is to see, the eye is held as it was: going by a
/// picture that goes by the eye, it would open wider and wider.
/// And near a wormhole the world darkens, as if its light were drawn into it (<see cref="Tick"/> darken): the eye is narrowed by so
/// many stops. The shader undoes the eye for the wormhole itself, so it alone keeps its light.
/// </summary>
internal sealed class ScreenTone : IDisposable
{
    /// <summary>Added to what is sent, so the shader can tell it from a real contrast. Same in WormholePixel.hlsl.</summary>
    private const float Told = 1000f;
    private const float Widest = 12f;

    private float _open = float.NaN; // as a power of two; written by the renderer's news, read once a frame
    /// <summary>The game's own eye settings, from before we first changed them; null while they are the game's.</summary>
    private (bool Adapts, float Luminance, float Exposure)? _game;
    private bool _holding, _sent;
    private float _heldAt, _darkened;
    /// <summary>What we last wrote: if the game's eye settings are found otherwise, the game has set its own meanwhile.</summary>
    private (bool Adapts, float Luminance, float Exposure)? _wrote;

    /// <summary>What it did last frame, for the log while the world is darkened (WormholeClient).</summary>
    public string Said => $"the eye {(Volatile.Read(ref _open) is var o && float.IsFinite(o) ? o.ToString("0.00") : "?")}, {(_holding ? "held" : "free")}, offset {(_game is { } g ? g.Exposure.ToString("0.00") : "-")} -> {_lastExposure:0.00}, the game's eye adaptation {(_game is { Adapts: true } ? "on" : _game == null ? "-" : "off")}";
    private float _lastExposure;

    public ScreenTone() => RenderEngineComponent.Instance.RenderOutputManager.OnExposureChanged += Heard;

    private void Heard(ExposureData eye) => Volatile.Write(ref _open, eye.ActualExposure);

    /// <param name="show">There is something of ours to be seen.</param>
    /// <param name="hold">It fills the view.</param>
    /// <param name="darken">How many stops darker the world is drawn near a wormhole; 0 = not at all.</param>
    public void Tick(bool show, bool hold, float darken = 0f)
    {
        float open = Volatile.Read(ref _open);
        bool known = show && float.IsFinite(open) && MathF.Abs(open) <= Widest;
        darken = float.IsFinite(darken) ? Math.Clamp(darken, 0f, 4f) : 0f;
        bool darkening = darken > 0.01f;
        if (!known && !_sent && _game == null)
            return;
        RenderSettings render = RenderEngineComponent.Instance.RenderContracts.GetSettings();
        PostProcessSettings post = render.PostProcessSettings;
        bool want = known && hold;
        // The game set its own meanwhile (another frame setup): those are its settings now, to go back to.
        if (_game != null && _wrote is { } wrote && (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) != wrote)
            (_game, _holding) = ((post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure), false);
        if (_game == null && (want && post.EyeAdaptation || darkening))
            _game = (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure);
        if (_game is { } game)
        {
            bool holding = want && game.Adapts;
            if (holding)
            {
                // Held where the eye was, as the game would have it: what it reads now is narrowed already by what we darken.
                if (!_holding)
                    _heldAt = open + _darkened;
                (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) = (false, 1f, _heldAt - darken);
            }
            else
                (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) = (game.Adapts, game.Luminance, game.Exposure - darken);
            (_holding, _darkened) = (holding, darken);
            if (!holding && !darkening)
            {
                (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) = game;
                (_game, _darkened) = (null, 0f);
            }
        }
        float contrast = known ? Told + (_holding ? post.LuminanceExposure : open) : 1f;
        PostProcessSettings now = render.PostProcessSettings;
        if (MathF.Abs(contrast - now.Contrast) < 0.002f && post.EyeAdaptation == now.EyeAdaptation
            && MathF.Abs(post.LuminanceExposure - now.LuminanceExposure) < 0.002f && post.ConstantLuminance == now.ConstantLuminance)
            return; // as good as said already
        post.Contrast = contrast;
        render.PostProcessSettings = post;
        _wrote = _game != null ? (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) : null;
        _lastExposure = post.LuminanceExposure;
        _sent = known;
    }

    public void Dispose()
    {
        RenderEngineComponent.Instance.RenderOutputManager.OnExposureChanged -= Heard;
        Tick(show: false, hold: false);
    }
}
