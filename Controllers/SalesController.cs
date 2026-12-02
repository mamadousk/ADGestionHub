using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using AdGestionHub.Data;
using AdGestionHub.Models;
using AdGestionHub.Models.ViewModels;
using AdGestionHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Controllers;

[Authorize(Policy = "ShopMember")]
public sealed class SalesController(ApplicationDbContext db, IBoutiqueService boutiques, ITenantContextService tenant,
    CommerceOperations commerce, IPdfReportService pdf, StaffAccess access, OperationJournal journal,
    IAppLocalizer localizer, IEmailService emails, LowStockNotifier stockNotifier, ILogger<SalesController> logger) : TradeController(db, boutiques, tenant)
{
    [Authorize(Policy = StaffAccessRules.SalesHistory)]
    public async Task<IActionResult> Index()
    {
        if (await ShopAsync() is not int shop) return Forbid();
        var showProfit = (await access.CurrentAsync()).Has(StaffPermission.Profit);
        IQueryable<Sale> query = Db.Sales.AsNoTracking().Where(s => s.BoutiqueId == shop).Include(s => s.Payments);
        if (showProfit) query = query.Include(s => s.Items.Where(i => i.BoutiqueId == shop)).AsSplitQuery();
        var sales = await query.OrderByDescending(s => s.SaleDate).ThenByDescending(s => s.Id).ToListAsync(HttpContext.RequestAborted);
        if (showProfit) ViewData["SaleProfits"] = sales.ToDictionary(s => s.Id, SaleProfit.ForSale);
        if (User.IsInRole("Admin")) ViewData["OperationAuthors"] = await journal.AuthorsAsync(shop, sales.Select(s => s.CreatedByUserId), HttpContext.RequestAborted);
        return View(sales);
    }

    [HttpGet, Authorize(Policy = StaffAccessRules.Sell)]
    public async Task<IActionResult> Create(int? productId)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        await PrepareAsync(shop, (await access.CurrentAsync()).Has(StaffPermission.Clients));
        return View(new SaleInput
        {
            CurrencyCode = (await Tenant.GetContextAsync()).PrimaryCurrency.Code,
            Items = [new TradeLineInput { ProductId = productId ?? 0 }]
        });
    }

    [HttpPost, Authorize(Policy = StaffAccessRules.Sell)]
    public async Task<IActionResult> Create(SaleInput model)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        var canUseDirectory = (await access.CurrentAsync()).Has(StaffPermission.Clients);
        if (model.ClientId.HasValue && !canUseDirectory) return Forbid();
        if (string.IsNullOrEmpty(User.FindFirstValue(ClaimTypes.NameIdentifier))) return Forbid();
        if (ModelState.IsValid)
        {
            try
            {
                var sale = await commerce.SellAsync(shop, model, User.IsInRole("Admin"));
                TempData["SuccessMessage"] = $"Vente {sale.Number} enregistrée. Le stock a été mis à jour.";
                if (sale.StockWarnings > 0)
                    TempData["StockNotice"] = $"{sale.StockWarnings} produit(s) de cette vente sont au seuil d’alerte ou en dessous.";
                await stockNotifier.NotifyAsync(shop, sale.LowStockChanges);
                return RedirectToAction(nameof(Details), new { id = sale.Id });
            }
            catch (CommerceRuleException error) { ModelState.AddModelError("", UiTranslation.Localize(error.Message, localizer.IsEnglish)); }
            catch (CommerceNotFoundException) { return NotFound(); }
        }
        await PrepareAsync(shop, canUseDirectory);
        return View(model);
    }

    [Authorize(Policy = StaffAccessRules.SaleDocuments)]
    public async Task<IActionResult> Details(int id)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        var sale = await FindAsync(shop, id);
        if (sale == null) return NotFound();
        var permissions = await access.CurrentAsync();
        if (permissions.Has(StaffPermission.Clients) && sale.ClientId is int clientId)
            ViewData["CustomerEmail"] = await Db.Clients.AsNoTracking().Where(c => c.BoutiqueId == shop && c.Id == clientId).Select(c => c.Email).SingleOrDefaultAsync();
        if ((await access.CurrentAsync()).Has(StaffPermission.SalesHistory | StaffPermission.Profit))
            ViewData["SaleProfit"] = SaleProfit.ForSale(sale);
        if (User.IsInRole("Admin"))
            ViewData["OperationAuthors"] = await journal.AuthorsAsync(shop, sale.Payments.Select(p => p.CreatedByUserId).Append(sale.CreatedByUserId), HttpContext.RequestAborted);
        return View(sale);
    }

    [Authorize(Policy = StaffAccessRules.SaleDocuments)]
    public async Task<IActionResult> Receipt(int id, string? format = null)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        var sale = await FindAsync(shop, id);
        if (sale == null) return NotFound();
        var settings = (await Tenant.GetContextAsync()).Settings;
        var logo = await Db.StoreLogos.AsNoTracking().Where(l => l.BoutiqueId == shop).Select(l => l.Png).SingleOrDefaultAsync();
        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
            return File(pdf.SalePdf(sale, settings, logo, localizer.IsEnglish), "application/pdf",
                $"{(localizer.IsEnglish ? "sale" : "vente")}-{sale.Id}.pdf");
        ViewData["StoreSettings"] = settings;
        if (logo != null) ViewData["LogoDataUrl"] = StoreLogoImages.DataUrl(logo);
        return View(sale);
    }

    [HttpPost, Authorize(Policy = StaffAccessRules.SaleDocuments)]
    public async Task<IActionResult> EmailDocument(int id, string? recipient)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        var sale = await FindAsync(shop, id);
        if (sale == null) return NotFound();
        var address = recipient?.Trim();
        if (string.IsNullOrWhiteSpace(address) || address.Length > 256 || !new EmailAddressAttribute().IsValid(address))
        {
            TempData["ErrorMessage"] = localizer.T("Indiquez une adresse e-mail valide.", "Enter a valid email address.");
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            var settings = (await Tenant.GetContextAsync()).Settings;
            var logo = await Db.StoreLogos.AsNoTracking().Where(l => l.BoutiqueId == shop).Select(l => l.Png).SingleOrDefaultAsync();
            var result = await emails.SendDocumentAsync(address, settings.StoreName, sale.Number, pdf.SalePdf(sale, settings, logo, localizer.IsEnglish));
            if (result.Accepted)
                TempData["SuccessMessage"] = localizer.T("Document accepté pour envoi. Vérifiez sa livraison auprès du destinataire.", "Document accepted for sending. Confirm delivery with the recipient.");
            else
                TempData["ErrorMessage"] = localizer.T("L’e-mail n’a pas pu être envoyé. Réessayez plus tard.", "The email could not be sent. Please try again later.");
        }
        catch (Exception error)
        {
            logger.LogWarning("Envoi du document impossible ({ErrorType}).", error.GetType().Name);
            TempData["ErrorMessage"] = localizer.T("L’e-mail n’a pas pu être envoyé. Réessayez plus tard.", "The email could not be sent. Please try again later.");
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        var sale = await FindAsync(shop, id);
        return sale == null ? NotFound() : View(sale);
    }

    [HttpPost, ActionName("Delete"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        if (await ShopAsync() is not int shop) return Forbid();
        try
        {
            if (await commerce.CancelSaleAsync(shop, id, reason))
                TempData["SuccessMessage"] = localizer.T("Vente annulée. Les quantités ont été remises en stock.", "Sale voided. The quantities were returned to stock.");
        }
        catch (CommerceRuleException error) { TempData["ErrorMessage"] = UiTranslation.Localize(error.Message, localizer.IsEnglish); }
        catch (CommerceNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<Sale?> FindAsync(int shop, int id)
    {
        var sales = Db.Sales.AsNoTracking().Where(s => s.BoutiqueId == shop && s.Id == id);
        if (!(await access.CurrentAsync()).Has(StaffPermission.SalesHistory))
        {
            // Recording a sale gives access to that seller's own document, not to other receipts.
            var owner = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(owner)) return null;
            sales = sales.Where(s => s.CreatedByUserId == owner);
        }
        return await sales.Include(s => s.Items.Where(i => i.BoutiqueId == shop))
            .Include(s => s.Payments).SingleOrDefaultAsync(HttpContext.RequestAborted);
    }
}
