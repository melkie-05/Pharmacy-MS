using Pharmacy.Desktop.Services;
using Pharmacy.Desktop.Views;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Desktop.Services;

public sealed class DocumentPrintService : IDocumentPrintService
{
    public void ShowPrintPreview(PrintableDocumentModel model)
    {
        var win = new DocumentPrintPreviewWindow(model)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        win.ShowDialog();
    }

    public PrintableDocumentModel BuildSaleInvoice(Sale sale, Organization? org)
    {
        var lines = sale.Lines.Select((l, idx) => new PrintableLineItem
        {
            Index = idx + 1,
            Description = l.ProductName,
            UnitOrBatch = l.TaxCode,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.LineTotal
        }).ToList();

        return new PrintableDocumentModel
        {
            DocumentTitle = "Official Sales Invoice",
            DocumentNumber = sale.InvoiceNumber,
            DocumentType = "SALES INVOICE",
            IssuedAtUtc = sale.SoldAtUtc,
            OrganizationName = org?.TradeName ?? "Merkez Pharmacy",
            OrganizationAddress = org?.Address ?? "Addis Ababa, Ethiopia",
            OrganizationPhone = org?.Phone ?? string.Empty,
            OrganizationTin = org?.Tin ?? string.Empty,
            CounterpartyLabel = "CUSTOMER / PATIENT",
            CounterpartyName = sale.Customer?.FullName ?? "Walk-in Customer",
            CounterpartyDetails = sale.Customer?.Phone ?? string.Empty,
            PreparedBy = sale.CashierName,
            ApprovedBy = "Pharmacy Cashier",
            PaymentSummary = string.Join(", ", sale.Payments.Select(p => $"{p.PaymentMethod}: {p.Amount:N2} {sale.CurrencyCode}")),
            Lines = lines,
            Subtotal = sale.Subtotal,
            DiscountTotal = sale.DiscountTotal,
            TaxTotal = sale.TaxTotal,
            GrandTotal = sale.GrandTotal,
            Currency = sale.CurrencyCode
        };
    }

    public PrintableDocumentModel BuildPurchaseOrderDocument(PurchaseOrder po, Organization? org)
    {
        var lines = po.Lines.Select((l, idx) => new PrintableLineItem
        {
            Index = idx + 1,
            Description = l.Product?.Name ?? "Product",
            UnitOrBatch = l.Product?.Sku ?? string.Empty,
            Quantity = l.OrderedQuantity,
            UnitPrice = l.UnitCost,
            LineTotal = l.LineTotal
        }).ToList();

        return new PrintableDocumentModel
        {
            DocumentTitle = "Official Purchase Order",
            DocumentNumber = po.OrderNumber,
            DocumentType = "PURCHASE ORDER",
            IssuedAtUtc = po.OrderDateUtc,
            OrganizationName = org?.TradeName ?? "Merkez Pharmacy",
            OrganizationAddress = org?.Address ?? "Addis Ababa, Ethiopia",
            OrganizationPhone = org?.Phone ?? string.Empty,
            OrganizationTin = org?.Tin ?? string.Empty,
            CounterpartyLabel = "VENDOR / SUPPLIER",
            CounterpartyName = po.Supplier?.Name ?? "Supplier",
            CounterpartyDetails = $"Phone: {po.Supplier?.Phone}  |  TIN: {po.Supplier?.Tin}",
            PreparedBy = "Purchasing Officer",
            ApprovedBy = po.Status == "Approved" || po.Status == "Received" ? "Approved" : "Pending Approval",
            Lines = lines,
            Subtotal = po.Subtotal,
            TaxTotal = po.TaxTotal,
            GrandTotal = po.GrandTotal,
            Currency = org?.DefaultCurrency ?? "ETB"
        };
    }

    public PrintableDocumentModel BuildReportDocument(string title, IReadOnlyList<PrintableLineItem> lines, decimal grandTotal, Organization? org)
    {
        return new PrintableDocumentModel
        {
            DocumentTitle = title,
            DocumentNumber = $"RPT-{DateTime.UtcNow:yyyyMMdd-HHmm}",
            DocumentType = title.ToUpperInvariant(),
            IssuedAtUtc = DateTime.UtcNow,
            OrganizationName = org?.TradeName ?? "Merkez Pharmacy",
            OrganizationAddress = org?.Address ?? "Addis Ababa, Ethiopia",
            OrganizationPhone = org?.Phone ?? string.Empty,
            OrganizationTin = org?.Tin ?? string.Empty,
            CounterpartyLabel = "REPORT SCOPE",
            CounterpartyName = "All Authorized Records",
            PreparedBy = "System Report",
            ApprovedBy = "Pharmacy Manager",
            Lines = lines,
            Subtotal = grandTotal,
            GrandTotal = grandTotal,
            Currency = org?.DefaultCurrency ?? "ETB"
        };
    }
}
