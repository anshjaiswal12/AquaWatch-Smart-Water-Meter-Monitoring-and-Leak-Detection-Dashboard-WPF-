using System.ComponentModel.DataAnnotations;
using AquaWatch.Core.Meters;
using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.UI.ViewModels;

/// <summary>
/// Form state for adding or editing one meter. Validation uses data annotations through <see cref="ObservableValidator"/>.
/// The serial number is editable only when adding, because the feed uses it to match readings to meters.
/// </summary>
public sealed partial class MeterEditViewModel : BaseViewModel
{
    private readonly IMeterRepository _meters;
    private readonly int? _meterId;
    private readonly DateTime? _lastReadingAt;

    /// <summary>Creates the form. Pass null to add a new meter.</summary>
    public MeterEditViewModel(IMeterRepository meters, IReadOnlyList<Zone> zones, Meter? existing)
    {
        _meters = meters;
        Zones = zones;
        _meterId = existing?.Id;
        _lastReadingAt = existing?.LastReadingAt;

        if (existing is not null)
        {
            _serialNumber = existing.SerialNumber;
            _customerName = existing.CustomerName;
            _address = existing.Address;
            _zoneId = existing.ZoneId;
            _status = existing.Status;
            _installedOn = existing.InstalledOn.ToDateTime(TimeOnly.MinValue);
        }
        else
        {
            _zoneId = zones.FirstOrDefault()?.Id ?? 0;
            _installedOn = DateTime.Today;
        }
    }

    /// <summary>Raised after a meter is saved, so the caller can close the form.</summary>
    public event EventHandler? Saved;

    /// <summary>Zones for the zone picker.</summary>
    public IReadOnlyList<Zone> Zones { get; }

    /// <summary>Choices for the status picker.</summary>
    public IReadOnlyList<MeterStatus> StatusChoices { get; } = Enum.GetValues<MeterStatus>();

    /// <summary>True when adding a new meter.</summary>
    public bool IsNew => _meterId is null;

    /// <summary>Window title.</summary>
    public string Title => IsNew ? "Add meter" : "Edit meter";

    [ObservableProperty]
    [Required(ErrorMessage = "Serial number is required.")]
    [StringLength(32, ErrorMessage = "Serial number can be at most 32 characters.")]
    [RegularExpression(MeterRules.SerialNumberPattern, ErrorMessage = "Use the format AQ-1234.")]
    private string _serialNumber = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(120, ErrorMessage = "Customer name can be at most 120 characters.")]
    private string _customerName = string.Empty;

    [ObservableProperty]
    [Required(ErrorMessage = "Address is required.")]
    [StringLength(250, ErrorMessage = "Address can be at most 250 characters.")]
    private string _address = string.Empty;

    [ObservableProperty]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a zone.")]
    private int _zoneId;

    [ObservableProperty]
    private MeterStatus _status = MeterStatus.Active;

    [ObservableProperty]
    [Required(ErrorMessage = "Installation date is required.")]
    [CustomValidation(typeof(MeterEditViewModel), nameof(ValidateInstalledOn))]
    private DateTime? _installedOn;

    /// <summary>A date in the future cannot be an installation date.</summary>
    public static ValidationResult? ValidateInstalledOn(DateTime? value, ValidationContext context) =>
        value is { } date && date.Date > DateTime.Today
            ? new ValidationResult("Installation date cannot be in the future.")
            : ValidationResult.Success;

    /// <summary>Validates the form and saves it. Shows a message instead of throwing when the serial number is already used.</summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = null;
        ValidateAllProperties();
        if (HasErrors)
        {
            ErrorMessage = "Fix the highlighted fields, then save again.";
            return;
        }

        IsBusy = true;
        try
        {
            var serial = MeterRules.NormalizeSerialNumber(SerialNumber);
            if (await _meters.SerialNumberExistsAsync(serial, _meterId, CancellationToken.None))
            {
                ErrorMessage = $"Serial number {serial} is already used by another meter.";
                return;
            }

            var meter = new Meter
            {
                Id = _meterId ?? 0,
                SerialNumber = serial,
                CustomerName = CustomerName.Trim(),
                Address = Address.Trim(),
                ZoneId = ZoneId,
                Status = Status,
                InstalledOn = DateOnly.FromDateTime(InstalledOn!.Value),
                LastReadingAt = _lastReadingAt,
            };

            if (IsNew)
            {
                await _meters.AddAsync(meter, CancellationToken.None);
            }
            else
            {
                await _meters.UpdateAsync(meter, CancellationToken.None);
            }

            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (DbUpdateException)
        {
            // A unique index rejected the save, for example when another user added the same serial number after our check.
            ErrorMessage = "Could not save. The serial number may already exist.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
