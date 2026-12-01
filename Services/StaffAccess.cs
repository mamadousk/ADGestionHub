using AdGestionHub.Data;
using AdGestionHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Services;

// Persisted bits: never reuse an old value for a different feature.
[Flags]
public enum StaffPermission
{
    None = 0,
    Sell = 1 << 0,
    SalesHistory = 1 << 1,
    Catalogue = 1 << 2,
    Clients = 1 << 3,
    SalePayments = 1 << 4,
    Expenses = 1 << 5,
    Dashboard = 1 << 6,
    Reports = 1 << 7,
    Profit = 1 << 8
}

public sealed record StaffFeature(string Code, StaffPermission Permission, string Name, string Description, string Icon, bool Sensitive = false, string? NameEn = null, string? DescriptionEn = null);
public sealed record StaffProfile(string Name, string Description, string Icon, StaffPermission Permissions, string? NameEn = null, string? DescriptionEn = null);

public static class StaffAccessRules
{
    public const string EmployeeRole = "Employé";
    public const string Sell = "staff.sale.create";
    public const string SalesHistory = "staff.sale.history";
    public const string SaleDocuments = "staff.sale.documents";
    public const string Catalogue = "staff.catalogue";
    public const string Clients = "staff.clients";
    public const string SalePayments = "staff.sale.payments";
    public const string Expenses = "staff.expenses";
    public const string Dashboard = "staff.dashboard";
    public const string Reports = "staff.reports";
    public const string Profit = "staff.profit";

    public const StaffPermission Cashier = StaffPermission.Sell;
    public const StaffPermission SalesAndStock = Cashier | StaffPermission.Catalogue | StaffPermission.Clients;
    public const StaffPermission SalesLead = SalesAndStock | StaffPermission.SalesHistory | StaffPermission.SalePayments | StaffPermission.Dashboard;
    // Frozen to the original employee access; future preset changes must not alter migrated accounts.
    public const StaffPermission Legacy = StaffPermission.Sell | StaffPermission.SalesHistory | StaffPermission.Catalogue
        | StaffPermission.Clients | StaffPermission.SalePayments | StaffPermission.Expenses | StaffPermission.Dashboard;
    public const StaffPermission All = Legacy | StaffPermission.Reports | StaffPermission.Profit;

    public static IReadOnlyList<StaffFeature> Features { get; } = Array.AsReadOnly(new StaffFeature[]
    {
        new(Sell, StaffPermission.Sell, "Réaliser des ventes", "Utiliser la caisse et imprimer les reçus de ses propres ventes.", "shopping-bag",
            NameEn: "Make sales", DescriptionEn: "Use the till and print receipts for their own sales."),
        new(SalesHistory, StaffPermission.SalesHistory, "Historique des ventes", "Consulter les ventes et reçus de toute l’entreprise, avec leurs montants.", "receipt", true,
            NameEn: "Sales history", DescriptionEn: "View the whole business’s sales and receipts, with their amounts."),
        new(Catalogue, StaffPermission.Catalogue, "Catalogue et stock", "Consulter les produits, les quantités et les mouvements, sans prix d’achat.", "package",
            NameEn: "Catalogue and stock", DescriptionEn: "View products, quantities and movements, without purchase prices."),
        new(Clients, StaffPermission.Clients, "Répertoire clients", "Consulter, créer et modifier les fiches clients, et les sélectionner en caisse.", "users",
            NameEn: "Customer directory", DescriptionEn: "View, create and edit customer records, and pick them at the till."),
        new(SalePayments, StaffPermission.SalePayments, "Règlements sur ventes", "Enregistrer un versement après la vente. Nécessite l’historique des ventes.", "wallet",
            NameEn: "Payments on sales", DescriptionEn: "Record a payment after the sale. Requires sales history."),
        new(Expenses, StaffPermission.Expenses, "Dépenses", "Saisir et consulter les dépenses, sans les corriger ni les supprimer.", "wallet", true,
            NameEn: "Expenses", DescriptionEn: "Enter and view expenses, without correcting or deleting them."),
        new(Dashboard, StaffPermission.Dashboard, "Tableau de bord", "Voir le chiffre d’affaires et les tendances des ventes de l’entreprise.", "layout-dashboard", true,
            NameEn: "Dashboard", DescriptionEn: "See the business’s revenue and sales trends."),
        new(Reports, StaffPermission.Reports, "Rapports et exports", "Consulter et exporter les chiffres, dont les dépenses, créances et coûts de stock.", "bar-chart-3", true,
            NameEn: "Reports and exports", DescriptionEn: "View and export figures, including expenses, receivables and stock costs."),
        new(Profit, StaffPermission.Profit, "Voir les bénéfices", "Voir le bénéfice dans les rubriques autorisées. Nécessite le tableau de bord, l’historique des ventes ou les rapports.", "bar-chart-3", true,
            NameEn: "View profit", DescriptionEn: "See profit in the sections allowed. Requires the dashboard, sales history or reports.")
    });

    public static IReadOnlyList<StaffProfile> Profiles { get; } = Array.AsReadOnly(new StaffProfile[]
    {
        new("Caisse uniquement", "Ventes et reçus personnels, sans historique global ni chiffre d’affaires.", "shopping-bag", Cashier,
            "Till only", "Own sales and receipts, without global history or revenue."),
        new("Vente et stock", "La caisse, le catalogue en lecture seule et le répertoire clients.", "package", SalesAndStock,
            "Sales and stock", "The till, the catalogue in read-only mode and the customer directory."),
        new("Responsable des ventes", "Ventes, clients, stock, règlements et chiffre d’affaires.", "bar-chart-3", SalesLead,
            "Sales lead", "Sales, customers, stock, payments and revenue.")
    });

    public static bool Has(this StaffPermission granted, StaffPermission required) => (granted & required) == required;

    public static IEnumerable<string> Codes(StaffPermission permissions) => Features.Where(feature => permissions.Has(feature.Permission)).Select(feature => feature.Code);

    public static string ProfileName(StaffPermission permissions, bool english = false) => permissions switch
    {
        StaffPermission.None => english ? "No business access" : "Aucun accès métier",
        Legacy => english ? "Multi-skilled team" : "Équipe polyvalente",
        _ => Profiles.FirstOrDefault(profile => profile.Permissions == permissions) is { } profile
            ? (english ? profile.NameEn ?? profile.Name : profile.Name)
            : english ? "Custom" : "Sur mesure"
    };

    public static string FeatureName(this StaffFeature feature, bool english = false) => english ? feature.NameEn ?? feature.Name : feature.Name;
    public static string FeatureDescription(this StaffFeature feature, bool english = false) => english ? feature.DescriptionEn ?? feature.Description : feature.Description;
    public static string DisplayName(this StaffProfile profile, bool english = false) => english ? profile.NameEn ?? profile.Name : profile.Name;
    public static string DisplayDescription(this StaffProfile profile, bool english = false) => english ? profile.DescriptionEn ?? profile.Description : profile.Description;

    // NULL is reserved for accounts created before configurable access. An explicit zero never falls back.
    public static StaffPermission FromStored(int? mask)
    {
        if (mask == null) return Legacy;
        var permissions = (StaffPermission)mask.Value;
        return IsValid(permissions) ? permissions : StaffPermission.None;
    }

    public static bool TryParse(IReadOnlyList<string>? codes, out StaffPermission permissions)
    {
        permissions = StaffPermission.None;
        if (codes == null || codes.Count > Features.Count) return false;
        foreach (var code in codes)
        {
            var feature = Features.FirstOrDefault(feature => feature.Code == code);
            if (feature == null || permissions.Has(feature.Permission)) return false;
            permissions |= feature.Permission;
        }
        return IsValid(permissions);
    }

    public static void AddPolicies(AuthorizationOptions options)
    {
        foreach (var feature in Features)
        {
            options.AddPolicy(feature.Code, policy => policy.RequireRole("Admin", EmployeeRole)
                .AddRequirements(new StaffAccessRequirement(feature.Permission)));
        }
        options.AddPolicy(SaleDocuments, policy => policy.RequireRole("Admin", EmployeeRole)
            .AddRequirements(new StaffAccessRequirement(StaffPermission.Sell | StaffPermission.SalesHistory)));
    }

    private static bool IsValid(StaffPermission permissions) => (permissions & ~All) == 0
        && (!permissions.Has(StaffPermission.SalePayments) || permissions.Has(StaffPermission.SalesHistory))
        && (!permissions.Has(StaffPermission.Profit) || (permissions & (StaffPermission.Dashboard | StaffPermission.SalesHistory | StaffPermission.Reports)) != StaffPermission.None);
}

// Scoped to one HTTP request. Never use an access mask from a sign-in cookie or from form data.
public sealed class StaffAccess(ApplicationDbContext db, IBoutiqueService boutiques, IHttpContextAccessor http, UserManager<ApplicationUser> users)
{
    private Task<StaffPermission>? current;

    public Task<StaffPermission> CurrentAsync() => current ??= LoadAsync();

    private async Task<StaffPermission> LoadAsync()
    {
        var context = http.HttpContext;
        if (context?.User.Identity?.IsAuthenticated != true || context.User.IsInRole("SuperAdmin")) return StaffPermission.None;
        var admin = context.User.IsInRole("Admin");
        if (!admin && !context.User.IsInRole(StaffAccessRules.EmployeeRole)) return StaffPermission.None;
        if (await boutiques.GetCurrentBoutiqueAsync() is not { IsActive: true } shop) return StaffPermission.None;
        if (admin) return StaffAccessRules.All;
        var userId = users.GetUserId(context.User);
        var member = await db.Users.AsNoTracking().Where(user => user.Id == userId && user.BoutiqueId == shop.Id)
            .Select(user => new { user.StaffAccessMask }).SingleOrDefaultAsync(context.RequestAborted);
        return member == null ? StaffPermission.None : StaffAccessRules.FromStored(member.StaffAccessMask);
    }
}

public sealed record StaffAccessRequirement(StaffPermission AnyOf) : IAuthorizationRequirement;

public sealed class StaffAccessHandler(StaffAccess access) : AuthorizationHandler<StaffAccessRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, StaffAccessRequirement requirement)
    {
        if (((await access.CurrentAsync()) & requirement.AnyOf) != StaffPermission.None)
            context.Succeed(requirement);
    }
}
