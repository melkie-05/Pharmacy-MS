using CommunityToolkit.Mvvm.ComponentModel;

namespace Pharmacy.Desktop.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public virtual Task InitializeAsync() => Task.CompletedTask;
}
