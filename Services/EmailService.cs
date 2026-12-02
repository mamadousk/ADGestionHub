using System.Text.Encodings.Web;
using Resend;

namespace AdGestionHub.Services;

public sealed class EmailService(IResend resend, IConfiguration configuration, ILogger<EmailService> logger) : IEmailService
{
    private const string From = "AdGestionHub <noreply@adhilix.com>";
    private static string E(string value) => HtmlEncoder.Default.Encode(value);

    public Task<EmailSendResult> SendEmailAsync(string to, string subject, string htmlBody) => SendAsync(to, subject, htmlBody, null);
    public Task<EmailSendResult> SendConfirmationAsync(string to, string url) =>
        SendEmailAsync(to, "Confirmez votre adresse e-mail", Layout("Bienvenue sur AdGestionHub", "Confirmez votre adresse e-mail pour sécuriser votre compte.", "Confirmer mon adresse", url));
    public Task<EmailSendResult> SendPasswordResetAsync(string to, string url) =>
        SendEmailAsync(to, "Réinitialisation de votre mot de passe", Layout("Réinitialisation du mot de passe", "Vous avez demandé à réinitialiser votre mot de passe. Si vous n’êtes pas à l’origine de cette demande, ignorez cet e-mail.", "Choisir un nouveau mot de passe", url));
    public Task<EmailSendResult> SendDocumentAsync(string to, string storeName, string documentNumber, byte[]? pdf = null) =>
        SendAsync(to, $"Votre document {documentNumber}", Layout("Votre document commercial", $"{storeName} vous transmet le document {documentNumber}." + (pdf is null ? "" : " Vous le trouverez en pièce jointe.")),
            pdf is null ? null : new EmailAttachment { Filename = "document.pdf", Content = pdf, ContentType = "application/pdf" });
    public Task<EmailSendResult> SendLowStockAsync(string to, string storeName, string productName, string quantity) =>
        SendEmailAsync(to, "Alerte de stock faible", Layout("Stock faible", $"{storeName} : le stock de {productName} a atteint le seuil d’alerte. Quantité restante : {quantity}."));

    public Task<EmailSendResult> SendLowStockBatchAsync(string to, string storeName, IReadOnlyList<LowStockChange> products)
    {
        var summary = string.Join(" ; ", products.Select(p => $"{p.ProductName} : {p.Quantity}"));
        return SendEmailAsync(to, "Alerte de stock faible", Layout("Stock faible", $"{storeName} : seuil d’alerte atteint pour {summary}."));
    }

    private async Task<EmailSendResult> SendAsync(string to, string subject, string htmlBody, EmailAttachment? attachment)
    {
        if (string.IsNullOrWhiteSpace(configuration["Resend:ApiKey"]))
        {
            logger.LogWarning("Envoi e-mail indisponible : Resend:ApiKey non configurée.");
            return new(false);
        }
        try
        {
            var message = new EmailMessage { From = From, Subject = subject, HtmlBody = htmlBody };
            message.To.Add(to);
            if (attachment != null) message.Attachments = [attachment];
            var response = await resend.EmailSendAsync(message);
            if (!response.Success)
            {
                logger.LogWarning("Resend a refusé l'envoi d'un e-mail.");
                return new(false);
            }
            logger.LogInformation("E-mail accepté par Resend. Identifiant : {MessageId}", response.Content);
            return new(true, response.Content);
        }
        catch (Exception error)
        {
            // Do not log recipient, tokens, content, API key, or provider response bodies.
            logger.LogWarning("Échec de l'envoi Resend ({ErrorType}).", error.GetType().Name);
            return new(false);
        }
    }

    private static string Layout(string heading, string text, string? button = null, string? url = null)
    {
        var action = button is null || url is null ? "" : $"<p style=\"margin:28px 0\"><a href=\"{E(url)}\" style=\"background:#ef6d31;color:#fff;text-decoration:none;padding:12px 20px;border-radius:8px;display:inline-block;font-weight:bold\">{E(button)}</a></p>";
        return $"<!doctype html><html lang=\"fr\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"></head><body style=\"margin:0;background:#f6f5f5;font-family:Arial,sans-serif;color:#292b31\"><table role=\"presentation\" style=\"width:100%;border-collapse:collapse\"><tr><td style=\"padding:24px 12px\"><div style=\"max-width:560px;margin:auto;background:#fff;border-radius:12px;padding:28px\"><p style=\"color:#e65e25;font-weight:bold\">AD Gestion Hub</p><h1 style=\"font-size:22px\">{E(heading)}</h1><p style=\"line-height:1.6\">{E(text)}</p>{action}<p style=\"color:#6f737d;font-size:12px\">Cet e-mail transactionnel a été envoyé par AdGestionHub.</p></div></td></tr></table></body></html>";
    }
}
