using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pharmacy.Application.Abstractions;
using Pharmacy.Desktop.Services;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.ViewModels;

public sealed partial class CustomersViewModel : ViewModelBase
{
    private readonly ICustomerService _customerService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private Customer? _selectedCustomer;
    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _customerType = "Retail";
    [ObservableProperty] private string _address = string.Empty;
    [ObservableProperty] private bool _consentGiven = true;

    public ObservableCollection<Customer> Customers { get; } = new();
    public ObservableCollection<string> CustomerTypes { get; } = new() { "Retail", "Patient", "Corporate", "Insurance" };

    public CustomersViewModel(ICustomerService customerService, IDialogService dialogService)
    {
        _customerService = customerService;
        _dialogService = dialogService;
    }

    public override async Task InitializeAsync() => await LoadCustomersAsync();

    [RelayCommand]
    private async Task LoadCustomersAsync()
    {
        var items = await _customerService.GetCustomersAsync(SearchQuery);
        Customers.Clear();
        foreach (var c in items) Customers.Add(c);
        SelectedCustomer ??= Customers.FirstOrDefault();
    }

    [RelayCommand]
    private async Task SaveCustomerAsync()
    {
        var (ok, err) = await _customerService.SaveCustomerAsync(new Customer
        {
            FullName = FullName,
            Phone = Phone,
            Email = Email,
            CustomerType = CustomerType,
            Address = Address,
            ConsentGiven = ConsentGiven
        });

        if (!ok) { _dialogService.ShowError("Customer Error", err); return; }

        FullName = string.Empty;
        Phone = string.Empty;
        Email = string.Empty;
        Address = string.Empty;
        await LoadCustomersAsync();
    }
}
