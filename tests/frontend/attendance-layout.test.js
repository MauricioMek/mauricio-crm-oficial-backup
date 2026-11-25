const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8').replace(/\r\n/g, '\n');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8').replace(/\r\n/g, '\n');
const view = app.slice(app.indexOf('async renderAttendance(container)'), app.indexOf("const $ = id => container.querySelector('#' + id);", app.indexOf('async renderAttendance(container)')));

describe('Atendimento Virtual keeps every feature on one compact page', () => {
  test('the four rule cards and the test mode card are all still there', () => {
    for (const title of ['Horário de atendimento', 'Regras de entrega', 'Estimativas de prazo', 'Instruções da empresa']) assert.ok(view.includes(`</span>${title}</h3>`), title);
    assert.ok(view.includes("TestModeCard.html('att')"));
    for (const id of ['attStart', 'attEnd', 'attZip', 'attPickupAddress', 'attBase', 'attFranchise', 'attPerKm', 'attKm', 'attDelivery', 'attPickup', 'attInstructions', 'attWelcome']) assert.ok(view.includes(`id="${id}"`), id);
  });

  test('one header holds the form state, the AI pill and the save button; there is no second save bar', () => {
    const hero = view.slice(view.indexOf('<header class="att-hero">'), view.indexOf('</header>'));
    for (const id of ['attSaveBar', 'attState', 'attStateText', 'attStatus', 'attAiPill', 'attSave']) assert.ok(hero.includes(`id="${id}"`), id);
    assert.ok(hero.includes('<button type="submit" form="attForm"'));
    assert.ok(!view.includes('class="att-savebar"'));
    assert.equal((view.match(/id="attSave"/g) || []).length, 1);
  });

  test('layout: two columns, sticky header, one summary strip and a full-width test card', () => {
    assert.match(css, /\.att-page \{ display: grid; grid-template-columns: repeat\(2, minmax\(0, 1fr\)\);[^}]*max-width: 1180px/);
    assert.match(css, /\.att-form, \.att-grid \{ display: contents; \}/);
    assert.match(css, /\.att-page > \.att-hero \{ position: sticky; top: 0;/);
    assert.match(css, /\.att-metrics \{ grid-template-columns: repeat\(4, minmax\(0, 1fr\)\); gap: 0;/);
    assert.match(css, /\.att-page > \.att-test-card \{ grid-column: 1 \/ -1; \}|\.att-page > \.att-hero, \.att-page > \.att-metrics, \.att-page > \.att-test-card \{ grid-column: 1 \/ -1; \}/);
    assert.ok(css.includes('grid-template-areas: "head head head" "toggle field actions" "note note note"'));
  });

  test('one control scale in every card and a single column on small screens', () => {
    assert.match(css, /\.att-card \.form-control \{ min-height: 38px;/);
    assert.match(css, /\.att-day \{ min-height: 36px;/);
    assert.match(css, /@media \(max-width: 1000px\) \{\s*\.att-page \{ grid-template-columns: minmax\(0, 1fr\); \}/);
  });
});
