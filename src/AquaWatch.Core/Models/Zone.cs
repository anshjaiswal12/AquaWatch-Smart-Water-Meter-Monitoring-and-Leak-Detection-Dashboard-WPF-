namespace AquaWatch.Core.Models;

/// <summary>A geographic district whose meters are grouped together for reporting and charts.</summary>
public sealed class Zone
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
