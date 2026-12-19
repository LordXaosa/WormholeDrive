namespace WormholeDrive.Rules;

/// <summary>
/// Switches a set of blocks off for a while and puts each back exactly as it was: what was on comes back on, what was off
/// stays off. Knows nothing of the game, only how to ask and to switch.
/// </summary>
public sealed class SwitchLock<TBlock>
{
    private readonly List<(TBlock Block, string Spot, bool WasOn)> _log;
    private readonly Func<TBlock, bool> _exists;
    private readonly Func<TBlock, bool> _isOn;
    private readonly Action<TBlock, bool> _switch;
    private bool _released;

    /// <param name="log">Each block, where it is (a name that survives saving and loading), and whether it was on.</param>
    public SwitchLock(IEnumerable<(TBlock Block, string Spot, bool WasOn)> log, Func<TBlock, bool> exists, Func<TBlock, bool> isOn, Action<TBlock, bool> flip)
    {
        _log = log.ToList();
        _exists = exists;
        _isOn = isOn;
        _switch = flip;
    }

    public int Count => _log.Count;
    /// <summary>Where the blocks are that were off already: all that has to be written down to put a saved ship right.</summary>
    public string[] OffSpots => _log.Where(b => !b.WasOn).Select(b => b.Spot).Distinct().ToArray();

    /// <summary>Switches off whatever is on. Called again and again, so nobody can switch one back on meanwhile.</summary>
    public void Hold()
    {
        if (!_released)
            Set(_ => false);
    }

    /// <summary>Puts every block that still exists back as it was. Once: after that the lock does nothing.</summary>
    public void Release()
    {
        if (_released)
            return;
        _released = true;
        Set(wasOn => wasOn);
    }

    private void Set(Func<bool, bool> wanted)
    {
        List<Exception>? failed = null;
        foreach ((TBlock block, _, bool wasOn) in _log)
        {
            try
            {
                if (_exists(block) && _isOn(block) != wanted(wasOn))
                    _switch(block, wanted(wasOn));
            }
            catch (Exception ex)
            {
                (failed ??= []).Add(ex); // one broken block mustn't leave the others as they are
            }
        }
        if (failed != null)
            throw new AggregateException(failed);
    }
}
