using System.Windows;
using Pharmacy.Desktop.ViewModels;

namespace Pharmacy.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Auto-collapse sidebar on compact widths (< 1160px) for maximum workspace
        if (e.NewSize.Width < 1160 && _viewModel.IsSidebarExpanded)
        {
            _viewModel.SetSidebarExpanded(false);
        }
        else if (e.NewSize.Width >= 1260 && !_viewModel.IsSidebarExpanded)
        {
            _viewModel.SetSidebarExpanded(true);
        }
    }
}
