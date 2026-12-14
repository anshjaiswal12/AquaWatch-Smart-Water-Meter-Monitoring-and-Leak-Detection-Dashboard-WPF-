using AquaWatch.UI.Models;

namespace AquaWatch.UI.Services;

/// <summary>Remembers the user's theme between runs.</summary>
public interface IThemeSettingsStore
{
    /// <summary>Returns the saved theme, or <see cref="AppTheme.Light"/> when none is saved or the file is unreadable.</summary>
    AppTheme Load();

    /// <summary>Saves the theme. A failed write is logged by the store and does not stop the app.</summary>
    void Save(AppTheme theme);
}
