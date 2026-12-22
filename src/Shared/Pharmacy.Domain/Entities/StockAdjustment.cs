using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class StockAdjustment : BaseEntity
    {
        public string AdjustmentNumber { get; set; } = string.Empty;
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }
        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }

        public decimal QuantityDelta { get; set; }
        public string AdjustmentType { get; set; } = "Correction";
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Posted";
        public Guid? ApprovedBy { get; set; }
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    }
}
