using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.Services;

public sealed class HistoryService
{
    private readonly string _historyPath;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public HistoryService()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "RepairDesk");
        _historyPath = Path.Combine(root, "history.json");
    }

    public async Task<IReadOnlyList<DiagnosticRun>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_historyPath))
        {
            return Array.Empty<DiagnosticRun>();
        }

        try
        {
            await using var stream = File.OpenRead(_historyPath);
            var runs = await JsonSerializer.DeserializeAsync<List<DiagnosticRun>>(stream, _jsonOptions, cancellationToken);
            return runs is null ? Array.Empty<DiagnosticRun>() : runs;
        }
        catch (IOException)
        {
            return Array.Empty<DiagnosticRun>();
        }
        catch (JsonException)
        {
            return Array.Empty<DiagnosticRun>();
        }
    }

    public async Task SaveAsync(IEnumerable<DiagnosticRun> runs, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_historyPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = _historyPath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, runs.ToList(), _jsonOptions, cancellationToken);
        }

        File.Move(temporaryPath, _historyPath, true);
    }

    public void Clear()
    {
        if (File.Exists(_historyPath))
        {
            File.Delete(_historyPath);
        }
    }
}


