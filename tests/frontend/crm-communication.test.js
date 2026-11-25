const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');
const mockComm = fs.readFileSync(path.join(root, 'wwwroot', 'mocks', 'mock-communication.js'), 'utf8');

describe('CRM Communication & Inbox UX Prototype (CP6-F)', () => {
  test('defines isolated MockCommunicationService with multi-channel conversations', () => {
    assert.ok(mockComm.includes('MockCommunicationService'));
    assert.ok(mockComm.includes('getConversations'));
    assert.ok(mockComm.includes('sendMessage'));
    assert.ok(mockComm.includes('toggleHandoff'));
    assert.ok(mockComm.includes('getTemplates'));
    assert.ok(mockComm.includes('whatsapp'));
    assert.ok(mockComm.includes('email'));
  });

  test('implements 3-pane inbox (conversations, chat, contact context)', () => {
    assert.ok(app.includes('renderInbox'));
    assert.ok(app.includes('inbox-workspace'));
    assert.ok(app.includes('inbox-chat-pane'));
    assert.ok(app.includes('inbox-contact-context'));
    assert.ok(app.includes('toggleHandoffBtn'));
    assert.ok(app.includes('useTemplateBtn'));
    assert.ok(css.includes('.inbox-workspace'));
    assert.ok(css.includes('.chat-bubble.outbound'));
  });

  test('implements message template management and insertion', () => {
    assert.ok(app.includes('renderTemplates'));
    assert.ok(app.includes('newTemplateBtn'));
    assert.ok(mockComm.includes('{{nome}}'));
  });
});
