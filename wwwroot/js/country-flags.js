// Enhance the native select only when JavaScript is available. Flags are local SVGs.
(() => {
    'use strict';
    document.querySelectorAll('select[data-country-select][data-flag-base]').forEach(select => {
        const options = [...select.options].filter(option => /^[A-Z]{2}$/.test(option.value));
        if (!options.length) return;
        const details = document.createElement('details');
        details.className = 'country-picker';
        const summary = document.createElement('summary');
        summary.className = 'form-select country-picker-summary';
        summary.setAttribute('aria-label', select.labels?.[0]?.textContent.trim() || 'Country');
        const menu = document.createElement('div');
        menu.className = 'country-picker-menu';
        const makeFlag = code => {
            const img = document.createElement('img');
            img.src = select.dataset.flagBase + code.toLowerCase() + '.svg';
            img.alt = '';
            img.width = 24;
            img.height = 18;
            return img;
        };
        const update = () => {
            const option = select.selectedOptions[0];
            if (!option) return;
            summary.replaceChildren(makeFlag(option.value), document.createTextNode(option.textContent));
            menu.querySelectorAll('button').forEach(button => {
                if (button.dataset.code === option.value) button.setAttribute('aria-current', 'true');
                else button.removeAttribute('aria-current');
            });
        };
        options.forEach(option => {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'country-picker-option';
            button.dataset.code = option.value;
            button.append(makeFlag(option.value), document.createTextNode(option.textContent));
            button.addEventListener('click', () => {
                select.value = option.value;
                select.dispatchEvent(new Event('change', { bubbles: true }));
                details.open = false;
                summary.focus();
            });
            menu.append(button);
        });
        details.append(summary, menu);
        select.insertAdjacentElement('afterend', details);
        select.hidden = true;
        select.addEventListener('change', update);
        document.addEventListener('click', event => {
            if (details.open && !details.contains(event.target)) details.open = false;
        });
        details.addEventListener('keydown', event => {
            if (event.key === 'Escape' && details.open) {
                details.open = false;
                summary.focus();
                event.preventDefault();
            }
        });
        update();
    });
})();
