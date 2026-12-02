const test = require('node:test');
const { strictEqual, deepStrictEqual } = require('node:assert');
const { cents, display, decimalInput, quantity, searchKey, quickMatch, paymentPreview, enMessages } = require('../wwwroot/js/trade');

test('Saisie française et décimales conservées en centimes', () => {
    strictEqual(cents('1\u202f000,50'), 100050n);
    strictEqual(cents('2.35'), 235n);
    strictEqual(cents('4,5'), 450n);
    strictEqual(cents('4,5000'), 450n);
    strictEqual(cents('0.1') + cents('0.2'), 30n);
    strictEqual(display(30n, 'USD'), '0,30 USD');
});

test('Les séparateurs ambigus et valeurs invalides ne sont pas estimés', () => {
    for (const amount of ['', '0.001', '12,34.56', '3e4', '-10', '10,', '12 $,50', '1 2', '1,2 3', '1 23,45'])
        strictEqual(cents(amount), null, amount);
});

test('Un montant important ne perd pas de précision lors du calcul', () => {
    strictEqual(cents('100000000000.01') * 1000n, 10000000000001000n);
});

test('Ajout clavier : priorité à la référence exacte, sans choisir en cas d’ambiguïté', () => {
    const products = [
        { skuKey: 'a12', nameKey: searchKey('Crème de lait') },
        { skuKey: 'a123', nameKey: searchKey('Savon ménager') },
    ];
    strictEqual(quickMatch(products, '  A12 '), products[0]);
    strictEqual(searchKey('  Crème  de LAIT '), 'creme de lait');
    strictEqual(quickMatch(products, 'a1'), null);
    strictEqual(quickMatch([products[0], { skuKey: 'a123', nameKey: 'creme de lait bio' }], 'crème de lait'), null);
    strictEqual(quickMatch([products[0], { ...products[1], skuKey: 'a12' }], 'A12'), null);
    strictEqual(quickMatch([products[1]], 'ménager'), products[1]);
    strictEqual(quickMatch([products[0]], '   '), null);
});

test('Seules les quantités positives admises par le serveur sont retenues', () => {
    strictEqual(quantity('1'), 1);
    strictEqual(quantity('100000'), 100000);
    for (const value of ['', '0', '-1', '1.5', '1e2', '100001', '9999999']) strictEqual(quantity(value), null, value);
    strictEqual(decimalInput(499975n), '4999.75');
});

test('Acompte, crédit et monnaie calculés séparément du total à enregistrer', () => {
    deepStrictEqual(paymentPreview(499975n, 'Full', '', '5 000,00'), { balance: 0n, change: 25n, error: null });
    deepStrictEqual(paymentPreview(499975n, 'Partial', '1500,00'), { balance: 349975n, change: null, error: null });
    deepStrictEqual(paymentPreview(499975n, 'Unpaid'), { balance: 499975n, change: null, error: null });
    strictEqual(paymentPreview(499975n, 'Full', '', '').error, null);
    for (const amount of ['0', '4999,75', '5000', '9,999', '']) strictEqual(typeof paymentPreview(499975n, 'Partial', amount).error, 'string');
    for (const amount of ['4000', '1.234', '-5']) strictEqual(typeof paymentPreview(499975n, 'Full', '', amount).error, 'string');
});

test('Les messages du tunnel de vente suivent la langue de la page', () => {
    const fr = paymentPreview(1000n, 'Partial', '5000');
    const en = paymentPreview(1000n, 'Partial', '5000', undefined, enMessages);
    strictEqual(fr.error, 'Indiquez un acompte supérieur à zéro et inférieur au total.');
    strictEqual(en.error, 'Enter a deposit greater than zero and less than the total.');
    strictEqual(paymentPreview(1000n, 'Full', '', 'abc', enMessages).error, 'Check the amount received (two decimals at most).');
    strictEqual(paymentPreview(1000n, 'Full', '', '1', { tenderedFormat: 'x', tenderedShort: 'y' }).error, 'y');
});


test('Devises à zéro et trois décimales : calcul sans perte de précision', () => {
    strictEqual(cents('123', 0), 123n);
    strictEqual(cents('123,5', 0), null);
    strictEqual(display(123n, 'XOF', 0), '123 XOF');
    strictEqual(cents('12,345', 3), 12345n);
    strictEqual(decimalInput(12345n, 3), '12.345');
    strictEqual(display(12345n, 'TND', 3), '12,345 TND');
    deepStrictEqual(paymentPreview(12345n, 'Partial', '1,005', '', undefined, 3), { balance: 11340n, change: null, error: null });
});
