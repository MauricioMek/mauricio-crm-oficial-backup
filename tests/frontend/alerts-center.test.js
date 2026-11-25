const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

describe('Clientes screen after the legacy cleanup', () => {
  test('Contatos and Empresas tabs are gone from the Clientes view', () => {
    const leads = app.slice(app.indexOf('<h2>Clientes</h2>') - 400, app.indexOf('<h2>Clientes</h2>') + 1500);
    assert.ok(leads.includes('<h2>Clientes</h2>'));
    assert.ok(!leads.includes('directoryTabs'));
    assert.ok(!app.includes('crm-directory-tabs'));
  });

  test('menu and palette no longer offer Contatos / Empresas as destinations', () => {
    assert.ok(!app.includes("title: 'Contatos (Módulo Real)'"));
    assert.ok(!app.includes("title: 'Empresas (Módulo Real)'"));
    assert.ok(app.includes("label: 'Clientes'"));
  });
});

describe('Central de Alertas (/app/alerts)', () => {
  test('has a protected route, a view and the top navigation entry', () => {
    assert.ok(app.includes("{ path: '/app/alerts', type: 'protected', name: 'crm-alerts' }"));
    assert.ok(app.includes("activeSection === 'alerts'") && app.includes('Views.renderAlerts(contentBody)'));
    const nav = app.indexOf("{ id: 'alerts', path: '/app/alerts'");
    assert.ok(nav > 0, 'alerts nav item');
    const orders = app.indexOf("{ id: 'orders', path: '/app/orders'");
    const products = app.indexOf("{ id: 'products', path: '/app/products'");
    assert.ok(orders > 0 && orders < nav && nav < products, 'alerts is the second item of the shopper menu, right after live orders');
  });

  test('header bell links to the center and shows the pending count', () => {
    assert.ok(app.includes('id="crmAlertsBtn"') && app.includes('href="/app/alerts"'));
    assert.ok(app.includes('id="crmAlertsCount"'));
    assert.ok(css.includes('.crm-alert-count'));
  });

  test('the watcher counts received orders plus conversations waiting for a person', () => {
    assert.ok(app.includes("Api.request('/api/crm/attendance')"));
    assert.ok(app.includes('c.needsHumanAttention || c.isAiMuted'));
    assert.ok(app.includes("this.paintBadges(received.filter(o => !isServiceOrder(o)).length, this.attention.filter(c => c.needsHumanAttention).length, received.filter(isServiceOrder).length)"));
    assert.ok(app.includes("'navAlertsCount'"));
  });

  test('lists conversations and new orders with one-tap actions', () => {
    assert.ok(app.includes('id="alrChats"') && app.includes('id="alrOrders"'));
    assert.ok(app.includes('Abrir conversa') && app.includes('data-resume'));
    assert.ok(app.includes("setStatus(btn.dataset.accept, 'preparing')"));
    assert.ok(app.includes('https://wa.me/${digits}'));
  });

  test('manager WhatsApp card reads and writes OwnerAlertPhone without touching other settings', () => {
    assert.ok(app.includes('id="alrOwnerPhone"') && app.includes('id="alrOwnerForm"'));
    assert.ok(app.includes("/api/crm/whatsapp/assistant-profile"));
    assert.ok(app.includes('settings: { ...(current?.settings || {}), ownerAlertPhone: digits || null'));
    assert.ok(app.includes('profile?.canCustomizeAi === true'));
  });

  test('alert text is escaped before it reaches the DOM', () => {
    assert.ok(app.includes('${escapeHtml(name)}'));
    assert.ok(app.includes('${escapeHtml(c.phone)}'));
    assert.ok(app.includes('${escapeHtml(o.customerName)}'));
  });
});
