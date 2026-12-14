using System.Collections.ObjectModel;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Meters;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.UI.Models;
using AquaWatch.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Meter list with search, status and zone filters, a details panel, and add, edit, delete and status change.
/// Filtering runs in memory (the fleet is small); every write goes through the repository and then reloads.
/// </summary>
public sealed partial class MetersViewModel : BaseViewModel, IActivatable
{
    private readonly IMeterRepository _meters;
    private readonly IZoneRepository _zones;
    private readonly IDialogService _dialogs;
    private readonly IMeterEditorService _editor;
    private readonly IMeterSelection _selection;

    private List<Meter> _allMeters = [];
    private IReadOnlyList<Zone> _zoneList = [];

    /// <summary>Creates the screen. Nothing is loaded until <see cref="ActivateAsync"/> runs.</summary>
    public MetersViewModel(IMeterRepository meters, IZoneRepository zones, IDialogService dialogs, IMeterEditorService editor, IMeterSelection selection)
    {
        _meters = meters;
        _zones = zones;
        _dialogs = dialogs;
        _editor = editor;
        _selection = selection;

        StatusOptions.Add(new FilterOption<MeterStatus>(null, "All statuses"));
        foreach (var status in Enum.GetValues<MeterStatus>())
        {
            StatusOptions.Add(new FilterOption<MeterStatus>(status, status.ToString()));
        }

        SelectedStatusOption = StatusOptions[0];
    }

    /// <summary>The rows currently shown in the grid (after filtering).</summary>
    public ObservableCollection<Meter> Meters { get; } = [];

    /// <summary>Choices for the status filter.</summary>
    public ObservableCollection<FilterOption<MeterStatus>> StatusOptions { get; } = [];

    /// <summary>Choices for the zone filter. Filled from the database on first load.</summary>
    public ObservableCollection<FilterOption<int>> ZoneOptions { get; } = [];

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private FilterOption<MeterStatus>? _selectedStatusOption;

    [ObservableProperty]
    private FilterOption<int>? _selectedZoneOption;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand), nameof(SetStatusCommand))]
    private Meter? _selectedMeter;

    partial void OnSearchTextChanged(string? value) => ApplyFilter();

    partial void OnSelectedStatusOptionChanged(FilterOption<MeterStatus>? value) => ApplyFilter();

    partial void OnSelectedZoneOptionChanged(FilterOption<int>? value) => ApplyFilter();

    /// <inheritdoc />
    public Task ActivateAsync(CancellationToken cancellationToken = default) => LoadAsync(cancellationToken);

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(CancellationToken.None);

    [RelayCommand]
    private async Task AddAsync()
    {
        if (await _editor.EditAsync(null, _zoneList))
        {
            await LoadAsync(CancellationToken.None);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditAsync()
    {
        if (SelectedMeter is not { } meter)
        {
            return;
        }

        if (await _editor.EditAsync(meter, _zoneList))
        {
            await LoadAsync(CancellationToken.None);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        if (SelectedMeter is not { } meter)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            "Delete meter",
            $"Delete meter {meter.SerialNumber} ({meter.CustomerName})? Its readings and alerts will also be deleted. This cannot be undone.");
        if (!confirmed)
        {
            return;
        }

        await RunWriteAsync(async () =>
        {
            await _meters.DeleteAsync(meter.Id, CancellationToken.None);
            SelectedMeter = null;
        }, "Could not delete the meter");
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task SetStatusAsync(MeterStatus status)
    {
        if (SelectedMeter is not { } selected || selected.Status == status)
        {
            return;
        }

        await RunWriteAsync(async () =>
        {
            // A targeted UPDATE: no other field of the row is rewritten, so a concurrent change (such as LastReadingAt) survives.
            if (!await _meters.SetStatusAsync(selected.Id, status, CancellationToken.None))
            {
                throw new InvalidOperationException("That meter no longer exists.");
            }
        }, "Could not change the status");
    }

    private bool HasSelection() => SelectedMeter is not null;

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var previousId = SelectedMeter?.Id;

            if (ZoneOptions.Count == 0)
            {
                _zoneList = await _zones.GetAllAsync(cancellationToken);
                ZoneOptions.Add(new FilterOption<int>(null, "All zones"));
                foreach (var zone in _zoneList)
                {
                    ZoneOptions.Add(new FilterOption<int>(zone.Id, zone.Name));
                }

                SelectedZoneOption = ZoneOptions[0];
            }

            _allMeters = (await _meters.GetAllAsync(cancellationToken)).ToList();
            // A request from another screen (Alerts → Go to meter) wins: clear the filters so the meter is visible, then select it.
            var requested = _selection.TakeRequest();
            if (requested is not null)
            {
                SearchText = null;
                SelectedStatusOption = StatusOptions[0];
                SelectedZoneOption = ZoneOptions.FirstOrDefault();
            }

            ApplyFilter();

            // Keep the same meter selected after a reload, using the fresh copy from the database.
            var toSelect = requested ?? previousId;
            SelectedMeter = toSelect is { } id ? Meters.FirstOrDefault(m => m.Id == id) : null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Could not load meters: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RunWriteAsync(Func<Task> write, string failureMessage)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await write();
            await LoadAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            ErrorMessage = $"{failureMessage}: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilter()
    {
        var filter = new MeterFilter(SearchText, SelectedStatusOption?.Value, SelectedZoneOption?.Value);

        Meters.Clear();
        foreach (var meter in filter.Apply(_allMeters))
        {
            Meters.Add(meter);
        }
    }
}
