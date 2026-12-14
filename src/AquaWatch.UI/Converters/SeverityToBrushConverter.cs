using System.Globalization;
using System.Windows;
using System.Windows.Data;
using AquaWatch.Core.Enums;

namespace AquaWatch.UI.Converters;

/// <summary>Maps an alert severity to its themed brush (<c>SeverityLowBrush</c> and so on). Missing keys fall back to the default style.</summary>
public sealed class SeverityToBrushConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not AlertSeverity severity)
        {
            return DependencyProperty.UnsetValue;
        }

        return Application.Current?.TryFindResource($"Severity{severity}Brush") ?? DependencyProperty.UnsetValue;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("One-way converter.");
}
