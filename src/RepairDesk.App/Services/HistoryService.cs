using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.Services;

public sealed class HistoryService
{
    private const int CurrentSchemaVersion = 2;
    private readonly string _historyDirectory;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public HistoryService(string? dataDirectory = null)
    {
        _historyDirectory = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "RepairDesk");
        HistoryPath = Path.Combine(_historyDirectory, "history.json");
    }

    public string HistoryPath { get; }

    public async Task<IReadOnlyList<DiagnosticRun>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(HistoryPath))
        {
            return Array.Empty<DiagnosticRun>();
        }

        try
        {
            var json = await File.ReadAllTextAsync(HistoryPath, cancellationToken);
            var document = JsonSerializer.Deserialize<HistoryDocument>(json, _jsonOptions);
            if (document?.Runs is not null)
            {
                return document.Runs;
            }

            // Version 0.1.0 stored a bare array. Read it once and let the next save migrate it.
            var legacyRuns = JsonSerializer.Deserialize<List<DiagnosticRun>>(json, _jsonOptions);
            return legacyRuns is null ? Array.Empty<DiagnosticRun>() : legacyRuns;
        }
        catch (IOException)
        {
            return Array.Empty<DiagnosticRun>();
        }
        catch (JsonException)
        {
            TryQuarantineCorruptHistory();
            return Array.Empty<DiagnosticRun>();
        }
    }

    public async Task SaveAsync(IEnumerable<DiagnosticRun> runs, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_historyDirectory);
        var temporaryPath = HistoryPath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            var document = new HistoryDocument(CurrentSchemaVersion, runs.ToList());
            await JsonSerializer.SerializeAsync(stream, document, _jsonOptions, cancellationToken);
        }

        File.Move(temporaryPath, HistoryPath, true);
    }

    public async Task<HistoryBackup?> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(HistoryPath))
        {
            return null;
        }

        Directory.CreateDirectory(_historyDirectory);
        var backupPath = Path.Combine(
            _historyDirectory,
            $"history.backup-{DateTimeOffset.Now:yyyyMMdd-HHmmssfff}.json");
        await using var source = File.OpenRead(HistoryPath);
        await using var destination = File.Create(backupPath);
        await source.CopyToAsync(destination, cancellationToken);
        return new HistoryBackup(backupPath, DateTimeOffset.Now, new FileInfo(backupPath).Length);
    }

    public async Task RestoreBackupAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        var fullBackupPath = Path.GetFullPath(backupPath);
        var fullDirectory = Path.GetFullPath(_historyDirectory) + Path.DirectorySeparatorChar;
        if (!fullBackupPath.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Backup path is outside the local Repair Desk data directory.");
        }

        if (!File.Exists(fullBackupPath))
        {
            throw new FileNotFoundException("The selected backup no longer exists.", fullBackupPath);
        }

        Directory.CreateDirectory(_historyDirectory);
        var temporaryPath = HistoryPath + ".restore.tmp";
        await using (var source = File.OpenRead(fullBackupPath))
        await using (var destination = File.Create(temporaryPath))
        {
            await source.CopyToAsync(destination, cancellationToken);
        }

        File.Move(temporaryPath, HistoryPath, true);
    }

    public void Clear()
    {
        if (File.Exists(HistoryPath))
        {
            File.Delete(HistoryPath);
        }
    }

    private void TryQuarantineCorruptHistory()
    {
        try
        {
            if (!File.Exists(HistoryPath))
            {
                return;
            }

            var quarantinePath = HistoryPath + $".corrupt-{DateTimeOffset.Now:yyyyMMdd-HHmmssfff}";
            File.Move(HistoryPath, quarantinePath, true);
        }
        catch (IOException)
        {
            // Recovery is best effort. The next scan can still create a fresh document.
        }
    }

    private sealed record HistoryDocument(int SchemaVersion, List<DiagnosticRun> Runs);
}
