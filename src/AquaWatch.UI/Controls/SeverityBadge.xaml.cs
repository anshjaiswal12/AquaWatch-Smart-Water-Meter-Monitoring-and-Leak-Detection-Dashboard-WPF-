using System.Windows;
using System.Windows.Controls;
using AquaWatch.Core.Enums;

namespace AquaWatch.UI.Controls;

/// <summary>Colored label for an alert severity. The color comes from the active theme.</summary>
public partial class SeverityBadge : UserControl
{
    /// <summary>The severity to show.</summary>
    public static readonly DependencyProperty SeverityProperty =
        DependencyProperty.Register(nameof(Severity), typeof(AlertSeverity), typeof(SeverityBadge), new PropertyMetadata(AlertSeverity.Low));

    /// <summary>Creates the badge.</summary>
    public SeverityBadge() => InitializeComponent();

    /// <summary>The severity to show.</summary>
    public AlertSeverity Severity
    {
        get => (AlertSeverity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }
}
