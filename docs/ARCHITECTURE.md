# Architecture

AquaWatch is split into five projects. Dependencies point **inward toward `AquaWatch.Core`**, which has no dependencies on other projects or NuGet packages.

```mermaid
flowchart LR
    UI["AquaWatch.UI<br/>WPF, MVVM"] --> Data["AquaWatch.Data<br/>EF Core, repositories"]
    UI --> Core["AquaWatch.Core<br/>models, interfaces, DTOs, options"]
    Data --> Core
    Api["AquaWatch.Api<br/>ASP.NET Web API + meter simulator"] --> Core
    UI -. "HttpClient only<br/>(no project reference)" .-> Api
    Tests["AquaWatch.Tests / AquaWatch.UI.Tests"] -.-> UI
    Tests -.-> Data
    Tests -.-> Api
```

| Project | Responsibility | References |
|---|---|---|
| `AquaWatch.Core` | Domain entities, enums, repository and service interfaces, DTOs (contracts), options classes, `IClock`. No implementations of I/O. | none |
| `AquaWatch.Data` | EF Core `DbContext`, entity configurations, migrations, repository implementations, seed data. | Core |
| `AquaWatch.Api` | ASP.NET Web API and the background meter simulator that stands in for a third-party metering system. | Core |
| `AquaWatch.UI` | WPF app: views, view models, services (dialogs, navigation, HTTP feed client), styles, converters. | Core, Data |

## Rules

1. **The UI never references the Api.** It talks to the Api only through `HttpClient`, the same way it would talk to a real third-party system.
2. **Core contains no implementations of I/O.** Repositories, HTTP clients, and file writers live in Data, UI, or Api.
3. **Services and view models depend on interfaces** declared in Core (Dependency Inversion). The composition root (`App.xaml.cs`, added in Step 5) is the only place that picks concrete classes.
4. **Anomaly rules are pure.** They take readings and options and return findings, with no database or UI access.

## Why it is split this way

- A separate `Api` project plays the third party. The client integration is real HTTP with an API key, not an in-process shortcut, so the same code would work against a real vendor API.
- `Core` holds the contracts both sides agree on (`MeterReadingDto` and friends), so the Api and the UI cannot drift apart silently.
