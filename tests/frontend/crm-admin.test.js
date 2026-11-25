const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Admin & Integrations UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-admin.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockAdminService with integrations catalog, audit logs, and sessions', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-admin.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockAdminService/, 'MockAdminService should be defined');
    assert.match(mockContent, /getIntegrations/, 'supports getIntegrations');
    assert.match(mockContent, /getAuditLogs/, 'supports getAuditLogs');
    assert.match(mockContent, /getSessions/, 'supports getSessions');
    assert.match(mockContent, /window\.M2K_Mocks\.admin/, 'registers on window.M2K_Mocks.admin');
  });

  await t.test('implements integrations connectors and audit log views in app.js', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderIntegrations\(container\)/, 'renderIntegrations must be defined in app.js');
    assert.match(appContent, /renderWorkspace\(container\)/, 'renderWorkspace must be defined in app.js');
    assert.match(appContent, /integrationsGrid/, 'integrations grid present');
    assert.match(appContent, /auditTableBody/, 'audit table present');
  });

  await t.test('registers mock-admin script in index.html', () => {
    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-admin\.js"/, 'mock-admin.js included in index.html');
  });
});
