using System;
using System.Collections.Generic;

namespace Pharmacy.Contracts.Purchasing
{
    public sealed class CreatePurchaseOrderRequest
    {
        public Guid SupplierId { get; set; }
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public DateTime? ExpectedDateUtc { get; set; }
        public string Notes { get; set; } = string.Empty;
        public IReadOnlyList<PurchaseOrderLineRequest> Lines { get; set; } = Array.Empty<PurchaseOrderLineRequest>();
    }

    public sealed class PurchaseOrderLineRequest
    {
        public Guid ProductId { get; set; }
        public decimal OrderedQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TaxRate { get; set; }
    }

    public sealed class PurchaseOrderSummaryDto
    {
        public Guid Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public Guid SupplierId { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public Guid WarehouseId { get; set; }
        public DateTime OrderDateUtc { get; set; }
        public DateTime? ExpectedDateUtc { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal GrandTotal { get; set; }
        public int LineCount { get; set; }
    }

    public sealed class ReceiveGoodsRequest
    {
        public Guid PurchaseOrderId { get; set; }
        public string SupplierInvoiceNumber { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public IReadOnlyList<ReceiveGoodsLineRequest> Lines { get; set; } = Array.Empty<ReceiveGoodsLineRequest>();
    }

    public sealed class ReceiveGoodsLineRequest
    {
        public Guid PurchaseOrderLineId { get; set; }
        public Guid ProductId { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDateUtc { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public decimal AcceptedQuantity { get; set; }
        public decimal RejectedQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TaxAmount { get; set; }
    }
}
