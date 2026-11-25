const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..');
const app = fs.readFileSync(path.join(root, 'wwwroot', 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'wwwroot', 'app.css'), 'utf8');
const mockCalendarTasks = fs.readFileSync(path.join(root, 'wwwroot', 'mocks', 'mock-calendar-tasks.js'), 'utf8');

describe('CRM Calendar real API and Tasks prototype', () => {
  test('defines isolated MockCalendarTasksService with events and operational tasks', () => {
    assert.ok(mockCalendarTasks.includes('MockCalendarTasksService'));
    assert.ok(mockCalendarTasks.includes('getEvents'));
    assert.ok(mockCalendarTasks.includes('createEvent'));
    assert.ok(mockCalendarTasks.includes('getTasks'));
    assert.ok(mockCalendarTasks.includes('createTask'));
    assert.ok(mockCalendarTasks.includes('toggleTask'));
  });

  test('connects calendar views and lifecycle to the existing API', () => {
    assert.ok(app.includes('renderCalendar'));
    assert.ok(app.includes('calendarGridContainer'));
    assert.ok(app.includes('newCalendarEventBtn'));
    assert.ok(app.includes("list: params => Api.request(withQuery('/api/crm/calendar/events'"));
    assert.ok(app.includes('await Api.crm.calendar.list('));
    assert.ok(app.includes('await Api.crm.calendar.create(payload)'));
    assert.ok(app.includes('await Api.crm.calendar.update(ev.id, payload)'));
    assert.ok(app.includes('Api.crm.calendar.cancel(id)'));
    assert.ok(!app.slice(app.indexOf('async renderCalendar(container)'), app.indexOf('async renderTasks(container)')).includes('M2K_Mocks'));
    assert.ok(css.includes('.calendar-grid'));
    assert.ok(css.includes('.calendar-cell.today'));
  });

  test('implements operational tasks filtering (all, my-tasks, today, overdue, completed)', () => {
    assert.ok(app.includes('renderTasks'));
    assert.ok(app.includes('tasks-tabs'));
    assert.ok(app.includes('my-tasks'));
    assert.ok(app.includes('overdue'));
    assert.ok(app.includes('completed'));
    assert.ok(app.includes('newTaskBtn'));
    assert.ok(css.includes('.task-row'));
    assert.ok(css.includes('.priority-tag.high'));
  });
});

describe('Calendar redesign: time grid, filters and catalog integration', () => {
  const calendar = app.slice(app.indexOf('async renderCalendar(container)'), app.indexOf('async renderTasks(container)'));

  test('week and day views use a real hourly grid from 07h to 20h with a current-time line', () => {
    assert.ok(calendar.includes('const HOUR_START = 7'));
    assert.ok(calendar.includes('const HOUR_END = 20'));
    assert.ok(calendar.includes('cal-tg-col'));
    assert.ok(calendar.includes('cal-now'));
    assert.ok(css.includes('.cal-tg-col'));
    assert.ok(css.includes('.cal-now'));
  });

  test('clicking an empty slot opens the form pre-filled with that day and hour', () => {
    assert.ok(calendar.includes('openForm(null, withMinutes('));
    assert.ok(calendar.includes('presetStart'));
  });

  test('filters, stats and catalog events are supported', () => {
    assert.ok(calendar.includes('data-filter="scope"'));
    assert.ok(calendar.includes("filter.scope === 'catalog'"));
    assert.ok(calendar.includes('Pedidos do catálogo'));
    assert.ok(calendar.includes('id="calStats"'));
    assert.ok(calendar.includes('kind-catalog'));
  });

  test('event details expose lead, opportunity, WhatsApp and pipeline shortcuts', () => {
    assert.ok(calendar.includes('ev.leadName'));
    assert.ok(calendar.includes('ev.opportunityTitle'));
    assert.ok(calendar.includes('https://wa.me/'));
    assert.ok(calendar.includes("Router.navigate('/app/pipeline')"));
  });

  test('user and catalog data are escaped before being injected as HTML', () => {
    assert.ok(calendar.includes('escapeHtml(clientOf(ev))'));
    assert.ok(!/>\$\{ev\.(title|leadName|opportunityTitle|description)\}/.test(calendar), 'raw event data inside HTML text');
    assert.ok(calendar.includes('encodeURIComponent(`Olá'), 'WhatsApp text must be URL-encoded');
  });
});
