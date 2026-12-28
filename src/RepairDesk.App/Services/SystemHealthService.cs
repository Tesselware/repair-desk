using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Tesselware.RepairDesk.Core;

namespace Tesselware.RepairDesk.Services;

public sealed class SystemHealthService
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetPhysicallyInstalledSystemMemory(out ulong totalMemoryInKilobytes);

    public async Task<SystemHealthSnapshot> CollectSnapshotAsync(
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default,
        DiagnosticProfile? profile = null)
    {
        progress?.Report(0.08);
        await Task.Delay(180, cancellationToken);

        var windowsVersion = ReadWindowsProductName();
        progress?.Report(0.28);
        await Task.Delay(180, cancellationToken);

        var architecture = RuntimeInformation.OSArchitecture.ToString();
        var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
        progress?.Report(0.5);
        await Task.Delay(180, cancellationToken);

        var memory = GC.GetGCMemoryInfo();
        var totalMemory = ReadPhysicalMemoryBytes() ?? memory.TotalAvailableMemoryBytes;
        var availableMemory = Math.Max(0, memory.TotalAvailableMemoryBytes - memory.HeapSizeBytes);
        availableMemory = Math.Min(availableMemory, totalMemory);

        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
        var systemDrive = new DriveInfo(systemRoot);
        var freeBytes = systemDrive.IsReady ? systemDrive.AvailableFreeSpace : 0;
        var totalBytes = systemDrive.IsReady ? systemDrive.TotalSize : 0;
        progress?.Report(0.74);
        await Task.Delay(180, cancellationToken);

        var checks = new List<HealthCheckItem>
        {
            new("windows", "Windows", "Версия операционной системы", HealthState.Good, windowsVersion),
            new("architecture", "Архитектура", "Системная архитектура операционной системы", HealthState.Info, architecture),
            new("uptime", "Время работы", "Время с момента последнего запуска Windows", HealthState.Info, FormatDuration(uptime)),
            new("drive", "Системный диск", FormatStorage(freeBytes, totalBytes), HealthPolicy.GetDriveState(GetRatio(freeBytes, totalBytes)), FormatPercent(freeBytes, totalBytes)),
            new("memory", "Память", FormatMemory(availableMemory, totalMemory), HealthPolicy.GetMemoryState(GetRatio(availableMemory, totalMemory)), FormatPercent(availableMemory, totalMemory))
        };

        var enabledKeys = profile?.EnabledCheckKeys?.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (enabledKeys is { Count: > 0 })
        {
            checks = checks.Where(check => enabledKeys.Contains(check.Key)).ToList();
        }

        progress?.Report(1.0);
        return new SystemHealthSnapshot(
            DateTimeOffset.Now,
            windowsVersion,
            architecture,
            uptime,
            totalMemory,
            availableMemory,
            freeBytes,
            totalBytes,
            checks);
    }

    private static long? ReadPhysicalMemoryBytes()
    {
        try
        {
            return GetPhysicallyInstalledSystemMemory(out var kilobytes)
                ? checked((long)kilobytes * 1024)
                : null;
        }
        catch (OverflowException)
        {
            return null;
        }
        catch (DllNotFoundException)
        {
            return null;
        }
    }

    private static string ReadWindowsProductName()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            var productName = key?.GetValue("ProductName") as string;
            var displayVersion = key?.GetValue("DisplayVersion") as string;
            if (!string.IsNullOrWhiteSpace(productName))
            {
                return string.IsNullOrWhiteSpace(displayVersion)
                    ? productName
                    : $"{productName}, {displayVersion}";
            }
        }
        catch (SecurityException)
        {
            // Registry access is read-only and optional.
        }

        return $"Windows {Environment.OSVersion.Version}";
    }

    private static double GetRatio(long value, long total) => total <= 0 ? 0 : (double)value / total;

    private static string FormatPercent(long value, long total) =>
        total <= 0 ? "—" : $"{GetRatio(value, total):P0}";

    private static string FormatStorage(long free, long total) =>
        total <= 0 ? "Системный диск недоступен" : $"Свободно {FormatBytes(free)} из {FormatBytes(total)}";

    private static string FormatMemory(long available, long total) =>
        total <= 0 ? "Данные памяти недоступны" : $"Доступно {FormatBytes(available)} из {FormatBytes(total)}";

    private static string FormatBytes(long bytes)
    {
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        var value = (double)Math.Max(bytes, 0);
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value.ToString(unit == 0 ? "0" : "0.0", CultureInfo.CurrentCulture)} {units[unit]}";
    }

    private static string FormatDuration(TimeSpan uptime)
    {
        if (uptime.TotalDays >= 1)
        {
            return $"{(int)uptime.TotalDays} дн. {uptime.Hours} ч.";
        }

        return uptime.TotalHours >= 1
            ? $"{uptime.Hours} ч. {uptime.Minutes} мин."
            : $"{uptime.Minutes} мин.";
    }
}
