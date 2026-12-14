using AquaWatch.Core.Enums;
using AquaWatch.Core.Models;
using AquaWatch.Core.Repositories;
using AquaWatch.UI.ViewModels;
using Moq;
using Xunit;

namespace AquaWatch.UI.Tests.ViewModels;

/// <summary>Runs on Windows and CI only (the UI test project targets net8.0-windows).</summary>
public sealed class MeterEditViewModelTests
{
    private static readonly IReadOnlyList<Zone> Zones = [new Zone { Id = 1, Name = "Riverside" }];

    private static MeterEditViewModel NewForm(Mock<IMeterRepository> repository) =>
        new(repository.Object, Zones, existing: null);

    private static void FillValidForm(MeterEditViewModel form)
    {
        form.SerialNumber = "AQ-3001";
        form.CustomerName = "Test Customer";
        form.Address = "7 Test Street";
        form.ZoneId = 1;
        form.InstalledOn = new DateTime(2025, 6, 1);
    }

    [Fact]
    public async Task Save_EmptyForm_ShowsValidationMessageAndWritesNothing()
    {
        var repository = new Mock<IMeterRepository>();
        var form = NewForm(repository);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Fix the highlighted fields, then save again.", form.ErrorMessage);
        repository.Verify(r => r.AddAsync(It.IsAny<Meter>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Save_SerialAlreadyUsed_ShowsMessageAndWritesNothing()
    {
        var repository = new Mock<IMeterRepository>();
        repository.Setup(r => r.SerialNumberExistsAsync("AQ-3001", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var form = NewForm(repository);
        FillValidForm(form);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Serial number AQ-3001 is already used by another meter.", form.ErrorMessage);
        repository.Verify(r => r.AddAsync(It.IsAny<Meter>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Save_ValidNewMeter_AddsItAndRaisesSaved()
    {
        var repository = new Mock<IMeterRepository>();
        var form = NewForm(repository);
        var saved = false;
        form.Saved += (_, _) => saved = true;
        FillValidForm(form);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.True(saved);
        Assert.Null(form.ErrorMessage);
        repository.Verify(r => r.AddAsync(
            It.Is<Meter>(m => m.SerialNumber == "AQ-3001" && m.ZoneId == 1 && m.Status == MeterStatus.Active),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Save_DatabaseRejectsDuplicate_ShowsFriendlyMessage()
    {
        var repository = new Mock<IMeterRepository>();
        repository.Setup(r => r.AddAsync(It.IsAny<Meter>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Microsoft.EntityFrameworkCore.DbUpdateException("unique index", (Exception?)null));
        var form = NewForm(repository);
        FillValidForm(form);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Could not save. The serial number may already exist.", form.ErrorMessage);
    }

    [Fact]
    public void FutureInstallationDate_IsRejected()
    {
        var result = MeterEditViewModel.ValidateInstalledOn(DateTime.Today.AddDays(1), null!);

        Assert.NotEqual(System.ComponentModel.DataAnnotations.ValidationResult.Success, result);
    }
}
