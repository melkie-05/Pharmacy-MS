using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Sale : BaseEntity
    {
        public string InvoiceNumber { get; set; } = string.Empty;
        public Guid ClientTransactionId { get; set; } = Guid.NewGuid();
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid RegisterId { get; set; }
        public Guid? CashShiftId { get; set; }
        public Guid CashierId { get; set; }
        public string CashierName { get; set; } = string.Empty;
        public Guid? CustomerId { get; set; }
        public Customer Customer { get; set; }
        public Guid? PrescriptionId { get; set; }

        public string Status { get; set; } = "Completed";
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal GrandTotal { get; set; }
        public string CurrencyCode { get; set; } = "ETB";
        public DateTime SoldAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<SaleLine> Lines { get; set; } = new List<SaleLine>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public class SaleLine : BaseEntity
    {
        public Guid SaleId { get; set; }
        public Sale Sale { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCost { get; set; }
        public decimal DiscountAmount { get; set; }
        public string TaxCode { get; set; } = string.Empty;
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal LineTotal { get; set; }

        public ICollection<SaleLineBatch> BatchAllocations { get; set; } = new List<SaleLineBatch>();
    }

    public class SaleLineBatch : BaseEntity
    {
        public Guid SaleLineId { get; set; }
        public SaleLine SaleLine { get; set; }
        public Guid BatchId { get; set; }
        public ProductBatch Batch { get; set; }
        public decimal Quantity { get; set; }
    }

    public class Payment : BaseEntity
    {
        public Guid SaleId { get; set; }
        public Sale Sale { get; set; }
        public string PaymentMethod { get; set; } = "Cash";
        public decimal Amount { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string Status { get; set; } = "Settled";
        public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class SaleReturn : BaseEntity
    {
        public string ReturnNumber { get; set; } = string.Empty;
        public Guid OriginalSaleId { get; set; }
        public Sale OriginalSale { get; set; }
        public Guid BranchId { get; set; }
        public Guid WarehouseId { get; set; }
        public decimal RefundAmount { get; set; }
        public string RefundMethod { get; set; } = "Cash";
        public string Reason { get; set; } = string.Empty;
        public string Disposition { get; set; } = "Quarantine";
        public Guid? ApprovedBy { get; set; }
        public DateTime ReturnedAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<SaleReturnLine> Lines { get; set; } = new List<SaleReturnLine>();
    }

    public class SaleReturnLine : BaseEntity
    {
        public Guid SaleReturnId { get; set; }
        public SaleReturn SaleReturn { get; set; }
        public Guid ProductId { get; set; }
        public Guid BatchId { get; set; }
        public decimal Quantity { get; set; }
        public decimal RefundAmount { get; set; }
        public string Disposition { get; set; } = "Quarantine";
    }
}
