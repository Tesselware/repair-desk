using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.ViewModels;

public sealed class HealthCheckViewModel
{
    public HealthCheckViewModel(HealthCheckItem item)
    {
        Key = item.Key;
        Title = item.Title;
        Detail = item.Detail;
        State = item.State;
        Value = item.Value;
    }

    public string Key { get; }
    public string Title { get; }
    public string Detail { get; }
    public HealthState State { get; }
    public string Value { get; }
}

public sealed class HistoryItemViewModel
{
    public HistoryItemViewModel(DiagnosticRun run)
    {
        Run = run;
    }

    public DiagnosticRun Run { get; }
    public string Summary => Run.Summary;
    public DateTimeOffset StartedAt => Run.StartedAt;
    public HealthState State => Run.OverallState;
}
