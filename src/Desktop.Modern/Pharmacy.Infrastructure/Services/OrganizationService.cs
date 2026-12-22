using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class OrganizationService : IOrganizationService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IAuditService _auditService;

    public OrganizationService(PharmacyDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<Organization> GetOrganizationAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Organizations
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken) ?? new Organization();
    }

    public async Task<(bool Succeeded, string Error)> SaveOrganizationAsync(Organization organization, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(organization.LegalName) || string.IsNullOrWhiteSpace(organization.TradeName))
        {
            return (false, "Legal Name and Trade Name are required.");
        }

        var existing = await _dbContext.Organizations.FirstOrDefaultAsync(cancellationToken);
        if (existing is null)
        {
            await _dbContext.Organizations.AddAsync(organization, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("OrganizationCreated", "Organization", organization.Id.ToString(), cancellationToken: cancellationToken);
            return (true, string.Empty);
        }

        var before = JsonSerializer.Serialize(new { existing.LegalName, existing.TradeName, existing.Tin, existing.LicenseNumber });
        existing.LegalName = organization.LegalName.Trim();
        existing.TradeName = organization.TradeName.Trim();
        existing.Tin = organization.Tin.Trim();
        existing.VatRegistrationNumber = organization.VatRegistrationNumber.Trim();
        existing.PharmacyType = organization.PharmacyType;
        existing.LicenseNumber = organization.LicenseNumber.Trim();
        existing.LicenseExpiryDateUtc = organization.LicenseExpiryDateUtc;
        existing.TechnicalManagerName = organization.TechnicalManagerName.Trim();
        existing.Phone = organization.Phone.Trim();
        existing.Email = organization.Email.Trim();
        existing.Address = organization.Address.Trim();
        existing.DefaultCurrency = organization.DefaultCurrency;

        await _dbContext.SaveChangesAsync(cancellationToken);
        var after = JsonSerializer.Serialize(new { existing.LegalName, existing.TradeName, existing.Tin, existing.LicenseNumber });
        await _auditService.LogAsync("OrganizationUpdated", "Organization", existing.Id.ToString(), before, after, cancellationToken: cancellationToken);

        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Branches
            .AsNoTracking()
            .OrderByDescending(b => b.IsHeadOffice)
            .ThenBy(b => b.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> SaveBranchAsync(Branch branch, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(branch.Code) || string.IsNullOrWhiteSpace(branch.Name))
        {
            return (false, "Branch Code and Name are required.");
        }

        var existing = await _dbContext.Branches.FirstOrDefaultAsync(b => b.Id == branch.Id, cancellationToken);
        if (existing is null)
        {
            var org = await _dbContext.Organizations.FirstOrDefaultAsync(cancellationToken);
            if (org is null) return (false, "Organization profile must be configured first.");

            if (await _dbContext.Branches.AnyAsync(b => b.Code == branch.Code.Trim(), cancellationToken))
            {
                return (false, $"Branch code '{branch.Code}' already exists.");
            }

            branch.OrganizationId = org.Id;
            branch.Code = branch.Code.Trim();
            branch.Name = branch.Name.Trim();
            await _dbContext.Branches.AddAsync(branch, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("BranchCreated", "Branch", branch.Id.ToString(), cancellationToken: cancellationToken);
            return (true, string.Empty);
        }

        existing.Code = branch.Code.Trim();
        existing.Name = branch.Name.Trim();
        existing.Phone = branch.Phone.Trim();
        existing.Email = branch.Email.Trim();
        existing.Address = branch.Address.Trim();
        existing.ManagerName = branch.ManagerName.Trim();
        existing.IsHeadOffice = branch.IsHeadOffice;
        existing.IsActive = branch.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("BranchUpdated", "Branch", existing.Id.ToString(), cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<Warehouse>> GetWarehousesAsync(Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Warehouses.AsNoTracking().AsQueryable();
        if (branchId.HasValue)
        {
            query = query.Where(w => w.BranchId == branchId.Value);
        }

        return await query.OrderByDescending(w => w.IsDefault).ThenBy(w => w.Name).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> SaveWarehouseAsync(Warehouse warehouse, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(warehouse.Code) || string.IsNullOrWhiteSpace(warehouse.Name))
        {
            return (false, "Warehouse Code and Name are required.");
        }

        var existing = await _dbContext.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouse.Id, cancellationToken);
        if (existing is null)
        {
            warehouse.Code = warehouse.Code.Trim();
            warehouse.Name = warehouse.Name.Trim();
            await _dbContext.Warehouses.AddAsync(warehouse, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("WarehouseCreated", "Warehouse", warehouse.Id.ToString(), cancellationToken: cancellationToken);
            return (true, string.Empty);
        }

        existing.Code = warehouse.Code.Trim();
        existing.Name = warehouse.Name.Trim();
        existing.IsDefault = warehouse.IsDefault;
        existing.IsColdChainCapable = warehouse.IsColdChainCapable;
        existing.IsActive = warehouse.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<CashRegister>> GetCashRegistersAsync(Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CashRegisters.AsNoTracking().AsQueryable();
        if (branchId.HasValue)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        return await query.OrderBy(r => r.Name).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> SaveCashRegisterAsync(CashRegister register, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(register.Code) || string.IsNullOrWhiteSpace(register.Name))
        {
            return (false, "Register Code and Name are required.");
        }

        var existing = await _dbContext.CashRegisters.FirstOrDefaultAsync(r => r.Id == register.Id, cancellationToken);
        if (existing is null)
        {
            register.Code = register.Code.Trim();
            register.Name = register.Name.Trim();
            await _dbContext.CashRegisters.AddAsync(register, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return (true, string.Empty);
        }

        existing.Code = register.Code.Trim();
        existing.Name = register.Name.Trim();
        existing.IsActive = register.IsActive;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<Device>> GetDevicesAsync(Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Devices.AsNoTracking().AsQueryable();
        if (branchId.HasValue)
        {
            query = query.Where(d => d.BranchId == branchId.Value);
        }

        return await query.OrderBy(d => d.MachineName).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaxCode>> GetTaxCodesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.TaxCodes.AsNoTracking().OrderBy(t => t.Code).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> SaveTaxCodeAsync(TaxCode taxCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(taxCode.Code) || string.IsNullOrWhiteSpace(taxCode.Name))
        {
            return (false, "Tax Code and Name are required.");
        }

        if (taxCode.Rate < 0 || taxCode.Rate > 1)
        {
            return (false, "Tax rate must be between 0 and 1 (e.g., 0.15 for 15%).");
        }

        var existing = await _dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Id == taxCode.Id, cancellationToken);
        if (existing is null)
        {
            if (await _dbContext.TaxCodes.AnyAsync(t => t.Code == taxCode.Code.Trim(), cancellationToken))
            {
                return (false, $"Tax code '{taxCode.Code}' already exists.");
            }

            taxCode.Code = taxCode.Code.Trim().ToUpperInvariant();
            taxCode.Name = taxCode.Name.Trim();
            await _dbContext.TaxCodes.AddAsync(taxCode, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("TaxCodeCreated", "TaxCode", taxCode.Id.ToString(), afterValuesJson: JsonSerializer.Serialize(taxCode), cancellationToken: cancellationToken);
            return (true, string.Empty);
        }

        var before = JsonSerializer.Serialize(new { existing.Code, existing.Rate, existing.IsInclusive, existing.IsActive });
        existing.Name = taxCode.Name.Trim();
        existing.TaxType = taxCode.TaxType;
        existing.Rate = taxCode.Rate;
        existing.IsInclusive = taxCode.IsInclusive;
        existing.IsDefault = taxCode.IsDefault;
        existing.IsActive = taxCode.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        var after = JsonSerializer.Serialize(new { existing.Code, existing.Rate, existing.IsInclusive, existing.IsActive });
        await _auditService.LogAsync("TaxCodeUpdated", "TaxCode", existing.Id.ToString(), before, after, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }
}
