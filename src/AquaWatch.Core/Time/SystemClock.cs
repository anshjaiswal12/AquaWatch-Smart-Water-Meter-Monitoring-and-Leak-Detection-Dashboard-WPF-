namespace AquaWatch.Core.Time;

/// <summary>Production clock that reads the real UTC time. Tests use their own <see cref="IClock"/> with a fixed time.</summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTime UtcNow => DateTime.UtcNow;
}
