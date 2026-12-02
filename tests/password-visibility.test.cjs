const test = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');

test('Afficher et masquer chaque mot de passe indépendamment', () => {
    const pageshow = [];
    const fields = ['first', 'confirmation'].map(id => {
        const input = { type: 'password', value: 'secret!', form: { addEventListener: (_, fn) => { input.reset = fn; } } };
        const show = { hidden: false }, hide = { hidden: true };
        const attrs = { 'aria-controls': id };
        const button = {
            hidden: true, dataset: { showLabel: 'Afficher', hideLabel: 'Masquer' },
            getAttribute: key => attrs[key], setAttribute: (key, value) => { attrs[key] = value; },
            querySelector: key => key.includes('show') ? show : hide,
            addEventListener: (_, fn) => { button.click = fn; }
        };
        return { id, input, button, show, hide, attrs };
    });
    vm.runInNewContext(fs.readFileSync('wwwroot/js/password-visibility.js', 'utf8'), {
        document: {
            querySelectorAll: () => fields.map(field => field.button),
            getElementById: id => fields.find(field => field.id === id)?.input
        }, window: { addEventListener: (_, fn) => pageshow.push(fn) }
    });
    const [first, second] = fields;
    assert.equal(first.button.hidden, false);
    assert.equal(first.input.type, 'password');
    first.button.click();
    assert.equal(first.input.type, 'text');
    assert.equal(first.input.value, 'secret!');
    assert.equal(first.attrs['aria-pressed'], 'true');
    assert.equal(first.attrs['aria-label'], 'Masquer');
    assert.equal(first.show.hidden, true);
    assert.equal(first.hide.hidden, false);
    assert.equal(second.input.type, 'password');
    first.input.reset();
    assert.equal(first.input.type, 'password');
    second.button.click();
    pageshow.forEach(fn => fn({ persisted: true }));
    assert.equal(second.input.type, 'password');
    assert.equal(second.attrs['aria-pressed'], 'false');
    assert.equal(second.attrs['aria-label'], 'Afficher');
});
