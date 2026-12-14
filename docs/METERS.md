# Meter management (Step 7)

The Meters screen lists every meter, filters them, and lets the user add, edit, delete and change the status of a meter.

## Screen

- **Filters:** search (serial number, customer name, address; case-insensitive), status and zone. Filtering runs in memory, because the fleet is small. The rules are in `Core/Meters/MeterFilter.cs`.
- **Grid:** serial, customer, zone and a colored status.
- **Details panel:** the selected meter, with Edit, Delete, and four status buttons. A status change re-reads the row before it writes, so a field changed by the feed (such as `LastReadingAt`) is not overwritten with stale data.
- **Refresh:** reloads from the database. The screen also reloads each time the user navigates to it.

## Add and edit

`MeterEditViewModel` validates the form with data annotations (through `ObservableValidator`):

| Field | Rule |
|---|---|
| Serial number | Required, up to 32 characters, format `AQ-1234` (four or more digits). Editable only when adding, because the feed uses it to match readings to meters. |
| Customer name | Required, up to 120 characters |
| Address | Required, up to 250 characters |
| Zone | Required |
| Installed on | Required, not in the future (`ValidateInstalledOn`) |

Before saving, the form checks whether the serial number is already used by another meter. If the database still rejects the save (for example, because another user added the same serial in the meantime), the `DbUpdateException` is caught and a message is shown.

The serial format lives in one place, `MeterRules.SerialNumberPattern` in Core, so the form and the rule cannot disagree.

## Delete

Deleting asks for confirmation first. The database removes the meter's readings and alerts through the cascade rules in `MeterConfiguration`/`ReadingConfiguration`/`AlertConfiguration`. Deleting a zone that still has meters is blocked by a restrict rule.

## Tests

| Project | What it covers | Runs on |
|---|---|---|
| `AquaWatch.Tests` | Serial rules, filter combinations, duplicate serial on insert and update, status persistence, serial exclusion when editing | Linux and Windows |
| `AquaWatch.UI.Tests` | Form validation, duplicate-serial message, friendly message on `DbUpdateException`, `Saved` event, main view model navigation | Windows and CI only |

## Known limits

- The view model catches `DbUpdateException`, so the UI project depends on EF Core's exception type. A later step could move this into the repository.
- Filtering loads the whole fleet. That is fine for 25 meters; a larger fleet would need server-side paging.
