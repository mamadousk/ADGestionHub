using Microsoft.AspNetCore.Identity.UI.Services;

namespace AdGestionHub.Services;

// Compatibility with the existing Identity pages; failures are logged by EmailService.
public sealed class IdentityEmailSender(IEmailService emails) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage) =>
        await emails.SendEmailAsync(email, subject, htmlMessage);
}
