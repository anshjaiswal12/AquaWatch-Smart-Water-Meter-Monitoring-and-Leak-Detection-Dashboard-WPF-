using AquaWatch.Core.Enums;

namespace AquaWatch.Core.Services;

/// <summary>Lets the user pick where to save a file. Keeps the report view model free of SaveFileDialog.</summary>
public interface IFileDialogService
{
    /// <summary>Returns the chosen path, or null when the user cancels.</summary>
    Task<string?> PickSaveFileAsync(string suggestedFileName, ReportFormat format);
}
