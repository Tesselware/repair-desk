using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tesselware.RepairDesk.Core;
using Tesselware.RepairDesk.Services;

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
    public DateTimeOffset CompletedAt => Run.CompletedAt;
    public HealthState State => Run.OverallState;
    public int CheckCount => Run.Snapshot.Checks.Count;
}

public sealed class RepairActionViewModel : INotifyPropertyChanged
{
    private bool _isSelected;
    private bool _isAvailable;

    public RepairActionViewModel(RepairActionDefinition definition)
    {
        Definition = definition;
        _isAvailable = definition.IsAvailable;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public RepairActionDefinition Definition { get; }
    public string Id => Definition.Id;
    public RepairActionKind Kind => Definition.Kind;
    public string Title => Definition.Title;
    public string Description => Definition.Description;
    public string Consequence => Definition.Consequence;
    public HealthState Risk => Definition.Risk;
    public bool SupportsUndo => Definition.SupportsUndo;
    public bool RequiresElevation => Definition.RequiresElevation;

    public bool IsAvailable
    {
        get => _isAvailable;
        set
        {
            if (_isAvailable == value)
            {
                return;
            }

            _isAvailable = value;
            if (!value)
            {
                IsSelected = false;
            }

            OnPropertyChanged();
            OnPropertyChanged(nameof(StateLabel));
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value && IsAvailable;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StateLabel));
        }
    }

    public string StateLabel => !IsAvailable
        ? "Заблокировано"
        : IsSelected ? "Выбрано" : "Доступно";

    public string RiskLabel => Risk switch
    {
        HealthState.Attention => "Средний риск",
        HealthState.Good => "Низкий риск",
        _ => "Информация"
    };

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class ExecutionLogViewModel
{
    public ExecutionLogViewModel(string title, RepairExecutionResult result)
    {
        Title = title;
        Message = result.Message;
        Success = result.Success;
        UndoAvailable = result.UndoAvailable;
    }

    public string Title { get; }
    public string Message { get; }
    public bool Success { get; }
    public bool UndoAvailable { get; }
    public string StateLabel => Success ? "Завершено" : "Не выполнено";
}
