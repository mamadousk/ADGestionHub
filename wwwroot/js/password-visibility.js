(() => {
    'use strict';
    document.querySelectorAll('[data-password-toggle]').forEach(button => {
        const input = document.getElementById(button.getAttribute('aria-controls'));
        const showIcon = button.querySelector('[data-password-show]');
        const hideIcon = button.querySelector('[data-password-hide]');
        if (!input || input.type !== 'password' || !showIcon || !hideIcon) return;
        const setVisible = visible => {
            input.type = visible ? 'text' : 'password';
            button.setAttribute('aria-pressed', String(visible));
            button.setAttribute('aria-label', visible ? button.dataset.hideLabel : button.dataset.showLabel);
            button.title = visible ? button.dataset.hideLabel : button.dataset.showLabel;
            showIcon.hidden = visible;
            hideIcon.hidden = !visible;
        };
        button.addEventListener('click', () => setVisible(input.type === 'password'));
        input.form?.addEventListener('reset', () => setVisible(false));
        window.addEventListener('pageshow', event => { if (event.persisted) setVisible(false); });
        setVisible(false);
        button.hidden = false;
    });
})();
