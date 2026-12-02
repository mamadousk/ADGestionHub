using AdGestionHub.Models;
using AdGestionHub.Services;
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace AdGestionHub.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ConfirmEmailModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppLocalizer _localizer;

        public ConfirmEmailModel(UserManager<ApplicationUser> userManager, IAppLocalizer localizer)
        {
            _userManager = userManager;
            _localizer = localizer;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string StatusMessage { get; set; }
        public async Task<IActionResult> OnGetAsync(string userId, string code)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code))
                return BadRequest();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                StatusMessage = _localizer.T("Error : ce lien de vérification est invalide ou expiré.", "Error: this verification link is invalid or expired.");
                return Page();
            }
            try { code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
            catch (FormatException)
            {
                StatusMessage = _localizer.T("Error : ce lien de vérification est invalide ou expiré.", "Error: this verification link is invalid or expired.");
                return Page();
            }
            var result = await _userManager.ConfirmEmailAsync(user, code);
            if (!result.Succeeded)
            {
                StatusMessage = _localizer.T("Error : ce lien de vérification est invalide ou expiré.", "Error: this verification link is invalid or expired.");
                return Page();
            }
            var message = _localizer.T("Votre adresse e-mail a été vérifiée.", "Your email address has been verified.");
            if (User.Identity?.IsAuthenticated == true && _userManager.GetUserId(User) == user.Id)
            {
                TempData["SuccessMessage"] = message;
                return RedirectToAction("Index", "Home", new { area = "" });
            }
            if (User.Identity?.IsAuthenticated != true)
            {
                TempData["SuccessMessage"] = message + " " + _localizer.T("Connectez-vous pour accéder à votre espace.", "Sign in to access your account.");
                return RedirectToPage("./Login");
            }
            StatusMessage = message;
            return Page();
        }
    }
}
