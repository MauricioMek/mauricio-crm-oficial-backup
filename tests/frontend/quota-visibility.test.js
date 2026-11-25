const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8').replace(/\r\n/g, '\n');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8').replace(/\r\n/g, '\n');
const controller = fs.readFileSync(path.resolve(__dirname, '..', '..', 'Controllers', 'Crm', 'WhatsAppConnectionController.cs'), 'utf8');

// Loads the real WhatsAppUsage object from app.js with tiny stand-ins for the helpers it needs.
const loadUsage = () => {
  const start = app.indexOf('const WhatsAppUsage = {');
  const end = app.indexOf('  // SuperAdmin month-end closing');
  assert.ok(start > 0 && end > start, 'WhatsAppUsage block found');
  const code = app.slice(start, end).replace('const WhatsAppUsage =', 'var WhatsAppUsage =');
  const ctx = {
    escapeHtml: v => String(v), attr: v => String(v), AuthStore: { activeTenant: { name: 'Loja' } },
    toast() {}, Api: { request: async () => ({}) }, window: {}, navigator: {}, setTimeout
  };
  vm.createContext(ctx);
  vm.runInContext(code, ctx);
  return ctx.WhatsAppUsage;
};

const meta = (over = {}) => ({
  period: '2026-11', usedCount: 100, tier1Limit: 1800, tier1Rate: 0.2, tier2Rate: 0.35, tier1Cost: 20, tier2Cost: 0, totalCost: 20,
  percentage: 5, channel: 'meta', allowOverquota: true, level: 'ok', ownerWhatsApp: '', ...over
});

describe('Merchant consumption card (WhatsApp hub and /app/whatsapp)', () => {
  test('the card and its banner are mounted in the hub drawer and on the WhatsApp page', () => {
    assert.ok(app.includes("${WhatsAppUsage.html('waHub')}"));
    assert.ok(app.includes("const usageCard = WhatsAppUsage.bind(drawer, 'waHub');"));
    assert.ok(app.includes('usageCard.load();'));
    assert.ok(app.includes('WhatsAppUsage.mountOnPage(container);'));
    assert.ok(app.includes('<div id="inboxUsageSlot"></div>'));
    assert.ok(app.includes("Api.request('/api/crm/whatsapp/usage')"));
  });

  test('Meta channel: progress bar with percentage, franchise detail, next band and accumulated cost', () => {
    const usage = loadUsage();
    const html = usage.cardHtml(meta({ usedCount: 1500, percentage: 83, level: 'warning', totalCost: 300, tier1Cost: 300 }));
    assert.ok(html.includes('role="progressbar"') && html.includes('83%'));
    assert.ok(html.includes('1.500 de 1.800 mensagens da franquia'));
    assert.match(html, /R\$\s?0,20\/msg/);
    assert.match(html, /Próxima faixa: R\$\s?0,35\/msg/);
    assert.match(html, /Custo de API no mês[\s\S]*R\$\s?300,00/);
    assert.ok(html.includes('Solicitar aumento de franquia'));
  });

  test('status colors: green under 80%, amber from 80%, red/purple at the limit and in the excess band', () => {
    const usage = loadUsage();
    assert.ok(usage.cardHtml(meta({ level: 'ok' })).includes('class="is-ok"'));
    assert.ok(usage.cardHtml(meta({ level: 'warning', percentage: 85 })).includes('class="is-warning"'));
    assert.ok(usage.cardHtml(meta({ level: 'limit', percentage: 100 })).includes('class="is-limit"'));
    const over = usage.cardHtml(meta({ level: 'over', percentage: 111, usedCount: 2000, tier2Cost: 70, totalCost: 430 }));
    assert.ok(over.includes('class="is-over"') && over.includes('width:100%'), 'the bar never overflows');
    assert.match(over, /Excedente \(faixa 2\)[\s\S]*R\$\s?70,00/);
    assert.match(css, /\.wu-bar i\.is-warning \{ background: #f59e0b; \}/);
    assert.match(css, /\.wu-bar i\.is-limit, \.wu-bar i\.is-over \{ background: linear-gradient\(90deg, #a855f7, #ef4444\); \}/);
    assert.match(css, /\.wu-bar i \{[^}]*background: #34d399/);
  });

  test('QR code channel shows the direct-connection badge instead of a quota', () => {
    const html = loadUsage().cardHtml(meta({ channel: 'evolution' }));
    assert.ok(html.includes('Conexão direta via aparelho'));
    assert.ok(html.includes('Sem cobrança de cota por mensagem'));
    assert.ok(!html.includes('progressbar'));
  });

  test('without permission to exceed, the card says the automatic sending pauses', () => {
    const html = loadUsage().cardHtml(meta({ allowOverquota: false, level: 'limit', percentage: 100 }));
    assert.ok(html.includes('o envio automático pausa e o atendimento manual continua'));
    assert.ok(!html.includes('Próxima faixa'));
  });

  test('the request button opens a WhatsApp chat with the platform owner, or copies the text when there is no number yet', () => {
    assert.ok(app.includes("window.open(`https://wa.me/${data.ownerWhatsApp}?text=${encodeURIComponent(message)}`"));
    assert.ok(app.includes('O contato do suporte ainda não foi configurado'));
    assert.ok(controller.includes('Platform:OwnerWhatsApp'));
  });
});

describe('80% and 100% banners', () => {
  test('80%: the exact warning sentence', () => {
    assert.equal(loadUsage().bannerText(meta({ level: 'warning', percentage: 80 })), 'Atenção: sua empresa utilizou 80% da franquia mensal de mensagens.');
  });

  test('100% with excess allowed: the excess rate goes in the sentence', () => {
    const text = loadUsage().bannerText(meta({ level: 'limit', percentage: 100 }));
    assert.match(text, /^Você atingiu o limite da franquia do plano\. Mensagens adicionais serão tarifadas na faixa de excedente \(R\$\s?0,35\/msg\)\.$/);
    assert.equal(loadUsage().bannerText(meta({ level: 'over', percentage: 130 })), text);
  });

  test('100% without permission to exceed: automatic sending paused, manual service continues', () => {
    const text = loadUsage().bannerText(meta({ level: 'limit', allowOverquota: false }));
    assert.ok(text.includes('O envio automático está pausado') && text.includes('atendimento manual continua'));
  });

  test('no banner while under 80% or on the QR code channel', () => {
    const usage = loadUsage();
    assert.equal(usage.bannerText(meta({ level: 'ok' })), '');
    assert.equal(usage.bannerText(meta({ level: 'over', channel: 'evolution' })), '');
    assert.ok(css.includes('.wu-banner.is-warning') && css.includes('.wu-banner.is-limit, .wu-banner.is-over'));
  });
});

describe('SuperAdmin monthly closing', () => {
  test('a button in the admin header opens the closing modal', () => {
    assert.ok(app.includes('id="adminBillingBtn">Fechamento Mensal de Cotas'));
    assert.ok(app.includes("container.querySelector('#adminBillingBtn').addEventListener('click', () => openBillingModal());"));
    assert.ok(app.includes('const openBillingModal = () => {'));
  });

  test('month selector, clean table per company, grand total, copy and CSV export', () => {
    assert.ok(app.includes('type="month" id="billMonth"'));
    assert.ok(app.includes('/api/admin/messaging/billing-summary?period='));
    for (const header of ['Empresa', 'Canal', 'Mensagens', 'Faixa 1', 'Faixa 2', 'Total a cobrar']) assert.ok(app.includes(`${header}</th>`), header);
    assert.ok(app.includes('Total da plataforma'));
    assert.ok(app.includes('id="billCopy"') && app.includes('Copiar resumo'));
    assert.ok(app.includes('id="billCsv"') && app.includes('Exportar CSV'));
    assert.ok(app.includes('fechamento-whatsapp-${summary.period}.csv'));
    assert.ok(app.includes('TOTAL A FATURAR'));
  });

  test('the tenant policy modal can switch the overquota flag', () => {
    assert.ok(app.includes('name="allowOverquota"'));
    assert.ok(app.includes('allowOverquota: form.elements.allowOverquota.checked'));
  });
});
