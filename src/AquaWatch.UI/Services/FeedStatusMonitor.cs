using System.Windows;
using AquaWatch.UI.Models;

namespace AquaWatch.UI.Services;

/// <summary>
/// Thread-safe in the sense that matters for WPF: the worker thread calls the Report methods, and the state changes are
/// marshalled to the dispatcher, so the state and events are only ever touched on the UI thread.
/// </summary>
public sealed class FeedStatusMonitor : IFeedStatusMonitor
{
    private readonly System.Windows.Threading.Dispatcher _dispatcher;

    /// <summary>Captures the UI dispatcher. Must be created on the UI thread (the DI container resolves it during startup).</summary>
    public FeedStatusMonitor()
    {
        _dispatcher = Application.Current.Dispatcher;
    }

    /// <inheritdoc />
    public ApiConnectionState State { get; private set; } = ApiConnectionState.Unknown;

    /// <inheritdoc />
    public DateTime? LastSyncUtc { get; private set; }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public event EventHandler? SyncCompleted;

    /// <inheritdoc />
    public void ReportSuccess(DateTime syncedAtUtc) =>
        Post(() =>
        {
            State = ApiConnectionState.Connected;
            LastSyncUtc = syncedAtUtc;
            Changed?.Invoke(this, EventArgs.Empty);
            SyncCompleted?.Invoke(this, EventArgs.Empty);
        });

    /// <inheritdoc />
    public void ReportFailure(int consecutiveFailures, int offlineAfter) =>
        Post(() =>
        {
            State = consecutiveFailures >= offlineAfter ? ApiConnectionState.Offline : ApiConnectionState.Retrying;
            Changed?.Invoke(this, EventArgs.Empty);
        });

    private void Post(Action update)
    {
        if (_dispatcher.CheckAccess())
        {
            update();
        }
        else
        {
            _dispatcher.BeginInvoke(update);
        }
    }
}
