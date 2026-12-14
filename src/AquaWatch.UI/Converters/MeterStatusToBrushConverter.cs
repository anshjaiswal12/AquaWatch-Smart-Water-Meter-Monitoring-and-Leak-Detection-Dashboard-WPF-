using System.Globalization;
using System.Windows;
using System.Windows.Data;
using AquaWatch.Core.Enums;

namespace AquaWatch.UI.Converters;

/// <summary>
/// Maps a meter status to a brush looked up from resources by key (<c>MeterStatusActiveBrush</c> and so on), so colors stay in the theme (Step 6).
/// Returns <see cref="DependencyProperty.UnsetValue"/> when the key is missing, so the default style applies.
/// </summary>
public sealed class MeterStatusToBrushConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not MeterStatus status)
        {
            return DependencyProperty.UnsetValue;
        }

        return Application.Current?.TryFindResource($"MeterStatus{status}Brush") ?? DependencyProperty.UnsetValue;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("One-way converter.");
}
