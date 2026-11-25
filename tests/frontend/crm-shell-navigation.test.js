const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');
const mockRegistry = fs.readFileSync(path.join(root, 'wwwroot', 'mocks', 'mock-registry.js'), 'utf8');

describe('CRM Shell, Navigation & Shared UX (CP6-F)', () => {
  test('defines routes for all 14 generic CRM modules', () => {
    const expectedRoutes = [
      '/app/dashboard',
      '/app/leads',
      '/app/contacts',
      '/app/organizations',
      '/app/pipeline',
      '/app/opportunities',
      '/app/activities',
      '/app/calendar',
      '/app/tasks',
      '/app/inbox',
      '/app/templates',
      '/app/forms',
      '/app/automation',
      '/app/ai',
      '/app/reports',
      '/app/products',
      '/app/files',
      '/app/custom-fields',
      '/app/team',
      '/app/integrations',
      '/app/workspace'
    ];

    for (const route of expectedRoutes) {
      assert.ok(app.includes(`path: '${route}'`), `Missing route registration: ${route}`);
    }
  });

  test('structures navigation in 3 lean functional categories', () => {
    assert.ok(app.includes("title: '⚡ Operação ao Vivo'"));
    assert.ok(app.includes("title: '🛍️ Catálogo & Vendas'"));
    assert.ok(app.includes("title: '📊 Gestão & Inteligência'"));
    assert.ok(app.includes("id: 'operacao'"));
    assert.ok(app.includes("id: 'vendas'"));
    assert.ok(app.includes("id: 'gestao'"));
    assert.ok(app.includes('crm-nav-groups'));

    // Legacy items must be removed from the sidebar navigation
    const navSlice = app.slice(app.indexOf('const navGroups = ['), app.indexOf('let navOpen ='));
    assert.ok(!navSlice.includes("id: 'forms'"), 'forms removed from sidebar');
    assert.ok(!navSlice.includes("id: 'automation'"), 'automation removed from sidebar');
    assert.ok(!navSlice.includes("id: 'tasks'"), 'tasks removed from sidebar');
    assert.ok(!navSlice.includes("id: 'activities'"), 'activities removed from sidebar');
    assert.ok(!navSlice.includes("id: 'calendar'"), 'generic calendar removed from sidebar');
    assert.ok(!navSlice.includes("id: 'templates'"), 'loose templates removed from sidebar');
  });

  test('includes Global Search / Command Palette (Ctrl+K)', () => {
    assert.ok(app.includes('openCommandPalette'));
    assert.ok(app.includes('command-palette'));
    assert.ok(app.includes('quickSearchBtn'));
    assert.ok(css.includes('.command-palette-backdrop'));
    assert.ok(css.includes('.command-palette-input'));
  });

  test('distinguishes real APIs from prototype modules via badges and mock registry', () => {
    assert.ok(app.includes('/api/crm/'));
    assert.ok(mockRegistry.includes('isMockModule'));
    assert.ok(mockRegistry.includes('calendar'));
    assert.ok(mockRegistry.includes('automation'));
    assert.ok(!mockRegistry.includes('leads'));
    assert.ok(!mockRegistry.includes('opportunities'));
  });
});

describe('White-label sidebar, collapse and profile modal', () => {
  test('sidebar header is a clean platform brand lockup next to the collapse button', () => {
    assert.ok(app.includes('crm-brand-lockup'));
    assert.ok(app.includes('crm-brand-mark'));
    assert.ok(!app.includes('tenant-brand-wrapper'), 'tenant block must not crowd the header');
    assert.ok(css.includes('.crm-brand-mark'));
  });

  test('footer profile card supports a real photo, online dot and a compact collapsed state', () => {
    assert.ok(app.includes('user-profile-card'));
    assert.ok(app.includes('user-avatar-img'));
    assert.ok(app.includes('online-status-dot'));
    assert.ok(css.includes('.crm-sidebar.collapsed .logout-btn'));
    assert.ok(app.includes('profileLogoutBtn'), 'logout stays on the profile page when the sidebar is collapsed');
  });

  test('sidebar can collapse, persists the preference and keeps tooltips', () => {
    assert.ok(app.includes('id="sidebarCollapseBtn"'));
    assert.ok(app.includes("'crm-sidebar-collapsed'"));
    assert.ok(app.includes("classList.toggle('collapsed'"));
    assert.ok(css.includes('.crm-sidebar.collapsed'));
  });

  test('user profile trigger opens the profile page', () => {
    assert.ok(app.includes('id="crmProfileBtn"'));
    assert.ok(app.includes("Router.navigate('/app/profile')"));
    assert.ok(app.includes("{ path: '/app/profile', type: 'protected', name: 'crm-profile' }"));
    assert.ok(app.includes('renderProfile(container)'));
    assert.ok(!app.includes('openProfileModal'));
  });
});

describe('Nexus mark toggles the sidebar and the profile form saves', () => {
  test('the Nexus mark is the collapse button (no separate arrow button)', () => {
    assert.ok(app.includes('class="crm-brand-mark nexus-brand-btn" id="sidebarCollapseBtn"'));
    assert.ok(!app.includes('class="btn-icon sidebar-collapse-btn"'));
    assert.ok(css.includes('.crm-sidebar.collapsed .nexus-brand-btn'));
  });

  test('profile page is an editable form with photo preview, phone mask and local persistence', () => {
    assert.ok(app.includes('id="profileForm"'));
    assert.ok(app.includes('profileAvatarPreview'));
    assert.ok(app.includes('formatPhone'));
    assert.ok(app.includes('btn-danger'));
    assert.ok(app.includes('Atualizar Senha'));
    assert.ok(app.includes('Segurança da Conta'));
    assert.ok(app.includes("panel.hidden = panel.dataset.profilePanel !== tab.dataset.profileTab"));
    assert.ok(css.includes('.pf [hidden] { display: none !important; }'));
    assert.ok(css.includes('max-width: 1300px'));
    assert.ok(app.includes('Copiar Link'));
    assert.ok(app.includes('ProfilePrefs.save('));
    assert.ok(app.includes('Views.refreshShellProfile()'));
  });

  test('stored photo URL is restricted to http(s)', () => {
    assert.ok(app.includes("/^https?:\\/\\//i.test(prefs.avatarUrl || '')"));
  });
});

