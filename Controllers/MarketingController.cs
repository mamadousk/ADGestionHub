using AdGestionHub.Data;
using AdGestionHub.Models;
using AdGestionHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AdGestionHub.Controllers
{
    public class MarketingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAppLocalizer localizer;

        public MarketingController(ApplicationDbContext context, IAppLocalizer localizer)
        {
            _context = context;
            this.localizer = localizer;
        }

        // ========== FEEDBACK BÊTA (formulaire du layout, utilisateur connecté ou non) ==========
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(int note, string? commentaire)
        {
            commentaire = commentaire?.Trim();

            if (note < 1 || note > 5
                || string.IsNullOrWhiteSpace(commentaire)
                || commentaire.Length > 2000)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { error = localizer.T("Veuillez saisir une note entre 1 et 5 et un commentaire.", "Please enter a rating from 1 to 5 and a comment.") });

                TempData["ErrorMessage"] = localizer.T("Veuillez saisir un commentaire valide (maximum 2000 caractères).", "Please enter a valid comment (2,000 characters maximum).");
                return RedirectToSafeReturnUrl();
            }

            var feedback = new UserFeedback
            {
                UserName = User.Identity?.Name ?? "Anonyme",
                Note = note,
                Commentaire = commentaire,
                DateEnvoi = DateTime.Now
            };

            _context.UserFeedbacks.Add(feedback);
            await _context.SaveChangesAsync();

            if (IsAjaxRequest())
                return Ok(new { success = true, message = "Merci beaucoup pour votre avis !" });

            TempData["SuccessMessage"] = localizer.T("Merci beaucoup ! Votre avis a bien été transmis à l'équipe AdGestionHub.", "Thank you! Your feedback has been sent to the AdGestionHub team.");
            return RedirectToSafeReturnUrl();
        }

        // ========== TABLEAU DE BORD MARKETING (SuperAdmin uniquement) ==========
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> AdminDashboard()
        {
            var feedbacks = await _context.UserFeedbacks
                .AsNoTracking()
                .OrderByDescending(f => f.DateEnvoi)
                .ToListAsync();

            var waitingList = await _context.WaitingListPros
                .AsNoTracking()
                .OrderByDescending(w => w.DateInscription)
                .ToListAsync();

            ViewBag.WaitingList = waitingList;
            return View(feedbacks);
        }

        // ========== EXPORT CSV DES CONTACTS (SuperAdmin uniquement) ==========
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> ExportLeads()
        {
            var leads = await _context.WaitingListPros
                .AsNoTracking()
                .OrderByDescending(w => w.DateInscription)
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine("Email;Date d'inscription");

            foreach (var lead in leads)
            {
                builder.AppendLine($"{CsvSafe(lead.Email)};{lead.DateInscription:dd/MM/yyyy HH:mm}");
            }

            var csvContent = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(builder.ToString()))
                .ToArray();

            return File(csvContent, "text/csv", "AdGestionHub_Leads_Pro.csv");
        }

        private bool IsAjaxRequest() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        private IActionResult RedirectToSafeReturnUrl()
        {
            var referer = Request.Headers.Referer.ToString();
            if (Uri.TryCreate(referer, UriKind.Absolute, out var uri)
                && string.Equals(uri.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase)
                && Url.IsLocalUrl(uri.PathAndQuery))
            {
                return LocalRedirect(uri.PathAndQuery);
            }

            return User.Identity?.IsAuthenticated == true
                ? RedirectToAction("Index", "Home")
                : RedirectToAction("Welcome", "Home");
        }

        private static string CsvSafe(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var v = value.Replace("\r", " ").Replace("\n", " ");

            if ("=+-@\t".IndexOf(v[0]) >= 0)
                v = "'" + v;

            if (v.Contains(';') || v.Contains('"'))
                v = "\"" + v.Replace("\"", "\"\"") + "\"";

            return v;
        }
    }
}
