using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IAuditService _auditService;

    public CustomerService(PharmacyDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<Customer>> GetCustomersAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.Code.ToLower().Contains(term) ||
                c.FullName.ToLower().Contains(term) ||
                c.Phone.ToLower().Contains(term));
        }

        return await query.OrderBy(c => c.FullName).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> SaveCustomerAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(customer.FullName))
        {
            return (false, "Customer Full Name is required.");
        }

        if (string.IsNullOrWhiteSpace(customer.Code))
        {
            var seq = await _dbContext.Customers.CountAsync(cancellationToken) + 1;
            customer.Code = $"CUST-{seq:D4}";
        }

        var existing = await _dbContext.Customers.FirstOrDefaultAsync(c => c.Id == customer.Id, cancellationToken);
        if (existing is null)
        {
            await _dbContext.Customers.AddAsync(customer, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync("CustomerCreated", "Customer", customer.Id.ToString(), cancellationToken: cancellationToken);
            return (true, string.Empty);
        }

        existing.FullName = customer.FullName.Trim();
        existing.Phone = customer.Phone.Trim();
        existing.Email = customer.Email.Trim();
        existing.CustomerType = customer.CustomerType;
        existing.Gender = customer.Gender;
        existing.Address = customer.Address.Trim();
        existing.ConsentGiven = customer.ConsentGiven;
        existing.CreditLimit = customer.CreditLimit;
        existing.IsActive = customer.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, string.Empty);
    }
}

public sealed class PrescriptionService : IPrescriptionService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IUserSession _userSession;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;

    public PrescriptionService(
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

    public async Task<IReadOnlyList<Prescription>> GetPrescriptionsAsync(string? statusFilter = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Prescriptions
            .AsNoTracking()
            .Include(p => p.Customer)
            .Include(p => p.Lines).ThenInclude(l => l.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
        {
            query = query.Where(p => p.Status == statusFilter);
        }

        return await query.OrderByDescending(p => p.PrescribedDateUtc).Take(100).ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error, Guid? PrescriptionId)> CreatePrescriptionAsync(
        Prescription prescription,
        CancellationToken cancellationToken = default)
    {
        if (prescription.CustomerId == Guid.Empty || string.IsNullOrWhiteSpace(prescription.PrescriberName))
        {
            return (false, "Patient/Customer and Prescriber Name are required.", null);
        }

        if (prescription.Lines.Count == 0)
        {
            return (false, "At least one prescribed medicine line is required.", null);
        }

        if (string.IsNullOrWhiteSpace(prescription.PrescriptionNumber))
        {
            var seq = await _dbContext.Prescriptions.CountAsync(cancellationToken) + 1;
            prescription.PrescriptionNumber = $"RX-{_dateTimeProvider.UtcNow:yyyyMMdd}-{seq:D4}";
        }

        await _dbContext.Prescriptions.AddAsync(prescription, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PrescriptionCreated", "Prescription", prescription.Id.ToString(), referenceTransaction: prescription.PrescriptionNumber, cancellationToken: cancellationToken);
        return (true, string.Empty, prescription.Id);
    }

    public async Task<(bool Succeeded, string Error)> DispenseLineAsync(
        Guid prescriptionLineId,
        decimal quantity,
        Guid warehouseId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) return (false, "Dispense quantity must be > 0.");

        var line = await _dbContext.PrescriptionLines
            .Include(l => l.Prescription).ThenInclude(p => p.Customer)
            .Include(l => l.Product)
            .FirstOrDefaultAsync(l => l.Id == prescriptionLineId, cancellationToken);

        if (line is null) return (false, "Prescription line not found.");
        if (line.DispensedQuantity + quantity > line.PrescribedQuantity)
        {
            return (false, "Dispensed quantity cannot exceed prescribed quantity.");
        }

        line.DispensedQuantity += quantity;
        var parent = await _dbContext.Prescriptions
            .Include(p => p.Lines)
            .FirstAsync(p => p.Id == line.PrescriptionId, cancellationToken);

        parent.Status = parent.Lines.All(l => l.DispensedQuantity >= l.PrescribedQuantity)
            ? "Dispensed"
            : "PartiallyDispensed";

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("PrescriptionDispensed", "Prescription", parent.Id.ToString(), referenceTransaction: parent.PrescriptionNumber, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<ControlledMedicineRegisterEntry>> GetControlledRegisterAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ControlledMedicineRegisterEntries
            .AsNoTracking()
            .Include(e => e.Product)
            .Include(e => e.Batch)
            .OrderByDescending(e => e.OccurredAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> RecordControlledEntryAsync(
        Guid branchId,
        Guid productId,
        Guid batchId,
        string entryType,
        decimal quantityChange,
        string referenceDocument,
        string patientOrRecipient,
        string prescriberName,
        string notes,
        CancellationToken cancellationToken = default)
    {
        if (productId == Guid.Empty || batchId == Guid.Empty)
        {
            return (false, "Controlled medicine and batch are required.");
        }

        if (quantityChange == 0)
        {
            return (false, "Quantity change cannot be zero.");
        }

        if (string.IsNullOrWhiteSpace(referenceDocument))
        {
            return (false, "Reference / Rx document number is required.");
        }

        var lastBalance = await _dbContext.ControlledMedicineRegisterEntries
            .Where(e => e.BranchId == branchId && e.ProductId == productId && e.BatchId == batchId)
            .OrderByDescending(e => e.OccurredAtUtc)
            .Select(e => e.BalanceAfter)
            .FirstOrDefaultAsync(cancellationToken);

        var newBalance = lastBalance + quantityChange;
        if (newBalance < 0)
        {
            return (false, $"Insufficient controlled register balance ({lastBalance:N2}).");
        }

        var entry = new ControlledMedicineRegisterEntry
        {
            BranchId = branchId,
            ProductId = productId,
            BatchId = batchId,
            EntryType = entryType,
            QuantityChange = quantityChange,
            BalanceAfter = newBalance,
            ReferenceDocument = referenceDocument.Trim(),
            PatientOrRecipient = patientOrRecipient.Trim(),
            PrescriberName = prescriberName.Trim(),
            PharmacistUsername = _userSession.IsAuthenticated ? _userSession.CurrentUser.Username : "Pharmacist",
            Notes = notes.Trim(),
            OccurredAtUtc = _dateTimeProvider.UtcNow
        };

        await _dbContext.ControlledMedicineRegisterEntries.AddAsync(entry, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogAsync("ControlledRegisterEntry", "ControlledMedicineRegisterEntry", entry.Id.ToString(), referenceTransaction: entry.ReferenceDocument, reason: notes, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }
}
