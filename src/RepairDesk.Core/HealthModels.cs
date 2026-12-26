namespace Tesselware.RepairDesk.Core;

public enum HealthState
{
    Good,
    Attention,
    Info
}

public enum AppSection
{
    Overview,
    Scan,
    History,
    Settings
}

public sealed record HealthCheckItem(
    string Key,
    string Title,
    string Detail,
    HealthState State,
    string Value);

public sealed record SystemHealthSnapshot(
    DateTimeOffset CapturedAt,
    string WindowsVersion,
    string Architecture,
    TimeSpan Uptime,
    long MemoryTotalBytes,
    long MemoryAvailableBytes,
    long SystemDriveFreeBytes,
    long SystemDriveTotalBytes,
    IReadOnlyList<HealthCheckItem> Checks)
{
    public double SystemDriveFreeRatio => SystemDriveTotalBytes == 0
        ? 0
        : (double)SystemDriveFreeBytes / SystemDriveTotalBytes;

    public double MemoryAvailableRatio => MemoryTotalBytes == 0
        ? 0
        : (double)MemoryAvailableBytes / MemoryTotalBytes;
}

public sealed record DiagnosticRun(
    Guid Id,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    string Summary,
    HealthState OverallState,
    SystemHealthSnapshot Snapshot);
