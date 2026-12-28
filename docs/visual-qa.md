# Visual QA report

## Scope

Visual QA was performed against the Release WPF build on Windows 11 with the Russian resource dictionary. The app was launched from `src\RepairDesk.App\bin\Release\net8.0-windows\Tesselware.RepairDesk.exe`.

## Checks completed

| Area | Result | Notes |
| --- | --- | --- |
| Initial overview | Passed | Main title, local-only badge, primary scan action, safety card and indicator card were visible. |
| Existing history state | Passed | A saved snapshot restored the overview with 5 indicators and a timestamp. |
| Read-only scan | Passed | The scan completed with Windows, architecture, uptime, system disk and memory values. |
| Loading and completion state | Passed | Progress reached 100%, the completion message appeared, and cancel became disabled after completion. |
| Light theme | Passed | The captured screen showed readable text, blue primary action, visible borders and a green local-status marker. |
| Dark theme | Code path verified | `Theme.Dark.xaml` is a runtime resource dictionary and `ThemeService.Apply("dark")` swaps it. Direct click verification was blocked by the desktop environment described below. |
| Navigation tree | Passed in AX tree | Обзор, Проверка, История and Настройки were exposed as buttons with Russian labels. |
| Keyboard semantics | Partial | Navigation controls are real buttons with commands and the AX tree exposes them. A full Tab traversal was blocked by unrelated always-on-top windows. |
| 100% layout | Passed by screenshot and AX | The default window rendered at 1180×760 device-independent units without clipped primary content. |
| 125% layout | Smoke only | No system-wide DPI change was applied. The window uses device-independent WPF units, wrapping text and a scroll viewer. |
| 200% layout | Smoke only | No system-wide DPI change was applied. The minimum window and wrapping rules are documented, but a full 200% desktop pass needs an isolated display profile. |
| Error state | Code path verified | `HasError` renders a red-tinted message inside the scan card. |

## Fixes made during QA

- Changed the Windows indicator detail from a duplicate product string to `Версия операционной системы`.
- Added the visible error-state panel in the scan card.
- Added the `--qa-topmost` launch flag for local QA. Normal launches do not become always-on-top.
- Added a dark-theme primary button foreground token so the cyan accent keeps readable contrast.

## Environment limitation

The desktop session runs several Tesselware utilities with always-on-top windows. QuickActions, ContextMenu Studio, BatteryWatch and Searchlight repeatedly covered the Repair Desk window after activation. The native UI helper could still inspect Repair Desk's accessibility tree and capture the initial screen, but reliable coordinate clicks and a complete keyboard traversal were not possible without changing unrelated applications.

No global display scaling setting was changed. The 125% and 200% entries are smoke checks based on WPF device-independent layout, not a full DPI matrix run.



## 0.3.0 checks added by code and fixtures

- Plan action definitions were checked for available, blocked and undo-capable states.
- Persistence fixtures cover settings, profiles, history backup and restore, and JSON report export.
- The dark-theme primary button contrast fix remains in place for the expanded plan and execution surfaces.

## Release 0.3.0 GUI pass

- Overview screenshot passed in light theme with profile card and plan entry point.
- Plan screenshot passed with two available local actions and one blocked Windows restore-point preview.
- Execution screenshot passed with empty execution state and disabled undo.
- Settings screenshot passed with persistent profile selector and theme controls.
- Dark overview screenshot passed with readable cyan primary action text and visible focus/selection states.
- Dark settings screenshot initially exposed white TextBox and ComboBox surfaces. `Theme.Common.xaml` now provides surface, foreground and border tokens for TextBox, ComboBox, ComboBoxItem, ListBoxItem and CheckBox.


## Release 0.3.0 checks

- First-run onboarding card is bound to `HasCompletedOnboarding` and has a real persistence command.
- Restore-point action is disabled in the non-elevated QA session and stays explicit in the plan.
- The final Debug build and all 9 tests pass after adding the WMI dependency and schema recovery.
