using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure;

namespace Pharmacy.Tests;

public sealed class OrganizationAndCalendarTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public OrganizationAndCalendarTests()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"pms_org_test_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddPharmacyInfrastructure(_tempDbPath);
        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch { }
        }
    }

    [Fact]
    public void EthiopianCalendarService_ConvertsEthiopianNewYearCorrectly()
    {
        var calendar = _provider.GetRequiredService<IEthiopianCalendarService>();

        // September 11, 2026 (GC) = Meskerem 1, 2019 (EC)
        var (year, month, day) = calendar.ToEthiopianDate(new DateTime(2026, 9, 11));
        Assert.Equal(2019, year);
        Assert.Equal(1, month);
        Assert.Equal(1, day);

        var formatted = calendar.ToEthiopianDateString(new DateTime(2026, 9, 11));
        Assert.Equal("Meskerem 01, 2019 E.C.", formatted);
    }

    [Fact]
    public async Task DatabaseInitializer_SeedsOrganizationBranchWarehouseAndTaxCodes()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var orgService = scope.ServiceProvider.GetRequiredService<IOrganizationService>();
        var org = await orgService.GetOrganizationAsync();
        var branches = await orgService.GetBranchesAsync();
        var warehouses = await orgService.GetWarehousesAsync();
        var registers = await orgService.GetCashRegistersAsync();
        var taxCodes = await orgService.GetTaxCodesAsync();

        Assert.Equal("Merkez Pharmacy", org.TradeName);
        Assert.Single(branches);
        Assert.Single(warehouses);
        Assert.Single(registers);
        Assert.Equal(3, taxCodes.Count);
        Assert.Contains(taxCodes, t => t.Code == "VAT15" && t.Rate == 0.15m);
    }

    [Fact]
    public async Task OrganizationService_SavesBranchAndTaxCode_WithValidation()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var orgService = scope.ServiceProvider.GetRequiredService<IOrganizationService>();

        var branchResult = await orgService.SaveBranchAsync(new Branch
        {
            Code = "BOLE",
            Name = "Bole Branch"
        });
        Assert.True(branchResult.Succeeded);

        var invalidTax = await orgService.SaveTaxCodeAsync(new TaxCode
        {
            Code = "BAD",
            Name = "Invalid",
            Rate = 1.5m
        });
        Assert.False(invalidTax.Succeeded);
    }
}
