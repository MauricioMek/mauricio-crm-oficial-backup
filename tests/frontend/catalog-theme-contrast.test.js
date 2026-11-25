const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const read = name => fs.readFileSync(path.join(root, name), 'utf8').replace(/\r\n/g, '\n');
const app = read('app.js');
const appCss = read('app.css');
const catalogCss = read('catalog.css');
const catalogJs = read('catalog.js');
const rule = (css, sel) => {
  const start = css.indexOf(sel + ' {');
  assert.ok(start >= 0, `rule ${sel} exists`);
  const open = css.indexOf('{', start);
  return css.slice(open, css.indexOf('}', open));
};

describe('Public catalog has no light/dark choice', () => {
  test('company settings only offer the catalog brand color', () => {
    assert.ok(!app.includes('name="catalogThemeMode"'));
    assert.ok(!app.includes('Tema do catálogo'));
    assert.ok(!app.includes('catalogThemeMode:'), 'the theme is no longer sent to the API');
    assert.ok(app.includes('name="catalogColorHex"'));
    assert.ok(app.includes('id="catalogPreview"'));
  });

  test('the catalog page is always the warm off-white layout', () => {
    assert.match(catalogCss, /--bg: #faf7f2;/);
    assert.ok(catalogJs.includes("document.documentElement.dataset.theme = 'light'"));
  });
});

describe('Company color is applied where it matters in the catalog', () => {
  test('header bar, active category and action buttons use --brand', () => {
    assert.match(rule(catalogCss, '.cat-header'), /border-top: 4px solid var\(--brand\)/);
    const tab = rule(catalogCss, '.cat-tab.active');
    assert.match(tab, /border-bottom-color: var\(--brand\)/);
    assert.match(tab, /var\(--brand\)/);
    assert.match(tab, /font-weight: 800/);
    for (const sel of ['.pcc-book', '.pcc-quick', '.btn-ink', '.cat-dot']) {
      const body = rule(catalogCss, sel);
      assert.match(body, /background: var\(--brand\)/, sel);
      assert.match(body, /color: var\(--on-brand\)/, sel);
    }
    assert.match(catalogCss, /--on-brand: var\(--on-brand-primary, #ffffff\);/);
    assert.ok(!/#ef4444|#dc2626|#e11d48/i.test(catalogCss), 'no static red bar');
  });

  test('catalog.js computes the readable label and keeps light colors legible in the tab', () => {
    assert.ok(catalogJs.includes("'--on-brand-primary', getContrastColor("));
    assert.ok(catalogJs.includes("'--tab-brand-mix'"));
  });
});

describe('CRM light mode: secondary buttons are dark on solid white', () => {
  test('btn-secondary, ord-btn, btn-ghost and cal-btn', () => {
    const start = appCss.indexOf(':root[data-theme="light"] .btn-secondary,');
    assert.ok(start >= 0);
    const block = appCss.slice(start, appCss.indexOf('}', start));
    for (const sel of ['.btn-secondary', '.ord-btn', '.btn-ghost', '.cal-btn']) assert.ok(block.includes(`:root[data-theme="light"] ${sel}`), sel);
    assert.match(block, /color: #0f172a !important;/);
    assert.match(block, /background: #ffffff !important;/);
    assert.match(block, /border: 1px solid var\(--line-hover\) !important;/);
  });

  test('icons follow the text and tabs never rest on pale text', () => {
    assert.match(appCss, /:root\[data-theme="light"\] \.btn-secondary svg\[fill="none"\][^{]*\{ stroke: currentColor !important; \}/s);
    assert.match(appCss, /:root\[data-theme="light"\] \.task-tab-btn:not\(\.active\)[^{]*\{ color: #334155; \}/s);
    assert.match(appCss, /\.ord-btn\.is-on \{ color: var\(--badge-real-text, #166534\) !important/);
  });
});
