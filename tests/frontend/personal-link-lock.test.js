const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const catalog = fs.readFileSync(path.join(root, 'catalog.js'), 'utf8');
const catalogCss = fs.readFileSync(path.join(root, 'catalog.css'), 'utf8');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');

describe('Clean personal link route', () => {
  test('/c/{slug}/{code} reaches the catalog with an opaque alphanumeric code', () => {
    assert.ok(app.includes(String.raw`pathname.match(/^\/c\/([^/]+)(?:\/([0-9A-Za-z]{6,12}))?\/?$/i)`));
    assert.ok(app.includes("personalCode: catalogMatch[2] || ''"));
    assert.ok(catalog.includes(String.raw`/^\/c\/[^/]+\/([^/]+)\/?$/i`));
  });

  test('the code is only sent as an encoded lookup value together with the company slug', () => {
    assert.ok(catalog.includes("encodeURIComponent(state.personalCode) + (identifier ? '?slug=' + encodeURIComponent(identifier) : '')"));
    assert.ok(catalog.includes('Link pessoal não encontrado ou expirado'));
  });
});

describe('WhatsApp identity lock at checkout', () => {
  test('verified number is readonly, styled and badged', () => {
    assert.ok(catalog.includes('id="phoneVerified"') && catalog.includes('WhatsApp Verificado'));
    assert.ok(catalog.includes('state.identityLocked'));
    assert.ok(catalog.includes('form.phone.readOnly = true'));
    assert.ok(catalog.includes("form.phone.classList.add('is-locked')"));
    assert.ok(catalogCss.includes('.cat-verified') && catalogCss.includes('input.is-locked'));
  });

  test('optional extra phone for the courier, validated and sent separately', () => {
    assert.ok(catalog.includes('Informar outro telefone para a entrega (recado/portaria)'));
    assert.ok(catalog.includes('id="deliveryContactPhone"'));
    assert.ok(catalog.includes('deliveryContactPhone: extraPhone || null'));
    assert.ok(catalog.includes("personalCode: state.identityLocked ? state.personalCode : null"));
  });

  test('no technical extension or long query string is built for customers', () => {
    assert.ok(!/catalog\.html\?c=/.test(catalog.split('mount(')[1] || ''));
  });
});
