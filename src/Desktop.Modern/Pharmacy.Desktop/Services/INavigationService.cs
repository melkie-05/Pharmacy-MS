using Pharmacy.Desktop.ViewModels;

namespace Pharmacy.Desktop.Services;

public interface INavigationService
{
    ViewModelBase? CurrentViewModel { get; }
    string CurrentTitle { get; }
    string CurrentBreadcrumb { get; }
    event Action? Navigated;
    Task NavigateToAsync(ViewModelBase viewModel, string title, string breadcrumb);
}
