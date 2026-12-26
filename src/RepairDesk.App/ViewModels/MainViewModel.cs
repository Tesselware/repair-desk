using System.IO;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Tesselware.RepairDesk.Commands;
using Tesselware.RepairDesk.Core;
using Tesselware.RepairDesk.Services;

namespace Tesselware.RepairDesk.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly SystemHealthService _healthService = new();
    private readonly HistoryService _historyService = new();
    private CancellationTokenSource? _scanCancellation;
    private AppSection _currentSection = AppSection.Overview;
    private SystemHealthSnapshot? _currentSnapshot;
    private bool _isScanning;
    private double _progressValue;
    private string _scanStatus = LocalizationService.Get("PreparingScan");
    private string? _errorMessage;
    private bool _hasLoadedHistory;

    public MainViewModel()
    {
        NavigateCommand = new RelayCommand(parameter => Navigate(parameter?.ToString()));
        StartScanCommand = new AsyncRelayCommand(StartScanAsync, () => !IsScanning);
        CancelScanCommand = new RelayCommand(_ => CancelScan(), _ => IsScanning);
        ClearHistoryCommand = new RelayCommand(_ => ClearHistory(), _ => History.Count > 0);
        SetThemeCommand = new RelayCommand(parameter => SetTheme(parameter?.ToString()));
        _ = LoadHistoryAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<HealthCheckViewModel> Checks { get; } = new();
    public ObservableCollection<HistoryItemViewModel> History { get; } = new();

    public ICommand NavigateCommand { get; }
    public AsyncRelayCommand StartScanCommand { get; }
    public ICommand CancelScanCommand { get; }
    public ICommand ClearHistoryCommand { get; }
    public ICommand SetThemeCommand { get; }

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
        AppSection.History => LocalizationService.Get("HistoryTitle"),
        AppSection.Settings => LocalizationService.Get("SettingsTitle"),
        _ => LocalizationService.Get("OverviewTitle")
    };

    public string CurrentSectionSubtitle => CurrentSection switch
    {
        AppSection.Scan => LocalizationService.Get("ScanSubtitle"),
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
        }
    }

    public bool HasSnapshot => CurrentSnapshot is not null;
    public bool HasHistory => History.Count > 0;

    public string OverviewTitle => CurrentSnapshot is null
        ? LocalizationService.Get("NoScanYet")
        : OverallStateLabel;

    public string OverviewDetail => CurrentSnapshot is null
        ? LocalizationService.Get("NoScanYetDetail")
        : $"{CurrentSnapshot.Checks.Count} показателей проверено. {LocalizationService.Get("NoChanges")}.";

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
            StartScanCommand.RaiseCanExecuteChanged();
            if (CancelScanCommand is RelayCommand cancelCommand)
            {
                cancelCommand.RaiseCanExecuteChanged();
            }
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

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasLoadedHistory => _hasLoadedHistory;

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
            foreach (var run in runs.OrderByDescending(item => item.StartedAt))
            {
                History.Add(new HistoryItemViewModel(run));
            }

            if (runs.Count > 0)
            {
                ApplySnapshot(runs[0].Snapshot);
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
            ((RelayCommand)ClearHistoryCommand).RaiseCanExecuteChanged();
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
            var snapshot = await _healthService.CollectSnapshotAsync(progress, _scanCancellation.Token);
            ApplySnapshot(snapshot);
            var run = new DiagnosticRun(
                Guid.NewGuid(),
                snapshot.CapturedAt,
                DateTimeOffset.Now,
                $"Проверено {snapshot.Checks.Count} показателей",
                HealthPolicy.GetOverallState(snapshot.Checks),
                snapshot);
            History.Insert(0, new HistoryItemViewModel(run));
            while (History.Count > 20)
            {
                History.RemoveAt(History.Count - 1);
            }

            try
            {
                await _historyService.SaveAsync(History.Select(item => item.Run));
            }
            catch (IOException)
            {
                ErrorMessage = LocalizationService.Get("ErrorDetail");
            }

            OnPropertyChanged(nameof(HasHistory));
            ((RelayCommand)ClearHistoryCommand).RaiseCanExecuteChanged();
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

    private void ClearHistory()
    {
        History.Clear();
        CurrentSnapshot = null;
        Checks.Clear();
        _historyService.Clear();
        OnPropertyChanged(nameof(HasHistory));
        ((RelayCommand)ClearHistoryCommand).RaiseCanExecuteChanged();
    }

    private void SetTheme(string? theme)
    {
        if (!string.IsNullOrWhiteSpace(theme))
        {
            ThemeService.Apply(theme);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

