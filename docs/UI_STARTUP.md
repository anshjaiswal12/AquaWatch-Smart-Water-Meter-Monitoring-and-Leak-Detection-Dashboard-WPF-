# WPF startup flow

1. **`App.OnStartup`** hooks the global exception handlers (dispatcher, `AppDomain`, unobserved tasks).
2. **`BuildHost`** creates the generic host. It loads `appsettings.json` and environment variables, starts Serilog file logging to `%LOCALAPPDATA%\AquaWatch\logs`, and calls `AddAquaWatchUi`.
3. **`AddAquaWatchUi`** (the composition root) binds the options, registers the data layer (`AddDataLayer`), the anomaly rules and service, navigation, dialogs, view models, and the main window.
4. **`host.StartAsync()`** starts the host.
5. **`DatabaseInitializer.InitializeAsync()`** applies pending EF Core migrations. If the database cannot be reached, it shows a message and the app shuts down with exit code 1.
6. **`MainWindow` is resolved from DI.** `App` sets its `DataContext` to `MainViewModel`, which shows the starting screen through `IViewModelFactory`.
7. **Shutdown:** `OnExit` stops the host, then flushes the logs.

## Why the code-behind is empty

Views and the window only call `InitializeComponent`. Everything else is in view models and services, so it can be tested without a window.

## Where `new` is allowed

Only in `AddAquaWatchUi` (and in `App` for the host builder). Everywhere else, dependencies arrive through constructors.

## Scope rules

The DI container runs with scope validation in Development, so singleton services must not depend on scoped ones. All services in this app are singletons. Repositories are singletons too, because they hold no state of their own.
