-- SQL Server, lecture seule. Exécuter avec un compte disposant uniquement de SELECT,
-- sur une copie ou après validation de l'exploitant. Aucun identifiant ni aucune donnée
-- ne sont modifiés. Les résultats sont des nombres, pas une attribution automatique.
-- Sauvegarder et analyser les anomalies avant toute future contrainte ou migration.
SELECT 'Products sans boutique' AS Controle, COUNT_BIG(*) AS Anomalies FROM dbo.Products WHERE BoutiqueId IS NULL
UNION ALL SELECT 'Expenses sans boutique', COUNT_BIG(*) FROM dbo.Expenses WHERE BoutiqueId IS NULL
UNION ALL SELECT 'Sale vers client autre boutique', COUNT_BIG(*) FROM dbo.Sales s JOIN dbo.Clients c ON c.Id = s.ClientId WHERE s.BoutiqueId <> c.BoutiqueId
UNION ALL SELECT 'Quote vers client autre boutique', COUNT_BIG(*) FROM dbo.Quotes q JOIN dbo.Clients c ON c.Id = q.ClientId WHERE q.BoutiqueId <> c.BoutiqueId
UNION ALL SELECT 'Debt vers client autre boutique', COUNT_BIG(*) FROM dbo.Debts d JOIN dbo.Clients c ON c.Id = d.ClientId WHERE d.BoutiqueId <> c.BoutiqueId
UNION ALL SELECT 'Debt client introuvable', COUNT_BIG(*) FROM dbo.Debts d LEFT JOIN dbo.Clients c ON c.Id = d.ClientId WHERE d.ClientId IS NOT NULL AND c.Id IS NULL
UNION ALL SELECT 'SaleItem et vente de boutiques différentes', COUNT_BIG(*) FROM dbo.SaleItems i JOIN dbo.Sales s ON s.Id = i.SaleId WHERE i.BoutiqueId <> s.BoutiqueId
UNION ALL SELECT 'QuoteItem et devis de boutiques différentes', COUNT_BIG(*) FROM dbo.QuoteItems i JOIN dbo.Quotes q ON q.Id = i.QuoteId WHERE i.BoutiqueId <> q.BoutiqueId
UNION ALL SELECT 'SaleItem vers produit autre boutique', COUNT_BIG(*) FROM dbo.SaleItems i JOIN dbo.Products p ON p.Id = i.ProductId WHERE p.BoutiqueId IS NULL OR p.BoutiqueId <> i.BoutiqueId
UNION ALL SELECT 'QuoteItem vers produit autre boutique', COUNT_BIG(*) FROM dbo.QuoteItems i JOIN dbo.Products p ON p.Id = i.ProductId WHERE p.BoutiqueId IS NULL OR p.BoutiqueId <> i.BoutiqueId
UNION ALL SELECT 'StockMovement vers produit autre boutique', COUNT_BIG(*) FROM dbo.StockMovements m JOIN dbo.Products p ON p.Id = m.ProductId WHERE p.BoutiqueId IS NULL OR p.BoutiqueId <> m.BoutiqueId
UNION ALL SELECT 'PurchaseItem vers produit autre boutique', COUNT_BIG(*) FROM dbo.PurchaseItems i JOIN dbo.Purchases a ON a.Id = i.PurchaseId JOIN dbo.Products p ON p.Id = i.ProductId WHERE p.BoutiqueId IS NULL OR p.BoutiqueId <> a.BoutiqueId
UNION ALL SELECT 'SaleItem produit introuvable', COUNT_BIG(*) FROM dbo.SaleItems i LEFT JOIN dbo.Products p ON p.Id = i.ProductId WHERE i.ProductId IS NOT NULL AND p.Id IS NULL
UNION ALL SELECT 'QuoteItem produit introuvable', COUNT_BIG(*) FROM dbo.QuoteItems i LEFT JOIN dbo.Products p ON p.Id = i.ProductId WHERE i.ProductId IS NOT NULL AND p.Id IS NULL;
