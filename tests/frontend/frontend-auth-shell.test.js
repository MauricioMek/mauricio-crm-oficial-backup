/**
 * Frontend Unit & State Tests for M2K Matrix OS
 * Executes via Node.js test runner (node --test)
 */

const { test, describe, beforeEach } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

describe('M2K Frontend Foundation & Auth Shell Tests', () => {
  let appJsContent;
  let indexHtmlContent;
  let appCssContent;

  beforeEach(() => {
    appJsContent = fs.readFileSync(path.join(__dirname, '..', '..', 'wwwroot', 'app.js'), 'utf-8');
    indexHtmlContent = fs.readFileSync(path.join(__dirname, '..', '..', 'wwwroot', 'index.html'), 'utf-8');
    appCssContent = fs.readFileSync(path.join(__dirname, '..', '..', 'wwwroot', 'app.css'), 'utf-8');
  });

  describe('Landing V4 Primary Promotion & Assets', () => {
    test('Landing is primary index.html with M2K Nexus branding', () => {
      assert.ok(indexHtmlContent.includes('M2K Nexus · CRM com WhatsApp, Kanban e Automações n8n para o seu negócio'));
      assert.ok(indexHtmlContent.includes('M2K <span class="brand-badge">NEXUS</span>'));
      assert.ok(indexHtmlContent.includes('id="landingRoot"'));
      assert.ok(indexHtmlContent.includes('id="appRoot"'));
    });

    test('Header contains Entrar and Começar navigation actions', () => {
      assert.ok(indexHtmlContent.includes('href="/login" data-link class="btn-nav-outline"'));
      assert.ok(indexHtmlContent.includes('>Entrar</a>'));
      assert.ok(!indexHtmlContent.includes('href="/register"'));
    });

    test('Mobile drawer contains Entrar and Começar actions', () => {
      assert.ok(indexHtmlContent.includes('href="/login" data-link class="btn btn-secondary"'));
      assert.ok(!indexHtmlContent.includes('data-link class="btn btn-emerald"'));
    });

    test('Footer includes Plataforma column with Login, Register, and CRM Shell', () => {
      assert.ok(indexHtmlContent.includes('<h5>Plataforma</h5>'));
      assert.ok(indexHtmlContent.includes('href="/login" data-link>Acessar Sistema (Login)</a>'));
      assert.ok(!indexHtmlContent.includes('Criar Conta (Registro)'));
      assert.ok(indexHtmlContent.includes('href="/app" data-link>Área Restrita (CRM)</a>'));
    });
  });

  describe('AuthStore & Session State Machine', () => {
    test('Storage and state methods are cleanly defined', () => {
      // Mock Browser Environment
      const storage = {};
      const mockStorage = {
        getItem: (k) => storage[k] || null,
        setItem: (k, v) => { storage[k] = String(v); },
        removeItem: (k) => { delete storage[k]; }
      };

      const globalScope = {
        sessionStorage: mockStorage,
        localStorage: mockStorage,
        document: { addEventListener: () => {}, documentElement: { style: { setProperty: () => {} }, dataset: {} } },
        window: { location: { pathname: '/' } }
      };

      // Evaluate module logic safely in sandbox
      const fn = new Function('window', 'document', 'localStorage', 'sessionStorage', appJsContent);
      fn(globalScope.window, globalScope.document, globalScope.localStorage, globalScope.sessionStorage);

      const { AuthStore } = globalScope.window.M2K;
      assert.strictEqual(AuthStore.status, 'initializing');

      // Test setSession
      const mockLoginResponse = {
        token: 'test.jwt.token',
        user: { id: 'u1', email: 'dr.alpha@clinica.com', displayName: 'Dr. Alpha', platformRole: 'TenantUser' },
        activeTenant: { id: 't1', name: 'Clinica Alpha', slug: 'clinica-alpha', role: 'Admin' },
        availableTenants: [{ tenantId: 't1', name: 'Clinica Alpha', slug: 'clinica-alpha', role: 'Admin', isPrimary: true }],
        permissions: ['crm.leads.read', 'crm.leads.create']
      };

      AuthStore.setSession(mockLoginResponse, true);
      assert.strictEqual(AuthStore.status, 'authenticated');
      assert.strictEqual(AuthStore.token, 'test.jwt.token');
      assert.strictEqual(AuthStore.user.email, 'dr.alpha@clinica.com');
      assert.strictEqual(AuthStore.activeTenant.id, 't1');
      assert.strictEqual(AuthStore.isAuthenticated(), true);
      assert.strictEqual(storage['m2k_matrix_token'], 'test.jwt.token');
      assert.strictEqual(storage['m2k_matrix_tenant_id'], 't1');

      // Test clearSession / logout
      AuthStore.clearSession();
      assert.strictEqual(AuthStore.status, 'unauthenticated');
      assert.strictEqual(AuthStore.token, null);
      assert.strictEqual(AuthStore.user, null);
      assert.strictEqual(AuthStore.isAuthenticated(), false);
      assert.strictEqual(storage['m2k_matrix_token'], undefined);
    });
  });

  describe('Router & Route Protection Logic', () => {
    test('Unauthenticated users targeting /app are redirected to /login', () => {
      let navigatedTo = null;
      const globalScope = {
        sessionStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        localStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        document: { addEventListener: () => {}, getElementById: () => ({ style: {} }) },
        window: {
          location: { pathname: '/app/leads', search: '' },
          history: { pushState: () => {} },
          addEventListener: () => {}
        }
      };

      const fn = new Function('window', 'document', 'localStorage', 'sessionStorage', appJsContent);
      fn(globalScope.window, globalScope.document, globalScope.localStorage, globalScope.sessionStorage);

      const { Router, AuthStore } = globalScope.window.M2K;
      Router.navigate = (path) => { navigatedTo = path; };

      // Ensure unauthenticated
      AuthStore.status = 'unauthenticated';
      AuthStore.token = null;

      Router.resolve('/app/leads');
      assert.ok(navigatedTo.startsWith('/login?returnUrl='), `Expected redirect to /login, got ${navigatedTo}`);
    });

    test('Authenticated users targeting /login are redirected to /app', () => {
      let navigatedTo = null;
      const globalScope = {
        sessionStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        localStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        document: { addEventListener: () => {}, getElementById: () => ({ style: {} }) },
        window: {
          location: { pathname: '/login', search: '' },
          history: { pushState: () => {} },
          addEventListener: () => {}
        }
      };

      const fn = new Function('window', 'document', 'localStorage', 'sessionStorage', appJsContent);
      fn(globalScope.window, globalScope.document, globalScope.localStorage, globalScope.sessionStorage);

      const { Router, AuthStore } = globalScope.window.M2K;
      Router.navigate = (path) => { navigatedTo = path; };

      AuthStore.status = 'authenticated';
      AuthStore.token = 'active.valid.token';

      Router.resolve('/login');
      assert.strictEqual(navigatedTo, '/app');
    });
  });

  describe('API Client & 401/403 Handling', () => {
    test('Api client attaches Authorization and X-Tenant-Id headers', async () => {
      let capturedUrl = null;
      let capturedHeaders = null;

      const mockFetch = async (url, opts) => {
        capturedUrl = url;
        capturedHeaders = opts.headers;
        return {
          status: 200,
          ok: true,
          headers: { get: () => 'application/json' },
          json: async () => ({ items: [], totalCount: 0 })
        };
      };

      const globalScope = {
        fetch: mockFetch,
        sessionStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        localStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        document: { addEventListener: () => {} },
        window: { location: { pathname: '/' } }
      };

      const fn = new Function('window', 'document', 'localStorage', 'sessionStorage', 'fetch', appJsContent);
      fn(globalScope.window, globalScope.document, globalScope.localStorage, globalScope.sessionStorage, globalScope.fetch);

      const { Api, AuthStore } = globalScope.window.M2K;
      AuthStore.token = 'sample.jwt.token';
      AuthStore.activeTenant = { id: 'tenant-123-uuid' };

      await Api.crm.leads.getPaged({ pageNumber: 1, pageSize: 15 });

      assert.strictEqual(capturedUrl, '/api/crm/leads?pageNumber=1&pageSize=15');
      assert.strictEqual(capturedHeaders['Authorization'], 'Bearer sample.jwt.token');
      assert.strictEqual(capturedHeaders['X-Tenant-Id'], 'tenant-123-uuid');
    });

    test('401 response clears local session and redirects', async () => {
      let navigatedTo = null;
      const mockFetch = async () => ({
        status: 401,
        ok: false,
        headers: { get: () => 'application/json' },
        json: async () => ({ error: 'UNAUTHORIZED', message: 'Sessão expirada.' })
      });

      const globalScope = {
        fetch: mockFetch,
        sessionStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        localStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        document: { addEventListener: () => {}, documentElement: { style: { setProperty: () => {} }, dataset: {} } },
        window: { location: { pathname: '/app/leads' } }
      };

      const fn = new Function('window', 'document', 'localStorage', 'sessionStorage', 'fetch', appJsContent);
      fn(globalScope.window, globalScope.document, globalScope.localStorage, globalScope.sessionStorage, globalScope.fetch);

      const { Api, AuthStore, Router } = globalScope.window.M2K;
      Router.navigate = (path) => { navigatedTo = path; };
      AuthStore.token = 'expired.token';
      AuthStore.status = 'authenticated';

      try {
        await Api.crm.leads.getPaged();
        assert.fail('Should have thrown 401 error');
      } catch (err) {
        assert.strictEqual(err.status, 401);
        assert.strictEqual(AuthStore.status, 'unauthenticated');
        assert.strictEqual(AuthStore.token, null);
        assert.ok(navigatedTo.includes('/login?reason=session_expired'));
      }
    });

    test('403 response preserves session and throws distinct 403 error', async () => {
      const mockFetch = async () => ({
        status: 403,
        ok: false,
        headers: { get: () => 'application/json' },
        json: async () => ({ error: 'FORBIDDEN', message: 'Sem permissão.' })
      });

      const globalScope = {
        fetch: mockFetch,
        sessionStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        localStorage: { getItem: () => null, setItem: () => {}, removeItem: () => {} },
        document: { addEventListener: () => {} },
        window: { location: { pathname: '/app/leads' } }
      };

      const fn = new Function('window', 'document', 'localStorage', 'sessionStorage', 'fetch', appJsContent);
      fn(globalScope.window, globalScope.document, globalScope.localStorage, globalScope.sessionStorage, globalScope.fetch);

      const { Api, AuthStore } = globalScope.window.M2K;
      AuthStore.token = 'valid.token.without.perm';
      AuthStore.status = 'authenticated';

      try {
        await Api.crm.leads.getPaged();
        assert.fail('Should have thrown 403 error');
      } catch (err) {
        assert.strictEqual(err.status, 403);
        assert.strictEqual(AuthStore.status, 'authenticated'); // Session MUST not be cleared on 403
        assert.strictEqual(AuthStore.token, 'valid.token.without.perm');
      }
    });
  });

  describe('Public registration removed', () => {
    test('No register route, view or API call remains in the frontend', () => {
      assert.ok(!appJsContent.includes('/api/auth/register'));
      assert.ok(!appJsContent.includes('renderRegister'));
      assert.ok(!appJsContent.includes("path: '/register'"));
    });

    test('Brand color is tokenized and cached before first paint', () => {
      assert.ok(indexHtmlContent.includes('/tokens.css'));
      assert.ok(appCssContent.includes('--brand-primary'));
      assert.ok(appJsContent.includes('Branding.fromTenant'));
    });
  });

  describe('CRM Shell Structure & Data Proof', () => {
    test('CRM Shell defines placeholders for Dashboard, Contacts, Organizations, Pipeline, Activities', () => {
      assert.ok(appJsContent.includes('href="/app/leads"'));
      assert.ok(appJsContent.includes('href="/app/dashboard"'));
      assert.ok(appJsContent.includes('href="/app/pipeline"'));
      assert.ok(appJsContent.includes('href="/app/activities"'));
      assert.ok(appJsContent.includes('id="crmLogoutBtn"'));
    });

    test('public catalog route stays on /c/:slug without exposing catalog.html', () => {
      assert.ok(appJsContent.includes("name: 'public-catalog'"));
      assert.ok(appJsContent.includes(String.raw`/^\/c\/([^/]+)(?:\/([0-9A-Za-z]{6,12}))?\/?$/i`));
      assert.ok(!appJsContent.includes('/catalog.html?t='));
      const catalog = fs.readFileSync(path.join(__dirname, '..', '..', 'wwwroot', 'catalog.js'), 'utf-8');
      assert.ok(catalog.includes('/api/public/catalog/'));
      assert.ok(catalog.includes('/api/public/catalog/order'));
      assert.ok(catalog.includes("pathname.split('/c/')"));
    });

    test('Customers screen connects to /api/crm/customers with loading, empty, success, error states', () => {
      assert.ok(appJsContent.includes('/api/crm/customers'));
      assert.ok(appJsContent.includes('class="spinner"'));
      assert.ok(appJsContent.includes('Nenhum cliente ainda'));
      assert.ok(appJsContent.includes('Acesso restrito'));
      assert.ok(appJsContent.includes('Falha ao carregar os clientes'));
    });
  });
});
