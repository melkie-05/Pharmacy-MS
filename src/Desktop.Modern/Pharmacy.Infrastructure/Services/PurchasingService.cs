using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Purchasing;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class PurchasingService : IPurchasingService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IUserSession _userSession;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;

    public PurchasingService(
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

    public async Task<IReadOnlyList<PurchaseOrderSummaryDto>> GetPurchaseOrdersAsync(
        string? statusFilter = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.Lines)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(po => po.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(po =>
                po.OrderNumber.ToLower().Contains(term) ||
                po.Supplier.Name.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(po => po.OrderDateUtc)
            .Select(po => new PurchaseOrderSummaryDto
            {
                Id = po.Id,
                OrderNumber = po.OrderNumber,
                SupplierId = po.SupplierId,
                SupplierName = po.Supplier.Name,
                WarehouseId = po.WarehouseId,
                OrderDateUtc = po.OrderDateUtc,
                ExpectedDateUtc = po.ExpectedDateUtc,
                Status = po.Status,
                GrandTotal = po.GrandTotal,
                LineCount = po.Lines.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PurchaseOrder?> GetPurchaseOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.Lines)
                .ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(po => po.Id == id, cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? OrderId)> CreatePurchaseOrderAsync(
        CreatePurchaseOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.SupplierId == Guid.Empty || request.WarehouseId == Guid.Empty)
        {
            return (false, "Supplier and Warehouse are required.", null);
        }

        if (request.Lines.Count == 0)
        {
            return (false, "At least one product line is required.", null);
        }

        foreach (var line in request.Lines)
        {
            if (line.OrderedQuantity <= 0 || line.UnitCost < 0)
            {
                return (false, "Line quantities must be > 0 and unit costs >= 0.", null);
            }
        }

        var now = _dateTimeProvider.UtcNow;
        var countToday = await _dbContext.PurchaseOrders.CountAsync(cancellationToken) + 1;
        var orderNumber = $"PO-{now:yyyyMMdd}-{countToday:D4}";

        var po = new PurchaseOrder
        {
            OrderNumber = orderNumber,
            SupplierId = request.SupplierId,
            BranchId = request.BranchId,
            WarehouseId = request.WarehouseId,
            OrderDateUtc = now,
            ExpectedDateUtc = request.ExpectedDateUtc,
            Status = "Draft",
            Notes = request.Notes.Trim()
        };

        decimal subtotal = 0m;
        decimal taxTotal = 0m;

        foreach (var reqLine in request.Lines)
        {
            var lineNet = decimal.Round(reqLine.OrderedQuantity * reqLine.UnitCost, 4, MidpointRounding.AwayFromZero);
            var lineTax = decimal.Round(lineNet * reqLine.TaxRate, 4, MidpointRounding.AwayFromZero);
            var lineTotal = lineNet + lineTax;

            subtotal += lineNet;
            taxTotal += lineTax;

            po.Lines.Add(new PurchaseOrderLine
            {
                PurchaseOrderId = po.Id,
                ProductId = reqLine.ProductId,
                OrderedQuantity = reqLine.OrderedQuantity,
                ReceivedQuantity = 0m,
                UnitCost = reqLine.UnitCost,
                TaxRate = reqLine.TaxRate,
                LineTotal = lineTotal
            });
        }

        po.Subtotal = subtotal;
        po.TaxTotal = taxTotal;
        po.GrandTotal = subtotal + taxTotal;

        await _dbContext.PurchaseOrders.AddAsync(po, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PurchaseOrderCreated", "PurchaseOrder", po.Id.ToString(), referenceTransaction: po.OrderNumber, cancellationToken: cancellationToken);

        return (true, string.Empty, po.Id);
    }

    public async Task<(bool Succeeded, string Error)> SubmitPurchaseOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var po = await _dbContext.PurchaseOrders.FirstOrDefaultAsync(p => p.Id == orderId, cancellationToken);
        if (po is null) return (false, "Purchase order not found.");
        if (po.Status != "Draft") return (false, "Only Draft purchase orders can be submitted.");

        po.Status = "Submitted";
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PurchaseOrderSubmitted", "PurchaseOrder", po.Id.ToString(), referenceTransaction: po.OrderNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<(bool Succeeded, string Error)> ApprovePurchaseOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var po = await _dbContext.PurchaseOrders.FirstOrDefaultAsync(p => p.Id == orderId, cancellationToken);
        if (po is null) return (false, "Purchase order not found.");
        if (po.Status != "Submitted" && po.Status != "Draft") return (false, "Purchase order cannot be approved from current status.");

        po.Status = "Approved";
        po.ApprovedBy = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : null;
        po.ApprovedAtUtc = _dateTimeProvider.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PurchaseOrderApproved", "PurchaseOrder", po.Id.ToString(), referenceTransaction: po.OrderNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<(bool Succeeded, string Error)> CancelPurchaseOrderAsync(Guid orderId, string reason, CancellationToken cancellationToken = default)
    {
        var po = await _dbContext.PurchaseOrders.FirstOrDefaultAsync(p => p.Id == orderId, cancellationToken);
        if (po is null) return (false, "Purchase order not found.");
        if (po.Status == "Received") return (false, "A fully received purchase order cannot be cancelled.");

        po.Status = "Cancelled";
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PurchaseOrderCancelled", "PurchaseOrder", po.Id.ToString(), reason: reason, referenceTransaction: po.OrderNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<(bool Succeeded, string Error, Guid? ReceiptId)> ReceiveGoodsAsync(
        ReceiveGoodsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Lines.Count == 0)
        {
            return (false, "At least one receiving line is required.", null);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var po = await _dbContext.PurchaseOrders
                .Include(p => p.Lines)
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(p => p.Id == request.PurchaseOrderId, cancellationToken);

            if (po is null) return (false, "Purchase order not found.", null);
            if (po.Status != "Approved" && po.Status != "PartiallyReceived")
            {
                return (false, $"Purchase order '{po.OrderNumber}' must be Approved before receiving goods.", null);
            }

            var now = _dateTimeProvider.UtcNow;
            var receiptSeq = await _dbContext.GoodsReceipts.CountAsync(cancellationToken) + 1;
            var receiptNumber = $"GRN-{now:yyyyMMdd}-{receiptSeq:D4}";

            var receipt = new GoodsReceipt
            {
                ReceiptNumber = receiptNumber,
                PurchaseOrderId = po.Id,
                SupplierId = po.SupplierId,
                BranchId = po.BranchId,
                WarehouseId = po.WarehouseId,
                SupplierInvoiceNumber = request.SupplierInvoiceNumber.Trim(),
                ReceivedAtUtc = now,
                Notes = request.Notes.Trim()
            };

            decimal totalAmount = 0m;
            var actorId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : (Guid?)null;

            foreach (var reqLine in request.Lines)
            {
                if (reqLine.AcceptedQuantity < 0 || reqLine.RejectedQuantity < 0 || reqLine.ReceivedQuantity <= 0)
                {
                    return (false, "Received quantity must be > 0 and accepted/rejected >= 0.", null);
                }

                if (reqLine.AcceptedQuantity + reqLine.RejectedQuantity > reqLine.ReceivedQuantity)
                {
                    return (false, "Accepted + Rejected quantity cannot exceed Received quantity.", null);
                }

                var poLine = po.Lines.FirstOrDefault(l => l.Id == reqLine.PurchaseOrderLineId);
                if (poLine is null)
                {
                    return (false, "Purchase order line mismatch.", null);
                }

                var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == reqLine.ProductId, cancellationToken);
                if (product is null)
                {
                    return (false, "Product not found.", null);
                }

                if (product.TrackBatch && string.IsNullOrWhiteSpace(reqLine.BatchNumber))
                {
                    return (false, $"Batch number is required for '{product.Name}'.", null);
                }

                if (product.TrackExpiry && !reqLine.ExpiryDateUtc.HasValue)
                {
                    return (false, $"Expiry date is required for '{product.Name}'.", null);
                }

                var batchNo = string.IsNullOrWhiteSpace(reqLine.BatchNumber) ? "DEFAULT" : reqLine.BatchNumber.Trim().ToUpperInvariant();

                // Convert purchase units to base stock units
                var baseAcceptedQty = decimal.Round(reqLine.AcceptedQuantity * product.PurchaseToBaseFactor, 4, MidpointRounding.AwayFromZero);

                var lineTotal = decimal.Round(reqLine.AcceptedQuantity * reqLine.UnitCost, 4, MidpointRounding.AwayFromZero) + reqLine.TaxAmount;
                totalAmount += lineTotal;

                receipt.Lines.Add(new GoodsReceiptLine
                {
                    GoodsReceiptId = receipt.Id,
                    PurchaseOrderLineId = poLine.Id,
                    ProductId = product.Id,
                    BatchNumber = batchNo,
                    ExpiryDateUtc = reqLine.ExpiryDateUtc,
                    ReceivedQuantity = reqLine.ReceivedQuantity,
                    AcceptedQuantity = reqLine.AcceptedQuantity,
                    RejectedQuantity = reqLine.RejectedQuantity,
                    UnitCost = reqLine.UnitCost,
                    TaxAmount = reqLine.TaxAmount,
                    LineTotal = lineTotal
                });

                poLine.ReceivedQuantity += reqLine.AcceptedQuantity;

                if (baseAcceptedQty > 0)
                {
                    var batch = await _dbContext.ProductBatches
                        .FirstOrDefaultAsync(b => b.ProductId == product.Id && b.BatchNumber == batchNo, cancellationToken);

                    if (batch is null)
                    {
                        batch = new ProductBatch
                        {
                            ProductId = product.Id,
                            BatchNumber = batchNo,
                            ExpiryDateUtc = reqLine.ExpiryDateUtc,
                            SupplierId = po.SupplierId,
                            UnitCost = reqLine.UnitCost,
                            Status = "Active",
                            ReceivedAtUtc = now
                        };
                        await _dbContext.ProductBatches.AddAsync(batch, cancellationToken);
                    }

                    var balance = await _dbContext.StockBalances
                        .FirstOrDefaultAsync(sb =>
                            sb.WarehouseId == po.WarehouseId &&
                            sb.ProductId == product.Id &&
                            sb.BatchId == batch.Id, cancellationToken);

                    if (balance is null)
                    {
                        balance = new StockBalance
                        {
                            BranchId = po.BranchId,
                            WarehouseId = po.WarehouseId,
                            ProductId = product.Id,
                            BatchId = batch.Id,
                            OnHandQuantity = baseAcceptedQty
                        };
                        await _dbContext.StockBalances.AddAsync(balance, cancellationToken);
                    }
                    else
                    {
                        balance.OnHandQuantity += baseAcceptedQty;
                    }

                    var movement = new StockMovement
                    {
                        BranchId = po.BranchId,
                        WarehouseId = po.WarehouseId,
                        ProductId = product.Id,
                        BatchId = batch.Id,
                        MovementType = "GoodsReceipt",
                        QuantityDelta = baseAcceptedQty,
                        UnitCost = reqLine.UnitCost,
                        ReferenceDocument = receiptNumber,
                        ReferenceId = receipt.Id,
                        Reason = $"Received against {po.OrderNumber}",
                        ActorId = actorId,
                        DeviceName = Environment.MachineName,
                        OccurredAtUtc = now
                    };
                    await _dbContext.StockMovements.AddAsync(movement, cancellationToken);
                }
            }

            receipt.TotalAmount = totalAmount;
            po.Supplier.OutstandingBalance += totalAmount;
            po.Status = po.Lines.All(l => l.ReceivedQuantity >= l.OrderedQuantity) ? "Received" : "PartiallyReceived";

            await _dbContext.GoodsReceipts.AddAsync(receipt, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await _auditService.LogAsync(
                "GoodsReceiptPosted",
                "GoodsReceipt",
                receipt.Id.ToString(),
                referenceTransaction: receiptNumber,
                cancellationToken: cancellationToken);

            return (true, string.Empty, receipt.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return (false, $"Failed to post goods receipt: {ex.Message}", null);
        }
    }

    public async Task<IReadOnlyList<GoodsReceipt>> GetGoodsReceiptsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.GoodsReceipts
            .AsNoTracking()
            .Include(g => g.Supplier)
            .Include(g => g.Lines)
            .OrderByDescending(g => g.ReceivedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
    }
}
