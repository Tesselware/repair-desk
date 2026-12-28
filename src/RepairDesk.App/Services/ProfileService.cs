using System.IO;
using System.Text.Json;
using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.Services;

public sealed class ProfileService
{
    private readonly string _profilesPath;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public ProfileService(string? dataDirectory = null)
    {
        var directory = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "RepairDesk");
        _profilesPath = Path.Combine(directory, "profiles.json");
    }

    public static DiagnosticProfile DefaultProfile => new(
        "default",
        "Полная проверка",
        "Все безопасные показатели Windows, памяти и системного диска.",
        ["windows", "architecture", "uptime", "drive", "memory"],
        true);

    public async Task<IReadOnlyList<DiagnosticProfile>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_profilesPath))
        {
            return [DefaultProfile];
        }

        try
        {
            await using var stream = File.OpenRead(_profilesPath);
            var profiles = await JsonSerializer.DeserializeAsync<List<DiagnosticProfile>>(stream, _jsonOptions, cancellationToken)
                ?? [];
            return profiles.Any(profile => profile.Id == DefaultProfile.Id)
                ? profiles
                : [DefaultProfile, .. profiles];
        }
        catch (IOException)
        {
            return [DefaultProfile];
        }
        catch (JsonException)
        {
            return [DefaultProfile];
        }
    }

    public async Task SaveAsync(IEnumerable<DiagnosticProfile> profiles, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_profilesPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = _profilesPath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, profiles.ToList(), _jsonOptions, cancellationToken);
        }

        File.Move(temporaryPath, _profilesPath, true);
    }
}
