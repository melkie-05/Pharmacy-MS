using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class SystemSettingService : ISystemSettingService
{
    private readonly PharmacyDbContext _dbContext;

    public SystemSettingService(PharmacyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> GetValueAsync(
        string key,
        string defaultValue = "",
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        if (branchId.HasValue)
        {
            var branchSetting = await _dbContext.SystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Key == key && x.BranchId == branchId, cancellationToken);

            if (branchSetting is not null)
            {
                return branchSetting.Value;
            }
        }

        var globalSetting = await _dbContext.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == key && x.BranchId == null, cancellationToken);

        return globalSetting?.Value ?? defaultValue;
    }

    public async Task SetValueAsync(
        string key,
        string value,
        string category = "General",
        string dataType = "String",
        string? description = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.SystemSettings
            .FirstOrDefaultAsync(x => x.Key == key && x.BranchId == branchId, cancellationToken);

        if (existing is null)
        {
            var created = new SystemSetting
            {
                Key = key,
                Value = value,
                Category = category,
                DataType = dataType,
                Description = description,
                BranchId = branchId
            };
            await _dbContext.SystemSettings.AddAsync(created, cancellationToken);
        }
        else
        {
            if (existing.IsReadOnly)
            {
                throw new InvalidOperationException($"System setting '{key}' is read-only.");
            }

            existing.Value = value;
            existing.Category = category;
            existing.DataType = dataType;
            if (description is not null)
            {
                existing.Description = description;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
