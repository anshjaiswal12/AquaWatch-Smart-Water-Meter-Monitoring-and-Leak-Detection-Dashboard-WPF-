namespace AquaWatch.UI.Services;

/// <inheritdoc />
public sealed class MeterSelection : IMeterSelection
{
    private int? _requested;

    /// <inheritdoc />
    public void Request(int meterId) => _requested = meterId;

    /// <inheritdoc />
    public int? TakeRequest()
    {
        var requested = _requested;
        _requested = null;
        return requested;
    }
}
