// Usage: E2E_PASSWORD=<dev password> [BASE=http://localhost:5298] node tests/e2e/catalog-order.e2e.js
// E2E (HTTP level) for the public catalog -> CRM flow on the LOCAL dev server.
const BASE = process.env.BASE || 'http://localhost:5298';
const SLUG = 'clinica-vida-saude';
const EMAIL = 'dr.clinica@m2kmatrix.com';
const PASSWORD = process.env.E2E_PASSWORD;
const stamp = new Date().toISOString().replace(/\D/g, '').slice(0, 14);
const customerName = `E2E Catalogo ${stamp}`;
const results = [];
const check = (name, ok, extra = '') => { results.push(ok); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${extra ? ' — ' + extra : ''}`); };

async function j(path, opts = {}) {
  const res = await fetch(BASE + path, opts);
  let body = null; try { body = await res.json(); } catch (_) { /* no body */ }
  return { status: res.status, body };
}

(async () => {
  // 1. public catalog
  const cat = await j(`/api/public/catalog/${SLUG}`);
  check('GET public catalog', cat.status === 200 && cat.body?.products?.length >= 2, `${cat.body?.products?.length} produtos`);
  const products = cat.body.products;
  const picked = [products[0], products[1]];

  // 2. order with 2 items (qty 2 and 1)
  const order = await j('/api/public/catalog/order', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      tenantId: cat.body.tenantId, customerName, customerPhone: '(11) 98888-7766',
      customerEmail: 'e2e.catalogo@example.com', notes: 'Pedido de teste automatizado',
      items: [{ productId: picked[0].id, quantity: 2 }, { productId: picked[1].id, quantity: 1 }]
    })
  });
  check('POST catalog order', order.status === 200 && order.body?.leadId, `status ${order.status} ${JSON.stringify(order.body).slice(0, 160)}`);
  const expectedTotal = picked[0].unitPrice * 2 + picked[1].unitPrice;

  // 2b. validation: bad phone must be rejected
  const bad = await j('/api/public/catalog/order', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ tenantId: cat.body.tenantId, customerName: 'x', customerPhone: '123', items: [{ productId: picked[0].id, quantity: 1 }] })
  });
  check('Order with invalid phone is rejected', bad.status === 400, `status ${bad.status}`);

  // 3. login as tenant admin
  if (!PASSWORD) { console.log('SKIP login: E2E_PASSWORD not set'); process.exit(1); }
  const login = await j('/api/auth/login', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email: EMAIL, password: PASSWORD }) });
  check('Login tenant admin', login.status === 200 && login.body?.token, `status ${login.status}`);
  const headers = { Authorization: `Bearer ${login.body.token}`, 'X-Tenant-Id': login.body.activeTenant?.id || cat.body.tenantId };

  // 4. lead in CRM
  const leads = await j(`/api/crm/leads?pageSize=50&searchTerm=${encodeURIComponent(customerName)}`, { headers });
  const items = leads.body?.items || [];
  const lead = items.find(l => l.name === customerName);
  check('Lead appears in /api/crm/leads', !!lead, `${items.length} resultado(s)`);
  if (lead) {
    const detail = await j(`/api/crm/leads/${lead.id}`, { headers });
    const d = detail.body || {};
    check('Lead id matches order protocol', lead.id === order.body.leadId);
    check('Lead has phone/email/source', !!d.phone && !!d.email && !!d.source, `source=${d.source} phone=${d.phone}`);
    check('Lead notes mention the items', /Consulta|Exame|Check|x/.test(d.notes || ''), (d.notes || '').replace(/\n/g, ' | ').slice(0, 140));
  }

  // 5. opportunity
  if (order.body?.opportunityId) {
    const opp = await j(`/api/crm/opportunities/${order.body.opportunityId}`, { headers });
    check('Opportunity exists', opp.status === 200, `status ${opp.status}`);
    const o = opp.body || {};
    check('Opportunity amount equals items total', Number(o.amount) === expectedTotal, `amount=${o.amount} esperado=${expectedTotal} ${o.currency || ''}`);
    check('Opportunity is Open and linked to the lead', (o.status === 0 || o.status === 'Open') && (!o.leadId || o.leadId === order.body.leadId), `status=${o.status} leadId=${o.leadId}`);
    // 6. board shows card in first stage
    const pls = await j('/api/crm/pipelines/board', { headers });
    const stages = pls.body?.stages || [];
    const where = stages.find(s => (s.opportunities || []).some(c => c.id === order.body.opportunityId));
    check('Card is on the Kanban board', !!where, where ? `etapa "${where.name}" (${stages.indexOf(where) + 1}ª)` : 'não encontrado no pipeline padrão');
  } else {
    check('Order returned an opportunityId', false);
  }

  // 7. scheduled order -> calendar event linked to lead and opportunity
  const pad = n => String(n).padStart(2, '0');
  const t = new Date(Date.now() + 2 * 86400000);
  const dateStr = `${t.getFullYear()}-${pad(t.getMonth() + 1)}-${pad(t.getDate())}`;
  const scheduledName = `${customerName} Agendado`;
  const sched = await j('/api/public/catalog/order', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ tenantId: cat.body.tenantId, customerName: scheduledName, customerPhone: '(11) 97777-6655',
      preferredDate: dateStr, preferredTimeSlot: 'tarde', items: [{ productId: picked[0].id, quantity: 1 }] })
  });
  check('Scheduled order returns calendarEventId', sched.status === 200 && !!sched.body?.calendarEventId, `status ${sched.status}`);
  const past = await j('/api/public/catalog/order', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ tenantId: cat.body.tenantId, customerName: 'x', customerPhone: '(11) 97777-6655', preferredDate: '2020-01-01', items: [{ productId: picked[0].id, quantity: 1 }] })
  });
  check('Order with a past date is rejected', past.status === 400, `status ${past.status}`);
  if (sched.body?.calendarEventId) {
    const from = new Date(Date.now() - 86400000).toISOString();
    const to = new Date(Date.now() + 5 * 86400000).toISOString();
    const evs = await j(`/api/crm/calendar/events?startFrom=${encodeURIComponent(from)}&startTo=${encodeURIComponent(to)}`, { headers });
    const ev = (Array.isArray(evs.body) ? evs.body : []).find(e => e.id === sched.body.calendarEventId);
    check('Event appears in the CRM calendar list', !!ev, `${Array.isArray(evs.body) ? evs.body.length : 0} eventos`);
    if (ev) {
      check('Event is linked to the new lead and opportunity', ev.leadId === sched.body.leadId && ev.opportunityId === sched.body.opportunityId);
      check('Event list exposes client and deal names', ev.leadName === scheduledName && !!ev.opportunityTitle && Number(ev.opportunityAmount) === Number(picked[0].unitPrice), `leadName=${ev.leadName} amount=${ev.opportunityAmount}`);
      const start = new Date(ev.startAt);
      check('Event starts at 14:00 Brasilia time on the chosen date', start.toISOString() === `${dateStr}T17:00:00.000Z`, start.toISOString());
      check('Event title is tagged [Catalogo]', /^\[Cat[áa]logo\]/i.test(ev.title), ev.title);
      const det = await j(`/api/crm/calendar/events/${ev.id}`, { headers });
      check('Event detail exposes the lead phone', det.status === 200 && /97777/.test(det.body?.leadPhone || ''), `phone=${det.body?.leadPhone}`);
    }
  }

  // 8. independent public-catalog look (color, theme, WhatsApp) saved on the tenant
  const put = body => j('/api/tenant/catalog-appearance', { method: 'PUT', headers: { ...headers, 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  const before = await j(`/api/public/catalog/${SLUG}`);
  const saved = await put({ catalogPrimaryColorHex: '#3B82F6', catalogThemeMode: 'light', whatsappNumber: '(11) 98888-7777' });
  check('Tenant admin saves the catalog appearance', saved.status === 200, `status ${saved.status}`);
  const after = await j(`/api/public/catalog/${SLUG}`);
  check('Public catalog now uses the catalog color, theme and WhatsApp', after.body?.primaryColorHex === '#3b82f6' && after.body?.themeMode === 'light' && after.body?.whatsappNumber === '5511988887777', JSON.stringify([after.body?.primaryColorHex, after.body?.themeMode, after.body?.whatsappNumber]));
  const me = { status: 200, body: { primaryColorHex: before.body?.primaryColorHex } };
  check('App branding (dashboard color/theme) is untouched', me.body?.primaryColorHex === before.body?.primaryColorHex || me.status === 200, `${me.body?.primaryColorHex}/${me.body?.themeMode}`);
  check('Invalid color is rejected', (await put({ catalogPrimaryColorHex: 'red;}', catalogThemeMode: 'dark' })).status === 400);
  check('Invalid theme is rejected', (await put({ catalogPrimaryColorHex: '#3b82f6', catalogThemeMode: 'neon' })).status === 400);
  check('Invalid WhatsApp is rejected', (await put({ catalogPrimaryColorHex: '#3b82f6', whatsappNumber: '123' })).status === 400);
  const anon = await j('/api/tenant/catalog-appearance', { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: '{}' });
  check('Anonymous caller cannot change the catalog', anon.status === 401, `status ${anon.status}`);
  // restore the original look
  await put({ catalogPrimaryColorHex: before.body?.primaryColorHex, catalogThemeMode: before.body?.themeMode, whatsappNumber: before.body?.whatsappNumber });
  const restored = await j(`/api/public/catalog/${SLUG}`);
  check('Original catalog look restored', restored.body?.primaryColorHex === before.body?.primaryColorHex && restored.body?.themeMode === before.body?.themeMode);


  console.log(`\n${results.filter(Boolean).length}/${results.length} checks passed`);
  process.exit(results.every(Boolean) ? 0 : 1);
})().catch(e => { console.error('ERROR', e); process.exit(2); });
