using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Win32;
using Pharmacy.Desktop.Services;

namespace Pharmacy.Desktop.Views;

public partial class DocumentPrintPreviewWindow : Window
{
    private readonly PrintableDocumentModel _model;
    private readonly FlowDocument _flowDoc;
    private string? _lastExportedPath;

    public DocumentPrintPreviewWindow(PrintableDocumentModel model)
    {
        InitializeComponent();
        _model = model;
        HeaderTitleText.Text = model.DocumentTitle;
        HeaderNumberText.Text = model.DocumentNumber;

        _flowDoc = BuildFlowDocument(model);
        DocViewer.Document = _flowDoc;
    }

    private static FlowDocument BuildFlowDocument(PrintableDocumentModel m)
    {
        var doc = new FlowDocument
        {
            PagePadding = new Thickness(10),
            PageWidth = 740,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            ColumnWidth = 740
        };

        // Header Grid (Org left, Document Type & Date right)
        var headerTable = new Table { CellSpacing = 0 };
        headerTable.Columns.Add(new TableColumn { Width = new GridLength(420) });
        headerTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
        var headerGroup = new TableRowGroup();
        var headerRow = new TableRow();

        var orgCell = new TableCell();
        orgCell.Blocks.Add(new Paragraph(new Run(m.OrganizationName) { FontSize = 16, FontWeight = FontWeights.Bold }) { Margin = new Thickness(0, 0, 0, 2) });
        if (!string.IsNullOrWhiteSpace(m.OrganizationAddress))
            orgCell.Blocks.Add(new Paragraph(new Run(m.OrganizationAddress) { FontSize = 11, Foreground = Brushes.DimGray }) { Margin = new Thickness(0) });
        if (!string.IsNullOrWhiteSpace(m.OrganizationPhone))
            orgCell.Blocks.Add(new Paragraph(new Run($"Phone: {m.OrganizationPhone}") { FontSize = 11, Foreground = Brushes.DimGray }) { Margin = new Thickness(0) });
        if (!string.IsNullOrWhiteSpace(m.OrganizationTin))
            orgCell.Blocks.Add(new Paragraph(new Run($"TIN: {m.OrganizationTin}") { FontSize = 11, Foreground = Brushes.DimGray }) { Margin = new Thickness(0) });

        var docCell = new TableCell { TextAlignment = TextAlignment.Right };
        docCell.Blocks.Add(new Paragraph(new Run(m.DocumentType) { FontSize = 20, FontWeight = FontWeights.Bold }) { Margin = new Thickness(0, 0, 0, 4) });
        docCell.Blocks.Add(new Paragraph(new Run($"DATE: {m.IssuedAtUtc:dd/MM/yyyy HH:mm} UTC") { FontSize = 11 }) { Margin = new Thickness(0) });
        docCell.Blocks.Add(new Paragraph(new Run($"DOC #: {m.DocumentNumber}") { FontSize = 11, FontWeight = FontWeights.SemiBold }) { Margin = new Thickness(0) });

        headerRow.Cells.Add(orgCell);
        headerRow.Cells.Add(docCell);
        headerGroup.Rows.Add(headerRow);
        headerTable.RowGroups.Add(headerGroup);
        doc.Blocks.Add(headerTable);

        // Divider
        doc.Blocks.Add(new Paragraph(new Run(new string('─', 88))) { Foreground = Brushes.Black, Margin = new Thickness(0, 6, 0, 10) });

        // Counterparty Box
        var partyTable = new Table
        {
            CellSpacing = 0,
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, 14)
        };
        partyTable.Columns.Add(new TableColumn { Width = new GridLength(660) });
        var partyGroup = new TableRowGroup();
        var partyRow = new TableRow();
        var partyCell = new TableCell { Padding = new Thickness(10) };
        partyCell.Blocks.Add(new Paragraph(new Run(m.CounterpartyLabel) { FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.Gray }) { Margin = new Thickness(0, 0, 0, 2) });
        partyCell.Blocks.Add(new Paragraph(new Run(m.CounterpartyName) { FontSize = 13, FontWeight = FontWeights.Bold }) { Margin = new Thickness(0, 0, 0, 2) });
        if (!string.IsNullOrWhiteSpace(m.CounterpartyDetails))
            partyCell.Blocks.Add(new Paragraph(new Run(m.CounterpartyDetails) { FontSize = 11 }) { Margin = new Thickness(0) });
        if (!string.IsNullOrWhiteSpace(m.ReferenceText))
            partyCell.Blocks.Add(new Paragraph(new Run(m.ReferenceText) { FontSize = 11, Foreground = Brushes.DimGray }) { Margin = new Thickness(2, 0, 0, 0) });
        partyRow.Cells.Add(partyCell);
        partyGroup.Rows.Add(partyRow);
        partyTable.RowGroups.Add(partyGroup);
        doc.Blocks.Add(partyTable);

        // Line Items Table
        var itemsTable = new Table
        {
            CellSpacing = 0,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, 14)
        };
        itemsTable.Columns.Add(new TableColumn { Width = new GridLength(40) });
        itemsTable.Columns.Add(new TableColumn { Width = new GridLength(270) });
        itemsTable.Columns.Add(new TableColumn { Width = new GridLength(110) });
        itemsTable.Columns.Add(new TableColumn { Width = new GridLength(65) });
        itemsTable.Columns.Add(new TableColumn { Width = new GridLength(85) });
        itemsTable.Columns.Add(new TableColumn { Width = new GridLength(90) });

        var itemsGroup = new TableRowGroup();
        var th = new TableRow { Background = new SolidColorBrush(Color.FromRgb(241, 245, 249)) };
        th.Cells.Add(MakeHeaderCell("#"));
        th.Cells.Add(MakeHeaderCell("DESCRIPTION"));
        th.Cells.Add(MakeHeaderCell("UNIT / BATCH"));
        th.Cells.Add(MakeHeaderCell("QTY", TextAlignment.Right));
        th.Cells.Add(MakeHeaderCell("PRICE", TextAlignment.Right));
        th.Cells.Add(MakeHeaderCell("TOTAL", TextAlignment.Right));
        itemsGroup.Rows.Add(th);

        foreach (var line in m.Lines)
        {
            var r = new TableRow();
            r.Cells.Add(MakeBodyCell(line.Index.ToString()));
            r.Cells.Add(MakeBodyCell(line.Description));
            r.Cells.Add(MakeBodyCell(line.UnitOrBatch));
            r.Cells.Add(MakeBodyCell(line.Quantity.ToString("0.##"), TextAlignment.Right));
            r.Cells.Add(MakeBodyCell(line.UnitPrice.ToString("N2"), TextAlignment.Right));
            r.Cells.Add(MakeBodyCell(line.LineTotal.ToString("N2"), TextAlignment.Right));
            itemsGroup.Rows.Add(r);
        }

        itemsTable.RowGroups.Add(itemsGroup);
        doc.Blocks.Add(itemsTable);

        // Totals & Notes Grid
        var totalsTable = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 20) };
        totalsTable.Columns.Add(new TableColumn { Width = new GridLength(390) });
        totalsTable.Columns.Add(new TableColumn { Width = new GridLength(150) });
        totalsTable.Columns.Add(new TableColumn { Width = new GridLength(120) });
        var tg = new TableRowGroup();

        void AddTotalRow(string label, string val, bool bold = false, Brush? bg = null)
        {
            var row = new TableRow();
            row.Cells.Add(new TableCell(new Paragraph(new Run(bold && !string.IsNullOrWhiteSpace(m.PaymentSummary) ? m.PaymentSummary : string.Empty)) { FontSize = 11, Foreground = Brushes.DimGray }));
            var lc = new TableCell(new Paragraph(new Run(label) { FontWeight = bold ? FontWeights.Bold : FontWeights.Normal })) { Padding = new Thickness(6, 4, 6, 4), BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1, 0, 1, 1) };
            var vc = new TableCell(new Paragraph(new Run(val) { FontWeight = bold ? FontWeights.Bold : FontWeights.Normal }) { TextAlignment = TextAlignment.Right }) { Padding = new Thickness(6, 4, 6, 4), BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0, 0, 1, 1) };
            if (bg is not null) { lc.Background = bg; vc.Background = bg; }
            row.Cells.Add(lc);
            row.Cells.Add(vc);
            tg.Rows.Add(row);
        }

        AddTotalRow("SUBTOTAL", $"{m.Subtotal:N2} {m.Currency}");
        if (m.DiscountTotal > 0) AddTotalRow("DISCOUNT", $"-{m.DiscountTotal:N2} {m.Currency}");
        AddTotalRow("TAX / VAT", $"{m.TaxTotal:N2} {m.Currency}");
        AddTotalRow("GRAND TOTAL", $"{m.GrandTotal:N2} {m.Currency}", bold: true, bg: new SolidColorBrush(Color.FromRgb(230, 245, 238)));

        totalsTable.RowGroups.Add(tg);
        doc.Blocks.Add(totalsTable);

        // Signatures
        var sigTable = new Table { CellSpacing = 0, Margin = new Thickness(0, 16, 0, 0) };
        sigTable.Columns.Add(new TableColumn { Width = new GridLength(330) });
        sigTable.Columns.Add(new TableColumn { Width = new GridLength(330) });
        var sg = new TableRowGroup();
        var sr = new TableRow();
        sr.Cells.Add(new TableCell(new Paragraph(new Run($"Prepared by: {m.PreparedBy}\n\n_____________________________\nSignature")) { FontSize = 11 }));
        sr.Cells.Add(new TableCell(new Paragraph(new Run($"Approved by: {m.ApprovedBy}\n\n_____________________________\nSignature")) { FontSize = 11, TextAlignment = TextAlignment.Right }));
        sg.Rows.Add(sr);
        sigTable.RowGroups.Add(sg);
        doc.Blocks.Add(sigTable);

        return doc;
    }

    private static TableCell MakeHeaderCell(string text, TextAlignment align = TextAlignment.Left)
        => new(new Paragraph(new Run(text) { FontWeight = FontWeights.Bold, FontSize = 11 }) { TextAlignment = align, Margin = new Thickness(0) })
        {
            Padding = new Thickness(6, 7, 6, 7),
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(0, 0, 1, 1)
        };

    private static TableCell MakeBodyCell(string text, TextAlignment align = TextAlignment.Left)
        => new(new Paragraph(new Run(text) { FontSize = 11 }) { TextAlignment = align, Margin = new Thickness(0) })
        {
            Padding = new Thickness(6, 6, 6, 6),
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(0, 0, 1, 1)
        };

    private void OnPrintClick(object sender, RoutedEventArgs e)
    {
        var dlg = new PrintDialog();
        if (dlg.ShowDialog() == true)
        {
            var paginator = ((IDocumentPaginatorSource)_flowDoc).DocumentPaginator;
            dlg.PrintDocument(paginator, $"{_model.DocumentType}_{_model.DocumentNumber}");
        }
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Printable HTML Document (*.html)|*.html",
            FileName = $"{_model.DocumentType}_{_model.DocumentNumber}.html"
        };

        if (dlg.ShowDialog() != true) return;

        var html = BuildPrintableHtml(_model);
        File.WriteAllText(dlg.FileName, html, Encoding.UTF8);
        _lastExportedPath = dlg.FileName;

        Clipboard.SetText(new Uri(dlg.FileName).AbsoluteUri);
        MessageBox.Show(
            this,
            $"Document exported to:\n{dlg.FileName}\n\nShareable link copied to clipboard. Opening in browser for instant PDF/Print/Share...",
            "Download & Share Ready",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        Process.Start(new ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
    }

    private void OnShareClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastExportedPath) || !File.Exists(_lastExportedPath))
        {
            var shareDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MerkezPMS_Shared");
            Directory.CreateDirectory(shareDir);
            _lastExportedPath = Path.Combine(shareDir, $"{_model.DocumentType}_{_model.DocumentNumber}.html");
            File.WriteAllText(_lastExportedPath, BuildPrintableHtml(_model), Encoding.UTF8);
        }

        var fileUri = new Uri(_lastExportedPath).AbsoluteUri;
        Clipboard.SetText(fileUri);

        MessageBox.Show(
            this,
            $"Document saved and shareable link copied to clipboard:\n\n{fileUri}\n\nYou can paste this link or attach the file directly in Email, Telegram, or WhatsApp.",
            "Share Link Copied",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private static string BuildPrintableHtml(PrintableDocumentModel m)
    {
        var rows = new StringBuilder();
        foreach (var l in m.Lines)
        {
            rows.AppendLine($"<tr><td>{l.Index}</td><td>{WebUtility.HtmlEncode(l.Description)}</td><td>{WebUtility.HtmlEncode(l.UnitOrBatch)}</td><td style='text-align:right'>{l.Quantity:0.##}</td><td style='text-align:right'>{l.UnitPrice:N2}</td><td style='text-align:right'>{l.LineTotal:N2}</td></tr>");
        }

        return $@"<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8' />
<title>{WebUtility.HtmlEncode(m.DocumentType)} {WebUtility.HtmlEncode(m.DocumentNumber)}</title>
<style>
  body {{ font-family: 'Segoe UI', Arial, sans-serif; color: #102a43; margin: 36px; }}
  .hdr {{ display: flex; justify-content: space-between; border-bottom: 2px solid #16324f; padding-bottom: 12px; }}
  .box {{ border: 1px solid #d9e2ec; padding: 12px; margin: 16px 0; border-radius: 6px; }}
  table {{ width: 100%; border-collapse: collapse; margin-top: 12px; }}
  th, td {{ border: 1px solid #d9e2ec; padding: 8px; font-size: 13px; }}
  th {{ background: #f1f5f9; text-align: left; }}
  .totals {{ width: 300px; margin-left: auto; margin-top: 16px; }}
  .grand {{ background: #e6f5ee; font-weight: bold; }}
  @media print {{ .no-print {{ display: none; }} }}
</style>
</head>
<body>
  <div class='no-print' style='margin-bottom:16px;'>
    <button onclick='window.print()' style='padding:8px 16px;background:#176b87;color:#fff;border:none;border-radius:6px;cursor:pointer;'>Print / Save as PDF</button>
  </div>
  <div class='hdr'>
    <div><h2 style='margin:0'>{WebUtility.HtmlEncode(m.OrganizationName)}</h2><div>{WebUtility.HtmlEncode(m.OrganizationAddress)}</div><div>TIN: {WebUtility.HtmlEncode(m.OrganizationTin)}</div></div>
    <div style='text-align:right'><h1 style='margin:0'>{WebUtility.HtmlEncode(m.DocumentType)}</h1><div>Date: {m.IssuedAtUtc:dd/MM/yyyy HH:mm} UTC</div><div><strong>#{WebUtility.HtmlEncode(m.DocumentNumber)}</strong></div></div>
  </div>
  <div class='box'>
    <small>{WebUtility.HtmlEncode(m.CounterpartyLabel)}</small>
    <div><strong>{WebUtility.HtmlEncode(m.CounterpartyName)}</strong></div>
    <div>{WebUtility.HtmlEncode(m.CounterpartyDetails)}</div>
  </div>
  <table>
    <thead><tr><th>#</th><th>Description</th><th>Unit/Batch</th><th style='text-align:right'>Qty</th><th style='text-align:right'>Price</th><th style='text-align:right'>Total</th></tr></thead>
    <tbody>{rows}</tbody>
  </table>
  <table class='totals'>
    <tr><td>Subtotal</td><td style='text-align:right'>{m.Subtotal:N2} {m.Currency}</td></tr>
    <tr><td>Tax / VAT</td><td style='text-align:right'>{m.TaxTotal:N2} {m.Currency}</td></tr>
    <tr class='grand'><td>Grand Total</td><td style='text-align:right'>{m.GrandTotal:N2} {m.Currency}</td></tr>
  </table>
</body>
</html>";
    }
}
