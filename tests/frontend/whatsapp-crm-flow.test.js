const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');

describe('WhatsApp CRM flow', () => {
  test('kanban card renders WhatsApp badge, last message and compact call button', () => {
    assert.ok(app.includes('class="kanban-lastmsg"'));
    assert.ok(app.includes('channel-badge channel-whatsapp'));
    assert.ok(app.includes('waButton(card.leadPhone, card.leadName, { compact: true })'));
    assert.ok(app.includes("e.target.closest('[data-wa]')"));
  });

  test('opportunity modal shows the conversation and the WhatsApp action', () => {
    assert.ok(app.includes('conversationHtml(item.messages)'));
    assert.ok(app.includes("waButton(item.leadPhone, item.leadName, { label: 'Chamar no WhatsApp' })"));
    assert.ok(app.includes("m.direction === 'Inbound' ? 'wa-in' : 'wa-out'"));
  });

  test('inbox loads communication messages and paints chat bubbles', () => {
    assert.ok(app.includes('/api/crm/communication/messages?pageSize=100'));
    assert.ok(app.includes('wa-bubble'));
    assert.ok(app.includes('wa-in'));
    assert.ok(app.includes('wa-out'));
  });

  test('the WhatsApp page prepares a tenant QR code and polls the connection', () => {
    assert.ok(app.includes('Gerar QR Code para Conectar'));
    assert.ok(app.includes('/api/crm/whatsapp/prepare'));
    assert.ok(app.includes('/api/crm/whatsapp/status'));
    assert.ok(app.includes('setInterval(refreshConnection, 8000)'));
    assert.ok(app.includes('QR Code atualizado'));
    assert.ok(app.includes('clearInterval(window.__waPoll)'));
    assert.ok(css.includes('.wa-qr-image'));
  });

  test('styles cover the WhatsApp badge, truncated preview and bubbles', () => {
    assert.ok(css.includes('.channel-badge.channel-whatsapp'));
    assert.ok(css.includes('#25D366') || css.includes('#25d366'));
    assert.ok(css.includes('.kanban-lastmsg'));
    assert.ok(css.includes('text-overflow: ellipsis'));
    assert.ok(css.includes('.wa-bubble'));
    assert.ok(css.includes('font-size: 12px'));
  });
});
