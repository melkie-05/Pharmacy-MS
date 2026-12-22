using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class StockBalance : BaseEntity
    {
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }

        public decimal OnHandQuantity { get; set; }
        public decimal ReservedQuantity { get; set; }
        public decimal BlockedQuantity { get; set; }

        public decimal AvailableQuantity => OnHandQuantity - ReservedQuantity - BlockedQuantity;
    }
}
