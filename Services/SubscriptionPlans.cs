using System;
using System.Collections.Generic;
using System.Linq;

namespace AdGestionHub.Services;

/// A single cell of the plan comparison. Values are either included / excluded,
/// or a short qualifier such as "4 comptes" that differs from one plan to another.
public sealed record PlanCell(bool Included, string? Fr = null, string? En = null)
{
    public static PlanCell Yes { get; } = new(true);
    public static PlanCell No { get; } = new(false);

    public static PlanCell Text(string fr, string en) => new(true, fr, en);

    public string? Label(bool english) => english ? En : Fr;
}

public sealed record PlanFeature(string LabelFr, string LabelEn, PlanCell Free, PlanCell Pro, PlanCell Business)
{
    public string Label(bool english) => english ? LabelEn : LabelFr;

    public PlanCell Cell(string planCode) => planCode switch
    {
        SubscriptionPlans.Business => Business,
        SubscriptionPlans.Pro => Pro,
        _ => Free
    };
}

/// The commercial offer shown on the public page: three tiers, billed monthly or
/// yearly, the yearly option giving two months for free on every paid tier.
public sealed record SubscriptionPlan(
    string Code, string NameFr, string NameEn, string TaglineFr, string TaglineEn,
    decimal MonthlyUsd, decimal YearlyUsd, string AudienceFr, string AudienceEn,
    IReadOnlyList<string> HighlightsFr, IReadOnlyList<string> HighlightsEn, bool Featured = false,
    string? BadgeFr = null, string? BadgeEn = null)
{
    public string Name(bool english) => english ? NameEn : NameFr;
    public string Tagline(bool english) => english ? TaglineEn : TaglineFr;
    public string Audience(bool english) => english ? AudienceEn : AudienceFr;
    public IReadOnlyList<string> Highlights(bool english) => english ? HighlightsEn : HighlightsFr;
    public string? Badge(bool english) => english ? BadgeEn : BadgeFr;
    public bool Free => MonthlyUsd == 0;
    public decimal MonthlyEquivalentOnYearly => YearlyUsd / 12m;

    /// Months offered by paying yearly (2 months on every paid tier).
    public int FreeMonthsOnYearly => MonthlyUsd == 0 ? 0 : (int)decimal.Round((MonthlyUsd * 12m - YearlyUsd) / MonthlyUsd);
}

public static class SubscriptionPlans
{
    public const string Free = "free";
    public const string Pro = "pro";
    public const string Business = "business";

    public static IReadOnlyList<SubscriptionPlan> All { get; } = Array.AsReadOnly(new[]
    {
        new SubscriptionPlan(
            Free, "Accès gratuit", "Free access",
            "Pour démarrer la caisse et suivre votre activité.",
            "To start selling and follow your activity.",
            0m, 0m,
            "Commerces qui débutent ou qui enregistrent moins de 100 ventes par mois.",
            "Shops getting started or recording fewer than 100 sales a month.",
            [
                "Caisse, reçus et encaissements",
                "Catalogue et alertes de stock",
                "Clients et créances",
                "Dépenses et moyens de paiement"
            ],
            [
                "Till, receipts and collections",
                "Catalogue and stock alerts",
                "Customers and receivables",
                "Expenses and payment methods"
            ]),

        new SubscriptionPlan(
            Pro, "Pro", "Pro",
            "Pour facturer, déléguer et suivre les chiffres.",
            "To invoice, delegate and follow the numbers.",
            9m, 90m,
            "Boutiques, quincailleries et distributeurs avec une petite équipe.",
            "Shops, hardware stores and distributors with a small team.",
            [
                "Tout l’accès gratuit",
                "Factures PDF avec votre logo",
                "Jusqu’à 4 comptes employés",
                "Tableau de bord, rapports et exports",
                "Rôles et permissions par employé"
            ],
            [
                "Everything in Free",
                "PDF invoices with your logo",
                "Up to 4 staff accounts",
                "Dashboard, reports and exports",
                "Roles and permissions per staff member"
            ],
            Featured: true, BadgeFr: "Le plus choisi", BadgeEn: "Most popular"),

        new SubscriptionPlan(
            Business, "Business", "Business",
            "Pour les enseignes qui veulent tout piloter.",
            "For stores that want to steer everything.",
            19m, 190m,
            "Enseignes multi-comptoirs, grossistes et entreprises de 5 employés et plus.",
            "Multi-counter stores, wholesalers and businesses with 5 staff or more.",
            [
                "Tout l’accès Pro",
                "Comptes employés illimités",
                "Journal d’activité et traçabilité complète",
                "Bénéfice et coûts de revient",
                "Accompagnement WhatsApp dédié"
            ],
            [
                "Everything in Pro",
                "Unlimited staff accounts",
                "Activity log and full traceability",
                "Profit and cost of goods",
                "Dedicated WhatsApp support"
            ])
    });

    public static IReadOnlyList<PlanFeature> Features { get; } = Array.AsReadOnly(new[]
    {
        new PlanFeature("Caisse, reçus et encaissements", "Till, receipts and collections",
            PlanCell.Yes, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Factures PDF avec votre logo", "PDF invoices with your logo",
            PlanCell.No, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Catalogue produits et alertes de stock", "Product catalogue and stock alerts",
            PlanCell.Text("100 produits", "100 products"), PlanCell.Text("1 000 produits", "1,000 products"),
            PlanCell.Text("Illimité", "Unlimited")),
        new PlanFeature("Clients, créances et relances", "Customers, receivables and follow-up",
            PlanCell.Yes, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Dépenses, devises CDF / USD", "Expenses, CDF / USD currencies",
            PlanCell.Yes, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Comptes employés", "Staff accounts",
            PlanCell.Text("1 compte", "1 account"), PlanCell.Text("4 comptes", "4 accounts"),
            PlanCell.Text("Illimité", "Unlimited")),
        new PlanFeature("Rôles et permissions", "Roles and permissions",
            PlanCell.No, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Tableau de bord et rapports", "Dashboard and reports",
            PlanCell.No, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Exports Excel et CSV", "Excel and CSV exports",
            PlanCell.No, PlanCell.Yes, PlanCell.Yes),
        new PlanFeature("Bénéfice et coûts de revient", "Profit and cost of goods",
            PlanCell.No, PlanCell.No, PlanCell.Yes),
        new PlanFeature("Journal d’activité", "Activity log",
            PlanCell.No, PlanCell.No, PlanCell.Yes),
        new PlanFeature("Accompagnement", "Support",
            PlanCell.Text("E-mail", "Email"), PlanCell.Text("E-mail prioritaire", "Priority email"),
            PlanCell.Text("WhatsApp dédié", "Dedicated WhatsApp"))
    });

    public static SubscriptionPlan ByCode(string? code) =>
        All.FirstOrDefault(plan => string.Equals(plan.Code, code, StringComparison.OrdinalIgnoreCase)) ?? All[0];

    /// Yearly saving expressed in months, identical on every paid tier.
    public static int FreeMonthsWhenYearly { get; } = 2;
}
