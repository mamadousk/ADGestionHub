namespace AdGestionHub.Services;

// Reference data only: enabling a currency requires end-to-end commerce support.
// Names and currency metadata: Unicode CLDR/Babel 2.19; dialling codes: libphonenumber.
public sealed record AfricanCountry(string Code, string NameFr, string NameEn, string CallingCode,
    string CurrencyCode, int CurrencyDecimals);

public static class AfricanCountryCatalog
{
    private static readonly IReadOnlyList<AfricanCountry> Entries = Array.AsReadOnly(new AfricanCountry[]
    {
        new("ZA", "Afrique du Sud", "South Africa", "+27", "ZAR", 2),
        new("DZ", "Algérie", "Algeria", "+213", "DZD", 2),
        new("AO", "Angola", "Angola", "+244", "AOA", 2),
        new("BW", "Botswana", "Botswana", "+267", "BWP", 2),
        new("BF", "Burkina Faso", "Burkina Faso", "+226", "XOF", 0),
        new("BI", "Burundi", "Burundi", "+257", "BIF", 0),
        new("BJ", "Bénin", "Benin", "+229", "XOF", 0),
        new("CM", "Cameroun", "Cameroon", "+237", "XAF", 0),
        new("CV", "Cap-Vert", "Cape Verde", "+238", "CVE", 2),
        new("KM", "Comores", "Comoros", "+269", "KMF", 0),
        new("CI", "Côte d’Ivoire", "Côte d’Ivoire", "+225", "XOF", 0),
        new("DJ", "Djibouti", "Djibouti", "+253", "DJF", 0),
        new("SZ", "Eswatini", "Eswatini", "+268", "SZL", 2),
        new("GA", "Gabon", "Gabon", "+241", "XAF", 0),
        new("GM", "Gambie", "Gambia", "+220", "GMD", 2),
        new("GH", "Ghana", "Ghana", "+233", "GHS", 2),
        new("GN", "Guinée", "Guinea", "+224", "GNF", 0),
        new("GQ", "Guinée équatoriale", "Equatorial Guinea", "+240", "XAF", 0),
        new("GW", "Guinée-Bissau", "Guinea-Bissau", "+245", "XOF", 0),
        new("KE", "Kenya", "Kenya", "+254", "KES", 2),
        new("LS", "Lesotho", "Lesotho", "+266", "LSL", 2),
        new("LR", "Liberia", "Liberia", "+231", "LRD", 2),
        new("LY", "Libye", "Libya", "+218", "LYD", 3),
        new("MG", "Madagascar", "Madagascar", "+261", "MGA", 0),
        new("MW", "Malawi", "Malawi", "+265", "MWK", 2),
        new("ML", "Mali", "Mali", "+223", "XOF", 0),
        new("MA", "Maroc", "Morocco", "+212", "MAD", 2),
        new("MU", "Maurice", "Mauritius", "+230", "MUR", 2),
        new("MR", "Mauritanie", "Mauritania", "+222", "MRU", 2),
        new("MZ", "Mozambique", "Mozambique", "+258", "MZN", 2),
        new("NA", "Namibie", "Namibia", "+264", "NAD", 2),
        new("NE", "Niger", "Niger", "+227", "XOF", 0),
        new("NG", "Nigeria", "Nigeria", "+234", "NGN", 2),
        new("UG", "Ouganda", "Uganda", "+256", "UGX", 0),
        new("RW", "Rwanda", "Rwanda", "+250", "RWF", 0),
        new("CF", "République centrafricaine", "Central African Republic", "+236", "XAF", 0),
        new("CG", "République du Congo", "Republic of the Congo", "+242", "XAF", 0),
        new("CD", "République démocratique du Congo", "Democratic Republic of the Congo", "+243", "CDF", 2),
        new("ST", "Sao Tomé-et-Principe", "São Tomé & Príncipe", "+239", "STN", 2),
        new("SC", "Seychelles", "Seychelles", "+248", "SCR", 2),
        new("SL", "Sierra Leone", "Sierra Leone", "+232", "SLE", 2),
        new("SO", "Somalie", "Somalia", "+252", "SOS", 0),
        new("SD", "Soudan", "Sudan", "+249", "SDG", 2),
        new("SS", "Soudan du Sud", "South Sudan", "+211", "SSP", 2),
        new("SN", "Sénégal", "Senegal", "+221", "XOF", 0),
        new("TZ", "Tanzanie", "Tanzania", "+255", "TZS", 2),
        new("TD", "Tchad", "Chad", "+235", "XAF", 0),
        new("TG", "Togo", "Togo", "+228", "XOF", 0),
        new("TN", "Tunisie", "Tunisia", "+216", "TND", 3),
        new("ZM", "Zambie", "Zambia", "+260", "ZMW", 2),
        new("ZW", "Zimbabwe", "Zimbabwe", "+263", "ZWG", 2),
        new("EG", "Égypte", "Egypt", "+20", "EGP", 2),
        new("ER", "Érythrée", "Eritrea", "+291", "ERN", 2),
        new("ET", "Éthiopie", "Ethiopia", "+251", "ETB", 2),
    });

    public static IReadOnlyList<AfricanCountry> All => Entries;
    public static AfricanCountry? Find(string? code) => Entries.FirstOrDefault(country =>
        string.Equals(country.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));

    // A currency can be shared by several countries; keep one option per currency code.
    public static string CurrencyLabel(string code, bool isEnglish, string? preferredCountryCode = null)
    {
        var preferred = Find(preferredCountryCode);
        if (preferred != null && string.Equals(preferred.CurrencyCode, code, StringComparison.OrdinalIgnoreCase))
            return $"{(isEnglish ? preferred.NameEn : preferred.NameFr)} — {code}";
        var countries = Entries.Where(country => string.Equals(country.CurrencyCode, code, StringComparison.OrdinalIgnoreCase))
            .Select(country => isEnglish ? country.NameEn : country.NameFr).ToArray();
        if (countries.Length > 0) return $"{string.Join(", ", countries)} — {code}";
        var currency = CountryProfileCatalog.AllCurrencies.FirstOrDefault(item =>
            string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase));
        return currency is null ? code : (isEnglish ? currency.NameEn : currency.NameFr);
    }
}
