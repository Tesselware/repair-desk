# Repair Desk UX and UI

## Design direction

Repair Desk follows Windows 11 Fluent patterns with a quieter product surface. The UI uses Segoe UI Variable, rounded surfaces, restrained borders, a single accent color, and clear state labels. Mica-like depth is represented with layered surfaces so the app still reads well on machines where a composited material is unavailable.

The product is local-first. The top bar says "Локальная диагностика" and the main action says exactly what it does. The MVP does not promise a repair result because it only gathers read-only evidence.

## Navigation

The left navigation contains four sections.

- Обзор shows the current status and the main action.
- Проверка runs the read-only diagnostic flow.
- История lists local reports.
- Настройки switches the theme and clears local history.

The selected section keeps an accent-tinted background. The active section title and supporting text are repeated in the content header so a user who enters with a keyboard still has context.

## Screens

### Обзор

The hero card contains a read-only badge, the latest state, an explanation, and the primary action. A secondary panel shows the last run and states that the current MVP makes no system changes.

The lower area contains the indicators card and a short safety boundary card. Before the first scan the indicators area shows an empty state that explains what will be collected.

### Проверка

The scan card contains the current stage, an indeterminate-looking but percentage-based progress bar, the scan scope, and cancel and repeat controls. The results card uses one row per indicator with a value, a state label, and a supporting detail.

The loading state remains readable when the scan is slow. The cancel action stops at the next safe checkpoint and reports that no system change was made.

### История

Each local run shows its summary, local date and overall state. The empty state tells the user what will be saved after the first completed scan. Clearing history removes the JSON store and the in-memory list.

### Настройки

The first card switches between light and dark resources. The second card describes local storage and offers the clear-history action.

## States

Every primary screen supports the following states.

| State | Visible treatment |
| --- | --- |
| Empty | Short explanation and one useful next action |
| Loading | Current stage, progress, disabled repeat action, enabled cancel action |
| Success | Completed status, values, timestamp and local-only notice |
| Attention | Yellow state label, concrete explanation and unchanged system notice |
| Error | Plain-language message, retry action and explicit statement that no repair ran |
| Cancelled | Cancelled status with a path back to the scan screen |

State color is paired with text. A user who cannot distinguish colors still sees the same meaning.

## Theme tokens

The light palette uses a cool near-white background, white surfaces, a blue accent, and dark slate text. The dark palette uses charcoal surfaces, a pale cyan accent, and light text. Both themes keep borders and focus rings visible.

The style layer defines tokens for window background, sidebar, surface, subtle surface, border, primary text, secondary text, accent, success, warning, danger, and focus. Components use the token names through `DynamicResource`, so a theme swap updates the open window.

## Keyboard and accessibility

- Every navigation item is a real `Button` with a command.
- The focus ring uses the accent token and remains visible on both themes.
- Navigation order follows the visual order from the sidebar to the main content.
- The main scan and cancel actions have text labels and are not represented by icons alone.
- Progress and error text is placed beside the visual indicator.
- Text wraps for long Russian strings and the minimum window width is 940 px.
- The MVP inherits Windows text scaling and uses a high-contrast-safe token system.

## Russian interface and future English

Russian is the default resource dictionary. Strings are kept in `Resources/Strings.ru-RU.xaml` and loaded through `DynamicResource` or `LocalizationService`. A future `Strings.en-US.xaml` can replace the dictionary without changing the view model contract.

The layout keeps wider button padding and wraps supporting text. This gives the English version room for longer labels without relying on truncation.

## Interaction rules

- The primary button always uses a verb, for example "Запустить проверку".
- Destructive or privileged actions are absent from this MVP.
- The user sees the scope before the scan begins.
- A scan can be repeated after completion.
- History clearing is explicit and available from both settings and history.
- A scan failure leaves the device unchanged and presents a retry path.


## 0.3.0 flow additions

The shell now includes Plan and Execution sections. Plan rows use checkboxes, risk labels, consequence text and a disabled state for blocked operations. Execution shows one result per selected action and offers undo only when the action returned a verified local backup.

Settings adds persistent diagnostic profiles. Keyboard shortcuts provide fast access to the primary scan and report export without bypassing the same command and confirmation paths used by buttons.


## Release 0.3.0 first-run and recovery states

A first-run card explains local storage and the read-only scan before the first action. The user can dismiss it and continue to the overview.

The restore-point plan row shows as available only when the current process is elevated. A non-elevated session sees the consequence and a disabled state. Corrupt local history is recovered without a modal failure loop.
