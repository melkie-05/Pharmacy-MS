using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class BackupService : IBackupService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;

    public BackupService(PharmacyDbContext dbContext, IDateTimeProvider dateTimeProvider, IAuditService auditService)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
        _auditService = auditService;
    }

    public async Task<(bool Succeeded, string Error, BackupHistory? Entry)> CreateBackupAsync(
        string? destinationFolder = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var folder = string.IsNullOrWhiteSpace(destinationFolder)
                ? Path.Combine(DatabasePathProvider.GetDatabaseDirectory(), "backups")
                : destinationFolder;
            Directory.CreateDirectory(folder);

            var now = _dateTimeProvider.UtcNow;
            var fileName = $"pharmacy_backup_{now:yyyyMMdd_HHmmss}.db";
            var destPath = Path.Combine(folder, fileName);
            var sourcePath = DatabasePathProvider.GetDatabasePath();

            await using (var source = new SqliteConnection($"Data Source={sourcePath}"))
            await using (var dest = new SqliteConnection($"Data Source={destPath}"))
            {
                await source.OpenAsync(cancellationToken);
                await dest.OpenAsync(cancellationToken);
                source.BackupDatabase(dest);
            }

            var (verified, verifyErr) = await VerifyBackupIntegrityAsync(destPath, cancellationToken);
            var info = new FileInfo(destPath);

            var entry = new BackupHistory
            {
                FileName = fileName,
                FilePath = destPath,
                FileSizeBytes = info.Exists ? info.Length : 0,
                Status = verified ? "Verified" : "Warning",
                IntegrityVerified = verified,
                Notes = verified ? "SQLite integrity_check passed." : verifyErr,
                CreatedBackupAtUtc = now
            };

            await _dbContext.BackupHistories.AddAsync(entry, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("BackupCreated", "BackupHistory", entry.Id.ToString(), referenceTransaction: fileName, cancellationToken: cancellationToken);

            return (true, string.Empty, entry);
        }
        catch (Exception ex)
        {
            return (false, $"Backup failed: {ex.Message}", null);
        }
    }

    public async Task<IReadOnlyList<BackupHistory>> GetBackupHistoryAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.BackupHistories.AsNoTracking().OrderByDescending(b => b.CreatedBackupAtUtc).Take(50).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> VerifyBackupIntegrityAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath)) return (false, "Backup file not found.");

        await using var conn = new SqliteConnection($"Data Source={filePath}");
        await conn.OpenAsync(cancellationToken);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA integrity_check;";
        var result = (await cmd.ExecuteScalarAsync(cancellationToken))?.ToString();

        return string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase)
            ? (true, string.Empty)
            : (false, $"Integrity check returned: {result}");
    }
}

public sealed class NotificationService : INotificationService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public NotificationService(PharmacyDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyList<AppNotification>> GetNotificationsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.AppNotifications
            .AsNoTracking()
            .OrderByDescending(n => n.OccurredAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task GenerateOperationalAlertsAsync(CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.UtcNow.Date;
        var balances = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(b => b.Product)
            .Include(b => b.Batch)
            .ToListAsync(cancellationToken);

        var expiredCount = balances.Count(b => b.Batch.ExpiryDateUtc.HasValue && b.Batch.ExpiryDateUtc.Value.Date <= today && b.OnHandQuantity > 0);
        if (expiredCount > 0)
        {
            await _dbContext.AppNotifications.AddAsync(new AppNotification
            {
                Title = "Expired Stock Detected",
                Message = $"{expiredCount} batch(es) have reached or passed their expiry date and are blocked from POS dispensing.",
                Severity = "Danger",
                Category = "Expiry",
                OccurredAtUtc = _dateTimeProvider.UtcNow
            }, cancellationToken);
        }

        var lowStockCount = balances.Count(b => b.AvailableQuantity <= b.Product.ReorderLevel);
        if (lowStockCount > 0)
        {
            await _dbContext.AppNotifications.AddAsync(new AppNotification
            {
                Title = "Low Stock Alert",
                Message = $"{lowStockCount} product batch(es) are at or below reorder level.",
                Severity = "Warning",
                Category = "Inventory",
                OccurredAtUtc = _dateTimeProvider.UtcNow
            }, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var n = await _dbContext.AppNotifications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (n is not null)
        {
            n.IsRead = true;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}

public sealed class SyncService : ISyncService
{
    private readonly PharmacyDbContext _dbContext;

    public SyncService(PharmacyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SyncOutboxEvent>> GetOutboxEventsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SyncOutboxEvents
            .AsNoTracking()
            .OrderByDescending(e => e.CreatedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task QueueEventAsync(string aggregateType, Guid aggregateId, string eventType, object payload, CancellationToken cancellationToken = default)
    {
        var evt = new SyncOutboxEvent
        {
            DeviceCode = $"WS-{Environment.MachineName}",
            AggregateType = aggregateType,
            AggregateId = aggregateId,
            EventType = eventType,
            PayloadJson = JsonSerializer.Serialize(payload),
            Status = "Pending"
        };

        await _dbContext.SyncOutboxEvents.AddAsync(evt, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
