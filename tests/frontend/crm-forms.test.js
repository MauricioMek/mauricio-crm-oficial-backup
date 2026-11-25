const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Forms & Capture UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-forms.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const appCssFile = path.resolve(__dirname, '../../wwwroot/app.css');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockFormsService with web forms & conversion metrics', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-forms.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockFormsService/, 'MockFormsService should be defined');
    assert.match(mockContent, /submissionsCount/, 'mock data includes submissionsCount');
    assert.match(mockContent, /conversionRate/, 'mock data includes conversionRate');
    assert.match(mockContent, /embedSnippet/, 'mock data includes embedSnippet');
    assert.match(mockContent, /window\.M2K_Mocks\.forms/, 'registers on window.M2K_Mocks.forms');
  });

  await t.test('implements forms cards, embed code modal, and field editing in app.js', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderForms\(container\)/, 'renderForms method must be implemented');
    assert.match(appContent, /preview-form-btn/, 'preview/embed button must be present');
    assert.match(appContent, /edit-fields-btn/, 'edit fields button must be present');
    assert.match(appContent, /form-card/, 'form card markup must be generated');
  });

  await t.test('includes forms styles and registers script in index.html', () => {
    const cssContent = fs.readFileSync(appCssFile, 'utf-8');
    assert.match(cssContent, /\.forms-grid/, 'defines .forms-grid in app.css');
    assert.match(cssContent, /\.form-card/, 'defines .form-card in app.css');

    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-forms\.js"/, 'mock-forms.js included in index.html');
  });
});
