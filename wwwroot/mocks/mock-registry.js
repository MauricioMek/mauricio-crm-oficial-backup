/**
 * M2K Matrix CRM - Mock Services Registry
 * Clean architecture boundary: All prototype/mock modules (3 to 14) are strictly isolated here.
 * Modules 1 & 2 (Leads, Contacts, Organizations, Pipelines, Opportunities, Activities)
 * are NEVER mocked and communicate directly with real backend APIs.
 */

(function () {
  'use strict';

  // In-memory mock databases per module domain
  const MockRegistry = {
    isMockModule(section) {
      const mockModules = [
        'calendar', 'tasks',
        'inbox', 'whatsapp', 'email', 'templates',
        'forms', 'lead-sources',
        'automation', 'executions',
        'ai', 'ai-reports',
        'products', 'files',
        'reports',
        'custom-fields', 'tags',
        'team', 'roles',
        'integrations',
        'workspace', 'security', 'audit'
      ];
      return mockModules.includes(section);
    }
  };

  window.M2K_Mocks = MockRegistry;
})();
