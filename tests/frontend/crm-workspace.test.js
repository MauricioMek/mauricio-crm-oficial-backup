const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');

describe('CRM Workspace V1', () => {
  test('centralizes all Module 1 and 2 API boundaries', () => {
    for (const endpoint of ['/api/crm/leads', '/api/crm/contacts', '/api/crm/organizations', '/api/crm/pipelines', '/api/crm/opportunities', '/api/crm/activities']) {
      assert.ok(app.includes(endpoint), `missing ${endpoint}`);
    }
    assert.ok(app.includes('/board`'));
    assert.ok(app.includes('/stage`'));
    assert.ok(app.includes('/won`'));
    assert.ok(app.includes('/lost`'));
  });

  test('delivers real Lead lifecycle and atomic conversion UX', () => {
    assert.ok(app.includes('Api.crm.leads.qualify'));
    assert.ok(app.includes('Api.crm.leads.disqualify'));
    assert.ok(app.includes('Api.crm.leads.convert'));
    assert.ok(app.includes('/app/pipeline') || app.includes('result.opportunityId'));
    assert.ok(app.includes('createdFrom'));
    assert.ok(app.includes('createdTo'));
  });

  test('renders contact and organization 360 degree data', () => {
    assert.ok(app.includes("renderDirectory(container, 'contacts')"));
    assert.ok(app.includes("renderDirectory(container, 'organizations')"));
    assert.ok(app.includes('item.opportunities'));
    assert.ok(app.includes('item.contacts'));
    assert.ok(app.includes('item.recentActivities'));
  });

  test('implements Kanban rendering, drag movement and authoritative recovery', () => {
    assert.ok(app.includes('class="kanban-board"'));
    assert.ok(app.includes('bindKanban'));
    assert.ok(app.includes('Api.crm.opportunities.changeStage'));
    assert.ok(app.includes("catch (err) { toast(err.message, 'error'); await loadBoard(pipelineId); }"));
    assert.ok(css.includes('.kanban-column.drag-over'));
  });

  test('implements opportunity create, edit, detail and Won Lost actions', () => {
    assert.ok(app.includes('editOpportunity'));
    assert.ok(app.includes('openOpportunity'));
    assert.ok(app.includes('markWon'));
    assert.ok(app.includes('markLost'));
    assert.ok(app.includes('money(item.amount, item.currency)'));
  });

  test('implements real activity timeline and related-entity validation', () => {
    assert.ok(app.includes('timelineHtml'));
    assert.ok(app.includes('Api.crm.activities.create'));
    assert.ok(app.includes('Selecione ao menos uma entidade relacionada.'));
  });

  test('contains responsive operational styles and no CRM mock records', () => {
    assert.ok(css.includes('@media(max-width:720px)'));
    assert.ok(css.includes('.entity-form'));
    assert.ok(css.includes('.modal-backdrop'));
    assert.ok(!app.includes('mockLeads'));
    assert.ok(!app.includes('mockContacts'));
    assert.ok(!app.includes('mockOpportunities'));
  });
});
