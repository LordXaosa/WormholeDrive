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
/// </summary>
internal sealed class ScreenTone : IDisposable
{
    /// <summary>Added to what is sent, so the shader can tell it from a real contrast. Same in WormholePixel.hlsl.</summary>
    private const float Told = 1000f;
    private const float Widest = 12f;

    private float _open = float.NaN; // as a power of two; written by the renderer's news, read once a frame
    private (bool Adapts, float Luminance, float Exposure)? _free;
    private bool _sent;

    public ScreenTone() => RenderEngineComponent.Instance.RenderOutputManager.OnExposureChanged += Heard;

    private void Heard(ExposureData eye) => Volatile.Write(ref _open, eye.ActualExposure);

    /// <param name="show">There is something of ours to be seen.</param>
    /// <param name="hold">It fills the view.</param>
    public void Tick(bool show, bool hold)
    {
        float open = Volatile.Read(ref _open);
        bool known = show && float.IsFinite(open) && MathF.Abs(open) <= Widest;
        if (!known && !_sent)
            return;
        RenderSettings render = RenderEngineComponent.Instance.RenderContracts.GetSettings();
        PostProcessSettings post = render.PostProcessSettings;
        if (known && hold && _free == null && post.EyeAdaptation)
        {
            _free = (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure);
            (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) = (false, 1f, open);
        }
        else if (_free is { } was && !(known && hold))
        {
            (post.EyeAdaptation, post.ConstantLuminance, post.LuminanceExposure) = was;
            _free = null;
        }
        float contrast = known ? Told + (_free != null ? post.LuminanceExposure : open) : 1f;
        if (MathF.Abs(contrast - post.Contrast) < 0.002f && post.EyeAdaptation == render.PostProcessSettings.EyeAdaptation)
            return; // as good as said already
        post.Contrast = contrast;
        render.PostProcessSettings = post;
        _sent = known;
    }

    public void Dispose()
    {
        RenderEngineComponent.Instance.RenderOutputManager.OnExposureChanged -= Heard;
        Tick(show: false, hold: false);
    }
}
