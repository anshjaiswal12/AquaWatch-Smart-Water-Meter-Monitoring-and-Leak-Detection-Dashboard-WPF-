using System.Windows;
using AquaWatch.UI.Models;

namespace AquaWatch.UI.Services;

/// <summary>
/// Swaps the theme dictionary in the application's merged resources. Brushes use DynamicResource, so every
/// control that uses a theme brush updates immediately, with no restart and no code in the views.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly IThemeSettingsStore _store;

    /// <summary>Loads the saved theme. Call <see cref="Apply"/> to make it visible.</summary>
    public ThemeService(IThemeSettingsStore store)
    {
        _store = store;
        Current = store.Load();
    }

    /// <inheritdoc />
    public AppTheme Current { get; private set; }

    /// <inheritdoc />
    public event EventHandler<AppTheme>? ThemeChanged;

    /// <inheritdoc />
    public void Apply(AppTheme theme)
    {
        Current = theme;

        if (Application.Current is { } app)
        {
            var merged = app.Resources.MergedDictionaries;
            var index = -1;

            // Remove the existing theme dictionary and put the new one in the same slot, so resource order is kept.
            for (var i = merged.Count - 1; i >= 0; i--)
            {
                if (IsThemeDictionary(merged[i]))
                {
                    merged.RemoveAt(i);
                    index = i;
                }
            }

            var replacement = new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/AquaWatch.UI;component/Styles/Themes/{theme}.xaml", UriKind.Absolute)
            };
            merged.Insert(index < 0 ? 0 : index, replacement);
        }

        ThemeChanged?.Invoke(this, theme);
    }

    /// <inheritdoc />
    public void Change(AppTheme theme)
    {
        Apply(theme);
        _store.Save(theme);
    }

    private static bool IsThemeDictionary(ResourceDictionary dictionary) =>
        dictionary.Source?.OriginalString.Contains("Themes/", StringComparison.OrdinalIgnoreCase) == true;
}
