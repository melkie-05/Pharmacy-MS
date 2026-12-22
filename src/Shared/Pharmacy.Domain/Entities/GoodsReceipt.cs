using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class GoodsReceipt : BaseEntity
    {
        public string ReceiptNumber { get; set; } = string.Empty;
        public Guid? PurchaseOrderId { get; set; }
        public PurchaseOrder PurchaseOrder { get; set; }

        public Guid SupplierId { get; set; }
        public Supplier Supplier { get; set; }

        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public string SupplierInvoiceNumber { get; set; } = string.Empty;
        public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
        public decimal TotalAmount { get; set; }
        public string Notes { get; set; } = string.Empty;

        public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
    }
}
