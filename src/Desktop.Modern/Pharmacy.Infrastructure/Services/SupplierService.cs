using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class SupplierService : ISupplierService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IAuditService _auditService;

    public SupplierService(PharmacyDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<Supplier>> GetSuppliersAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Suppliers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.Code.ToLower().Contains(term) ||
                s.Name.ToLower().Contains(term) ||
                s.ContactPerson.ToLower().Contains(term) ||
                s.Phone.ToLower().Contains(term));
        }

        return await query.OrderBy(s => s.Name).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> SaveSupplierAsync(Supplier supplier, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(supplier.Code) || string.IsNullOrWhiteSpace(supplier.Name))
        {
            return (false, "Supplier Code and Name are required.");
        }

        var normalizedCode = supplier.Code.Trim().ToUpperInvariant();

        if (await _dbContext.Suppliers.AnyAsync(s => s.Id != supplier.Id && s.Code.ToUpper() == normalizedCode, cancellationToken))
        {
            return (false, $"Supplier code '{normalizedCode}' already exists.");
        }

        var existing = await _dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == supplier.Id, cancellationToken);
        if (existing is null)
        {
            supplier.Code = normalizedCode;
            supplier.Name = supplier.Name.Trim();
            supplier.ContactPerson = supplier.ContactPerson.Trim();
            supplier.Phone = supplier.Phone.Trim();
            supplier.Email = supplier.Email.Trim();
            supplier.Address = supplier.Address.Trim();
            supplier.Tin = supplier.Tin.Trim();

            await _dbContext.Suppliers.AddAsync(supplier, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("SupplierCreated", "Supplier", supplier.Id.ToString(), afterValuesJson: JsonSerializer.Serialize(new { supplier.Code, supplier.Name }), cancellationToken: cancellationToken);
            return (true, string.Empty);
        }

        existing.Code = normalizedCode;
        existing.Name = supplier.Name.Trim();
        existing.ContactPerson = supplier.ContactPerson.Trim();
        existing.Phone = supplier.Phone.Trim();
        existing.Email = supplier.Email.Trim();
        existing.Address = supplier.Address.Trim();
        existing.Tin = supplier.Tin.Trim();
        existing.PaymentTermsDays = supplier.PaymentTermsDays;
        existing.CreditLimit = supplier.CreditLimit;
        existing.Status = supplier.Status;
        existing.Notes = supplier.Notes.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("SupplierUpdated", "Supplier", existing.Id.ToString(), afterValuesJson: JsonSerializer.Serialize(new { existing.Code, existing.Name, existing.Status }), cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<PurchaseOrder>> GetSupplierPurchaseHistoryAsync(Guid supplierId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Where(po => po.SupplierId == supplierId)
            .OrderByDescending(po => po.OrderDateUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
    }
}
