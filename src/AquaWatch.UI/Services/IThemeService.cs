using AquaWatch.UI.Models;

namespace AquaWatch.UI.Services;

/// <summary>Switches the app between the light and dark palettes at runtime.</summary>
public interface IThemeService
{
    /// <summary>The theme currently applied.</summary>
    AppTheme Current { get; }

    /// <summary>Raised after a theme is applied.</summary>
    event EventHandler<AppTheme>? ThemeChanged;

    /// <summary>Applies a theme to the running app without saving it. Used at startup to restore the saved theme.</summary>
    void Apply(AppTheme theme);

    /// <summary>Applies a theme and saves it for the next run.</summary>
    void Change(AppTheme theme);
}
