(() => {
    'use strict';
    document.querySelectorAll('[data-country-select]').forEach(country => {
        const form = country.closest('form');
        const currency = form?.querySelector('[data-country-currency]');
        const phone = form?.querySelector('[data-country-phone]');
        const unavailable = form?.querySelector('[data-currency-unavailable]');
        if (!form) return;
        let suggestedDial = country.selectedOptions[0]?.dataset.dial || '';
        let suggestedCurrency = country.selectedOptions[0]?.dataset.currency || '';
        const apply = () => {
            const selected = country.selectedOptions[0];
            if (!selected) return;
            const dial = selected.dataset.dial || '';
            if (phone) {
                const value = phone.value.trim();
                if (!value || value === suggestedDial) phone.value = dial;
                phone.placeholder = dial;
            }
            const supported = !currency || [...currency.options].some(option => option.value === selected.dataset.currency);
            if (unavailable) unavailable.hidden = supported;
            if (currency && !currency.disabled && !currency.readOnly && selected.dataset.currency && (!currency.value || currency.value === suggestedCurrency)) {
                const available = [...currency.options].some(option => option.value === selected.dataset.currency);
                if (available) currency.value = selected.dataset.currency;
                else currency.value = '';
            }
            suggestedDial = dial;
            suggestedCurrency = selected.dataset.currency || '';
        };
        country.addEventListener('change', apply);
        form.addEventListener('submit', () => {
            if (phone && phone.value.trim() === suggestedDial) phone.value = '';
        });
        if (phone) phone.placeholder = suggestedDial;
        if (unavailable && currency) unavailable.hidden = [...currency.options].some(option => option.value === suggestedCurrency);
    });
})();
