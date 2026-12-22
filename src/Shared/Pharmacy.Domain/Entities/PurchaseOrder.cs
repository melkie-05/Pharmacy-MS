using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class PurchaseOrder : BaseEntity
    {
        public string OrderNumber { get; set; } = string.Empty;
        public Guid SupplierId { get; set; }
        public Supplier Supplier { get; set; }

        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public DateTime OrderDateUtc { get; set; } = DateTime.UtcNow;
        public DateTime? ExpectedDateUtc { get; set; }
        public string Status { get; set; } = "Draft";
        public decimal Subtotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal GrandTotal { get; set; }
        public string Notes { get; set; } = string.Empty;
        public Guid? ApprovedBy { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }

        public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
        public ICollection<GoodsReceipt> GoodsReceipts { get; set; } = new List<GoodsReceipt>();
    }
}
