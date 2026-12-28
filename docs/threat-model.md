# Repair Desk threat model

## Security goal

The MVP must be useful while keeping the device unchanged. It may read a small, documented set of system indicators and write a local report under the current user's profile. It must not escalate privileges, execute arbitrary commands, modify system state, or send data to a remote endpoint.

## Assets

- Windows system state
- Local diagnostic history
- Application integrity
- User trust in the reported state
- Future repair plans and audit logs

## Trust boundaries

### Current MVP

The WPF shell, view model, read-only service and JSON history store all run under the current user's identity. The history file is outside the application directory and is only intended for the current user's profile.

### Future repair version

The UI and an elevated worker will be separate trust zones. The worker will be the only component allowed to request elevation or call state-changing Windows APIs. A versioned IPC contract will be the boundary between them.

## Threats and controls

| Threat | Impact | MVP control | Future control |
| --- | --- | --- | --- |
| Arbitrary command injection | System compromise | No shell or command execution exists | Allowlist operation IDs and structured parameters |
| Unexpected elevation | Silent system changes | No manifest requesting elevation | Separate signed worker and just-in-time consent |
| Registry or service mutation | Broken Windows state | Registry is opened read-only and services are untouched | Preview, backup, undo and post-step audit event |
| Malformed local history | App failure or misleading UI | JSON parse errors return an empty history and the scan remains read-only | Schema versioning and migration tests |
| Path traversal in history | Write outside the profile | Fixed path under `LocalApplicationData`, no user-provided path | Canonical path checks and restricted export locations |
| Data leakage | Privacy loss | No network layer, no document scanning, local-only report | Explicit export consent and redaction policy |
| UI spoofing | User confirms the wrong action | No privileged action in MVP, clear product identity | Show operation name, impact, rollback, and plan hash |
| Denial of service during scan | Unresponsive UI | Cancellation token and staged async work | Per-operation timeout and bounded worker queue |
| Supply-chain dependency risk | Build or runtime compromise | WPF and framework APIs only in the app | Pin packages, verify lock files and sign releases |

## Safe MVP boundary

The following actions are allowed.

- Read Windows product identity from a fixed registry key.
- Read OS architecture and uptime.
- Read process-visible memory data.
- Read system drive capacity.
- Write a bounded JSON history file under the current user's local profile.
- Change only in-memory theme resources.

The following actions are blocked from the MVP.

- Registry writes
- Service changes
- Driver changes
- Windows Update actions
- File deletion outside the app's own history file
- Shell, PowerShell, WMI or arbitrary process execution
- Administrator elevation
- Network calls and telemetry

## Release gates for repair features

Before a state-changing operation enters the product, it needs a read-only preview, a specific user confirmation, a backup or restore story, a tested undo path where technically possible, an audit entry, and a failure mode that leaves the rest of the plan understandable. If one of these pieces is missing, the operation stays in diagnostics.


## 0.3.0 write-flow boundary

The release has two real write flows. Report export writes a JSON file chosen through the standard save dialog. Local-history clearing creates a backup in the same Repair Desk data directory before deleting the history file. The execution screen shows the result and exposes undo for the latter.

The Windows restore point action is available only when the process is already elevated. It uses the SystemRestore WMI API, asks for confirmation, rejects non-zero return codes and never executes arbitrary commands.


## Release 0.3.0 system action

The restore-point path is a real Windows API integration through `SystemRestore` WMI. It requires Windows and an administrator token. The app does not auto-elevate, runs a confirmation dialog immediately before the call, and treats every non-zero WMI return code as failure. The action has no false success state and no claim of undo inside Repair Desk.

Corrupt history is quarantined rather than overwritten. This preserves the original bytes for support and keeps the app able to create a fresh document.

