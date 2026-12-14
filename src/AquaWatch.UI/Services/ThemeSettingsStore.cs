using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AquaWatch.UI.Models;

namespace AquaWatch.UI.Services;

/// <summary>Stores the theme as a small JSON file. The path is passed in, so tests can use a temporary folder.</summary>
public sealed class ThemeSettingsStore : IThemeSettingsStore
{
    private readonly string _path;

    /// <summary>Creates a store that reads and writes the given file.</summary>
    public ThemeSettingsStore(string path) => _path = path;

    /// <inheritdoc />
    public AppTheme Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return AppTheme.Light;
            }

            var settings = JsonSerializer.Deserialize<ThemeSettings>(File.ReadAllText(_path));
            return settings?.Theme ?? AppTheme.Light;
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return AppTheme.Light;
        }
    }

    /// <inheritdoc />
    public void Save(AppTheme theme)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(new ThemeSettings(theme)));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The theme still applies for this session; only the saved preference is lost.
        }
    }

    private sealed record ThemeSettings([property: JsonConverter(typeof(JsonStringEnumConverter))] AppTheme Theme);
}
