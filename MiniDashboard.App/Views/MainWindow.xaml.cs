using System.Windows;
using MiniDashboard.Shared.ViewModels;

namespace MiniDashboard.App.Views;

/// <summary>
/// MainWindow code-behind.
/// Following MVVM pattern: only sets the DataContext via DI.
/// No business logic here — all logic lives in MainViewModel.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Load items when window is shown
        Loaded += async (_, _) => await viewModel.LoadItemsCommand.ExecuteAsync(null);
    }
}
