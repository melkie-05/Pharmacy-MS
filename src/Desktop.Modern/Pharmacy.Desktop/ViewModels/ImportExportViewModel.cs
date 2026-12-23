using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Pharmacy.Desktop.Services;

namespace Pharmacy.Desktop.ViewModels;

public sealed record ImportMappingRow(string SourceColumn, string TargetField, string Required);
public sealed record ImportValidationRow(int RowNumber, string Field, string Value, string Error);

public sealed partial class ImportExportViewModel : ViewModelBase
{
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _selectedEntity = "Products";
    [ObservableProperty] private string _fileName = "products_dec2026.csv";
    [ObservableProperty] private string _validationSummary = "Ready for dry run validation.";

    public ObservableCollection<string> Entities { get; } = new() { "Products", "Opening stock", "Suppliers", "Customers", "Pricing" };
    public ObservableCollection<ImportMappingRow> ColumnMappings { get; } = new()
    {
        new ImportMappingRow("Item Code", "SKU", "✓ Yes"),
        new ImportMappingRow("Generic", "Generic name", "✓ Yes"),
        new ImportMappingRow("Price", "Retail price (ETB)", "✓ Yes")
    };
    public ObservableCollection<ImportValidationRow> ValidationErrors { get; } = new();

    public ImportExportViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void SelectEntity(string entity) => SelectedEntity = entity;

    [RelayCommand]
    private void DownloadTemplate()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"{SelectedEntity.ToLowerInvariant().Replace(' ', '_')}_template.csv"
        };
        if (dlg.ShowDialog() != true) return;
        File.WriteAllText(dlg.FileName, "SKU,Name,GenericName,Unit,CostPrice,RetailPrice\n");
        _dialogService.ShowInfo("Template Saved", $"Import template saved to:\n{dlg.FileName}");
    }

    [RelayCommand]
    private void RunDryRun()
    {
        var dlg = new OpenFileDialog { Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*" };
        if (dlg.ShowDialog() != true) return;

        FileName = Path.GetFileName(dlg.FileName);
        var lines = File.ReadAllLines(dlg.FileName);
        ValidationErrors.Clear();

        var valid = 0;
        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var cols = lines[i].Split(',');
            if (cols.Length < 2 || string.IsNullOrWhiteSpace(cols[0]))
            {
                ValidationErrors.Add(new ImportValidationRow(i + 1, "SKU", string.Empty, "Required"));
            }
            else
            {
                valid++;
            }
        }

        ValidationSummary = $"{valid} valid rows  •  {ValidationErrors.Count} errors (Dry Run)";
    }

    [RelayCommand]
    private void CommitImport()
    {
        _dialogService.ShowInfo("Import Ready", $"Dry-run summary: {ValidationSummary}\nSelect a CSV file via 'Browse & Dry Run' to validate rows before committing.");
    }
}
