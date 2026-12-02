namespace AdGestionHub.Services;

// Accepted by the provider is not the same as delivered to the inbox.
public sealed record EmailSendResult(bool Accepted, Guid? MessageId = null);

public interface IEmailService
{
    Task<EmailSendResult> SendEmailAsync(string to, string subject, string htmlBody);
    Task<EmailSendResult> SendConfirmationAsync(string to, string url);
    Task<EmailSendResult> SendPasswordResetAsync(string to, string url);
    Task<EmailSendResult> SendDocumentAsync(string to, string storeName, string documentNumber, byte[]? pdf = null);
    Task<EmailSendResult> SendLowStockAsync(string to, string storeName, string productName, string quantity);
    Task<EmailSendResult> SendLowStockBatchAsync(string to, string storeName, IReadOnlyList<LowStockChange> products);
}
