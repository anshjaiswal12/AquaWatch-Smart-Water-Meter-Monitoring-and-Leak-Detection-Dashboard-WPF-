# Alerts (Step 9)

## Flow

```mermaid
flowchart LR
    Sync[Feed sync pass] --> Detect[AnomalyDetectionService]
    Detect -->|AlertRaised, sync thread| Notifier[AlertNotifier]
    Notifier -->|UI thread| Badge[Alerts badge]
    Notifier -->|UI thread| Toast[Toast in the shell]
    Notifier -->|UI thread| Grid[Alerts screen reloads]
    Grid -->|Go to meter| Selection[MeterSelection]
    Selection --> Meters[Meters screen selects the meter]
```

## Screen

- **Filters:** severity, type, zone and state (Open, Acknowledged, All). Filters run in SQL through `AlertFilter`.
- **Acknowledge:** one selected alert. An alert can be acknowledged only once; repeats are refused.
- **Acknowledge all shown:** asks for confirmation, then acknowledges the open alerts that match the current filter. It is one UPDATE, using the same filter as the grid.
- **Go to meter:** clears the Meters filters, selects the alert's meter, and opens the Meters screen.
- **Badge:** "Alerts (n)" counts alerts raised since the user last opened the Alerts screen.
- **Toast:** the newest alert, shown for six seconds in the top-right corner, with a Dismiss button.

## Decisions

- **The badge counts unseen alerts, not open alerts.** Open alerts are already shown on the screen and in the summary. The badge answers "what is new since I last looked?"
- **Events are re-raised on the UI thread.** `AnomalyDetectionService` raises `AlertRaised` on the sync thread. `AlertNotifier` posts to the UI thread through `IUiThread`, so view models never touch bound properties from a background thread.
- **Notifier is created before the first sync.** `App` resolves it before `StartAsync`, so alerts from the very first sync are counted.
- **Loads are serialized.** New alerts, filter changes and navigation can each start a load, so a `SemaphoreSlim` keeps them from interleaving.
- **Selection survives reloads.** A reload keeps the selected alert if it is still in the list, so a new alert does not clear the user's selection.

## Verification

| Check | Where | Result |
|---|---|---|
| Acknowledge once, refuse repeats, bulk acknowledge only matching rows, zone filter by the meter's zone, state filter | `AquaWatch.Tests` (Linux, SQLite) | Passing |
| Notifier counts and events, `MarkAllSeen` | `AquaWatch.UI.Tests` (Windows/CI) | Compiled, not run here |
| Alerts view model: serial and zone mapping, declined bulk acknowledge writes nothing, Go to meter requests and navigates | `AquaWatch.UI.Tests` (Windows/CI) | Compiled, not run here |
| Toast, badge text, grid layout, severity colors | Windows run | Not verified here |
