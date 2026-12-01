using AdGestionHub.Data;
using AdGestionHub.Models.ViewModels;
using AdGestionHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Controllers;

[Authorize(Policy = "ShopMember")]
public sealed class PaymentsController(ApplicationDbContext db, IBoutiqueService boutiques, ITenantContextService tenant,
    CommerceOperations commerce, OperationJournal journal, IAppLocalizer localizer) : Controller
{
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index()
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var payments = await db.Payments.AsNoTracking().Where(p => p.BoutiqueId == shop)
            .OrderByDescending(p => p.RecordedAt).ThenByDescending(p => p.Id).ToListAsync();
        ViewData["OperationAuthors"] = await journal.AuthorsAsync(shop, payments.Select(p => p.CreatedByUserId), HttpContext.RequestAborted);
        return View(payments);
    }

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create() => View(new PaymentInput { CurrencyCode = (await tenant.GetContextAsync()).PrimaryCurrency.Code });

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(PaymentInput model)
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        if (ModelState.IsValid)
        {
            try
            {
                await commerce.RecordPaymentAsync(shop, "Receipt", null, model);
                TempData["SuccessMessage"] = localizer.T("Encaissement enregistré.", "Receipt recorded.");
                return RedirectToAction(nameof(Index));
            }
            catch (CommerceRuleException error) { ModelState.AddModelError("", UiTranslation.Localize(error.Message, localizer.IsEnglish)); }
            catch (CommerceNotFoundException) { return NotFound(); }
        }
        return View(model);
    }

    [HttpPost, Authorize(Policy = StaffAccessRules.SalePayments)]
    public async Task<IActionResult> Settle(string target, int id, PaymentInput model)
    {
        if (target is not ("Sale" or "Debt")) return NotFound();
        if (target != "Sale" && !User.IsInRole("Admin")) return Forbid();
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        if (ModelState.IsValid)
        {
            try
            {
                await commerce.RecordPaymentAsync(shop, target, id, model);
                TempData["SuccessMessage"] = localizer.T("Règlement enregistré. Le solde a été actualisé.", "Payment recorded. The balance has been updated.");
            }
            catch (CommerceRuleException error) { TempData["ErrorMessage"] = UiTranslation.Localize(error.Message, localizer.IsEnglish); }
            catch (CommerceNotFoundException) { return NotFound(); }
        }
        else
            TempData["ErrorMessage"] = localizer.T("Vérifiez le montant, la devise et le moyen de paiement.", "Check the amount, the currency and the payment method.");
        return RedirectToAction("Details", target == "Sale" ? "Sales" : "Debts", new { id });
    }
}
