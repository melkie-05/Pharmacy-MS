using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Contracts.Pos;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface IPosService
    {
        Task<IReadOnlyList<PosProductLookupDto>> SearchProductsForPosAsync(
            string query,
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task<CompleteSaleResult> CompleteSaleAsync(
            CompleteSaleRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Sale>> GetSalesAsync(
            string search = null,
            DateTime? fromUtc = null,
            DateTime? toUtc = null,
            CancellationToken cancellationToken = default);

        Task<Sale> GetSaleByIdAsync(Guid saleId, CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error, Guid? ReturnId)> ProcessReturnAsync(
            ProcessReturnRequest request,
            CancellationToken cancellationToken = default);
    }

    public interface ICustomerService
    {
        Task<IReadOnlyList<Customer>> GetCustomersAsync(string search = null, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveCustomerAsync(Customer customer, CancellationToken cancellationToken = default);
    }

    public interface IPrescriptionService
    {
        Task<IReadOnlyList<Prescription>> GetPrescriptionsAsync(string statusFilter = null, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error, Guid? PrescriptionId)> CreatePrescriptionAsync(Prescription prescription, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> DispenseLineAsync(Guid prescriptionLineId, decimal quantity, Guid warehouseId, Guid branchId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ControlledMedicineRegisterEntry>> GetControlledRegisterAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> RecordControlledEntryAsync(
            Guid branchId,
            Guid productId,
            Guid batchId,
            string entryType,
            decimal quantityChange,
            string referenceDocument,
            string patientOrRecipient,
            string prescriberName,
            string notes,
            CancellationToken cancellationToken = default);
    }

    public interface ICashService
    {
        Task<CashShift> GetActiveShiftAsync(Guid registerId, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error, Guid? ShiftId)> OpenShiftAsync(Guid branchId, Guid registerId, decimal openingFloat, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> CloseShiftAsync(Guid shiftId, decimal countedCash, string notes, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CashShift>> GetShiftHistoryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Expense>> GetExpensesAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> RecordExpenseAsync(Expense expense, CancellationToken cancellationToken = default);
    }

    public interface IReportService
    {
        Task<DashboardSummaryDto> GetDashboardSummaryAsync(Guid warehouseId, Guid registerId, CancellationToken cancellationToken = default);
        Task<string> ExportSalesCsvAsync(DateTime fromUtc, DateTime toUtc, string outputPath, CancellationToken cancellationToken = default);
        Task<string> ExportInventoryCsvAsync(string outputPath, CancellationToken cancellationToken = default);
    }

    public interface IBackupService
    {
        Task<(bool Succeeded, string Error, BackupHistory Entry)> CreateBackupAsync(string destinationFolder = null, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<BackupHistory>> GetBackupHistoryAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> VerifyBackupIntegrityAsync(string filePath, CancellationToken cancellationToken = default);
    }

    public interface INotificationService
    {
        Task<IReadOnlyList<AppNotification>> GetNotificationsAsync(CancellationToken cancellationToken = default);
        Task GenerateOperationalAlertsAsync(CancellationToken cancellationToken = default);
        Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default);
    }

    public interface ISyncService
    {
        Task<IReadOnlyList<SyncOutboxEvent>> GetOutboxEventsAsync(CancellationToken cancellationToken = default);
        Task QueueEventAsync(string aggregateType, Guid aggregateId, string eventType, object payload, CancellationToken cancellationToken = default);
    }
}
