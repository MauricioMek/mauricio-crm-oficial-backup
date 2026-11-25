const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');
const mockDashboard = fs.readFileSync(path.join(root, 'wwwroot', 'mocks', 'mock-dashboard.js'), 'utf8');

describe('CRM Dashboard UX & Isolated Mock Service (CP6-F)', () => {
  test('defines isolated MockDashboardService with operational CRM KPIs', () => {
    assert.ok(mockDashboard.includes('MockDashboardService'));
    assert.ok(mockDashboard.includes('Leads Ativos'));
    assert.ok(mockDashboard.includes('Valor em Pipeline'));
    assert.ok(mockDashboard.includes('Deals Ganhos'));
    assert.ok(mockDashboard.includes('Taxa de Conversão'));
  });

  test('implements sales funnel, tasks and activity feed blocks', () => {
    assert.ok(mockDashboard.includes('funnel'));
    assert.ok(mockDashboard.includes('leadSources'));
    assert.ok(mockDashboard.includes('recentEvents'));
    assert.ok(mockDashboard.includes('upcomingTasks'));
    assert.ok(app.includes('renderDashboard'));
    assert.ok(app.includes('dashboardFunnelContainer'));
    assert.ok(app.includes('dashboardTasksContainer'));
    assert.ok(app.includes('dashboardEventsContainer'));
  });

  test('defines visual metrics layout classes in CSS', () => {
    assert.ok(css.includes('.dash-kpis'));
    assert.ok(css.includes('.dash-kpi'));
    assert.ok(css.includes('.dash-stages'));
    assert.ok(css.includes('.dash-bar'));
    assert.ok(css.includes('.dash-feed'));
  });

  test('keeps the dashboard free of the public link card, partial notices and invented data', () => {
    const dashboard = app.slice(app.indexOf('async renderDashboard(container)'), app.indexOf('// CRM CALENDAR VIEW'));
    assert.ok(!dashboard.includes('catalog-link-banner'));
    assert.ok(!dashboard.includes('copyCatalogUrlBtn'));
    assert.ok(!dashboard.includes('Dashboard parcial'));
    assert.ok(!dashboard.includes('capability-overview'));
    assert.ok(!dashboard.includes('dashboardSourcesContainer'));
    assert.ok(!dashboard.includes('m.change'));
    assert.ok(!dashboard.includes('t.assignee'));
    assert.ok(app.includes("name: 'public-catalog'"));
  });

  test('the top bar no longer shows the module status badge', () => {
    assert.ok(!app.includes('API CONECTADA'));
    assert.ok(!app.includes('PROTÓTIPO V1'));
  });
});
