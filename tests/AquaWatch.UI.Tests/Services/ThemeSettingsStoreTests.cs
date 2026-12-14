using AquaWatch.UI.Models;
using AquaWatch.UI.Services;
using Xunit;

namespace AquaWatch.UI.Tests.Services;

/// <summary>Runs on Windows and CI only (the UI test project targets net8.0-windows). Uses a temporary folder per test.</summary>
public sealed class ThemeSettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "AquaWatch-theme-tests", Guid.NewGuid().ToString("N"));

    private string SettingsPath => Path.Combine(_folder, "settings.json");

    [Fact]
    public void Load_NoFile_ReturnsLight()
    {
        var store = new ThemeSettingsStore(SettingsPath);

        Assert.Equal(AppTheme.Light, store.Load());
    }

    [Fact]
    public void SaveThenLoad_RoundTripsDark()
    {
        var store = new ThemeSettingsStore(SettingsPath);

        store.Save(AppTheme.Dark);

        Assert.Equal(AppTheme.Dark, new ThemeSettingsStore(SettingsPath).Load());
    }

    [Fact]
    public void Load_CorruptFile_ReturnsLight()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(SettingsPath, "{ not json");

        Assert.Equal(AppTheme.Light, new ThemeSettingsStore(SettingsPath).Load());
    }

    [Fact]
    public void Load_UnknownThemeName_ReturnsLight()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(SettingsPath, "{\"Theme\":\"Neon\"}");

        Assert.Equal(AppTheme.Light, new ThemeSettingsStore(SettingsPath).Load());
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
