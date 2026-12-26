using System.Windows;

namespace Tesselware.RepairDesk.Services;

public static class LocalizationService
{
    public static string Get(string key) =>
        Application.Current.TryFindResource(key) as string ?? key;
}
