using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.Services;

public sealed class RepairActionService
{
    private readonly HistoryService _historyService;
    private readonly WindowsRestorePointService _restorePointService;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public RepairActionService(HistoryService historyService)
    {
        _historyService = historyService;
        _restorePointService = new WindowsRestorePointService();
    }

    public bool CanCreateWindowsRestorePoint =>
        _restorePointService.IsSupported && _restorePointService.IsAdministrator;

    public async Task<RepairExecutionResult> ExportReportAsync(
        DiagnosticRun run,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            return new RepairExecutionResult("export-report", false, "Путь для отчёта не выбран.");
        }

        var fullPath = Path.GetFullPath(destinationPath);
        var directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            return new RepairExecutionResult("export-report", false, "Не удалось определить папку отчёта.");
        }

        Directory.CreateDirectory(directory);
        var payload = new
        {
            ExportedAt = DateTimeOffset.Now,
            Product = "Tesselware Repair Desk",
            Version = "0.3.0",
            Run = run
        };
        await using var stream = File.Create(fullPath);
        await JsonSerializer.SerializeAsync(stream, payload, _jsonOptions, cancellationToken);
        return new RepairExecutionResult("export-report", true, $"Отчёт сохранён в {fullPath}.");
    }

    public async Task<RepairExecutionResult> ClearHistoryWithBackupAsync(CancellationToken cancellationToken = default)
    {
        var backup = await _historyService.CreateBackupAsync(cancellationToken);
        _historyService.Clear();
        return backup is null
            ? new RepairExecutionResult("clear-history", true, "Локальная история уже была пуста.")
            : new RepairExecutionResult("clear-history", true, "История очищена. Backup создан локально.", backup.Path, true);
    }

    public async Task<RepairExecutionResult> RestoreHistoryAsync(
        string backupPath,
        CancellationToken cancellationToken = default)
    {
        await _historyService.RestoreBackupAsync(backupPath, cancellationToken);
        return new RepairExecutionResult("restore-history", true, "Локальная история восстановлена.");
    }

    public async Task<RepairExecutionResult> CreateWindowsRestorePointAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _restorePointService.CreateAsync(
            "Tesselware Repair Desk 0.3.0",
            cancellationToken);
        return new RepairExecutionResult("windows-restore-point", result.Success, result.Message);
    }
}

