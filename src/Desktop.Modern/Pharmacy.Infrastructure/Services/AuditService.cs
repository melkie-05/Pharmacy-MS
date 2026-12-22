using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class AuditService : IAuditService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IUserSession _userSession;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AuditService(
        PharmacyDbContext dbContext,
        IUserSession userSession,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _userSession = userSession;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task LogAsync(
        string action,
        string entityName,
        string entityId,
        string? beforeValuesJson = null,
        string? afterValuesJson = null,
        string? reason = null,
        string? referenceTransaction = null,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var user = _userSession.IsAuthenticated ? _userSession.CurrentUser : null;

        var entry = new AuditLog
        {
            UserId = user?.UserId,
            Username = user?.Username ?? "System",
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            BeforeValuesJson = beforeValuesJson,
            AfterValuesJson = afterValuesJson,
            Reason = reason,
            DeviceName = Environment.MachineName,
            BranchId = branchId ?? user?.DefaultBranchId,
            ReferenceTransaction = referenceTransaction,
            OccurredAtUtc = _dateTimeProvider.UtcNow
        };

        await _dbContext.AuditLogs.AddAsync(entry, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetLogsAsync(
        string? search = null,
        string? actionFilter = null,
        int maxRows = 250,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(actionFilter) && !string.Equals(actionFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(x => x.Action == actionFilter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x =>
                x.Username.ToLower().Contains(term) ||
                x.Action.ToLower().Contains(term) ||
                x.EntityName.ToLower().Contains(term) ||
                (x.Reason != null && x.Reason.ToLower().Contains(term)));
        }

        return await query
            .OrderByDescending(x => x.OccurredAtUtc)
            .Take(maxRows)
            .ToListAsync(cancellationToken);
    }
}
