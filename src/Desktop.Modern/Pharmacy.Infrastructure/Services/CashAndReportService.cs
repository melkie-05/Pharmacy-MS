using System.Text;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Pos;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class CashService : ICashService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IUserSession _userSession;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;

    public CashService(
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

    public async Task<CashShift?> GetActiveShiftAsync(Guid registerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.CashShifts
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.RegisterId == registerId && s.Status == "Open", cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? ShiftId)> OpenShiftAsync(
        Guid branchId,
        Guid registerId,
        decimal openingFloat,
        CancellationToken cancellationToken = default)
    {
        if (openingFloat < 0) return (false, "Opening float cannot be negative.", null);

        var existingOpen = await _dbContext.CashShifts.AnyAsync(s => s.RegisterId == registerId && s.Status == "Open", cancellationToken);
        if (existingOpen) return (false, "An open shift already exists for this register.", null);

        var now = _dateTimeProvider.UtcNow;
        var seq = await _dbContext.CashShifts.CountAsync(cancellationToken) + 1;
        var shift = new CashShift
        {
            ShiftNumber = $"SHF-{now:yyyyMMdd}-{seq:D4}",
            BranchId = branchId,
            RegisterId = registerId,
            CashierId = _userSession.IsAuthenticated ? _userSession.CurrentUser.UserId : Guid.Empty,
            CashierName = _userSession.IsAuthenticated ? _userSession.CurrentUser.FullName : "Cashier",
            OpenedAtUtc = now,
            Status = "Open",
            OpeningFloat = openingFloat,
            ExpectedCash = openingFloat
        };

        await _dbContext.CashShifts.AddAsync(shift, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("CashShiftOpened", "CashShift", shift.Id.ToString(), referenceTransaction: shift.ShiftNumber, cancellationToken: cancellationToken);
        return (true, string.Empty, shift.Id);
    }

    public async Task<(bool Succeeded, string Error)> CloseShiftAsync(
        Guid shiftId,
        decimal countedCash,
        string notes,
        CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.CashShifts.FirstOrDefaultAsync(s => s.Id == shiftId && s.Status == "Open", cancellationToken);
        if (shift is null) return (false, "Open cash shift not found.");

        shift.ExpectedCash = shift.OpeningFloat + shift.TotalCashSales - shift.TotalCashRefunds - shift.TotalExpenses;
        shift.CountedCash = countedCash;
        shift.Variance = countedCash - shift.ExpectedCash;
        shift.ClosingNotes = notes.Trim();
        shift.ClosedAtUtc = _dateTimeProvider.UtcNow;
        shift.Status = "Closed";

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("CashShiftClosed", "CashShift", shift.Id.ToString(), reason: $"Variance: {shift.Variance:N2}", referenceTransaction: shift.ShiftNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<CashShift>> GetShiftHistoryAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.CashShifts.AsNoTracking().OrderByDescending(s => s.OpenedAtUtc).Take(50).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Expense>> GetExpensesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Expenses.AsNoTracking().OrderByDescending(e => e.ExpenseDateUtc).Take(100).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> RecordExpenseAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        if (expense.Amount <= 0 || string.IsNullOrWhiteSpace(expense.Description))
        {
            return (false, "Expense description and positive amount are required.");
        }

        var now = _dateTimeProvider.UtcNow;
        var seq = await _dbContext.Expenses.CountAsync(cancellationToken) + 1;
        expense.ExpenseNumber = $"EXP-{now:yyyyMMdd}-{seq:D4}";
        expense.ExpenseDateUtc = now;

        if (expense.CashShiftId.HasValue && expense.PaymentMethod == "Cash")
        {
            var shift = await _dbContext.CashShifts.FirstOrDefaultAsync(s => s.Id == expense.CashShiftId.Value && s.Status == "Open", cancellationToken);
            if (shift is not null)
            {
                shift.TotalExpenses += expense.Amount;
                shift.ExpectedCash = shift.OpeningFloat + shift.TotalCashSales - shift.TotalCashRefunds - shift.TotalExpenses;
            }
        }

        await _dbContext.Expenses.AddAsync(expense, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("ExpenseRecorded", "Expense", expense.Id.ToString(), referenceTransaction: expense.ExpenseNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }
}

public sealed class ReportService : IReportService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ReportService(PharmacyDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(
        Guid warehouseId,
        Guid registerId,
        CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        var todaySales = await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Where(s => s.SoldAtUtc >= today && s.SoldAtUtc < tomorrow && s.Status == "Completed")
            .ToListAsync(cancellationToken);

        var salesTotal = todaySales.Sum(s => s.GrandTotal);
        var cogsTotal = todaySales.SelectMany(s => s.Lines).Sum(l => l.Quantity * l.UnitCost);

        var balances = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product)
            .Include(sb => sb.Batch)
            .Where(sb => warehouseId == Guid.Empty || sb.WarehouseId == warehouseId)
            .ToListAsync(cancellationToken);

        var activeShift = await _dbContext.CashShifts
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.RegisterId == registerId && s.Status == "Open", cancellationToken);

        var pendingSync = await _dbContext.SyncOutboxEvents.CountAsync(e => e.Status == "Pending", cancellationToken);
        var unreadNotifs = await _dbContext.AppNotifications.CountAsync(n => !n.IsRead, cancellationToken);

        return new DashboardSummaryDto
        {
            TodaySales = salesTotal,
            TodayGrossMarginEstimate = Math.Max(0m, salesTotal - cogsTotal),
            TodayTransactionCount = todaySales.Count,
            LowStockCount = balances.Count(b => b.AvailableQuantity <= b.Product.ReorderLevel),
            NearExpiryCount = balances.Count(b => b.Batch.ExpiryDateUtc.HasValue && b.Batch.ExpiryDateUtc.Value.Date > today && b.Batch.ExpiryDateUtc.Value.Date <= today.AddDays(30)),
            ExpiredStockCount = balances.Count(b => b.Batch.ExpiryDateUtc.HasValue && b.Batch.ExpiryDateUtc.Value.Date <= today && b.OnHandQuantity > 0),
            ActiveShiftExpectedCash = activeShift?.ExpectedCash ?? 0m,
            ActiveShiftStatus = activeShift?.Status ?? "Closed",
            PendingSyncCount = pendingSync,
            UnreadNotificationsCount = unreadNotifs
        };
    }

    public async Task<string> ExportSalesCsvAsync(DateTime fromUtc, DateTime toUtc, string outputPath, CancellationToken cancellationToken = default)
    {
        var sales = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.SoldAtUtc >= fromUtc && s.SoldAtUtc <= toUtc)
            .OrderByDescending(s => s.SoldAtUtc)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("InvoiceNumber,SoldAtUtc,Cashier,Status,Subtotal,Discount,Tax,GrandTotal,Currency");
        foreach (var s in sales)
        {
            sb.AppendLine($"\"{s.InvoiceNumber}\",\"{s.SoldAtUtc:O}\",\"{s.CashierName}\",\"{s.Status}\",{s.Subtotal:0.00},{s.DiscountTotal:0.00},{s.TaxTotal:0.00},{s.GrandTotal:0.00},\"{s.CurrencyCode}\"");
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString(), cancellationToken);
        return outputPath;
    }

    public async Task<string> ExportInventoryCsvAsync(string outputPath, CancellationToken cancellationToken = default)
    {
        var balances = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(b => b.Product)
            .Include(b => b.Batch)
            .OrderBy(b => b.Product.Name)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("SKU,ProductName,BatchNumber,ExpiryDateUtc,OnHand,Available,UnitCost,Status");
        foreach (var b in balances)
        {
            sb.AppendLine($"\"{b.Product.Sku}\",\"{b.Product.Name}\",\"{b.Batch.BatchNumber}\",\"{b.Batch.ExpiryDateUtc:yyyy-MM-dd}\",{b.OnHandQuantity:0.00},{b.AvailableQuantity:0.00},{b.Batch.UnitCost:0.00},\"{b.Batch.Status}\"");
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString(), cancellationToken);
        return outputPath;
    }
}
