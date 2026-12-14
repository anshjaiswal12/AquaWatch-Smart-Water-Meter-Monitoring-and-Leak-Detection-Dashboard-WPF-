using System.Collections.ObjectModel;
using AquaWatch.Core.Contracts;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.Core.Time;
using AquaWatch.UI.Models;
using AquaWatch.UI.Navigation;
using AquaWatch.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Alerts grid with filters (severity, type, zone, state), acknowledge one or all shown, and "go to meter".
/// Filters run in SQL through <see cref="AlertFilter"/>, so the list and the bulk acknowledge select the same rows.
/// </summary>
public sealed partial class AlertsViewModel : BaseViewModel, IActivatable, IDisposable
{
    private readonly IAlertRepository _alerts;
    private readonly IMeterRepository _meters;
    private readonly IZoneRepository _zones;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly IMeterSelection _selection;
    private readonly IAlertNotifier _notifier;
    private readonly IClock _clock;

    // Serializes loads. Filter changes, new-alert events and navigation can all trigger a load, and they must not interleave.
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    // Set while the load itself changes a filter, so the change does not start a second load.
    private bool _suppressReload;

    /// <summary>Creates the screen. Nothing is loaded until <see cref="ActivateAsync"/> runs.</summary>
    public AlertsViewModel(
        IAlertRepository alerts,
        IMeterRepository meters,
        IZoneRepository zones,
        IDialogService dialogs,
        INavigationService navigation,
        IMeterSelection selection,
        IAlertNotifier notifier,
        IClock clock)
    {
        _alerts = alerts;
        _meters = meters;
        _zones = zones;
        _dialogs = dialogs;
        _navigation = navigation;
        _selection = selection;
        _notifier = notifier;
        _clock = clock;

        SeverityOptions.Add(new FilterOption<AlertSeverity>(null, "All severities"));
        foreach (var severity in Enum.GetValues<AlertSeverity>())
        {
            SeverityOptions.Add(new FilterOption<AlertSeverity>(severity, severity.ToString()));
        }

        TypeOptions.Add(new FilterOption<AlertType>(null, "All types"));
        foreach (var type in Enum.GetValues<AlertType>())
        {
            TypeOptions.Add(new FilterOption<AlertType>(type, type.ToString()));
        }

        StateOptions.Add(new FilterOption<AlertStateFilter>(AlertStateFilter.Open, "Open"));
        StateOptions.Add(new FilterOption<AlertStateFilter>(AlertStateFilter.Acknowledged, "Acknowledged"));
        StateOptions.Add(new FilterOption<AlertStateFilter>(AlertStateFilter.All, "All"));

        // Assign the fields directly: setting the properties would start a load before the screen is ready.
        _selectedSeverityOption = SeverityOptions[0];
        _selectedTypeOption = TypeOptions[0];
        _selectedStateOption = StateOptions[0];

        _notifier.AlertArrived += OnAlertArrived;
    }

    /// <summary>Rows shown in the grid.</summary>
    public ObservableCollection<AlertRow> Alerts { get; } = [];

    /// <summary>Choices for the severity filter.</summary>
    public ObservableCollection<FilterOption<AlertSeverity>> SeverityOptions { get; } = [];

    /// <summary>Choices for the type filter.</summary>
    public ObservableCollection<FilterOption<AlertType>> TypeOptions { get; } = [];

    /// <summary>Choices for the zone filter. Filled from the database on first load.</summary>
    public ObservableCollection<FilterOption<int>> ZoneOptions { get; } = [];

    /// <summary>Choices for the state filter.</summary>
    public ObservableCollection<FilterOption<AlertStateFilter>> StateOptions { get; } = [];

    [ObservableProperty]
    private FilterOption<AlertSeverity>? _selectedSeverityOption;

    [ObservableProperty]
    private FilterOption<AlertType>? _selectedTypeOption;

    [ObservableProperty]
    private FilterOption<int>? _selectedZoneOption;

    [ObservableProperty]
    private FilterOption<AlertStateFilter>? _selectedStateOption;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcknowledgeCommand), nameof(GoToMeterCommand))]
    private AlertRow? _selectedAlert;

    [ObservableProperty]
    private string _summaryText = string.Empty;

    partial void OnSelectedSeverityOptionChanged(FilterOption<AlertSeverity>? value)
    {
        if (!_suppressReload)
        {
            _ = LoadAsync(CancellationToken.None);
        }
    }

    partial void OnSelectedTypeOptionChanged(FilterOption<AlertType>? value)
    {
        if (!_suppressReload)
        {
            _ = LoadAsync(CancellationToken.None);
        }
    }

    partial void OnSelectedZoneOptionChanged(FilterOption<int>? value)
    {
        if (!_suppressReload)
        {
            _ = LoadAsync(CancellationToken.None);
        }
    }

    partial void OnSelectedStateOptionChanged(FilterOption<AlertStateFilter>? value)
    {
        if (!_suppressReload)
        {
            _ = LoadAsync(CancellationToken.None);
        }
    }

    /// <inheritdoc />
    public Task ActivateAsync(CancellationToken cancellationToken = default) => LoadAsync(cancellationToken);

    /// <inheritdoc />
    public void Dispose() => _notifier.AlertArrived -= OnAlertArrived;

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(CancellationToken.None);

    [RelayCommand(CanExecute = nameof(CanAcknowledge))]
    private Task AcknowledgeAsync()
    {
        if (SelectedAlert is not { } row)
        {
            return Task.CompletedTask;
        }

        return WriteAsync(
            () => _alerts.AcknowledgeAsync(row.Alert.Id, _clock.UtcNow, CancellationToken.None),
            "Could not acknowledge the alert");
    }

    [RelayCommand]
    private async Task AcknowledgeAllAsync()
    {
        var open = Alerts.Count(r => !r.Alert.IsAcknowledged);
        if (open == 0)
        {
            ErrorMessage = "There are no open alerts in this view.";
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            "Acknowledge alerts",
            $"Acknowledge the {open} open alert(s) shown? They will leave the open list. Alerts hidden by the filters are not changed.");
        if (!confirmed)
        {
            return;
        }

        // Same filter as the grid, plus "open only", so the bulk update touches exactly the rows the user is looking at.
        var filter = CurrentFilter() with { IsAcknowledged = false };
        await WriteAsync(
            async () => await _alerts.AcknowledgeMatchingAsync(filter, _clock.UtcNow, CancellationToken.None),
            "Could not acknowledge the alerts");
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void GoToMeter()
    {
        if (SelectedAlert is not { } row)
        {
            return;
        }

        _selection.Request(row.Alert.MeterId);
        _navigation.NavigateTo(AppView.Meters);
    }

    private bool CanAcknowledge() => SelectedAlert is { Alert.IsAcknowledged: false };

    private bool HasSelection() => SelectedAlert is not null;

    private void OnAlertArrived(object? sender, Core.Models.Alert alert) => _ = LoadAsync(CancellationToken.None);

    private AlertFilter CurrentFilter() => new(
        Severity: SelectedSeverityOption?.Value,
        Type: SelectedTypeOption?.Value,
        ZoneId: SelectedZoneOption?.Value,
        IsAcknowledged: SelectedStateOption?.Value switch
        {
            AlertStateFilter.Open => false,
            AlertStateFilter.Acknowledged => true,
            _ => null,
        });

    private async Task WriteAsync(Func<Task> write, string failureMessage)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await write();
        }
        catch (Exception exception)
        {
            ErrorMessage = $"{failureMessage}: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }

        await LoadAsync(CancellationToken.None);
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        await _loadGate.WaitAsync(cancellationToken);
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var previousId = SelectedAlert?.Alert.Id;

            if (ZoneOptions.Count == 0)
            {
                var zones = await _zones.GetAllAsync(cancellationToken);
                ZoneOptions.Add(new FilterOption<int>(null, "All zones"));
                foreach (var zone in zones)
                {
                    ZoneOptions.Add(new FilterOption<int>(zone.Id, zone.Name));
                }

                // Set through the property, with the reload hook muted: a reload here would wait on the gate this load already holds.
                _suppressReload = true;
                try
                {
                    SelectedZoneOption = ZoneOptions[0];
                }
                finally
                {
                    _suppressReload = false;
                }
            }

            var meters = (await _meters.GetAllAsync(cancellationToken)).ToDictionary(m => m.Id);
            var alerts = await _alerts.GetFilteredAsync(CurrentFilter(), cancellationToken);

            Alerts.Clear();
            foreach (var alert in alerts)
            {
                meters.TryGetValue(alert.MeterId, out var meter);
                Alerts.Add(new AlertRow(alert, meter?.SerialNumber ?? "unknown", meter?.Zone?.Name ?? "unknown"));
            }

            SummaryText = $"{alerts.Count} shown, {alerts.Count(a => !a.IsAcknowledged)} open";

            // Keep the same alert selected across reloads, so a new alert arriving does not clear the user's selection.
            SelectedAlert = previousId is { } id ? Alerts.FirstOrDefault(r => r.Alert.Id == id) : null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Could not load alerts: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
            _loadGate.Release();
        }
    }
}
