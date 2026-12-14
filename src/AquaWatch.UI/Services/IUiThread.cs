namespace AquaWatch.UI.Services;

/// <summary>Runs work on the UI thread. Lets background code raise events that view models can handle safely, and lets tests run inline.</summary>
public interface IUiThread
{
    /// <summary>Queues the action on the UI thread. Runs it immediately when already on the UI thread.</summary>
    void Post(Action action);
}
