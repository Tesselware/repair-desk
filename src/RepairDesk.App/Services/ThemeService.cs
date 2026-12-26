using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tesselware.RepairDesk.Services;

public static class ThemeService
{
    public static string CurrentTheme { get; private set; } = "light";

    public static void Apply(string theme)
    {
        var requested = theme.ToLowerInvariant() switch
        {
            "dark" => "dark",
            _ => "light"
        };

        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var themeDictionary = dictionaries.FirstOrDefault(dictionary =>
            dictionary.Source?.OriginalString.Contains("Theme.", StringComparison.OrdinalIgnoreCase) == true);
        if (themeDictionary is null)
        {
            return;
        }

        var replacement = new ResourceDictionary
        {
            Source = new Uri($"Resources/Theme.{char.ToUpperInvariant(requested[0])}{requested[1..]}.xaml", UriKind.Relative)
        };
        var index = dictionaries.IndexOf(themeDictionary);
        dictionaries[index] = replacement;
        CurrentTheme = requested;
    }
}
