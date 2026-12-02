const test = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');

test('Pays : suggestions modifiables et téléphone facultatif', () => {
    const events = {};
    const phone = { value: '', placeholder: '' };
    const currency = { value: 'CDF', options: [{value:'CDF'}, {value:'XOF'}, {value:'USD'}] };
    const form = { querySelector: key => key.includes('currency') ? currency : phone,
        addEventListener: (name, fn) => events[`form:${name}`] = fn };
    const country = { selectedOptions: [{ dataset: { dial: '+243', currency: 'CDF' } }],
        closest: () => form, addEventListener: (name, fn) => events[name] = fn };
    vm.runInNewContext(fs.readFileSync('wwwroot/js/country-defaults.js', 'utf8'), {
        document: { querySelectorAll: () => [country] }
    });
    country.selectedOptions = [{ dataset: { dial: '+221', currency: 'XOF' } }];
    events.change();
    assert.equal(phone.value, '+221');
    assert.equal(currency.value, 'XOF');
    phone.value = '+33 123456789';
    currency.value = 'USD';
    country.selectedOptions = [{ dataset: { dial: '+254', currency: 'KES' } }];
    events.change();
    assert.equal(phone.value, '+33 123456789');
    assert.equal(currency.value, 'USD');
    phone.value = '+254';
    events['form:submit']();
    assert.equal(phone.value, '');
});
