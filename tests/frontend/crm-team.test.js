const test = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

test('CRM Team & Permissions UX Prototype (CP6-F)', async (t) => {
  const mockFile = path.resolve(__dirname, '../../wwwroot/mocks/mock-team.js');
  const appJsFile = path.resolve(__dirname, '../../wwwroot/app.js');
  const indexHtmlFile = path.resolve(__dirname, '../../wwwroot/index.html');

  await t.test('defines isolated MockTeamService with members, roles matrix, and invites', () => {
    assert.ok(fs.existsSync(mockFile), 'mock-team.js must exist');
    const mockContent = fs.readFileSync(mockFile, 'utf-8');
    assert.match(mockContent, /class MockTeamService/, 'MockTeamService should be defined');
    assert.match(mockContent, /getMembers/, 'supports getMembers');
    assert.match(mockContent, /getRoles/, 'supports getRoles');
    assert.match(mockContent, /getInvites/, 'supports getInvites');
    assert.match(mockContent, /window\.M2K_Mocks\.team/, 'registers on window.M2K_Mocks.team');
  });

  await t.test('implements team table, roles grid, and invitation modal in app.js', () => {
    const appContent = fs.readFileSync(appJsFile, 'utf-8');
    assert.match(appContent, /renderTeam\(container\)/, 'renderTeam must be defined in app.js');
    assert.match(appContent, /teamMembersTableBody/, 'members table present');
    assert.match(appContent, /teamRolesGrid/, 'roles grid present');
    assert.match(appContent, /inviteUserBtn/, 'invite user button present');
  });

  await t.test('registers mock-team script in index.html', () => {
    const htmlContent = fs.readFileSync(indexHtmlFile, 'utf-8');
    assert.match(htmlContent, /src="\/mocks\/mock-team\.js"/, 'mock-team.js included in index.html');
  });
});
