const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8').replace(/\r\n/g, '\n');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8').replace(/\r\n/g, '\n');
const enumSource = fs.readFileSync(path.resolve(__dirname, '..', '..', 'src', 'M2K.Domain', 'Enums', 'PlanModule.cs'), 'utf8');
const catalogSource = fs.readFileSync(path.resolve(__dirname, '..', '..', 'src', 'M2K.Domain', 'Common', 'PlanCatalog.cs'), 'utf8');

describe('Three plans: Start, Pro and Enterprise', () => {
  test('only three plans are sold and named like the commercial offer', () => {
    assert.match(app, /\{ value: 0, label: 'Start' \}/);
    assert.match(app, /\{ value: 1, label: 'Pro' \}/);
    assert.match(app, /\{ value: 2, label: 'Enterprise' \}/);
    assert.match(app, /\{ value: 3, label: 'Personalizado', legacy: true \}/);
    assert.ok(app.includes('const SELLABLE_PLANS = PLAN_TIERS.filter(tier => !tier.legacy);'));
    assert.ok(app.includes('${SELLABLE_PLANS.map(tier =>'), 'the admin plan select offers only the sold plans');
  });

  test('module bits in the client match the C# enum', () => {
    for (const [name, bit] of [['Alerts', 4096], ['Pipeline', 8192], ['BrandColors', 16384], ['AiTone', 32768]]) {
      assert.ok(enumSource.includes(`${name} = ${bit},`), `${name} in PlanModule.cs`);
      assert.ok(app.includes(`{ bit: ${bit}, name: '${name}'`), `${name} in PLAN_MODULES`);
    }
    assert.match(app, /pipeline: 8192,\s*\n\s*opportunities: 8192/);
    assert.ok(app.includes('alerts: 4096'));
    assert.ok(app.includes('attendance: 32'), 'Start keeps the AI attendance screen');
  });

  test('plan matrix: Start has no alerts or funnel, Pro adds them, Enterprise is everything', () => {
    const defaults = catalogSource.slice(catalogSource.indexOf('GetDefaultModulesForTier(PlanTier tier)'));
    const start = defaults.slice(defaults.indexOf('PlanTier.Basic =>'), defaults.indexOf('PlanTier.Professional =>'));
    const pro = defaults.slice(defaults.indexOf('PlanTier.Professional =>'), defaults.indexOf('PlanTier.Master =>'));
    for (const locked of ['Alerts', 'Pipeline', 'BrandColors', 'AiTone', 'Reports']) assert.ok(!start.includes(`PlanModule.${locked}`), `Start must not include ${locked}`);
    for (const included of ['Alerts', 'Pipeline', 'BrandColors', 'AiTone']) assert.ok(pro.includes(`PlanModule.${included}`), `Pro includes ${included}`);
    assert.ok(!pro.includes('PlanModule.Reports'));
    assert.match(defaults, /PlanTier\.Master =>\s*PlanModule\.All/);
  });
});

describe('Shop-window sidebar: locked items stay visible', () => {
  test('provisional [Real] badges are gone from the sidebar', () => {
    assert.ok(!app.includes("MODULE_STATUS[item.id].level === 'Real' ? 'badge-real'"), 'the sidebar no longer renders the Real badge');
    assert.ok(!app.includes('badge-plan">Plano</span>'), 'no "Plano" text badge either');
  });

  test('locked items are buttons with a lock icon that open the upgrade modal', () => {
    assert.ok(app.includes(`'button type="button" data-upgrade="'`));
    assert.ok(app.includes('<span class="crm-nav-lock" aria-hidden="true">🔒</span>'));
    assert.ok(app.includes('PlanGate.bindSidebar(document.querySelector(\'.crm-sidebar\'));'));
    assert.ok(app.includes("const item = event.target.closest?.('[data-upgrade]');"));
    assert.ok(app.includes('openUpgrade(id) {'));
    assert.ok(css.includes('button.crm-nav-item.locked'));
  });

  test('every upgrade card says what the feature does and which plan unlocks it', () => {
    const copy = app.slice(app.indexOf('COPY: {'), app.indexOf('copyFor(id)'));
    for (const id of ['alerts', 'pipeline', 'reports', 'team', 'automation', 'brandColors']) assert.ok(copy.includes(`${id}: {`) || copy.includes(`'${id}': {`), id);
    assert.ok(copy.includes("plan: 'Enterprise'") && copy.includes("plan: 'Pro'"));
    assert.ok(app.includes('Disponível no plano'));
    assert.ok(app.includes('contentBody.innerHTML = PlanGate.lockedCardHtml(activeSection);'), 'a locked URL explains instead of dead-ending');
  });

  test('brand colors are read-only without the Pro plan', () => {
    assert.ok(app.includes('hasBrandColors() { return AuthStore.isPlatformAdmin || (this.modules() & 16384) === 16384; }'));
    assert.ok(app.includes('PlanGate.lockBrandColors(modal, form);'));
    assert.ok(app.includes("['primaryColorHex', 'secondaryColorHex', 'catalogColorHex'].forEach"));
    assert.ok(app.includes('Branding.isValid(prefs.primaryColorHex) && PlanGate.hasBrandColors()'));
  });
});

describe('SuperAdmin: WhatsApp channel, quotas and exchange rate', () => {
  test('tenant details open the messaging and quota modal', () => {
    assert.ok(app.includes('id="detailsMessagingBtn"'));
    assert.ok(app.includes('const openMessagingModal = tenant => {'));
    assert.ok(app.includes('/api/admin/tenants/${encodeURIComponent(tenant.id)}/messaging'));
  });

  test('policy fields: franchise, both rates, channel and Phone Number ID', () => {
    for (const field of ['name="channel"', 'name="metaPhoneNumberId"', 'name="tier1Limit"', 'name="tier1Rate"', 'name="tier2Rate"']) assert.ok(app.includes(field), field);
    assert.ok(app.includes('Consumo de ${escapeHtml(data.period)}'));
    assert.ok(app.includes('class="msg-bar"'));
  });

  test('the exchange rate is fetched only when the admin presses the button', () => {
    assert.ok(app.includes("Api.request('/api/admin/fx/usd-brl')"));
    assert.ok(app.includes('Consultar câmbio USD/BRL'));
    assert.ok(app.includes('data-fx-fill="tier1Rate"') && app.includes('data-fx-fill="tier2Rate"'));
    assert.equal((app.match(/\/api\/admin\/fx\/usd-brl/g) || []).length, 1, 'one call site, no polling');
  });

  test('the webhook URL to register at Meta is shown and copyable', () => {
    assert.ok(app.includes('/api/public/webhooks/whatsapp'));
    assert.ok(app.includes('id="msgWebhookCopy"'));
  });
});
