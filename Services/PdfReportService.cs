using System.Globalization;
using AdGestionHub.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AdGestionHub.Services;

public sealed class PdfReportService : IPdfReportService
{
    private const string Ink = "#17233B";
    private const string Accent = "#BC3A16";
    private const string Border = "#DFE4ED";
    private const string Muted = "#475569";
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public byte[] SalePdf(Sale sale, StoreSettings settings, byte[]? logo = null, bool english = false) => Commercial(settings, logo, english,
        sale.DocumentType == "Invoice" ? T(english, "Facture commerciale", "Commercial invoice") : T(english, "Reçu commercial", "Commercial receipt"), sale.Number, sale.SaleDate,
        sale.CustomerName ?? T(english, "Client de passage", "Walk-in customer"), sale.CurrencyCode, sale.IsCancelled ? T(english, "ANNULÉE", "CANCELLED") : PaymentStatus(sale, english),
        sale.Items.Select(i => (i.ProductName, i.Quantity, i.UnitPrice, i.EffectiveLineTotal)), sale.EffectiveSubtotalNet,
        sale.Discount, sale.TaxAmount, sale.FinalPrice, sale.IsCancelled ? null : sale.Paid, sale.IsCancelled ? null : sale.Balance,
        HistoricalRate(sale.CdfPerUsd, sale.SecondaryCurrencyCode, sale.ExchangeRateToSecondary, sale.CurrencyCode), sale.CancellationReason);

    public byte[] ReportPdf(BusinessReport report) => ReportPdf(report, false);

    public byte[] ReportPdf(BusinessReport report, bool english) => Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(9).FontColor(Ink));
            page.Header().PaddingBottom(14).Column(title =>
            {
                title.Item().Text(report.Settings.StoreName).Bold().FontSize(14);
                title.Item().Text($"{T(english, "Rapport d'activité", "Activity report")} | {report.Currency} | {report.Period.Start:dd/MM/yyyy} – {report.Period.End:dd/MM/yyyy}").FontColor(Muted);
            });
            page.Content().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.4f); columns.ConstantColumn(62); columns.RelativeColumn(1.1f);
                    columns.RelativeColumn(2.8f); columns.ConstantColumn(35);
                    for (var i = 0; i < 3; i++) columns.RelativeColumn(0.85f);
                    columns.ConstantColumn(47);
                });
                table.Header(h =>
                {
                    foreach (var heading in ReportExport.ColumnsFor(english)) h.Cell().Element(HeaderCell).Text(heading).SemiBold();
                });
                foreach (var row in ReportExport.Rows(report, english))
                    foreach (var entry in row)
                        table.Cell().Element(BodyCell).Text(entry switch
                        {
                            decimal number => number.ToString("N2", French),
                            IFormattable value => value.ToString(null, French),
                            _ => entry?.ToString() ?? ""
                        });
            });
            Footer(page);
        });
    }).GeneratePdf();

    private static string T(bool english, string fr, string en) => english ? en : fr;

    private static byte[] Commercial(StoreSettings settings, byte[]? logo, bool english, string title, string reference, DateTime date, string customer,
        string currency, string status, IEnumerable<(string Name, int Quantity, decimal Price, decimal Total)> lines, decimal subtotal,
        decimal discount, decimal tax, decimal total, decimal? paid, decimal? balance, string? exchange, string? notes) => Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.DefaultTextStyle(t => t.FontSize(9.5f).FontColor(Ink));
            // A restrained brand rule repeats on every page; invoice details do not crowd later pages.
            page.Header().PaddingBottom(16).Height(3).Background(Accent);
            page.Content().Column(content =>
            {
                content.Item().Row(row =>
                {
                    row.RelativeItem(3).PaddingRight(16).Column(issuer =>
                    {
                        if (logo != null) issuer.Item().PaddingBottom(8).Width(125).Height(48).Image(logo).FitArea();
                        issuer.Item().Text(settings.StoreName).FontSize(17).Bold();
                        if (!string.IsNullOrWhiteSpace(settings.Address))
                            issuer.Item().PaddingTop(4).Text(settings.Address).FontColor(Muted);
                        if (!string.IsNullOrWhiteSpace(settings.Phone)) issuer.Item().Text(settings.Phone).FontColor(Muted);
                        if (!string.IsNullOrWhiteSpace(settings.ContactEmail)) issuer.Item().Text(settings.ContactEmail).FontColor(Muted);
                    });
                    row.RelativeItem(2).AlignRight().Column(document =>
                    {
                        document.Item().AlignRight().Text(title).FontSize(20).Bold();
                        document.Item().PaddingTop(5).AlignRight().Text(reference).FontSize(12).SemiBold().FontColor(Accent);
                        document.Item().PaddingTop(4).AlignRight().Text($"{T(english, "Date", "Date")} : {date:dd/MM/yyyy}").FontColor(Muted);
                    });
                });

                content.Item().PaddingTop(22).PaddingBottom(18).BorderTop(1).BorderColor(Border).PaddingTop(14).Row(row =>
                {
                    row.RelativeItem(3).PaddingRight(12).Column(client =>
                    {
                        client.Item().Text(T(english, "CLIENT", "CUSTOMER")).FontSize(8).SemiBold().FontColor(Muted);
                        client.Item().PaddingTop(5).Text(customer).FontSize(11).SemiBold();
                    });
                    row.RelativeItem(2).AlignRight().Column(meta =>
                    {
                        meta.Item().AlignRight().Text(T(english, "STATUT", "STATUS")).FontSize(8).SemiBold().FontColor(Muted);
                        meta.Item().PaddingTop(5).AlignRight().Text(status).SemiBold().FontColor(Accent);
                        meta.Item().PaddingTop(3).AlignRight().Text($"{T(english, "Devise", "Currency")} : {currency}").FontColor(Muted);
                    });
                });

                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(3.2f); c.RelativeColumn(0.75f); c.RelativeColumn(1.75f); c.RelativeColumn(1.75f);
                    });
                    table.Header(h =>
                    {
                        h.Cell().Element(CommercialHeaderCell).Text(T(english, "Produit", "Product")).SemiBold();
                        h.Cell().Element(CommercialHeaderCell).AlignRight().Text(T(english, "Qté", "Qty")).SemiBold();
                        h.Cell().Element(CommercialHeaderCell).AlignRight().Text(T(english, "Prix unitaire", "Unit price")).SemiBold();
                        h.Cell().Element(CommercialHeaderCell).AlignRight().Text(T(english, "Total", "Total")).SemiBold();
                    });
                    foreach (var line in lines)
                    {
                        table.Cell().Element(CommercialBodyCell).Text(line.Name);
                        table.Cell().Element(CommercialBodyCell).AlignRight().Text(line.Quantity.ToString(French));
                        table.Cell().Element(CommercialBodyCell).AlignRight().Text(Money.Display(line.Price, currency));
                        table.Cell().Element(CommercialBodyCell).AlignRight().Text(Money.Display(line.Total, currency)).SemiBold();
                    }
                });
                content.Item().PaddingTop(18).AlignRight().Width(260).Column(totals =>
                {
                    totals.Spacing(6);
                    if (discount != 0 || tax != 0) totals.Item().Element(c => TotalRow(c, T(english, "Sous-total", "Subtotal"), Money.Display(subtotal, currency)));
                    if (discount != 0) totals.Item().Element(c => TotalRow(c, T(english, "Remise", "Discount"), Money.Display(discount, currency)));
                    if (tax != 0) totals.Item().Element(c => TotalRow(c, T(english, "Taxe historique", "Historical tax"), Money.Display(tax, currency)));
                    totals.Item().BorderTop(1).BorderColor(Border).PaddingTop(9).Element(c => TotalRow(c, T(english, "Total", "Total"), Money.Display(total, currency), true));
                    if (paid.HasValue) totals.Item().Element(c => TotalRow(c, T(english, "Réglé", "Paid"), Money.Display(paid.Value, currency)));
                    if (balance.HasValue) totals.Item().Background("#FFF3EC").Padding(9).Element(c => TotalRow(c, T(english, "Reste à régler", "Balance due"), Money.Display(balance.Value, currency), true));
                    if (exchange != null) totals.Item().AlignRight().Text($"{T(english, "Taux enregistré", "Recorded rate")} : {exchange}").FontSize(8).FontColor(Muted);
                });
                if (!string.IsNullOrWhiteSpace(notes))
                    content.Item().PaddingTop(18).Text($"{T(english, "Motif d’annulation", "Cancellation reason")} : {notes}").FontColor(Muted);
                if (!string.IsNullOrWhiteSpace(settings.FooterMessage))
                    content.Item().PaddingTop(18).Text(settings.FooterMessage).FontColor(Muted);
                content.Item().PaddingTop(18).Text(DocumentNotice.For(settings.CountryCode, english)).FontSize(8).FontColor(Muted);
            });
            Footer(page, T(english, "Généré par AdGestionHub", "Generated by AdGestionHub"));
        });
    }).GeneratePdf();

    private static string PaymentStatus(Sale sale, bool english) => !english ? sale.PaymentStatus : sale.PaymentStatus switch
    {
        "Réglée" => "Paid",
        "Impayée" => "Unpaid",
        "Partiellement réglée" => "Partially paid",
        _ => sale.PaymentStatus
    };

    private static IContainer CommercialHeaderCell(IContainer container) => container.Background("#2F3035").PaddingVertical(9).PaddingHorizontal(8).DefaultTextStyle(style => style.FontSize(8.5f).FontColor("#FFFFFF"));
    private static IContainer CommercialBodyCell(IContainer container) => container.BorderBottom(1).BorderColor(Border).PaddingVertical(9).PaddingHorizontal(8);
    private static void TotalRow(IContainer container, string label, string value, bool emphasized = false) => container.Row(row =>
    {
        row.RelativeItem(5).Text(label).FontColor(emphasized ? Ink : Muted).FontSize(emphasized ? 10 : 9);
        row.RelativeItem(6).AlignRight().Text(value).SemiBold().FontSize(emphasized ? 11 : 9);
    });

    public static string? HistoricalRate(decimal? cdfPerUsd, string? secondary, decimal? legacyRate, string currency) =>
        cdfPerUsd is > 0 ? Money.RateLabel(cdfPerUsd.Value)
        : legacyRate is > 0 && !string.IsNullOrWhiteSpace(secondary) ? $"1 {secondary} = {legacyRate.Value.ToString("0.######", French)} {currency}" : null;

    private static void Footer(PageDescriptor page, string label = "AD Gestion Hub") => page.Footer().PaddingTop(12).BorderTop(1).BorderColor(Border).AlignCenter().Text(text =>
    {
        text.Span(label + " · ").FontColor(Muted);
        text.CurrentPageNumber();
        text.Span(" / ");
        text.TotalPages();
    });

    private static IContainer HeaderCell(IContainer container) => container.Background("#EDF1F7").Padding(6);
    private static IContainer BodyCell(IContainer container) => container.BorderBottom(1).BorderColor(Border).Padding(6);
}
