// Money used in the sale preview stays in integer minor units. The server recomputes it on save.
(() => {
    'use strict';
    const french = new Intl.NumberFormat('fr-CD');
    const cents = (value, decimals = 2) => {
        const text = String(value ?? '').trim();
        if (text.length > 64) return null;
        const match = text.match(/^(\d+|\d{1,3}(?:[ \u00a0\u202f]\d{3})+)(?:[.,](\d+))?$/);
        if (!match) return null;
        const fraction = (match[2] || '').replace(/0+$/, '');
        return fraction.length <= decimals
            ? BigInt(match[1].replace(/[ \u00a0\u202f]/g, '')) * (10n ** BigInt(decimals)) + BigInt(fraction.padEnd(decimals, '0') || '0')
            : null;
    };
    const fraction = (amount, decimals) => String(amount % (10n ** BigInt(decimals))).padStart(decimals, '0');
    const display = (amount, currency, decimals = 2) => `${french.format(amount / (10n ** BigInt(decimals)))}${decimals ? ',' + fraction(amount, decimals) : ''} ${currency}`;
    const decimalInput = (amount, decimals = 2) => `${amount / (10n ** BigInt(decimals))}${decimals ? '.' + fraction(amount, decimals) : ''}`;
    const quantity = value => /^\d{1,6}$/.test(value) && Number(value) >= 1 && Number(value) <= 100000 ? Number(value) : null;
    const searchKey = value => String(value ?? '').normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim().replace(/\s+/g, ' ');

    function quickMatch(results, query) {
        const key = searchKey(query);
        if (!key) return null;
        const exact = results.filter(product => product.skuKey === key);
        if (exact.length) return exact.length === 1 ? exact[0] : null;
        return results.length === 1 ? results[0] : null;
    }

    const frMessages = {
        partial: 'Indiquez un acompte supérieur à zéro et inférieur au total.',
        mode: 'Choisissez le type de règlement.',
        tenderedFormat: 'Vérifiez la somme remise (deux décimales au maximum).',
        tenderedShort: 'La somme remise ne couvre pas le total.'
    };
    const enMessages = {
        partial: 'Enter a deposit greater than zero and less than the total.',
        mode: 'Choose how the sale will be settled.',
        tenderedFormat: 'Check the amount received (two decimals at most).',
        tenderedShort: 'The amount received does not cover the total.'
    };

    function paymentPreview(total, mode, deposit, tendered, messages = frMessages, decimals = 2) {
        if (mode === 'Unpaid') return { balance: total, change: null, error: null };
        if (mode === 'Partial') {
            const amount = cents(deposit, decimals);
            return amount != null && amount > 0n && amount < total
                ? { balance: total - amount, change: null, error: null }
                : { balance: null, change: null, error: messages.partial };
        }
        if (mode !== 'Full') return { balance: null, change: null, error: messages.mode };
        if (!tendered?.trim()) return { balance: 0n, change: null, error: null };
        const received = cents(tendered, decimals);
        return received != null && received >= total
            ? { balance: 0n, change: received - total, error: null }
            : { balance: 0n, change: null, error: received == null ? messages.tenderedFormat : messages.tenderedShort };
    }

    const trade = { cents, display, decimalInput, quantity, searchKey, quickMatch, paymentPreview, messages: frMessages, enMessages };
    if (typeof module !== 'undefined' && module.exports) module.exports = trade;
    if (typeof window !== 'undefined') window.AdghTrade = trade;
})();
