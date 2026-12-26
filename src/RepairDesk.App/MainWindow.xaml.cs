using System.Windows;
using Tesselware.RepairDesk.ViewModels;

namespace Tesselware.RepairDesk;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
