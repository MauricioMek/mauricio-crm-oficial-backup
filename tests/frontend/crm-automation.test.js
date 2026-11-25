const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Automation & n8n Bridge UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-automation.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const appCssFile = path.resolve(__dirname, '../../wwwroot/app.css');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockAutomationService with rules, executions, and n8n webhook targets', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-automation.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockAutomationService/, 'MockAutomationService should be defined');
    assert.match(mockContent, /webhook_n8n/, 'supports n8n webhook action type');
    assert.match(mockContent, /getExecutions/, 'provides execution audit logs');
    assert.match(mockContent, /window\.M2K_Mocks\.automation/, 'registers on window.M2K_Mocks.automation');
  });

  await t.test('implements workflow visualization (Trigger -> Condition -> Action) and audit tabs', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderAutomation\(container\)/, 'renderAutomation must be defined in app.js');
    assert.match(appContent, /wf-flow-step trigger/, 'renders trigger flow step');
    assert.match(appContent, /wf-flow-step condition/, 'renders condition flow step');
    assert.match(appContent, /wf-flow-step action/, 'renders action flow step');
    assert.match(appContent, /wfTabExec/, 'renders audit executions tab');
  });

  await t.test('includes automation styles and registers script in index.html', () => {
    const cssContent = fs.readFileSync(appCssFile, 'utf-8');
    assert.match(cssContent, /\.workflow-card/, 'defines .workflow-card in app.css');
    assert.match(cssContent, /\.wf-flow-visual/, 'defines .wf-flow-visual in app.css');

    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-automation\.js"/, 'mock-automation.js included in index.html');
  });
});
