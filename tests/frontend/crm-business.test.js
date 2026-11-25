const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Business Resources UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-business.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const appCssFile = path.resolve(__dirname, '../../wwwroot/app.css');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockBusinessService with products, pricing, and document vault', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-business.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockBusinessService/, 'MockBusinessService should be defined');
    assert.match(mockContent, /getProducts/, 'supports getProducts');
    assert.match(mockContent, /getFiles/, 'supports getFiles');
    assert.match(mockContent, /window\.M2K_Mocks\.business/, 'registers on window.M2K_Mocks.business');
  });

  await t.test('implements catalog table and document vault cards in app.js', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderProducts\(container\)/, 'renderProducts must be defined in app.js');
    assert.match(appContent, /renderFiles\(container\)/, 'renderFiles must be defined in app.js');
    assert.match(appContent, /productSearchInput/, 'product search input present');
    assert.match(appContent, /files-grid/, 'files grid present');
  });

  await t.test('includes files vault styles and registers script in index.html', () => {
    const cssContent = fs.readFileSync(appCssFile, 'utf-8');
    assert.match(cssContent, /\.files-grid/, 'defines .files-grid in app.css');
    assert.match(cssContent, /\.file-card/, 'defines .file-card in app.css');

    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-business\.js"/, 'mock-business.js included in index.html');
  });
});
