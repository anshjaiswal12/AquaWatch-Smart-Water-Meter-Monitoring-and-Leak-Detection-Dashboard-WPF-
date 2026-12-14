using System.Windows;
using AquaWatch.Core.Services;

namespace AquaWatch.UI.Services;

/// <summary>WPF implementation of <see cref="IDialogService"/>. Dialogs are shown on the UI thread through the dispatcher.</summary>
public sealed class WpfDialogService : IDialogService
{
    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message) =>
        Application.Current.Dispatcher.InvokeAsync(() =>
            MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes).Task;

    /// <inheritdoc />
    public Task ShowErrorAsync(string title, string message) =>
        Application.Current.Dispatcher.InvokeAsync(() =>
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error)).Task;
}
