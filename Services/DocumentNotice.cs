namespace AdGestionHub.Services;

public static class DocumentNotice
{
    public static string For(string? country, bool english) =>
        string.Equals(country, "CD", StringComparison.OrdinalIgnoreCase)
            ? (english ? "Ordinary commercial document — not DGI-standardised." : "Document commercial ordinaire — non normalisé DGI.")
            : (english ? "Ordinary commercial document — local fiscal compliance is not guaranteed." : "Document commercial ordinaire — conformité fiscale locale non garantie.");
}
