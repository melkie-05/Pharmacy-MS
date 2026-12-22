using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IUserSession _userSession;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;

    public InventoryService(
        PharmacyDbContext dbContext,
        IUserSession userSession,
        IDateTimeProvider dateTimeProvider,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _userSession = userSession;
        _dateTimeProvider = dateTimeProvider;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(
        Guid? warehouseId = null,
        string? search = null,
        string? expiryFilter = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product).ThenInclude(p => p.Category)
            .Include(sb => sb.Batch)
            .AsQueryable();

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
        {
            query = query.Where(sb => sb.WarehouseId == warehouseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(sb =>
                sb.Product.Sku.ToLower().Contains(term) ||
                sb.Product.Name.ToLower().Contains(term) ||
                sb.Product.GenericName.ToLower().Contains(term) ||
                sb.Batch.BatchNumber.ToLower().Contains(term));
        }

        var items = await query
            .OrderBy(sb => sb.Product.Name)
            .ThenBy(sb => sb.Batch.ExpiryDateUtc)
            .Select(sb => new StockBalanceDto
            {
                BalanceId = sb.Id,
                BranchId = sb.BranchId,
                WarehouseId = sb.WarehouseId,
                ProductId = sb.ProductId,
                Sku = sb.Product.Sku,
                ProductName = sb.Product.Name,
                GenericName = sb.Product.GenericName,
                CategoryName = sb.Product.Category.Name,
                BatchId = sb.BatchId,
                BatchNumber = sb.Batch.BatchNumber,
                ExpiryDateUtc = sb.Batch.ExpiryDateUtc,
                BatchStatus = sb.Batch.Status,
                OnHandQuantity = sb.OnHandQuantity,
                ReservedQuantity = sb.ReservedQuantity,
                BlockedQuantity = sb.BlockedQuantity,
                AvailableQuantity = sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity,
                UnitCost = sb.Batch.UnitCost,
                ReorderLevel = sb.Product.ReorderLevel
            })
            .ToListAsync(cancellationToken);

        var today = _dateTimeProvider.UtcNow.Date;
        return expiryFilter switch
        {
            "Expired" => items.Where(i => i.ExpiryDateUtc.HasValue && i.ExpiryDateUtc.Value.Date <= today).ToList(),
            "NearExpiry30" => items.Where(i => i.ExpiryDateUtc.HasValue && i.ExpiryDateUtc.Value.Date > today && i.ExpiryDateUtc.Value.Date <= today.AddDays(30)).ToList(),
            "NearExpiry90" => items.Where(i => i.ExpiryDateUtc.HasValue && i.ExpiryDateUtc.Value.Date > today && i.ExpiryDateUtc.Value.Date <= today.AddDays(90)).ToList(),
            "LowStock" => items.Where(i => i.AvailableQuantity <= i.ReorderLevel).ToList(),
            _ => items
        };
    }

    public async Task<IReadOnlyList<StockBalanceDto>> GetFefoEligibleBatchesAsync(
        Guid productId,
        Guid? warehouseId = null,
        CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.UtcNow.Date;

        var query = _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product).ThenInclude(p => p.Category)
            .Include(sb => sb.Batch)
            .Where(sb =>
                sb.ProductId == productId &&
                sb.Batch.Status == "Active" &&
                (sb.Batch.ExpiryDateUtc == null || sb.Batch.ExpiryDateUtc.Value.Date > today) &&
                (sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity) > 0);

        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
        {
            query = query.Where(sb => sb.WarehouseId == warehouseId.Value);
        }

        return await query
            .OrderBy(sb => sb.Batch.ExpiryDateUtc ?? DateTime.MaxValue)
            .ThenBy(sb => sb.Batch.ReceivedAtUtc)
            .Select(sb => new StockBalanceDto
            {
                BalanceId = sb.Id,
                BranchId = sb.BranchId,
                WarehouseId = sb.WarehouseId,
                ProductId = sb.ProductId,
                Sku = sb.Product.Sku,
                ProductName = sb.Product.Name,
                GenericName = sb.Product.GenericName,
                CategoryName = sb.Product.Category.Name,
                BatchId = sb.BatchId,
                BatchNumber = sb.Batch.BatchNumber,
                ExpiryDateUtc = sb.Batch.ExpiryDateUtc,
                BatchStatus = sb.Batch.Status,
                OnHandQuantity = sb.OnHandQuantity,
                ReservedQuantity = sb.ReservedQuantity,
                BlockedQuantity = sb.BlockedQuantity,
                AvailableQuantity = sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity,
                UnitCost = sb.Batch.UnitCost,
                ReorderLevel = sb.Product.ReorderLevel
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetStockMovementsAsync(
        Guid? productId = null,
        int maxRows = 200,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Include(m => m.Product)
            .Include(m => m.Batch)
            .AsQueryable();

        if (productId.HasValue && productId.Value != Guid.Empty)
        {
            query = query.Where(m => m.ProductId == productId.Value);
        }

        return await query
            .OrderByDescending(m => m.OccurredAtUtc)
            .Take(maxRows)
            .Select(m => new StockMovementDto
            {
                OccurredAtUtc = m.OccurredAtUtc,
                ProductName = m.Product.Name,
                BatchNumber = m.Batch.BatchNumber,
                MovementType = m.MovementType,
                QuantityDelta = m.QuantityDelta,
                ReferenceDocument = m.ReferenceDocument,
                Reason = m.Reason
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> UpdateBatchStatusAsync(
        Guid batchId,
        string newStatus,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return (false, "A reason is required to change batch status.");
        }

        var batch = await _dbContext.ProductBatches.FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken);
        if (batch is null) return (false, "Batch not found.");

        var before = batch.Status;
        batch.Status = newStatus;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("BatchStatusChanged", "ProductBatch", batch.Id.ToString(), before, newStatus, reason, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<(bool Succeeded, string Error, int QuarantinedCount)> BulkQuarantineExpiredBatchesAsync(
        CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.UtcNow.Date;
        var expiredBatches = await _dbContext.ProductBatches
            .Where(b => b.Status == "Active" && b.ExpiryDateUtc.HasValue && b.ExpiryDateUtc.Value.Date <= today)
            .ToListAsync(cancellationToken);

        if (expiredBatches.Count == 0)
        {
            return (true, string.Empty, 0);
        }

        foreach (var batch in expiredBatches)
        {
            batch.Status = "Quarantined";
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync(
            "BulkQuarantineExpired",
            "ProductBatch",
            "BatchList",
            reason: $"Auto-quarantined {expiredBatches.Count} expired batch(es).",
            cancellationToken: cancellationToken);

        return (true, string.Empty, expiredBatches.Count);
    }

    public async Task<(bool Succeeded, string Error)> ProcessBatchDispositionAsync(
        Guid batchId,
        string actionType,
        string reason,
        string certificateNumber,
        string witnessName,
        string disposalMethod,
        string notes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return (false, "Reason is required for batch quarantine or disposal.");
        }

        var batch = await _dbContext.ProductBatches.FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken);
        if (batch is null) return (false, "Batch not found.");

        var before = batch.Status;
        var targetStatus = actionType switch
        {
            "Safe Disposal" => "Disposed",
            "Recall Hold" => "Recalled",
            "Release to Active" => "Active",
            _ => "Quarantined"
        };

        batch.Status = targetStatus;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var detail = $"Action={actionType}; Cert={certificateNumber}; Witness={witnessName}; Method={disposalMethod}; Notes={notes}";
        await _auditService.LogAsync("BatchDisposition", "ProductBatch", batch.Id.ToString(), before, targetStatus, $"{reason} | {detail}", referenceTransaction: certificateNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<CentralInventoryRowDto>> GetCentralInventoryMatrixAsync(
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.UtcNow.Date;
        var branches = await _dbContext.Branches.AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var warehouses = await _dbContext.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, cancellationToken);

        var query = _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product)
            .Include(sb => sb.Batch)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(sb =>
                sb.Product.Sku.ToLower().Contains(term) ||
                sb.Product.Name.ToLower().Contains(term) ||
                sb.Product.GenericName.ToLower().Contains(term));
        }

        var raw = await query.ToListAsync(cancellationToken);

        return raw
            .GroupBy(sb => new { sb.BranchId, sb.WarehouseId, sb.ProductId })
            .Select(g =>
            {
                var first = g.First();
                return new CentralInventoryRowDto
                {
                    ProductId = g.Key.ProductId,
                    Sku = first.Product.Sku,
                    ProductName = first.Product.Name,
                    GenericName = first.Product.GenericName,
                    BranchName = branches.TryGetValue(g.Key.BranchId, out var bn) ? bn : "Main Branch",
                    WarehouseName = warehouses.TryGetValue(g.Key.WarehouseId, out var wn) ? wn : "Main Warehouse",
                    OnHandQuantity = g.Sum(x => x.OnHandQuantity),
                    AvailableQuantity = g.Sum(x => x.AvailableQuantity),
                    ReorderLevel = first.Product.ReorderLevel,
                    ValuationEtb = g.Sum(x => x.OnHandQuantity * x.Batch.UnitCost),
                    NearExpiryCount = g.Count(x => x.Batch.ExpiryDateUtc.HasValue && x.Batch.ExpiryDateUtc.Value.Date > today && x.Batch.ExpiryDateUtc.Value.Date <= today.AddDays(30)),
                    ExpiredCount = g.Count(x => x.Batch.ExpiryDateUtc.HasValue && x.Batch.ExpiryDateUtc.Value.Date <= today && x.OnHandQuantity > 0)
                };
            })
            .OrderBy(r => r.ProductName)
            .ThenBy(r => r.BranchName)
            .ToList();
    }

    public async Task<(bool Succeeded, string Error)> PostAdjustmentAsync(
        PostStockAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.QuantityDelta == 0) return (false, "Adjustment quantity cannot be zero.");
        if (string.IsNullOrWhiteSpace(request.Reason)) return (false, "Adjustment reason is required.");

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var balance = await _dbContext.StockBalances
                .FirstOrDefaultAsync(sb =>
                    sb.WarehouseId == request.WarehouseId &&
                    sb.ProductId == request.ProductId &&
                    sb.BatchId == request.BatchId, cancellationToken);

            if (balance is null)
            {
                if (request.QuantityDelta < 0) return (false, "Cannot deduct from non-existent stock balance.");

                balance = new StockBalance
                {
                    BranchId = request.BranchId,
                    WarehouseId = request.WarehouseId,
                    ProductId = request.ProductId,
                    BatchId = request.BatchId,
                    OnHandQuantity = request.QuantityDelta
                };
                await _dbContext.StockBalances.AddAsync(balance, cancellationToken);
            }
            else
            {
                if (balance.OnHandQuantity + request.QuantityDelta < 0)
                {
                    return (false, "Adjustment would result in negative on-hand stock.");
                }

                balance.OnHandQuantity += request.QuantityDelta;
            }

            var now = _dateTimeProvider.UtcNow;
            var seq = await _dbContext.StockAdjustments.CountAsync(cancellationToken) + 1;
            var docNo = $"ADJ-{now:yyyyMMdd}-{seq:D4}";
            var actorId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : (Guid?)null;

            var adj = new StockAdjustment
            {
                AdjustmentNumber = docNo,
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                BatchId = request.BatchId,
                QuantityDelta = request.QuantityDelta,
                AdjustmentType = request.AdjustmentType,
                Reason = request.Reason.Trim(),
                Status = "Posted",
                ApprovedBy = actorId,
                OccurredAtUtc = now
            };
            await _dbContext.StockAdjustments.AddAsync(adj, cancellationToken);

            await _dbContext.StockMovements.AddAsync(new StockMovement
            {
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                BatchId = request.BatchId,
                MovementType = $"Adjustment:{request.AdjustmentType}",
                QuantityDelta = request.QuantityDelta,
                ReferenceDocument = docNo,
                ReferenceId = adj.Id,
                Reason = request.Reason.Trim(),
                ActorId = actorId,
                DeviceName = Environment.MachineName,
                OccurredAtUtc = now
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            await _auditService.LogAsync("StockAdjusted", "StockAdjustment", adj.Id.ToString(), reason: request.Reason, referenceTransaction: docNo, cancellationToken: cancellationToken);
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return (false, ex.Message);
        }
    }

    public async Task<IReadOnlyList<StockCount>> GetStockCountsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockCounts
            .AsNoTracking()
            .Include(c => c.Lines).ThenInclude(l => l.Product)
            .Include(c => c.Lines).ThenInclude(l => l.Batch)
            .OrderByDescending(c => c.StartedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? CountId)> CreateStockCountAsync(
        Guid branchId,
        Guid warehouseId,
        bool isBlind,
        string notes,
        CancellationToken cancellationToken = default)
    {
        var balances = await _dbContext.StockBalances
            .Where(sb => sb.WarehouseId == warehouseId && sb.OnHandQuantity > 0)
            .ToListAsync(cancellationToken);

        if (balances.Count == 0)
        {
            return (false, "No stock balances found in the selected warehouse to count.", null);
        }

        var now = _dateTimeProvider.UtcNow;
        var seq = await _dbContext.StockCounts.CountAsync(cancellationToken) + 1;
        var count = new StockCount
        {
            CountNumber = $"CNT-{now:yyyyMMdd}-{seq:D4}",
            BranchId = branchId,
            WarehouseId = warehouseId,
            Status = "Open",
            IsBlindCount = isBlind,
            Notes = notes.Trim(),
            StartedAtUtc = now
        };

        foreach (var sb in balances)
        {
            count.Lines.Add(new StockCountLine
            {
                StockCountId = count.Id,
                ProductId = sb.ProductId,
                BatchId = sb.BatchId,
                SystemQuantity = sb.OnHandQuantity,
                CountedQuantity = sb.OnHandQuantity
            });
        }

        await _dbContext.StockCounts.AddAsync(count, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, string.Empty, count.Id);
    }

    public async Task<(bool Succeeded, string Error)> PostStockCountAsync(
        Guid countId,
        IReadOnlyDictionary<Guid, decimal> countedByLineId,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var count = await _dbContext.StockCounts
                .Include(c => c.Lines)
                .FirstOrDefaultAsync(c => c.Id == countId, cancellationToken);

            if (count is null) return (false, "Stock count session not found.");
            if (count.Status == "Posted") return (false, "Stock count is already posted.");

            var now = _dateTimeProvider.UtcNow;
            var actorId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : (Guid?)null;

            foreach (var line in count.Lines)
            {
                if (countedByLineId.TryGetValue(line.Id, out var counted))
                {
                    line.CountedQuantity = counted;
                }

                var variance = line.CountedQuantity - line.SystemQuantity;
                if (variance != 0)
                {
                    var balance = await _dbContext.StockBalances
                        .FirstOrDefaultAsync(sb =>
                            sb.WarehouseId == count.WarehouseId &&
                            sb.ProductId == line.ProductId &&
                            sb.BatchId == line.BatchId, cancellationToken);

                    if (balance is not null)
                    {
                        balance.OnHandQuantity = line.CountedQuantity;
                    }

                    await _dbContext.StockMovements.AddAsync(new StockMovement
                    {
                        BranchId = count.BranchId,
                        WarehouseId = count.WarehouseId,
                        ProductId = line.ProductId,
                        BatchId = line.BatchId,
                        MovementType = "StockCountVariance",
                        QuantityDelta = variance,
                        ReferenceDocument = count.CountNumber,
                        ReferenceId = count.Id,
                        Reason = string.IsNullOrWhiteSpace(line.Reason) ? "Physical stock count reconciliation" : line.Reason,
                        ActorId = actorId,
                        DeviceName = Environment.MachineName,
                        OccurredAtUtc = now
                    }, cancellationToken);
                }
            }

            count.Status = "Posted";
            count.PostedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _auditService.LogAsync("StockCountPosted", "StockCount", count.Id.ToString(), referenceTransaction: count.CountNumber, cancellationToken: cancellationToken);
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return (false, ex.Message);
        }
    }

    public async Task<IReadOnlyList<StockTransfer>> GetTransfersAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockTransfers
            .AsNoTracking()
            .Include(t => t.Lines).ThenInclude(l => l.Product)
            .Include(t => t.Lines).ThenInclude(l => l.Batch)
            .OrderByDescending(t => t.RequestedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? TransferId)> CreateTransferAsync(
        CreateTransferRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.SourceWarehouseId == request.DestinationWarehouseId)
        {
            return (false, "Source and destination warehouses must be different.", null);
        }

        if (request.Lines.Count == 0)
        {
            return (false, "At least one transfer line is required.", null);
        }

        var now = _dateTimeProvider.UtcNow;
        var seq = await _dbContext.StockTransfers.CountAsync(cancellationToken) + 1;

        var transfer = new StockTransfer
        {
            TransferNumber = $"TRF-{now:yyyyMMdd}-{seq:D4}",
            SourceBranchId = request.SourceBranchId,
            SourceWarehouseId = request.SourceWarehouseId,
            DestinationBranchId = request.DestinationBranchId,
            DestinationWarehouseId = request.DestinationWarehouseId,
            Status = "Requested",
            Notes = request.Notes.Trim(),
            RequestedAtUtc = now
        };

        foreach (var line in request.Lines)
        {
            if (line.Quantity <= 0) return (false, "Transfer quantity must be > 0.", null);

            transfer.Lines.Add(new StockTransferLine
            {
                StockTransferId = transfer.Id,
                ProductId = line.ProductId,
                BatchId = line.BatchId,
                RequestedQuantity = line.Quantity
            });
        }

        await _dbContext.StockTransfers.AddAsync(transfer, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, string.Empty, transfer.Id);
    }

    public async Task<(bool Succeeded, string Error)> DispatchTransferAsync(Guid transferId, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var transfer = await _dbContext.StockTransfers
                .Include(t => t.Lines)
                .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken);

            if (transfer is null) return (false, "Transfer not found.");
            if (transfer.Status != "Requested") return (false, "Only Requested transfers can be dispatched.");

            var now = _dateTimeProvider.UtcNow;
            var actorId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : (Guid?)null;

            foreach (var line in transfer.Lines)
            {
                var sourceBalance = await _dbContext.StockBalances
                    .FirstOrDefaultAsync(sb =>
                        sb.WarehouseId == transfer.SourceWarehouseId &&
                        sb.ProductId == line.ProductId &&
                        sb.BatchId == line.BatchId, cancellationToken);

                if (sourceBalance is null || sourceBalance.AvailableQuantity < line.RequestedQuantity)
                {
                    return (false, "Insufficient available stock in source warehouse to dispatch transfer.");
                }

                sourceBalance.OnHandQuantity -= line.RequestedQuantity;
                line.DispatchedQuantity = line.RequestedQuantity;

                await _dbContext.StockMovements.AddAsync(new StockMovement
                {
                    BranchId = transfer.SourceBranchId,
                    WarehouseId = transfer.SourceWarehouseId,
                    ProductId = line.ProductId,
                    BatchId = line.BatchId,
                    MovementType = "TransferOut",
                    QuantityDelta = -line.RequestedQuantity,
                    ReferenceDocument = transfer.TransferNumber,
                    ReferenceId = transfer.Id,
                    Reason = "Dispatched to destination warehouse",
                    ActorId = actorId,
                    DeviceName = Environment.MachineName,
                    OccurredAtUtc = now
                }, cancellationToken);
            }

            transfer.Status = "InTransit";
            transfer.DispatchedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return (false, ex.Message);
        }
    }

    public async Task<(bool Succeeded, string Error)> ReceiveTransferAsync(Guid transferId, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var transfer = await _dbContext.StockTransfers
                .Include(t => t.Lines)
                .FirstOrDefaultAsync(t => t.Id == transferId, cancellationToken);

            if (transfer is null) return (false, "Transfer not found.");
            if (transfer.Status != "InTransit") return (false, "Only InTransit transfers can be received.");

            var now = _dateTimeProvider.UtcNow;
            var actorId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : (Guid?)null;

            foreach (var line in transfer.Lines)
            {
                var destBalance = await _dbContext.StockBalances
                    .FirstOrDefaultAsync(sb =>
                        sb.WarehouseId == transfer.DestinationWarehouseId &&
                        sb.ProductId == line.ProductId &&
                        sb.BatchId == line.BatchId, cancellationToken);

                if (destBalance is null)
                {
                    destBalance = new StockBalance
                    {
                        BranchId = transfer.DestinationBranchId,
                        WarehouseId = transfer.DestinationWarehouseId,
                        ProductId = line.ProductId,
                        BatchId = line.BatchId,
                        OnHandQuantity = line.DispatchedQuantity
                    };
                    await _dbContext.StockBalances.AddAsync(destBalance, cancellationToken);
                }
                else
                {
                    destBalance.OnHandQuantity += line.DispatchedQuantity;
                }

                line.ReceivedQuantity = line.DispatchedQuantity;

                await _dbContext.StockMovements.AddAsync(new StockMovement
                {
                    BranchId = transfer.DestinationBranchId,
                    WarehouseId = transfer.DestinationWarehouseId,
                    ProductId = line.ProductId,
                    BatchId = line.BatchId,
                    MovementType = "TransferIn",
                    QuantityDelta = line.DispatchedQuantity,
                    ReferenceDocument = transfer.TransferNumber,
                    ReferenceId = transfer.Id,
                    Reason = "Received from source warehouse",
                    ActorId = actorId,
                    DeviceName = Environment.MachineName,
                    OccurredAtUtc = now
                }, cancellationToken);
            }

            transfer.Status = "Received";
            transfer.ReceivedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return (false, ex.Message);
        }
    }
}
