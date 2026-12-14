using AquaWatch.Core.Enums;
using AquaWatch.Core.Repositories;
using AquaWatch.Core.Services;
using AquaWatch.UI.Navigation;
using AquaWatch.UI.Services;
using AquaWatch.UI.ViewModels;
using Moq;
using Xunit;

namespace AquaWatch.UI.Tests.ViewModels;

/// <summary>Runs on Windows and CI only (WPF needs the Windows Desktop runtime).</summary>
public sealed class MainViewModelTests
{
    private static (Mock<IViewModelFactory> Factory, DashboardViewModel Dashboard, MetersViewModel Meters) Factory()
    {
        var dashboard = new DashboardViewModel(
            new Mock<IReadingRepository>().Object,
            new Mock<IAlertRepository>().Object,
            new Mock<IFeedStatusMonitor>().Object,
            new Mock<IThemeService>().Object);
        var meters = new MetersViewModel(
            new Mock<IMeterRepository>().Object,
            new Mock<IZoneRepository>().Object,
            new Mock<IDialogService>().Object,
            new Mock<IMeterEditorService>().Object,
            new Mock<IMeterSelection>().Object);
        var factory = new Mock<IViewModelFactory>();
        factory.Setup(f => f.Create(AppView.Dashboard)).Returns(dashboard);
        factory.Setup(f => f.Create(AppView.Meters)).Returns(meters);
        return (factory, dashboard, meters);
    }

    [Fact]
    public void Constructor_ShowsTheStartingScreen()
    {
        var (factory, dashboard, _) = Factory();

        var viewModel = new MainViewModel(new NavigationService(), factory.Object, new Mock<IThemeService>().Object, new Mock<IFeedStatusMonitor>().Object, new Mock<IAlertNotifier>().Object);

        Assert.Same(dashboard, viewModel.CurrentViewModel);
    }

    [Fact]
    public void NavigateCommand_ShowsTheRequestedScreen()
    {
        var (factory, _, meters) = Factory();
        var viewModel = new MainViewModel(new NavigationService(), factory.Object, new Mock<IThemeService>().Object, new Mock<IFeedStatusMonitor>().Object, new Mock<IAlertNotifier>().Object);

        viewModel.NavigateCommand.Execute(AppView.Meters);

        Assert.Same(meters, viewModel.CurrentViewModel);
    }

    [Fact]
    public void NavigationService_SameScreenTwice_RaisesNoSecondEvent()
    {
        var navigation = new NavigationService();
        var raised = 0;
        navigation.Navigated += (_, _) => raised++;

        navigation.NavigateTo(AppView.Dashboard);
        navigation.NavigateTo(AppView.Meters);
        navigation.NavigateTo(AppView.Meters);

        Assert.Equal(1, raised);
        Assert.Equal(AppView.Meters, navigation.CurrentView);
    }

    [Fact]
    public void LastSyncText_BeforeAnySync_SaysNever()
    {
        var (factory, _, _) = Factory();
        var viewModel = new MainViewModel(new NavigationService(), factory.Object, new Mock<IThemeService>().Object, new Mock<IFeedStatusMonitor>().Object, new Mock<IAlertNotifier>().Object);

        Assert.Equal("Last sync: never", viewModel.LastSyncText);
    }
}
