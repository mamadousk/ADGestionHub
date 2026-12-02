using AdGestionHub.Models;
using AdGestionHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AdGestionHub.Controllers;

// Restrict live test sends to the signed-in super-admin's own address.
[Authorize(Roles = "SuperAdmin")]
public sealed class EmailTestController(UserManager<ApplicationUser> users, IEmailService emails) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send()
    {
        var user = await users.GetUserAsync(User);
        var address = user is null ? null : await users.GetEmailAsync(user);
        if (string.IsNullOrWhiteSpace(address))
        {
            TempData["EmailTestResult"] = "Aucune adresse e-mail n'est associée à votre compte.";
            return RedirectToAction(nameof(Index));
        }
        var result = await emails.SendEmailAsync(address, "Test AdGestionHub", "<p>Ceci est un e-mail de test AdGestionHub.</p>");
        TempData["EmailTestResult"] = result.Accepted
            ? $"E-mail accepté par Resend (identifiant : {result.MessageId}). Vérifiez sa livraison dans Resend."
            : "Envoi non accepté. Vérifiez la configuration et les journaux de l'application.";
        return RedirectToAction(nameof(Index));
    }
}
