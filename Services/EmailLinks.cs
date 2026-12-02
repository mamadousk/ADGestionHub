namespace AdGestionHub.Services;

// Never build credential-bearing links from the incoming Host header.
public sealed class EmailLinks(IConfiguration configuration, IWebHostEnvironment environment, ILogger<EmailLinks> logger)
{
    public string? Absolute(string? path)
    {
        var configured = configuration["App:PublicBaseUrl"];
        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith('/') || path.StartsWith("//") || path.Contains('\\') ||
            !Uri.TryCreate(configured, UriKind.Absolute, out var root) ||
            (!string.Equals(root.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
             !(environment.IsDevelopment() && string.Equals(root.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))) ||
            !string.IsNullOrEmpty(root.UserInfo) || root.AbsolutePath != "/" || !string.IsNullOrEmpty(root.Query) || !string.IsNullOrEmpty(root.Fragment))
        {
            logger.LogWarning("Lien e-mail indisponible : configurez App:PublicBaseUrl (origine HTTPS publique).");
            return null;
        }
        return new Uri(root, path).AbsoluteUri;
    }
}
