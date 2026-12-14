# UI theming (Step 6)

AquaWatch ships with a light and a dark theme. The user switches them with the button at the bottom of the navigation
panel, and the choice is saved for the next run.

## How it fits together

| Layer | File | Role |
|---|---|---|
| Palette | `src/AquaWatch.UI/Styles/Colors.xaml` | Brand colors shared by both themes. |
| Theme | `src/AquaWatch.UI/Styles/Themes/Light.xaml`, `Dark.xaml` | Same color keys, different values. Only this layer changes between themes. |
| Brushes | `src/AquaWatch.UI/Styles/Brushes.xaml` | Semantic brush keys (`Brush.Text`, `SeverityHighBrush`, ...). They reference theme colors with `DynamicResource`. |
| Type and spacing | `Styles/Typography.xaml`, `Styles/Layout.xaml` | Font sizes, spacing scale and corner radii. |
| Controls | `Styles/Controls.xaml` | Implicit styles per control type, a rounded button template, a card template, and named styles (`PrimaryButton`, `NavButtonStyle`, `Headline`, `Caption`). |
| Icons | `Styles/Icons.xaml` | Vector icons as path geometry, so there are no image files. |
| Switching | `Services/ThemeService.cs` | Replaces the theme dictionary in the application's merged resources. |
| Persistence | `Services/ThemeSettingsStore.cs` | Saves the choice to `%LOCALAPPDATA%\AquaWatch\settings.json`. |

Merge order in `App.xaml` matters: palettes, then theme, then brushes, typography, layout, controls, data templates.

## Why a theme swap updates everything

Brushes use `DynamicResource` for theme colors. When `ThemeService.Apply` replaces the theme dictionary, WPF
re-evaluates every dynamic reference, so no view needs to be recreated or re-bound. Views must use brush keys
(`{DynamicResource Brush.Text}`), never raw colors.

## Two control templates

1. `RoundedButtonTemplate`: rounded border, `IsMouseOver` border highlight, `IsPressed` opacity change, and dimming when disabled. Applied implicitly to every `Button`.
2. `CardTemplate`: bordered, rounded container with padding. Used through the `CardContentControl` style by `KpiCard`.

## Reusable controls

- `Controls/KpiCard`: a card with `Title`, `Value` and `Subtitle` text (Dashboard, Step 8).
- `Controls/SeverityBadge`: a pill colored by `AlertSeverity` through `SeverityToBrushConverter`, which looks up `Severity{Level}Brush` (Alerts, Step 9).

## Meter status colors

`MeterStatusToBrushConverter` looks up `MeterStatus{Status}Brush`. Those keys are defined in `Brushes.xaml`
(`Active`, `Inactive`, `Faulty`, `UnderMaintenance`).

## Contrast

Ratios were calculated from the hex values in `Light.xaml` and `Dark.xaml` (WCAG 2.x relative luminance). All text pairs
are at least 4.5:1, which is the AA threshold for normal text.

| Theme | Pair | Ratio |
|---|---|---|
| Light | Text on Surface | 16.49 |
| Light | TextMuted on Surface | 6.73 |
| Light | Success on Surface | 4.89 |
| Light | Surface on Severity Low (badge) | 4.72 |
| Light | Surface on Severity Critical (badge) | 5.36 |
| Dark | Text on Surface | 15.55 |
| Dark | TextMuted on Surface | 8.47 |
| Dark | Surface on Severity Low (badge) | 10.02 |
| Dark | Surface on Severity High (badge) | 7.81 |

These are calculated values. They have not been checked with a screen reader or with a contrast tool on a real display.

## What is verified here, and what is not

- Verified on Linux: the solution builds in Release with 0 warnings. A script confirmed that all 43 `StaticResource` and `DynamicResource` keys in the XAML exist. The contrast values above were computed.
- Not verified here: how the screens look and how the switch behaves. WPF needs Windows, so visual checks are on the user's Windows machine. The `ThemeSettingsStore` tests are in `tests/AquaWatch.UI.Tests` and run on Windows or CI only.

## Manual check on Windows

1. Run `dotnet run --project src/AquaWatch.UI`.
2. Click "Dark theme" at the bottom of the navigation panel. The whole window should change, including the grid, buttons and status bar.
3. Click "Light theme" to switch back. Select each nav item and check that the accent bar follows the selection.
4. Close the app and reopen it. The last theme should still be active.
5. Delete `%LOCALAPPDATA%\AquaWatch\settings.json` to reset to the light theme.
