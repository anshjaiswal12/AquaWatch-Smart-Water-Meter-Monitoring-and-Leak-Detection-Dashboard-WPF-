using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AquaWatch.UI.Converters;

/// <summary>
/// Hides an element when the bound value is null and shows it otherwise. Pass <c>Invert</c> to show it only when null.
/// Useful for empty-state messages and optional panels such as "no alert selected".
/// </summary>
public sealed class NullToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value is not null;
        if (parameter is string text && text.Equals("Invert", StringComparison.OrdinalIgnoreCase))
        {
            visible = !visible;
        }

        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("One-way converter.");
}
