using System;
using System.Collections.Generic;

namespace Pharmacy.Contracts.Inventory
{
    public sealed class StockBalanceDto
    {
        public Guid BalanceId { get; set; }
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string GenericName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public Guid BatchId { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDateUtc { get; set; }
        public string BatchStatus { get; set; } = "Active";
        public decimal OnHandQuantity { get; set; }
        public decimal ReservedQuantity { get; set; }
        public decimal BlockedQuantity { get; set; }
        public decimal AvailableQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal ReorderLevel { get; set; }
        public bool IsLowStock => AvailableQuantity <= ReorderLevel;
        public bool IsExpired => ExpiryDateUtc.HasValue && ExpiryDateUtc.Value.Date <= DateTime.UtcNow.Date;
        public int? DaysToExpiry => ExpiryDateUtc.HasValue ? (int?)(ExpiryDateUtc.Value.Date - DateTime.UtcNow.Date).TotalDays : null;
    }

    public sealed class StockMovementDto
    {
        public DateTime OccurredAtUtc { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string BatchNumber { get; set; } = string.Empty;
        public string MovementType { get; set; } = string.Empty;
        public decimal QuantityDelta { get; set; }
        public string ReferenceDocument { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class PostStockAdjustmentRequest
    {
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid ProductId { get; set; }
        public Guid BatchId { get; set; }
        public decimal QuantityDelta { get; set; }
        public string AdjustmentType { get; set; } = "Correction";
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class CreateTransferRequest
    {
        public Guid SourceBranchId { get; set; }
        public Guid SourceWarehouseId { get; set; }
        public Guid DestinationBranchId { get; set; }
        public Guid DestinationWarehouseId { get; set; }
        public string Notes { get; set; } = string.Empty;
        public IReadOnlyList<TransferLineRequest> Lines { get; set; } = Array.Empty<TransferLineRequest>();
    }

    public sealed class TransferLineRequest
    {
        public Guid ProductId { get; set; }
        public Guid BatchId { get; set; }
        public decimal Quantity { get; set; }
    }

    public sealed class CentralInventoryRowDto
    {
        public Guid ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string GenericName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public decimal OnHandQuantity { get; set; }
        public decimal AvailableQuantity { get; set; }
        public decimal ReorderLevel { get; set; }
        public decimal ValuationEtb { get; set; }
        public int NearExpiryCount { get; set; }
        public int ExpiredCount { get; set; }
        public string StockHealth => AvailableQuantity <= 0 ? "Stock-Out" : AvailableQuantity <= ReorderLevel ? "Low Stock" : "Healthy";
    }
}
