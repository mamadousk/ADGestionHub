using AdGestionHub.Models;
using AdGestionHub.Models.ViewModels;
using AdGestionHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Controllers;

[Authorize(Policy = "ManageUsers")]
public sealed class UsersController(UserManager<ApplicationUser> users, IBoutiqueService boutiques, CommerceWriter writer, OperationJournal journal,
    IAppLocalizer localizer) : Controller
{
    public async Task<IActionResult> Index()
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var accounts = await users.Users.AsNoTracking().Where(user => user.BoutiqueId == shop)
            .OrderBy(user => user.UserName).ToListAsync();
        var staff = new List<UserViewModel>();
        foreach (var user in accounts)
            if (await IsEmployeeAsync(user)) staff.Add(ToRow(user));
        return View(staff);
    }

    [HttpGet]
    public async Task<IActionResult> History(string id, DateTime? startDate, DateTime? endDate, int pageNumber = 1)
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var employee = await FindEmployeeAsync(shop, id);
        if (employee == null) return NotFound();
        var from = startDate?.Date;
        var to = endDate?.Date;
        if (from > DateTime.Today || to > DateTime.Today || from > to)
            ModelState.AddModelError("", localizer.T("Choisissez des dates dans l’ordre, sans date future.", "Choose dates in order, without a future date."));
        pageNumber = Math.Clamp(pageNumber, 1, int.MaxValue / OperationJournal.PageSize);
        if (!ModelState.IsValid) return View(new StaffActivityPage(ToRow(employee), from, to, pageNumber, false, []));
        var (entries, hasNext) = await journal.HistoryAsync(shop, employee.Id, from, to?.AddDays(1), pageNumber, HttpContext.RequestAborted);
        return View(new StaffActivityPage(ToRow(employee), from, to, pageNumber, hasNext, entries));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int) return Forbid();
        return View(new CreateUserViewModel { Permissions = StaffAccessRules.Codes(StaffAccessRules.Cashier).ToList() });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var permissions = ValidateAccess(model);
        if (!ModelState.IsValid || !await CheckUniqueAsync(model)) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.UserName.Trim(), Email = model.Email.Trim(), FullName = CommerceOperations.Clean(model.FullName),
            EmailConfirmed = true, BoutiqueId = shop, StaffAccessMask = (int)permissions
        };
        try
        {
            await writer.ExecuteAsync(shop, async () =>
            {
                RequireSuccess(await users.CreateAsync(user, model.Password));
                RequireSuccess(await users.AddToRoleAsync(user, StaffAccessRules.EmployeeRole));
                await writer.AuditAsync(shop, $"Compte employé créé : {user.UserName}", $"Accès : {AccessLabel(permissions)}");
                return true;
            });
            TempData["SuccessMessage"] = $"Le compte employé « {user.UserName} » a été créé.";
            return RedirectToAction(nameof(Index));
        }
        catch (CommerceRuleException error) { ModelState.AddModelError(string.Empty, UiTranslation.Localize(error.Message, localizer.IsEnglish)); }
        catch (CommerceNotFoundException) { return Forbid(); }
        catch (DbUpdateException) { ModelState.AddModelError(string.Empty, "Ce compte n’a pas pu être créé. Vérifiez l’identifiant et l’e-mail."); }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var user = await FindEmployeeAsync(shop, id);
        return user == null ? NotFound() : View(new EditUserViewModel
        {
            Id = user.Id, UserName = user.UserName ?? "", Email = user.Email ?? "", FullName = user.FullName,
            Permissions = StaffAccessRules.Codes(StaffAccessRules.FromStored(user.StaffAccessMask)).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string id, EditUserViewModel model)
    {
        if (id != model.Id) return NotFound();
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var user = await FindEmployeeAsync(shop, id);
        if (user == null) return NotFound();
        var permissions = ValidateAccess(model);
        if (!ModelState.IsValid || !await CheckUniqueAsync(model, user.Id)) return View(model);

        try
        {
            var before = StaffAccessRules.FromStored(user.StaffAccessMask);
            await writer.ExecuteAsync(shop, async () =>
            {
                var email = model.Email.Trim();
                var username = model.UserName.Trim();
                var identityChanged = email != user.Email || username != user.UserName;
                user.Email = email;
                user.UserName = username;
                user.FullName = CommerceOperations.Clean(model.FullName);
                user.StaffAccessMask = (int)permissions;
                if (!string.IsNullOrWhiteSpace(model.NewPassword))
                {
                    var token = await users.GeneratePasswordResetTokenAsync(user);
                    RequireSuccess(await users.ResetPasswordAsync(user, token, model.NewPassword));
                }
                else if (identityChanged) RequireSuccess(await users.UpdateSecurityStampAsync(user));
                else RequireSuccess(await users.UpdateAsync(user));
                // The access mask is read anew on each request, including for signed-in employees.
                await writer.AuditAsync(shop, $"Compte employé modifié : {user.UserName}",
                    before == permissions ? null : $"Accès avant : {AccessLabel(before)} · Après : {AccessLabel(permissions)}");
                return true;
            });
            TempData["SuccessMessage"] = $"L’employé « {user.UserName} » a été mis à jour.";
            return RedirectToAction(nameof(Index));
        }
        catch (CommerceRuleException error) { ModelState.AddModelError(string.Empty, UiTranslation.Localize(error.Message, localizer.IsEnglish)); }
        catch (CommerceNotFoundException) { return Forbid(); }
        catch (DbUpdateException) { ModelState.AddModelError(string.Empty, "Ce compte n’a pas pu être mis à jour."); }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string id)
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var user = await FindEmployeeAsync(shop, id);
        return user == null ? NotFound() : View(ToRow(user));
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        if (await boutiques.GetCurrentBoutiqueIdAsync() is not int shop) return Forbid();
        var user = await FindEmployeeAsync(shop, id);
        if (user == null) return NotFound();
        try
        {
            await writer.ExecuteAsync(shop, async () =>
            {
                RequireSuccess(await users.DeleteAsync(user));
                await writer.AuditAsync(shop, $"Compte employé supprimé : {user.UserName}");
                return true;
            });
            TempData["SuccessMessage"] = localizer.T($"L’employé « {user.UserName} » a été supprimé.", $"The employee “{user.UserName}” has been deleted.");
        }
        catch (CommerceNotFoundException) { return Forbid(); }
        catch (CommerceRuleException) { TempData["ErrorMessage"] = localizer.T("Ce compte n’a pas pu être supprimé.", "This account could not be deleted."); }
        catch (DbUpdateException) { TempData["ErrorMessage"] = localizer.T("Ce compte n’a pas pu être supprimé.", "This account could not be deleted."); }
        return RedirectToAction(nameof(Index));
    }

    private async Task<ApplicationUser?> FindEmployeeAsync(int shop, string? id)
    {
        if (string.IsNullOrEmpty(id) || id == users.GetUserId(User)) return null;
        var user = await users.Users.SingleOrDefaultAsync(user => user.BoutiqueId == shop && user.Id == id);
        return user != null && await IsEmployeeAsync(user) ? user : null;
    }

    private async Task<bool> IsEmployeeAsync(ApplicationUser user)
    {
        var roles = await users.GetRolesAsync(user);
        return roles.Count == 1 && roles.Contains(StaffAccessRules.EmployeeRole);
    }

    private StaffPermission ValidateAccess(StaffUserInput model)
    {
        if (model.Role != StaffAccessRules.EmployeeRole)
            ModelState.AddModelError(nameof(model.Role), localizer.T("Seul le rôle Employé peut être attribué ici.", "Only the Employee role can be assigned here."));
        if (!StaffAccessRules.TryParse(model.Permissions, out var permissions))
            ModelState.AddModelError(nameof(model.Permissions), localizer.T("Vérifiez les accès sélectionnés : les règlements nécessitent l’historique des ventes ; les bénéfices nécessitent le tableau de bord, l’historique des ventes ou les rapports.", "Check the selected access: payments require the sales history; profit requires the dashboard, the sales history or the reports."));
        return permissions;
    }

    private async Task<bool> CheckUniqueAsync(StaffUserInput model, string? except = null)
    {
        var emailOwner = await users.FindByEmailAsync(model.Email.Trim());
        if (emailOwner != null && emailOwner.Id != except) ModelState.AddModelError(nameof(model.Email), localizer.T("Cet e-mail est déjà utilisé.", "This email is already in use."));
        var nameOwner = await users.FindByNameAsync(model.UserName.Trim());
        if (nameOwner != null && nameOwner.Id != except) ModelState.AddModelError(nameof(model.UserName), localizer.T("Cet identifiant est déjà utilisé.", "This username is already in use."));
        return ModelState.IsValid;
    }

    private static UserViewModel ToRow(ApplicationUser user) => new()
    {
        Id = user.Id, UserName = user.UserName ?? "", Email = user.Email ?? "", FullName = user.FullName,
        Permissions = StaffAccessRules.FromStored(user.StaffAccessMask)
    };

    private static string AccessLabel(StaffPermission permissions) => permissions == StaffPermission.None ? "Aucun accès métier"
        : string.Join(", ", StaffAccessRules.Features.Where(feature => permissions.Has(feature.Permission)).Select(feature => feature.Name));

    private static void RequireSuccess(IdentityResult result)
    {
        if (!result.Succeeded) throw new CommerceRuleException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
