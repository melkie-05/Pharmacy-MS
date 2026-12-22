using System;
using System.Collections.Generic;

namespace Pharmacy.Contracts.Pos
{
    public sealed class PosProductLookupDto
    {
        public Guid ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string GenericName { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;
        public decimal RetailPrice { get; set; }
        public decimal CostPrice { get; set; }
        public string TaxCode { get; set; } = string.Empty;
        public decimal TaxRate { get; set; }
        public bool IsTaxInclusive { get; set; }
        public bool IsControlled { get; set; }
        public string PrescriptionClass { get; set; } = "OTC";
        public decimal AvailableStock { get; set; }
        public Guid? SuggestedBatchId { get; set; }
        public string SuggestedBatchNumber { get; set; } = string.Empty;
        public DateTime? SuggestedBatchExpiry { get; set; }
    }

    public sealed class CompleteSaleRequest
    {
        public Guid ClientTransactionId { get; set; } = Guid.NewGuid();
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid RegisterId { get; set; }
        public Guid? CashShiftId { get; set; }
        public Guid? CustomerId { get; set; }
        public Guid? PrescriptionId { get; set; }
        public string CurrencyCode { get; set; } = "ETB";
        public IReadOnlyList<SaleLineRequest> Lines { get; set; } = Array.Empty<SaleLineRequest>();
        public IReadOnlyList<SalePaymentRequest> Payments { get; set; } = Array.Empty<SalePaymentRequest>();
    }

    public sealed class SaleLineRequest
    {
        public Guid ProductId { get; set; }
        public Guid? BatchId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountAmount { get; set; }
    }

    public sealed class SalePaymentRequest
    {
        public string PaymentMethod { get; set; } = "Cash";
        public decimal Amount { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
    }

    public sealed class CompleteSaleResult
    {
        public bool Succeeded { get; set; }
        public string Error { get; set; } = string.Empty;
        public Guid? SaleId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal GrandTotal { get; set; }
        public decimal ChangeDue { get; set; }
    }

    public sealed class ProcessReturnRequest
    {
        public Guid OriginalSaleId { get; set; }
        public string RefundMethod { get; set; } = "Cash";
        public string Reason { get; set; } = string.Empty;
        public string Disposition { get; set; } = "Quarantine";
        public IReadOnlyList<ReturnLineRequest> Lines { get; set; } = Array.Empty<ReturnLineRequest>();
    }

    public sealed class ReturnLineRequest
    {
        public Guid ProductId { get; set; }
        public Guid BatchId { get; set; }
        public decimal Quantity { get; set; }
        public decimal RefundAmount { get; set; }
    }

    public sealed class DashboardSummaryDto
    {
        public decimal TodaySales { get; set; }
        public decimal TodayGrossMarginEstimate { get; set; }
        public int TodayTransactionCount { get; set; }
        public int LowStockCount { get; set; }
        public int NearExpiryCount { get; set; }
        public int ExpiredStockCount { get; set; }
        public decimal ActiveShiftExpectedCash { get; set; }
        public string ActiveShiftStatus { get; set; } = "Closed";
        public int PendingSyncCount { get; set; }
        public int UnreadNotificationsCount { get; set; }
    }
}
