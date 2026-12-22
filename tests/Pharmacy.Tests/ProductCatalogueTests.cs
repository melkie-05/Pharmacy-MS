using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Infrastructure;

namespace Pharmacy.Tests;

public sealed class ProductCatalogueTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public ProductCatalogueTests()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"pms_prod_test_{Guid.NewGuid():N}.db");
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
    public async Task ProductService_CreatesProduct_EnforcesUniqueSkuAndBarcode_AndConvertsUnits()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var productService = scope.ServiceProvider.GetRequiredService<IProductService>();
        var categories = await productService.GetCategoriesAsync();
        var units = await productService.GetUnitsAsync();
        var baseUnit = units.First(u => u.Code == "TAB");
        var stripUnit = units.First(u => u.Code == "STR");

        var create = await productService.SaveProductAsync(new SaveProductRequest
        {
            Sku = "TEST-AMX-500",
            PrimaryBarcode = "9991001001001",
            Name = "Test Amoxicillin 500mg",
            GenericName = "Amoxicillin",
            Strength = "500mg",
            CategoryId = categories.First(c => c.Code == "ANTIBIOTICS").Id,
            BaseUnitId = baseUnit.Id,
            PurchaseUnitId = stripUnit.Id,
            SaleUnitId = baseUnit.Id,
            PurchaseToBaseFactor = 10m,
            SaleToBaseFactor = 1m,
            CostPrice = 8.50m,
            RetailPrice = 12.00m
        });

        Assert.True(create.Succeeded);
        Assert.NotNull(create.ProductId);

        // Duplicate SKU must fail
        var dupSku = await productService.SaveProductAsync(new SaveProductRequest
        {
            Sku = "test-amx-500",
            PrimaryBarcode = "9991001009999",
            Name = "Duplicate SKU",
            CategoryId = categories[0].Id,
            BaseUnitId = baseUnit.Id,
            PurchaseUnitId = baseUnit.Id,
            SaleUnitId = baseUnit.Id,
            PurchaseToBaseFactor = 1m,
            SaleToBaseFactor = 1m
        });
        Assert.False(dupSku.Succeeded);

        // Duplicate Barcode must fail
        var dupBarcode = await productService.SaveProductAsync(new SaveProductRequest
        {
            Sku = "TEST-AMX-501",
            PrimaryBarcode = "9991001001001",
            Name = "Duplicate Barcode",
            CategoryId = categories[0].Id,
            BaseUnitId = baseUnit.Id,
            PurchaseUnitId = baseUnit.Id,
            SaleUnitId = baseUnit.Id,
            PurchaseToBaseFactor = 1m,
            SaleToBaseFactor = 1m
        });
        Assert.False(dupBarcode.Succeeded);

        // Unit conversion check: 3 strips * 10 tablets/strip = 30 base units
        Assert.Equal(30m, productService.ConvertToBaseUnits(3m, 10m));
    }
}
