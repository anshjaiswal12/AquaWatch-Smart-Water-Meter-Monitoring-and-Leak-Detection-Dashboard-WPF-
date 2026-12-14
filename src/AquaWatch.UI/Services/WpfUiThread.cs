using System.Windows;

namespace AquaWatch.UI.Services;

/// <summary>Marshals work to the WPF dispatcher. Must be created on the UI thread (the DI container does this during startup).</summary>
public sealed class WpfUiThread : IUiThread
{
    private readonly System.Windows.Threading.Dispatcher _dispatcher = Application.Current.Dispatcher;

    /// <inheritdoc />
    public void Post(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _dispatcher.BeginInvoke(action);
        }
    }
}
