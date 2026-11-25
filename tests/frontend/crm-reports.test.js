const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Reports & Analytics UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-reports.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockReportsService with conversion funnel and source ROI', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-reports.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockReportsService/, 'MockReportsService should be defined');
    assert.match(mockContent, /sourcesRoi/, 'includes sourcesRoi data');
    assert.match(mockContent, /funnelStages/, 'includes funnelStages data');
    assert.match(mockContent, /lossReasons/, 'includes lossReasons data');
    assert.match(mockContent, /window\.M2K_Mocks\.reports/, 'registers on window.M2K_Mocks.reports');
  });

  await t.test('implements funnel drop-off, loss reasons, and period filter in app.js', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderReports\(container\)/, 'renderReports must be defined in app.js');
    assert.match(appContent, /reportPeriodSelect/, 'period selector present');
    assert.match(appContent, /reportFunnelContainer/, 'funnel container present');
    assert.match(appContent, /reportSourcesTableBody/, 'sources table present');
  });

  await t.test('registers mock-reports script in index.html', () => {
    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-reports\.js"/, 'mock-reports.js included in index.html');
  });
});
