using System.Diagnostics;
using AdGestionHub.Models;
using AdGestionHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdGestionHub.Controllers;

[Authorize]
public sealed class HomeController(IBoutiqueService boutiques, ITenantContextService tenant, BusinessReportService reports, StaffAccess access, OperationJournal journal,
    IAppLocalizer localizer) : Controller
{
    [AllowAnonymous]
    public IActionResult Welcome() => User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Index)) : View();

    [Authorize(Policy = "ShopMemberOrSuperAdmin")]
    public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, string? currency)
    {
        if (User.IsInRole("SuperAdmin")) return RedirectToAction("Index", "SuperAdmin");
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var permissions = await access.CurrentAsync();
        // The normal sign-in destination also serves as a safe entry point for restricted accounts.
        // Do not load or render any dashboard figures without the corresponding permission.
        if (!permissions.Has(StaffPermission.Dashboard))
        {
            if (permissions.Has(StaffPermission.Sell)) return RedirectToAction("Create", "Sales");
            if (permissions.Has(StaffPermission.SalesHistory)) return RedirectToAction("Index", "Sales");
            if (permissions.Has(StaffPermission.Catalogue)) return RedirectToAction("Index", "Products");
            if (permissions.Has(StaffPermission.Clients)) return RedirectToAction("Index", "Clients");
            if (permissions.Has(StaffPermission.Expenses)) return RedirectToAction("Index", "Expenses");
            if (permissions.Has(StaffPermission.Reports)) return RedirectToAction("Index", "Reports");
            return View("Workspace");
        }
        var settings = (await tenant.GetContextAsync()).Settings;
        ReportPeriod period;
        try { period = ReportPeriod.Current(startDate, endDate); }
        catch (CommerceRuleException error)
        {
            ModelState.AddModelError("", UiTranslation.Localize(error.Message, localizer.IsEnglish));
            period = ReportPeriod.Current(null, null);
        }
        var showProfit = permissions.Has(StaffPermission.Profit);
        var admin = User.IsInRole("Admin");
        var dashboard = await reports.BuildAsync(shop, settings, period,
            Money.IsSupportedCurrency(currency) ? currency! : settings.PrimaryCurrencyCode, finance: admin,
            includeSaleItems: false, includeProfit: showProfit);
        if (permissions.Has(StaffPermission.SalesHistory))
        {
            var recent = await reports.SaleActivityAsync(shop, period, 5, HttpContext.RequestAborted);
            ViewData["RecentSales"] = recent;
            if (admin) ViewData["OperationAuthors"] = await journal.AuthorsAsync(shop, recent.Select(s => s.CreatedByUserId), HttpContext.RequestAborted);
        }
        return View(dashboard);
    }

    // GET keeps the header switch to a plain link (no extra form in the public shell);
    // POST remains available for the settings/profile forms.
    [AllowAnonymous]
    [HttpGet]
    [HttpPost]
    public IActionResult SetLanguage(string lang, string? returnUrl)
    {
        var normalized = AppLocalizer.NormalizeLanguage(lang);
        Response.Cookies.Append(AppLocalizer.CookieName, normalized, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps
        });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return User.Identity?.IsAuthenticated == true
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Welcome));
    }

    [AllowAnonymous]
    public IActionResult Privacy() => RedirectToAction("Confidentialite", "Infos");

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
