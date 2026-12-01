using AdGestionHub.Models;

namespace AdGestionHub.Services;

public interface IPdfReportService
{
    byte[] SalePdf(Sale sale, StoreSettings settings, byte[]? logo = null, bool english = false);
    byte[] ReportPdf(BusinessReport report, bool english = false);
}
