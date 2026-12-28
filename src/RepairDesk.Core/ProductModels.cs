namespace Tesselware.RepairDesk.Core;

public enum RepairActionKind
{
    ExportReport,
    ClearLocalHistory,
    WindowsRestorePoint
}

public enum AppSection
{
    Overview,
    Scan,
    RepairPlan,
    Execution,
    History,
    Settings
}

public enum HealthState
{
    Good,
    Attention,
    Info
}

public sealed record DiagnosticProfile(
    string Id,
    string Name,
    string Description,
    IReadOnlyList<string> EnabledCheckKeys,
    bool IsBuiltIn = false);

public sealed record AppSettings(
    string Theme = "light",
    string SelectedProfileId = "default",
    int HistoryRetention = 20,
    string Language = "ru-RU",
    bool HasCompletedOnboarding = false);

public sealed record RepairActionDefinition(
    string Id,
    string Title,
    string Description,
    string Consequence,
    RepairActionKind Kind,
    HealthState Risk,
    bool IsAvailable,
    bool SupportsUndo,
    bool RequiresElevation);

public sealed record HistoryBackup(
    string Path,
    DateTimeOffset CreatedAt,
    long SizeBytes);

public sealed record RepairExecutionResult(
    string ActionId,
    bool Success,
    string Message,
    string? BackupPath = null,
    bool UndoAvailable = false);
