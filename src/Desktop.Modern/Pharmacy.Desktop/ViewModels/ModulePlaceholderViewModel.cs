namespace Pharmacy.Desktop.ViewModels;

public sealed class ModulePlaceholderViewModel : ViewModelBase
{
    public ModulePlaceholderViewModel(string moduleTitle, string description, string scheduledPhase)
    {
        ModuleTitle = moduleTitle;
        Description = description;
        ScheduledPhase = scheduledPhase;
    }

    public string ModuleTitle { get; }
    public string Description { get; }
    public string ScheduledPhase { get; }
}
