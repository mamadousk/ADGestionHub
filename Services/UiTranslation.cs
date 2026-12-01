using System;
using System.Collections.Generic;

namespace AdGestionHub.Services;

/// Translates server-side messages (validation errors and business rules) that are
/// written in French in the source and shown as-is on English pages. Keys are the
/// French text exactly as produced, so the French rendering never changes.
public static class UiTranslation
{
    private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        // --- Commerce rules: sales, payments, stock ---
        ["Seul l'administrateur peut appliquer une remise."] = "Only an administrator can apply a discount.",
        ["La remise ne peut pas dépasser le sous-total."] = "The discount cannot exceed the subtotal.",
        ["Sélectionnez un client ou saisissez son nom pour suivre le montant restant."] =
            "Select a customer or enter their name to track the remaining balance.",
        ["Cette vente comporte un règlement. Son annulation et son remboursement ne sont pas gérés en V1."] =
            "This sale already has a payment. Voiding and refunding it are not handled in V1.",
        ["Indiquez un motif d'annulation (300 caractères au maximum)."] =
            "Enter a void reason (300 characters maximum).",
        ["Indiquez le motif de l'encaissement et une devise valide."] =
            "Enter the reason for the receipt and a valid currency.",
        ["Seuls les règlements en CDF et USD sont disponibles dans cette version."] =
            "Only CDF and USD payments are available in this version.",
        ["Sélectionnez un client de votre entreprise."] = "Select a customer from your business.",
        ["Un des produits n'est plus disponible dans le catalogue de votre entreprise."] =
            "One of the products is no longer available in your catalog.",
        ["Le total a changé (prix ou taux). Vérifiez le montant actualisé avant de confirmer."] =
            "The total has changed (price or rate). Check the updated amount before confirming.",
        ["Choisissez le CDF ou l'USD."] = "Choose CDF or USD.",
        ["Configurez le taux CDF/USD pour enregistrer dans cette devise."] =
            "Set the CDF/USD rate to record in this currency.",
        ["Configurez le taux CDF/USD dans les paramètres pour utiliser l'autre devise."] =
            "Set the CDF/USD rate in the settings to use the other currency.",
        ["La séquence de numérotation est épuisée. Contactez l'assistance."] =
            "The numbering sequence is exhausted. Contact support.",
        ["Un règlement partiel doit être supérieur à zéro et inférieur au total."] =
            "A partial payment must be greater than zero and less than the total.",
        ["Choisissez l'état du règlement."] = "Choose the payment status.",
        ["Mouvement de stock invalide."] = "Invalid stock movement.",
        ["Le taux doit être positif et comporter au plus six décimales (1 USD = X CDF)."] =
            "The rate must be positive with at most six decimals (1 USD = X CDF).",
        ["Sélectionnez un moyen de paiement valide."] = "Select a valid payment method.",
        ["Choisissez une image PNG ou JPEG de 2 Mo maximum."] = "Choose a PNG or JPEG image of 2 MB maximum.",
        ["Le logo doit mesurer au maximum 2 048 pixels par côté."] = "The logo must be at most 2,048 pixels per side.",

        // --- Composite catalogs and settings ---
        ["Ce client a un historique et doit rester dans le répertoire."] =
            "This customer has a history and must stay in the directory.",
        ["Indiquez une date de dépense non future."] = "Enter an expense date that is not in the future.",
        ["La devise historique de cette dépense ne peut pas être modifiée."] =
            "The legacy currency of this expense cannot be changed.",
        ["Choisissez une devise configurée pour votre entreprise."] = "Choose a currency configured for your business.",
        ["Ramenez le stock à zéro avant d'archiver cet article."] = "Bring the stock to zero before archiving this item.",
        ["La devise du catalogue a changé. Vérifiez les prix avant de réessayer."] =
            "The catalog currency has changed. Check the prices before trying again.",
        ["Le catalogue V1 est disponible en CDF et en USD."] = "The V1 catalog is available in CDF and USD.",
        ["La devise du catalogue ne peut plus être modifiée après l'ajout d'un produit ou d'une opération."] =
            "The catalog currency can no longer be changed after a product or a transaction has been added.",
        ["Ajoutez jusqu'à 8 moyens de paiement, un par ligne (50 caractères chacun)."] =
            "Add up to 8 payment methods, one per line (50 characters each).",

        // --- Form validation (French attributes) ---
        ["Le nom de l'entreprise est obligatoire."] = "The business name is required.",
        ["Numéro de téléphone invalide."] = "Invalid phone number.",
        ["L'adresse e-mail est obligatoire."] = "The email address is required.",
        ["L’e-mail est obligatoire."] = "The email address is required.",
        ["Adresse e-mail invalide."] = "Invalid email address.",
        ["Email invalide."] = "Invalid email address.",
        ["L'email ou le nom d'utilisateur est obligatoire."] = "The email or the username is required.",
        ["L’identifiant est obligatoire."] = "The username is required.",
        ["Le mot de passe est obligatoire."] = "The password is required.",
        ["Utilisez au moins 8 caractères."] = "Use at least 8 characters.",
        ["Les mots de passe ne correspondent pas."] = "The passwords do not match.",
        ["Le mot de passe doit contenir au moins 8 caractères, une majuscule, une minuscule, un chiffre et un caractère spécial."] =
            "The password must contain at least 8 characters, an upper case, a lower case, a digit and a special character.",
        ["Le mot de passe doit comporter au moins 8 caractères."] = "The password must be at least 8 characters long.",
        ["Le nom du magasin est obligatoire."] = "The store name is required.",
        ["Le nom du produit est obligatoire."] = "The product name is required.",
        ["Le nom du client est obligatoire."] = "The customer name is required.",
        ["Le nom est obligatoire."] = "The name is required.",
        ["Le nom ne peut pas dépasser 200 caractères."] = "The name cannot exceed 200 characters.",
        ["La description est obligatoire."] = "The description is required.",
        ["La description ne peut pas dépasser 250 caractères."] = "The description cannot exceed 250 characters.",
        ["La catégorie est obligatoire."] = "The category is required.",
        ["Le prix d'achat doit être positif ou nul."] = "The purchase price must be zero or positive.",
        ["Le prix de vente doit être positif ou nul."] = "The selling price must be zero or positive.",
        ["Le seuil d'alerte doit être positif ou nul."] = "The alert threshold must be zero or positive.",
        ["La quantité doit être positive ou nulle."] = "The quantity must be zero or positive.",
        ["La quantité doit être comprise entre 1 et 100 000."] = "The quantity must be between 1 and 100,000.",
        ["Le montant est obligatoire."] = "The amount is required.",
        ["Le montant doit être supérieur à 0."] = "The amount must be greater than 0.",
        ["Saisissez un montant supérieur à zéro."] = "Enter an amount greater than zero.",
        ["Le montant réglé est invalide."] = "The paid amount is invalid.",
        ["La remise est invalide."] = "The discount is invalid.",
        ["Le taux de TVA doit être compris entre 0 et 100."] = "The VAT rate must be between 0 and 100.",
        ["Saisissez un taux strictement positif."] = "Enter a rate strictly greater than zero.",
        ["Saisissez un titre."] = "Enter a title.",
        ["Le titre ne doit pas dépasser 120 caractères."] = "The title cannot exceed 120 characters.",
        ["Saisissez le message du pop-up."] = "Enter the pop-up message.",
        ["Le message ne doit pas dépasser 6 000 caractères."] = "The message cannot exceed 6,000 characters.",
        ["Choisissez une durée de 1 à 720 heures."] = "Choose a duration from 1 to 720 hours.",
        ["Indiquez le motif du mouvement."] = "Enter the reason for the movement.",
        ["Sélectionnez un produit pour chaque ligne."] = "Select a product for each line.",
        ["Erreur technique"] = "Technical error",
    };

    /// Returns the English wording for a French server-side message, or the original
    /// message when no translation is known (catalog data, user text, unknown rules).
    public static string ToEnglish(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return message ?? "";
        if (English.TryGetValue(message, out var translated)) return translated;
        if (message.StartsWith("Le {0} doit comporter au moins", StringComparison.Ordinal))
            return "The {0} must be at least {2} and at most {1} characters long.";
        return message;
    }

    /// Language-aware variant used by controllers and views.
    public static string Localize(string? message, bool english) => english ? ToEnglish(message) : message ?? "";
}
