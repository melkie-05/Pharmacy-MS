using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class StockCount : BaseEntity
    {
        public string CountNumber { get; set; } = string.Empty;
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public string Status { get; set; } = "Open";
        public bool IsBlindCount { get; set; }
        public string Notes { get; set; } = string.Empty;
        public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? PostedAtUtc { get; set; }

        public ICollection<StockCountLine> Lines { get; set; } = new List<StockCountLine>();
    }

    public class StockCountLine : BaseEntity
    {
        public Guid StockCountId { get; set; }
        public StockCount StockCount { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }
        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }

        public decimal SystemQuantity { get; set; }
        public decimal CountedQuantity { get; set; }
        public decimal VarianceQuantity => CountedQuantity - SystemQuantity;
        public string Reason { get; set; } = string.Empty;
    }
}
