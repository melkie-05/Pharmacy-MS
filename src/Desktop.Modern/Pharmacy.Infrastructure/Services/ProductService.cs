using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class ProductService : IProductService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IAuditService _auditService;

    public ProductService(PharmacyDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<ProductSummaryDto>> GetProductsAsync(
        string? search = null,
        Guid? categoryId = null,
        string? statusFilter = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.DosageForm)
            .Include(p => p.BaseUnit)
            .Include(p => p.TaxCode)
            .AsQueryable();

        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Sku.ToLower().Contains(term) ||
                p.PrimaryBarcode.ToLower().Contains(term) ||
                p.Name.ToLower().Contains(term) ||
                p.GenericName.ToLower().Contains(term) ||
                p.ActiveIngredient.ToLower().Contains(term) ||
                p.Barcodes.Any(b => b.Barcode.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductSummaryDto
            {
                Id = p.Id,
                Sku = p.Sku,
                PrimaryBarcode = p.PrimaryBarcode,
                Name = p.Name,
                GenericName = p.GenericName,
                Strength = p.Strength,
                DosageFormName = p.DosageForm != null ? p.DosageForm.Name : string.Empty,
                CategoryName = p.Category.Name,
                BaseUnitSymbol = p.BaseUnit.Symbol,
                CostPrice = p.CostPrice,
                RetailPrice = p.RetailPrice,
                TaxCode = p.TaxCode != null ? p.TaxCode.Code : string.Empty,
                PrescriptionClass = p.PrescriptionClass,
                IsControlled = p.IsControlled,
                Status = p.Status
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Barcodes)
            .Include(p => p.UnitConversions)
            .Include(p => p.Attachments)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? ProductId)> SaveProductAsync(
        SaveProductRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Sku) || string.IsNullOrWhiteSpace(request.Name))
        {
            return (false, "SKU and Product Name are required.", null);
        }

        if (request.CategoryId == Guid.Empty)
        {
            return (false, "Product Category is required.", null);
        }

        if (request.BaseUnitId == Guid.Empty || request.PurchaseUnitId == Guid.Empty || request.SaleUnitId == Guid.Empty)
        {
            return (false, "Base, Purchase, and Sale units are required.", null);
        }

        if (request.PurchaseToBaseFactor <= 0 || request.SaleToBaseFactor <= 0)
        {
            return (false, "Unit conversion factors must be greater than zero.", null);
        }

        if (request.CostPrice < 0 || request.RetailPrice < 0)
        {
            return (false, "Prices cannot be negative.", null);
        }

        if (request.MaxStockLevel > 0 && request.MaxStockLevel < request.ReorderLevel)
        {
            return (false, "Maximum stock level must be greater than or equal to reorder level.", null);
        }

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        var normalizedBarcode = request.PrimaryBarcode.Trim();

        var duplicateSku = await _dbContext.Products
            .AnyAsync(p => p.Id != request.Id && p.Sku.ToUpper() == normalizedSku, cancellationToken);
        if (duplicateSku)
        {
            return (false, $"SKU '{normalizedSku}' already exists.", null);
        }

        if (!string.IsNullOrWhiteSpace(normalizedBarcode))
        {
            var duplicateBarcode = await _dbContext.Products
                .AnyAsync(p => p.Id != request.Id && p.PrimaryBarcode == normalizedBarcode, cancellationToken);
            if (duplicateBarcode)
            {
                return (false, $"Barcode '{normalizedBarcode}' is already assigned to another product.", null);
            }
        }

        if (!request.Id.HasValue)
        {
            var product = new Product();
            ApplyRequest(product, request, normalizedSku, normalizedBarcode);

            if (!string.IsNullOrWhiteSpace(normalizedBarcode))
            {
                product.Barcodes.Add(new ProductBarcode
                {
                    ProductId = product.Id,
                    Barcode = normalizedBarcode,
                    UnitId = request.BaseUnitId,
                    IsPrimary = true
                });
            }

            foreach (var extra in request.AdditionalBarcodes.Where(b => !string.IsNullOrWhiteSpace(b) && b.Trim() != normalizedBarcode).Distinct())
            {
                product.Barcodes.Add(new ProductBarcode
                {
                    ProductId = product.Id,
                    Barcode = extra.Trim(),
                    UnitId = request.SaleUnitId,
                    IsPrimary = false
                });
            }

            await _dbContext.Products.AddAsync(product, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                "ProductCreated",
                "Product",
                product.Id.ToString(),
                afterValuesJson: JsonSerializer.Serialize(new { product.Sku, product.Name, product.RetailPrice, product.Status }),
                cancellationToken: cancellationToken);

            return (true, string.Empty, product.Id);
        }
        else
        {
            var product = await _dbContext.Products
                .Include(p => p.Barcodes)
                .FirstOrDefaultAsync(p => p.Id == request.Id.Value, cancellationToken);

            if (product is null)
            {
                return (false, "Product not found.", null);
            }

            var before = JsonSerializer.Serialize(new { product.Sku, product.Name, product.CostPrice, product.RetailPrice, product.Status });
            ApplyRequest(product, request, normalizedSku, normalizedBarcode);

            _dbContext.ProductBarcodes.RemoveRange(product.Barcodes);
            if (!string.IsNullOrWhiteSpace(normalizedBarcode))
            {
                await _dbContext.ProductBarcodes.AddAsync(new ProductBarcode
                {
                    ProductId = product.Id,
                    Barcode = normalizedBarcode,
                    UnitId = request.BaseUnitId,
                    IsPrimary = true
                }, cancellationToken);
            }

            foreach (var extra in request.AdditionalBarcodes.Where(b => !string.IsNullOrWhiteSpace(b) && b.Trim() != normalizedBarcode).Distinct())
            {
                await _dbContext.ProductBarcodes.AddAsync(new ProductBarcode
                {
                    ProductId = product.Id,
                    Barcode = extra.Trim(),
                    UnitId = request.SaleUnitId,
                    IsPrimary = false
                }, cancellationToken);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            var after = JsonSerializer.Serialize(new { product.Sku, product.Name, product.CostPrice, product.RetailPrice, product.Status });
            await _auditService.LogAsync("ProductUpdated", "Product", product.Id.ToString(), before, after, cancellationToken: cancellationToken);

            return (true, string.Empty, product.Id);
        }
    }

    public async Task<(bool Succeeded, string Error)> DeactivateProductAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return (false, "Product not found.");
        }

        var before = product.Status;
        product.Status = "Inactive";
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("ProductDeactivated", "Product", product.Id.ToString(), before, "Inactive", reason, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<ProductCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        => await _dbContext.ProductCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public async Task<(bool Succeeded, string Error)> SaveCategoryAsync(ProductCategory category, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(category.Code) || string.IsNullOrWhiteSpace(category.Name))
        {
            return (false, "Category Code and Name are required.");
        }

        category.Code = category.Code.Trim().ToUpperInvariant();
        category.Name = category.Name.Trim();

        if (await _dbContext.ProductCategories.AnyAsync(c => c.Id != category.Id && c.Code == category.Code, cancellationToken))
        {
            return (false, $"Category code '{category.Code}' already exists.");
        }

        var existing = await _dbContext.ProductCategories.FirstOrDefaultAsync(c => c.Id == category.Id, cancellationToken);
        if (existing is null)
        {
            await _dbContext.ProductCategories.AddAsync(category, cancellationToken);
        }
        else
        {
            existing.Code = category.Code;
            existing.Name = category.Name;
            existing.IsMedicineCategory = category.IsMedicineCategory;
            existing.IsActive = category.IsActive;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<Unit>> GetUnitsAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Units.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Manufacturer>> GetManufacturersAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Manufacturers.AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DosageForm>> GetDosageFormsAsync(CancellationToken cancellationToken = default)
        => await _dbContext.DosageForms.AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync(cancellationToken);

    public decimal ConvertToBaseUnits(decimal quantity, decimal conversionFactor)
    {
        if (conversionFactor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(conversionFactor), "Conversion factor must be positive.");
        }

        return decimal.Round(quantity * conversionFactor, 4, MidpointRounding.AwayFromZero);
    }

    private static void ApplyRequest(Product product, SaveProductRequest request, string normalizedSku, string normalizedBarcode)
    {
        product.Sku = normalizedSku;
        product.PrimaryBarcode = normalizedBarcode;
        product.Name = request.Name.Trim();
        product.CategoryId = request.CategoryId;
        product.IsMedicine = request.IsMedicine;
        product.Status = request.Status;
        product.Description = request.Description.Trim();

        product.GenericName = request.GenericName.Trim();
        product.ActiveIngredient = request.ActiveIngredient.Trim();
        product.Strength = request.Strength.Trim();
        product.DosageFormId = request.DosageFormId;
        product.RouteOfAdministration = request.RouteOfAdministration.Trim();
        product.ManufacturerId = request.ManufacturerId;
        product.PrescriptionClass = request.PrescriptionClass;
        product.StorageConditions = request.StorageConditions.Trim();

        product.BaseUnitId = request.BaseUnitId;
        product.PurchaseUnitId = request.PurchaseUnitId;
        product.SaleUnitId = request.SaleUnitId;
        product.PurchaseToBaseFactor = request.PurchaseToBaseFactor;
        product.SaleToBaseFactor = request.SaleToBaseFactor;

        product.CostPrice = request.CostPrice;
        product.RetailPrice = request.RetailPrice;
        product.TaxCodeId = request.TaxCodeId;

        product.TrackBatch = request.TrackBatch;
        product.TrackExpiry = request.TrackExpiry;
        product.AllowNegativeStock = request.AllowNegativeStock;
        product.ReorderLevel = request.ReorderLevel;
        product.MaxStockLevel = request.MaxStockLevel;
        product.DefaultWarehouseId = request.DefaultWarehouseId;

        product.RegistrationNumber = request.RegistrationNumber.Trim();
        product.IsColdChain = request.IsColdChain;
        product.IsControlled = request.IsControlled;
        product.ControlledSchedule = request.ControlledSchedule.Trim();
    }
}
