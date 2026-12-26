# Roadmap

## Done in the MVP

- WPF shell with Fluent-inspired light and dark themes
- Russian resource dictionary and local-first copy
- Overview, scan, history and settings sections
- Read-only system health snapshot
- Cancellation and visible loading states
- Local JSON history with bounded retention
- Core policy unit tests
- Architecture, UX and threat model documents
- CI workflow and PowerShell build scripts

## Next

- Add an English resource dictionary and a language switch
- Replace the approximate memory indicator with a documented native metric
- Add richer read-only diagnostics for services, Windows Update and component store
- Add snapshot export with an explicit destination and redaction preview
- Add visual regression checks on 100%, 125% and 150% scaling

## Repair phase after the safety review

- Define a versioned repair plan format
- Add a separate worker process with a strict operation allowlist
- Add preflight, backup and undo support per operation
- Add elevation only at execution time
- Add an audit timeline and recovery guidance
