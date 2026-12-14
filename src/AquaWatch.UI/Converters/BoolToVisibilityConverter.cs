using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AquaWatch.UI.Converters;

/// <summary>
/// Shows an element when the bound value is true and hides it when false. Pass <c>Invert</c> as the parameter to reverse it.
/// Use a value converter when the view needs a different type (bool to Visibility) and the logic has no business meaning.
/// Put business rules in the view model, not in converters.
/// </summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is true;
        if (parameter is string text && text.Equals("Invert", StringComparison.OrdinalIgnoreCase))
        {
            flag = !flag;
        }

        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("One-way converter.");
}
