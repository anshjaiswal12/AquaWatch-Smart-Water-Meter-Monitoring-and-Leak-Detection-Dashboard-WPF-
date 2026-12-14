using System.Globalization;
using System.Windows.Data;
using AquaWatch.Core.Enums;

namespace AquaWatch.UI.Converters;

/// <summary>Returns true when the selected view equals the view on a nav button. Used by the nav button's selected style.</summary>
public sealed class AppViewEqualsConverter : IMultiValueConverter
{
    /// <inheritdoc />
    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values.Length == 2 && values[0] is AppView selected && values[1] is AppView item && selected == item;

    /// <inheritdoc />
    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("One-way converter.");
}
