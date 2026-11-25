const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Customization UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-customization.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockCustomizationService with fields, tags, and stages', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-customization.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockCustomizationService/, 'MockCustomizationService should be defined');
    assert.match(mockContent, /getCustomFields/, 'supports getCustomFields');
    assert.match(mockContent, /getTags/, 'supports getTags');
    assert.match(mockContent, /getPipelineStages/, 'supports getPipelineStages');
    assert.match(mockContent, /window\.M2K_Mocks\.customization/, 'registers on window.M2K_Mocks.customization');
  });

  await t.test('implements tabs for fields, tags cloud, and stage configuration in app.js', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderCustomFields\(container\)/, 'renderCustomFields must be defined in app.js');
    assert.match(appContent, /cfgTabFields/, 'tab fields button present');
    assert.match(appContent, /cfgTabTags/, 'tab tags button present');
    assert.match(appContent, /cfgTabStages/, 'tab stages button present');
    assert.match(appContent, /customFieldsTableBody/, 'custom fields table present');
  });

  await t.test('registers mock-customization script in index.html', () => {
    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-customization\.js"/, 'mock-customization.js included in index.html');
  });
});
