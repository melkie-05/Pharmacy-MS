using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class NavigationItem : ObservableObject
{
    public NavigationItem(string key, string title, string iconGlyph, string phaseNote, string requiredPermission)
    {
        Key = key;
        Title = title;
        IconGlyph = iconGlyph;
        PhaseNote = phaseNote;
        RequiredPermission = requiredPermission;
    }

    public string Key { get; }
    public string Title { get; }
    public string IconGlyph { get; }
    public string PhaseNote { get; }
    public string RequiredPermission { get; }

    [ObservableProperty]
    private bool _isSelected;
}

public sealed partial class NavigationGroup : ObservableObject
{
    public NavigationGroup(string title, bool isExpanded = true)
    {
        Title = title;
        _isExpanded = isExpanded;
    }

    public string Title { get; }
    public ObservableCollection<NavigationItem> Items { get; } = new();

    [ObservableProperty]
    private bool _isExpanded;

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;
}
