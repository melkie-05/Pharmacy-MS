using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    /// <summary>
    /// Immutable append-only stock movement ledger entry.
    /// </summary>
    public class StockMovement : BaseEntity
    {
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }

        public string MovementType { get; set; } = string.Empty;
        public decimal QuantityDelta { get; set; }
        public decimal UnitCost { get; set; }
        public string ReferenceDocument { get; set; } = string.Empty;
        public Guid? ReferenceId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public Guid? ActorId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    }
}
