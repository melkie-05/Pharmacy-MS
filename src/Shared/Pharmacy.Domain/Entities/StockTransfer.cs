using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class StockTransfer : BaseEntity
    {
        public string TransferNumber { get; set; } = string.Empty;
        public Guid SourceBranchId { get; set; }
        public Guid SourceWarehouseId { get; set; }
        public Guid DestinationBranchId { get; set; }
        public Guid DestinationWarehouseId { get; set; }
        public string Status { get; set; } = "Requested";
        public string Notes { get; set; } = string.Empty;
        public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? DispatchedAtUtc { get; set; }
        public DateTime? ReceivedAtUtc { get; set; }

        public ICollection<StockTransferLine> Lines { get; set; } = new List<StockTransferLine>();
    }

    public class StockTransferLine : BaseEntity
    {
        public Guid StockTransferId { get; set; }
        public StockTransfer StockTransfer { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }
        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }

        public decimal RequestedQuantity { get; set; }
        public decimal DispatchedQuantity { get; set; }
        public decimal ReceivedQuantity { get; set; }
    }
}
