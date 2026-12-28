using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Tesselware.RepairDesk.Commands;
using Tesselware.RepairDesk.Core;
using Tesselware.RepairDesk.Services;

namespace Tesselware.RepairDesk.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly SystemHealthService _healthService = new();
    private readonly HistoryService _historyService = new();
    private readonly SettingsService _settingsService = new();
    private readonly ProfileService _profileService = new();
    private readonly RepairActionService _repairActionService;
    private CancellationTokenSource? _scanCancellation;
    private AppSettings _settings = new();
    private AppSection _currentSection = AppSection.Overview;
    private SystemHealthSnapshot? _currentSnapshot;
    private HistoryItemViewModel? _selectedHistoryItem;
    private bool _isScanning;
    private bool _isExecutingPlan;
    private double _progressValue;
    private string _scanStatus = LocalizationService.Get("PreparingScan");
    private string? _errorMessage;
    private bool _hasLoadedHistory;
    private bool _isInitializing;
    private string _selectedProfileId = ProfileService.DefaultProfile.Id;
    private string _newProfileName = string.Empty;
    private string _planStatus = "Выберите действия, чтобы собрать безопасный план.";
    private string _executionSummary = "Операции ещё не запускались.";
    private string? _undoBackupPath;

    public MainViewModel()
    {
        _repairActionService = new RepairActionService(_historyService);
        NavigateCommand = new RelayCommand(parameter => Navigate(parameter?.ToString()));
        StartScanCommand = new AsyncRelayCommand(StartScanAsync, () => !IsScanning && !IsExecutingPlan);
        CancelScanCommand = new RelayCommand(_ => CancelScan(), _ => IsScanning);
        ClearHistoryCommand = new AsyncRelayCommand(ExecuteClearHistoryAsync, () => History.Count > 0 && !IsScanning && !IsExecutingPlan);
        ExecutePlanCommand = new AsyncRelayCommand(ExecutePlanAsync, () => PlanActions.Any(action => action.IsSelected && action.IsAvailable) && !IsExecutingPlan && !IsScanning);
        UndoLastActionCommand = new AsyncRelayCommand(UndoLastActionAsync, () => UndoAvailable && !IsExecutingPlan);
        ExportCurrentReportCommand = new AsyncRelayCommand(ExportCurrentReportAsync, () => HasSnapshot && !IsExecutingPlan);
        ExportSelectedReportCommand = new AsyncRelayCommand(ExportSelectedReportAsync, () => SelectedHistoryItem is not null && !IsExecutingPlan);
        SetThemeCommand = new RelayCommand(parameter => SetTheme(parameter?.ToString()));
        CompleteOnboardingCommand = new RelayCommand(_ => CompleteOnboarding());
        CreateProfileCommand = new AsyncRelayCommand(CreateProfileAsync, () => !string.IsNullOrWhiteSpace(NewProfileName));
        foreach (var action in CreatePlanActions())
        {
            PlanActions.Add(action);
        }
        _ = InitializeAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<HealthCheckViewModel> Checks { get; } = new();
    public ObservableCollection<HistoryItemViewModel> History { get; } = new();
    public ObservableCollection<DiagnosticProfile> Profiles { get; } = new();
    public ObservableCollection<RepairActionViewModel> PlanActions { get; } = new();
    public ObservableCollection<ExecutionLogViewModel> ExecutionLog { get; } = new();

    public ICommand NavigateCommand { get; }
    public AsyncRelayCommand StartScanCommand { get; }
    public ICommand CancelScanCommand { get; }
    public AsyncRelayCommand ClearHistoryCommand { get; }
    public AsyncRelayCommand ExecutePlanCommand { get; }
    public AsyncRelayCommand UndoLastActionCommand { get; }
    public AsyncRelayCommand ExportCurrentReportCommand { get; }
    public AsyncRelayCommand ExportSelectedReportCommand { get; }
    public ICommand SetThemeCommand { get; }
    public ICommand CompleteOnboardingCommand { get; }
    public AsyncRelayCommand CreateProfileCommand { get; }

    public AppSection CurrentSection
    {
        get => _currentSection;
        set
        {
            if (_currentSection == value)
            {
                return;
            }

            _currentSection = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentSectionTitle));
            OnPropertyChanged(nameof(CurrentSectionSubtitle));
        }
    }

    public string CurrentSectionTitle => CurrentSection switch
    {
        AppSection.Scan => LocalizationService.Get("ScanTitle"),
        AppSection.RepairPlan => LocalizationService.Get("PlanTitle"),
        AppSection.Execution => LocalizationService.Get("ExecutionTitle"),
        AppSection.History => LocalizationService.Get("HistoryTitle"),
        AppSection.Settings => LocalizationService.Get("SettingsTitle"),
        _ => LocalizationService.Get("OverviewTitle")
    };

    public string CurrentSectionSubtitle => CurrentSection switch
    {
        AppSection.Scan => LocalizationService.Get("ScanSubtitle"),
        AppSection.RepairPlan => LocalizationService.Get("PlanSubtitle"),
        AppSection.Execution => LocalizationService.Get("ExecutionSubtitle"),
        AppSection.History => LocalizationService.Get("HistorySubtitle"),
        AppSection.Settings => LocalizationService.Get("SettingsSubtitle"),
        _ => LocalizationService.Get("OverviewSubtitle")
    };

    public SystemHealthSnapshot? CurrentSnapshot
    {
        get => _currentSnapshot;
        private set
        {
            _currentSnapshot = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSnapshot));
            OnPropertyChanged(nameof(OverviewTitle));
            OnPropertyChanged(nameof(OverviewDetail));
            OnPropertyChanged(nameof(LastRunText));
            OnPropertyChanged(nameof(OverallState));
            OnPropertyChanged(nameof(OverallStateLabel));
            OnPropertyChanged(nameof(ActiveProfileName));
            RefreshPlanActions();
            RaiseCommandStates();
        }
    }

    public HistoryItemViewModel? SelectedHistoryItem
    {
        get => _selectedHistoryItem;
        set
        {
            if (ReferenceEquals(_selectedHistoryItem, value))
            {
                return;
            }

            _selectedHistoryItem = value;
            OnPropertyChanged();
            RaiseCommandStates();
        }
    }

    public bool HasSnapshot => CurrentSnapshot is not null;
    public bool HasHistory => History.Count > 0;
    public bool HasExecutionLog => ExecutionLog.Count > 0;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasLoadedHistory => _hasLoadedHistory;
    public bool IsFirstRun => !_settings.HasCompletedOnboarding;
    public bool UndoAvailable => !string.IsNullOrWhiteSpace(_undoBackupPath);

    public string OverviewTitle => CurrentSnapshot is null
        ? LocalizationService.Get("NoScanYet")
        : OverallStateLabel;

    public string OverviewDetail => CurrentSnapshot is null
        ? LocalizationService.Get("NoScanYetDetail")
        : $"{CurrentSnapshot.Checks.Count} показателей проверено в профиле «{ActiveProfileName}». {LocalizationService.Get("NoChanges")}.";

    public string LastRunText => CurrentSnapshot is null
        ? LocalizationService.Get("NoScanYet")
        : CurrentSnapshot.CapturedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    public HealthState OverallState => CurrentSnapshot?.Checks is { Count: > 0 } checks
        ? HealthPolicy.GetOverallState(checks)
        : HealthState.Info;

    public string OverallStateLabel => OverallState switch
    {
        HealthState.Good => LocalizationService.Get("Good"),
        HealthState.Attention => LocalizationService.Get("Attention"),
        _ => LocalizationService.Get("Info")
    };

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (_isScanning == value)
            {
                return;
            }

            _isScanning = value;
            OnPropertyChanged();
            RaiseCommandStates();
        }
    }

    public bool IsExecutingPlan
    {
        get => _isExecutingPlan;
        private set
        {
            if (_isExecutingPlan == value)
            {
                return;
            }

            _isExecutingPlan = value;
            OnPropertyChanged();
            RaiseCommandStates();
        }
    }

    public double ProgressValue
    {
        get => _progressValue;
        private set
        {
            _progressValue = value;
            OnPropertyChanged();
        }
    }

    public string ScanStatus
    {
        get => _scanStatus;
        private set
        {
            _scanStatus = value;
            OnPropertyChanged();
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            _errorMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasError));
        }
    }

    public string PlanStatus
    {
        get => _planStatus;
        private set
        {
            _planStatus = value;
            OnPropertyChanged();
        }
    }

    public string ExecutionSummary
    {
        get => _executionSummary;
        private set
        {
            _executionSummary = value;
            OnPropertyChanged();
        }
    }

    public string UndoStatus => UndoAvailable
        ? "Доступен undo для последнего локального действия."
        : "Для текущего плана нет действия с доступным undo.";

    public string SelectedProfileId
    {
        get => _selectedProfileId;
        set
        {
            if (_selectedProfileId == value)
            {
                return;
            }

            _selectedProfileId = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ActiveProfileName));
            OnPropertyChanged(nameof(ActiveProfileDescription));
            RefreshPlanActions();
            if (!_isInitializing)
            {
                _ = SaveSettingsAsync();
            }
        }
    }

    public string NewProfileName
    {
        get => _newProfileName;
        set
        {
            _newProfileName = value;
            OnPropertyChanged();
            CreateProfileCommand.RaiseCanExecuteChanged();
        }
    }

    public string ActiveProfileName => ActiveProfile.Name;
    public string ActiveProfileDescription => ActiveProfile.Description;
    public string CurrentThemeLabel => ThemeService.CurrentTheme == "dark" ? "Тёмная тема" : "Светлая тема";
    public bool CanCreateWindowsRestorePoint => _repairActionService.CanCreateWindowsRestorePoint;
    public DiagnosticProfile ActiveProfile => Profiles.FirstOrDefault(profile => profile.Id == SelectedProfileId)
        ?? ProfileService.DefaultProfile;

    private async Task InitializeAsync()
    {
        _isInitializing = true;
        try
        {
            _settings = await _settingsService.LoadAsync();
            ThemeService.Apply(_settings.Theme);
            OnPropertyChanged(nameof(CurrentThemeLabel));
            OnPropertyChanged(nameof(IsFirstRun));

            var profiles = await _profileService.LoadAsync();
            foreach (var profile in profiles)
            {
                Profiles.Add(profile);
            }

            _selectedProfileId = Profiles.Any(profile => profile.Id == _settings.SelectedProfileId)
                ? _settings.SelectedProfileId
                : ProfileService.DefaultProfile.Id;
            OnPropertyChanged(nameof(SelectedProfileId));
            OnPropertyChanged(nameof(ActiveProfileName));
            OnPropertyChanged(nameof(ActiveProfileDescription));

            await LoadHistoryAsync();
        }
        catch (Exception)
        {
            ErrorMessage = LocalizationService.Get("ErrorDetail");
        }
        finally
        {
            _isInitializing = false;
            RefreshPlanActions();
            RaiseCommandStates();
        }
    }

    private void Navigate(string? section)
    {
        if (Enum.TryParse<AppSection>(section, true, out var result))
        {
            CurrentSection = result;
        }
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var runs = await _historyService.LoadAsync();
            History.Clear();
            foreach (var run in runs.OrderByDescending(item => item.StartedAt))
            {
                History.Add(new HistoryItemViewModel(run));
            }

            if (History.Count > 0)
            {
                SelectedHistoryItem = History[0];
                ApplySnapshot(History[0].Run.Snapshot);
            }
        }
        catch (Exception)
        {
            ErrorMessage = LocalizationService.Get("ErrorDetail");
        }
        finally
        {
            _hasLoadedHistory = true;
            OnPropertyChanged(nameof(HasLoadedHistory));
            OnPropertyChanged(nameof(HasHistory));
            RefreshPlanActions();
            RaiseCommandStates();
        }
    }

    private async Task StartScanAsync()
    {
        _scanCancellation?.Dispose();
        _scanCancellation = new CancellationTokenSource();
        ErrorMessage = null;
        IsScanning = true;
        CurrentSection = AppSection.Scan;
        ProgressValue = 0;
        ScanStatus = LocalizationService.Get("PreparingScan");
        CurrentSnapshot = null;
        Checks.Clear();

        try
        {
            var progress = new Progress<double>(value =>
            {
                ProgressValue = value * 100;
                ScanStatus = value >= 1
                    ? LocalizationService.Get("ScanComplete")
                    : LocalizationService.Get("Scanning");
            });
            var snapshot = await _healthService.CollectSnapshotAsync(progress, _scanCancellation.Token, ActiveProfile);
            ApplySnapshot(snapshot);
            var run = new DiagnosticRun(
                Guid.NewGuid(),
                snapshot.CapturedAt,
                DateTimeOffset.Now,
                $"Проверено {snapshot.Checks.Count} показателей в профиле «{ActiveProfileName}»",
                HealthPolicy.GetOverallState(snapshot.Checks),
                snapshot);
            History.Insert(0, new HistoryItemViewModel(run));
            while (History.Count > Math.Clamp(_settings.HistoryRetention, 1, 100))
            {
                History.RemoveAt(History.Count - 1);
            }

            await _historyService.SaveAsync(History.Select(item => item.Run));
            SelectedHistoryItem = History[0];
            PlanStatus = "Сканирование завершено. План готов к проверке.";
            OnPropertyChanged(nameof(HasHistory));
            RefreshPlanActions();
        }
        catch (OperationCanceledException)
        {
            ScanStatus = "Проверка отменена. Изменений в системе не выполнено.";
        }
        catch (Exception)
        {
            ErrorMessage = LocalizationService.Get("ErrorDetail");
            ScanStatus = LocalizationService.Get("ErrorTitle");
        }
        finally
        {
            IsScanning = false;
            _scanCancellation?.Dispose();
            _scanCancellation = null;
            RaiseCommandStates();
        }
    }

    private void ApplySnapshot(SystemHealthSnapshot snapshot)
    {
        CurrentSnapshot = snapshot;
        Checks.Clear();
        foreach (var check in snapshot.Checks)
        {
            Checks.Add(new HealthCheckViewModel(check));
        }

        ScanStatus = LocalizationService.Get("ScanComplete");
        ProgressValue = 100;
    }

    private void CancelScan() => _scanCancellation?.Cancel();

    private async Task ExecutePlanAsync()
    {
        var selectedActions = PlanActions.Where(action => action.IsSelected && action.IsAvailable).ToList();
        if (selectedActions.Count == 0)
        {
            PlanStatus = "Выберите хотя бы одно доступное действие.";
            return;
        }

        ErrorMessage = null;
        IsExecutingPlan = true;
        CurrentSection = AppSection.Execution;
        ExecutionLog.Clear();
        OnPropertyChanged(nameof(HasExecutionLog));
        var completed = 0;
        var skipped = 0;

        try
        {
            foreach (var action in selectedActions)
            {
                RepairExecutionResult result;
                switch (action.Kind)
                {
                    case RepairActionKind.ExportReport:
                        result = await ExportCurrentReportInternalAsync();
                        break;
                    case RepairActionKind.ClearLocalHistory:
                        result = await ClearHistoryInternalAsync();
                        break;
                    case RepairActionKind.WindowsRestorePoint:
                        if (MessageBox.Show(
                                "Windows создаст точку восстановления с именем Tesselware Repair Desk 0.3.0. Продолжить?",
                                "Создать точку восстановления",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning) != MessageBoxResult.Yes)
                        {
                            result = new RepairExecutionResult(action.Id, false, "Действие отменено пользователем.");
                        }
                        else
                        {
                            result = await _repairActionService.CreateWindowsRestorePointAsync();
                        }
                        break;
                    default:
                        result = new RepairExecutionResult(action.Id, false, "Действие не поддерживается этой версией.");
                        break;
                }

                ExecutionLog.Add(new ExecutionLogViewModel(action.Title, result));
                if (result.Success)
                {
                    completed++;
                }
                else
                {
                    skipped++;
                }

                if (result.UndoAvailable)
                {
                    _undoBackupPath = result.BackupPath;
                    OnPropertyChanged(nameof(UndoAvailable));
                    OnPropertyChanged(nameof(UndoStatus));
                }
                action.IsSelected = false;
            }

            ExecutionSummary = $"Завершено действий: {completed}. Пропущено или заблокировано: {skipped}.";
            PlanStatus = ExecutionSummary;
            OnPropertyChanged(nameof(HasExecutionLog));
        }
        catch (Exception)
        {
            ErrorMessage = LocalizationService.Get("ErrorDetail");
            ExecutionSummary = "Выполнение остановлено после ошибки. Проверьте журнал действий.";
        }
        finally
        {
            IsExecutingPlan = false;
            RefreshPlanActions();
            RaiseCommandStates();
        }
    }

    private async Task ExecuteClearHistoryAsync()
    {
        if (MessageBox.Show(
                "Перед очисткой Repair Desk создаст локальную backup-копию истории. Продолжить?",
                "Очистить локальную историю",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        ErrorMessage = null;
        IsExecutingPlan = true;
        CurrentSection = AppSection.Execution;
        ExecutionLog.Clear();
        try
        {
            var result = await _repairActionService.ClearHistoryWithBackupAsync();
            AddExecutionResult("Очистить локальную историю", result);
            await ReloadHistoryAfterMutationAsync();
            if (result.UndoAvailable)
            {
                _undoBackupPath = result.BackupPath;
                OnPropertyChanged(nameof(UndoAvailable));
                OnPropertyChanged(nameof(UndoStatus));
            }
        }
        catch (Exception)
        {
            ErrorMessage = LocalizationService.Get("ErrorDetail");
        }
        finally
        {
            IsExecutingPlan = false;
            RefreshPlanActions();
            RaiseCommandStates();
        }
    }

    private async Task<RepairExecutionResult> ClearHistoryInternalAsync()
    {
        if (MessageBox.Show(
                "Перед очисткой Repair Desk создаст локальную backup-копию истории. Продолжить?",
                "Очистить локальную историю",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return new RepairExecutionResult("clear-history", false, "Действие отменено пользователем.");
        }

        var result = await _repairActionService.ClearHistoryWithBackupAsync();
        await ReloadHistoryAfterMutationAsync();
        return result;
    }

    private async Task<RepairExecutionResult> ExportCurrentReportInternalAsync()
    {
        if (CurrentSnapshot is null)
        {
            return new RepairExecutionResult("export-report", false, "Сначала завершите проверку устройства.");
        }

        var path = PickExportPath();
        if (path is null)
        {
            return new RepairExecutionResult("export-report", false, "Экспорт отменён пользователем.");
        }

        var run = new DiagnosticRun(
            Guid.NewGuid(),
            CurrentSnapshot.CapturedAt,
            DateTimeOffset.Now,
            $"Экспорт из профиля «{ActiveProfileName}»",
            OverallState,
            CurrentSnapshot);
        return await _repairActionService.ExportReportAsync(run, path);
    }

    private async Task ExportCurrentReportAsync()
    {
        var result = await ExportCurrentReportInternalAsync();
        AddExecutionResult("Экспорт отчёта", result);
        CurrentSection = AppSection.Execution;
    }

    private async Task ExportSelectedReportAsync()
    {
        if (SelectedHistoryItem is null)
        {
            return;
        }

        var path = PickExportPath();
        if (path is null)
        {
            return;
        }

        var result = await _repairActionService.ExportReportAsync(SelectedHistoryItem.Run, path);
        AddExecutionResult("Экспорт выбранного отчёта", result);
        CurrentSection = AppSection.Execution;
    }

    private async Task UndoLastActionAsync()
    {
        if (!UndoAvailable || _undoBackupPath is null)
        {
            return;
        }

        IsExecutingPlan = true;
        CurrentSection = AppSection.Execution;
        try
        {
            var result = await _repairActionService.RestoreHistoryAsync(_undoBackupPath);
            AddExecutionResult("Undo последнего локального действия", result);
            _undoBackupPath = null;
            OnPropertyChanged(nameof(UndoAvailable));
            OnPropertyChanged(nameof(UndoStatus));
            await ReloadHistoryAfterMutationAsync();
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось восстановить backup истории. Исходный файл сохранён без изменений.";
        }
        finally
        {
            IsExecutingPlan = false;
            RefreshPlanActions();
            RaiseCommandStates();
        }
    }

    private async Task CreateProfileAsync()
    {
        var name = NewProfileName.Trim();
        if (name.Length == 0)
        {
            return;
        }

        var profile = new DiagnosticProfile(
            $"profile-{Guid.NewGuid():N}",
            name,
            "Профиль с базовым набором безопасных показателей.",
            ["windows", "architecture", "uptime", "drive", "memory"]);
        Profiles.Add(profile);
        SelectedProfileId = profile.Id;
        NewProfileName = string.Empty;
        await _profileService.SaveAsync(Profiles);
    }

    private void SetTheme(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            return;
        }

        ThemeService.Apply(theme);
        _settings = _settings with { Theme = ThemeService.CurrentTheme };
        OnPropertyChanged(nameof(CurrentThemeLabel));
        _ = SaveSettingsAsync();
    }

    private void CompleteOnboarding()
    {
        _settings = _settings with { HasCompletedOnboarding = true };
        OnPropertyChanged(nameof(IsFirstRun));
        _ = SaveSettingsAsync();
    }

    private async Task SaveSettingsAsync()
    {
        _settings = _settings with { SelectedProfileId = SelectedProfileId };
        await _settingsService.SaveAsync(_settings);
    }

    private async Task ReloadHistoryAfterMutationAsync()
    {
        var runs = await _historyService.LoadAsync();
        History.Clear();
        foreach (var run in runs.OrderByDescending(item => item.StartedAt))
        {
            History.Add(new HistoryItemViewModel(run));
        }

        SelectedHistoryItem = History.FirstOrDefault();
        if (SelectedHistoryItem is null)
        {
            CurrentSnapshot = null;
            Checks.Clear();
        }
        else
        {
            ApplySnapshot(SelectedHistoryItem.Run.Snapshot);
        }

        OnPropertyChanged(nameof(HasHistory));
        RefreshPlanActions();
        RaiseCommandStates();
    }

    private void AddExecutionResult(string title, RepairExecutionResult result)
    {
        ExecutionLog.Add(new ExecutionLogViewModel(title, result));
        ExecutionSummary = result.Message;
        OnPropertyChanged(nameof(HasExecutionLog));
    }

    private string? PickExportPath()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "JSON report (*.json)|*.json",
            DefaultExt = ".json",
            AddExtension = true,
            FileName = $"repair-desk-report-{DateTime.Now:yyyyMMdd-HHmm}.json",
            Title = "Сохранить диагностический отчёт"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private IEnumerable<RepairActionViewModel> CreatePlanActions()
    {
        yield return new RepairActionViewModel(new RepairActionDefinition(
            "export-report",
            "Сохранить диагностический отчёт",
            "Запишет выбранный снимок в JSON-файл через стандартный диалог сохранения.",
            "Файл появится только в выбранной вами папке.",
            RepairActionKind.ExportReport,
            HealthState.Good,
            false,
            false,
            false));
        yield return new RepairActionViewModel(new RepairActionDefinition(
            "clear-history",
            "Очистить локальную историю",
            "Создаст backup истории и удалит локальный список отчётов из профиля пользователя.",
            "Undo восстановит последний backup из той же локальной папки.",
            RepairActionKind.ClearLocalHistory,
            HealthState.Attention,
            false,
            true,
            false));
        yield return new RepairActionViewModel(new RepairActionDefinition(
            "restore-point",
            "Создать точку восстановления Windows",
            "High-risk операция через Windows SystemRestore WMI. Требует запуска Repair Desk от имени администратора.",
            "Точка восстановления создаётся Windows и не имеет действия undo внутри Repair Desk.",
            RepairActionKind.WindowsRestorePoint,
            HealthState.Attention,
            CanCreateWindowsRestorePoint,
            false,
            true));
    }

    private void RefreshPlanActions()
    {
        foreach (var action in PlanActions)
        {
            action.IsAvailable = action.Kind switch
            {
                RepairActionKind.ExportReport => HasSnapshot,
                RepairActionKind.ClearLocalHistory => HasHistory,
                RepairActionKind.WindowsRestorePoint => CanCreateWindowsRestorePoint,
                _ => false
            };
        }

        OnPropertyChanged(nameof(UndoStatus));
        RaiseCommandStates();
    }

    private void RaiseCommandStates()
    {
        StartScanCommand.RaiseCanExecuteChanged();
        ClearHistoryCommand.RaiseCanExecuteChanged();
        ExecutePlanCommand.RaiseCanExecuteChanged();
        UndoLastActionCommand.RaiseCanExecuteChanged();
        ExportCurrentReportCommand.RaiseCanExecuteChanged();
        ExportSelectedReportCommand.RaiseCanExecuteChanged();
        if (CancelScanCommand is RelayCommand cancelScanCommand)
        {
            cancelScanCommand.RaiseCanExecuteChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
