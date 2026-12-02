const test = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');

test('Pays : suggestions modifiables et téléphone facultatif', () => {
    const events = {};
    const phone = { value: '', placeholder: '' };
    const currency = { value: 'CDF', options: ['CDF', 'XOF', 'USD'].map(value => ({value, dataset: {}, textContent: value})) };
    const rate = { value: '2800' };
    let visibleRate = rate, templateRate = null;
    const rateContainer = { querySelector: () => visibleRate, append: node => { visibleRate = node; templateRate = null; } };
    const rateTemplate = { content: { querySelector: () => templateRate, append: node => { templateRate = node; visibleRate = null; } } };
    const form = { querySelector: key => key === '[data-country-currency]' ? currency : key === '[data-country-phone]' ? phone : key === '[data-rdc-rate-container]' ? rateContainer : key === '[data-rdc-rate-template]' ? rateTemplate : null,
        addEventListener: (name, fn) => events[`form:${name}`] = fn };
    const country = { value: 'CD', selectedOptions: [{ textContent: 'RDC', dataset: { dial: '+243', currency: 'CDF' } }],
        closest: () => form, addEventListener: (name, fn) => events[name] = fn };
    vm.runInNewContext(fs.readFileSync('wwwroot/js/country-defaults.js', 'utf8'), {
        document: { querySelectorAll: () => [country] }
    });
    assert.equal(visibleRate, rate);
    country.value = 'SN';
    country.selectedOptions = [{ textContent: 'Sénégal', dataset: { dial: '+221', currency: 'XOF' } }];
    events.change();
    assert.equal(phone.value, '+221');
    assert.equal(currency.value, 'XOF');
    assert.equal(currency.options[1].textContent, 'Sénégal — XOF');
    assert.equal(visibleRate, null);
    assert.equal(templateRate, rate);
    phone.value = '+33 123456789';
    currency.value = 'USD';
    country.value = 'KE';
    country.selectedOptions = [{ textContent: 'Kenya', dataset: { dial: '+254', currency: 'KES' } }];
    events.change();
    assert.equal(phone.value, '+33 123456789');
    assert.equal(currency.value, 'USD');
    country.value = 'CD';
    country.selectedOptions = [{ textContent: 'RDC', dataset: { dial: '+243', currency: 'CDF' } }];
    events.change();
    assert.equal(visibleRate, rate);
    assert.equal(visibleRate.value, '2800');
    assert.equal(currency.value, 'USD');
    phone.value = '+243';
    events['form:submit']();
    assert.equal(phone.value, '');
});
