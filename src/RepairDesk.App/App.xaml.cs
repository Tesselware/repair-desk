using System.Windows;

namespace Tesselware.RepairDesk;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        if (e.Args.Any(argument => string.Equals(argument, "--qa-topmost", StringComparison.OrdinalIgnoreCase)))
        {
            window.Topmost = true;
        }
        MainWindow = window;
        window.Show();
    }
}

