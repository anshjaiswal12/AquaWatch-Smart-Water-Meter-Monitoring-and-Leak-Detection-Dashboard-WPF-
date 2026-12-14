namespace AquaWatch.UI.Models;

/// <summary>One choice in a filter combo box. A null <see cref="Value"/> means "no filter" (for example "All zones").</summary>
public sealed record FilterOption<T>(T? Value, string Label) where T : struct;
