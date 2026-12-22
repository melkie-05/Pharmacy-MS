using System;
using System.Collections.Generic;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.Services
{
    public sealed class PrintableDocumentModel
    {
        public string DocumentTitle { get; set; } = string.Empty;
        public string DocumentNumber { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "INVOICE";
        public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;

        // Organization Header
        public string OrganizationName { get; set; } = "Merkez Pharmacy PLC";
        public string OrganizationAddress { get; set; } = "Addis Ababa, Ethiopia";
        public string OrganizationPhone { get; set; } = string.Empty;
        public string OrganizationTin { get; set; } = string.Empty;

        // Counterparty (Customer / Supplier)
        public string CounterpartyLabel { get; set; } = "CUSTOMER";
        public string CounterpartyName { get; set; } = "Walk-in Customer";
        public string CounterpartyDetails { get; set; } = string.Empty;

        // Metadata
        public string ReferenceText { get; set; } = string.Empty;
        public string PreparedBy { get; set; } = string.Empty;
        public string ApprovedBy { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;

        // Table
        public IReadOnlyList<PrintableLineItem> Lines { get; set; } = Array.Empty<PrintableLineItem>();

        // Totals
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal GrandTotal { get; set; }
        public string Currency { get; set; } = "ETB";
        public string PaymentSummary { get; set; } = string.Empty;
    }

    public sealed class PrintableLineItem
    {
        public int Index { get; set; }
        public string Description { get; set; } = string.Empty;
        public string UnitOrBatch { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public interface IDocumentPrintService
    {
        void ShowPrintPreview(PrintableDocumentModel model);
        PrintableDocumentModel BuildSaleInvoice(Sale sale, Organization? org);
        PrintableDocumentModel BuildPurchaseOrderDocument(PurchaseOrder po, Organization? org);
        PrintableDocumentModel BuildReportDocument(string title, IReadOnlyList<PrintableLineItem> lines, decimal grandTotal, Organization? org);
    }
}
