using System.Windows;
using System.Windows.Controls;

namespace AquaWatch.UI.Controls;

/// <summary>A themed card that shows one headline value, for example "3 open alerts".</summary>
public partial class KpiCard : UserControl
{
    /// <summary>Label shown above the value.</summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(KpiCard), new PropertyMetadata(string.Empty));

    /// <summary>The headline value, already formatted by the view model.</summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(KpiCard), new PropertyMetadata(string.Empty));

    /// <summary>Small text under the value, for example the time window.</summary>
    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(KpiCard), new PropertyMetadata(string.Empty));

    /// <summary>Creates the card.</summary>
    public KpiCard() => InitializeComponent();

    /// <summary>Label shown above the value.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The headline value, already formatted by the view model.</summary>
    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Small text under the value.</summary>
    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }
}
