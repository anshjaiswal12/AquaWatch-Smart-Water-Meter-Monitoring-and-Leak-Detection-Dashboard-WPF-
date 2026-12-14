# Dashboard and feed sync (Step 8)

## Data flow

```mermaid
flowchart LR
    API[Api: /api/readings] -->|HTTP + X-Api-Key| Client[MeterFeedClient]
    Client --> Ingest[ReadingIngestionService]
    Ingest -->|dedupe, store| DB[(SQLite / SQL Server)]
    Ingest --> Anomaly[AnomalyDetectionService]
    Worker[ReadingIngestionWorker] -->|every PollingIntervalSeconds| Ingest
    Worker --> Status[FeedStatusMonitor]
    Status -->|Changed| Shell[Status bar]
    Status -->|SyncCompleted| Dash[DashboardViewModel]
    Dash -->|SQL aggregates| DB
```

## Components

| Component | Where | Responsibility |
|---|---|---|
| `MeterFeedClient` | `Core/Feed` | HTTP adapter. Uses only the BCL, so Core keeps zero NuGet dependencies. |
| `ReadingIngestionService` | `Core/Services` | One sync pass. Keeps only readings newer than each meter's latest stored reading, stores them, runs anomaly detection, and moves `LastReadingAt` forward. |
| `ReadingIngestionWorker` | `UI/Services` | `BackgroundService`. Runs a pass immediately, then on a timer. Counts failures: Retrying, then Offline after 3 in a row. |
| `FeedStatusMonitor` | `UI/Services` | Holds the connection state. Events are raised on the UI thread. |
| `DashboardViewModel` | `UI/ViewModels` | KPI cards and a per-zone hourly chart. Reloads after each successful sync. Unsubscribes when disposed. |

## Decisions

- **The time window ends at the newest stored reading, not at the wall clock.** The simulator starts in January 2026. A "last 24 hours" window based on today's date would be empty. The window is the 24 hours ending at the next full hour after the newest reading.
- **The worker starts after the database is ready.** `App` runs migrations before `StartAsync`, so the first sync finds its tables.
- **A new DI scope for each sync pass.** The typed `HttpClient` is transient, and the ingestion service is transient. A long-lived singleton would keep one `HttpClient`, and with it an out-of-date connection handler.
- **Duplicates are filtered per meter.** The feed returns readings at or after `sinceUtc`, so the same reading can arrive again. A reading is stored only if it is newer than that meter's latest stored reading.
- **Status writes are targeted.** `SetLastReadingAsync` never moves the timestamp backwards, and status changes use `ExecuteUpdate`. Neither overwrites other columns.

## Chart and package notes

- Charts use LiveCharts 2.0.0 (`LiveChartsCore.SkiaSharpView.WPF`). The chart text color follows the theme.
- LiveCharts 2 WPF depends on OpenTK, a .NET Framework-only package used only by an OpenGL control. NuGet reports this as NU1701, and `TreatWarningsAsErrors` would fail the Release build. The warning is suppressed only in the two WPF projects, with a comment.
- If that dependency is unwanted, OxyPlot is the fallback named in the pack. It has not been used.

## What is verified where

| Check | Where | Result |
|---|---|---|
| `MeterFeedClient` parses the feed JSON, builds the `sinceUtc` query, and maps 401 and 5xx | `AquaWatch.Tests` (Linux) | Passing |
| The ingestion pass: dedupe, unknown serials, last-reading update, empty feed | `AquaWatch.Tests` (Linux, Moq) | Passing |
| End to end: real Api in-process, real client, real ingestion, SQLite. A second pass stores nothing new. A request without the key is refused. | `AquaWatch.Tests` (Linux) | Passing |
| SQL summary, status update, last-reading monotonic | `AquaWatch.Tests` (Linux, SQLite) | Passing |
| Dashboard view model: empty state, KPI text, error handling | `AquaWatch.UI.Tests` (Windows/CI) | Compiled, not run here |
| Charts, KPI layout, status bar, theme colors on the chart | Windows run | Not verified here |
