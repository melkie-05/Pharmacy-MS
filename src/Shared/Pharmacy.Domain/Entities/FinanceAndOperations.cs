using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class CashShift : BaseEntity
    {
        public string ShiftNumber { get; set; } = string.Empty;
        public Guid BranchId { get; set; }
        public Guid RegisterId { get; set; }
        public Guid CashierId { get; set; }
        public string CashierName { get; set; } = string.Empty;
        public DateTime OpenedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? ClosedAtUtc { get; set; }
        public string Status { get; set; } = "Open";

        public decimal OpeningFloat { get; set; }
        public decimal TotalCashSales { get; set; }
        public decimal TotalNonCashSales { get; set; }
        public decimal TotalCashRefunds { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal ExpectedCash { get; set; }
        public decimal CountedCash { get; set; }
        public decimal Variance { get; set; }
        public string ClosingNotes { get; set; } = string.Empty;
    }

    public class Expense : BaseEntity
    {
        public string ExpenseNumber { get; set; } = string.Empty;
        public Guid BranchId { get; set; }
        public Guid? CashShiftId { get; set; }
        public string Category { get; set; } = "General";
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = "Cash";
        public DateTime ExpenseDateUtc { get; set; } = DateTime.UtcNow;
    }

    public class ControlledMedicineRegisterEntry : BaseEntity
    {
        public Guid BranchId { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }
        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }
        public string EntryType { get; set; } = string.Empty;
        public decimal QuantityChange { get; set; }
        public decimal BalanceAfter { get; set; }
        public string ReferenceDocument { get; set; } = string.Empty;
        public string PatientOrRecipient { get; set; } = string.Empty;
        public string PrescriberName { get; set; } = string.Empty;
        public string PharmacistUsername { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class AppNotification : BaseEntity
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = "Info";
        public string Category { get; set; } = "System";
        public bool IsRead { get; set; }
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class BackupHistory : BaseEntity
    {
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public string Status { get; set; } = "Completed";
        public bool IntegrityVerified { get; set; }
        public string Notes { get; set; } = string.Empty;
        public DateTime CreatedBackupAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class SyncOutboxEvent : BaseEntity
    {
        public string DeviceCode { get; set; } = string.Empty;
        public string AggregateType { get; set; } = string.Empty;
        public Guid AggregateId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = string.Empty;
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
        public string Status { get; set; } = "Pending";
        public int RetryCount { get; set; }
        public string LastError { get; set; } = string.Empty;
    }
}
