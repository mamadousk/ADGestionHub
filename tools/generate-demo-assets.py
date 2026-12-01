"""Génère les aperçus de démonstration du site public (thème Veselty).

Les cinq visuels de ``wwwroot/images/demo`` sont dessinés ici, à taille fixe,
pour rester cohérents avec la palette du produit (fond ivoire, trait gris clair,
accent persimmon, texte charbon) et ne dépendre d'aucune police exotique.

    python3 tools/generate-demo-assets.py

Le script n'écrit que des fichiers WebP ; les dimensions sont imposées par les
tests de recette (1160x860 pour les bureaux, 824x1710 pour la vue mobile).
"""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "wwwroot" / "images" / "demo"

FONTS = Path("/usr/share/fonts/truetype/dejavu")
FONT_REGULAR = FONTS / "DejaVuSans.ttf"
FONT_BOLD = FONTS / "DejaVuSans-Bold.ttf"

# Palette Veselty
IVORY = (253, 252, 252)
WHITE = (255, 255, 255)
ALT = (246, 245, 247)
BORDER = (230, 228, 230)
PEACH = (249, 176, 149)
MUTED = (177, 177, 177)
ACCENT = (248, 121, 65)
CHARCOAL = (47, 48, 53)
SECONDARY = (88, 90, 99)
INK = (24, 25, 29)
GREEN = (16, 122, 87)
AMBER = (158, 100, 11)


def font(size, bold=False):
    return ImageFont.truetype(str(FONT_BOLD if bold else FONT_REGULAR), size)


def rounded(draw, box, radius, fill=None, outline=None, width=1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def text(draw, x, y, value, size=13, bold=False, fill=SECONDARY, anchor="la"):
    draw.text((x, y), value, font=font(size, bold), fill=fill, anchor=anchor)


def pill(draw, xy, value, size=12, bold=True, fg=CHARCOAL, bg=ALT, pad=(11, 5), outline=BORDER):
    x, y = xy
    w = draw.textlength(value, font=font(size, bold)) + pad[0] * 2
    h = size + pad[1] * 2 + 4
    rounded(draw, (x, y, x + w, y + h), h / 2, fill=bg, outline=outline, width=1)
    text(draw, x + pad[0], y + h / 2 + 1, value, size, bold, fg, anchor="lm")
    return w


def brand_mark(draw, x, y, size=30):
    """Petit carré arrondi persimmon avec une montagne stylisée (rappel du logo)."""
    rounded(draw, (x, y, x + size, y + size), size * 0.28, fill=ACCENT)
    cx = x + size / 2
    draw.line(
        [(cx - size * 0.22, y + size * 0.72), (cx - size * 0.02, y + size * 0.3),
         (cx + size * 0.24, y + size * 0.72)],
        fill=WHITE, width=max(2, int(size * 0.12)), joint="curve",
    )
    for i, h in enumerate((0.16, 0.24, 0.2)):
        bx = cx - size * 0.16 + i * size * 0.16
        draw.rectangle(
            (bx, y + size * 0.74 - size * h, bx + size * 0.09, y + size * 0.74), fill=WHITE
        )


def brand_lockup(draw, x, y, size=30, tone="dark"):
    brand_mark(draw, x, y, size)
    label_y = y + size / 2
    text(draw, x + size + 10, label_y + 1, "AD Gestion", int(size * 0.52), True,
         CHARCOAL if tone == "dark" else WHITE, anchor="lm")
    offset = x + size + 10 + draw.textlength("AD Gestion", font=font(int(size * 0.52), True))
    text(draw, offset + 4, label_y + 1, "Hub", int(size * 0.52), True, ACCENT, anchor="lm")


def search_field(draw, box, placeholder, size=13):
    rounded(draw, box, (box[3] - box[1]) / 2, fill=ALT, outline=BORDER, width=1)
    cx = box[0] + (box[3] - box[1]) / 2
    cy = (box[1] + box[3]) / 2
    r = 5
    draw.ellipse((cx - r - 2, cy - r - 2, cx + r - 2, cy + r - 2), outline=MUTED, width=2)
    draw.line([(cx + r - 2, cy + r - 2), (cx + r + 2, cy + r + 2)], fill=MUTED, width=2)
    text(draw, cx + 16, cy + 1, placeholder, size, False, (138, 140, 149), anchor="lm")


def sidebar(draw, width, height, active, store_name="Comptoir Démo"):
    """Barre latérale claire : carte boutique, sections, lien actif."""
    draw.rectangle((0, 0, width, height), fill=IVORY)
    draw.line([(width, 0), (width, height)], fill=BORDER, width=1)
    brand_lockup(draw, 22, 26, 30)

    rounded(draw, (18, 78, width - 18, 132), 12, fill=WHITE, outline=BORDER, width=1)
    draw.ellipse((34, 96, 42, 104), fill=ACCENT)
    text(draw, 52, 95, store_name, 13, True, INK)
    text(draw, 52, 113, "CDF · RD Congo", 11, False, MUTED)

    sections = [
        ("OPÉRATIONS", ["Tableau de bord", "Nouvelle vente", "Ventes et factures", "Catalogue & Stocks", "Clients"]),
        ("TRÉSORERIE", ["Dépenses", "Encaissements", "Créances clients"]),
        ("PILOTAGE", ["Rapports", "Équipe", "Paramètres"]),
    ]
    y = 158
    for label, items in sections:
        text(draw, 24, y, label, 10, True, MUTED)
        y += 22
        for item in items:
            if item == active:
                rounded(draw, (14, y - 4, width - 18, y + 28), 10, fill=(253, 240, 233))
                draw.rectangle((14, y + 2, 17, y + 22), fill=ACCENT)
                text(draw, 32, y + 12, item, 13, True, CHARCOAL, anchor="lm")
            else:
                draw.ellipse((22, y + 6, 30, y + 14), outline=(138, 140, 149), width=2)
                text(draw, 40, y + 12, item, 13, False, SECONDARY, anchor="lm")
            y += 34
        y += 8
    return y


def topbar(draw, x0, width, title, placeholder="Rechercher un produit..."):
    draw.rectangle((x0, 0, width, 64), fill=IVORY)
    draw.line([(x0, 64), (width, 64)], fill=BORDER, width=1)
    text(draw, x0 + 26, 32, title, 15, True, CHARCOAL, anchor="lm")
    search_field(draw, (x0 + 300, 18, x0 + 640, 46), placeholder)
    pill(draw, (width - 330, 20), "CDF / USD", 12, True, CHARCOAL, ALT)
    draw.ellipse((width - 214, 18, width - 186, 46), fill=(226, 226, 235))
    text(draw, width - 200, 32, "D", 12, True, CHARCOAL, anchor="mm")
    pill(draw, (width - 176, 20), "Démo", 12, True, CHARCOAL, ALT)


def heading(draw, x, y, eyebrow, title, subtitle):
    text(draw, x, y, eyebrow.upper(), 10, True, (194, 65, 12))
    text(draw, x, y + 20, title, 26, True, INK)
    text(draw, x, y + 58, subtitle, 13, False, SECONDARY)
    return y + 86


def button(draw, x, y, label, filled=True, size=13):
    w = draw.textlength(label, font=font(size, True)) + 34
    if filled:
        rounded(draw, (x, y, x + w, y + 34), 10, fill=CHARCOAL)
        text(draw, x + w / 2, y + 18, label, size, True, WHITE, anchor="mm")
    else:
        rounded(draw, (x, y, x + w, y + 34), 10, fill=WHITE, outline=BORDER, width=1)
        text(draw, x + w / 2, y + 18, label, size, True, CHARCOAL, anchor="mm")
    return w


def kpi_card(draw, box, label, value, note, icon_tone=ACCENT):
    rounded(draw, box, 14, fill=WHITE, outline=BORDER, width=1)
    x0, y0, x1, _ = box
    rounded(draw, (x0 + 16, y0 + 16, x0 + 46, y0 + 46), 10, fill=(253, 240, 233))
    draw.ellipse((x0 + 27, y0 + 27, x0 + 35, y0 + 35), fill=icon_tone)
    text(draw, x0 + 56, y0 + 30, label, 12, False, SECONDARY, anchor="lm")
    text(draw, x0 + 16, y0 + 74, value, 22, True, INK)
    text(draw, x0 + 16, y0 + 108, note, 11, False, MUTED)


def card(draw, box, title=None, subtitle=None):
    rounded(draw, box, 14, fill=WHITE, outline=BORDER, width=1)
    if title:
        text(draw, box[0] + 20, box[1] + 24, title, 14, True, INK)
    if subtitle:
        text(draw, box[0] + 20, box[1] + 46, subtitle, 11, False, MUTED)


def bars_chart(draw, box, values):
    """Histogramme sobre : barres persimmon + ligne d'axe."""
    x0, y0, x1, y1 = box
    draw.line([(x0, y1 - 22), (x1, y1 - 22)], fill=BORDER, width=1)
    if not values:
        return
    peak = max(values) or 1
    slot = (x1 - x0) / len(values)
    bar_w = min(34, slot * 0.5)
    for i, value in enumerate(values):
        h = (y1 - y0 - 44) * value / peak
        cx = x0 + slot * (i + 0.5)
        top = y1 - 22 - h
        rounded(draw, (cx - bar_w / 2, top, cx + bar_w / 2, y1 - 22), 7, fill=ACCENT)
        text(draw, cx, y1 - 8, f"{12 + i}/11", 9, False, MUTED, anchor="mm")


def screen(width, height):
    img = Image.new("RGB", (width, height), IVORY)
    return img, ImageDraw.Draw(img)


# --------------------------------------------------------------------------- #
# 1. Tableau de bord (bureau)
# --------------------------------------------------------------------------- #
def dashboard_desktop():
    W, H = 1160, 860
    img, d = screen(W, H)
    sidebar(d, 236, H, active="Tableau de bord")
    topbar(d, 236, W, "Tableau de bord")

    heading(d, 274, 92, "Vue d’ensemble", "Tableau de bord",
            "Voici l’activité de Comptoir Démo sur la période sélectionnée.")
    button(d, W - 210, 104, "+ Nouvelle vente")

    card(d, (274, 190, W - 24, 262))
    for i, (label, value) in enumerate((("Du", "12/11/2026"), ("Au", "18/11/2026"))):
        x = 300 + i * 200
        text(d, x, 208, label, 11, False, MUTED)
        rounded(d, (x, 226, x + 168, 252), 8, fill=WHITE, outline=BORDER, width=1)
        text(d, x + 12, 239, value, 12, False, CHARCOAL, anchor="lm")
    text(d, 698, 208, "Devise affichée", 11, False, MUTED)
    rounded(d, (698, 226, 790, 252), 8, fill=WHITE, outline=BORDER, width=1)
    text(d, 710, 239, "CDF  ▾", 12, False, CHARCOAL, anchor="lm")
    button(d, 802, 224, "Appliquer", filled=False, size=12)
    text(d, 1000, 239, "Ce mois", 12, True, (194, 65, 12), anchor="lm")

    kpis = [
        ("Chiffre d’affaires", "244 000,00 CDF", "Ventes hors taxes historiques"),
        ("Total des ventes", "244 000,00 CDF", "7 vente(s) sur la période"),
        ("Recettes encaissées", "214 000,00 CDF", "Dont ventes : 214 000,00 CDF"),
        ("Créances clients", "30 000,00 CDF", "Reste à recevoir à la fin de période"),
        ("Dépenses", "35 000,00 CDF", "Charges courantes sur la période"),
        ("Valeur du stock", "269 500,00 CDF", "45 unité(s) · coût catalogue actuel"),
    ]
    gap = 18
    col_w = (W - 24 - 274 - gap * 2) / 3
    for i, (label, value, note) in enumerate(kpis):
        row, col = divmod(i, 3)
        x0 = 274 + col * (col_w + gap)
        y0 = 284 + row * 128
        kpi_card(d, (x0, y0, x0 + col_w, y0 + 116), label, value, note)

    card(d, (274, 562, 776, 836), "Évolution des ventes", "Montants des ventes par intervalle · CDF")
    pill(d, (652, 578), "12/11 – 18/11", 10, True, SECONDARY, ALT)
    bars_chart(d, (298, 606, 752, 812), [38, 62, 46, 88, 70, 74, 92])

    card(d, (794, 562, W - 24, 836), "Alertes stock", "Quantités actuelles, hors filtre de période")
    pill(d, (W - 82, 578), "1", 11, True, AMBER, (253, 244, 229), outline=(240, 223, 190))
    for i, (name, qty, tone) in enumerate((("Bâche de protection", "3 en stock", AMBER),
                                           ("Bidon de peinture · 5 L", "10 en stock", GREEN))):
        y = 634 + i * 62
        rounded(d, (814, y, W - 44, y + 50), 10, fill=ALT, outline=BORDER, width=1)
        text(d, 830, y + 18, name, 12, True, CHARCOAL)
        text(d, 830, y + 36, qty, 10, False, tone)
    button(d, 814, 774, "Voir le stock", filled=False, size=12)

    img.save(OUT / "tableau-de-bord.webp", "WEBP", quality=88, method=6)


# --------------------------------------------------------------------------- #
# 2. Vente / facture
# --------------------------------------------------------------------------- #
def sale():
    W, H = 1160, 860
    img, d = screen(W, H)
    sidebar(d, 236, H, active="Ventes et factures")
    topbar(d, 236, W, "Vente FAC-00007")

    heading(d, 274, 92, "Ventes et factures", "Vente FAC-00007", "Client Démo · 18/11/2026 10:20")
    button(d, W - 392, 104, "Imprimer le document", filled=False)
    button(d, W - 196, 104, "Télécharger le PDF")

    card(d, (274, 190, W - 24, 470), "Articles vendus",
         "Document commercial ordinaire — non normalisé DGI.")
    for i, label in enumerate(("PRODUIT", "QUANTITÉ", "PRIX UNITAIRE", "TOTAL LIGNE")):
        x = (296, 690, 810, W - 44)[i]
        text(d, x, 274, label, 10, True, MUTED, anchor="la" if i == 0 else "ra")
    draw_line_h(d, 274, W - 44, 292)

    text(d, 296, 320, "Bidon de peinture · 5 L", 13, True, INK)
    text(d, 690, 320, "2", 13, False, CHARCOAL, anchor="ra")
    text(d, 810, 320, "24 000,00 CDF", 13, False, CHARCOAL, anchor="ra")
    text(d, W - 44, 320, "48 000,00 CDF", 13, True, INK, anchor="ra")

    for i, (label, value, strong) in enumerate((("Total de la vente", "48 000,00 CDF", False),
                                                ("Déjà réglé", "18 000,00 CDF", False),
                                                ("Reste à régler", "30 000,00 CDF", True))):
        y = 356 + i * 34
        if strong:
            draw_line_h(d, 700, W - 44, y - 12)
        text(d, 700, y, label, 13, strong, CHARCOAL if strong else SECONDARY)
        text(d, W - 44, y, value, 13, True, INK if strong else CHARCOAL, anchor="ra")
    text(d, 700, 450, "Taux de la vente : 1 USD = 2800 CDF", 11, False, MUTED)

    card(d, (274, 492, W - 24, 700), "Enregistrer un règlement", "Reste à régler : 30 000,00 CDF.")
    for i, (label, value) in enumerate((("Montant", "30000"), ("Devise versée", "CDF  ▾"), ("Moyen de paiement", "Espèces  ▾"))):
        x = 296 + i * 208
        text(d, x, 558, label, 11, True, SECONDARY)
        rounded(d, (x, 576, x + 190, 612), 8, fill=WHITE, outline=BORDER, width=1)
        text(d, x + 12, 594, value, 12, False, CHARCOAL, anchor="lm")
    text(d, 296, 630, "Si la devise versée diffère, saisissez le montant réellement reçu dans cette devise.",
         11, False, MUTED)
    button(d, W - 258, 652, "Enregistrer le règlement", size=12)

    card(d, (274, 722, W - 24, 836), "Historique des règlements")
    draw_line_h(d, 274, W - 44, 772)
    for i, label in enumerate(("DATE", "MONTANT", "DEVISE", "MODE")):
        text(d, (296, 700, 900, W - 44)[i], 788, label, 10, True, MUTED,
             anchor="la" if i == 0 else "ra")
    text(d, 296, 818, "18/11/2026 10:24", 12, False, CHARCOAL)
    text(d, 700, 818, "18 000,00", 12, True, INK, anchor="ra")
    text(d, 900, 818, "CDF", 12, False, CHARCOAL, anchor="ra")
    text(d, W - 44, 818, "Espèces", 12, False, CHARCOAL, anchor="ra")

    img.save(OUT / "vente.webp", "WEBP", quality=88, method=6)


def draw_line_h(d, x0, x1, y):
    d.line([(x0, y), (x1, y)], fill=BORDER, width=1)


# --------------------------------------------------------------------------- #
# 3. Fiche produit / stock
# --------------------------------------------------------------------------- #
def stock():
    W, H = 1160, 860
    img, d = screen(W, H)
    sidebar(d, 236, H, active="Catalogue & Stocks")
    topbar(d, 236, W, "Bidon de peinture · 5 L")

    heading(d, 274, 92, "Produits et stocks", "Bidon de peinture · 5 L", "PEINT-5L · Peintures")
    button(d, W - 330, 104, "Modifier", filled=False)
    button(d, W - 196, 104, "Nouvelle vente")

    card(d, (274, 190, W - 24, 402))
    rows = (("Quantité disponible", "10"), ("Seuil d’alerte", "4"),
            ("Prix de vente", "24 000,00 CDF"), ("Prix d’achat au catalogue", "16 000,00 CDF"))
    for i, (label, value) in enumerate(rows):
        y = 226 + i * 40
        text(d, 300, y, label, 13, False, SECONDARY)
        text(d, 520, y, value, 13, True, INK)

    card(d, (274, 424, W - 24, 610), "Ajuster le stock",
         "Pour une correction ou un mouvement hors vente et achat.")
    for i, (label, value) in enumerate((("Mouvement", "Entrée  ▾"), ("Quantité", "1"), ("Motif", "Ex. inventaire, casse"))):
        x = 296 + i * 220
        text(d, x, 492, label, 11, True, SECONDARY)
        rounded(d, (x, 510, x + 200, 546), 8, fill=WHITE, outline=BORDER, width=1)
        text(d, x + 12, 528, value, 12, False, CHARCOAL, anchor="lm")
    button(d, W - 190, 510, "Enregistrer", size=12)

    card(d, (274, 632, W - 24, 836), "Historique du stock")
    for i, label in enumerate(("DATE", "MOUVEMENT", "RÉFÉRENCE / MOTIF", "VARIATION", "STOCK APRÈS")):
        x = (296, 470, 640, W - 200, W - 44)[i]
        text(d, x, 684, label, 10, True, MUTED,
             anchor="la" if i < 3 else "ra")
    draw_line_h(d, 274, W - 44, 700)
    for i, row in enumerate((("18/11/2026 10:20", "Vente", "FAC-00007", "-2", "10", (194, 65, 12)),
                             ("12/11/2026 08:15", "Stock initial", "—", "+12", "12", GREEN))):
        y = 730 + i * 44
        for j, value in enumerate(row[:5]):
            x = (296, 470, 640, W - 200, W - 44)[j]
            tone = row[5] if j == 3 else (INK if j == 4 else SECONDARY)
            text(d, x, y, value, 12, j == 4, tone, anchor="la" if j < 3 else "ra")
    draw_line_h(d, 274, W - 44, 762)

    img.save(OUT / "stock.webp", "WEBP", quality=88, method=6)


# --------------------------------------------------------------------------- #
# 4. Créances clients
# --------------------------------------------------------------------------- #
def creances():
    W, H = 1160, 860
    img, d = screen(W, H)
    sidebar(d, 236, H, active="Créances clients")
    topbar(d, 236, W, "Créances clients")

    heading(d, 274, 92, "Trésorerie", "Créances clients",
            "Soldes encore dus par vos clients sur la période.")
    button(d, W - 232, 104, "Exporter", filled=False)

    kpis = (("Total à recevoir", "30 000,00 CDF"), ("Clients débiteurs", "1 client"),
            ("Le plus ancien", "8 jours"))
    col_w = (W - 24 - 274 - 36) / 3
    for i, (label, value) in enumerate(kpis):
        x0 = 274 + i * (col_w + 18)
        rounded(d, (x0, 190, x0 + col_w, 288), 14, fill=WHITE, outline=BORDER, width=1)
        rounded(d, (x0 + 16, 206, x0 + 46, 236), 10, fill=(253, 240, 233))
        d.ellipse((x0 + 27, 217, x0 + 35, 225), fill=ACCENT)
        text(d, x0 + 56, 221, label, 12, False, SECONDARY, anchor="lm")
        text(d, x0 + 16, 258, value, 20, True, INK)

    card(d, (274, 312, W - 24, 572), "Clients à relancer")
    for i, label in enumerate(("CLIENT", "VENTE", "ÉCHÉANCE", "RESTE À PAYER", "STATUT")):
        x = (296, 520, 700, W - 220, W - 44)[i]
        text(d, x, 372, label, 10, True, MUTED, anchor="la" if i < 4 else "ra")
    draw_line_h(d, 274, W - 44, 390)

    rows = (("Client Démo", "FAC-00007", "25/11/2026", "30 000,00 CDF", "En cours"),
            ("Boutique Kivu", "FAC-00005", "21/11/2026", "0,00 CDF", "Réglé"),
            ("Client Démo", "FAC-00004", "14/11/2026", "0,00 CDF", "Réglé"))
    for i, row in enumerate(rows):
        y = 418 + i * 54
        for j, value in enumerate(row[:4]):
            x = (296, 520, 700, W - 220)[j]
            tone = INK if j == 0 else (CHARCOAL if j == 3 else SECONDARY)
            text(d, x, y, value, 13, j in (0, 3), tone, anchor="la" if j < 3 else "ra")
        if i == 0:
            pill(d, (W - 176, y - 8), row[4], 11, True, AMBER, (253, 244, 229), outline=(240, 223, 190))
        else:
            pill(d, (W - 176, y - 8), row[4], 11, True, GREEN, (233, 246, 240), outline=(198, 231, 217))
        if i < len(rows) - 1:
            draw_line_h(d, 274, W - 44, y + 30)

    card(d, (274, 594, W - 24, 836), "Prochain versement",
         "Un règlement réduit le solde de la vente concernée sans modifier les documents déjà remis.")
    rounded(d, (296, 658, W - 44, 748), 12, fill=ALT, outline=BORDER, width=1)
    text(d, 320, 688, "Reste à encaisser", 13, False, SECONDARY)
    text(d, 320, 714, "Échéance du 25/11/2026", 11, False, MUTED)
    text(d, W - 68, 698, "30 000,00 CDF", 20, True, INK, anchor="rm")
    w = button(d, 296, 774, "Enregistrer un versement", size=12)
    button(d, 296 + w + 12, 774, "Voir la vente", filled=False, size=12)

    img.save(OUT / "creances.webp", "WEBP", quality=88, method=6)


# --------------------------------------------------------------------------- #
# 5. Vue mobile
# --------------------------------------------------------------------------- #
def dashboard_mobile():
    W, H = 824, 1710
    img, d = screen(W, H)

    # Barre d'état + barre d'application
    d.rectangle((0, 0, W, 210), fill=WHITE)
    draw_line_h(d, 0, W, 209)
    text(d, 34, 52, "9:41", 20, True, INK)
    pill(d, (W - 150, 38), "CDF", 16, True, CHARCOAL, ALT)
    d.ellipse((W - 78, 36, W - 38, 76), fill=(226, 226, 235))
    text(d, W - 58, 57, "D", 16, True, CHARCOAL, anchor="mm")

    brand_lockup(d, 34, 96, 40)
    text(d, 34, 158, "Comptoir Démo · CDF · RD Congo", 17, False, MUTED)

    y = 240
    text(d, 34, y, "VUE D’ENSEMBLE", 15, True, (194, 65, 12))
    text(d, 34, y + 34, "Tableau de bord", 40, True, INK)
    text(d, 34, y + 92, "Activité du 12 au 18 novembre", 18, False, SECONDARY)

    rounded(d, (34, y + 136, W - 34, y + 200), 14, fill=CHARCOAL)
    text(d, W / 2, y + 168, "+  Nouvelle vente", 20, True, WHITE, anchor="mm")

    y += 236
    tiles = (
        ("Chiffre d’affaires", "244 000,00", "CDF", "Ventes hors taxes"),
        ("Total des ventes", "244 000,00", "CDF", "7 vente(s)"),
        ("Recettes encaissées", "214 000,00", "CDF", "Encaissements du jour"),
        ("Créances clients", "30 000,00", "CDF", "Reste à recevoir"),
    )
    for i, (label, value, unit, note) in enumerate(tiles):
        x0 = 34 + (i % 2) * ((W - 68) / 2 + 14)
        y0 = y + (i // 2) * 186
        box = (x0, y0, x0 + (W - 68) / 2 - 14, y0 + 168)
        rounded(d, box, 16, fill=WHITE, outline=BORDER, width=1)
        rounded(d, (x0 + 20, y0 + 20, x0 + 60, y0 + 60), 12, fill=(253, 240, 233))
        d.ellipse((x0 + 34, y0 + 34, x0 + 46, y0 + 46), fill=ACCENT)
        text(d, x0 + 74, y0 + 40, label, 15, False, SECONDARY, anchor="lm")
        text(d, x0 + 20, y0 + 92, value, 25, True, INK)
        unit_x = x0 + 34 + d.textlength(value, font=font(25, True))
        text(d, unit_x, y0 + 106, unit, 13, True, MUTED)
        text(d, x0 + 20, y0 + 138, note, 13, False, MUTED)

    # Évolution des ventes
    y = 864
    rounded(d, (34, y, W - 34, y + 300), 16, fill=WHITE, outline=BORDER, width=1)
    text(d, 56, y + 30, "Évolution des ventes", 20, True, INK)
    text(d, 56, y + 60, "Montants par intervalle · CDF", 14, False, MUTED)
    bars_chart(d, (56, y + 88, W - 56, y + 272), [38, 62, 46, 88, 70, 74, 92])

    # Dernières ventes
    y = 1194
    rounded(d, (34, y, W - 34, y + 262), 16, fill=WHITE, outline=BORDER, width=1)
    text(d, 56, y + 30, "Dernières ventes", 20, True, INK)
    text(d, 56, y + 60, "Période du 12 au 18 novembre", 14, False, MUTED)
    for i, (number, client, total, voided) in enumerate((
            ("FAC-00007", "Client Démo", "48 000,00 CDF", False),
            ("FAC-00006", "Boutique Kivu", "36 000,00 CDF", False),
            ("FAC-00005", "Client de passage", "24 000,00 CDF", True))):
        row_y = y + 90 + i * 52
        text(d, 56, row_y, number, 16, True, CHARCOAL)
        text(d, 56, row_y + 22, client, 13, False, MUTED)
        text(d, W - 56, row_y + 6, total, 16, True, INK, anchor="ra")
        if voided:
            text(d, W - 56, row_y + 28, "Annulée", 12, True, (194, 65, 12), anchor="ra")
        if i < 2:
            draw_line_h(d, 56, W - 56, row_y + 44)

    # Alertes stock
    y = 1478
    rounded(d, (34, y, W - 34, y + 206), 16, fill=WHITE, outline=BORDER, width=1)
    text(d, 56, y + 30, "Alertes stock", 20, True, INK)
    pill(d, (W - 132, y + 26), "1", 14, True, AMBER, (253, 244, 229), outline=(240, 223, 190))
    text(d, 56, y + 76, "Bâche de protection", 17, True, CHARCOAL)
    text(d, 56, y + 104, "3 en stock", 15, False, AMBER)
    draw_line_h(d, 56, W - 56, y + 136)
    text(d, 56, y + 158, "Bidon de peinture · 5 L", 17, True, CHARCOAL)
    text(d, 56, y + 182, "10 en stock", 15, False, GREEN)

    img.save(OUT / "tableau-de-bord-mobile.webp", "WEBP", quality=88, method=6)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    dashboard_desktop()
    sale()
    stock()
    creances()
    dashboard_mobile()
    for name in ("tableau-de-bord", "vente", "stock", "creances", "tableau-de-bord-mobile"):
        path = OUT / f"{name}.webp"
        print(f"{path.relative_to(ROOT)} · {path.stat().st_size / 1024:.1f} Ko")


if __name__ == "__main__":
    main()
