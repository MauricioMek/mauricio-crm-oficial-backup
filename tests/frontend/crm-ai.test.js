const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8').replace(/\r\n/g, '\n');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8').replace(/\r\n/g, '\n');
const html = fs.readFileSync(path.join(root, 'index.html'), 'utf8');
const view = app.slice(app.indexOf('async renderAi(container)'), app.indexOf('CRM PRODUCTS & SERVICES VIEW'));

test('Assistente IA is the real control center of the AI (no more mock copilot)', async t => {
  await t.test('the legacy mock service and its script are gone', () => {
    assert.ok(!fs.existsSync(path.join(root, 'mocks', 'mock-ai.js')));
    assert.ok(!html.includes('mock-ai.js'));
    assert.ok(!view.includes('M2K_Mocks'));
    assert.ok(!view.includes('askAssistant'));
  });

  await t.test('shows the state of the AI with a switch, and the rules it is using', () => {
    assert.ok(view.includes('id="aicToggle"') && view.includes('id="aicPill"'));
    assert.ok(view.includes("Api.request('/api/crm/whatsapp/assistant', { method: 'PUT'"));
    assert.ok(view.includes("Api.request('/api/crm/whatsapp/assistant-profile')"));
    for (const label of ['Horário', 'Entrega e frete', 'Retirada', 'Prazos', 'Boas-vindas', 'Instruções da empresa']) assert.ok(view.includes(`'${label}'`), label);
    assert.ok(view.includes('href="/app/attendance" data-link'), 'rules are edited in Atendimento Virtual');
  });

  await t.test('has a test chat that uses the real endpoint', () => {
    assert.ok(view.includes('id="aicChat"') && view.includes('id="aicForm"'));
    assert.ok(view.includes("Api.request('/api/crm/ai/suggest-reply'"));
    assert.ok(view.includes('Nada é enviado a clientes reais'));
    assert.ok(view.includes('data-sample'));
  });

  await t.test('lists live conversations with a one-tap pause per customer', () => {
    assert.ok(view.includes("Api.request('/api/crm/attendance')"));
    assert.ok(view.includes('/api/crm/attendance/${encodeURIComponent(chat.phone)}/ai-toggle'));
    assert.ok(view.includes('IA pausada') && view.includes('IA ativa'));
  });

  await t.test('brings the homologation card, the message quota and the real answer history', () => {
    assert.ok(view.includes("TestModeCard.html('aic')") && view.includes("TestModeCard.bind(container, 'aic')"));
    assert.ok(view.includes("WhatsAppUsage.html('aic')") && view.includes("WhatsAppUsage.bind(container, 'aic')"));
    assert.ok(view.includes("Api.request('/api/crm/ai/history?pageSize=8')"));
  });

  await t.test('uses the same layout scale as Atendimento Virtual and is named Assistente IA in the menu', () => {
    assert.ok(view.includes('class="att-page aic-page"'));
    assert.ok(css.includes('.aic-chat') && css.includes('.aic-convo') && css.includes('.aic-rules'));
    assert.ok(app.includes("label: 'Assistente IA'") && !app.includes("label: 'Assistente AI'"));
    assert.ok(app.includes("ai: { level: 'Real'"));
  });
});
