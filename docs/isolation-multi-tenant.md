# Vérification de l'isolation multi-tenant

L'unité de partage est la boutique : un administrateur et les employés autorisés d'une même boutique partagent les données prévues par leurs permissions. Un SuperAdmin conserve ses accès d'administration globale. Les identifiants métier sont globaux par table et ne sont pas des autorisations.

## Contrôles en place

Les contrôleurs obtiennent la boutique depuis l'identité authentifiée en base. Les écritures passant par `CommerceWriter.ExecuteAsync` vérifient en outre l'appartenance en base avant et après le verrou de boutique. Le stock, la consultation du journal et les notifications de stock contrôlent également la boutique ; une notification refusée n'annule pas une vente déjà enregistrée. Les rapports métier vérifient l'appartenance ; le rôle SuperAdmin conserve un accès explicite aux rapports d'administration. Les requêtes doivent continuer à filtrer par `BoutiqueId`, y compris lors de l'utilisation directe du contexte EF. Les paramètres métier d'un rapport doivent correspondre à sa boutique.

Ces vérifications ne remplacent ni les politiques de rôle et permissions, ni les filtres de requête explicites, ni l'examen des nouveaux points d'entrée. Il n'y a pas de filtre EF global : l'enregistrement anonyme, Identity, les données publiques et le SuperAdmin nécessitent des périmètres distincts. Ne pas passer un identifiant de boutique fourni par le client comme preuve d'autorisation. Les appels système futurs doivent définir leur propre contexte de confiance explicite plutôt que contourner cette vérification.

## Données historiques

`tools/audit-tenant-integrity.sql` est un diagnostic SQL Server en lecture seule, destiné à une copie ou à une exécution autorisée avec un compte SELECT. Il compte notamment les boutiques manquantes et les liens entre boutiques. Les références produit historiques manquantes ne signifient pas automatiquement une fuite : elles peuvent correspondre à des produits supprimés auparavant. Examiner chaque anomalie avant toute correction manuelle ; ne jamais attribuer ni supprimer automatiquement une donnée sur la seule base de ce résultat.

Les relations non composites ne garantissent pas toutes l'égalité des boutiques au niveau de la base. Aucune contrainte ou migration n'a été ajoutée ici, afin de ne pas bloquer les données historiques sans diagnostic préalable. Après le diagnostic, concevoir et tester une migration additive et une procédure de traitement validée pour les anomalies, sans réinitialiser les clés. Les filtres globaux EF et, si approprié au déploiement, les protections supplémentaires au niveau de la base restent à étudier et tester séparément ; aucun ne doit être l'unique mécanisme d'autorisation.

## Recette avant déploiement

Avec .NET 10 et une base de test jetable :

```sh
dotnet build AdGestionHub.slnx
dotnet run --project tests/CommerceSmoke
python3 tests/http_smoke.py
python3 tests/tenant_integrity_sql_test.py
node --test tests/trade.test.cjs tests/country-defaults.test.cjs tests/password-visibility.test.cjs
```

Le parcours HTTP crée des comptes et une base SQLite jetables. Il teste les accès et modifications croisés, les identifiants falsifiés, les ventes, les rapports et les tableaux de bord. Le scénario métier teste aussi les appels directs aux services. La CI contient un scénario supplémentaire sur SQL Server jetable via `ADGH_SMOKE_SQLSERVER` ; exécuter également ces vérifications sur une copie représentative de la configuration de production. Le script de diagnostic n'est pas exécuté automatiquement et ne doit pas être confondu avec une correction.
