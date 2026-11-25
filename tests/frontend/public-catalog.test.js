const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const html = fs.readFileSync(path.join(root, 'catalog.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'catalog.css'), 'utf8');

describe('Public catalog ZeroPaper flow', () => {
  test('renders service cards with price and add button', () => {
    assert.ok(html.includes('pcc-item'));
    assert.ok(html.includes('pcc-price'));
    assert.ok(html.includes('pcc-quick'));
    assert.ok(html.includes('no pedido'));
    assert.ok(css.includes('.pcc-item'));
  });

  test('shows the floating bar when items are selected', () => {
    assert.ok(html.includes('cat-bar'));
    assert.ok(html.includes('state.carts'));
    assert.ok(html.includes('renderCart'));
    assert.ok(css.includes('.cat-bar'));
  });

  test('masks the Brazilian phone and validates it', () => {
    assert.ok(html.includes('function maskBrPhone'));
    assert.ok(html.includes('(11) 99999-9999'));
    assert.ok(html.includes('classList.add(\'invalid\')') || html.includes('classList.toggle(\'invalid\''));
  });

  test('builds the WhatsApp URL with the company number', () => {
    assert.ok(html.includes('whatsappNumber'));
    assert.ok(html.includes('https://wa.me/'));
    assert.ok(!html.includes('wa.me/${phone}') || html.includes('state.catalog.whatsappNumber'));
  });
});

describe('Public catalog hardening', () => {
  test('escapes catalog data before inserting it as HTML', () => {
    assert.ok(html.includes('const esc = value =>'));
    assert.ok(html.includes('${esc(p.name)}'));
    assert.ok(html.includes('${esc(state.catalog.name)}'));
    assert.ok(!html.includes('<h2>${p.name}</h2>'));
    assert.ok(!html.includes('<h1>${state.catalog.name}</h1>'));
  });

  test('only http(s) logos and valid hex colors are applied', () => {
    assert.ok(html.includes('safeHttpUrl(state.catalog.logoUrl)'));
    assert.ok(html.includes("/^#[0-9a-f]{6}$/i.test(state.catalog.primaryColorHex"));
  });

  test('the order sheet closes with Escape and on backdrop click', () => {
    assert.ok(html.includes("e.key === 'Escape'"));
    assert.ok(html.includes("e.target === $('detailSheet')"));
    assert.ok(html.includes('id="view-cart"'));
    assert.ok(html.includes('id="view-checkout"'));
  });
});

describe('Public catalog scheduling', () => {
  test('the service checkout collects a mandatory date and period and sends them with the order', () => {
    assert.ok(html.includes('name="scheduledDate"'));
    assert.ok(html.includes('name="scheduledSlot"'));
    assert.ok(!html.includes('name="preferredDate"'));
    assert.ok(!html.includes("$('preferredDate')"));
    assert.ok(html.includes('preferredTimeSlot: preferredSlot'));
    assert.ok(html.includes('saved.opportunityId || saved.leadId'));
    assert.ok(css.includes('.cat-row'));
  });

  test('past dates are rejected before sending', () => {
    assert.ok(html.includes('preferredDate < localToday()'));
  });
});

describe('Public catalog strict service and product funnels', () => {
  test('shows a clean hybrid gate and keeps one isolated cart per flow', () => {
    assert.ok(html.includes('id="catalogGate"'));
    assert.ok(html.includes('Como você deseja ser atendido hoje?'));
    assert.ok(html.includes('Catálogo de Serviços'));
    assert.ok(html.includes('Catálogo de Produtos'));
    assert.ok(html.includes('data-gate-flow="services"'));
    assert.ok(html.includes('data-gate-flow="products"'));
    assert.ok(html.includes('id="flowSwitch"'));
    assert.ok(html.includes('id="catalogModeServices"'));
    assert.ok(html.includes('id="catalogModeProducts"'));
    assert.ok(html.includes('data-catalog-mode="services"'));
    assert.ok(html.includes('data-catalog-mode="products"'));
    assert.ok(html.includes('carts: { services: new Map(), products: new Map() }'));
    assert.ok(html.includes('const activeCart = () => state.carts[state.catalogMode]'));
    assert.ok(html.includes("url.searchParams.set('tipo'"));
    assert.ok(html.includes("requestedType === 'servico'"));
    assert.ok(html.includes("requestedType === 'produto'"));
    assert.ok(css.includes('.catalog-gate'));
    assert.ok(css.includes('.catalog-flow-switch'));
  });

  test('uses a scheduling checkout for services and an order checkout for products', () => {
    assert.ok(html.includes('Agendamento com data e horário'));
    assert.ok(html.includes('Duração informada antes de agendar'));
    assert.ok(html.includes("'Confirmar Agendamento'"));
    assert.ok(html.includes("'Enviar Pedido'"));
    assert.ok(html.includes('id="serviceDuration"'));
    assert.ok(!html.includes('id="optionalSchedule"'));
    assert.ok(html.includes("scheduledDate: services ? preferredDate : null"));
    assert.ok(html.includes("fulfillment: delivery ? 'delivery' : 'pickup'"));
  });

  test('keeps personal delivery links compatible', () => {
    assert.ok(html.includes("match(/^\\/d\\/([^/]+)\\/?$/i)"));
    assert.ok(html.includes('personalCode'));
  });
});

describe('Public catalog header and service details', () => {
  const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
  const appCss = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

  test('the header has no "Atendimento Online" badge and no visitor theme toggle', () => {
    assert.ok(!html.includes('cat-online'));
    assert.ok(!html.includes('Atendimento Online'));
    assert.ok(!html.includes('catalogThemeToggle'));
    assert.ok(!html.includes('m2k-catalog-theme'));
    assert.ok(!html.includes('Dúvidas no WhatsApp'));
    assert.ok(html.includes("document.documentElement.dataset.theme = 'light'"));
  });

  test('clicking a service card opens a details modal, while the add buttons act directly', () => {
    assert.ok(html.includes('function openItemDetailsModal(p)'));
    assert.ok(html.includes("e.target.closest('.pcc-quick')"));
    assert.ok(html.includes('id="detailQty"'));
    assert.ok(html.includes('Adicionar ao pedido'));
    assert.ok(html.includes('esc(p.description'));
    assert.ok(css.includes('.item-detail'));
  });

  test('catalog accents follow the catalog color instead of a hard-coded green', () => {
    assert.ok(!/color:\s*#10b981;/.test(css));
    assert.ok(!/rgba\(16,\s*185,\s*129/.test(css));
  });

  test('the company tab separates identity, app look and the public catalog look', () => {
    assert.ok(app.includes('name="catalogColorHex"'));
    assert.ok(!app.includes('name="catalogThemeMode"')); // the public catalog has a fixed light look
    assert.ok(app.includes('Tema do app'));
    assert.ok(!app.includes('Tema do catálogo'));
    assert.ok(app.includes('Abrir Catálogo'));
    assert.ok(app.includes('/api/tenant/catalog-appearance'));
    assert.ok(app.includes('id="catalogLinkCopy"'));
  });

  test('app colors are applied before the catalog request so a server failure never blocks them', () => {
    const save = app.slice(app.indexOf("form.addEventListener('submit', async e"), app.indexOf('async renderPipeline(container)'));
    assert.ok(save.indexOf("setProperty('--brand-primary'") < save.indexOf('/api/tenant/catalog-appearance'));
    assert.ok(save.includes('catálogo público não'));
  });

  test('the Nexus mark shows a collapse hint, tooltip and Ctrl+B shortcut', () => {
    assert.ok(app.includes('nexus-chevron'));
    assert.ok(app.includes('Clique na logo para recolher a barra lateral (Ctrl+B)'));
    assert.ok(app.includes("e.key.toLowerCase() === 'b'"));
    assert.ok(appCss.includes('.nexus-chevron'));
    assert.ok(!appCss.includes('content: " ab"') && !appCss.includes('content: " bb"'));
  });
});
