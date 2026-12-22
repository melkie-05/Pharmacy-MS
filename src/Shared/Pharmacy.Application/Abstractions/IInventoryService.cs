using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface IInventoryService
    {
        Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(
            Guid? warehouseId = null,
            string search = null,
            string expiryFilter = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StockBalanceDto>> GetFefoEligibleBatchesAsync(
            Guid productId,
            Guid? warehouseId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StockMovementDto>> GetStockMovementsAsync(
            Guid? productId = null,
            int maxRows = 200,
            CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error)> UpdateBatchStatusAsync(
            Guid batchId,
            string newStatus,
            string reason,
            CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error, int QuarantinedCount)> BulkQuarantineExpiredBatchesAsync(
            CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error)> ProcessBatchDispositionAsync(
            Guid batchId,
            string actionType,
            string reason,
            string certificateNumber,
            string witnessName,
            string disposalMethod,
            string notes,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CentralInventoryRowDto>> GetCentralInventoryMatrixAsync(
            string search = null,
            CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error)> PostAdjustmentAsync(
            PostStockAdjustmentRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StockCount>> GetStockCountsAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error, Guid? CountId)> CreateStockCountAsync(
            Guid branchId,
            Guid warehouseId,
            bool isBlind,
            string notes,
            CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> PostStockCountAsync(
            Guid countId,
            IReadOnlyDictionary<Guid, decimal> countedByLineId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<StockTransfer>> GetTransfersAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error, Guid? TransferId)> CreateTransferAsync(
            CreateTransferRequest request,
            CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> DispatchTransferAsync(Guid transferId, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> ReceiveTransferAsync(Guid transferId, CancellationToken cancellationToken = default);
    }
}
