namespace AquaWatch.Core.Services;

/// <summary>Shows modal messages to the user. Keeps view models free of MessageBox calls, so they stay testable.</summary>
public interface IDialogService
{
    /// <summary>Asks a yes/no question and returns true when the user confirms.</summary>
    Task<bool> ConfirmAsync(string title, string message);

    /// <summary>Shows an error message the user has to dismiss.</summary>
    Task ShowErrorAsync(string title, string message);
}
