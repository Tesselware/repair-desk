using System.Management;
using System.Security.Principal;

namespace Tesselware.RepairDesk.Services;

public sealed record RestorePointResult(bool Success, string Message);

public sealed class WindowsRestorePointService
{
    public bool IsSupported => OperatingSystem.IsWindowsVersionAtLeast(10);

    public bool IsAdministrator
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    public async Task<RestorePointResult> CreateAsync(
        string description,
        CancellationToken cancellationToken = default)
    {
        if (!IsSupported)
        {
            return new RestorePointResult(false, "Точки восстановления доступны только в Windows.");
        }

        if (!IsAdministrator)
        {
            return new RestorePointResult(false, "Запустите Repair Desk от имени администратора, чтобы создать точку восстановления.");
        }

        try
        {
            return await Task.Run(() => CreateRestorePoint(description), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new RestorePointResult(false, $"Windows не создала точку восстановления: {exception.Message}");
        }
    }

    private static RestorePointResult CreateRestorePoint(string description)
    {
        var scope = new ManagementScope(@"\\.\root\default");
        var path = new ManagementPath("SystemRestore");
        using var restoreClass = new ManagementClass(scope, path, new ObjectGetOptions());
        using var parameters = restoreClass.GetMethodParameters("CreateRestorePoint");
        parameters["Description"] = description;
        parameters["RestorePointType"] = 12;
        parameters["EventType"] = 100;
        using var output = restoreClass.InvokeMethod("CreateRestorePoint", parameters, null);
        var returnValue = Convert.ToUInt32(output?["ReturnValue"] ?? 1);
        return returnValue == 0
            ? new RestorePointResult(true, "Точка восстановления Windows создана.")
            : new RestorePointResult(false, $"Windows вернула код ошибки {returnValue} при создании точки восстановления.");
    }
}

