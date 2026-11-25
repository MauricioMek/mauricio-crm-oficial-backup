const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8').replace(/\r\n/g, '\n');
const tokens = fs.readFileSync(path.join(root, 'tokens.css'), 'utf8').replace(/\r\n/g, '\n');

const lum = hex => {
  const [r, g, b] = [1, 3, 5].map(i => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};
const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m); return (x + 0.05) / (y + 0.05); };
const mix = (hex, pct, over = '#ffffff') => '#' + [1, 3, 5].map(i => Math.round(parseInt(hex.slice(i, i + 2), 16) * pct + parseInt(over.slice(i, i + 2), 16) * (1 - pct)).toString(16).padStart(2, '0')).join('');
const rule = sel => {
  const start = css.indexOf(sel + ' {');
  assert.ok(start >= 0, `rule ${sel} exists`);
  return css.slice(css.indexOf('{', start), css.indexOf('}', start));
};
const light = tokens.slice(tokens.indexOf(':root[data-theme="light"] {'), tokens.indexOf('/* Design System utility'));
const token = name => (light.match(new RegExp(`--${name}: (#[0-9a-f]{6})`, 'i')) || [])[1];

describe('Light theme: information stays readable', () => {
  test('semantic tokens exist for navigation and badges', () => {
    assert.strictEqual(token('nav-active-text'), '#065f46');
    assert.strictEqual(token('badge-real-text'), '#166534');
    assert.strictEqual(token('badge-real-bg'), '#dcfce7');
    assert.strictEqual(token('badge-plan-text'), '#92400e');
    assert.strictEqual(token('badge-plan-bg'), '#fef3c7');
  });

  test('every token pair meets WCAG AA (4.5:1)', () => {
    assert.ok(ratio(token('badge-real-text'), token('badge-real-bg')) >= 4.5);
    assert.ok(ratio(token('badge-plan-text'), token('badge-plan-bg')) >= 4.5);
    // Active item: dark text over 12% of the brand color on white, for the default brand and a very light one.
    for (const brand of ['#10b981', '#ffeb3b', '#00e5ff', '#ffffff']) {
      assert.ok(ratio(token('nav-active-text'), mix(brand, 0.12)) >= 4.5, `active item on ${brand}`);
    }
    assert.ok(ratio('#0f172a', '#ffffff') >= 4.5 && ratio('#334155', '#ffffff') >= 4.5);
  });

  test('light rules use the dark tokens and never a lightened brand shade', () => {
    const active = rule(':root[data-theme="light"] .crm-nav-item.active');
    assert.match(active, /color: var\(--nav-active-text, #065f46\) !important/);
    assert.match(active, /background: var\(--nav-active-bg[^;]*!important/);
    assert.match(active, /border-color: color-mix\(in srgb, var\(--brand-primary\) 35%, transparent\) !important/);
    assert.match(rule(':root[data-theme="light"] .crm-nav-item.active svg'), /stroke: var\(--nav-active-text, #065f46\) !important/);
    for (const sel of [':root[data-theme="light"] .crm-nav-item.active', ':root[data-theme="light"] .crm-nav-badge.badge-real', ':root[data-theme="light"] .crm-nav-badge.badge-plan']) {
      assert.ok(!/brand-(300|400)|emerald-(300|400)/.test(rule(sel)), `${sel} must not use lightened brand shades`);
    }
  });

  test('badges and the user card use the specified colors', () => {
    const real = rule(':root[data-theme="light"] .crm-nav-badge.badge-real');
    assert.match(real, /var\(--badge-real-bg, #dcfce7\)/); assert.match(real, /var\(--badge-real-text, #166534\)/); assert.match(real, /#86efac/);
    const plan = rule(':root[data-theme="light"] .crm-nav-badge.badge-plan');
    assert.match(plan, /var\(--badge-plan-bg, #fef3c7\)/); assert.match(plan, /var\(--badge-plan-text, #92400e\)/); assert.match(plan, /#fde68a/);
    assert.match(rule(':root[data-theme="light"] .user-profile-card'), /background: #ffffff; border: 1px solid var\(--line\)/);
    assert.match(rule(':root[data-theme="light"] .user-profile-card .user-name'), /color: #0f172a !important; font-weight: 700/);
    assert.match(rule(':root[data-theme="light"] .user-profile-card .user-tenant'), /color: #334155 !important/);
  });
});
