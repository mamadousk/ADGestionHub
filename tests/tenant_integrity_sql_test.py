"""Exerce le diagnostic SQL sur des données fictives SQLite en mémoire.

Ce test adapte seulement le nom de schéma et COUNT_BIG ; il ne remplace pas
l'exécution du script d'origine sur SQL Server.
"""
from pathlib import Path
import sqlite3
import unittest


class TenantIntegrityDiagnosticTest(unittest.TestCase):
    def test_finds_cross_tenant_and_missing_references_without_writing(self):
        db = sqlite3.connect(':memory:')
        self.addCleanup(db.close)
        db.executescript('''
            CREATE TABLE Products (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER);
            CREATE TABLE Expenses (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER);
            CREATE TABLE Clients (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER);
            CREATE TABLE Sales (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER, ClientId INTEGER);
            CREATE TABLE Quotes (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER, ClientId INTEGER);
            CREATE TABLE Debts (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER, ClientId INTEGER);
            CREATE TABLE SaleItems (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER, SaleId INTEGER, ProductId INTEGER);
            CREATE TABLE QuoteItems (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER, QuoteId INTEGER, ProductId INTEGER);
            CREATE TABLE StockMovements (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER, ProductId INTEGER);
            CREATE TABLE Purchases (Id INTEGER PRIMARY KEY, BoutiqueId INTEGER);
            CREATE TABLE PurchaseItems (Id INTEGER PRIMARY KEY, PurchaseId INTEGER, ProductId INTEGER);
            INSERT INTO Products VALUES (1, 1), (2, 2), (3, NULL);
            INSERT INTO Expenses VALUES (1, NULL), (2, 1);
            INSERT INTO Clients VALUES (1, 1), (2, 2);
            INSERT INTO Sales VALUES (1, 1, 2), (2, 2, 2);
            INSERT INTO Quotes VALUES (1, 1, 2), (2, 2, 2);
            INSERT INTO Debts VALUES (1, 1, 2), (2, 1, 99), (3, 2, 2);
            INSERT INTO SaleItems VALUES (1, 2, 1, 1), (2, 1, 1, 99), (3, 2, 2, 2);
            INSERT INTO QuoteItems VALUES (1, 2, 1, 1), (2, 1, 1, 99), (3, 2, 2, 2);
            INSERT INTO StockMovements VALUES (1, 1, 2), (2, 2, 2);
            INSERT INTO Purchases VALUES (1, 1), (2, 2);
            INSERT INTO PurchaseItems VALUES (1, 1, 2), (2, 2, 2);
        ''')
        sql = (Path(__file__).resolve().parents[1] / 'tools/audit-tenant-integrity.sql').read_text()
        sql = sql.replace('dbo.', '').replace('COUNT_BIG(', 'COUNT(')
        before = db.total_changes
        result = dict(db.execute(sql).fetchall())
        self.assertEqual(db.total_changes, before)
        self.assertEqual(result, {
            'Products sans boutique': 1,
            'Expenses sans boutique': 1,
            'Sale vers client autre boutique': 1,
            'Quote vers client autre boutique': 1,
            'Debt vers client autre boutique': 1,
            'Debt client introuvable': 1,
            'SaleItem et vente de boutiques différentes': 1,
            'QuoteItem et devis de boutiques différentes': 1,
            'SaleItem vers produit autre boutique': 1,
            'QuoteItem vers produit autre boutique': 1,
            'StockMovement vers produit autre boutique': 1,
            'PurchaseItem vers produit autre boutique': 1,
            'SaleItem produit introuvable': 1,
            'QuoteItem produit introuvable': 1,
        })


if __name__ == '__main__':
    unittest.main()
