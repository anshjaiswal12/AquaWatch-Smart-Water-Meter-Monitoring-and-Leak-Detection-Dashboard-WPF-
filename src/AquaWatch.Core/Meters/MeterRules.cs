using System.Text.RegularExpressions;

namespace AquaWatch.Core.Meters;

/// <summary>Business rules for meter identity. The UI uses the same pattern in its validation attributes, so the rule lives in one place.</summary>
public static class MeterRules
{
    /// <summary>Serial numbers look like <c>AQ-1234</c>: the prefix AQ, a dash, and at least four digits. Case-insensitive.</summary>
    public const string SerialNumberPattern = @"(?i)^AQ-\d{4,}$";

    /// <summary>True when the serial number matches <see cref="SerialNumberPattern"/>. Surrounding spaces are not allowed.</summary>
    public static bool IsValidSerialNumber(string? serialNumber) =>
        serialNumber is not null && Regex.IsMatch(serialNumber, SerialNumberPattern);

    /// <summary>Stores serial numbers in one form (trimmed, upper case) so the feed and the database agree.</summary>
    public static string NormalizeSerialNumber(string serialNumber) => serialNumber.Trim().ToUpperInvariant();
}
