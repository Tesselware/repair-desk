using System.IO;
using Tesselware.RepairDesk.Core;
using Tesselware.RepairDesk.Services;
using Xunit;

namespace Tesselware.RepairDesk.Core.Tests;

public sealed class PersistenceAndRepairFlowTests
{
    [Fact]
    public async Task History_backup_and_restore_round_trip()
    {
        var root = CreateTempDirectory();
        try
        {
            var service = new HistoryService(root);
            var run = CreateRun();
            await service.SaveAsync([run]);

            var backup = await service.CreateBackupAsync();
            Assert.NotNull(backup);
            Assert.True(File.Exists(backup!.Path));

            service.Clear();
            Assert.Empty(await service.LoadAsync());

            await service.RestoreBackupAsync(backup.Path);
            var restored = await service.LoadAsync();
            Assert.Single(restored);
            Assert.Equal(run.Id, restored[0].Id);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Settings_and_profiles_persist_to_local_json()
    {
        var root = CreateTempDirectory();
        try
        {
            var settingsService = new SettingsService(root);
            await settingsService.SaveAsync(new AppSettings("dark", "custom", 7));
            var settings = await settingsService.LoadAsync();
            Assert.Equal("dark", settings.Theme);
            Assert.Equal("custom", settings.SelectedProfileId);
            Assert.Equal(7, settings.HistoryRetention);

            var profileService = new ProfileService(root);
            var profile = new DiagnosticProfile("custom", "Custom", "Fixture", ["windows"]);
            await profileService.SaveAsync([ProfileService.DefaultProfile, profile]);
            var profiles = await profileService.LoadAsync();
            Assert.Contains(profiles, item => item.Id == "custom");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Export_report_creates_json_fixture()
    {
        var root = CreateTempDirectory();
        try
        {
            var historyService = new HistoryService(root);
            var repairService = new RepairActionService(historyService);
            var output = Path.Combine(root, "report.json");
            var result = await repairService.ExportReportAsync(CreateRun(), output);

            Assert.True(result.Success);
            Assert.True(File.Exists(output));
            Assert.Contains("Tesselware Repair Desk", await File.ReadAllTextAsync(output));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Windows_health_service_returns_real_read_only_indicators()
    {
        var service = new SystemHealthService();
        var snapshot = await service.CollectSnapshotAsync();

        Assert.NotEmpty(snapshot.WindowsVersion);
        Assert.NotEmpty(snapshot.Architecture);
        Assert.NotEmpty(snapshot.Checks);
        Assert.Contains(snapshot.Checks, item => item.Key == "drive");
    }

    [Fact]
    public async Task Corrupt_history_is_quarantined_for_recovery()
    {
        var root = CreateTempDirectory();
        try
        {
            var service = new HistoryService(root);
            Directory.CreateDirectory(root);
            await File.WriteAllTextAsync(service.HistoryPath, "{ this is not valid json");

            var runs = await service.LoadAsync();

            Assert.Empty(runs);
            Assert.Contains(Directory.GetFiles(root), path => path.Contains(".corrupt-", StringComparison.Ordinal));
            Assert.False(File.Exists(service.HistoryPath));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static DiagnosticRun CreateRun() => new(
        Guid.NewGuid(),
        DateTimeOffset.UtcNow.AddMinutes(-1),
        DateTimeOffset.UtcNow,
        "Fixture run",
        HealthState.Good,
        new SystemHealthSnapshot(
            DateTimeOffset.UtcNow,
            "Windows fixture",
            "X64",
            TimeSpan.FromHours(2),
            16_000,
            8_000,
            50_000,
            100_000,
            [new HealthCheckItem("windows", "Windows", "Fixture", HealthState.Good, "Windows fixture")]));

    private static string CreateTempDirectory() =>
        Directory.CreateTempSubdirectory("repair-desk-tests-").FullName;
}
