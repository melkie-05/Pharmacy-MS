using Pharmacy.Desktop.ViewModels;

namespace Pharmacy.Desktop.Services;

public sealed class NavigationService : INavigationService
{
    public ViewModelBase? CurrentViewModel { get; private set; }
    public string CurrentTitle { get; private set; } = "Overview";
    public string CurrentBreadcrumb { get; private set; } = "Pharmacy / Overview";

    public event Action? Navigated;

    public async Task NavigateToAsync(ViewModelBase viewModel, string title, string breadcrumb)
    {
        CurrentViewModel = viewModel;
        CurrentTitle = title;
        CurrentBreadcrumb = breadcrumb;
        await viewModel.InitializeAsync();
        Navigated?.Invoke();
    }
}
