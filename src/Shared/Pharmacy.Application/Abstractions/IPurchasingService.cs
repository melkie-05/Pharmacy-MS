using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Contracts.Purchasing;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface IPurchasingService
    {
        Task<IReadOnlyList<PurchaseOrderSummaryDto>> GetPurchaseOrdersAsync(
            string statusFilter = null,
            string search = null,
            CancellationToken cancellationToken = default);

        Task<PurchaseOrder> GetPurchaseOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error, Guid? OrderId)> CreatePurchaseOrderAsync(
            CreatePurchaseOrderRequest request,
            CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error)> SubmitPurchaseOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> ApprovePurchaseOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> CancelPurchaseOrderAsync(Guid orderId, string reason, CancellationToken cancellationToken = default);

        Task<(bool Succeeded, string Error, Guid? ReceiptId)> ReceiveGoodsAsync(
            ReceiveGoodsRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<GoodsReceipt>> GetGoodsReceiptsAsync(CancellationToken cancellationToken = default);
    }
}
