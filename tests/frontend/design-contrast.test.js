const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const read = name => fs.readFileSync(path.join(root, name), 'utf8');
const app = read('app.js');
const catalog = read('catalog.js');
const css = read('app.css');
const tokens = read('tokens.css');

// Runs the real WCAG block that ships in the file (between the CONTRAST markers).
const load = source => {
  const block = source.split('// CONTRAST-START')[1].split('// CONTRAST-END')[0].split(/\r?\n/).slice(1).join(String.fromCharCode(10));
  const ctx = {};
  vm.createContext(ctx);
  vm.runInContext(`${block.replace(/\bconst (relativeLuminance|getContrastColor)\b/g, 'var $1')}`, ctx);
  return ctx;
};

for (const [label, source] of [['app.js', app], ['catalog.js', catalog]]) {
  describe(`getContrastColor in ${label}`, () => {
    const { getContrastColor, relativeLuminance } = load(source);

    test('light brand colors get dark text', () => {
      assert.strictEqual(getContrastColor('#ffffff'), '#090d14');
      assert.strictEqual(getContrastColor('#ffeb3b'), '#090d14');
      assert.strictEqual(getContrastColor('#00e5ff'), '#090d14');
    });

    test('dark brand colors get white text', () => {
      assert.strictEqual(getContrastColor('#04110c'), '#ffffff');
      assert.strictEqual(getContrastColor('#000000'), '#ffffff');
      assert.strictEqual(getContrastColor('#1e3a8a'), '#ffffff');
    });

    test('uses the WCAG 2.1 relative luminance', () => {
      assert.strictEqual(relativeLuminance('#ffffff'), 1);
      assert.strictEqual(relativeLuminance('#000000'), 0);
      assert.ok(Math.abs(relativeLuminance('#ff0000') - 0.2126) < 1e-4);
      assert.strictEqual(relativeLuminance('not-a-color'), 0);
    });
  });
}

describe('Design system wiring', () => {
  test('Branding paints --on-brand-* together with every brand color and blocks colors that match the page', () => {
    assert.ok(app.includes('--on-brand-${slot}'));
    assert.ok(app.includes("Branding.paint('primary'") && app.includes("Branding.paint('secondary'"));
    assert.ok(app.includes('clashesWithBackground'));
    assert.ok(app.includes("--on-brand-primary', getContrastColor(state.catalog.primaryColorHex)") || catalog.includes("'--on-brand-primary', getContrastColor("));
  });

  test('tokens declare the defaults and the utility class', () => {
    assert.ok(tokens.includes('--on-brand-primary: #04110c;'));
    assert.ok(tokens.includes('--on-brand-secondary: #ffffff;'));
    assert.match(tokens, /\.text-on-brand \{ color: var\(--on-brand-primary\) !important; \}/);
  });

  test('brand-filled components no longer hardcode their text color', () => {
    const rule = sel => {
      const start = css.search(new RegExp(`(^|\\})\\s*${sel.split('.').join('\\.')}\\s*\\{`, 'm'));
      assert.ok(start >= 0, `rule ${sel} exists`);
      const open = css.indexOf('{', start);
      return css.slice(open, css.indexOf('}', open));
    };
    assert.match(rule('.user-avatar'), /color: var\(--on-brand-primary, #ffffff\)/);
    assert.match(rule('.catalog-preview-btn'), /color: var\(--on-pv, #ffffff\)/);
    assert.match(rule('.cus-btn.is-primary'), /color: var\(--on-brand-primary/);
    assert.match(rule('.ord-primary'), /color: var\(--on-brand-primary/);
    assert.ok(read('index.html').includes('color: var(--on-brand-primary, #042416)'));
    assert.match(css, /\.pf-pill\.is-on \{[^}]*color: var\(--on-brand-primary\)/);
    assert.match(css, /\.pf \.btn-emerald \{[^}]*color: var\(--on-brand-primary\)/);
  });
});
