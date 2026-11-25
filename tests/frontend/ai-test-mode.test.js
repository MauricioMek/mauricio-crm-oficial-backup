const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

describe('AI homologation mode card', () => {
  test('one shared card is rendered on /app/attendance and inside the WhatsApp drawer', () => {
    assert.ok(app.includes('const TestModeCard = {'));
    assert.ok(app.includes("TestModeCard.html('att')"));
    assert.ok(app.includes("TestModeCard.html('waHub')"));
    assert.ok(app.includes("TestModeCard.bind(container, 'att')"));
    assert.ok(app.includes("TestModeCard.bind(drawer, 'waHub')"));
    assert.ok(app.includes('testCard.load();'));
  });

  test('card carries the safety badge, the switch, the number input and the explicit warnings', () => {
    assert.ok(app.includes('Modo de Teste da IA (Homologação)'));
    assert.ok(app.includes('class="tm-badge"'));
    assert.ok(app.includes('class="tm-toggle"'));
    assert.ok(app.includes('Ligado para'));
    assert.ok(app.includes("badge.textContent = on ? 'Ligado' : 'Desligado'"));
  });

  test('saving rewrites only the test fields of the assistant profile', () => {
    assert.ok(app.includes('settings: { ...(current?.settings || {}), aiTestMode: mode, aiTestNumbers: typed }'));
    assert.ok(app.includes('settings.aiTestMode === true || settings.AiTestMode === true'));
  });

  test('styles highlight the active mode', () => {
    assert.ok(css.includes('.tm-toggle[data-on="1"]'));
    assert.ok(css.includes('.tm-card.is-active'));
    assert.ok(css.includes('.tm-banner'));
  });
});
