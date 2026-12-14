using System.Windows;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.UI.ViewModels;
using AquaWatch.UI.Views;

namespace AquaWatch.UI.Services;

/// <summary>Shows <see cref="MeterEditorWindow"/> as a modal dialog. The window closes when the form reports a save.</summary>
public sealed class WpfMeterEditorService(IMeterRepository meters) : IMeterEditorService
{
    /// <inheritdoc />
    public Task<bool> EditAsync(Meter? existing, IReadOnlyList<Zone> zones)
    {
        var viewModel = new MeterEditViewModel(meters, zones, existing);
        var window = new MeterEditorWindow
        {
            DataContext = viewModel,
            Owner = Application.Current.MainWindow,
        };

        viewModel.Saved += (_, _) => window.DialogResult = true;
        return Task.FromResult(window.ShowDialog() == true);
    }
}
