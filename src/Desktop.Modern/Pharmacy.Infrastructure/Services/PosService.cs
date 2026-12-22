using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Pos;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class PosService : IPosService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IUserSession _userSession;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;
    private readonly ISyncService _syncService;

    public PosService(
        PharmacyDbContext dbContext,
        IUserSession userSession,
        IDateTimeProvider dateTimeProvider,
        IAuditService auditService,
        ISyncService syncService)
    {
        _dbContext = dbContext;
        _userSession = userSession;
        _dateTimeProvider = dateTimeProvider;
        _auditService = auditService;
        _syncService = syncService;
    }

    public async Task<IReadOnlyList<PosProductLookupDto>> SearchProductsForPosAsync(
        string query,
        Guid warehouseId,
        CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.UtcNow.Date;
        var q = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.TaxCode)
            .Include(p => p.Barcodes)
            .Where(p => p.Status == "Active");

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(p =>
                p.Sku.ToLower().Contains(term) ||
                p.PrimaryBarcode.ToLower().Contains(term) ||
                p.Name.ToLower().Contains(term) ||
                p.GenericName.ToLower().Contains(term) ||
                p.Barcodes.Any(b => b.Barcode.ToLower().Contains(term)));
        }

        var products = await q.OrderBy(p => p.Name).Take(50).ToListAsync(cancellationToken);
        var productIds = products.Select(p => p.Id).ToList();

        var balances = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Batch)
            .Where(sb =>
                sb.WarehouseId == warehouseId &&
                productIds.Contains(sb.ProductId) &&
                sb.Batch.Status == "Active" &&
                (sb.Batch.ExpiryDateUtc == null || sb.Batch.ExpiryDateUtc.Value.Date > today) &&
                (sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity) > 0)
            .OrderBy(sb => sb.Batch.ExpiryDateUtc ?? DateTime.MaxValue)
            .ThenBy(sb => sb.Batch.ReceivedAtUtc)
            .ToListAsync(cancellationToken);

        return products.Select(p =>
        {
            var eligible = balances.Where(b => b.ProductId == p.Id).ToList();
            var first = eligible.FirstOrDefault();
            return new PosProductLookupDto
            {
                ProductId = p.Id,
                Sku = p.Sku,
                Barcode = p.PrimaryBarcode,
                Name = p.Name,
                GenericName = p.GenericName,
                Strength = p.Strength,
                RetailPrice = p.RetailPrice,
                CostPrice = p.CostPrice,
                TaxCode = p.TaxCode?.Code ?? "EXEMPT",
                TaxRate = p.TaxCode?.Rate ?? 0m,
                IsTaxInclusive = p.TaxCode?.IsInclusive ?? true,
                IsControlled = p.IsControlled,
                PrescriptionClass = p.PrescriptionClass,
                AvailableStock = eligible.Sum(e => e.AvailableQuantity),
                SuggestedBatchId = first?.BatchId,
                SuggestedBatchNumber = first?.Batch.BatchNumber ?? string.Empty,
                SuggestedBatchExpiry = first?.Batch.ExpiryDateUtc
            };
        }).ToList();
    }

    public async Task<CompleteSaleResult> CompleteSaleAsync(
        CompleteSaleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Lines.Count == 0)
        {
            return new CompleteSaleResult { Succeeded = false, Error = "Cart is empty." };
        }

        if (request.Payments.Count == 0)
        {
            return new CompleteSaleResult { Succeeded = false, Error = "At least one payment tender is required." };
        }

        // Idempotency check to prevent duplicate sale posting
        var existingSale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ClientTransactionId == request.ClientTransactionId, cancellationToken);
        if (existingSale is not null)
        {
            return new CompleteSaleResult
            {
                Succeeded = true,
                SaleId = existingSale.Id,
                InvoiceNumber = existingSale.InvoiceNumber,
                GrandTotal = existingSale.GrandTotal,
                ChangeDue = 0m
            };
        }

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var now = _dateTimeProvider.UtcNow;
            var today = now.Date;
            var seq = await _dbContext.Sales.CountAsync(cancellationToken) + 1;
            var invoiceNumber = $"INV-{now:yyyyMMdd}-{seq:D5}";

            var cashierId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : Guid.Empty;
            var cashierName = _userSession.IsAuthenticated ? _userSession.CurrentUser.FullName : "Cashier";

            var sale = new Sale
            {
                InvoiceNumber = invoiceNumber,
                ClientTransactionId = request.ClientTransactionId,
                BranchId = request.BranchId,
                WarehouseId = request.WarehouseId,
                RegisterId = request.RegisterId,
                CashShiftId = request.CashShiftId,
                CashierId = cashierId,
                CashierName = cashierName,
                CustomerId = request.CustomerId,
                PrescriptionId = request.PrescriptionId,
                CurrencyCode = request.CurrencyCode,
                Status = "Completed",
                SoldAtUtc = now
            };

            decimal subtotal = 0m;
            decimal discountTotal = 0m;
            decimal taxTotal = 0m;

            foreach (var lineReq in request.Lines)
            {
                if (lineReq.Quantity <= 0)
                {
                    return new CompleteSaleResult { Succeeded = false, Error = "Line quantity must be greater than zero." };
                }

                var product = await _dbContext.Products
                    .Include(p => p.TaxCode)
                    .FirstOrDefaultAsync(p => p.Id == lineReq.ProductId, cancellationToken);

                if (product is null)
                {
                    return new CompleteSaleResult { Succeeded = false, Error = "Product not found." };
                }

                var baseQtyNeeded = decimal.Round(lineReq.Quantity * product.SaleToBaseFactor, 4, MidpointRounding.AwayFromZero);

                // Fetch eligible batches in FEFO order
                var batchQuery = _dbContext.StockBalances
                    .Include(sb => sb.Batch)
                    .Where(sb =>
                        sb.WarehouseId == request.WarehouseId &&
                        sb.ProductId == product.Id &&
                        sb.Batch.Status == "Active" &&
                        (sb.Batch.ExpiryDateUtc == null || sb.Batch.ExpiryDateUtc.Value.Date > today) &&
                        (sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity) > 0);

                if (lineReq.BatchId.HasValue)
                {
                    var specific = await batchQuery.Where(sb => sb.BatchId == lineReq.BatchId.Value).ToListAsync(cancellationToken);
                    var others = await batchQuery.Where(sb => sb.BatchId != lineReq.BatchId.Value)
                        .OrderBy(sb => sb.Batch.ExpiryDateUtc ?? DateTime.MaxValue)
                        .ToListAsync(cancellationToken);
                    batchQuery = specific.Concat(others).AsQueryable();
                }

                var eligibleBalances = lineReq.BatchId.HasValue
                    ? (await _dbContext.StockBalances
                        .Include(sb => sb.Batch)
                        .Where(sb =>
                            sb.WarehouseId == request.WarehouseId &&
                            sb.ProductId == product.Id &&
                            sb.Batch.Status == "Active" &&
                            (sb.Batch.ExpiryDateUtc == null || sb.Batch.ExpiryDateUtc.Value.Date > today) &&
                            (sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity) > 0)
                        .ToListAsync(cancellationToken))
                        .OrderByDescending(sb => sb.BatchId == lineReq.BatchId.Value)
                        .ThenBy(sb => sb.Batch.ExpiryDateUtc ?? DateTime.MaxValue)
                        .ToList()
                    : await _dbContext.StockBalances
                        .Include(sb => sb.Batch)
                        .Where(sb =>
                            sb.WarehouseId == request.WarehouseId &&
                            sb.ProductId == product.Id &&
                            sb.Batch.Status == "Active" &&
                            (sb.Batch.ExpiryDateUtc == null || sb.Batch.ExpiryDateUtc.Value.Date > today) &&
                            (sb.OnHandQuantity - sb.ReservedQuantity - sb.BlockedQuantity) > 0)
                        .OrderBy(sb => sb.Batch.ExpiryDateUtc ?? DateTime.MaxValue)
                        .ThenBy(sb => sb.Batch.ReceivedAtUtc)
                        .ToListAsync(cancellationToken);

                var totalAvailable = eligibleBalances.Sum(b => b.AvailableQuantity);
                if (totalAvailable < baseQtyNeeded)
                {
                    return new CompleteSaleResult
                    {
                        Succeeded = false,
                        Error = $"Insufficient non-expired stock for '{product.Name}'. Available: {totalAvailable:0.##}, Requested: {baseQtyNeeded:0.##}."
                    };
                }

                var taxRate = product.TaxCode?.Rate ?? 0m;
                var isInclusive = product.TaxCode?.IsInclusive ?? true;
                var grossLine = decimal.Round(lineReq.Quantity * lineReq.UnitPrice, 2, MidpointRounding.AwayFromZero);
                var netAfterDiscount = Math.Max(0m, grossLine - lineReq.DiscountAmount);

                decimal lineTax;
                decimal lineTotal;
                decimal lineSub;
                if (isInclusive && taxRate > 0m)
                {
                    lineTotal = netAfterDiscount;
                    lineSub = decimal.Round(lineTotal / (1m + taxRate), 2, MidpointRounding.AwayFromZero);
                    lineTax = lineTotal - lineSub;
                }
                else
                {
                    lineSub = netAfterDiscount;
                    lineTax = decimal.Round(lineSub * taxRate, 2, MidpointRounding.AwayFromZero);
                    lineTotal = lineSub + lineTax;
                }

                subtotal += lineSub;
                discountTotal += lineReq.DiscountAmount;
                taxTotal += lineTax;

                var saleLine = new SaleLine
                {
                    SaleId = sale.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = lineReq.Quantity,
                    UnitPrice = lineReq.UnitPrice,
                    UnitCost = product.CostPrice,
                    DiscountAmount = lineReq.DiscountAmount,
                    TaxCode = product.TaxCode?.Code ?? "EXEMPT",
                    TaxRate = taxRate,
                    TaxAmount = lineTax,
                    LineTotal = lineTotal
                };

                // Allocate FEFO batches
                var remainingToDeduct = baseQtyNeeded;
                foreach (var bal in eligibleBalances)
                {
                    if (remainingToDeduct <= 0) break;

                    var take = Math.Min(bal.AvailableQuantity, remainingToDeduct);
                    bal.OnHandQuantity -= take;
                    remainingToDeduct -= take;

                    saleLine.BatchAllocations.Add(new SaleLineBatch
                    {
                        SaleLineId = saleLine.Id,
                        BatchId = bal.BatchId,
                        Quantity = take
                    });

                    await _dbContext.StockMovements.AddAsync(new StockMovement
                    {
                        BranchId = request.BranchId,
                        WarehouseId = request.WarehouseId,
                        ProductId = product.Id,
                        BatchId = bal.BatchId,
                        MovementType = "Sale",
                        QuantityDelta = -take,
                        UnitCost = bal.Batch.UnitCost,
                        ReferenceDocument = invoiceNumber,
                        ReferenceId = sale.Id,
                        Reason = "POS Sale",
                        ActorId = cashierId == Guid.Empty ? null : cashierId,
                        DeviceName = Environment.MachineName,
                        OccurredAtUtc = now
                    }, cancellationToken);

                    if (product.IsControlled)
                    {
                        await _dbContext.ControlledMedicineRegisterEntries.AddAsync(new ControlledMedicineRegisterEntry
                        {
                            BranchId = request.BranchId,
                            ProductId = product.Id,
                            BatchId = bal.BatchId,
                            EntryType = "Dispense",
                            QuantityChange = -take,
                            BalanceAfter = bal.OnHandQuantity,
                            ReferenceDocument = invoiceNumber,
                            PharmacistUsername = _userSession.IsAuthenticated ? _userSession.CurrentUser.Username : "System",
                            Notes = "POS Controlled Medicine Dispense",
                            OccurredAtUtc = now
                        }, cancellationToken);
                    }
                }

                sale.Lines.Add(saleLine);
            }

            sale.Subtotal = subtotal;
            sale.DiscountTotal = discountTotal;
            sale.TaxTotal = taxTotal;
            sale.GrandTotal = sale.Lines.Sum(l => l.LineTotal);

            var totalPaid = request.Payments.Sum(p => p.Amount);
            if (totalPaid < sale.GrandTotal)
            {
                return new CompleteSaleResult
                {
                    Succeeded = false,
                    Error = $"Tendered amount ({totalPaid:N2}) is less than grand total ({sale.GrandTotal:N2})."
                };
            }

            foreach (var payReq in request.Payments)
            {
                sale.Payments.Add(new Payment
                {
                    SaleId = sale.Id,
                    PaymentMethod = payReq.PaymentMethod,
                    Amount = payReq.Amount,
                    ReferenceNumber = payReq.ReferenceNumber.Trim(),
                    Status = "Settled",
                    PaidAtUtc = now
                });
            }

            if (request.CashShiftId.HasValue)
            {
                var shift = await _dbContext.CashShifts.FirstOrDefaultAsync(s => s.Id == request.CashShiftId.Value && s.Status == "Open", cancellationToken);
                if (shift is not null)
                {
                    var cashPaid = request.Payments.Where(p => p.PaymentMethod == "Cash").Sum(p => p.Amount);
                    var change = Math.Max(0m, totalPaid - sale.GrandTotal);
                    var netCash = Math.Max(0m, cashPaid - change);
                    var nonCash = Math.Max(0m, sale.GrandTotal - netCash);

                    shift.TotalCashSales += netCash;
                    shift.TotalNonCashSales += nonCash;
                    shift.ExpectedCash = shift.OpeningFloat + shift.TotalCashSales - shift.TotalCashRefunds - shift.TotalExpenses;
                }
            }

            await _dbContext.Sales.AddAsync(sale, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _auditService.LogAsync("SaleCompleted", "Sale", sale.Id.ToString(), referenceTransaction: invoiceNumber, cancellationToken: cancellationToken);
            await _syncService.QueueEventAsync("Sale", sale.Id, "SaleCompleted", new { sale.InvoiceNumber, sale.GrandTotal, sale.SoldAtUtc }, cancellationToken);

            return new CompleteSaleResult
            {
                Succeeded = true,
                SaleId = sale.Id,
                InvoiceNumber = invoiceNumber,
                GrandTotal = sale.GrandTotal,
                ChangeDue = Math.Max(0m, totalPaid - sale.GrandTotal)
            };
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return new CompleteSaleResult { Succeeded = false, Error = $"Sale posting failed: {ex.Message}" };
        }
    }

    public async Task<IReadOnlyList<Sale>> GetSalesAsync(
        string? search = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Payments)
            .Include(s => s.Lines)
            .AsQueryable();

        if (fromUtc.HasValue) query = query.Where(s => s.SoldAtUtc >= fromUtc.Value);
        if (toUtc.HasValue) query = query.Where(s => s.SoldAtUtc <= toUtc.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.InvoiceNumber.ToLower().Contains(term) ||
                s.CashierName.ToLower().Contains(term) ||
                (s.Customer != null && s.Customer.FullName.ToLower().Contains(term)));
        }

        return await query.OrderByDescending(s => s.SoldAtUtc).Take(200).ToListAsync(cancellationToken);
    }

    public async Task<Sale?> GetSaleByIdAsync(Guid saleId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Lines).ThenInclude(l => l.BatchAllocations).ThenInclude(b => b.Batch)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? ReturnId)> ProcessReturnAsync(
        ProcessReturnRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return (false, "Return reason is required.", null);
        }

        if (request.Lines.Count == 0)
        {
            return (false, "At least one return line is required.", null);
        }

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var sale = await _dbContext.Sales
                .Include(s => s.Lines)
                .FirstOrDefaultAsync(s => s.Id == request.OriginalSaleId, cancellationToken);

            if (sale is null) return (false, "Original sale not found.", null);

            var now = _dateTimeProvider.UtcNow;
            var seq = await _dbContext.SaleReturns.CountAsync(cancellationToken) + 1;
            var returnNumber = $"RET-{now:yyyyMMdd}-{seq:D4}";
            var actorId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : (Guid?)null;

            var saleReturn = new SaleReturn
            {
                ReturnNumber = returnNumber,
                OriginalSaleId = sale.Id,
                BranchId = sale.BranchId,
                WarehouseId = sale.WarehouseId,
                RefundMethod = request.RefundMethod,
                Reason = request.Reason.Trim(),
                Disposition = request.Disposition,
                ApprovedBy = actorId,
                ReturnedAtUtc = now
            };

            decimal totalRefund = 0m;
            foreach (var reqLine in request.Lines)
            {
                var origLine = sale.Lines.FirstOrDefault(l => l.ProductId == reqLine.ProductId);
                if (origLine is null || reqLine.Quantity <= 0 || reqLine.Quantity > origLine.Quantity)
                {
                    return (false, "Return quantity exceeds original sold quantity.", null);
                }

                totalRefund += reqLine.RefundAmount;
                saleReturn.Lines.Add(new SaleReturnLine
                {
                    SaleReturnId = saleReturn.Id,
                    ProductId = reqLine.ProductId,
                    BatchId = reqLine.BatchId,
                    Quantity = reqLine.Quantity,
                    RefundAmount = reqLine.RefundAmount,
                    Disposition = request.Disposition
                });

                if (request.Disposition == "Restock")
                {
                    var bal = await _dbContext.StockBalances
                        .FirstOrDefaultAsync(sb =>
                            sb.WarehouseId == sale.WarehouseId &&
                            sb.ProductId == reqLine.ProductId &&
                            sb.BatchId == reqLine.BatchId, cancellationToken);

                    if (bal is not null)
                    {
                        bal.OnHandQuantity += reqLine.Quantity;
                    }
                }

                await _dbContext.StockMovements.AddAsync(new StockMovement
                {
                    BranchId = sale.BranchId,
                    WarehouseId = sale.WarehouseId,
                    ProductId = reqLine.ProductId,
                    BatchId = reqLine.BatchId,
                    MovementType = $"SaleReturn:{request.Disposition}",
                    QuantityDelta = request.Disposition == "Restock" ? reqLine.Quantity : 0m,
                    ReferenceDocument = returnNumber,
                    ReferenceId = saleReturn.Id,
                    Reason = request.Reason.Trim(),
                    ActorId = actorId,
                    DeviceName = Environment.MachineName,
                    OccurredAtUtc = now
                }, cancellationToken);
            }

            saleReturn.RefundAmount = totalRefund;
            if (sale.Status == "Completed")
            {
                sale.Status = "Returned";
            }

            await _dbContext.SaleReturns.AddAsync(saleReturn, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _auditService.LogAsync("SaleReturnPosted", "SaleReturn", saleReturn.Id.ToString(), reason: request.Reason, referenceTransaction: returnNumber, cancellationToken: cancellationToken);
            return (true, string.Empty, saleReturn.Id);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return (false, ex.Message, null);
        }
    }
}
