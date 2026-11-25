const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

describe('Caixa Diário: Route and Navigation', () => {
  test('/app/cash is registered as a protected route', () => {
    assert.ok(app.includes("{ path: '/app/cash', type: 'protected', name: 'crm-cash' }"), 'registered in router');
    assert.ok(app.includes("activeSection === 'cash'") && app.includes('Views.renderCash(contentBody)'), 'view dispatched in shell');
  });

  test('Sidebar Grupo 1 lists Caixa Diário with plan gating', () => {
    assert.ok(app.includes("id: 'cash', path: '/app/cash', label: 'Caixa Diário'"), 'sidebar item present');
    assert.ok(app.includes("cash: 4096"), 'NAV_MODULE_BITS bit flag mapped');
    assert.ok(app.includes("cash: { plan: 'Pro'"), 'PlanGate copy requires Pro plan');
  });

  test('Command Palette allows navigating to Caixa Diário', () => {
    assert.ok(app.includes("title: 'Caixa Diário'"), 'palette title');
    assert.ok(app.includes("path: '/app/cash'"), 'palette destination');
  });

  test('Module status descriptor is configured as Real', () => {
    assert.ok(app.includes("cash: { level: 'Real', working: 'Caixa diário operacional"), 'MODULE_STATUS entry');
  });
});

describe('Caixa Diário: API Client and Handlers', () => {
  test('Api.crm.cash exposes all daily register endpoints', () => {
    assert.ok(app.includes('daily: date => Api.request'), 'daily summary endpoint');
    assert.ok(app.includes('pay: (id, paymentMethod, paidAmount) => Api.request'), 'pay endpoint');
    assert.ok(app.includes('changePaymentMethod: (id, paymentMethod) => Api.request'), 'change payment method endpoint');
    assert.ok(app.includes('adjust: (id, newTotal, reason) => Api.request'), 'adjust value endpoint');
    assert.ok(app.includes('markAllPaid: (date, defaultPaymentMethod) => Api.request'), 'mark all paid endpoint');
  });
});

describe('Caixa Diário: Operational UI Structure', () => {
  test('Header includes date picker with navigation buttons and shift settlement', () => {
    assert.ok(app.includes('id="cashDatePicker"'), 'date picker input');
    assert.ok(app.includes('id="cashPrevDayBtn"'), 'previous day button');
    assert.ok(app.includes('id="cashNextDayBtn"'), 'next day button');
    assert.ok(app.includes('id="cashTodayBtn"'), 'today button');
    assert.ok(app.includes('id="cashMarkAllPaidBtn"'), 'mark all paid button');
  });

  test('Totals summary bar contains all payment method cards and shift total', () => {
    assert.ok(app.includes('id="cashTotalPix"'), 'Pix total');
    assert.ok(app.includes('id="cashTotalDinheiro"'), 'Cash total');
    assert.ok(app.includes('id="cashTotalDebito"'), 'Debit card total');
    assert.ok(app.includes('id="cashTotalCredito"'), 'Credit card total');
    assert.ok(app.includes('id="cashTotalGeral"'), 'Grand total');
    assert.ok(app.includes('id="cashPaidCountLabel"'), 'settled count label');
  });

  test('Pending warning banner summarizes uncollected balance', () => {
    assert.ok(app.includes('class="cash-pending-banner"'), 'pending summary banner container');
    assert.ok(app.includes('id="cashTotalPendente"'), 'pending total amount');
    assert.ok(app.includes('id="cashPendingCountLabel"'), 'pending count label');
  });

  test('Search filter and 2-column operational layout', () => {
    assert.ok(app.includes('id="cashSearchInput"'), 'search input');
    assert.ok(app.includes('id="cashPendingCol"'), 'pending column');
    assert.ok(app.includes('id="cashPendingBadge"'), 'pending count badge');
    assert.ok(app.includes('id="cashPendingColTotal"'), 'pending column total');
    assert.ok(app.includes('id="cashPendingList"'), 'pending list container');

    assert.ok(app.includes('id="cashPaidCol"'), 'paid column');
    assert.ok(app.includes('id="cashPaidBadge"'), 'paid count badge');
    assert.ok(app.includes('id="cashPaidColTotal"'), 'paid column total');
    assert.ok(app.includes('id="cashPaidList"'), 'paid list container');
  });

  test('Card actions provide quick settlement and adjustment modals', () => {
    assert.ok(app.includes('data-cash-pay'), 'quick pay action');
    assert.ok(app.includes('data-cash-adjust'), 'adjust value modal trigger');
    assert.ok(app.includes('data-cash-edit-payment'), 'change payment method modal trigger');
  });
});

describe('Caixa Diário: CSS Design System', () => {
  test('app.css contains all critical styling classes for the cash register', () => {
    assert.ok(css.includes('.cash-page'), '.cash-page');
    assert.ok(css.includes('.cash-totals-bar'), '.cash-totals-bar');
    assert.ok(css.includes('.cash-stat-card'), '.cash-stat-card');
    assert.ok(css.includes('.cash-pending-banner'), '.cash-pending-banner');
    assert.ok(css.includes('.cash-columns-grid'), '.cash-columns-grid');
    assert.ok(css.includes('.cash-column'), '.cash-column');
    assert.ok(css.includes('.cash-card'), '.cash-card');
    assert.ok(css.includes('.cash-badge.is-pix'), '.cash-badge.is-pix');
    assert.ok(css.includes('.cash-badge.is-money'), '.cash-badge.is-money');
    assert.ok(css.includes('.cash-quick-pay'), '.cash-quick-pay');
  });
});
