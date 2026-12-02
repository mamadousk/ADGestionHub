using AdGestionHub.Models;
using AdGestionHub.Data;
using AdGestionHub.Services;
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ConfirmEmailChangeModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IAppLocalizer _localizer;
        private readonly ApplicationDbContext _db;

        public ConfirmEmailChangeModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IAppLocalizer localizer, ApplicationDbContext db)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _localizer = localizer;
            _db = db;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string StatusMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(string userId, string email, string code)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
                return BadRequest();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                StatusMessage = _localizer.T("Error : ce lien est invalide ou expiré.", "Error: this link is invalid or expired.");
                return Page();
            }

            try { code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); }
            catch (FormatException)
            {
                StatusMessage = _localizer.T("Error : ce lien est invalide ou expiré.", "Error: this link is invalid or expired.");
                return Page();
            }
            // Email and login name are changed together, or neither change is retained.
            await using var transaction = await _db.Database.BeginTransactionAsync();
            var result = await _userManager.ChangeEmailAsync(user, email, code);
            if (!result.Succeeded)
            {
                StatusMessage = _localizer.T("Error : ce lien est invalide ou expiré, ou l’adresse est déjà utilisée.", "Error: this link is invalid or expired, or the address is already in use.");
                return Page();
            }

            // In our UI email and user name are one and the same, so when we update the email
            // we need to update the user name.
            var setUserNameResult = await _userManager.SetUserNameAsync(user, email);
            if (!setUserNameResult.Succeeded)
            {
                StatusMessage = _localizer.T("Error : cette adresse ne peut pas être utilisée pour la connexion.", "Error: this address cannot be used to sign in.");
                return Page();
            }

            await transaction.CommitAsync();
            var message = _localizer.T("Votre nouvelle adresse e-mail a été vérifiée et enregistrée.", "Your new email address has been verified and saved.");
            if (User.Identity?.IsAuthenticated == true && _userManager.GetUserId(User) == user.Id)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["SuccessMessage"] = message;
                return RedirectToAction("Index", "Home", new { area = "" });
            }
            if (User.Identity?.IsAuthenticated != true)
            {
                TempData["SuccessMessage"] = message + " " + _localizer.T("Connectez-vous avec votre nouvelle adresse.", "Sign in with your new address.");
                return RedirectToPage("./Login");
            }
            StatusMessage = message;
            return Page();
        }
    }
}
