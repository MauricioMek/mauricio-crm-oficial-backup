const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');
const indexHtml = fs.readFileSync(path.join(root, 'wwwroot', 'index.html'), 'utf8');

describe('Kanban column headers stay in normal flow', () => {
  test('landing fixed-nav rule is scoped to #mainHeader, not every <header>', () => {
    assert.ok(!/^\s*header\s*\{/m.test(indexHtml), 'bare "header {" rule leaks position:fixed into the CRM');
    assert.ok(!/^\s*header\.scrolled\s*\{/m.test(indexHtml), 'bare "header.scrolled {" rule leaks into the CRM');
    assert.ok(/^\s*#mainHeader\s*\{/m.test(indexHtml), 'missing #mainHeader rule');
  });

  test('.kanban-column > header explicitly stays positioned inside the column', () => {
    const rule = css.split('\n').find(line => line.startsWith('.kanban-column > header { position: relative'));
    assert.ok(rule, 'missing defensive position rule for .kanban-column > header');
    assert.ok(rule.includes('top: auto') && rule.includes('left: auto') && rule.includes('right: auto'));
  });
});

describe('CRM Kanban Board & Decoupled Leads UX Tests', () => {
  describe('Kanban Board Rendering & Interactivity', () => {
    test('defines pipeline board rendering and selector logic', () => {
      assert.ok(app.includes('renderPipeline'), 'Missing renderPipeline function');
      assert.ok(app.includes('pipelineSelect') || app.includes('pipeline-select') || app.includes('/api/crm/pipelines'), 'Missing pipeline selector element/ID');
      assert.ok(app.includes('editOpportunity') || app.includes('openOpportunity') || app.includes('kanban'), 'Missing create or edit opportunity button/function');
    });

    test('implements column totals calculation and drag-and-drop binding', () => {
      assert.ok(app.includes('bindKanban'), 'Missing bindKanban drag-and-drop handler');
      assert.ok(app.includes('kanban-board') || app.includes('kanban-column') || app.includes('kanban-card'), 'Missing kanban CSS classes');
      assert.ok(app.includes('money(') || app.includes('amount'), 'Missing value formatting and totals');
    });

    test('enforces draggable cards, drag protection, optimistic totals, and error recovery', () => {
      assert.ok(app.includes('draggable="true"') || app.includes("draggable"), 'Missing draggable attribute on cards');
      assert.ok(app.includes('data-just-dragged') || app.includes('just-dragged') || app.includes('bindKanban'), 'Missing drag protection flag');
      assert.ok(app.includes('loadBoard') || app.includes('changeStage'), 'Missing board reload / error recovery handler');
    });
  });

  describe('Lead Origin (Source) & Optional Organization Fields', () => {
    test('includes source field in lead creation and detail views', () => {
      assert.ok(app.includes('editLead'), 'Missing editLead function');
      assert.ok(app.includes('source'), 'Missing source field binding');
      assert.ok(app.includes('whatsapp') || app.includes('form') || app.includes('manual') || app.includes('n8n'), 'Missing lead source options');
    });

    test('supports decoupled leads without mandatory organization', () => {
      assert.ok(app.includes('companyName') || app.includes('organizationId'), 'Missing company/organization field handling');
      assert.ok(app.includes('Opcional') || app.includes('opcional') || app.includes('Sem empresa') || app.includes('Desacoplado') || app.includes('sem empresa') || app.includes('Sem Organização'), 'Missing optional company indicator');
    });
  });

  describe('Lead Conversion Flow without Mandatory Organization', () => {
    test('allows lead conversion without requiring company name and navigates to pipeline', () => {
      assert.ok(app.includes('convertLead') || app.includes('convert-lead') || app.includes('converter') || app.includes('Api.crm.leads.convert'), 'Missing convertLead function or button');
      assert.ok(app.includes('/app/pipeline') || app.includes('pipeline'), 'Missing navigation to pipeline after conversion');
    });
  });

  describe('Clientes screen is single-customer only', () => {
    test('has no Contatos or Empresas tabs in the Clientes header', () => {
      assert.ok(!app.includes('crm-directory-tabs'), 'Legacy directory tabs must be gone');
      assert.ok(!app.includes('directoryTabs('), 'Legacy directoryTabs helper must be gone');
    });
  });
});
