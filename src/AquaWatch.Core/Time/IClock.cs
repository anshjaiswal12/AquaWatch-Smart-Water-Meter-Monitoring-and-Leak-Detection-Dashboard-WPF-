namespace AquaWatch.Core.Time;

/// <summary>
/// Wraps "now" so time-dependent logic (cool-downs, night windows, date ranges) can be tested with a fixed clock.
/// Dependency Inversion: code asks for an <see cref="IClock"/> instead of calling <see cref="DateTime.UtcNow"/> directly.
/// </summary>
public interface IClock
{
    /// <summary>Current time in UTC.</summary>
    DateTime UtcNow { get; }
}
