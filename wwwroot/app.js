/**
 * M2K Matrix OS - Frontend Application Core
 * Single-entry architecture: API Client, Auth Store, Routing, Views
 */

(function () {
  'use strict';

  // =========================================================================
  // 0. WHITE-LABEL BRANDING (scoped to the authenticated tenant)
  // =========================================================================
  // CONTRAST-START (WCAG 2.1 relative luminance; the same block lives in catalog.js)
  const relativeLuminance = hex => {
    const m = /^#?([0-9a-f]{6})$/i.exec(String(hex || '').trim());
    if (!m) return 0;
    const [r, g, b] = [0, 2, 4].map(i => {
      const c = parseInt(m[1].slice(i, i + 2), 16) / 255;
      return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
    });
    return 0.2126 * r + 0.7152 * g + 0.0722 * b;
  };
  // Light backgrounds get dark text, dark backgrounds get white text.
  const getContrastColor = hexColor => (relativeLuminance(hexColor) > 0.45 ? '#090d14' : '#ffffff');
  // CONTRAST-END

  const Branding = {
    DEFAULT_PRIMARY: '#10b981',
    DEFAULT_SECONDARY: '#059669',
    // The default brand keeps its hand-tuned dark label; any other color gets the computed one.
    DEFAULT_ON: { primary: '#04110c', secondary: '#ffffff' },
    getContrastColor,
    relativeLuminance,
    // Sets --brand-<slot> together with its readable text color --on-brand-<slot>.
    paint(slot, hex) {
      const root = document.documentElement.style;
      const isDefault = String(hex).toLowerCase() === (slot === 'primary' ? this.DEFAULT_PRIMARY : this.DEFAULT_SECONDARY);
      root.setProperty(`--brand-${slot}`, hex);
      root.setProperty(`--on-brand-${slot}`, isDefault ? this.DEFAULT_ON[slot] : getContrastColor(hex));
    },
    // A primary color that looks like the page itself makes buttons and badges vanish.
    clashesWithBackground(hex, themeMode) {
      if (!this.isValid(hex)) return false;
      const bg = relativeLuminance(themeMode === 'light' ? '#f4f7fb' : '#080a0d');
      const fg = relativeLuminance(hex);
      return (Math.max(bg, fg) + 0.05) / (Math.min(bg, fg) + 0.05) < 1.5;
    },
    isValid(c) { return typeof c === 'string' && /^#[0-9a-f]{6}$/i.test(c); },
    currentPrimary() { return this.DEFAULT_PRIMARY; },
    currentSecondary() { return this.DEFAULT_SECONDARY; },
    resetPlatform() {
      Branding.paint('primary', this.DEFAULT_PRIMARY);
      Branding.paint('secondary', this.DEFAULT_SECONDARY);
      document.documentElement.dataset.theme = 'dark';
    },
    fromTenant(tenant, isPlatformAdmin = false) {
      if (isPlatformAdmin || !tenant?.id) { this.resetPlatform(); return; }
      const branding = tenant.branding || {};
      Branding.paint('primary', this.isValid(branding.primaryColorHex) ? branding.primaryColorHex : this.DEFAULT_PRIMARY);
      Branding.paint('secondary', this.isValid(branding.secondaryColorHex) ? branding.secondaryColorHex : this.DEFAULT_SECONDARY);
      document.documentElement.dataset.theme = branding.themeMode === 'light' ? 'light' : 'dark';
    }
  };

  // Three plans are sold: Start, Pro and Enterprise. Custom (3) only exists on legacy rows.
  const PLAN_TIERS = [
    { value: 0, label: 'Start' },
    { value: 1, label: 'Pro' },
    { value: 2, label: 'Enterprise' },
    { value: 3, label: 'Personalizado', legacy: true }
  ];
  const SELLABLE_PLANS = PLAN_TIERS.filter(tier => !tier.legacy);
  const PLAN_MODULES = [
    { bit: 1, name: 'CoreCrm', label: 'CRM Core' },
    { bit: 2, name: 'Scheduling', label: 'Agenda e Tarefas' },
    { bit: 4, name: 'Communication', label: 'Comunicação' },
    { bit: 8, name: 'Forms', label: 'Formulários' },
    { bit: 16, name: 'Automation', label: 'Automações' },
    { bit: 32, name: 'Ai', label: 'Assistente IA' },
    { bit: 64, name: 'Catalog', label: 'Produtos e Serviços' },
    { bit: 128, name: 'Storage', label: 'Documentos e Arquivos' },
    { bit: 256, name: 'Reports', label: 'Relatórios' },
    { bit: 512, name: 'Customization', label: 'Campos e Tags' },
    { bit: 1024, name: 'Team', label: 'Equipe e Permissões' },
    { bit: 2048, name: 'Integrations', label: 'Integrações' },
    { bit: 4096, name: 'Alerts', label: 'Central de Alertas' },
    { bit: 8192, name: 'Pipeline', label: 'Funil de Vendas (Kanban)' },
    { bit: 16384, name: 'BrandColors', label: 'Cores da Marca' },
    { bit: 32768, name: 'AiTone', label: 'Tom da IA' }
  ];
  const NAV_MODULE_BITS = {
    app: 1, dashboard: 1, leads: 1, contacts: 1, organizations: 1, pipeline: 8192,
    opportunities: 8192, activities: 1, workspace: 1, alerts: 4096,
    calendar: 2, tasks: 2,
    inbox: 1, whatsapp: 1, email: 4, templates: 4,
    forms: 8, 'lead-sources': 8,
    automation: 16, executions: 16,
    ai: 32, attendance: 32, products: 64, files: 128, reports: 4096,
    'custom-fields': 512, team: 1024, integrations: 2048,
    orders: 64, agenda: 2, profile: 1, cash: 4096
  };
  const planLabel = value => PLAN_TIERS.find(tier => tier.value === Number(value))?.label || 'Start';

  // Per-user presentation preferences kept in this browser only (there is no profile API yet).
  const ProfilePrefs = {
    key() { return `m2k-profile-prefs:${AuthStore.user?.id || 'anon'}`; },
    load() { try { return JSON.parse(localStorage.getItem(this.key()) || '{}') || {}; } catch (_) { return {}; } },
    save(prefs) { try { localStorage.setItem(this.key(), JSON.stringify(prefs)); return true; } catch (_) { return false; } },
    clear() { try { localStorage.removeItem(this.key()); } catch (_) { /* ignore */ } },
    // Overlays the saved preferences on the in-memory session (user photo/name/phone and brand colors).
    apply() {
      const prefs = this.load();
      if (!AuthStore.user) return prefs;
      if (typeof prefs.displayName === 'string' && prefs.displayName.trim()) AuthStore.user.displayName = prefs.displayName.trim();
      const storedImage = value => /^https?:\/\//i.test(value || '') || /^data:image\//i.test(value || '');
      AuthStore.user.avatarUrl = /^https?:\/\//i.test(prefs.avatarUrl || '') || /^data:image\//i.test(prefs.avatarUrl || '') ? prefs.avatarUrl : (AuthStore.user.avatarUrl || '');
      AuthStore.user.phone = prefs.phone || AuthStore.user.phone || '';
      if (AuthStore.activeTenant) {
        if (typeof prefs.companyName === 'string' && prefs.companyName.trim()) AuthStore.activeTenant.name = prefs.companyName.trim();
        AuthStore.activeTenant.branding = AuthStore.activeTenant.branding || {};
        if (storedImage(prefs.logoUrl)) AuthStore.activeTenant.branding.logoUrl = prefs.logoUrl;
        if (prefs.themeMode === 'light' || prefs.themeMode === 'dark') AuthStore.activeTenant.branding.themeMode = prefs.themeMode;
      }
      if (!AuthStore.isPlatformAdmin) {
        if (Branding.isValid(prefs.primaryColorHex) && PlanGate.hasBrandColors()) Branding.paint('primary', prefs.primaryColorHex);
        if (Branding.isValid(prefs.secondaryColorHex) && PlanGate.hasBrandColors()) Branding.paint('secondary', prefs.secondaryColorHex);
        if (prefs.themeMode === 'light' || prefs.themeMode === 'dark') document.documentElement.dataset.theme = prefs.themeMode;
      }
      return prefs;
    }
  };
  const initialsOf = name => String(name || 'U').split(' ').filter(Boolean).map(n => Array.from(n)[0]).slice(0, 2).join('').toUpperCase() || 'U';
  const isImageSrc = url => /^https?:\/\//i.test(url || '') || /^data:image\//i.test(url || '');
  const avatarHtml = (url, name) => isImageSrc(url)
    ? `<img src="${attr(url)}" alt="${attr(name)}" class="user-avatar-img" />`
    : `<div class="user-avatar">${escapeHtml(initialsOf(name))}</div>`;
  const formatPhone = value => {
    const d = String(value || '').replace(/\D/g, '').slice(0, 11);
    if (d.length <= 2) return d;
    if (d.length <= 6) return `(${d.slice(0, 2)}) ${d.slice(2)}`;
    if (d.length <= 10) return `(${d.slice(0, 2)}) ${d.slice(2, 6)}-${d.slice(6)}`;
    return `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7)}`;
  };
  const hasPlanModule = (section, modules) => {
    const required = NAV_MODULE_BITS[section];
    return !required || (Number(modules) & required) === required;
  };

  // Minimal QR Code generator (byte mode, error correction M, versions 1-10). Runs fully in the browser:
  // the public link is never sent to a third-party QR service.
  const QrCode = (() => {
    const ECC_PER_BLOCK = [0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26];
    const BLOCKS = [0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5];
    const rawModules = ver => {
      let n = (16 * ver + 128) * ver + 64;
      if (ver >= 2) { const a = Math.floor(ver / 7) + 2; n -= (25 * a - 10) * a - 55; if (ver >= 7) n -= 36; }
      return n;
    };
    const dataCodewords = ver => Math.floor(rawModules(ver) / 8) - ECC_PER_BLOCK[ver] * BLOCKS[ver];
    const gfMul = (x, y) => { let z = 0; for (let i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >>> 7) * 0x11D); z ^= ((y >>> i) & 1) * x; } return z; };
    const rsDivisor = degree => {
      const r = new Array(degree).fill(0);
      r[degree - 1] = 1;
      let root = 1;
      for (let i = 0; i < degree; i++) {
        for (let j = 0; j < degree; j++) { r[j] = gfMul(r[j], root); if (j + 1 < degree) r[j] ^= r[j + 1]; }
        root = gfMul(root, 2);
      }
      return r;
    };
    const rsRemainder = (data, divisor) => {
      const r = divisor.map(() => 0);
      for (const b of data) { const f = b ^ r.shift(); r.push(0); divisor.forEach((c, i) => { r[i] ^= gfMul(c, f); }); }
      return r;
    };
    const alignPositions = ver => {
      if (ver === 1) return [];
      const n = Math.floor(ver / 7) + 2;
      const step = Math.ceil((ver * 4 + 4) / (n * 2 - 2)) * 2;
      const out = [6];
      for (let pos = ver * 4 + 10; out.length < n; pos -= step) out.splice(1, 0, pos);
      return out;
    };

    const encode = text => {
      const bytes = Array.from(new TextEncoder().encode(String(text)));
      let ver = 1;
      for (; ver <= 10; ver++) if (4 + (ver < 10 ? 8 : 16) + bytes.length * 8 <= dataCodewords(ver) * 8) break;
      if (ver > 10) throw new Error('Link longo demais para o QR Code.');

      const bits = [];
      const push = (val, len) => { for (let i = len - 1; i >= 0; i--) bits.push((val >>> i) & 1); };
      push(0b0100, 4);
      push(bytes.length, ver < 10 ? 8 : 16);
      bytes.forEach(b => push(b, 8));
      const capBits = dataCodewords(ver) * 8;
      push(0, Math.min(4, capBits - bits.length));
      while (bits.length % 8) bits.push(0);
      for (let pad = 0xEC; bits.length < capBits; pad ^= 0xEC ^ 0x11) push(pad, 8);
      const data = [];
      for (let i = 0; i < bits.length; i += 8) data.push(parseInt(bits.slice(i, i + 8).join(''), 2));

      const nb = BLOCKS[ver], eccLen = ECC_PER_BLOCK[ver], raw = Math.floor(rawModules(ver) / 8);
      const numShort = nb - (raw % nb), shortLen = Math.floor(raw / nb);
      const divisor = rsDivisor(eccLen);
      const blocks = [];
      for (let i = 0, k = 0; i < nb; i++) {
        const dat = data.slice(k, k + shortLen - eccLen + (i < numShort ? 0 : 1));
        k += dat.length;
        const ecc = rsRemainder(dat, divisor);
        if (i < numShort) dat.push(0);
        blocks.push(dat.concat(ecc));
      }
      const all = [];
      for (let i = 0; i < blocks[0].length; i++) blocks.forEach((blk, j) => { if (i !== shortLen - eccLen || j >= numShort) all.push(blk[i]); });

      const size = ver * 4 + 17;
      const mod = Array.from({ length: size }, () => new Array(size).fill(false));
      const fn = Array.from({ length: size }, () => new Array(size).fill(false));
      const setFn = (x, y, v) => { mod[y][x] = v; fn[y][x] = true; };
      for (let i = 0; i < size; i++) { setFn(6, i, i % 2 === 0); setFn(i, 6, i % 2 === 0); }
      const finder = (cx, cy) => {
        for (let dy = -4; dy <= 4; dy++) for (let dx = -4; dx <= 4; dx++) {
          const d = Math.max(Math.abs(dx), Math.abs(dy)), x = cx + dx, y = cy + dy;
          if (x >= 0 && x < size && y >= 0 && y < size) setFn(x, y, d !== 2 && d !== 4);
        }
      };
      finder(3, 3); finder(size - 4, 3); finder(3, size - 4);
      const al = alignPositions(ver);
      al.forEach((ax, i) => al.forEach((ay, j) => {
        if ((i === 0 && j === 0) || (i === 0 && j === al.length - 1) || (i === al.length - 1 && j === 0)) return;
        for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) setFn(ax + dx, ay + dy, Math.max(Math.abs(dx), Math.abs(dy)) !== 1);
      }));

      const bit = (v, i) => ((v >>> i) & 1) !== 0;
      const drawFormat = mask => {
        const d = (0 << 3) | mask; // error correction M = 0b00
        let rem = d;
        for (let i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >>> 9) * 0x537);
        const f = ((d << 10) | rem) ^ 0x5412;
        for (let i = 0; i <= 5; i++) setFn(8, i, bit(f, i));
        setFn(8, 7, bit(f, 6)); setFn(8, 8, bit(f, 7)); setFn(7, 8, bit(f, 8));
        for (let i = 9; i < 15; i++) setFn(14 - i, 8, bit(f, i));
        for (let i = 0; i < 8; i++) setFn(size - 1 - i, 8, bit(f, i));
        for (let i = 8; i < 15; i++) setFn(8, size - 15 + i, bit(f, i));
        setFn(8, size - 8, true);
      };
      drawFormat(0);
      if (ver >= 7) {
        let rem = ver;
        for (let i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >>> 11) * 0x1F25);
        const v = (ver << 12) | rem;
        for (let i = 0; i < 18; i++) {
          const a = size - 11 + (i % 3), b = Math.floor(i / 3);
          setFn(a, b, bit(v, i)); setFn(b, a, bit(v, i));
        }
      }

      let n = 0;
      for (let right = size - 1; right >= 1; right -= 2) {
        if (right === 6) right = 5;
        for (let vert = 0; vert < size; vert++) {
          for (let j = 0; j < 2; j++) {
            const x = right - j, upward = ((right + 1) & 2) === 0, y = upward ? size - 1 - vert : vert;
            if (!fn[y][x] && n < all.length * 8) { mod[y][x] = bit(all[n >>> 3], 7 - (n & 7)); n++; }
          }
        }
      }

      const applyMask = m => {
        for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
          if (fn[y][x]) continue;
          let inv;
          switch (m) {
            case 0: inv = (x + y) % 2 === 0; break;
            case 1: inv = y % 2 === 0; break;
            case 2: inv = x % 3 === 0; break;
            case 3: inv = (x + y) % 3 === 0; break;
            case 4: inv = (Math.floor(x / 3) + Math.floor(y / 2)) % 2 === 0; break;
            case 5: inv = ((x * y) % 2) + ((x * y) % 3) === 0; break;
            case 6: inv = (((x * y) % 2) + ((x * y) % 3)) % 2 === 0; break;
            default: inv = (((x + y) % 2) + ((x * y) % 3)) % 2 === 0;
          }
          if (inv) mod[y][x] = !mod[y][x];
        }
      };
      const penalty = () => {
        let p = 0;
        for (let pass = 0; pass < 2; pass++) for (let a = 0; a < size; a++) {
          let run = 1;
          for (let b = 1; b < size; b++) {
            const cur = pass ? mod[b][a] : mod[a][b], prev = pass ? mod[b - 1][a] : mod[a][b - 1];
            if (cur === prev) { run++; if (run === 5) p += 3; else if (run > 5) p++; } else run = 1;
          }
        }
        let dark = 0;
        for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
          if (mod[y][x]) dark++;
          if (x < size - 1 && y < size - 1 && mod[y][x] === mod[y][x + 1] && mod[y][x] === mod[y + 1][x] && mod[y][x] === mod[y + 1][x + 1]) p += 3;
        }
        const total = size * size;
        return p + (Math.ceil(Math.abs(dark * 20 - total * 10) / total) - 1) * 10;
      };
      let best = 0, bestPenalty = Infinity;
      for (let m = 0; m < 8; m++) {
        applyMask(m); drawFormat(m);
        const p = penalty();
        if (p < bestPenalty) { best = m; bestPenalty = p; }
        applyMask(m);
      }
      applyMask(best); drawFormat(best);
      return { size, modules: mod };
    };

    // SVG (crisp at any size, 4-module quiet zone) and a PNG data URL for printing.
    const svg = (text, label = 'QR Code') => {
      const { size, modules } = encode(text);
      const q = 4, dim = size + q * 2;
      let d = '';
      for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) if (modules[y][x]) d += `M${x + q},${y + q}h1v1h-1z`;
      return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${dim} ${dim}" shape-rendering="crispEdges" role="img" aria-label="${label}"><rect width="${dim}" height="${dim}" fill="#fff"/><path d="${d}" fill="#000"/></svg>`;
    };
    const png = (text, scale = 16) => {
      const { size, modules } = encode(text);
      const q = 4, dim = (size + q * 2) * scale;
      const canvas = document.createElement('canvas');
      canvas.width = canvas.height = dim;
      const ctx = canvas.getContext('2d');
      ctx.fillStyle = '#fff'; ctx.fillRect(0, 0, dim, dim);
      ctx.fillStyle = '#000';
      for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) if (modules[y][x]) ctx.fillRect((x + q) * scale, (y + q) * scale, scale, scale);
      return canvas.toDataURL('image/png');
    };
    return { svg, png };
  })();

  // Live watcher of the operational belt: polls the orders of the tenant, tells the open screen, beeps (optionally)
  // on a new order and keeps the menu bubble and the tab title in sync, wherever the user is inside the app.
  // A service booking lives in "Agenda ao Vivo"; everything else is a product order in "Pedidos ao Vivo".
  const isServiceOrder = o => o.kind === 'service' || (!!o.scheduledAt && o.kind !== 'delivery' && o.kind !== 'pickup');

  const OrderWatch = {
    timer: null,
    known: null,
    data: null,
    attention: [],
    baseTitle: '',
    listeners: new Set(),
    audio: null,
    soundKey() { return `m2k_orders_sound_${AuthStore.activeTenant?.id || 'tenant'}`; },
    soundOn() { try { return localStorage.getItem(this.soundKey()) === '1'; } catch (_) { return false; } },
    setSound(on) {
      try { localStorage.setItem(this.soundKey(), on ? '1' : '0'); } catch (_) { /* storage unavailable */ }
      if (on) this.unlockAudio();
    },
    // Browsers only start audio after a user gesture: the toggle click calls this.
    unlockAudio() {
      try {
        this.audio = this.audio || new (window.AudioContext || window.webkitAudioContext)();
        if (this.audio.state === 'suspended') this.audio.resume();
      } catch (_) { /* audio unavailable */ }
    },
    beep(force = false) {
      if (!force && !this.soundOn()) return;
      try {
        this.unlockAudio();
        const ctx = this.audio;
        if (!ctx) return;
        [[880, 0], [1175, 0.16]].forEach(([freq, delay]) => {
          const osc = ctx.createOscillator();
          const gain = ctx.createGain();
          osc.type = 'sine';
          osc.frequency.value = freq;
          gain.gain.setValueAtTime(0.0001, ctx.currentTime + delay);
          gain.gain.exponentialRampToValueAtTime(0.12, ctx.currentTime + delay + 0.02);
          gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + delay + 0.22);
          osc.connect(gain).connect(ctx.destination);
          osc.start(ctx.currentTime + delay);
          osc.stop(ctx.currentTime + delay + 0.25);
        });
      } catch (_) { /* audio unavailable */ }
    },
    subscribe(fn) { this.listeners.add(fn); return () => this.listeners.delete(fn); },
    start() {
      if (this.timer || AuthStore.isPlatformAdmin) return;
      this.baseTitle = document.title.replace(/^\(\d+\)\s*/, '');
      this.poll();
      this.timer = setInterval(() => { if (!document.hidden) this.poll(); }, 12000);
    },
    stop() {
      if (this.timer) clearInterval(this.timer);
      this.timer = null;
      this.known = null;
      this.data = null;
      this.attention = [];
      if (this.baseTitle) document.title = this.baseTitle;
      document.getElementById('navOrdersCount')?.remove();
      document.getElementById('navAlertsCount')?.remove();
      document.getElementById('navAgendaCount')?.remove();
      const headCount = document.getElementById('crmAlertsCount');
      if (headCount) headCount.hidden = true;
    },
    async poll() {
      let board;
      try { board = await Api.crm.orders.list(); }
      catch (err) { if (err?.status === 401 || err?.status === 403) this.stop(); return; }
      if (!this.timer) return;
      try {
        const rows = await Api.request('/api/crm/attendance');
        this.attention = Array.isArray(rows) ? rows.filter(c => c.needsHumanAttention || c.isAiMuted) : [];
      } catch (_) { this.attention = []; }
      const received = board.items.filter(o => o.status === 'received');
      if (this.known) {
        // New to the belt, or reopened from cancelled: both land in "received" and ring.
        const fresh = received.filter(o => !this.known.has(o.id) || this.known.get(o.id) === 'cancelled');
        if (fresh.length) {
          this.beep();
          const services = fresh.filter(isServiceOrder).length;
          if (fresh.length === 1) toast(services ? `Novo agendamento de ${fresh[0].customerName}` : `Novo pedido de ${fresh[0].customerName}`);
          else toast(services === fresh.length ? `${fresh.length} novos agendamentos` : `${fresh.length} novos pedidos e agendamentos`);
        }
      }
      this.known = new Map(board.items.map(o => [o.id, o.status]));
      this.data = board;
      this.paintBadges(received.filter(o => !isServiceOrder(o)).length, this.attention.filter(c => c.needsHumanAttention).length, received.filter(isServiceOrder).length);
      this.listeners.forEach(fn => { try { fn(board); } catch (_) { /* a closed screen */ } });
    },
    paintBadges(count, human = 0, agenda = 0) {
      const bubbleOn = (href, id, value) => {
        const link = document.querySelector(`.crm-sidebar a[href="${href}"], nav a[href="${href}"]`);
        let bubble = document.getElementById(id);
        if (link && !bubble) {
          bubble = document.createElement('span');
          bubble.id = id;
          bubble.className = 'nav-live-count';
          link.appendChild(bubble);
        }
        if (bubble) { bubble.textContent = String(value); bubble.hidden = value === 0; }
      };
      const total = count + human + agenda;
      bubbleOn('/app/orders', 'navOrdersCount', count);
      bubbleOn('/app/agenda', 'navAgendaCount', agenda);
      bubbleOn('/app/alerts', 'navAlertsCount', total);
      const head = document.getElementById('crmAlertsCount');
      if (head) { head.textContent = String(total); head.hidden = total === 0; }
      document.getElementById('crmAlertsBtn')?.classList.toggle('has-alerts', total > 0);
      if (this.baseTitle) document.title = total ? `(${total}) ${this.baseTitle}` : this.baseTitle;
    }
  };

  // =========================================================================
  // 1. CONFIGURATION & STATE STORAGE
  // =========================================================================
  const CONFIG = {
    apiBase: '', // Same-origin relative path for backend API
    tokenStorageKey: 'm2k_matrix_token',
    tenantStorageKey: 'm2k_matrix_tenant_id'
  };

  // Centralized Auth Store
  const AuthStore = {
    token: null,
    user: null,
    activeTenant: null,
    availableTenants: [],
    permissions: [],
    isPlatformAdmin: false,
    status: 'initializing', // 'initializing' | 'authenticated' | 'unauthenticated'

    init() {
      this.token = sessionStorage.getItem(CONFIG.tokenStorageKey) || localStorage.getItem(CONFIG.tokenStorageKey);
      const savedTenant = sessionStorage.getItem(CONFIG.tenantStorageKey) || localStorage.getItem(CONFIG.tenantStorageKey);
      if (savedTenant) {
        this.activeTenant = { id: savedTenant };
      }
    },

    setSession(loginResponse, rememberMe = true) {
      this.token = loginResponse.token;
      this.user = loginResponse.user;
      this.activeTenant = loginResponse.activeTenant;
      this.availableTenants = loginResponse.availableTenants || [];
      this.permissions = loginResponse.permissions || [];
      this.isPlatformAdmin = loginResponse.user?.platformRole === 'PlatformAdmin';
      this.status = 'authenticated';
      Branding.fromTenant(this.activeTenant, this.isPlatformAdmin);

      const storage = rememberMe ? localStorage : sessionStorage;
      // Clear alternative storage to avoid conflicting tokens
      localStorage.removeItem(CONFIG.tokenStorageKey);
      sessionStorage.removeItem(CONFIG.tokenStorageKey);
      localStorage.removeItem(CONFIG.tenantStorageKey);
      sessionStorage.removeItem(CONFIG.tenantStorageKey);

      storage.setItem(CONFIG.tokenStorageKey, this.token);
      if (this.activeTenant?.id) {
        storage.setItem(CONFIG.tenantStorageKey, this.activeTenant.id);
      }
    },

    clearSession() {
      this.token = null;
      this.user = null;
      this.activeTenant = null;
      this.availableTenants = [];
      this.permissions = [];
      this.isPlatformAdmin = false;
      this.status = 'unauthenticated';
      Branding.resetPlatform();

      localStorage.removeItem(CONFIG.tokenStorageKey);
      sessionStorage.removeItem(CONFIG.tokenStorageKey);
      localStorage.removeItem(CONFIG.tenantStorageKey);
      sessionStorage.removeItem(CONFIG.tenantStorageKey);
    },

    isAuthenticated() {
      return this.status === 'authenticated' && !!this.token;
    }
  };

  // =========================================================================
  // 2. HTTP / API CLIENT
  // =========================================================================
  const Api = {
    async request(path, options = {}) {
      const url = `${CONFIG.apiBase}${path}`;
      const headers = {
        'Accept': 'application/json',
        ...options.headers
      };

      if (options.body && !(options.body instanceof FormData)) {
        headers['Content-Type'] = 'application/json';
      }

      if (AuthStore.token) {
        headers['Authorization'] = `Bearer ${AuthStore.token}`;
      }

      if (AuthStore.activeTenant?.id) {
        headers['X-Tenant-Id'] = AuthStore.activeTenant.id;
      }

      try {
        const response = await fetch(url, {
          ...options,
          headers
        });

        if (response.status === 401) {
          // Session expired or invalid -> clear state and redirect to login
          AuthStore.clearSession();
          if (!window.location.pathname.startsWith('/login')) {
            Router.navigate('/login?reason=session_expired');
          }
          const err = new Error('Sessão expirada. Faça login novamente.');
          err.status = 401;
          throw err;
        }

        if (response.status === 403) {
          const err = new Error('Acesso negado. Você não tem permissão para realizar esta ação.');
          err.status = 403;
          let data = null;
          try { data = await response.json(); } catch (_) { }
          err.data = data;
          throw err;
        }

        let payload = null;
        const contentType = response.headers.get('content-type');
        if (contentType && contentType.includes('application/json')) {
          payload = await response.json();
        }

        if (!response.ok) {
          const err = new Error(payload?.message || payload?.title || 'Ocorreu um erro na requisição.');
          err.status = response.status;
          err.data = payload;
          throw err;
        }

        return payload;
      } catch (err) {
        if (!err.status) {
          err.status = 0;
          err.message = err.message || 'Falha na conexão com o servidor.';
        }
        throw err;
      }
    },

    adminSecurity: {
      requestOtp: () => Api.request('/api/admin/security/request-password-otp', { method: 'POST' }),
      changePassword: data => Api.request('/api/admin/security/change-password', { method: 'POST', body: JSON.stringify(data) })
    },

    auth: {
      async login(email, password, tenantId = null) {
        const body = { email, password };
        if (tenantId) body.tenantId = tenantId;
        return Api.request('/api/auth/login', {
          method: 'POST',
          body: JSON.stringify(body)
        });
      },

      async me() {
        return Api.request('/api/auth/me', {
          method: 'GET'
        });
      },

      async logout() {
        try {
          await Api.request('/api/auth/logout', {
            method: 'POST'
          });
        } catch (_) {
          // Always clear local session even if remote logout call fails
        } finally {
          AuthStore.clearSession();
        }
      }
    },

    crm: {
      calendar: {
        list: params => Api.request(withQuery('/api/crm/calendar/events', params)),
        get: id => Api.request(`/api/crm/calendar/events/${id}`),
        create: data => Api.request('/api/crm/calendar/events', { method: 'POST', body: JSON.stringify(data) }),
        update: (id, data) => Api.request(`/api/crm/calendar/events/${id}`, { method: 'PUT', body: JSON.stringify(data) }),
        cancel: id => Api.request(`/api/crm/calendar/events/${id}`, { method: 'DELETE' })
      },
      tasks: {
        list: params => Api.request(withQuery('/api/crm/tasks', params)),
        create: data => Api.request('/api/crm/tasks', { method: 'POST', body: JSON.stringify(data) }),
        complete: id => Api.request(`/api/crm/tasks/${id}/complete`, { method: 'POST' }),
        reopen: id => Api.request(`/api/crm/tasks/${id}/reopen`, { method: 'POST' })
      },
      leads: {
        async getPaged(params = {}) {
          const query = new URLSearchParams();
          if (params.pageNumber) query.set('pageNumber', params.pageNumber);
          if (params.pageSize) query.set('pageSize', params.pageSize);
          if (params.searchTerm) query.set('searchTerm', params.searchTerm);
          if (params.status !== undefined && params.status !== null) query.set('status', params.status);
          if (params.createdFrom) query.set('createdFrom', params.createdFrom);
          if (params.createdTo) query.set('createdTo', params.createdTo);

          const qStr = query.toString();
          const endpoint = `/api/crm/leads${qStr ? `?${qStr}` : ''}`;
          return Api.request(endpoint, { method: 'GET' });
        },
        get: id => Api.request(`/api/crm/leads/${id}`),
        create: data => Api.request('/api/crm/leads', { method: 'POST', body: JSON.stringify(data) }),
        update: (id, data) => Api.request(`/api/crm/leads/${id}`, { method: 'PUT', body: JSON.stringify(data) }),
        qualify: id => Api.request(`/api/crm/leads/${id}/qualify`, { method: 'PUT', body: '{}' }),
        disqualify: (id, reason) => Api.request(`/api/crm/leads/${id}/disqualify`, { method: 'PUT', body: JSON.stringify({ reason }) }),
        convert: (id, data) => Api.request(`/api/crm/leads/${id}/convert`, { method: 'POST', body: JSON.stringify(data) })
      },
      orders: {
        list: () => Api.request('/api/crm/orders'),
        setStatus: (id, status) => Api.request(`/api/crm/orders/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }),
        simulate: () => Api.request('/api/crm/orders/simulate-test', { method: 'POST', body: '{}' })
      },
      cash: {
        daily: date => Api.request(`/api/crm/cash/daily${date ? `?date=${encodeURIComponent(date)}` : ''}`),
        pay: (id, paymentMethod, paidAmount) => Api.request(`/api/crm/cash/orders/${encodeURIComponent(id)}/pay`, { method: 'POST', body: JSON.stringify({ paymentMethod, paidAmount }) }),
        changePaymentMethod: (id, paymentMethod) => Api.request(`/api/crm/cash/orders/${encodeURIComponent(id)}/payment-method`, { method: 'PUT', body: JSON.stringify({ paymentMethod }) }),
        adjust: (id, newTotal, reason) => Api.request(`/api/crm/cash/orders/${encodeURIComponent(id)}/adjust`, { method: 'PUT', body: JSON.stringify({ newTotal: Number(newTotal), reason }) }),
        markAllPaid: (date, defaultPaymentMethod) => Api.request('/api/crm/cash/mark-all-paid', { method: 'POST', body: JSON.stringify({ date, defaultPaymentMethod }) })
      },
      reports: {
        dailySales: date => Api.request(`/api/crm/reports/daily-sales${date ? `?date=${encodeURIComponent(date)}` : ''}`),
        monthlySummary: (year, month) => Api.request(`/api/crm/reports/monthly-summary?year=${encodeURIComponent(year)}&month=${encodeURIComponent(month)}`),
        sales: period => Api.request(`/api/crm/reports/sales?period=${encodeURIComponent(period || 'last_30_days')}`)
      },
      customers: {
        list: ({ search, filter } = {}) => {
          const query = new URLSearchParams();
          if (search) query.set('search', search);
          if (filter && filter !== 'todos') query.set('filter', filter);
          const qs = query.toString();
          return Api.request(`/api/crm/customers${qs ? `?${qs}` : ''}`);
        },
        history: id => Api.request(`/api/crm/customers/${id}/history`),
        setPreferences: (id, notes) => Api.request(`/api/crm/customers/${id}/preferences`, { method: 'PUT', body: JSON.stringify({ notes }) })
      },
      contacts: entityApi('/api/crm/contacts'),
      organizations: entityApi('/api/crm/organizations'),
      opportunities: {
        ...entityApi('/api/crm/opportunities'),
        changeStage: (id, newStageId) => Api.request(`/api/crm/opportunities/${id}/stage`, { method: 'PUT', body: JSON.stringify({ newStageId }) }),
        markWon: id => Api.request(`/api/crm/opportunities/${id}/won`, { method: 'PUT', body: '{}' }),
        markLost: (id, reason) => Api.request(`/api/crm/opportunities/${id}/lost`, { method: 'PUT', body: JSON.stringify({ reason }) })
      },
      pipelines: {
        list: (activeOnly = true) => Api.request(`/api/crm/pipelines?activeOnly=${activeOnly}`),
        get: id => Api.request(`/api/crm/pipelines/${id}`),
        board: id => Api.request(`/api/crm/pipelines/${id}/board`),
        create: data => Api.request('/api/crm/pipelines', { method: 'POST', body: JSON.stringify(data) }),
        addStage: (id, data) => Api.request(`/api/crm/pipelines/${id}/stages`, { method: 'POST', body: JSON.stringify(data) }),
        renameStage: (id, stageId, newName) => Api.request(`/api/crm/pipelines/${id}/stages/${stageId}/rename`, { method: 'PUT', body: JSON.stringify({ newName }) }),
        reorderStage: (id, stageId, newOrderIndex) => Api.request(`/api/crm/pipelines/${id}/stages/${stageId}/reorder`, { method: 'PUT', body: JSON.stringify({ newOrderIndex }) })
      },
      activities: {
        list: params => Api.request(withQuery('/api/crm/activities', params)),
        create: data => Api.request('/api/crm/activities', { method: 'POST', body: JSON.stringify(data) })
      },
      products: {
        list: params => Api.request(withQuery('/api/crm/products', params)),
        get: id => Api.request(`/api/crm/products/${id}`),
        create: data => Api.request('/api/crm/products', { method: 'POST', body: JSON.stringify(data) }),
        update: (id, data) => Api.request(`/api/crm/products/${id}`, { method: 'PUT', body: JSON.stringify(data) }),
        activate: id => Api.request(`/api/crm/products/${id}/activate`, { method: 'POST' }),
        deactivate: id => Api.request(`/api/crm/products/${id}/deactivate`, { method: 'POST' }),
        setStatus: (id, isActive) => Api.request(`/api/crm/products/${id}/status`, { method: 'PATCH', body: JSON.stringify({ isActive }) }),
        missingPhotos: () => Api.request('/api/crm/products/missing-photos'),
        uploadImage: file => { const form = new FormData(); form.append('file', file); return Api.request('/api/crm/products/upload-image', { method: 'POST', body: form }); }
      },
      categories: {
        list: () => Api.request('/api/crm/categories'),
        create: data => Api.request('/api/crm/categories', { method: 'POST', body: JSON.stringify(data) }),
        update: (id, data) => Api.request(`/api/crm/categories/${id}`, { method: 'PUT', body: JSON.stringify(data) }),
        remove: id => Api.request(`/api/crm/categories/${id}`, { method: 'DELETE' })
      }
    }
  };

  function withQuery(path, params = {}) {
    const query = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== '') query.set(key, value);
    });
    return `${path}${query.toString() ? `?${query}` : ''}`;
  }

  // Initial live screens: the backend contract drives what is shown, not prototype data.
  const LIVE_MODULES = {
    inbox: { title: 'Caixa de Entrada', note: 'Mensagens registradas no CRM. Entrega externa será integrada em outra etapa.', groups: [
      { title: 'Mensagens', path: '/api/crm/communication/messages?pageSize=100', fields: [['channel', 'Canal'], ['direction', 'Direção'], ['sender', 'De'], ['recipient', 'Para'], ['body', 'Mensagem'], ['createdAtUtc', 'Registrada em']] }
    ] },
    templates: { title: 'Modelos de Mensagem', groups: [
      { title: 'Modelos cadastrados', path: '/api/crm/communication/templates', fields: [['name', 'Nome'], ['channel', 'Canal'], ['category', 'Categoria'], ['content', 'Conteúdo'], ['isActive', 'Ativo']] }
    ] },
    forms: { title: 'Formulários & Captura', groups: [
      { title: 'Formulários cadastrados', path: '/api/crm/forms', detail: id => `/api/crm/forms/${id}`, fields: [['title', 'Título'], ['slug', 'Slug'], ['isActive', 'Ativo'], ['submissionsCount', 'Respostas'], ['createdAtUtc', 'Criado em']] }
    ] },
    automation: { title: 'Automação', note: 'Regras e fila persistidas no CRM; execução externa via n8n será feita depois.', groups: [
      { title: 'Regras', path: '/api/crm/automations/rules', fields: [['name', 'Nome'], ['triggerEvent', 'Evento'], ['actionType', 'Tipo de ação'], ['isEnabled', 'Ativa']] },
      { title: 'Fila de eventos', path: '/api/crm/automations/outbox?pageSize=100', fields: [['eventType', 'Evento'], ['status', 'Status'], ['retryCount', 'Tentativas'], ['createdAtUtc', 'Criado em']] }
    ] },
    products: { title: 'Vitrine & Cardápio', groups: [
      { title: 'Catálogo', path: '/api/crm/products?pageSize=100', detail: id => `/api/crm/products/${id}`, fields: [['name', 'Nome'], ['sku', 'SKU'], ['category', 'Categoria'], ['unitPrice', 'Preço'], ['currency', 'Moeda'], ['isActive', 'Ativo']] }
    ] },
    files: { title: 'Documentos & Arquivos', groups: [
      { title: 'Anexos', path: '/api/crm/files?pageSize=100', fields: [['fileName', 'Arquivo'], ['contentType', 'Tipo'], ['fileSizeBytes', 'Bytes'], ['targetEntityType', 'Vínculo'], ['createdAt', 'Enviado em']] }
    ] },
    reports: { title: 'Relatórios & Métricas', note: 'Dados da API; parte dos indicadores ainda é estimada no backend e será refinada depois.', groups: [
      { title: 'Resumo comercial', path: '/api/crm/reports', select: data => data.overview ? [data.overview] : [], fields: [['totalRevenue', 'Receita'], ['avgDealSize', 'Ticket médio'], ['winRate', 'Taxa de ganho'], ['salesCycleDays', 'Ciclo de vendas']] },
      { title: 'Origens', path: '/api/crm/reports', select: data => data.sourcesRoi || [], fields: [['source', 'Origem'], ['leads', 'Leads'], ['wonDeals', 'Ganhos'], ['revenue', 'Receita'], ['conversionRate', 'Conversão']] },
      { title: 'Etapas do funil', path: '/api/crm/reports', select: data => data.funnelStages || [], fields: [['stage', 'Etapa'], ['count', 'Negócios'], ['dropoffRate', 'Perda']] },
      { title: 'Motivos de perda', path: '/api/crm/reports', select: data => data.lossReasons || [], fields: [['reason', 'Motivo'], ['percentage', 'Participação']] }
    ] },
    'custom-fields': { title: 'Campos Personalizados', note: 'Tags do protótipo ainda não possuem contrato próprio na API.', groups: [
      { title: 'Definições', path: '/api/crm/custom-fields/definitions', fields: [['entityType', 'Entidade'], ['label', 'Rótulo'], ['fieldKey', 'Chave'], ['dataType', 'Tipo'], ['isRequired', 'Obrigatório']] }
    ] },
    team: { title: 'Equipe & Permissões', groups: [
      { title: 'Colaboradores', path: '/api/crm/team/members', fields: [['displayName', 'Nome'], ['email', 'E-mail'], ['role', 'Papel'], ['isActive', 'Ativo']] },
      { title: 'Equipes', path: '/api/crm/team/teams', fields: [['name', 'Equipe'], ['leaderName', 'Líder'], ['memberCount', 'Membros'], ['isActive', 'Ativa']] }
    ] },
    integrations: { title: 'Integrações', note: 'Conexões cadastradas; status não comprova comunicação ativa com o provedor.', groups: [
      { title: 'Conexões', path: '/api/crm/integrations', detail: id => `/api/crm/integrations/${id}`, fields: [['name', 'Nome'], ['provider', 'Provedor'], ['status', 'Status'], ['lastSyncAtUtc', 'Última sincronização'], ['lastErrorMessage', 'Último erro']] }
    ] },
    workspace: { title: 'Administração & Auditoria', note: 'A conta atual vem da API. A troca de senha é exclusiva do SuperAdmin; auditoria e sessões ainda serão ampliadas.', groups: [
      { title: 'Sessão atual', path: '/api/auth/me', select: data => [{ ...data.user, activeTenant: data.activeTenant?.name || '—' }], fields: [['displayName', 'Usuário'], ['email', 'E-mail'], ['activeTenant', 'Tenant ativo']] }
    ] }
  };

  // A badge describes the usable screen, not merely the existence of an API.
  const MODULE_STATUS = {
    dashboard: { level: 'Parcial', working: 'Indicadores, funil, atividades e tarefas vêm da API.', missing: 'Variações, origens de leads e parte dos indicadores ainda são estimados no backend.' },
    alerts: { level: 'Real', working: 'Conversas pedindo atendente, IA pausada e pedidos Recebidos em um só lugar, com atalho para o WhatsApp e para o pedido; WhatsApp de alertas do gestor.', missing: 'O aviso no WhatsApp do gestor depende do plano Pro ou Avançado.' },
    agenda: { level: 'Real', working: 'Agendamentos de serviços chegando do catálogo em tempo real, com as 4 etapas por arrastar e soltar, aviso sonoro e WhatsApp de confirmação.', missing: 'Sem link de vídeo para atendimento online nem endereço próprio do atendimento em domicílio.' },
    orders: { level: 'Real', working: 'Esteira de pedidos do catálogo e agendamentos em tempo real, com avanço de etapa, aviso sonoro e WhatsApp.', missing: 'Impressão de comanda e integração com entregadores não estão ligadas.' },
    cash: { level: 'Real', working: 'Caixa diário operacional: conciliação de pagamentos em Pix, dinheiro e cartão, ajuste de valor e troca de método.', missing: 'Integração direta com TEF físico virá em etapa futura.' },
    leads: { level: 'Real', working: 'Consultar, criar, editar, qualificar, desqualificar e converter leads.', missing: 'Fluxos comerciais ainda serão refinados.' },
    contacts: { level: 'Real', working: 'Consultar, criar e editar contatos.', missing: 'Validações e relações avançadas serão refinadas.' },
    organizations: { level: 'Real', working: 'Consultar, criar e editar empresas.', missing: 'Fluxos avançados serão refinados.' },
    pipeline: { level: 'Real', working: 'Consultar pipelines, etapas e quadro de oportunidades.', missing: 'Experiência de gestão será refinada.' },
    opportunities: { level: 'Real', working: 'Consultar, criar, editar e movimentar oportunidades.', missing: 'Regras comerciais serão refinadas.' },
    calendar: { level: 'Real', working: 'Consultar agenda, criar, editar e cancelar eventos na API.', missing: 'Convites externos e sincronização de calendários não estão ligados.' },
    tasks: { level: 'Real', working: 'Listar, filtrar, criar, concluir e reabrir tarefas na API.', missing: 'Edição, atribuição avançada e paginação ainda não estão na tela.' },
    activities: { level: 'Real', working: 'Consultar e registrar atividades ligadas a registros do CRM.', missing: 'A timeline pode ser refinada.' },
    inbox: { level: 'Real', working: 'Consultar mensagens registradas na API.', missing: 'Envio, resposta e entrega externa ainda não estão nesta tela.' },
    templates: { level: 'Real', working: 'Consultar modelos cadastrados na API.', missing: 'Criar e excluir modelos ainda não estão nesta tela.' },
    forms: { level: 'Real', working: 'Consultar formulários e seus detalhes na API.', missing: 'Criar, editar, publicar e consultar respostas ainda não estão nesta tela.' },
    automation: { level: 'Real', working: 'Consultar regras e fila de eventos da API.', missing: 'Gerenciar regras e executar integrações n8n ainda não estão nesta tela.' },
    products: { level: 'Real', working: 'Cadastrar, editar, ativar e desativar produtos na API.', missing: 'Reordenar a vitrine arrastando ainda não existe; a ordem é um número.' },
    files: { level: 'Real', working: 'Consultar anexos registrados na API.', missing: 'Upload, download e remoção ainda não estão nesta tela.' },
    reports: { level: 'Real', working: 'Análise de vendas e fechamento por calendário diário e mensal (Zero Paper): faturamento, ticket médio, frete, produtos vs serviços, meios de pagamento e exportação CSV.', missing: 'Consolidação multi-filial em uma única visão virá em etapa futura.' },
    'custom-fields': { level: 'Real', working: 'Consultar definições de campos da API.', missing: 'Criar/editar campos e gerenciar tags ainda não estão nesta tela.' },
    team: { level: 'Real', working: 'Consultar colaboradores e equipes da API.', missing: 'Convites, permissões e gestão de equipes ainda não estão nesta tela.' },
    integrations: { level: 'Real', working: 'Consultar conexões registradas na API.', missing: 'Configurar conexões e comprovar comunicação ativa ainda não estão nesta tela.' },
    workspace: { level: 'Real', working: 'Consultar a conta atual; o SuperAdmin pode alterar sua senha com código por e-mail.', missing: 'Consulta de sessões e trilha de auditoria ainda não estão nesta tela.' },
    ai: { level: 'Real', working: 'Estado da IA, regras em uso, teste de resposta, conversas com pausa por cliente, modo de teste e histórico de respostas.', missing: 'O teste responde uma mensagem por vez, sem memória da conversa.' },
    attendance: { level: 'Real', working: 'Configurar horário, prazos, frete por CEP e km e instruções da IA; grava na empresa.', missing: 'As regras valem para quem escreve no WhatsApp com o fluxo n8n publicado.' }
  };

  function entityApi(path) {
    return {
      getPaged: params => Api.request(withQuery(path, params)),
      get: id => Api.request(`${path}/${id}`),
      create: data => Api.request(path, { method: 'POST', body: JSON.stringify(data) }),
      update: (id, data) => Api.request(`${path}/${id}`, { method: 'PUT', body: JSON.stringify(data) })
    };
  }

  // =========================================================================
  // 3. APPLICATION ROUTER & PROTECTED ROUTE HANDLING
  // =========================================================================
  const Router = {
    currentRoute: null,

    routes: [
      { path: '/', type: 'public', name: 'landing' },
      { path: '/c/:slug', type: 'public', name: 'public-catalog' },
      { path: '/login', type: 'guest-only', name: 'login' },
      { path: '/admin', type: 'protected', name: 'admin-portal' },
      { path: '/app/branding', type: 'protected', name: 'crm-branding' },
      { path: '/app', type: 'protected', name: 'crm-orders' },
      { path: '/app/alerts', type: 'protected', name: 'crm-alerts' },
      { path: '/app/orders', type: 'protected', name: 'crm-orders' },
      { path: '/app/agenda', type: 'protected', name: 'crm-agenda' },
      { path: '/app/cash', type: 'protected', name: 'crm-cash' },
      { path: '/app/dashboard', type: 'protected', name: 'crm-dashboard' },
      // Module 1 & 2 (Real Backend APIs)
      { path: '/app/leads', type: 'protected', name: 'crm-leads' },
      { path: '/app/contacts', type: 'protected', name: 'crm-contacts' },
      { path: '/app/organizations', type: 'protected', name: 'crm-organizations' },
      { path: '/app/pipeline', type: 'protected', name: 'crm-pipeline' },
      { path: '/app/opportunities', type: 'protected', name: 'crm-opportunities' },
      { path: '/app/activities', type: 'protected', name: 'crm-activities' },
      // Work modules
      { path: '/app/calendar', type: 'protected', name: 'crm-calendar' },
      { path: '/app/tasks', type: 'protected', name: 'crm-tasks' },
      // Communication modules
      { path: '/app/inbox', type: 'protected', name: 'crm-inbox' },
      { path: '/app/whatsapp', type: 'protected', name: 'crm-whatsapp' },
      { path: '/app/email', type: 'protected', name: 'crm-email' },
      { path: '/app/templates', type: 'protected', name: 'crm-templates' },
      // Capture modules
      { path: '/app/forms', type: 'protected', name: 'crm-forms' },
      { path: '/app/lead-sources', type: 'protected', name: 'crm-lead-sources' },
      // Automation modules
      { path: '/app/automation', type: 'protected', name: 'crm-automation' },
      { path: '/app/executions', type: 'protected', name: 'crm-executions' },
      // Intelligence modules
      { path: '/app/ai', type: 'protected', name: 'crm-ai' },
      { path: '/app/attendance', type: 'protected', name: 'crm-attendance' },
      { path: '/app/reports', type: 'protected', name: 'crm-reports' },
      // Business modules
      { path: '/app/products', type: 'protected', name: 'crm-products' },
      { path: '/app/files', type: 'protected', name: 'crm-files' },
      // Configuration & Administration modules
      { path: '/app/custom-fields', type: 'protected', name: 'crm-custom-fields' },
      { path: '/app/team', type: 'protected', name: 'crm-team' },
      { path: '/app/integrations', type: 'protected', name: 'crm-integrations' },
      { path: '/app/profile', type: 'protected', name: 'crm-profile' },
      { path: '/app/workspace', type: 'protected', name: 'crm-workspace' },
      { path: '/app/academia', type: 'protected', name: 'crm-academia' },
      { path: '/app/security', type: 'protected', name: 'crm-security' },
      { path: '/app/audit', type: 'protected', name: 'crm-audit' }
    ],

    init() {
      // Intercept internal link clicks with data-link
      document.addEventListener('click', (e) => {
        const link = e.target.closest('a[data-link]');
        if (link) {
          e.preventDefault();
          const href = link.getAttribute('href');
          this.navigate(href);
        }
      });

      // Handle popstate (back/forward)
      window.addEventListener('popstate', () => {
        this.resolve(window.location.pathname);
      });
    },

    navigate(path) {
      window.history.pushState(null, '', path);
      this.resolve(path);
    },

    async resolve(path = window.location.pathname) {
      // Extract pathname part only if path includes query or hash
      let pathname = path.split('?')[0].split('#')[0] || '/';
      // /c/{slug} is the public catalog; /c/{slug}/{code} is a customer's personal link (opaque Base62 code, no .html, no query).
      const catalogMatch = pathname.match(/^\/c\/([^/]+)(?:\/([0-9A-Za-z]{6,12}))?\/?$/i);
      const deliveryMatch = pathname.match(/^\/d\/([^/]+)\/?$/i);
      // Normalize path
      let cleanPath = pathname.toLowerCase();
      if (cleanPath.length > 1 && cleanPath.endsWith('/')) {
        cleanPath = cleanPath.slice(0, -1);
      }

      // Check auth status restoration if initializing
      if (AuthStore.status === 'initializing') {
        if (AuthStore.token) {
          try {
            const meResult = await Api.auth.me();
            AuthStore.user = meResult.user;
            AuthStore.activeTenant = meResult.activeTenant;
            AuthStore.availableTenants = meResult.availableTenants || [];
            AuthStore.isPlatformAdmin = meResult.isPlatformAdmin;
            AuthStore.status = 'authenticated';
            Branding.fromTenant(AuthStore.activeTenant, AuthStore.isPlatformAdmin);
          } catch (e) {
            // Token invalid or revoked
            AuthStore.clearSession();
          }
        } else {
          AuthStore.status = 'unauthenticated';
        }
      }

      // Match route
      const academiaMatch = pathname.match(/^\/app\/academia(?:\/([^/]+))?\/?$/i);
      let matched = this.routes.find(r => r.path === cleanPath);
      if (!matched && academiaMatch) {
        matched = { path: pathname, type: 'protected', name: 'crm-academia', lessonId: academiaMatch[1] || '' };
      }
      if (!matched && catalogMatch) {
        matched = { path: pathname, type: 'public', name: 'public-catalog', slug: decodeURIComponent(catalogMatch[1]), personalCode: catalogMatch[2] || '' };
      }
      if (!matched && deliveryMatch) {
        matched = { path: pathname, type: 'public', name: 'public-catalog', slug: '', personalCode: decodeURIComponent(deliveryMatch[1]) };
      }
      if (!matched && cleanPath.startsWith('/app')) {
        // Fallback for nested /app/* routes
        matched = { path: cleanPath, type: 'protected', name: 'crm-app' };
      }

      if (!matched) {
        matched = { path: '/', type: 'public', name: 'landing' };
      }

      // Protected Route Guard
      if (matched.type === 'protected' && !AuthStore.isAuthenticated()) {
        const returnUrl = encodeURIComponent(pathname);
        this.navigate(`/login?returnUrl=${returnUrl}`);
        return;
      }

      // Guest Only Route Guard (e.g. authenticated user visiting /login)
      if (matched.type === 'guest-only' && AuthStore.isAuthenticated()) {
        if (AuthStore.isPlatformAdmin) {
          this.navigate('/admin');
        } else {
          this.navigate('/app');
        }
        return;
      }

      this.currentRoute = matched;
      this.render(matched);
    },

    render(route) {
      const landingRoot = document.getElementById('landingRoot');
      const appRoot = document.getElementById('appRoot');

      if (!landingRoot || !appRoot) return;

      if (route.name === 'landing') {
        landingRoot.hidden = false;
        landingRoot.inert = false;
        landingRoot.removeAttribute('aria-hidden');
        landingRoot.style.display = 'block';
        appRoot.style.display = 'none';
        appRoot.innerHTML = '';
        window.scrollTo(0, 0);
      } else {
        landingRoot.hidden = true;
        landingRoot.inert = true;
        landingRoot.setAttribute('aria-hidden', 'true');
        landingRoot.style.display = 'none';
        appRoot.style.display = 'block';
        window.scrollTo(0, 0);

        if (route.name !== 'public-catalog' && !(route.type === 'protected' && !AuthStore.isPlatformAdmin)) { Views.unmountWaHub?.(); OrderWatch.stop(); }
        if (route.name === 'public-catalog') {
          if (window.PublicCatalog) PublicCatalog.mount(appRoot, route.slug, route.personalCode);
        } else if (route.name === 'login') {
          Views.renderLogin(appRoot);
        } else if (route.name === 'admin-portal') {
          Views.renderAdminPortal(appRoot);
        } else if (route.type === 'protected') {
          if (AuthStore.isPlatformAdmin && !route.path.startsWith('/admin')) {
            this.navigate('/admin');
            return;
          }
          Views.renderCrmShell(appRoot, route);
        }
      }
    }
  };

  // =========================================================================
  // 4. VIEWS & COMPONENTS
  // =========================================================================
  // "Modo de Homologação": while on, the AI answers only the authorized test numbers. Shared by /app/attendance and the WhatsApp drawer.
  const TestModeCard = {
    html(p) {
      return `
        <div class="tm-card" id="${p}TestCard">
          <div class="tm-head">
            <h4>Modo de Teste da IA (Homologação)</h4>
            <span class="tm-badge" id="${p}TestBadge">Desligado</span>
          </div>
          <button type="button" class="tm-toggle" id="${p}TestSwitch" aria-pressed="false" disabled>Ligar</button>
          <label class="tm-field" for="${p}TestNumbers">Número autorizado para testar (com DDD)
            <input id="${p}TestNumbers" class="form-control" type="text" inputmode="tel" placeholder="Ex.: 11 99999-0001 (separe vários por vírgula)" maxlength="300" autocomplete="off" disabled>
          </label>
          <p class="tm-note" id="${p}TestBanner" role="status"></p>
          <div class="tm-actions"><button type="button" class="btn btn-secondary" id="${p}TestSave" disabled>Salvar números</button><small id="${p}TestStatus" class="tm-status" role="status" aria-live="polite"></small></div>
        </div>`;
    },
    bind(root, p) {
      const $ = id => root.querySelector(`#${p}${id}`);
      const sw = $('TestSwitch'), nums = $('TestNumbers'), save = $('TestSave'), status = $('TestStatus'), banner = $('TestBanner'), card = $('TestCard'), badge = $('TestBadge');
      if (!sw || !nums || !save) return { load() {} };
      const say = (text, kind = '') => { status.textContent = text; status.dataset.kind = kind; };
      const listed = () => nums.value.split(',').map(s => s.trim()).filter(Boolean);
      const settingsOf = profile => profile?.settings || profile?.Settings || {};
      const paint = profile => {
        const settings = settingsOf(profile);
        const on = settings.aiTestMode === true || settings.AiTestMode === true;
        sw.dataset.on = on ? '1' : '0';
        sw.setAttribute('aria-pressed', String(on));
        const storedNumbers = settings.aiTestNumbers || settings.AiTestNumbers || '';
        if (storedNumbers || !nums.value.trim()) nums.value = storedNumbers;
        const who = listed();
        sw.textContent = on ? 'Ligado' : 'Desligado';
        if (badge) badge.textContent = on ? 'Ligado' : 'Desligado';
        banner.textContent = on
          ? (who.length ? `Ligado para ${who.join(', ')}.` : 'Ligado.')
          : 'Desligado.';
        card.classList.toggle('is-active', on);
        card.classList.toggle('is-empty', false);
        [sw, nums, save].forEach(el => { el.disabled = false; });
      };
      const persist = async (mode) => {
        const typed = nums.value.trim();
        const short = typed.split(/[,;\n]/).map(s => s.replace(/\D/g, '')).filter(d => d.length > 0 && d.length < 10);
        if (mode && !typed) { say('Informe o número de teste, com DDD, e clique em Salvar números.', 'warn'); return; }
        if (mode && short.length) { say(`Falta o DDD em ${short.join(', ')}. Ex.: 11 98927-5868.`, 'warn'); return; }
        [sw, save].forEach(el => { el.disabled = true; });
        say('Salvando...');
        try {
          // Fresh read: only the test fields change, everything else in the assistant profile is written back as it is.
          const current = await Api.request('/api/crm/whatsapp/assistant-profile');
          const saved = await Api.request('/api/crm/whatsapp/assistant-profile', {
            method: 'PUT',
            body: JSON.stringify({
              enabled: !!current?.enabled,
              instructions: current?.instructions || '',
              settings: { ...(current?.settings || {}), aiTestMode: mode, aiTestNumbers: typed }
            })
          });
          const savedSettings = settingsOf(saved);
          const echoedMode = savedSettings.aiTestMode === true || savedSettings.AiTestMode === true;
          const echoedNumbers = savedSettings.aiTestNumbers || savedSettings.AiTestNumbers || typed;
          paint({ settings: { aiTestMode: echoedMode, aiTestNumbers: echoedNumbers } });
          if (echoedMode !== mode) {
            say('Não foi possível ligar.', 'error');
            return;
          }
          say('');
        } catch (err) {
          nums.value = typed;
          say(err.message || 'Não foi possível salvar.', 'error');
          try {
            const fresh = await Api.request('/api/crm/whatsapp/assistant-profile');
            const keep = nums.value;
            paint(fresh);
            if (!nums.value.trim() && keep) nums.value = keep;
          } catch (_) { sw.dataset.on = mode ? '0' : '1'; sw.disabled = false; }
        } finally { save.disabled = false; sw.disabled = false; }
      };
      sw.addEventListener('click', () => persist(sw.dataset.on !== '1'));
      save.addEventListener('click', () => persist(sw.dataset.on === '1'));
      return {
        async load() {
          try { paint(await Api.request('/api/crm/whatsapp/assistant-profile')); say(''); }
          catch (err) { say(err.status === 403 ? 'Seu perfil não pode ver esta configuração.' : `Não foi possível carregar: ${err.message}`, 'error'); }
        }
      };
    }
  };

  // Feature gates by plan (display-window effect): locked items stay visible with a lock and explain the benefit.
  const PlanGate = {
    // What each locked area is, why it matters, and the plan that unlocks it.
    COPY: {
      alerts: { plan: 'Pro', title: 'Central de Alertas', benefit: 'Veja numa tela só os clientes esperando atendente e os pedidos ainda não aceitos, e receba um aviso no WhatsApp do dono a cada pedido novo ou transbordo da IA.' },
      cash: { plan: 'Pro', title: 'Caixa Diário Operacional', benefit: 'Controle os recebimentos no balcão em tempo real, troque formas de pagamento e acompanhe os totais por Pix, Dinheiro e Cartão.' },
      pipeline: { plan: 'Pro', title: 'Funil de Vendas (Kanban)', benefit: 'Organize negociações em etapas, arraste cada oportunidade até o fechamento e acompanhe o valor que está em andamento.' },
      opportunities: { plan: 'Pro', title: 'Oportunidades Comerciais', benefit: 'Acompanhe propostas e negociações com valor, prazo e responsável, ligadas ao funil de vendas.' },
      forms: { plan: 'Pro', title: 'Formulários e Captação', benefit: 'Capture contatos pelo site e pelas redes direto no CRM, sem digitar nada.' },
      'lead-sources': { plan: 'Pro', title: 'Fontes de Leads', benefit: 'Descubra de onde vêm os clientes que mais compram.' },
      inbox: { plan: 'Pro', title: 'Caixa de Entrada', benefit: 'Todas as conversas dos canais num só lugar, com histórico por cliente.' },
      whatsapp: { plan: 'Pro', title: 'WhatsApp Corporativo', benefit: 'Gerencie o canal de WhatsApp da empresa direto pelo painel.' },
      email: { plan: 'Pro', title: 'E-mail Comercial', benefit: 'Envie e acompanhe e-mails comerciais sem sair do CRM.' },
      templates: { plan: 'Pro', title: 'Modelos de Mensagem', benefit: 'Respostas prontas para as perguntas mais comuns dos clientes.' },
      files: { plan: 'Pro', title: 'Documentos e Arquivos', benefit: 'Guarde contratos, receitas e anexos junto da ficha de cada cliente.' },
      'custom-fields': { plan: 'Pro', title: 'Campos e Tags', benefit: 'Adapte o cadastro ao seu negócio com campos e etiquetas próprios.' },
      reports: { plan: 'Pro', title: 'Métricas & Vendas (Calendário)', benefit: 'Navegue pelo calendário histórico (Hoje, Ontem ou qualquer dia do mês), acompanhe faturamento bruto, ticket médio, divisão entre produtos e serviços, frete arrecadado e exporte o fechamento.' },
      team: { plan: 'Enterprise', title: 'Multi-atendentes e Equipe', benefit: 'Convide atendentes, defina permissões por função e saiba quem fez o quê.' },
      automation: { plan: 'Enterprise', title: 'Automações Avançadas', benefit: 'Fluxos automáticos com n8n para lembretes, cobranças e pós-venda.' },
      executions: { plan: 'Enterprise', title: 'Histórico de Automações', benefit: 'Acompanhe cada execução dos seus fluxos automáticos.' },
      integrations: { plan: 'Enterprise', title: 'Integrações', benefit: 'Conecte o M2K às ferramentas que a sua empresa já usa.' },
      brandColors: { plan: 'Pro', title: 'Cores da Marca', benefit: 'Deixe a vitrine e o painel com as cores da sua empresa, com contraste ajustado automaticamente para ler bem.' }
    },
    copyFor(id) {
      return this.COPY[id] || { plan: 'Pro', title: 'Recurso de plano superior', benefit: 'Este recurso faz parte de um plano acima do seu.' };
    },
    modules() { return Number(AuthStore.activeTenant?.enabledModules ?? 0); },
    hasBrandColors() { return AuthStore.isPlatformAdmin || (this.modules() & 16384) === 16384; },
    benefitHtml(id) {
      const copy = this.copyFor(id);
      const demoPreview = id === 'reports' ? `
        <div class="rep-upgrade-preview" aria-label="Demonstração visual de métricas">
          <div class="rep-upgrade-kpis">
            <div class="rep-upgrade-kpi"><span>Faturamento do Dia</span><strong>R$ 4.850,00</strong></div>
            <div class="rep-upgrade-kpi"><span>Ticket Médio</span><strong>R$ 121,25</strong></div>
            <div class="rep-upgrade-kpi"><span>Pedidos / Serviços</span><strong>40 concluídos</strong></div>
            <div class="rep-upgrade-kpi"><span>Frete Arrecadado</span><strong>R$ 320,00</strong></div>
          </div>
          <div class="rep-upgrade-bars">
            <div class="rep-upgrade-bar-row"><span>⚡ Pix (58%)</span><div class="rep-method-bar"><div class="rep-method-fill is-pix" style="width:58%"></div></div></div>
            <div class="rep-upgrade-bar-row"><span>💳 Cartão (30%)</span><div class="rep-method-bar"><div class="rep-method-fill is-card" style="width:30%"></div></div></div>
            <div class="rep-upgrade-bar-row"><span>💵 Dinheiro (12%)</span><div class="rep-method-bar"><div class="rep-method-fill is-money" style="width:12%"></div></div></div>
          </div>
        </div>` : '';
      return `
        <div class="plan-upgrade">
          <div class="plan-upgrade-lock" aria-hidden="true">🔒</div>
          <h4>${escapeHtml(copy.title)}</h4>
          <p>${escapeHtml(copy.benefit)}</p>
          ${demoPreview}
          <p class="plan-upgrade-plan">Disponível no plano <strong>${escapeHtml(copy.plan)}</strong>${copy.plan === 'Pro' ? ' e no Enterprise' : ''}.</p>
          <p class="plan-upgrade-hint">Para liberar, peça o upgrade ao administrador da plataforma M2K.</p>
        </div>`;
    },
    openUpgrade(id) {
      const copy = this.copyFor(id);
      openModal(`Recurso do plano ${copy.plan}`, `${this.benefitHtml(id)}<div class="detail-actions"><button type="button" class="btn btn-emerald" id="planUpgradeClose">Entendi</button></div>`);
      document.getElementById('planUpgradeClose')?.addEventListener('click', closeModal);
    },
    // A locked section opened by URL gets the same explanation instead of a dead end.
    lockedCardHtml(id) {
      return `<div class="state-box plan-locked-state">${this.benefitHtml(id)}</div>`;
    },
    // Sidebar clicks on locked items (delegated once, survives sidebar repaints).
    bindSidebar(root) {
      if (!root || root.dataset.planGate === '1') return;
      root.dataset.planGate = '1';
      root.addEventListener('click', event => {
        const item = event.target.closest?.('[data-upgrade]');
        if (item) { event.preventDefault(); this.openUpgrade(item.dataset.upgrade); }
      });
    },
    // Profile modal: without the Pro plan the color pickers are read-only and say why.
    lockBrandColors(modal, form) {
      if (this.hasBrandColors() || !modal || !form) return;
      ['primaryColorHex', 'secondaryColorHex', 'catalogColorHex'].forEach(name => { if (form.elements[name]) form.elements[name].disabled = true; });
      ['#profileResetColors', '#profileSyncCatalogColor'].forEach(sel => { const b = modal.querySelector(sel); if (b) b.disabled = true; });
      const anchor = form.elements.primaryColorHex?.closest('.pf-colors, .profile-form-grid, div, label');
      if (anchor && !modal.querySelector('.plan-lock-note')) {
        const note = document.createElement('p');
        note.className = 'plan-lock-note';
        note.innerHTML = '🔒 As cores da marca fazem parte do plano Pro. <button type="button" class="btn-link" data-brand-benefit>Ver o benefício</button>';
        anchor.parentNode.insertBefore(note, anchor);
        note.querySelector('[data-brand-benefit]').addEventListener('click', () => this.openUpgrade('brandColors'));
      }
    }
  };

  // Merchant view of the month's WhatsApp consumption: progress bar, status colors, 80% / 100% banners and the request button.
  const WhatsAppUsage = {
    money(value) { return Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' }); },
    rate(value) { return Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', minimumFractionDigits: 2, maximumFractionDigits: 4 }); },
    // Markup of the card plus its banner. "p" keeps the ids unique when the hub drawer and the page are both open.
    html(p) {
      return `
        <div class="wu-banner" id="${p}UsageBanner" role="status" hidden></div>
        <section class="wu-card" id="${p}UsageCard" aria-label="Consumo de mensagens do WhatsApp" hidden></section>`;
    },
    bannerText(data) {
      if (data.channel !== 'meta') return '';
      if (data.level === 'warning') return 'Atenção: sua empresa utilizou 80% da franquia mensal de mensagens.';
      if (data.level === 'limit' || data.level === 'over') {
        return data.allowOverquota
          ? `Você atingiu o limite da franquia do plano. Mensagens adicionais serão tarifadas na faixa de excedente (${this.rate(data.tier2Rate)}/msg).`
          : 'Você atingiu o limite da franquia do plano. O envio automático está pausado; o atendimento manual continua normal.';
      }
      return '';
    },
    cardHtml(data) {
      if (data.channel !== 'meta') {
        return '<div class="wu-direct"><span class="wu-direct-icon" aria-hidden="true">📱</span><div><strong>Conexão direta via aparelho</strong><small>Sem cobrança de cota por mensagem</small></div></div>';
      }
      const pct = Math.max(0, Number(data.percentage) || 0);
      const next = data.allowOverquota
        ? `Próxima faixa: ${this.rate(data.tier2Rate)}/msg`
        : 'Ao atingir o limite, o envio automático pausa e o atendimento manual continua';
      return `
        <header class="wu-head"><strong>Mensagens de ${escapeHtml(data.period)}</strong><span class="wu-pct is-${attr(data.level)}">${pct}%</span></header>
        <div class="wu-bar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${Math.min(100, pct)}" aria-label="Franquia usada">
          <i class="is-${attr(data.level)}" style="width:${Math.min(100, pct)}%"></i>
        </div>
        <p class="wu-detail">${Number(data.usedCount).toLocaleString('pt-BR')} de ${Number(data.tier1Limit).toLocaleString('pt-BR')} mensagens da franquia (${this.rate(data.tier1Rate)}/msg). ${escapeHtml(next)}.</p>
        <dl class="wu-cost">
          <div><dt>Custo de API no mês</dt><dd>${this.money(data.totalCost)}</dd></div>
          ${Number(data.tier2Cost) > 0 ? `<div><dt>Excedente (faixa 2)</dt><dd>${this.money(data.tier2Cost)}</dd></div>` : ''}
        </dl>
        <button type="button" class="btn btn-secondary wu-request" data-usage-request>Solicitar aumento de franquia</button>`;
    },
    requestText(data) {
      const company = AuthStore.activeTenant?.name || 'minha empresa';
      return `Olá! Aqui é da ${company}. Usamos ${data.usedCount} de ${data.tier1Limit} mensagens da franquia de WhatsApp de ${data.period}. Quero solicitar o aumento da franquia.`;
    },
    paint(root, p, data) {
      const card = root.querySelector(`#${p}UsageCard`);
      const banner = root.querySelector(`#${p}UsageBanner`);
      if (!card || !banner) return;
      card.hidden = false;
      card.className = `wu-card is-${data.channel === 'meta' ? data.level : 'direct'}`;
      card.innerHTML = this.cardHtml(data);
      const text = this.bannerText(data);
      banner.hidden = !text;
      banner.textContent = text;
      banner.className = `wu-banner is-${data.level}`;
      card.querySelector('[data-usage-request]')?.addEventListener('click', async () => {
        const message = this.requestText(data);
        if (data.ownerWhatsApp) { window.open(`https://wa.me/${data.ownerWhatsApp}?text=${encodeURIComponent(message)}`, '_blank', 'noopener,noreferrer'); return; }
        try { await navigator.clipboard.writeText(message); toast('O contato do suporte ainda não foi configurado. A mensagem de pedido foi copiada.'); }
        catch (_) { toast('O contato do suporte ainda não foi configurado.', 'error'); }
      });
    },
    bind(root, p) {
      return {
        load: async () => {
          try { this.paint(root, p, await Api.request('/api/crm/whatsapp/usage')); }
          catch (_) { /* no permission or offline: the card simply stays hidden */ }
        }
      };
    },
    // The /app/whatsapp page renders its own markup; the slot is filled right after it exists.
    mountOnPage(container) {
      setTimeout(() => {
        const slot = container.querySelector('#inboxUsageSlot');
        if (!slot) return;
        slot.innerHTML = this.html('inbox');
        this.bind(slot, 'inbox').load();
      }, 0);
    }
  };

  // SuperAdmin month-end closing: what each active company owes for its Meta messages in one month.
  const openBillingModal = () => {
    const money = value => Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
    const today = new Date();
    const current = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}`;
    openModal('Fechamento Mensal de Cotas', `
      <div class="bill">
        <div class="bill-bar">
          <label>Mês de referência<input type="month" id="billMonth" class="form-control" value="${current}"></label>
          <button type="button" class="btn btn-secondary" id="billReload">Atualizar</button>
          <button type="button" class="btn btn-secondary" id="billCopy" disabled>Copiar resumo</button>
          <button type="button" class="btn btn-emerald" id="billCsv" disabled>Exportar CSV</button>
        </div>
        <p class="bill-status" id="billStatus" role="status" aria-live="polite"></p>
        <div class="bill-table-wrap" id="billTable"></div>
      </div>`);
    const table = document.getElementById('billTable');
    const status = document.getElementById('billStatus');
    let summary = null;

    const lines = () => [
      `Fechamento de mensagens WhatsApp (Meta) — ${summary.period}`,
      ...summary.rows.filter(r => r.total > 0 || r.messages > 0).map(r => `${r.name} (${r.channel === 'meta' ? 'Meta' : 'QR code'}): ${r.messages} msgs — faixa 1 ${money(r.tier1Cost)} + faixa 2 ${money(r.tier2Cost)} = ${money(r.total)}`),
      `TOTAL A FATURAR: ${money(summary.totals.total)} (${summary.totals.messages} mensagens)`
    ];
    const csvCell = value => `"${String(value).replace(/"/g, '""')}"`;
    const csv = () => ['Empresa;Canal;Mensagens;Faixa 1 (msgs);Faixa 2 (msgs);Custo faixa 1;Custo faixa 2;Total a cobrar',
      ...summary.rows.map(r => [csvCell(r.name), r.channel, r.messages, r.tier1Count, r.tier2Count, r.tier1Cost.toFixed(2).replace('.', ','), r.tier2Cost.toFixed(2).replace('.', ','), r.total.toFixed(2).replace('.', ',')].join(';')),
      ['"TOTAL"', '', summary.totals.messages, '', '', summary.totals.tier1Cost.toFixed(2).replace('.', ','), summary.totals.tier2Cost.toFixed(2).replace('.', ','), summary.totals.total.toFixed(2).replace('.', ',')].join(';')].join('\r\n');

    const paint = () => {
      const t = summary.totals;
      table.innerHTML = `
        <table class="bill-table">
          <thead><tr><th>Empresa</th><th>Canal</th><th class="num">Mensagens</th><th class="num">Faixa 1</th><th class="num">Faixa 2</th><th class="num">Total a cobrar</th></tr></thead>
          <tbody>${summary.rows.map(r => `
            <tr><td><strong>${escapeHtml(r.name)}</strong><small>${escapeHtml(r.slug)}</small></td><td>${r.channel === 'meta' ? 'Meta' : 'QR code'}</td>
              <td class="num">${r.messages.toLocaleString('pt-BR')}</td><td class="num">${money(r.tier1Cost)}</td><td class="num">${money(r.tier2Cost)}</td><td class="num"><b>${money(r.total)}</b></td></tr>`).join('')}</tbody>
          <tfoot><tr><td colspan="2">Total da plataforma · ${t.tenants} empresas</td><td class="num">${t.messages.toLocaleString('pt-BR')}</td><td class="num">${money(t.tier1Cost)}</td><td class="num">${money(t.tier2Cost)}</td><td class="num"><b>${money(t.total)}</b></td></tr></tfoot>
        </table>`;
      document.getElementById('billCopy').disabled = false;
      document.getElementById('billCsv').disabled = false;
    };

    const load = async () => {
      const period = document.getElementById('billMonth').value;
      if (!/^\d{4}-\d{2}$/.test(period)) { status.textContent = 'Escolha o mês de referência.'; return; }
      status.textContent = 'Carregando...';
      table.innerHTML = '';
      try {
        summary = await Api.request(`/api/admin/messaging/billing-summary?period=${encodeURIComponent(period)}`);
        status.textContent = summary.rows.length ? '' : 'Nenhuma empresa ativa neste período.';
        paint();
      } catch (err) { status.textContent = err.message || 'Não foi possível carregar o fechamento.'; }
    };
    document.getElementById('billReload').addEventListener('click', load);
    document.getElementById('billMonth').addEventListener('change', load);
    document.getElementById('billCopy').addEventListener('click', async () => {
      try { await navigator.clipboard.writeText(lines().join('\n')); toast('Resumo copiado para a área de transferência.'); }
      catch (_) { toast('Não foi possível copiar. Use o CSV.', 'error'); }
    });
    document.getElementById('billCsv').addEventListener('click', () => {
      const blob = new Blob(['﻿' + csv()], { type: 'text/csv;charset=utf-8' });
      const link = document.createElement('a');
      link.href = URL.createObjectURL(blob);
      link.download = `fechamento-whatsapp-${summary.period}.csv`;
      document.body.appendChild(link);
      link.click();
      link.remove();
      setTimeout(() => URL.revokeObjectURL(link.href), 1000);
    });
    load();
  };

  // SuperAdmin: WhatsApp channel, Meta price policy, monthly consumption and the on-demand USD/BRL quote.
  const openMessagingModal = tenant => {
    const brl = value => Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
    const rate = value => Number(value || 0).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 4 });
    const num = value => { const n = Number(String(value ?? '').replace(',', '.')); return Number.isFinite(n) ? n : NaN; };
    const webhookUrl = `${window.location.origin}/api/public/webhooks/whatsapp`;
    openModal(`Mensageria & cotas · ${tenant.name}`, '<div id="msgBody"><span class="spinner"></span></div>');
    const body = document.getElementById('msgBody');
    let quote = null;

    const paint = data => {
      const u = data.usage;
      const pct = u.tier1Limit > 0 ? Math.min(100, Math.round((u.used / u.tier1Limit) * 100)) : 100;
      body.innerHTML = `
        <form class="msg-form" id="msgForm" novalidate>
          <div class="msg-grid">
            <label>Canal ativo do WhatsApp
              <select name="channel" class="form-control">
                <option value="evolution" ${data.channel === 'evolution' ? 'selected' : ''}>QR code (Evolution + n8n)</option>
                <option value="meta" ${data.channel === 'meta' ? 'selected' : ''}>API oficial da Meta (Cloud API)</option>
              </select>
            </label>
            <label>Phone Number ID (Meta)
              <input name="metaPhoneNumberId" class="form-control" inputmode="numeric" maxlength="40" placeholder="Ex.: 109876543210987" value="${attr(data.metaPhoneNumberId || '')}">
            </label>
            <label>Franquia da faixa 1 (mensagens/mês)
              <input name="tier1Limit" class="form-control" inputmode="numeric" value="${attr(String(data.tier1Limit))}">
            </label>
            <label>Tarifa da faixa 1 (R$ por mensagem)
              <input name="tier1Rate" class="form-control" inputmode="decimal" value="${attr(rate(data.tier1Rate))}">
            </label>
            <label>Tarifa da faixa 2 (R$ por mensagem)
              <input name="tier2Rate" class="form-control" inputmode="decimal" value="${attr(rate(data.tier2Rate))}">
            </label>
            <label class="msg-check"><input type="checkbox" name="allowOverquota" ${data.allowOverquota === false ? '' : 'checked'}><span>Permitir envio acima da franquia (cobra a tarifa da faixa 2). Desmarcado, o envio automático pausa no limite e o atendimento manual continua.</span></label>
          </div>

          <section class="msg-usage" aria-label="Consumo do mês">
            <header><strong>Consumo de ${escapeHtml(data.period)}</strong><span>${u.used.toLocaleString('pt-BR')} de ${u.tier1Limit.toLocaleString('pt-BR')} na faixa 1</span></header>
            <div class="msg-bar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${pct}"><i class="${u.tier2Count > 0 ? 'is-over' : ''}" style="width:${pct}%"></i></div>
            <dl>
              <div><dt>Faixa 1</dt><dd>${u.tier1Count.toLocaleString('pt-BR')} × ${brl(u.tier1Rate)} = <b>${brl(u.tier1Cost)}</b></dd></div>
              <div><dt>Faixa 2</dt><dd>${u.tier2Count.toLocaleString('pt-BR')} × ${brl(u.tier2Rate)} = <b>${brl(u.tier2Cost)}</b></dd></div>
              <div><dt>Total do mês</dt><dd><b>${brl(u.total)}</b></dd></div>
            </dl>
          </section>

          <section class="msg-fx" aria-label="Câmbio">
            <div class="msg-fx-row">
              <button type="button" class="btn btn-secondary" id="msgFxBtn">Consultar câmbio USD/BRL</button>
              <span id="msgFxQuote" class="msg-fx-quote" role="status">Nenhuma cotação consultada.</span>
            </div>
            <div class="msg-fx-row" id="msgFxConv" hidden>
              <label>Tarifa da Meta (US$ por mensagem)<input id="msgFxUsd" class="form-control" inputmode="decimal" placeholder="Ex.: 0,0625"></label>
              <span id="msgFxBrl" class="msg-fx-result"></span>
              <button type="button" class="btn btn-secondary" data-fx-fill="tier1Rate">Usar na faixa 1</button>
              <button type="button" class="btn btn-secondary" data-fx-fill="tier2Rate">Usar na faixa 2</button>
            </div>
          </section>

          <section class="msg-webhook" aria-label="Webhook da Meta">
            <small>URL do webhook para cadastrar no painel da Meta</small>
            <div class="company-link"><input class="form-control" id="msgWebhook" readonly value="${attr(webhookUrl)}"><button type="button" class="btn btn-secondary" id="msgWebhookCopy">Copiar</button></div>
          </section>

          <p class="msg-status" id="msgStatus" role="status" aria-live="polite"></p>
          <div class="detail-actions"><button type="submit" class="btn btn-emerald" id="msgSave">Salvar</button></div>
        </form>`;

      const form = body.querySelector('#msgForm');
      const status = body.querySelector('#msgStatus');
      const say = (text, kind = '') => { status.textContent = text; status.dataset.kind = kind; };

      body.querySelector('#msgWebhookCopy').addEventListener('click', async () => {
        try { await navigator.clipboard.writeText(webhookUrl); toast('URL do webhook copiada.'); }
        catch (_) { body.querySelector('#msgWebhook').select(); toast('Selecione e copie a URL (Ctrl+C).'); }
      });

      const convert = () => {
        const usd = num(body.querySelector('#msgFxUsd').value);
        const out = body.querySelector('#msgFxBrl');
        if (!quote || !Number.isFinite(usd) || usd <= 0) { out.textContent = ''; out.dataset.value = ''; return; }
        const value = usd * quote.bid;
        out.dataset.value = value.toFixed(4);
        out.textContent = `≈ ${value.toLocaleString('pt-BR', { minimumFractionDigits: 4, maximumFractionDigits: 4 })} R$ por mensagem`;
      };
      body.querySelector('#msgFxBtn').addEventListener('click', async event => {
        const btn = event.currentTarget;
        btn.disabled = true;
        try {
          quote = await Api.request('/api/admin/fx/usd-brl');
          body.querySelector('#msgFxQuote').textContent = `US$ 1 = R$ ${Number(quote.bid).toLocaleString('pt-BR', { minimumFractionDigits: 4 })} (compra) · ${new Date(quote.quotedAt).toLocaleString('pt-BR')} · ${quote.source}`;
          body.querySelector('#msgFxConv').hidden = false;
          convert();
        } catch (err) { body.querySelector('#msgFxQuote').textContent = err.message || 'Não foi possível consultar o câmbio agora.'; }
        finally { btn.disabled = false; }
      });
      body.querySelector('#msgFxUsd').addEventListener('input', convert);
      body.querySelectorAll('[data-fx-fill]').forEach(btn => btn.addEventListener('click', () => {
        const value = body.querySelector('#msgFxBrl').dataset.value;
        if (!value) { say('Informe a tarifa em dólar para converter.', 'error'); return; }
        form.elements[btn.dataset.fxFill].value = String(Number(value).toFixed(4)).replace('.', ',');
        say('Valor convertido aplicado. Confira e clique em Salvar.', 'ok');
      }));

      form.addEventListener('submit', async submitEvent => {
        submitEvent.preventDefault();
        const payload = {
          channel: form.elements.channel.value,
          metaPhoneNumberId: form.elements.metaPhoneNumberId.value.trim() || null,
          tier1Limit: Math.trunc(num(form.elements.tier1Limit.value)),
          tier1Rate: num(form.elements.tier1Rate.value),
          tier2Rate: num(form.elements.tier2Rate.value),
          allowOverquota: form.elements.allowOverquota.checked
        };
        if (![payload.tier1Limit, payload.tier1Rate, payload.tier2Rate].every(Number.isFinite)) { say('Use apenas números na franquia e nas tarifas.', 'error'); return; }
        const save = body.querySelector('#msgSave');
        save.disabled = true; say('Salvando...');
        try {
          const saved = await Api.request(`/api/admin/tenants/${encodeURIComponent(tenant.id)}/messaging`, { method: 'PUT', body: JSON.stringify(payload) });
          toast('Mensageria e cotas salvas.');
          paint(saved);
          body.querySelector('#msgStatus').textContent = 'Salvo.';
        } catch (err) { say(err.message || 'Não foi possível salvar.', 'error'); save.disabled = false; }
      });
    };

    Api.request(`/api/admin/tenants/${encodeURIComponent(tenant.id)}/messaging`)
      .then(paint)
      .catch(err => { body.innerHTML = `<p class="error-text">${escapeHtml(err.message || 'Não foi possível carregar.')}</p>`; });
  };

  const Views = {
    // -----------------------------------------------------------------------
    // LOGIN VIEW
    // -----------------------------------------------------------------------
    renderLogin(container) {
      container.innerHTML = `
        <div class="auth-page">
          <div class="auth-card">
            <div class="auth-header">
              <div class="brand-symbol">
                <svg width="24" height="24" viewBox="0 0 24 24" fill="none">
                  <rect x="3" y="3" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-400);fill:color-mix(in srgb,var(--brand-400) 10%,transparent)"/>
                  <rect x="14" y="3" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-primary)"/>
                  <rect x="3" y="14" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-primary)"/>
                  <rect x="14" y="14" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-400);fill:color-mix(in srgb,var(--brand-400) 10%,transparent)"/>
                </svg>
              </div>
              <h2>Acessar o Matrix OS</h2>
              <p>Autenticação corporativa segura e multi-tenant</p>
            </div>

            <div id="loginAlertBox"></div>

            <form id="loginForm" class="auth-form" novalidate>
              <div class="form-group" id="emailGroup">
                <label for="loginEmail">E-mail Profissional</label>
                <input type="email" id="loginEmail" class="form-control" placeholder="dr.alpha@clinica.com" required autocomplete="email" />
                <span class="form-error-msg">Informe um e-mail válido.</span>
              </div>

              <div class="form-group" id="passwordGroup">
                <label for="loginPassword">Senha de Acesso</label>
                <div class="password-input-wrapper">
                  <input type="password" id="loginPassword" class="form-control" placeholder="••••••••" required autocomplete="current-password" />
                  <button type="button" id="togglePasswordBtn" class="password-toggle-btn" aria-label="Mostrar senha" aria-pressed="false" title="Mostrar senha" tabindex="0">
                    <svg class="eye-icon eye-show" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" width="18" height="18">
                      <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path>
                      <circle cx="12" cy="12" r="3"></circle>
                    </svg>
                    <svg class="eye-icon eye-hide" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" width="18" height="18" style="display:none;">
                      <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"></path>
                      <line x1="1" y1="1" x2="23" y2="23"></line>
                    </svg>
                  </button>
                </div>
                <span class="form-error-msg">A senha é obrigatória.</span>
              </div>

              <div style="display:flex; justify-content:space-between; align-items:center; font-size:0.82rem; margin-top:-6px;">
                <label style="display:flex; align-items:center; gap:6px; color:var(--titanium-400); cursor:pointer;">
                  <input type="checkbox" id="rememberMe" checked style="accent-color:var(--emerald-500);" /> Lembrar sessão
                </label>
                <a href="#contato" style="color:var(--titanium-400); text-decoration:none;" onclick="alert('Entre em contato com o administrador do seu sistema.')">Esqueceu?</a>
              </div>

              <button type="submit" id="loginSubmitBtn" class="btn btn-emerald btn-block" style="margin-top:8px;">
                <span>Entrar no Sistema</span>
              </button>
            </form>

            <div class="auth-card-footer">
              Acesso restrito a contas provisionadas pelo administrador da plataforma.
              <div style="margin-top: 12px;">
                <a href="/" data-link style="color:var(--titanium-500); font-size:0.8rem;">← Voltar para a Apresentação</a>
              </div>
            </div>
          </div>
        </div>
      `;

      // Check query params for alerts
      const params = new URLSearchParams(window.location.search);
      const alertBox = document.getElementById('loginAlertBox');
      if (params.get('reason') === 'session_expired') {
        alertBox.innerHTML = `
          <div class="auth-alert auth-alert-warning">
            <span>Sua sessão expirou ou foi encerrada. Faça login novamente para continuar.</span>
          </div>
        `;
      }

      // Bind Login Form Submission
      const form = document.getElementById('loginForm');
      const emailInput = document.getElementById('loginEmail');
      const passwordInput = document.getElementById('loginPassword');
      const submitBtn = document.getElementById('loginSubmitBtn');
      const rememberCheckbox = document.getElementById('rememberMe');
      const togglePasswordBtn = document.getElementById('togglePasswordBtn');

      if (togglePasswordBtn && passwordInput) {
        togglePasswordBtn.addEventListener('click', (e) => {
          e.preventDefault();
          const isPassword = passwordInput.type === 'password';
          passwordInput.type = isPassword ? 'text' : 'password';

          togglePasswordBtn.setAttribute('aria-label', isPassword ? 'Ocultar senha' : 'Mostrar senha');
          togglePasswordBtn.setAttribute('title', isPassword ? 'Ocultar senha' : 'Mostrar senha');
          togglePasswordBtn.setAttribute('aria-pressed', isPassword ? 'true' : 'false');

          const eyeShow = togglePasswordBtn.querySelector('.eye-show');
          const eyeHide = togglePasswordBtn.querySelector('.eye-hide');
          if (eyeShow && eyeHide) {
            eyeShow.style.display = isPassword ? 'none' : 'block';
            eyeHide.style.display = isPassword ? 'block' : 'none';
          }
          passwordInput.focus();
        });
      }

      form.addEventListener('submit', async (e) => {
        e.preventDefault();

        // Basic form validation
        let valid = true;
        const email = emailInput.value.trim();
        const password = passwordInput.value;

        if (!email || !email.includes('@')) {
          document.getElementById('emailGroup').classList.add('has-error');
          valid = false;
        } else {
          document.getElementById('emailGroup').classList.remove('has-error');
        }

        if (!password) {
          document.getElementById('passwordGroup').classList.add('has-error');
          valid = false;
        } else {
          document.getElementById('passwordGroup').classList.remove('has-error');
        }

        if (!valid) return;

        // UI Loading State & Prevent duplicate submit
        submitBtn.disabled = true;
        const originalBtnHtml = submitBtn.innerHTML;
        submitBtn.innerHTML = `<span class="spinner"></span><span>Autenticando...</span>`;
        alertBox.innerHTML = '';

        try {
          const response = await Api.auth.login(email, password);
          AuthStore.setSession(response, rememberCheckbox.checked);

          // Success - Redirect to /admin if PlatformAdmin, else /app or returnUrl
          const defaultUrl = AuthStore.isPlatformAdmin ? '/admin' : '/app/orders';
          const returnUrl = params.get('returnUrl') ? decodeURIComponent(params.get('returnUrl')) : defaultUrl;
          Router.navigate(returnUrl);
        } catch (err) {
          submitBtn.disabled = false;
          submitBtn.innerHTML = originalBtnHtml;

          // Safe user-facing error representation
          let displayMsg = 'Credenciais inválidas. Verifique seu e-mail e senha.';
          if (err.status === 400 && err.data?.message) {
            displayMsg = err.data.message;
          } else if (err.status === 403) {
            displayMsg = 'Conta suspensa ou sem acesso disponível. Contate o suporte.';
          } else if (err.status === 0) {
            displayMsg = 'Não foi possível conectar ao servidor. Verifique sua conexão.';
          }

          alertBox.innerHTML = `
            <div class="auth-alert auth-alert-error">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" style="flex-shrink:0; margin-top:2px;"><circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="12"/><line x1="12" y1="16" x2="12.01" y2="16"/></svg>
              <span>${displayMsg}</span>
            </div>
          `;
        }
      });
    },

    // -----------------------------------------------------------------------
    // SUPERADMIN EXCLUSIVE PORTAL: TENANTS, WHITE-LABEL BRANDING & MASTER SECURITY
    // -----------------------------------------------------------------------
    async renderAdminPortal(container) {
      if (!AuthStore.isPlatformAdmin) {
        container.innerHTML = `
          <div class="auth-page">
            <div class="auth-card" style="text-align:center;">
              <h2 style="color:var(--brand-primary); margin-bottom:12px;">Acesso Restrito</h2>
              <p style="color:var(--titanium-300); margin-bottom:24px;">Esta área é de uso exclusivo do SuperAdmin da VPS.</p>
              <a href="/login" data-link class="btn btn-emerald">Ir para o Login</a>
            </div>
          </div>`;
        return;
      }

      Branding.resetPlatform();

      const adminEmail = escapeHtml(AuthStore.user?.email || 'admin@m2kmatrix.com');
      const adminInitial = escapeHtml((AuthStore.user?.email || 'A').charAt(0).toUpperCase());

      container.innerHTML = `
        <div class="crm-layout admin-shell">
          <div class="crm-sidebar-backdrop" id="adminSidebarBackdrop"></div>
          <aside class="crm-sidebar" id="adminSidebar">
            <div class="crm-sidebar-header">
              <div class="brand-logo">
                <div class="brand-symbol" style="width:32px; height:32px;">
                  <svg width="18" height="18" viewBox="0 0 24 24" fill="none">
                    <rect x="3" y="3" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-400);fill:color-mix(in srgb,var(--brand-400) 10%,transparent)"/>
                    <rect x="14" y="3" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-primary)"/>
                    <rect x="3" y="14" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-primary)"/>
                    <rect x="14" y="14" width="7" height="7" rx="1.5" stroke-width="1.8" style="stroke:var(--brand-400);fill:color-mix(in srgb,var(--brand-400) 10%,transparent)"/>
                  </svg>
                </div>
                <div class="brand-name" style="font-size:1.15rem;">M2K <span class="brand-badge">ADMIN</span></div>
              </div>
            </div>
            <nav class="crm-sidebar-nav" role="tablist" aria-label="Módulos do SuperAdmin">
              <button type="button" role="tab" class="crm-nav-item active" data-admin-tab="tenants" aria-selected="true" aria-controls="adminPanelTenants"><span>Clientes</span></button>
              <button type="button" role="tab" class="crm-nav-item" data-admin-tab="security" aria-selected="false" aria-controls="adminPanelSecurity"><span>Segurança Master</span></button>
            </nav>
            <div class="crm-sidebar-footer">
              <div class="user-profile-badge">
                <div class="user-avatar">${adminInitial}</div>
                <div class="user-meta">
                  <div class="user-name" title="${adminEmail}">${adminEmail}</div>
                  <div class="user-tenant">PlatformAdmin</div>
                </div>
                <button type="button" id="adminPortalLogoutBtn" class="btn-icon" title="Encerrar Sessão (Logout)" aria-label="Encerrar sessão">
                  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><polyline points="16 17 21 12 16 7"/><line x1="21" y1="12" x2="9" y2="12"/></svg>
                </button>
              </div>
            </div>
          </aside>

          <div class="crm-main">
            <header class="crm-topbar">
              <div class="crm-topbar-left">
                <button type="button" class="btn-icon sidebar-toggle-btn" id="adminSidebarToggle" aria-label="Abrir menu" aria-controls="adminSidebar">
                  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="3" y1="12" x2="21" y2="12"/><line x1="3" y1="6" x2="21" y2="6"/><line x1="3" y1="18" x2="21" y2="18"/></svg>
                </button>
                <h1 class="crm-page-title" id="adminHeaderTitle">Clientes</h1>
              </div>
              <div class="crm-topbar-right">
                <span class="admin-api-status" id="adminApiStatus">API · verificando</span>
                <button type="button" class="btn btn-secondary" id="adminBillingBtn">Fechamento Mensal de Cotas</button>
                <button type="button" class="btn btn-emerald" id="adminOpenDrawer">+ Novo Cliente</button>
              </div>
            </header>

            <main class="crm-content admin-portal-content">
            <div data-admin-panel="tenants">
            <section class="admin-kpi-grid" aria-label="Métricas da plataforma">
              <article class="admin-kpi"><span>Clientes ativos</span><strong id="adminMetricActive">—</strong><small>Contas em operação</small></article>
              <article class="admin-kpi"><span>Total de contas</span><strong id="adminMetricTotal">—</strong><small id="adminMetricSuspended">— suspensas</small></article>
            </section>
            <section class="data-card" id="adminPanelTenants" role="tabpanel">
              <div class="data-card-header"><div><span class="admin-eyebrow">CLIENTES</span><h3>Gestão de clientes</h3><p>Encontre clientes e acompanhe seu status.</p></div></div>
              <div class="admin-table-tools"><input id="adminTenantSearch" class="form-control" type="search" placeholder="Buscar por empresa, slug ou e-mail" aria-label="Buscar tenants">
                <select id="adminTenantFilter" class="form-control" aria-label="Filtrar por status"><option value="all">Todos os status</option><option value="active">Ativos</option><option value="suspended">Suspensos</option></select></div>
              <div id="adminTenantsList" class="admin-tenant-compact-list" aria-live="polite"><p class="admin-list-empty">Carregando clientes...</p></div>
            </section>
            </div>
            <!-- SEÇÃO 1: SEGURANÇA MASTER (OTP) -->
            <section class="data-card admin-password-card" id="adminPanelSecurity" data-admin-panel="security" role="tabpanel" hidden>
              <div class="data-card-header">
                <div>
                  <h3 id="adminPasswordTitle">Segurança da Conta Master</h3>
                  <p>Altere a senha padrão do SuperAdmin antes de publicar o sistema na VPS.</p>
                </div>
                <span class="crm-nav-badge badge-real">Protegido por OTP</span>
              </div>
              <div class="admin-password-body">
                <p>O código de segurança será gerado e enviado para <strong>${adminEmail}</strong> (visível também nos logs da VPS em desenvolvimento). Validade de 10 minutos e até 3 tentativas.</p>
                <button type="button" class="btn btn-emerald" id="adminRequestOtp">Solicitar código de 6 dígitos</button>
                <p id="adminOtpStatus" role="status" aria-live="polite" style="font-weight:600;"></p>
                <form id="adminChangePasswordForm" class="admin-password-form" hidden>
                  <label>Código de Verificação (6 dígitos)
                    <input class="form-control admin-otp-input" name="code" inputmode="numeric" autocomplete="one-time-code" pattern="[0-9]{6}" maxlength="6" placeholder="000000" required>
                  </label>
                  <label>Nova Senha Master
                    <input class="form-control" name="newPassword" type="password" autocomplete="new-password" minlength="12" placeholder="Mínimo 12 caracteres" required>
                  </label>
                  <small id="adminPasswordRequirements" style="color:var(--titanium-400);">Mínimo 12 caracteres, com maiúscula, minúscula, número e símbolo.</small>
                  <button class="btn btn-emerald" type="submit">Confirmar alteração de senha</button>
                </form>
              </div>
            </section>

            <!-- SEÇÃO 2: NOVO TENANT -->
            <aside class="admin-modal-drawer" id="adminCreateDrawer" role="dialog" aria-modal="true" aria-labelledby="adminCreateTitle" hidden>
              <div class="admin-drawer-backdrop" data-close-drawer></div><div class="admin-drawer-panel">
              <div class="data-card-header">
                <div>
                  <span class="admin-eyebrow">NOVO WORKSPACE</span>
                  <h3 id="adminCreateTitle">Provisionar cliente</h3>
                  <p>Defina o responsável, a identidade visual e o tema inicial do CRM.</p>
                </div>
                <button type="button" class="btn btn-secondary" data-close-drawer aria-label="Fechar painel">Fechar</button>
              </div>
              <form id="newTenantForm" class="entity-form" style="padding:22px;" novalidate>
                <label>Nome da Empresa / Clínica<input name="companyName" class="form-control" placeholder="Ex: Clínica Alpha" required maxlength="200" /></label>
                <label>Nome do Responsável<input name="ownerDisplayName" class="form-control" placeholder="Ex: Dr. Roberto Mendes" required maxlength="200" /></label>
                <label>E-mail do Responsável<input name="ownerEmail" type="email" class="form-control" placeholder="roberto@clinicaalpha.com" required maxlength="256" autocomplete="off" /></label>
                <label>Senha Inicial (mín. 12 caracteres)<input name="ownerPassword" type="password" class="form-control" placeholder="Senha123456!" required minlength="12" autocomplete="new-password" /></label>
                <label>Cor Primária da Marca
                  <input name="primaryColorHex" type="color" value="${Branding.currentPrimary()}" class="form-control" style="height:42px; cursor:pointer;" />
                </label>
                <label>Cor Secundária da Marca
                  <input name="secondaryColorHex" type="color" value="${Branding.currentSecondary()}" class="form-control" style="height:42px; cursor:pointer;" />
                </label>
                <label>Tema do CRM
                  <select name="themeMode" class="form-control"><option value="dark">Escuro</option><option value="light">Claro</option></select>
                </label>
                <div class="form-span" style="margin-top:8px;">
                  <button type="submit" class="btn btn-emerald">Criar e Provisionar Tenant</button>
                </div>
              </form>
              </div>
            </aside>

            <aside class="admin-modal-drawer admin-plan-dialog" id="adminPlanDialog" role="dialog" aria-modal="true" aria-labelledby="adminPlanTitle" hidden>
              <div class="admin-drawer-backdrop" data-close-plan></div>
              <div class="admin-drawer-panel">
                <div class="data-card-header"><div><span class="admin-eyebrow">PLANO COMERCIAL</span><h3 id="adminPlanTitle">Alterar plano</h3><p id="adminPlanTenantName"></p></div>
                  <button type="button" class="btn btn-secondary" data-close-plan aria-label="Fechar painel de plano">Fechar</button></div>
                <form id="adminPlanForm" class="admin-plan-form">
                  <label>Plano do cliente
                    <select name="plan" class="form-control">${SELLABLE_PLANS.map(tier => `<option value="${tier.value}">${tier.label}</option>`).join('')}</select>
                  </label>
                  <fieldset id="adminCustomModules" hidden><legend>Módulos do plano Custom</legend>
                    <div class="admin-module-grid">${PLAN_MODULES.map(module => `<label><input type="checkbox" name="module" value="${module.bit}"><span>${module.label}</span></label>`).join('')}</div>
                  </fieldset>
                  <p class="admin-plan-hint">Todo plano inclui IA 24h e a vitrine. Boas-vindas personalizada, tom da IA e alertas no WhatsApp do gestor entram no Pro e no Avançado. O Básico usa o atendimento padrão, sem esses alertas.</p>
                  <p id="adminPlanStatus" role="status" aria-live="polite"></p>
                  <button type="submit" class="btn btn-emerald">Salvar Plano</button>
                </form>
              </div>
            </aside>

            </main>
          </div>
        </div>`;

      // Bind Logout
      container.querySelector('#adminPortalLogoutBtn').addEventListener('click', async () => {
        const confirmed = await confirmModal({
          title: 'Encerrar Sessão SuperAdmin',
          message: 'Deseja realmente sair do console operacional da VPS?',
          confirmText: 'Sair da Conta',
          cancelText: 'Cancelar',
          isDestructive: true
        });
        if (confirmed) {
          await Api.auth.logout();
          Router.navigate('/login');
        }
      });

      const drawer = container.querySelector('#adminCreateDrawer');
      const closeDrawer = () => { drawer.hidden = true; document.body.style.overflow = ''; };
      container.querySelector('#adminBillingBtn').addEventListener('click', () => openBillingModal());
      container.querySelector('#adminOpenDrawer').addEventListener('click', () => {
        drawer.hidden = false;
        document.body.style.overflow = 'hidden';
        drawer.querySelector('input[name="companyName"]').focus();
      });
      drawer.querySelectorAll('[data-close-drawer]').forEach(button => button.addEventListener('click', closeDrawer));
      const onDrawerKeydown = event => {
        if (drawer.hidden) return;
        if (event.key === 'Escape') { closeDrawer(); container.querySelector('#adminOpenDrawer').focus(); return; }
        if (event.key !== 'Tab') return;
        const controls = [...drawer.querySelectorAll('button, input, select')].filter(el => !el.disabled);
        const first = controls[0], last = controls[controls.length - 1];
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
      };
      container.addEventListener('keydown', onDrawerKeydown);

      const adminSidebar = container.querySelector('#adminSidebar');
      const adminBackdrop = container.querySelector('#adminSidebarBackdrop');
      const toggleAdminSidebar = open => {
        const isOpen = open !== undefined ? open : !adminSidebar.classList.contains('open');
        adminSidebar.classList.toggle('open', isOpen);
        adminBackdrop.classList.toggle('open', isOpen);
      };
      container.querySelector('#adminSidebarToggle').addEventListener('click', () => toggleAdminSidebar());
      adminBackdrop.addEventListener('click', () => toggleAdminSidebar(false));
      const ADMIN_TAB_TITLES = { tenants: 'Clientes', security: 'Segurança Master' };
      const selectTab = name => {
        container.querySelector('#adminHeaderTitle').textContent = ADMIN_TAB_TITLES[name] || 'Clientes';
        toggleAdminSidebar(false);
        container.querySelectorAll('[data-admin-tab]').forEach(button => {
          const selected = button.dataset.adminTab === name;
          button.classList.toggle('active', selected);
          button.setAttribute('aria-selected', String(selected));
        });
        container.querySelectorAll('[data-admin-panel]').forEach(panel => {
          panel.hidden = panel.dataset.adminPanel !== name;
        });
      };
      container.querySelectorAll('[data-admin-tab]').forEach(button =>
        button.addEventListener('click', () => selectTab(button.dataset.adminTab)));

      let tenants = [];
      const planDialog = container.querySelector('#adminPlanDialog');
      const planForm = container.querySelector('#adminPlanForm');
      const planSelect = planForm.elements.plan;
      const customModules = container.querySelector('#adminCustomModules');
      const planStatus = container.querySelector('#adminPlanStatus');
      const showCustomModules = () => { customModules.hidden = Number(planSelect.value) !== 3; };
      const closePlanDialog = () => {
        planDialog.hidden = true;
        document.body.style.overflow = '';
        container.querySelector(`.admin-edit-plan[data-tenant-id="${planForm.dataset.tenantId}"]`)?.focus();
      };
      const openPlanDialog = tenantId => {
        const tenant = tenants.find(item => item.id === tenantId);
        if (!tenant) return;
        planForm.dataset.tenantId = tenantId;
        planSelect.value = String(tenant.plan);
        planForm.querySelectorAll('input[name="module"]').forEach(input => {
          input.checked = (Number(tenant.enabledModules) & Number(input.value)) !== 0;
        });
        container.querySelector('#adminPlanTenantName').textContent = tenant.name;
        planStatus.textContent = '';
        showCustomModules();
        planDialog.hidden = false;
        document.body.style.overflow = 'hidden';
        planSelect.focus();
      };
      planSelect.addEventListener('change', showCustomModules);
      planDialog.querySelectorAll('[data-close-plan]').forEach(button => button.addEventListener('click', closePlanDialog));
      planDialog.addEventListener('keydown', event => {
        if (event.key === 'Escape') { closePlanDialog(); return; }
        if (event.key !== 'Tab') return;
        const controls = [...planDialog.querySelectorAll('button, select, input')]
          .filter(element => !element.disabled && element.offsetParent !== null);
        const first = controls[0], last = controls[controls.length - 1];
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
      });
      planForm.addEventListener('submit', async event => {
        event.preventDefault();
        const button = planForm.querySelector('button[type="submit"]');
        button.disabled = true;
        planStatus.textContent = 'Salvando plano...';
        const plan = Number(planSelect.value);
        const enabledModules = [...planForm.querySelectorAll('input[name="module"]:checked')]
          .reduce((mask, input) => mask | Number(input.value), 0);
        try {
          const body = plan === 3 ? { plan, enabledModules } : { plan };
          await Api.request(`/api/admin/tenants/${planForm.dataset.tenantId}/plan`, {
            method: 'PUT', body: JSON.stringify(body)
          });
          await loadTenants();
          closePlanDialog();
          toast('Plano atualizado com sucesso. O cliente verá os módulos na próxima atualização da sessão.');
        } catch (error) {
          planStatus.textContent = error.message;
        } finally {
          button.disabled = false;
        }
      });
      const renderTenantList = () => {
        const query = container.querySelector('#adminTenantSearch').value.trim().toLowerCase();
        const filter = container.querySelector('#adminTenantFilter').value;
        const filtered = tenants.filter(t =>
          (filter === 'all' || (filter === 'active') === t.isActive) &&
          [t.name, t.slug, t.primaryEmail].some(value => (value || '').toLowerCase().includes(query)));
        const listEl = container.querySelector('#adminTenantsList');
        listEl.innerHTML = filtered.length ? filtered.map(t => `
          <article class="admin-tenant-compact-card" data-tenant-id="${attr(t.id)}">
            <button type="button" class="admin-tenant-open" data-tenant-id="${attr(t.id)}" aria-label="Ver detalhes de ${attr(t.name)}">
              <strong>${escapeHtml(t.name)}</strong>
              <small>${escapeHtml(t.slug)}</small>
              <span class="admin-tenant-badge-group">
                <span class="admin-plan-badge">${planLabel(t.plan)}</span>
                <span class="status-pill ${t.isActive ? 'active' : 'suspended'}">${t.isActive ? 'Ativo' : 'Suspenso'}</span>
              </span>
            </button>
            <div class="admin-actions-bar">
              <button type="button" class="btn btn-secondary admin-view-tenant" data-tenant-id="${attr(t.id)}">Ver Detalhes</button>
              <button type="button" class="btn btn-secondary admin-edit-brand" data-tenant-id="${attr(t.id)}">Personalizar</button>
              <button type="button" class="btn btn-secondary admin-edit-plan" data-tenant-id="${attr(t.id)}">Plano</button>
            </div>
          </article>`).join('') : '<p class="admin-list-empty">Nenhum cliente encontrado.</p>';
        listEl.querySelectorAll('.admin-tenant-open, .admin-view-tenant').forEach(button =>
          button.addEventListener('click', () => openTenantDetailsModal(button.dataset.tenantId)));
        listEl.querySelectorAll('.admin-edit-brand').forEach(button =>
          button.addEventListener('click', () => openTenantBrandingModal(button.dataset.tenantId)));
        listEl.querySelectorAll('.admin-edit-plan').forEach(button =>
          button.addEventListener('click', () => openPlanDialog(button.dataset.tenantId)));
      };

      const openTenantDetailsModal = tenantId => {
        const t = tenants.find(item => item.id === tenantId);
        if (!t) return;
        const primColor = t.branding?.primaryColorHex || Branding.DEFAULT_PRIMARY;
        const secColor = t.branding?.secondaryColorHex || Branding.DEFAULT_SECONDARY;
        openModal(t.name, `
          <div class="detail-grid">
            <div class="detail-item"><small>Identificador</small><code>${escapeHtml(t.slug)}</code></div>
            <div class="detail-item"><small>Status</small><span class="status-pill ${t.isActive ? 'active' : 'suspended'}">${t.isActive ? 'Ativo' : 'Suspenso'}</span></div>
            <div class="detail-item"><small>Responsável (e-mail)</small><span>${escapeHtml(t.primaryEmail || '—')}</span></div>
            <div class="detail-item"><small>Cadastrado em</small><span>${formatDate(t.createdAtUtc)}</span></div>
            <div class="detail-item"><small>Plano</small><span class="admin-plan-badge">${planLabel(t.plan)}</span></div>
            <div class="detail-item"><small>Tema</small><span>${t.branding?.themeMode === 'light' ? 'Claro' : 'Escuro'}</span></div>
            <div class="detail-item"><small>Identidade visual</small><span class="color-preview-swatch" style="display:block;width:100%;height:28px;background:linear-gradient(135deg, ${attr(primColor)} 0%, ${attr(secColor)} 100%);"></span></div>
          </div>
          <div class="detail-actions admin-actions-bar">
            <button type="button" class="btn btn-emerald" id="detailsBrandBtn">Personalizar identidade</button>
            <button type="button" class="btn btn-secondary" id="detailsPlanBtn">Alterar plano</button>
            <button type="button" class="btn btn-secondary" id="detailsMessagingBtn">Mensageria &amp; cotas</button>
          </div>`);
        document.getElementById('detailsMessagingBtn').addEventListener('click', () => openMessagingModal(t));
        document.getElementById('detailsBrandBtn').addEventListener('click', () => openTenantBrandingModal(tenantId));
        document.getElementById('detailsPlanBtn').addEventListener('click', () => { closeModal(); openPlanDialog(tenantId); });
      };

      const openTenantBrandingModal = tenantId => {
        const tenant = tenants.find(item => item.id === tenantId);
        if (!tenant) return;
        const primColor = tenant.branding?.primaryColorHex || Branding.DEFAULT_PRIMARY;
        const secColor = tenant.branding?.secondaryColorHex || Branding.DEFAULT_SECONDARY;
        const themeMode = tenant.branding?.themeMode === 'light' ? 'light' : 'dark';
        openModal(`Identidade visual · ${tenant.name}`, `
          <div class="admin-brand-modal" data-tenant="${attr(tenant.id)}">
            <div class="admin-tenant-colors">
              <div class="color-control-group">
                <label>Cor Primária
                  <input type="color" class="brand-color-primary" value="${attr(primColor)}" />
                  <input type="text" class="brand-hex-primary form-control" value="${attr(primColor)}" maxlength="7" aria-label="Cor primária hexadecimal">
                </label>
              </div>
              <div class="color-control-group">
                <label>Cor Secundária
                  <input type="color" class="brand-color-secondary" value="${attr(secColor)}" />
                  <input type="text" class="brand-hex-secondary form-control" value="${attr(secColor)}" maxlength="7" aria-label="Cor secundária hexadecimal">
                </label>
              </div>
              <div class="color-control-group">
                <label>Tema
                  <select class="brand-theme-mode form-control" aria-label="Tema do cliente">
                    <option value="dark" ${themeMode === 'dark' ? 'selected' : ''}>Escuro</option>
                    <option value="light" ${themeMode === 'light' ? 'selected' : ''}>Claro</option>
                  </select>
                </label>
              </div>
              <div class="color-preview-swatch"></div>
            </div>
            <label class="admin-logo-field">URL do logo
              <input type="url" class="brand-logo-url form-control" value="${attr(tenant.branding?.logoUrl || '')}" placeholder="https://..." maxlength="2048">
            </label>
            <div class="admin-brand-preview" data-preview-theme="${themeMode}">
              <div class="admin-brand-preview-header"><span class="admin-brand-preview-logo">CRM</span><span>Dashboard</span></div>
              <div class="admin-brand-preview-body"><strong>Seu workspace</strong><small>Prévia ao vivo das cores e superfícies deste cliente</small><button type="button" disabled>Nova oportunidade</button></div>
            </div>
            <div class="admin-tenant-actions">
              <button type="button" class="btn btn-emerald brand-save">Salvar Identidade Visual</button>
            </div>
          </div>`);
        const card = document.querySelector('.admin-brand-modal');
        const primPicker = card.querySelector('.brand-color-primary');
        const secPicker = card.querySelector('.brand-color-secondary');
        const primHex = card.querySelector('.brand-hex-primary');
        const secHex = card.querySelector('.brand-hex-secondary');
        const themePicker = card.querySelector('.brand-theme-mode');
        const swatch = card.querySelector('.color-preview-swatch');
        const logoInput = card.querySelector('.brand-logo-url');
        const preview = card.querySelector('.admin-brand-preview');

        const updateSwatch = () => {
          swatch.style.background = `linear-gradient(135deg, ${primPicker.value} 0%, ${secPicker.value} 100%)`;
          preview.style.setProperty('--preview-primary', primPicker.value);
          preview.style.setProperty('--on-preview', getContrastColor(primPicker.value));
          preview.style.setProperty('--preview-secondary', secPicker.value);
          preview.dataset.previewTheme = themePicker.value;
        };
        primPicker.addEventListener('input', () => { primHex.value = primPicker.value; updateSwatch(); });
        secPicker.addEventListener('input', () => { secHex.value = secPicker.value; updateSwatch(); });
        [[primHex, primPicker], [secHex, secPicker]].forEach(([input, picker]) =>
          input.addEventListener('change', () => {
            if (/^#[0-9a-f]{6}$/i.test(input.value)) { picker.value = input.value; updateSwatch(); }
            else { input.value = picker.value; toast('Use uma cor no formato #RRGGBB.', 'error'); }
          }));
        themePicker.addEventListener('change', updateSwatch);
        logoInput.addEventListener('change', () => {
          const logo = card.querySelector('.admin-brand-preview-logo');
          try {
            const url = new URL(logoInput.value);
            if (!['http:', 'https:'].includes(url.protocol)) throw new Error();
            logo.style.backgroundImage = `url("${url.href.replaceAll('"', '%22')}")`;
          } catch (_) { logo.style.backgroundImage = ''; }
        });
        updateSwatch();
        if (logoInput.value) logoInput.dispatchEvent(new Event('change'));

        const saveBtn = card.querySelector('.brand-save');
        saveBtn.addEventListener('click', async () => {
          saveBtn.disabled = true;
          try {
            const saved = await Api.request(`/api/admin/tenants/${tenantId}/branding`, {
              method: 'PUT',
              body: JSON.stringify({
                primaryColorHex: primPicker.value,
                secondaryColorHex: secPicker.value,
                logoUrl: logoInput.value.trim() || null,
                themeMode: themePicker.value
              })
            });
            tenant.branding = saved;
            renderTenantList();
            closeModal();
            toast(`Identidade visual salva para ${tenant.name}!`);
          } catch (err) {
            toast(err.message, 'error');
            saveBtn.disabled = false;
          }
        });
      };
      container.querySelector('#adminTenantSearch').addEventListener('input', renderTenantList);
      container.querySelector('#adminTenantFilter').addEventListener('change', renderTenantList);

      try {
        const metrics = await Api.request('/api/admin/metrics');
        container.querySelector('#adminMetricActive').textContent = metrics.activeTenants;
        container.querySelector('#adminMetricTotal').textContent = metrics.totalTenants;
        container.querySelector('#adminMetricSuspended').textContent = `${metrics.suspendedTenants} suspensas`;
        container.querySelector('#adminApiStatus').textContent = '● API online';
      } catch (error) {
        container.querySelector('#adminApiStatus').textContent = 'API · sem resposta';
      }

      // Bind OTP Password Security
      this.bindAdminPasswordSecurity(container);

      // Bind Tenants List & Updates
      const loadTenants = async () => {
        try {
          tenants = await Api.request('/api/admin/tenants');
          renderTenantList();
        } catch (err) {
          container.querySelector('#adminTenantsList').innerHTML = `<div class="state-box"><h4 class="error-text">Falha ao listar clientes</h4><p>${escapeHtml(err.message)}</p></div>`;
        }
      };
      await loadTenants();

      // Bind New Tenant Submit
      container.querySelector('#newTenantForm').addEventListener('submit', async e => {
        e.preventDefault();
        const submitBtn = e.target.querySelector('button[type="submit"]');
        submitBtn.disabled = true;
        const data = Object.fromEntries(new FormData(e.target).entries());
        try {
          await Api.request('/api/admin/tenants', { method: 'POST', body: JSON.stringify(data) });
          e.target.reset();
          closeDrawer();
          toast('Cliente provisionado com sucesso!');
          await loadTenants();
          try {
            const metrics = await Api.request('/api/admin/metrics');
            container.querySelector('#adminMetricActive').textContent = metrics.activeTenants;
            container.querySelector('#adminMetricTotal').textContent = metrics.totalTenants;
            container.querySelector('#adminMetricSuspended').textContent = `${metrics.suspendedTenants} suspensas`;
          } catch (_) { /* Tenant was created; metrics can refresh on the next visit. */ }
        } catch (err) {
          toast(err.message, 'error');
        } finally {
          submitBtn.disabled = false;
        }
      });
    },

    // -----------------------------------------------------------------------
    // SUPERADMIN: TENANTS & WHITE-LABEL BRANDING (LEGACY ALIAS)
    // -----------------------------------------------------------------------
    renderBranding(container) {
      return this.renderAdminPortal(container);
    },

    // -----------------------------------------------------------------------
    // AUTHENTICATED CRM SHELL
    // -----------------------------------------------------------------------
    // -----------------------------------------------------------------------
    // ATENDIMENTO VIRTUAL: company rules for the WhatsApp assistant (hours, estimates, freight, instructions)
    // Reads/writes GET|PUT /api/crm/whatsapp/assistant-profile. The on/off switch stays in the WhatsApp button.
    // -----------------------------------------------------------------------
    async renderAttendance(container) {
      const ico = d => `<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${d}</svg>`;
      const ICONS = {
        clock: ico('<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>'),
        pin: ico('<path d="M12 21s-7-6.2-7-11a7 7 0 0 1 14 0c0 4.8-7 11-7 11z"/><circle cx="12" cy="10" r="2.5"/>'),
        box: ico('<path d="M21 8l-9-5-9 5 9 5 9-5z"/><path d="M3 8v8l9 5 9-5V8"/><path d="M12 13v8"/>'),
        bag: ico('<path d="M6 2L3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4z"/><path d="M3 6h18"/><path d="M16 10a4 4 0 0 1-8 0"/>'),
        headset: ico('<path d="M3 18v-6a9 9 0 0 1 18 0v6"/><path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z"/>')
      };
      const SUGGESTIONS = [
        'Nunca confirme agendamento ou pagamento sozinho.',
        'Informe que valores e prazos são confirmados pela equipe.',
        'Use um tom acolhedor e objetivo.',
        'Peça nome completo e melhor horário para retorno.'
      ];
      container.innerHTML = `
        <div class="att-page">
          <header class="att-hero">
            <div class="att-hero-icon">${ICONS.headset}</div>
            <div><h2>Atendimento Virtual</h2><p>As regras da empresa que a IA segue no WhatsApp.</p></div>
            <div class="att-hero-actions" id="attSaveBar">
              <span class="att-savestate" id="attState"><i></i><span id="attStateText">Carregando...</span></span>
              <span id="attStatus" class="att-status" role="status" aria-live="polite"></span>
              <span class="att-ai-pill" id="attAiPill" title="Para ligar ou desligar, use o botão flutuante do WhatsApp">IA —</span>
              <button type="submit" form="attForm" class="btn btn-emerald" id="attSave">Salvar</button>
            </div>
          </header>

          <section class="att-metrics" aria-label="Resumo do atendimento">
            <article class="att-metric"><span class="att-metric-icon">${ICONS.clock}</span><div><small>Atendimento agora</small><strong id="attOpen">Carregando...</strong><em id="attToday">Fuso de São Paulo</em></div></article>
            <article class="att-metric"><span class="att-metric-icon">${ICONS.pin}</span><div><small id="attFreightTitle">Frete simulado (4 km)</small><strong id="attFreight">Desligado</strong><em id="attFreightNote">Informe CEP e valor por km</em></div></article>
            <article class="att-metric"><span class="att-metric-icon">${ICONS.box}</span><div><small>Prazo de entrega</small><strong id="attDeliveryLabel">Oculto</strong><em>Só se o cliente perguntar</em></div></article>
            <article class="att-metric"><span class="att-metric-icon">${ICONS.bag}</span><div><small>Prazo de retirada</small><strong id="attPickupLabel">Oculto</strong><em>Só se o cliente perguntar</em></div></article>
          </section>

          <form id="attForm" class="att-form" novalidate>
            <div class="att-grid">
              <section class="data-card att-card">
                <h3><span>1</span>Horário de atendimento</h3>
                <div class="att-shortcuts" role="group" aria-label="Atalhos de dias">
                  <button type="button" class="att-quick" data-days="1,2,3,4,5">Seg–Sex</button>
                  <button type="button" class="att-quick" data-days="0,1,2,3,4,5,6">Todos os dias</button>
                  <button type="button" class="att-quick" data-days="">Limpar</button>
                </div>
                <div class="att-days" role="group" aria-label="Dias de atendimento">
                  ${AttendanceCalc.DAYS.map(([label, day]) => `<button type="button" class="att-day" data-day="${day}" aria-pressed="false" title="${label}">${label}</button>`).join('')}
                </div>
                <div class="att-fields">
                  <label>Abre às<input type="time" id="attStart" class="form-control"></label>
                  <label>Fecha às<input type="time" id="attEnd" class="form-control"></label>
                </div>
                <div class="att-timeline" aria-hidden="true">
                  <div class="att-track" id="attTrack"><span class="att-now" id="attNow"></span></div>
                  <div class="att-ticks"><span>0h</span><span>6h</span><span>12h</span><span>18h</span><span>24h</span></div>
                </div>
                <p class="att-hint">Sem dia marcado = todos os dias. Sem horário = sempre aberto. Fuso de São Paulo.</p>
              </section>

              <section class="data-card att-card">
                <h3><span>2</span>Regras de entrega</h3>
                <label>CEP de origem (sua unidade)<input id="attZip" class="form-control" inputmode="numeric" maxlength="9" placeholder="00000-000" autocomplete="postal-code"></label>
                <label>Endereço de retirada<input id="attPickupAddress" class="form-control" maxlength="300" placeholder="Rua, número, bairro, cidade" autocomplete="street-address"><small class="att-hint">Aparece no catálogo para quem escolhe retirar o pedido.</small></label>
                <div class="att-fields att-fields-3">
                  <label>Taxa base (R$)<input id="attBase" class="form-control" inputmode="decimal" placeholder="8,00"></label>
                  <label>Franquia (km)<input id="attFranchise" class="form-control" inputmode="decimal" placeholder="3"></label>
                  <label>R$ por km extra<input id="attPerKm" class="form-control" inputmode="decimal" placeholder="2,50"></label>
                </div>
                <div class="att-sim">
                  <div class="att-sim-head"><span>Simulador</span><strong id="attKmLabel">4 km</strong></div>
                  <input type="range" id="attKm" min="1" max="20" step="1" value="4" aria-label="Distância simulada em quilômetros">
                  <div class="att-bars" id="attBars" aria-hidden="true"></div>
                </div>
                <p class="att-hint" id="attFreightHint">Sem CEP de origem e valor por km, o frete fica desligado.</p>
              </section>

              <section class="data-card att-card">
                <h3><span>3</span>Estimativas de prazo</h3>
                <div class="att-eta">
                  <label>Entrega (min)<input id="attDelivery" class="form-control" inputmode="numeric" maxlength="4" placeholder="Ex.: 50"></label>
                  <div class="att-chips" data-target="attDelivery">${[20, 30, 45, 60].map(m => `<button type="button" class="att-quick" data-min="${m}">${m} min</button>`).join('')}</div>
                </div>
                <div class="att-eta">
                  <label>Retirada (min)<input id="attPickup" class="form-control" inputmode="numeric" maxlength="4" placeholder="Ex.: 25"></label>
                  <div class="att-chips" data-target="attPickup">${[10, 15, 25, 40].map(m => `<button type="button" class="att-quick" data-min="${m}">${m} min</button>`).join('')}</div>
                </div>
                <p class="att-hint">Vazio = a IA não informa o prazo.</p>
              </section>

              <section class="data-card att-card">
                <h3><span>4</span>Instruções da empresa</h3>
                <textarea id="attInstructions" class="form-control" rows="6" maxlength="4000" aria-label="Diretrizes para a IA" placeholder="Ex.: somos uma clínica, atendemos por convênio e não damos desconto."></textarea>
                <div class="att-chips" id="attSuggest" aria-label="Sugestões de instruções">${SUGGESTIONS.map((t, i) => `<button type="button" class="att-quick" data-sug="${i}">+ ${escapeHtml(t.replace(/\.$/, ''))}</button>`).join('')}</div>
                <p class="att-hint"><span id="attCount">0</span>/4000 · Vazio usa o roteiro padrão do CRM.</p>
                <label>Mensagem de boas-vindas
                  <textarea id="attWelcome" class="form-control" rows="3" maxlength="300" placeholder="Olá, sou o atendimento da empresa."></textarea>
                </label>
                <p class="att-hint" id="attUpgrade" hidden>No plano Básico a IA responde com o texto padrão (cardápio, horário e frete). Boas-vindas e tom próprios ficam no plano Pro ou Avançado.</p>
              </section>
            </div>
          </form>
          <section class="data-card att-card att-test-card" id="attTestSection" aria-label="Modo de teste da IA">${TestModeCard.html('att')}</section>
        </div>`;

      const $ = id => container.querySelector('#' + id);
      const A = AttendanceCalc;
      const chips = [...container.querySelectorAll('.att-day')];
      const el = {
        pill: $('attAiPill'), dot: null, open: $('attOpen'), today: $('attToday'), freight: $('attFreight'), freightNote: $('attFreightNote'), freightTitle: $('attFreightTitle'),
        deliveryLabel: $('attDeliveryLabel'), pickupLabel: $('attPickupLabel'),
        start: $('attStart'), end: $('attEnd'), track: $('attTrack'), now: $('attNow'),
        zip: $('attZip'), pickupAddress: $('attPickupAddress'), base: $('attBase'), franchise: $('attFranchise'), perKm: $('attPerKm'), km: $('attKm'), kmLabel: $('attKmLabel'), bars: $('attBars'),
        delivery: $('attDelivery'), pickup: $('attPickup'), hint: $('attFreightHint'), instructions: $('attInstructions'), welcome: $('attWelcome'), count: $('attCount'),
        save: $('attSave'), status: $('attStatus'), form: $('attForm'), bar: $('attSaveBar'), state: $('attState'), stateText: $('attStateText')
      };
      const selectedDays = () => chips.filter(c => c.classList.contains('on')).map(c => Number(c.dataset.day));
      const collect = () => JSON.stringify({
        d: selectedDays(), s: el.start.value, e: el.end.value, z: el.zip.value.replace(/\D/g, ''), a: el.pickupAddress.value.trim(), b: A.dec(el.base.value) || 0,
        f: A.dec(el.franchise.value) || 0, p: A.dec(el.perKm.value) || 0, dl: A.num(el.delivery.value) || 0, pk: A.num(el.pickup.value) || 0, i: el.instructions.value, w: el.welcome.value
      });
      let saved = null, aiEnabled = true, advancedAi = false;

      const paintTimeline = (days, start, end, open) => {
        el.track.querySelectorAll('.att-seg').forEach(n => n.remove());
        const { dow, minutes } = A.saoPauloNow();
        const todayOn = !days.length || days.includes(dow);
        const toPct = t => { const [h, m] = t.split(':').map(Number); return ((h * 60 + m) / 1440) * 100; };
        const segs = !todayOn ? [] : (!start || !end) ? [[0, 100]] : (toPct(start) <= toPct(end) ? [[toPct(start), toPct(end)]] : [[toPct(start), 100], [0, toPct(end)]]);
        segs.forEach(([from, to]) => {
          const seg = document.createElement('span');
          seg.className = 'att-seg';
          seg.style.left = `${from}%`; seg.style.width = `${Math.max(0, to - from)}%`;
          el.track.prepend(seg);
        });
        el.now.style.left = `${(minutes / 1440) * 100}%`;
        el.now.classList.toggle('is-open', open);
      };

      const paintBars = (baseFee, franchise, perKm, enabled) => {
        const km = Number(el.km.value);
        el.kmLabel.textContent = `${km} km`;
        if (!enabled) { el.bars.innerHTML = '<p class="att-bars-empty">Informe o CEP de origem e o valor por km para simular o frete.</p>'; return; }
        const points = [1, 2, 3, 5, 8, 12, 16, 20];
        if (!points.includes(km)) { points.push(km); points.sort((x, y) => x - y); }
        const prices = points.map(k => A.freight(k, baseFee, franchise, perKm));
        const max = Math.max(...prices, 1);
        el.bars.innerHTML = points.map((k, i) => `<div class="att-bar${k === km ? ' is-current' : ''}"><em>${money(prices[i], 'BRL').replace('R$', '').trim()}</em><span style="height:${Math.max(6, (prices[i] / max) * 100)}%"></span><b>${k}</b></div>`).join('');
      };

      const paint = () => {
        const days = selectedDays();
        chips.forEach(c => c.setAttribute('aria-pressed', String(c.classList.contains('on'))));
        const open = A.isOpen(days, el.start.value, el.end.value);
        el.open.textContent = open ? 'Aberto' : 'Fechado';
        el.open.className = open ? 'att-open' : 'att-closed';
        el.today.textContent = A.describeToday(days, el.start.value, el.end.value);
        paintTimeline(days, el.start.value, el.end.value, open);
        const pickup = A.num(el.pickup.value), delivery = A.num(el.delivery.value);
        el.pickupLabel.textContent = pickup > 0 ? `${pickup} min` : 'Oculto';
        el.deliveryLabel.textContent = delivery > 0 ? `${delivery} min` : 'Oculto';
        const perKm = A.dec(el.perKm.value) || 0, baseFee = A.dec(el.base.value) || 0, franchise = A.dec(el.franchise.value) || 0;
        const enabled = el.zip.value.replace(/\D/g, '').length === 8 && perKm > 0;
        const km = Number(el.km.value);
        el.freightTitle.textContent = `Frete simulado (${km} km)`;
        if (enabled) {
          el.freight.textContent = money(A.freight(km, baseFee, franchise, perKm), 'BRL');
          const extra = Math.max(0, km - franchise).toLocaleString('pt-BR', { maximumFractionDigits: 2 });
          el.freightNote.textContent = `${extra} km excedente`;
          el.hint.textContent = 'A distância real vem do CEP que o cliente informa.';
        } else {
          el.freight.textContent = 'Desligado';
          el.freightNote.textContent = 'Informe CEP e valor por km';
          el.hint.textContent = 'Sem CEP de origem e valor por km, o frete fica desligado.';
        }
        paintBars(baseFee, franchise, perKm, enabled);
        el.count.textContent = String(el.instructions.value.length);
        const dirty = saved !== null && collect() !== saved;
        el.bar.classList.toggle('is-dirty', dirty);
        el.stateText.textContent = saved === null ? 'Carregando...' : dirty ? 'Alterações não salvas' : 'Tudo salvo';
      };

      const fill = profile => {
        const s = profile?.settings || {};
        chips.forEach(c => c.classList.toggle('on', (s.serviceDays || []).includes(Number(c.dataset.day))));
        el.start.value = s.serviceStart || ''; el.end.value = s.serviceEnd || '';
        el.pickup.value = s.pickupEstimateMinutes || ''; el.delivery.value = s.deliveryEstimateMinutes || '';
        el.zip.value = A.maskZip(s.originZipCode);
        el.pickupAddress.value = s.pickupAddress || '';
        const dec = v => (v === null || v === undefined || Number(v) === 0) ? '' : String(v).replace('.', ',');
        el.base.value = dec(s.baseFee); el.franchise.value = dec(s.franchiseKm); el.perKm.value = dec(s.pricePerKm);
        advancedAi = profile?.canCustomizeAi === true;
        el.instructions.value = profile?.instructions || '';
        el.welcome.value = s.aiWelcomeMessage || '';
        el.instructions.disabled = !advancedAi;
        el.welcome.disabled = !advancedAi;
        const upgrade = container.querySelector('#attUpgrade');
        if (upgrade) upgrade.hidden = advancedAi;
        aiEnabled = !!profile?.enabled;
        el.pill.textContent = aiEnabled ? 'IA ligada' : 'IA desligada';
        el.pill.classList.toggle('is-off', !aiEnabled);
        saved = collect();
        paint();
      };

      const setBusy = busy => { el.save.disabled = busy; container.classList.toggle('att-busy', busy); };
      const showStatus = (message, kind) => { el.status.textContent = message; el.status.classList.toggle('error-text', kind === 'error'); el.status.classList.toggle('att-ok', kind === 'ok'); };

      paint();
      TestModeCard.bind(container, 'att').load();
      setBusy(true);
      try { fill(await Api.request('/api/crm/whatsapp/assistant-profile')); }
      catch (err) { showStatus(`Não foi possível carregar: ${err.message}`, 'error'); el.open.textContent = '—'; el.stateText.textContent = 'Sem conexão'; }
      finally { setBusy(false); }

      chips.forEach(c => c.addEventListener('click', () => { c.classList.toggle('on'); paint(); }));
      container.querySelectorAll('.att-shortcuts .att-quick').forEach(b => b.addEventListener('click', () => {
        const wanted = b.dataset.days === '' ? [] : b.dataset.days.split(',').map(Number);
        chips.forEach(c => c.classList.toggle('on', wanted.includes(Number(c.dataset.day))));
        paint();
      }));
      container.querySelectorAll('.att-chips[data-target] .att-quick').forEach(b => b.addEventListener('click', () => {
        const input = $(b.parentElement.dataset.target);
        input.value = b.dataset.min;
        paint();
      }));
      container.querySelectorAll('#attSuggest .att-quick').forEach(b => b.addEventListener('click', () => {
        const text = SUGGESTIONS[Number(b.dataset.sug)];
        if (!el.instructions.value.includes(text)) el.instructions.value = (el.instructions.value.trim() ? `${el.instructions.value.trim()}\n` : '') + text;
        paint();
      }));
      [el.start, el.end, el.pickupAddress, el.base, el.franchise, el.perKm, el.instructions, el.welcome, el.km].forEach(i => i.addEventListener('input', paint));
      el.pickup.addEventListener('input', () => { el.pickup.value = el.pickup.value.replace(/\D/g, '').slice(0, 4); paint(); });
      el.delivery.addEventListener('input', () => { el.delivery.value = el.delivery.value.replace(/\D/g, '').slice(0, 4); paint(); });
      el.zip.addEventListener('input', () => { el.zip.value = A.maskZip(el.zip.value); paint(); });
      // "Aberto/Fechado" and the now-marker follow the clock; the timer stops once the screen is replaced.
      const timer = setInterval(() => { if (!container.isConnected) { clearInterval(timer); return; } paint(); }, 30000);

      $('attForm').addEventListener('submit', async submitEvent => {
        submitEvent.preventDefault();
        const zipDigits = el.zip.value.replace(/\D/g, '');
        const perKm = A.dec(el.perKm.value), baseFee = A.dec(el.base.value), franchise = A.dec(el.franchise.value);
        if ([perKm, baseFee, franchise].some(v => v !== null && !Number.isFinite(v))) return showStatus('Use apenas números nos valores do frete.', 'error');
        if (!el.start.value !== !el.end.value) return showStatus('Informe abertura e fechamento, ou deixe os dois vazios.', 'error');
        if (el.start.value && el.start.value === el.end.value) return showStatus('Abertura e fechamento não podem ser iguais.', 'error');
        if (zipDigits && zipDigits.length !== 8) return showStatus('O CEP de origem deve ter 8 dígitos.', 'error');
        if (!zipDigits && ((baseFee || 0) > 0 || (perKm || 0) > 0)) return showStatus('Informe o CEP de origem para ativar o frete.', 'error');
        setBusy(true); showStatus('Salvando...');
        try {
          // Fresh read: saving here must never flip the on/off switch changed from the WhatsApp button.
          const current = await Api.request('/api/crm/whatsapp/assistant-profile');
          const result = await Api.request('/api/crm/whatsapp/assistant-profile', {
            method: 'PUT',
            body: JSON.stringify({
              enabled: !!current?.enabled, instructions: advancedAi ? el.instructions.value : '',
              settings: {
                serviceDays: selectedDays(), serviceStart: el.start.value || null, serviceEnd: el.end.value || null,
                pickupEstimateMinutes: A.num(el.pickup.value) || null, deliveryEstimateMinutes: A.num(el.delivery.value) || null,
                originZipCode: zipDigits || null, pickupAddress: el.pickupAddress.value.trim() || null, baseFee: baseFee ?? 0, franchiseKm: franchise ?? 0, pricePerKm: perKm ?? 0,
                aiWelcomeMessage: advancedAi ? (el.welcome.value.trim() || null) : null
              }
            })
          });
          fill(result);
          showStatus('Salvo. A IA já usa as novas regras.', 'ok');
          toast('Configurações do atendimento salvas.');
        } catch (err) { showStatus(err.message, 'error'); }
        finally { setBusy(false); }
      });
    },

    // -----------------------------------------------------------------------
    // FLOATING HUB: draggable FAB + side drawer (WhatsApp connection and AI reply test)
    // -----------------------------------------------------------------------
    unmountWaHub() {
      const hub = window.__waHub;
      if (!hub) return;
      hub.destroy();
      window.__waHub = null;
    },

    initFloatingWaHub() {
      if (window.__waHub || document.getElementById('waHubFab')) return;
      const POS_KEY = 'm2k_wa_fab_pos';
      const SIZE = 56;
      const ICON = typeof WA_ICON === 'string' ? WA_ICON.replace('width="14" height="14"', 'width="26" height="26"') : '';
      document.body.insertAdjacentHTML('beforeend', `
        <button type="button" class="wa-floating-fab" id="waHubFab" aria-label="Abrir central WhatsApp e IA" aria-haspopup="dialog" aria-expanded="false" title="WhatsApp e IA (arraste para mover)">
          ${ICON}<span class="wa-fab-badge" id="waHubBadge" data-state="unknown" aria-hidden="true"></span>
        </button>
        <div class="wa-hub-backdrop" id="waHubBackdrop" hidden></div>
        <aside class="wa-hub-drawer" id="waHubDrawer" role="dialog" aria-modal="true" aria-label="Central WhatsApp e IA" hidden>
          <header class="wa-hub-head"><h3>WhatsApp &amp; IA</h3><button type="button" class="btn-icon" id="waHubClose" aria-label="Fechar">✕</button></header>
          <div class="profile-tabs" role="tablist">
            <button type="button" role="tab" class="profile-tab active" data-hub-tab="wa" aria-selected="true">WhatsApp</button>
            <button type="button" role="tab" class="profile-tab" data-hub-tab="ai" aria-selected="false">Teste IA</button>
          </div>
          <section data-hub-panel="wa" class="wa-hub-panel">
            ${WhatsAppUsage.html('waHub')}
            <div class="wa-hub-card">
              <p class="wa-hub-status" id="waHubStatus" role="status" aria-live="polite">Verificando conexão...</p>
              <img id="waHubQr" class="wa-hub-qr" alt="QR Code para conectar o WhatsApp" hidden>
              <small id="waHubHint" class="wa-hub-hint"></small>
              <div class="wa-hub-actions">
                <button type="button" class="btn btn-emerald" id="waHubPrepare">Gerar QR Code</button>
                <button type="button" class="btn btn-secondary" id="waHubDisconnect" hidden>Desconectar</button>
              </div>
              <p class="wa-hub-help" id="waHubHelp">No celular: WhatsApp → Aparelhos conectados → Conectar um aparelho.</p>
            </div>

            <div class="wa-hub-card">
              <h4>Inteligência artificial</h4>
              <button type="button" class="wa-hub-ai-btn" id="waHubAiToggle" data-enabled="true">Desativar inteligência artificial</button>
              <small id="waHubAiToggleStatus" class="wa-hub-hint" role="status" aria-live="polite"></small>
            </div>

            <div class="wa-hub-card wa-hub-testmode">${TestModeCard.html('waHub')}</div>

            <div class="wa-hub-card">
              <h4>Conversas em Tempo Real</h4>
              <p class="wa-hub-help">Clique no botão ao lado do cliente para pausar ou religar a IA.</p>
              <div class="wa-hub-chat-list" id="waHubChatList" aria-live="polite"></div>
              <small id="waHubChatStatus" class="wa-hub-hint" role="status" aria-live="polite"></small>
            </div>
            <a class="wa-hub-link" href="/app/attendance" data-link>Horário, prazos, frete e configurações avançadas →</a>
          </section>
          <section data-hub-panel="ai" class="wa-hub-panel" hidden>
            <label>Mensagem do cliente (simulada)
              <textarea id="waHubAiInput" class="form-control" rows="4" maxlength="2000" placeholder="Ex: Oi, quanto custa uma consulta e tem horário amanhã?"></textarea>
            </label>
            <button type="button" class="btn btn-emerald" id="waHubAiRun">Gerar resposta da IA</button>
            <div class="wa-hub-ai-out" id="waHubAiOut" aria-live="polite"></div>
            <p class="wa-hub-help">Usa a mesma voz da conversa real: português, cordial e curto, com as instruções da empresa. Não escolhe tom.</p>
          </section>
        </aside>`);

      const $ = id => document.getElementById(id);
      const fab = $('waHubFab'), drawer = $('waHubDrawer'), backdrop = $('waHubBackdrop'), badge = $('waHubBadge');
      let poll = null, destroyed = false, dragged = false;

      // ---- position (persisted, always kept inside the viewport) ----
      const clamp = (x, y) => ({
        x: Math.min(Math.max(8, x), Math.max(8, window.innerWidth - SIZE - 8)),
        y: Math.min(Math.max(8, y), Math.max(8, window.innerHeight - SIZE - 8))
      });
      const place = (x, y) => { const p = clamp(x, y); fab.style.left = `${p.x}px`; fab.style.top = `${p.y}px`; fab.style.right = 'auto'; fab.style.bottom = 'auto'; return p; };
      let saved = null;
      try { saved = JSON.parse(localStorage.getItem(POS_KEY) || 'null'); } catch (_) { /* storage unavailable */ }
      if (saved && Number.isFinite(saved.x) && Number.isFinite(saved.y)) place(saved.x, saved.y);
      else place(window.innerWidth - SIZE - 20, window.innerHeight - SIZE - 92);
      const onResize = () => { const r = fab.getBoundingClientRect(); place(r.left, r.top); };
      window.addEventListener('resize', onResize);

      // ---- drag: pointer events cover mouse and touch; <5px of movement is a click ----
      let drag = null;
      fab.addEventListener('pointerdown', e => {
        if (e.button !== undefined && e.button !== 0) return;
        const r = fab.getBoundingClientRect();
        drag = { sx: e.clientX, sy: e.clientY, ox: r.left, oy: r.top, moved: false };
        dragged = false;
        try { fab.setPointerCapture(e.pointerId); } catch (_) { /* ignore */ }
      });
      fab.addEventListener('pointermove', e => {
        if (!drag) return;
        const dx = e.clientX - drag.sx, dy = e.clientY - drag.sy;
        if (!drag.moved && Math.hypot(dx, dy) < 5) return;
        drag.moved = true; dragged = true;
        fab.classList.add('dragging');
        place(drag.ox + dx, drag.oy + dy);
      });
      const endDrag = () => {
        if (!drag) return;
        if (drag.moved) {
          const r = fab.getBoundingClientRect();
          try { localStorage.setItem(POS_KEY, JSON.stringify({ x: Math.round(r.left), y: Math.round(r.top) })); } catch (_) { /* ignore */ }
        }
        drag = null;
        fab.classList.remove('dragging');
      };
      fab.addEventListener('pointerup', endDrag);
      fab.addEventListener('pointercancel', endDrag);

      // ---- WhatsApp connection (same endpoints as the WhatsApp screen) ----
      const status = $('waHubStatus'), qr = $('waHubQr'), hint = $('waHubHint'), prepare = $('waHubPrepare'), disconnect = $('waHubDisconnect'), help = $('waHubHelp');
      const paint = snap => {
        if (destroyed) return;
        if (snap?.isConnected) {
          badge.dataset.state = 'on';
          status.textContent = `WhatsApp conectado${snap.connectedPhone ? `: ${snap.connectedPhone}` : ''}`;
          qr.hidden = true; hint.textContent = ''; prepare.hidden = true; disconnect.hidden = false; if (help) help.hidden = true;
          stopPoll();
          return;
        }
        badge.dataset.state = 'off';
        prepare.hidden = false; disconnect.hidden = true; if (help) help.hidden = false;
        status.textContent = snap?.qrCodeBase64 ? 'Aguardando a leitura do QR Code.' : 'WhatsApp desconectado.';
        if (snap?.qrCodeBase64) {
          if (qr.dataset.qr !== snap.qrCodeBase64) { qr.dataset.qr = snap.qrCodeBase64; qr.src = snap.qrCodeBase64; }
          qr.hidden = false;
          hint.textContent = `QR Code atualizado ${new Date().toLocaleTimeString('pt-BR')}`;
        }
      };
      const refresh = async () => {
        try { paint(await Api.request('/api/crm/whatsapp/status')); }
        catch (err) { badge.dataset.state = 'error'; status.textContent = err.message || 'Não foi possível consultar o WhatsApp.'; }
      };
      const stopPoll = () => { if (poll) { clearInterval(poll); poll = null; } };
      const startPoll = () => { if (!poll) poll = setInterval(refresh, 8000); };
      prepare.addEventListener('click', async () => {
        status.textContent = 'Gerando QR Code...';
        try { paint(await Api.request('/api/crm/whatsapp/prepare', { method: 'POST' })); startPoll(); }
        catch (err) { badge.dataset.state = 'error'; status.textContent = err.message; }
      });
      disconnect.addEventListener('click', async () => {
        try { paint(await Api.request('/api/crm/whatsapp/disconnect', { method: 'POST' })); toast('WhatsApp desconectado.'); }
        catch (err) { toast(err.message, 'error'); }
      });

      const aiToggle = $('waHubAiToggle'), aiToggleStatus = $('waHubAiToggleStatus');
      const testCard = TestModeCard.bind(drawer, 'waHub');
      const usageCard = WhatsAppUsage.bind(drawer, 'waHub');
      const paintAi = enabled => {
        aiToggle.dataset.enabled = enabled ? 'true' : 'false';
        aiToggle.textContent = enabled ? 'Desativar inteligência artificial' : 'Ativar inteligência artificial';
        aiToggleStatus.textContent = enabled ? 'A IA está respondendo mensagens novas.' : 'A IA está desligada. Ninguém recebe resposta automática.';
      };
      const loadAi = async () => {
        try {
          const profile = await Api.request('/api/crm/whatsapp/assistant-profile');
          paintAi(!!profile?.enabled);
        } catch (err) { aiToggleStatus.textContent = err.message; }
      };
      aiToggle.addEventListener('click', async () => {
        const next = aiToggle.dataset.enabled !== 'true';
        aiToggle.disabled = true;
        try {
          paintAi(!!(await Api.request('/api/crm/whatsapp/assistant', { method: 'PUT', body: JSON.stringify({ enabled: next }) }))?.enabled);
          toast(next ? 'Inteligência artificial ativada.' : 'Inteligência artificial desligada.');
        } catch (err) { aiToggleStatus.textContent = err.message; }
        finally { aiToggle.disabled = false; }
      });

      // ---- Live conversations: one tap pauses or resumes the AI for a customer ----
      const chatList = $('waHubChatList'), chatStatus = $('waHubChatStatus');
      let chats = [];
      let chatTimer = null;
      const stopChatPoll = () => { if (chatTimer) { clearInterval(chatTimer); chatTimer = null; } };
      const ago = value => {
        if (!value) return '';
        const min = Math.round((Date.now() - new Date(value).getTime()) / 60000);
        if (min < 1) return 'agora';
        if (min < 60) return `há ${min} min`;
        if (min < 1440) return `há ${Math.round(min / 60)} h`;
        return `há ${Math.round(min / 1440)} d`;
      };
      const waDigits = phone => { const d = String(phone || '').replace(/\D/g, ''); return d.length === 10 || d.length === 11 ? `55${d}` : d; };
      const chatHtml = c => {
        const phone = formatPhone(c.phone);
        const named = c.displayName && c.displayName !== c.phone;
        const last = c.lastMessage ? `“${escapeHtml(String(c.lastMessage).replace(/\s+/g, ' ').slice(0, 60))}${String(c.lastMessage).length > 60 ? '…' : ''}”` : 'Sem mensagens recentes';
        const reason = c.needsHumanAttention
          ? `<span class="wa-human-tag" title="${attr(c.reasonLabel || 'Pediu atendimento humano')}">⚠️ ${c.reasonCode ? `[${escapeHtml(c.reasonCode)}] ` : ''}${escapeHtml(String(c.reasonLabel || 'Atendimento humano').split(',')[0])}</span>`
          : '';
        const wa = waDigits(c.phone);
        return `
          <div class="wa-hub-chat-item ${c.needsHumanAttention ? 'needs-human' : ''}" data-phone="${attr(c.phone)}">
            <div class="wa-chat-main">
              <strong>${named ? `${escapeHtml(c.displayName)} • ` : ''}${escapeHtml(phone)}</strong>
              <span class="wa-chat-last">${last}${c.lastMessageAt ? ` · ${escapeHtml(ago(c.lastMessageAt))}` : ''}</span>
              ${reason}
            </div>
            <div class="wa-chat-actions">
              ${c.isAiMuted
                ? '<button type="button" class="wa-pill-toggle is-muted" data-toggle aria-pressed="true" title="Clique para reativar a IA para este cliente">⏸️ Mute</button>'
                : '<button type="button" class="wa-pill-toggle is-active" data-toggle aria-pressed="false" title="Clique para pausar a IA para este cliente">🟢 IA</button>'}
              ${wa ? `<a class="wa-chat-link" href="https://wa.me/${attr(wa)}" target="_blank" rel="noopener noreferrer" title="Abrir conversa no WhatsApp" aria-label="Abrir ${attr(phone)} no WhatsApp">📲</a>` : ''}
            </div>
          </div>`;
      };
      const paintChats = () => {
        if (!chats.length) {
          chatList.innerHTML = '<div class="wa-empty-hint">Nenhuma conversa ativa no momento. As mensagens recebidas aparecerão aqui.</div>';
          return;
        }
        chatList.innerHTML = chats.map(chatHtml).join('');
        chatList.querySelectorAll('.wa-hub-chat-item').forEach(row => {
          const phone = row.dataset.phone;
          row.querySelector('[data-toggle]').addEventListener('click', async e => {
            const btn = e.currentTarget;
            const chat = chats.find(c => c.phone === phone);
            if (!chat || btn.disabled) return;
            const next = !chat.isAiMuted;
            btn.disabled = true;
            chat.isAiMuted = next; // instant feedback; rolled back when the server refuses
            paintChats();
            try {
              const r = await Api.request(`/api/crm/attendance/${encodeURIComponent(phone)}/ai-toggle`, { method: 'PATCH', body: JSON.stringify({ isAiMuted: next }) });
              if (typeof r?.isAiMuted === 'boolean') { chat.isAiMuted = r.isAiMuted; paintChats(); }
              toast(chat.isAiMuted ? 'IA pausada para este cliente.' : 'IA religada para este cliente.');
            } catch (err) {
              chat.isAiMuted = !next;
              paintChats();
              toast(err.message || 'Não foi possível alterar a IA deste cliente.', 'error');
            }
          });
        });
      };
      const loadChats = async () => {
        try {
          const rows = await Api.request('/api/crm/attendance');
          if (destroyed) return;
          if (!Array.isArray(rows)) throw new Error('resposta inesperada do servidor (reinicie o backend?)');
          chats = rows;
          chatStatus.textContent = '';
          paintChats();
        } catch (err) {
          if (destroyed) return;
          chatStatus.textContent = err.status === 403 ? 'Seu perfil não pode ver as conversas.' : `Não foi possível carregar as conversas: ${err.message}`;
          if (!chats.length) chatList.innerHTML = '<div class="wa-empty-hint">Não foi possível carregar as conversas agora.</div>';
        }
      };
      const startChatPoll = () => { stopChatPoll(); chatTimer = setInterval(() => { if (!document.hidden) loadChats(); }, 15000); };

      // ---- AI reply test ----
      $('waHubAiRun').addEventListener('click', async () => {
        const out = $('waHubAiOut'), input = $('waHubAiInput'), btn = $('waHubAiRun');
        const text = input.value.trim();
        if (!text) { out.textContent = 'Escreva a mensagem do cliente para simular.'; return; }
        btn.disabled = true; out.textContent = 'Gerando resposta...';
        try {
          const r = await Api.request('/api/crm/ai/suggest-reply', { method: 'POST', body: JSON.stringify({ incomingMessage: text }) });
          out.innerHTML = `<div class="wa-bubble wa-out"><p>${escapeHtml(r?.suggestedReply || '(sem resposta)')}</p><small>IA${r?.tokensUsed ? ` · ${escapeHtml(String(r.tokensUsed))} tokens` : ''}</small></div>`;
        } catch (err) { out.textContent = err.message; }
        finally { btn.disabled = false; }
      });

      // ---- open/close, tabs ----
      const open = () => {
        drawer.hidden = false; backdrop.hidden = false; fab.setAttribute('aria-expanded', 'true');
        requestAnimationFrame(() => drawer.classList.add('open'));
        refresh();
        loadAi();
        testCard.load();
        usageCard.load();
        loadChats();
        startChatPoll();
        if (badge.dataset.state !== 'on') startPoll();
        $('waHubClose').focus();
      };
      const close = () => {
        drawer.classList.remove('open'); fab.setAttribute('aria-expanded', 'false'); stopPoll(); stopChatPoll();
        setTimeout(() => { if (!drawer.classList.contains('open')) { drawer.hidden = true; backdrop.hidden = true; } }, 220);
        backdrop.hidden = true;
      };
      fab.addEventListener('click', () => { if (dragged) { dragged = false; return; } drawer.classList.contains('open') ? close() : open(); });
      $('waHubClose').addEventListener('click', close);
      backdrop.addEventListener('click', close);
      const onKey = e => { if (e.key === 'Escape' && drawer.classList.contains('open')) close(); };
      document.addEventListener('keydown', onKey);
      drawer.querySelectorAll('[data-hub-tab]').forEach(tab => tab.addEventListener('click', () => {
        drawer.querySelectorAll('[data-hub-tab]').forEach(t => { const on = t === tab; t.classList.toggle('active', on); t.setAttribute('aria-selected', String(on)); });
        drawer.querySelectorAll('[data-hub-panel]').forEach(p => { p.hidden = p.dataset.hubPanel !== tab.dataset.hubTab; });
      }));

      refresh();
      window.__waHub = {
        destroy() {
          destroyed = true; stopPoll(); stopChatPoll();
          window.removeEventListener('resize', onResize);
          document.removeEventListener('keydown', onKey);
          fab.remove(); drawer.remove(); backdrop.remove();
        }
      };
    },

    renderCrmShell(container, route) {
      const activeSection = route.name.replace('crm-', '');
      if (activeSection !== 'whatsapp' && activeSection !== 'email' && window.__waPoll) {
        clearInterval(window.__waPoll);
        window.__waPoll = null;
      }
      ProfilePrefs.apply();
      const userDisplayName = AuthStore.user?.displayName || 'Usuário';
      const userInitials = userDisplayName.split(' ').map(n => n[0]).slice(0, 2).join('').toUpperCase();
      const tenantName = AuthStore.activeTenant?.name || (AuthStore.isPlatformAdmin ? 'Platform Admin' : 'Workspace');
      const userAvatarUrl = [AuthStore.user?.avatarUrl, AuthStore.user?.photoUrl].find(u => isImageSrc(u)) || '';
      const tenantModules = AuthStore.activeTenant?.enabledModules ?? 0;
      const canOpenModule = section => AuthStore.isPlatformAdmin || hasPlanModule(section, tenantModules);
      const currentModuleLocked = !canOpenModule(activeSection);

      // Grouped navigation definition: 3 lean functional categories for M2K
      const navGroups = [
        {
          id: 'operacao',
          title: '⚡ Operação ao Vivo',
          items: [
            { id: 'orders', path: '/app/orders', label: 'Pedidos ao Vivo', icon: '<path d="M9 11l3 3L22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/>' },
            { id: 'agenda', path: '/app/agenda', label: 'Agenda ao Vivo', icon: '<rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/><polyline points="12 14 12 17 14 18"/>' },
            { id: 'alerts', path: '/app/alerts', label: 'Central de Alertas', icon: '<path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/>' },
            { id: 'cash', path: '/app/cash', label: 'Caixa Diário', icon: '<rect x="2" y="4" width="20" height="16" rx="2"/><line x1="2" y1="10" x2="22" y2="10"/><circle cx="12" cy="15" r="2"/>' },
            { id: 'whatsapp', path: '/app/whatsapp', label: 'WhatsApp', icon: '<path fill="currentColor" d="M19.05 4.91A9.82 9.82 0 0 0 12.04 2C6.58 2 2.13 6.45 2.13 11.91c0 1.75.46 3.45 1.32 4.95L2.05 22l5.25-1.38a9.87 9.87 0 0 0 4.74 1.21h.01c5.46 0 9.9-4.45 9.9-9.91 0-2.65-1.03-5.14-2.9-7.01zM12.05 20.15h-.01a8.2 8.2 0 0 1-4.18-1.15l-.3-.18-3.11.82.83-3.04-.2-.31a8.2 8.2 0 0 1-1.26-4.38c0-4.54 3.7-8.23 8.24-8.23 2.2 0 4.27.86 5.82 2.42a8.19 8.19 0 0 1 2.42 5.82c0 4.54-3.7 8.23-8.24 8.23zm4.52-6.16c-.25-.12-1.47-.72-1.69-.81-.23-.08-.39-.12-.56.12-.17.25-.64.81-.79.97-.14.17-.29.19-.54.06-.25-.12-1.05-.39-1.99-1.23-.74-.66-1.23-1.47-1.38-1.72-.14-.25-.02-.38.11-.5.11-.11.25-.29.37-.43.12-.15.16-.25.25-.42.08-.17.04-.31-.02-.43-.06-.12-.56-1.34-.76-1.84-.2-.48-.4-.42-.56-.43-.14-.01-.31-.01-.48-.01a.92.92 0 0 0-.66.31c-.23.25-.87.85-.87 2.07 0 1.22.89 2.4 1.01 2.56.12.17 1.75 2.67 4.23 3.74.59.26 1.05.41 1.41.52.59.19 1.13.16 1.56.1.48-.07 1.47-.6 1.67-1.18.21-.58.21-1.07.15-1.18-.07-.11-.23-.17-.48-.29z"/>' },
            { id: 'attendance', path: '/app/attendance', label: 'Atendimento & Inbox', icon: '<path d="M3 18v-6a9 9 0 0 1 18 0v6"/><path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z"/>' }
          ]
        },
        {
          id: 'vendas',
          title: '🛍️ Catálogo & Vendas',
          items: [
            { id: 'products', path: '/app/products', label: 'Vitrine & Catálogo', icon: '<path d="M6 2L3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4z"/><line x1="3" y1="6" x2="21" y2="6"/><path d="M16 10a4 4 0 0 1-8 0"/>' },
            { id: 'leads', path: '/app/leads', label: 'Clientes', icon: '<path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/>' },
            { id: 'pipeline', path: '/app/pipeline', label: 'Funil Comercial', icon: '<line x1="6" y1="20" x2="6" y2="14"/><line x1="12" y1="20" x2="12" y2="8"/><line x1="18" y1="20" x2="18" y2="4"/>' }
          ]
        },
        {
          id: 'gestao',
          title: '📊 Gestão & Inteligência',
          items: [
            { id: 'ai', path: '/app/ai', label: 'Assistente IA', icon: '<path d="M12 2v4M12 18v4M4.93 4.93l2.83 2.83M16.24 16.24l2.83 2.83M2 12h4M18 12h4"/>' },
            { id: 'reports', path: '/app/reports', label: 'Métricas & Vendas', icon: '<line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/>' },
            { id: 'profile', path: '/app/profile', label: 'Minha Empresa & Perfil', icon: '<path d="M3 21h18M9 8h1m-1 4h1m-1 4h1m4-8h1m-1 4h1m-1 4h1M5 21V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v16"/>' },
            { id: 'academia', path: '/app/academia', label: 'Academia M2K', icon: '<path d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5"/>' },
            ...(AuthStore.isPlatformAdmin ? [{ id: 'admin-portal-link', path: '/admin', label: 'Portal SuperAdmin', icon: '<circle cx="12" cy="12" r="10"/><path d="M12 8v4M12 16h.01"/>' }] : [])
          ]
        }
      ];
      let navOpen = { operacao: true, vendas: true, gestao: true };
      try { navOpen = { ...navOpen, ...JSON.parse(localStorage.getItem('crm-nav-groups') || '{}') }; } catch (_) { /* keep the default */ }
      navGroups.forEach(group => { if (group.items.some(item => item.id === activeSection)) navOpen[group.id] = true; });

      const navHtml = navGroups.map(group => `
        <div class="crm-nav-group ${navOpen[group.id] ? '' : 'is-collapsed'}" data-group="${group.id}">
          <button type="button" class="crm-nav-group-title" data-nav-group="${group.id}" aria-expanded="${navOpen[group.id] ? 'true' : 'false'}">
            <span>${escapeHtml(group.title)}</span>
            <svg class="nav-group-chevron" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" aria-hidden="true"><polyline points="6 9 12 15 18 9"/></svg>
          </button>
          <div class="crm-nav-group-items">
            ${group.items.map(item => {
              const locked = !canOpenModule(item.id);
              const isActive = activeSection === item.id ||
                (item.id === 'leads' && ['contacts', 'organizations'].includes(activeSection)) ||
                (item.id === 'pipeline' && activeSection === 'opportunities') ||
                (item.id === 'attendance' && activeSection === 'inbox') ||
                (item.id === 'profile' && activeSection === 'branding');
              return `
              <${locked ? 'button type="button" data-upgrade="' + attr(item.id) + '"' : 'a'} ${locked ? '' : `href="${item.path}" data-link`} class="crm-nav-item ${locked ? 'locked' : isActive ? 'active' : ''}" title="${locked ? 'Recurso de um plano superior: clique para ver o benefício' : attr(item.label)}">
                <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">${item.icon}</svg>
                <span>${escapeHtml(item.label)}</span>
                ${locked ? '<span class="crm-nav-lock" aria-hidden="true">🔒</span>' : ''}
              </${locked ? 'button' : 'a'}>
            `; }).join('')}
          </div>
        </div>
      `).join('');

      container.innerHTML = `
        <div class="crm-layout">
          <!-- Mobile Sidebar Backdrop -->
          <div class="crm-sidebar-backdrop" id="crmSidebarBackdrop"></div>

          <!-- Sidebar -->
          <aside class="crm-sidebar" id="crmSidebar">
            <div class="crm-sidebar-header">
              <div class="crm-brand-lockup">
                <button type="button" class="crm-brand-mark nexus-brand-btn" id="sidebarCollapseBtn" aria-label="Recolher ou expandir o menu" aria-pressed="false" title="Clique na logo para recolher a barra lateral (Ctrl+B)">
                  <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true">
                    <path d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5"/>
                  </svg>
                  <svg class="nexus-chevron" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><rect x="3" y="4" width="18" height="16" rx="2"/><path d="M9 4v16"/></svg>
                </button>
                <a href="/app" data-link class="crm-brand-text" title="Nexus CRM Workspace">
                  <span class="crm-brand-name">NEXUS</span>
                  <span class="crm-brand-label">CRM OS</span>
                </a>
              </div>
            </div>

            <nav class="crm-sidebar-nav">
              ${navHtml}
            </nav>

            <div class="crm-sidebar-footer">
              <div class="user-profile-card">
                <button type="button" class="user-profile-trigger" id="crmProfileBtn" title="${attr(userDisplayName)} · Perfil e empresa">
                  <div class="user-avatar-wrapper">
                    ${avatarHtml(userAvatarUrl, userDisplayName)}
                    <span class="online-status-dot" title="Online"></span>
                  </div>
                  <div class="user-meta">
                    <span class="user-name" title="${escapeHtml(userDisplayName)}">${escapeHtml(userDisplayName)}</span>
                    <span class="user-tenant" title="${escapeHtml(tenantName)}">${escapeHtml(tenantName)}</span>
                  </div>
                </button>
                <button type="button" id="crmLogoutBtn" class="btn-icon logout-btn" title="Encerrar Sessão" aria-label="Encerrar sessão">
                  <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><polyline points="16 17 21 12 16 7"/><line x1="21" y1="12" x2="9" y2="12"/></svg>
                </button>
              </div>
            </div>
          </aside>

          <!-- Main Content View -->
          <div class="crm-main">
            <header class="crm-topbar">
              <div class="crm-topbar-left">
                <button type="button" class="btn-icon sidebar-toggle-btn" id="crmSidebarToggle">
                  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="3" y1="12" x2="21" y2="12"/><line x1="3" y1="6" x2="21" y2="6"/><line x1="3" y1="18" x2="21" y2="18"/></svg>
                </button>
                <h1 class="crm-page-title" id="crmHeaderTitle">
                  ${{
                    alerts: 'Central de Alertas',
                    orders: 'Pedidos ao Vivo',
                    agenda: 'Agenda ao Vivo',
                    app: 'Dashboard Operacional',
                    dashboard: 'Dashboard Operacional',
                    leads: 'Clientes',
                    contacts: 'Contatos',
                    organizations: 'Empresas & Contas',
                    pipeline: 'Pipelines de Vendas',
                    opportunities: 'Oportunidades Comerciais',
                    activities: 'Linha do Tempo de Atividades',
                    calendar: 'Calendário & Reuniões',
                    tasks: 'Tarefas & Compromissos',
                    inbox: 'Caixa de Entrada Unificada',
                    whatsapp: 'WhatsApp Corporativo',
                    email: 'E-mail Comercial',
                    templates: 'Modelos de Mensagem',
                    forms: 'Formulários & Captura',
                    'lead-sources': 'Fontes de Leads',
                    automation: 'Workflows & Automações',
                    executions: 'Histórico de Execuções',
                    ai: 'Assistente IA',
                    attendance: 'Atendimento Virtual',
                    reports: 'Relatórios & Performance',
                    products: 'Produtos & Serviços',
                    files: 'Documentos & Arquivos',
                    'custom-fields': 'Campos Customizados & Tags',
                    team: 'Equipe, Usuários & Funções',
                    integrations: 'Catálogo de Integrações',
                    profile: 'Perfil',
                    academia: 'Academia M2K Nexus — Cursos e Tutoriais em Vídeo',
                    workspace: 'Configurações do Workspace',
                    security: 'Segurança & Sessões',
                    audit: 'Logs de Auditoria'
                  }[activeSection] || capitalize(activeSection)}
                </h1>
              </div>

              <div class="crm-topbar-right">
                <a href="/app/alerts" data-link class="crm-alert-btn" id="crmAlertsBtn" aria-label="Central de Alertas" title="Central de Alertas">
                  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg>
                  <span class="crm-alert-count" id="crmAlertsCount" hidden>0</span>
                </a>
                <button type="button" class="quick-search-btn" id="quickSearchBtn" title="Busca Rápida ou Comando (Ctrl+K)">
                  <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
                  <span>Buscar ou Navegar</span>
                  <kbd>Ctrl K</kbd>
                </button>
                <button type="button" class="btn btn-secondary" style="padding:7px 14px; font-size:0.82rem;" id="crmLogoutHeaderBtn">
                  Sair
                </button>
              </div>
            </header>

            <main class="crm-content" id="crmContentBody">
              <!-- Dynamically populated -->
            </main>
          </div>
        </div>
      `;

      PlanGate.bindSidebar(document.querySelector('.crm-sidebar'));
      // Sidebar mobile drawer toggles
      const sidebar = document.getElementById('crmSidebar');
      const backdrop = document.getElementById('crmSidebarBackdrop');
      const toggleBtn = document.getElementById('crmSidebarToggle');

      const toggleSidebar = (state) => {
        const isOpen = state !== undefined ? state : !sidebar.classList.contains('open');
        sidebar.classList.toggle('open', isOpen);
        backdrop.classList.toggle('open', isOpen);
      };

      toggleBtn?.addEventListener('click', () => toggleSidebar());
      backdrop?.addEventListener('click', () => toggleSidebar(false));

      // Desktop collapse (icons only); preference persisted per browser.
      const COLLAPSE_KEY = 'crm-sidebar-collapsed';
      const collapseBtn = document.getElementById('sidebarCollapseBtn');
      const applyCollapsed = collapsed => {
        sidebar.classList.toggle('collapsed', collapsed);
        collapseBtn?.setAttribute('aria-pressed', String(collapsed));
        collapseBtn?.setAttribute('title', collapsed ? 'Clique na logo para expandir a barra lateral (Ctrl+B)' : 'Clique na logo para recolher a barra lateral (Ctrl+B)');
        sidebar.querySelectorAll('.crm-nav-item').forEach(item => {
          const label = item.querySelector('span')?.textContent?.trim();
          if (collapsed) { item.dataset.fullTitle ??= item.getAttribute('title') || ''; item.setAttribute('title', label || ''); }
          else if (item.dataset.fullTitle !== undefined) { item.setAttribute('title', item.dataset.fullTitle); }
        });
      };
      let startCollapsed = false;
      try { startCollapsed = localStorage.getItem(COLLAPSE_KEY) === '1'; } catch (_) { /* storage unavailable */ }
      applyCollapsed(startCollapsed);
      const toggleCollapsed = () => {
        const next = !sidebar.classList.contains('collapsed');
        applyCollapsed(next);
        try { localStorage.setItem(COLLAPSE_KEY, next ? '1' : '0'); } catch (_) { /* ignore */ }
      };
      collapseBtn?.addEventListener('click', toggleCollapsed);
      document.querySelectorAll('[data-nav-group]').forEach(button => button.addEventListener('click', () => {
        const group = button.closest('.crm-nav-group');
        const collapsed = group.classList.toggle('is-collapsed');
        button.setAttribute('aria-expanded', String(!collapsed));
        navOpen[button.dataset.navGroup] = !collapsed;
        try { localStorage.setItem('crm-nav-groups', JSON.stringify(navOpen)); } catch (_) { /* ignore */ }
      }));
      document.addEventListener('keydown', e => {
        if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey && e.key.toLowerCase() === 'b' && window.matchMedia('(min-width: 901px)').matches) {
          e.preventDefault();
          toggleCollapsed();
        }
      });
      document.getElementById('crmProfileBtn')?.addEventListener('click', () => Router.navigate('/app/profile'));
      // Global floating hub (persists across routes; mounted once on <body>).
      if (canOpenModule('whatsapp')) Views.initFloatingWaHub(); else Views.unmountWaHub();
      OrderWatch.start();

      // Global Command Palette Trigger
      document.getElementById('quickSearchBtn')?.addEventListener('click', () => Views.openCommandPalette());

      // Key shortcut Ctrl+K or Cmd+K
      window.onkeydown = (e) => {
        if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
          e.preventDefault();
          Views.openCommandPalette();
        }
      };

      // Logout triggers
      const doLogout = async () => {
        const confirmed = await confirmModal({
          title: 'Encerrar Sessão',
          message: 'Deseja realmente sair da sua conta?',
          confirmText: 'Sair da Conta',
          cancelText: 'Cancelar',
          isDestructive: true
        });
        if (confirmed) {
          await Api.auth.logout();
          Router.navigate('/');
        }
      };

      document.getElementById('crmLogoutBtn')?.addEventListener('click', doLogout);
      document.getElementById('crmLogoutHeaderBtn')?.addEventListener('click', doLogout);

      // Render Section Content
      if (activeSection !== 'whatsapp' && activeSection !== 'email' && window.__waPoll) {
        clearInterval(window.__waPoll);
        window.__waPoll = null;
      }
      const contentBody = document.getElementById('crmContentBody');
      if (currentModuleLocked) {
        contentBody.innerHTML = PlanGate.lockedCardHtml(activeSection);
      }
      else if (activeSection === 'academia') {
        if (window.Academia) {
          window.Academia.render(contentBody, route.lessonId || '');
        } else {
          Views.renderModulePlaceholder(contentBody, 'academia');
        }
      }
      else if (activeSection === 'alerts') Views.renderAlerts(contentBody);
      else if (activeSection === 'cash') Views.renderCash(contentBody);
      else if (activeSection === 'orders') Views.renderOrders(contentBody);
      else if (activeSection === 'agenda') Views.renderAgenda(contentBody);
      else if (activeSection === 'leads') Views.renderLeads(contentBody);
      else if (activeSection === 'contacts') Views.renderContacts(contentBody);
      else if (activeSection === 'organizations') Views.renderOrganizations(contentBody);
      else if (activeSection === 'pipeline') Views.renderPipeline(contentBody);
      else if (activeSection === 'opportunities') Views.renderOpportunities(contentBody);
      else if (activeSection === 'activities') Views.renderActivities(contentBody);
      else if (activeSection === 'dashboard' || activeSection === 'app') {
        if (typeof Views.renderDashboard === 'function') {
          Views.renderDashboard(contentBody);
        } else {
          Views.renderModulePlaceholder(contentBody, 'dashboard');
        }
      } else if (activeSection === 'calendar' && typeof Views.renderCalendar === 'function') Views.renderCalendar(contentBody);
      else if (activeSection === 'tasks' && typeof Views.renderTasks === 'function') Views.renderTasks(contentBody);
      else if (activeSection === 'products' && typeof Views.renderProducts === 'function') Views.renderProducts(contentBody);
      else if (activeSection === 'cash' && typeof Views.renderCash === 'function') Views.renderCash(contentBody);
      else if (LIVE_MODULES[activeSection]) Views.renderConnectedModule(contentBody, activeSection);
      else if ((activeSection === 'whatsapp' || activeSection === 'email') && typeof Views.renderInbox === 'function') Views.renderInbox(contentBody);
      else if (activeSection === 'templates' && typeof Views.renderTemplates === 'function') Views.renderTemplates(contentBody);
      else if (activeSection === 'forms' && typeof Views.renderForms === 'function') Views.renderForms(contentBody);
      else if (activeSection === 'automation' && typeof Views.renderAutomation === 'function') Views.renderAutomation(contentBody);
      else if (activeSection === 'ai' && typeof Views.renderAi === 'function') Views.renderAi(contentBody);
      else if (activeSection === 'attendance' && typeof Views.renderAttendance === 'function') Views.renderAttendance(contentBody);
      else if (activeSection === 'files' && typeof Views.renderFiles === 'function') Views.renderFiles(contentBody);
      else if (activeSection === 'reports' && typeof Views.renderReports === 'function') Views.renderReports(contentBody);
      else if (activeSection === 'custom-fields' && typeof Views.renderCustomFields === 'function') Views.renderCustomFields(contentBody);
      else if (activeSection === 'team' && typeof Views.renderTeam === 'function') Views.renderTeam(contentBody);
      else if (activeSection === 'integrations' && typeof Views.renderIntegrations === 'function') Views.renderIntegrations(contentBody);
      else if (activeSection === 'branding') Views.renderBranding(contentBody);
      else if (activeSection === 'profile') Views.renderProfile(contentBody);
      else if (activeSection === 'workspace' && typeof Views.renderWorkspace === 'function') Views.renderWorkspace(contentBody);
      else Views.renderModulePlaceholder(contentBody, activeSection);
    },

    // -----------------------------------------------------------------------
    // COMMAND PALETTE / GLOBAL SEARCH MODAL
    // -----------------------------------------------------------------------
    openCommandPalette() {
      const existing = document.getElementById('commandPaletteModal');
      if (existing) { existing.remove(); return; }

      const backdrop = document.createElement('div');
      backdrop.id = 'commandPaletteModal';
      backdrop.className = 'command-palette-backdrop';

      const items = [
        { group: 'Navegação Rápida', title: 'Pedidos ao Vivo', hint: 'Esteira operacional do dia e entregas', path: '/app/orders' },
        { group: 'Navegação Rápida', title: 'Agenda ao Vivo', hint: 'Agendamentos de serviços em tempo real', path: '/app/agenda' },
        { group: 'Navegação Rápida', title: 'Central de Alertas', hint: 'Transbordo humano, pedidos pendentes e avisos', path: '/app/alerts' },
        { group: 'Navegação Rápida', title: 'Caixa Diário', hint: 'Recebimentos no balcão, Pix, dinheiro e cartões', path: '/app/cash' },
        { group: 'Navegação Rápida', title: 'WhatsApp', hint: 'Conexão e canal corporativo do WhatsApp', path: '/app/whatsapp' },
        { group: 'Navegação Rápida', title: 'Atendimento & Inbox', hint: 'Regras da IA, horários de atendimento e mensagens', path: '/app/attendance' },
        { group: 'Navegação Rápida', title: 'Vitrine & Catálogo', hint: 'Produtos, serviços e itens da vitrine', path: '/app/products' },
        { group: 'Navegação Rápida', title: 'Clientes', hint: 'Listagem e qualificação de clientes (CRM)', path: '/app/leads' },
        { group: 'Navegação Rápida', title: 'Funil Comercial', hint: 'Kanban comercial de oportunidades', path: '/app/pipeline' },
        { group: 'Navegação Rápida', title: 'Assistente IA', hint: 'Como a IA responde, personalidade e regras', path: '/app/ai' },
        { group: 'Navegação Rápida', title: 'Métricas & Vendas', hint: 'Relatórios de receita e conversão', path: '/app/reports' },
        { group: 'Navegação Rápida', title: 'Minha Empresa & Perfil', hint: 'Dados da empresa, logo e preferências', path: '/app/profile' },
        { group: 'Navegação Rápida', title: 'Academia M2K Nexus', hint: 'Aulas em vídeo, tutoriais e treinamentos', path: '/app/academia' },
        { group: 'Ações Rápidas (Real)', title: 'Novo Lead', hint: 'Cadastrar lead no tenant', action: () => { Router.navigate('/app/leads'); setTimeout(() => document.getElementById('createLeadBtn')?.click(), 300); } },
        { group: 'Ações Rápidas (Real)', title: 'Nova Atividade', hint: 'Registrar histórico', action: () => { Views.activityForm(); } }
      ];

      backdrop.innerHTML = `
        <div class="command-palette" role="dialog" aria-modal="true">
          <div class="command-palette-header">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
            <input type="text" class="command-palette-input" id="commandPaletteInput" placeholder="Digite para navegar ou buscar comando..." autofocus />
            <kbd class="command-palette-kbd">ESC para fechar</kbd>
          </div>
          <div class="command-palette-results" id="commandPaletteResults">
            <!-- Populated dynamically -->
          </div>
        </div>
      `;

      document.body.appendChild(backdrop);

      const input = document.getElementById('commandPaletteInput');
      const resultsContainer = document.getElementById('commandPaletteResults');

      const renderResults = (query = '') => {
        const q = query.toLowerCase().trim();
        const filtered = items.filter(x => !q || x.title.toLowerCase().includes(q) || x.hint.toLowerCase().includes(q));

        if (!filtered.length) {
          resultsContainer.innerHTML = `<div style="padding:24px; text-align:center; color:var(--titanium-500); font-size:0.88rem;">Nenhum comando ou módulo encontrado.</div>`;
          return;
        }

        let html = '';
        let lastGroup = '';
        filtered.forEach((item, idx) => {
          if (item.group !== lastGroup) {
            html += `<div class="command-palette-group-label">${escapeHtml(item.group)}</div>`;
            lastGroup = item.group;
          }
          html += `
            <div class="command-palette-item ${idx === 0 ? 'selected' : ''}" data-idx="${idx}">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="9 18 15 12 9 6"/></svg>
              <div class="item-title">${escapeHtml(item.title)}</div>
              <div class="item-hint">${escapeHtml(item.hint)}</div>
            </div>
          `;
        });

        resultsContainer.innerHTML = html;

        resultsContainer.querySelectorAll('.command-palette-item').forEach(el => {
          el.addEventListener('click', () => {
            const idx = Number(el.dataset.idx);
            const selected = filtered[idx];
            backdrop.remove();
            if (selected.path) {
              Router.navigate(selected.path);
            } else if (selected.action) {
              selected.action();
            }
          });
        });
      };

      renderResults('');

      input.addEventListener('input', (e) => renderResults(e.target.value));

      backdrop.addEventListener('click', (e) => {
        if (e.target === backdrop) backdrop.remove();
      });

      const handleKey = (e) => {
        if (e.key === 'Escape') {
          backdrop.remove();
          window.removeEventListener('keydown', handleKey);
        } else if (e.key === 'Enter') {
          const selected = resultsContainer.querySelector('.command-palette-item.selected');
          if (selected) {
            selected.click();
            window.removeEventListener('keydown', handleKey);
          }
        }
      };
      window.addEventListener('keydown', handleKey);
    },

    // -----------------------------------------------------------------------
    // CRM DASHBOARD VIEW (Operational Metrics, Pipeline Summary, Events)
    // -----------------------------------------------------------------------
    async renderDashboard(container) {
      const ico = d => `<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${d}</svg>`;
      const KPI_ICONS = [
        ico('<path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>'),
        ico('<path d="M3 17l6-6 4 4 8-8"/><path d="M14 7h7v7"/>'),
        ico('<circle cx="12" cy="12" r="9"/><path d="M8 12.5l2.7 2.7L16 9.5"/>'),
        ico('<path d="M19 5L5 19"/><circle cx="7" cy="7" r="2.5"/><circle cx="17" cy="17" r="2.5"/>')
      ];
      // First name, skipping a leading title ("Dr. Roberto Mendes" -> "Roberto").
      const nameParts = String(AuthStore.user?.displayName || '').trim().split(/\s+/).filter(Boolean);
      const first = (nameParts.find(part => !/^(dr|dra|sr|sra|prof|profa|eng)\.?$/i.test(part)) || nameParts[0] || '');
      const hour = new Date().getHours();
      const greeting = hour < 12 ? 'Bom dia' : hour < 18 ? 'Boa tarde' : 'Boa noite';
      const today = new Date().toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long' });
      const tenantModules = AuthStore.activeTenant?.enabledModules ?? 0;
      const shortcuts = [
        ['pipeline', 'Pipeline', '<path d="M3 5h4v14H3zM10 5h4v9h-4zM17 5h4v6h-4z"/>'],
        ['leads', 'Leads', '<path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/>'],
        ['calendar', 'Calendário', '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/>'],
        ['attendance', 'Atendimento Virtual', '<path d="M3 18v-6a9 9 0 0 1 18 0v6"/><path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z"/>']
      ].filter(([id]) => AuthStore.isPlatformAdmin || hasPlanModule(id, tenantModules));

      container.innerHTML = `
        <div class="dash">
          <header class="dash-hero">
            <div>
              <h2>${greeting}${first ? `, ${escapeHtml(first)}` : ''}</h2>
              <p>${escapeHtml(today.charAt(0).toUpperCase() + today.slice(1))}</p>
            </div>
            <nav class="dash-shortcuts" aria-label="Atalhos">
              ${shortcuts.map(([id, label, path]) => `<a href="/app/${id}" data-link class="dash-shortcut"><svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${path}</svg>${escapeHtml(label)}</a>`).join('')}
            </nav>
          </header>

          <section id="dashboardMetricsContainer" class="dash-kpis" aria-label="Indicadores">
            ${[0, 1, 2, 3].map(() => '<article class="dash-kpi is-loading"><span class="dash-kpi-icon"></span><div><small>&nbsp;</small><strong>&nbsp;</strong><em>&nbsp;</em></div></article>').join('')}
          </section>

          <div class="dash-columns">
            <section class="data-card dash-card">
              <div class="dash-card-head">
                <div><h3>Funil de vendas</h3><p>Negócios por etapa do pipeline</p></div>
                <a href="/app/pipeline" data-link class="dash-link">Abrir pipeline →</a>
              </div>
              <div id="dashboardFunnelContainer" class="dash-stages"><p class="dash-empty">Carregando...</p></div>
            </section>

            <section class="data-card dash-card">
              <div class="dash-card-head">
                <div><h3>Próximas ações</h3><p>Tarefas pendentes</p></div>
                <a href="/app/tasks" data-link class="dash-link">Ver tarefas →</a>
              </div>
              <div id="dashboardTasksContainer" class="dash-list"><p class="dash-empty">Carregando...</p></div>
            </section>
          </div>

          <section class="data-card dash-card">
            <div class="dash-card-head">
              <div><h3>Atividade recente</h3><p>O que aconteceu por último no CRM</p></div>
              <a href="/app/activities" data-link class="dash-link">Ver linha do tempo →</a>
            </div>
            <div id="dashboardEventsContainer" class="dash-feed"><p class="dash-empty">Carregando...</p></div>
          </section>
        </div>`;

      const $ = id => document.getElementById(id);
      const empty = (message, cta) => `<div class="dash-empty"><p>${escapeHtml(message)}</p>${cta ? `<a href="${cta[0]}" data-link class="btn btn-secondary">${escapeHtml(cta[1])}</a>` : ''}</div>`;
      // The API returns some fixed placeholder text (variation %, cycle days, a fake lead-source split, a generic owner).
      // None of it is shown: only values the CRM really computed reach the screen.
      const KPI_LABELS = { 'Deals Ganhos (Mês)': 'Negócios ganhos' };
      const kpiNote = m => m.label === 'Taxa de Conversão'
        ? 'Ganhos sobre negócios encerrados'
        : String(m.subtext || '').replace(' recentemente', '');
      const PRIORITY = { high: ['Alta', 'is-high'], medium: ['Média', 'is-medium'], low: ['Baixa', 'is-low'] };
      const GENERIC_ENTITY = ['CRM Timeline', 'Painel CRM'];

      try {
        const data = await Api.request('/api/crm/dashboard');

        const kpis = $('dashboardMetricsContainer');
        if (kpis) {
          kpis.innerHTML = (data.summary || []).map((m, i) => `
            <article class="dash-kpi">
              <span class="dash-kpi-icon">${KPI_ICONS[i] || KPI_ICONS[0]}</span>
              <div><small>${escapeHtml(KPI_LABELS[m.label] || m.label)}</small><strong>${escapeHtml(m.value)}</strong><em>${escapeHtml(kpiNote(m))}</em></div>
            </article>`).join('');
        }

        const funnel = $('dashboardFunnelContainer');
        if (funnel) {
          const stages = data.funnel || [];
          funnel.innerHTML = stages.length ? stages.map((f, i) => {
            const width = Math.min(100, Math.max(0, Number(f.percentage) || 0));
            return `<div class="dash-stage">
              <div class="dash-stage-top"><span class="dash-stage-name"><i>${i + 1}</i>${escapeHtml(f.stage)}</span><span class="dash-stage-count">${f.count} ${Number(f.count) === 1 ? 'negócio' : 'negócios'}</span><strong>${escapeHtml(f.value)}</strong></div>
              <div class="dash-bar"><span style="width:${f.count ? Math.max(width, 3) : 0}%"></span></div>
            </div>`;
          }).join('') : empty('Nenhum negócio no pipeline ainda.', ['/app/pipeline', 'Abrir pipeline']);
        }

        const tasks = $('dashboardTasksContainer');
        if (tasks) {
          const list = data.upcomingTasks || [];
          tasks.innerHTML = list.length ? list.map(t => {
            const [label, cls] = PRIORITY[String(t.priority || '').toLowerCase()] || ['', ''];
            return `<div class="dash-row"><span class="dash-dot ${cls}" title="${attr(label ? `Prioridade ${label.toLowerCase()}` : '')}"></span><div><strong>${escapeHtml(t.title)}</strong><small>${escapeHtml(t.due)}</small></div></div>`;
          }).join('') : empty('Nenhuma tarefa pendente. Tudo em dia.', ['/app/tasks', 'Criar tarefa']);
        }

        const feed = $('dashboardEventsContainer');
        if (feed) {
          const list = (data.recentEvents || []).filter(ev => String(ev.type).toLowerCase() !== 'system');
          feed.innerHTML = list.length ? list.map(ev => `
            <div class="dash-feed-item"><span class="dash-feed-dot"></span><div><strong>${escapeHtml(ev.title)}</strong>${ev.entity && !GENERIC_ENTITY.includes(ev.entity) ? `<small>${escapeHtml(ev.entity)}${ev.amount ? ` · ${escapeHtml(ev.amount)}` : ''}</small>` : ''}</div><time>${escapeHtml(ev.time)}</time></div>`).join('')
            : empty('Nenhuma atividade registrada ainda.', ['/app/activities', 'Registrar atividade']);
        }
      } catch (err) {
        // One clear message in the first panel; the others stay quiet instead of repeating the error.
        const kpis = $('dashboardMetricsContainer'); if (kpis) kpis.innerHTML = '';
        const funnel = $('dashboardFunnelContainer');
        if (funnel) funnel.innerHTML = `<div class="dash-empty"><p>Não foi possível carregar os indicadores: ${escapeHtml(err.message)}</p><button type="button" class="btn btn-secondary" data-dash-retry>Tentar de novo</button></div>`;
        ['dashboardTasksContainer', 'dashboardEventsContainer'].forEach(id => { const n = $(id); if (n) n.innerHTML = '<p class="dash-empty">—</p>'; });
        container.querySelectorAll('[data-dash-retry]').forEach(b => b.addEventListener('click', () => Views.renderDashboard(container)));
      }
    },

    // -----------------------------------------------------------------------
    // CRM CALENDAR VIEW (real scheduling API)
    // -----------------------------------------------------------------------
    async renderCalendar(container) {
      const HOUR_START = 7;
      const HOUR_END = 20;
      const HOUR_PX = 56;
      let cursor = new Date();
      let view = 'month';
      let rawEvents = [];
      let clock = null;
      const filter = { scope: 'all', kind: 'all' };
      const dateKey = date => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
      const localInput = date => `${dateKey(date)}T${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`;
      const parseKey = key => { const [y, m, d] = key.split('-').map(Number); return new Date(y, m - 1, d); };
      const withMinutes = (day, minutes) => new Date(day.getFullYear(), day.getMonth(), day.getDate(), Math.floor(minutes / 60), minutes % 60);
      const typeNames = ['Reunião', 'Ligação', 'Demonstração', 'Follow-up', 'Interno'];
      const KIND_BY_TYPE = ['meeting', 'call', 'demo', 'followup', 'internal'];
      const KIND_NAMES = { meeting: 'Reunião', call: 'Ligação', demo: 'Demonstração', followup: 'Follow-up', internal: 'Interno', catalog: 'Catálogo' };
      // Catalog orders are created by the backend as "[Catálogo] <cliente> — <serviço>".
      const kindOf = ev => /^\[cat[áa]logo\]/i.test(ev.title || '') ? 'catalog' : (KIND_BY_TYPE[Number(ev.type)] || 'meeting');
      const hhmm = value => new Date(value).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
      const minutesOf = value => { const d = new Date(value); return d.getHours() * 60 + d.getMinutes(); };
      const clientOf = ev => (kindOf(ev) === 'catalog' && ev.leadName) ? ev.leadName : ev.title;

      container.innerHTML = `
        <div class="calendar-workspace">
          <div class="capability-explainer"><span class="crm-nav-badge badge-real">Real</span><div><strong>Funciona agora</strong><p>${escapeHtml(MODULE_STATUS.calendar.working)}</p></div><div><strong>Ainda não funciona nesta tela</strong><p>${escapeHtml(MODULE_STATUS.calendar.missing)}</p></div></div>
          <div class="calendar-header-actions">
            <div>
              <h3>Agenda & Reuniões</h3>
              <p>Compromissos, atendimentos e pedidos agendados pelo catálogo.</p>
            </div>
            <div class="cal-toolbar">
              <div class="calendar-period-nav">
                <button type="button" class="btn btn-secondary" id="calendarPrev" aria-label="Período anterior">‹</button>
                <strong id="calendarPeriodLabel"></strong>
                <button type="button" class="btn btn-secondary" id="calendarNext" aria-label="Próximo período">›</button>
                <button type="button" class="btn btn-secondary" id="calendarToday">Hoje</button>
              </div>
              <div class="calendar-view-toggle">
                <button type="button" class="calendar-view-btn active" data-view="month">Mês</button>
                <button type="button" class="calendar-view-btn" data-view="week">Semana</button>
                <button type="button" class="calendar-view-btn" data-view="day">Dia</button>
              </div>
              <button type="button" class="btn btn-emerald" id="newCalendarEventBtn">+ Novo Agendamento</button>
            </div>
          </div>

          <div class="cal-stats" id="calStats" aria-live="polite"></div>

          <div class="cal-filters">
            <div class="cal-chipset" data-filter="scope" role="group" aria-label="Filtro de agenda">
              <button type="button" class="cal-chip active" data-value="all">Todos</button>
              <button type="button" class="cal-chip" data-value="mine">Minha agenda</button>
              <button type="button" class="cal-chip kind-catalog" data-value="catalog">Pedidos do catálogo</button>
            </div>
            <div class="cal-chipset" data-filter="kind" role="group" aria-label="Filtro por tipo">
              <button type="button" class="cal-chip active" data-value="all">Todos os tipos</button>
              ${['meeting', 'call', 'demo', 'followup', 'internal'].map(k => `<button type="button" class="cal-chip kind-${k}" data-value="${k}">${KIND_NAMES[k]}</button>`).join('')}
            </div>
          </div>

          <div class="cal-surface" id="calendarGridContainer">
            <div class="state-box"><span class="spinner"></span><h4>Carregando agenda...</h4></div>
          </div>
        </div>
      `;

      const period = () => {
        let start;
        let count;
        if (view === 'day') {
          start = new Date(cursor.getFullYear(), cursor.getMonth(), cursor.getDate());
          count = 1;
        } else if (view === 'week') {
          start = new Date(cursor.getFullYear(), cursor.getMonth(), cursor.getDate() - cursor.getDay());
          count = 7;
        } else {
          const first = new Date(cursor.getFullYear(), cursor.getMonth(), 1);
          start = new Date(first.getFullYear(), first.getMonth(), 1 - first.getDay());
          const last = new Date(cursor.getFullYear(), cursor.getMonth() + 1, 0);
          count = Math.ceil((first.getDay() + last.getDate()) / 7) * 7;
        }
        const days = Array.from({ length: count }, (_, index) => new Date(start.getFullYear(), start.getMonth(), start.getDate() + index));
        const end = new Date(days[days.length - 1].getFullYear(), days[days.length - 1].getMonth(), days[days.length - 1].getDate(), 23, 59, 59, 999);
        return { start, end, days };
      };

      const visibleEvents = () => rawEvents.filter(ev => {
        const kind = kindOf(ev);
        if (filter.scope === 'mine' && ev.organizerId !== AuthStore.user?.id) return false;
        if (filter.scope === 'catalog' && kind !== 'catalog') return false;
        if (filter.kind !== 'all' && kind !== filter.kind) return false;
        return true;
      });

      const chipHtml = ev => `<button type="button" class="cal-chipev kind-${kindOf(ev)}" data-event="${attr(ev.id)}" title="${attr(ev.title)}"><b>${hhmm(ev.startAt)}</b> ${escapeHtml(clientOf(ev))}</button>`;

      const monthHtml = (days, byDay, todayK) => `
        <div class="calendar-grid cal-month">
          ${['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'].map(d => `<div class="calendar-weekday">${d}</div>`).join('')}
          ${days.map(day => {
            const key = dateKey(day);
            const list = byDay[key] || [];
            const shown = list.slice(0, 3);
            const more = list.length - shown.length;
            return `<div class="calendar-cell ${key === todayK ? 'today' : ''} ${day.getMonth() !== cursor.getMonth() ? 'outside-month' : ''}" data-date="${key}">
              <button type="button" class="calendar-date-number cal-daylink" data-day="${key}" aria-label="Abrir ${day.toLocaleDateString('pt-BR', { dateStyle: 'long' })}">${day.getDate()}</button>
              <div class="calendar-cell-events">${shown.map(chipHtml).join('')}${more > 0 ? `<button type="button" class="cal-more" data-day="${key}">+${more} mais</button>` : ''}</div>
            </div>`;
          }).join('')}
        </div>`;

      // Overlapping events share the column width (lanes within each overlapping cluster).
      const layoutLanes = list => {
        const items = list.map(ev => ({ ev, s: minutesOf(ev.startAt), e: Math.max(minutesOf(ev.endAt), minutesOf(ev.startAt) + 30) }))
          .sort((a, b) => a.s - b.s || b.e - a.e);
        const placed = [];
        let cluster = [];
        let clusterEnd = -1;
        const flush = () => {
          const lanes = [];
          cluster.forEach(item => {
            let lane = lanes.findIndex(end => end <= item.s);
            if (lane < 0) { lane = lanes.length; lanes.push(0); }
            lanes[lane] = item.e;
            item.lane = lane;
          });
          cluster.forEach(item => { item.lanes = lanes.length; placed.push(item); });
          cluster = [];
        };
        items.forEach(item => {
          if (cluster.length && item.s >= clusterEnd) flush();
          cluster.push(item);
          clusterEnd = Math.max(clusterEnd, item.e);
        });
        if (cluster.length) flush();
        return placed;
      };

      const timeGridHtml = (days, byDay, todayK) => {
        const hours = Array.from({ length: HOUR_END - HOUR_START }, (_, i) => HOUR_START + i);
        const inGrid = ev => { const m = minutesOf(ev.startAt); return m >= HOUR_START * 60 && m < HOUR_END * 60; };
        const offHours = days.flatMap(day => (byDay[dateKey(day)] || []).filter(ev => !inGrid(ev)));
        return `
          <div class="cal-tg-scroll" id="calScroll">
            <div class="cal-tg" style="--cal-days:${days.length}; --hour-px:${HOUR_PX}px;">
              <div class="cal-tg-head">
                <div class="cal-tg-corner"></div>
                ${days.map(day => `<button type="button" class="cal-tg-dayhead ${dateKey(day) === todayK ? 'today' : ''}" data-day="${dateKey(day)}"><span>${day.toLocaleDateString('pt-BR', { weekday: 'short' })}</span><strong>${day.getDate()}</strong></button>`).join('')}
              </div>
              ${offHours.length ? `<div class="cal-tg-off"><span>Fora de 07h–20h:</span>${offHours.map(chipHtml).join('')}</div>` : ''}
              <div class="cal-tg-body" style="height:${(HOUR_END - HOUR_START) * HOUR_PX}px">
                <div class="cal-tg-gutter">${hours.map(h => `<div class="cal-tg-hour"><span>${String(h).padStart(2, '0')}:00</span></div>`).join('')}</div>
                ${days.map(day => {
                  const key = dateKey(day);
                  const blocks = layoutLanes((byDay[key] || []).filter(inGrid)).map(({ ev, s, e, lane, lanes }) => {
                    const top = (s - HOUR_START * 60) / 60 * HOUR_PX;
                    const height = Math.max(24, (Math.min(e, HOUR_END * 60) - s) / 60 * HOUR_PX - 2);
                    const kind = kindOf(ev);
                    return `<button type="button" class="cal-event kind-${kind}" data-event="${attr(ev.id)}" title="${attr(ev.title)}" style="top:${top}px;height:${height}px;left:calc(${lane / lanes * 100}% + 2px);width:calc(${100 / lanes}% - 4px);">
                      <b>${hhmm(ev.startAt)}–${hhmm(ev.endAt)}</b><span>${escapeHtml(clientOf(ev))}</span>${kind === 'catalog' && ev.opportunityAmount != null ? `<em>${money(ev.opportunityAmount, ev.opportunityCurrency)}</em>` : ''}
                    </button>`;
                  }).join('');
                  return `<div class="cal-tg-col ${key === todayK ? 'today' : ''}" data-date="${key}" aria-label="${day.toLocaleDateString('pt-BR', { dateStyle: 'full' })}">${blocks}</div>`;
                }).join('')}
              </div>
            </div>
          </div>`;
      };

      const goToDay = key => {
        cursor = parseKey(key);
        view = 'day';
        container.querySelectorAll('.calendar-view-btn').forEach(b => b.classList.toggle('active', b.dataset.view === 'day'));
        load();
      };

      const startClock = grid => {
        const place = () => {
          if (!container.isConnected) { clearInterval(clock); return; }
          grid.querySelectorAll('.cal-now').forEach(n => n.remove());
          const col = grid.querySelector('.cal-tg-col.today');
          const now = new Date();
          const minutes = now.getHours() * 60 + now.getMinutes();
          if (!col || minutes < HOUR_START * 60 || minutes >= HOUR_END * 60) return;
          const line = document.createElement('div');
          line.className = 'cal-now';
          line.style.top = `${(minutes - HOUR_START * 60) / 60 * HOUR_PX}px`;
          line.title = `Agora · ${hhmm(now)}`;
          col.appendChild(line);
        };
        place();
        clock = setInterval(place, 60000);
      };

      const draw = () => {
        const grid = container.querySelector('#calendarGridContainer');
        const { days } = period();
        const events = visibleEvents();
        const todayK = dateKey(new Date());
        const byDay = {};
        events.forEach(ev => { (byDay[dateKey(new Date(ev.startAt))] ||= []).push(ev); });
        grid.innerHTML = (view === 'month' ? monthHtml(days, byDay, todayK) : timeGridHtml(days, byDay, todayK))
          + (events.length ? '' : '<p class="cal-empty">Nenhum compromisso neste período com os filtros atuais. Clique em um dia ou horário para agendar.</p>');

        grid.querySelectorAll('[data-event]').forEach(el => el.addEventListener('click', e => { e.stopPropagation(); openDetail(el.dataset.event); }));
        grid.querySelectorAll('[data-day]').forEach(el => el.addEventListener('click', e => { e.stopPropagation(); goToDay(el.dataset.day); }));
        grid.querySelectorAll('.calendar-cell[data-date]').forEach(cell => cell.addEventListener('click', () => openForm(null, withMinutes(parseKey(cell.dataset.date), 9 * 60))));
        grid.querySelectorAll('.cal-tg-col').forEach(col => col.addEventListener('click', e => {
          if (e.target.closest('[data-event]')) return;
          const offset = e.clientY - col.getBoundingClientRect().top;
          const minutes = Math.min(HOUR_START * 60 + Math.floor(offset / HOUR_PX * 2) * 30, HOUR_END * 60 - 30);
          openForm(null, withMinutes(parseKey(col.dataset.date), minutes));
        }));
        if (view !== 'month') {
          startClock(grid);
          const scroller = grid.querySelector('#calScroll');
          const now = new Date();
          const anchor = dateKey(now) === dateKey(cursor) || view === 'week' ? Math.max(0, now.getHours() * 60 - 120 - HOUR_START * 60) : 60;
          if (scroller) scroller.scrollTop = anchor / 60 * HOUR_PX;
        }
      };

      const loadStats = async () => {
        const box = container.querySelector('#calStats');
        if (!box) return;
        try {
          const from = new Date();
          from.setHours(0, 0, 0, 0);
          const to = new Date(from.getFullYear(), from.getMonth(), from.getDate() + 7, 23, 59, 59);
          const evs = await Api.crm.calendar.list({ startFrom: from.toISOString(), startTo: to.toISOString() });
          const todayK = dateKey(new Date());
          const next = evs.find(e => new Date(e.endAt) >= new Date());
          const nextLabel = next ? `${new Date(next.startAt).toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' })} ${hhmm(next.startAt)} · ${clientOf(next)}` : 'Nenhum';
          box.innerHTML = [
            ['Atendimentos hoje', evs.filter(e => dateKey(new Date(e.startAt)) === todayK).length],
            ['Próximos 7 dias', evs.length],
            ['Pedidos do catálogo (7 dias)', evs.filter(e => kindOf(e) === 'catalog').length],
            ['Próximo compromisso', nextLabel]
          ].map(([label, value]) => `<div class="cal-stat"><span>${escapeHtml(label)}</span><strong>${escapeHtml(String(value))}</strong></div>`).join('');
        } catch (_) { box.innerHTML = ''; }
      };

      const load = async () => {
        clearInterval(clock);
        const grid = container.querySelector('#calendarGridContainer');
        loading(grid, 'Carregando agenda...');
        const { start, end } = period();
        const label = view === 'month'
          ? cursor.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' })
          : view === 'day'
            ? cursor.toLocaleDateString('pt-BR', { dateStyle: 'full' })
            : `${start.toLocaleDateString('pt-BR')} – ${end.toLocaleDateString('pt-BR')}`;
        container.querySelector('#calendarPeriodLabel').textContent = label;
        try {
          rawEvents = await Api.crm.calendar.list({ startFrom: start.toISOString(), startTo: end.toISOString() });
          draw();
        } catch (err) {
          errorState(grid, err);
        }
        loadStats();
      };

      const openDetail = async id => {
        try {
          const ev = await Api.crm.calendar.get(id);
          const kind = kindOf(ev);
          const phone = String(ev.leadPhone || '').replace(/\D/g, '');
          const waNumber = phone.length >= 10 && phone.length <= 11 ? `55${phone}` : (phone.length >= 12 ? phone : '');
          const waText = encodeURIComponent(`Olá${ev.leadName ? ', ' + ev.leadName : ''}! Falando sobre o agendamento "${ev.title}" em ${formatDate(ev.startAt)}.`);
          const otherLinks = [['Contato', ev.contactId], ['Empresa', ev.organizationId]].filter(([, value]) => value).map(([label]) => label).join(', ');
          openModal(ev.title, `
            <div class="cal-detail-head"><span class="cal-kind kind-${kind}">${escapeHtml(KIND_NAMES[kind])}</span><span class="status-pill ${ev.isCancelled ? 'suspended' : 'active'}">${ev.isCancelled ? 'Cancelado' : 'Agendado'}</span></div>
            <div class="detail-grid">
              ${detailItem('Início', formatDate(ev.startAt))}
              ${detailItem('Término', formatDate(ev.endAt))}
              ${detailItem('Cliente (lead)', ev.leadName || 'Nenhum')}
              ${detailItem('Telefone', ev.leadPhone || '-')}
              ${detailItem('Oportunidade', ev.opportunityTitle || 'Nenhuma')}
              ${detailItem('Valor', ev.opportunityAmount != null ? money(ev.opportunityAmount, ev.opportunityCurrency) : '-')}
              ${detailItem('Organizador', ev.organizerId === AuthStore.user?.id ? AuthStore.user.displayName : (ev.organizerId ? 'Outro usuário' : 'Sem responsável'))}
              ${otherLinks ? detailItem('Outros vínculos', otherLinks) : ''}
            </div>
            ${ev.description ? `<p class="cal-detail-desc">${escapeHtml(ev.description)}</p>` : ''}
            <div class="detail-actions">
              ${waNumber ? `<a class="btn btn-emerald" id="calWhatsapp" href="https://wa.me/${waNumber}?text=${waText}" target="_blank" rel="noopener">Iniciar WhatsApp</a>` : ''}
              ${ev.opportunityId ? '<button type="button" class="btn btn-secondary" id="calOpenPipeline">Abrir no Pipeline</button>' : ''}
              ${ev.isCancelled ? '' : '<button type="button" class="btn btn-secondary" id="editCalendarEvent">Remarcar / Editar</button><button type="button" class="btn btn-secondary" id="cancelCalendarEvent">Cancelar evento</button>'}
            </div>`);
          document.getElementById('calOpenPipeline')?.addEventListener('click', () => { closeModal(); Router.navigate('/app/pipeline'); });
          document.getElementById('editCalendarEvent')?.addEventListener('click', () => openForm(ev));
          document.getElementById('cancelCalendarEvent')?.addEventListener('click', async () => {
            const confirmed = await confirmModal({
              title: 'Cancelar Agendamento',
              message: 'Deseja realmente cancelar este agendamento?',
              confirmText: 'Sim, Cancelar',
              cancelText: 'Voltar',
              isDestructive: true
            });
            if (!confirmed) return;
            await runAction(() => Api.crm.calendar.cancel(id), 'Agendamento cancelado.', load);
          });
        } catch (err) { toast(err.message, 'error'); }
      };

      const openForm = async (ev = null, presetStart = null) => {
        const start = ev ? new Date(ev.startAt) : (presetStart || new Date(cursor.getFullYear(), cursor.getMonth(), cursor.getDate(), 9));
        const end = ev ? new Date(ev.endAt) : new Date(start.getTime() + 60 * 60 * 1000);
        const relatedTypes = [
          ['leadId', 'Lead', Api.crm.leads],
          ['contactId', 'Contato', Api.crm.contacts],
          ['opportunityId', 'Oportunidade', Api.crm.opportunities],
          ['organizationId', 'Empresa', Api.crm.organizations]
        ];
        const relatedLists = ev ? [] : await Promise.allSettled(relatedTypes.map(([, , api]) => api.getPaged({ pageSize: 100 })));
        const relatedItems = relatedLists.flatMap((result, index) => result.status === 'fulfilled'
          ? (result.value.items || []).map(item => ({ value: `${relatedTypes[index][0]}:${item.id}`, label: `${relatedTypes[index][1]}: ${item.name}` }))
          : []);
        const relatedOptions = query => relatedItems
          .filter(item => !query || item.label.toLowerCase().includes(query.toLowerCase()))
          .map(item => `<option value="${attr(item.value)}">${escapeHtml(item.label)}</option>`).join('');
        openModal(ev ? 'Remarcar / Editar Agendamento' : 'Novo Agendamento na Agenda', `
          <form id="calendarEventForm" class="entity-form">
            <label class="form-span">Título do Evento<input name="title" class="form-control" value="${attr(ev?.title || '')}" placeholder="Reunião Comercial" required /></label>
            <label>Tipo<select name="type" class="form-control">${typeNames.map((name, index) => `<option value="${index}" ${Number(ev?.type || 0) === index ? 'selected' : ''}>${name}</option>`).join('')}</select></label>
            <label>Data e Hora de Início<input name="startAt" type="datetime-local" class="form-control" value="${localInput(start)}" required /></label>
            <label>Data e Hora de Término<input name="endAt" type="datetime-local" class="form-control" value="${localInput(end)}" required /></label>
            <label class="form-span">Descrição<textarea name="description" class="form-control">${escapeHtml(ev?.description || '')}</textarea></label>
            ${ev ? '' : `<label class="form-span">Vincular ao CRM (opcional)
              <input type="search" id="calRelatedSearch" class="form-control" placeholder="Buscar lead, contato, oportunidade ou empresa..." autocomplete="off" />
              <select name="related" id="calRelatedSelect" class="form-control" size="1"><option value="">Sem vínculo</option>${relatedOptions('')}</select>
            </label>`}
            <div class="form-actions form-span"><button type="submit" class="btn btn-emerald">Salvar Agendamento</button></div>
          </form>
        `);
        document.getElementById('calRelatedSearch')?.addEventListener('input', e => {
          const select = document.getElementById('calRelatedSelect');
          select.innerHTML = `<option value="">Sem vínculo</option>${relatedOptions(e.target.value.trim())}`;
        });
        bindForm('calendarEventForm', async data => {
          const startAt = new Date(data.startAt);
          const endAt = new Date(data.endAt);
          if (!Number.isFinite(startAt.getTime()) || !Number.isFinite(endAt.getTime()) || endAt <= startAt) throw new Error('O término deve ser posterior ao início.');
          if (endAt - startAt > 24 * 60 * 60 * 1000) throw new Error('Um agendamento não pode passar de 24 horas.');
          const payload = { title: data.title, description: data.description || null, type: Number(data.type), startAt: startAt.toISOString(), endAt: endAt.toISOString(), organizerId: ev?.organizerId || AuthStore.user?.id || null };
          if (!ev && data.related) {
            const [field, id] = data.related.split(':');
            if (relatedTypes.some(([key]) => key === field) && id) payload[field] = id;
          }
          if (ev) await Api.crm.calendar.update(ev.id, payload);
          else await Api.crm.calendar.create(payload);
          closeModal();
          toast(ev ? 'Agendamento atualizado.' : 'Agendamento registrado com sucesso.');
          await load();
        });
      };

      container.querySelector('#newCalendarEventBtn').addEventListener('click', () => openForm());
      container.querySelector('#calendarToday').addEventListener('click', () => { cursor = new Date(); load(); });
      container.querySelector('#calendarPrev').addEventListener('click', () => {
        cursor = view === 'month'
          ? new Date(cursor.getFullYear(), cursor.getMonth() - 1, 1)
          : new Date(cursor.getFullYear(), cursor.getMonth(), cursor.getDate() - (view === 'week' ? 7 : 1));
        load();
      });
      container.querySelector('#calendarNext').addEventListener('click', () => {
        cursor = view === 'month'
          ? new Date(cursor.getFullYear(), cursor.getMonth() + 1, 1)
          : new Date(cursor.getFullYear(), cursor.getMonth(), cursor.getDate() + (view === 'week' ? 7 : 1));
        load();
      });
      container.querySelectorAll('.calendar-view-btn').forEach(btn => btn.addEventListener('click', () => {
        container.querySelectorAll('.calendar-view-btn').forEach(other => other.classList.toggle('active', other === btn));
        view = btn.dataset.view;
        load();
      }));
      container.querySelectorAll('.cal-chipset').forEach(set => set.addEventListener('click', e => {
        const chip = e.target.closest('.cal-chip');
        if (!chip) return;
        set.querySelectorAll('.cal-chip').forEach(other => other.classList.toggle('active', other === chip));
        filter[set.dataset.filter] = chip.dataset.value;
        draw();
      }));
      await load();
    },

    // -----------------------------------------------------------------------
    // CRM TASKS VIEW (Prototype UX)
    // -----------------------------------------------------------------------
    async renderTasks(container) {
      container.innerHTML = `
        <div class="tasks-workspace">
          <div class="capability-explainer"><span class="crm-nav-badge badge-real">Real</span><div><strong>Funciona agora</strong><p>${escapeHtml(MODULE_STATUS.tasks.working)}</p></div><div><strong>Ainda não funciona nesta tela</strong><p>${escapeHtml(MODULE_STATUS.tasks.missing)}</p></div></div>
          <div class="calendar-header-actions">
            <div>
              <h3>Tarefas & Atividades Operacionais</h3>
              <p>Acompanhamento de prazos, compromissos e execuções comerciais.</p>
            </div>
            <button type="button" class="btn btn-emerald" id="newTaskBtn" style="padding:8px 14px;">
              + Nova Tarefa
            </button>
          </div>

          <div class="tasks-tabs">
            <button class="task-tab active" data-view="all">Todas as Tarefas</button>
            <button class="task-tab" data-view="my-tasks">Minhas Tarefas</button>
            <button class="task-tab" data-view="today">Para Hoje</button>
            <button class="task-tab" data-view="overdue">Atrasadas</button>
            <button class="task-tab" data-view="completed">Concluídas</button>
          </div>

          <div class="data-card">
            <div id="tasksListContainer">
              <div class="state-box"><span class="spinner"></span><h4>Carregando tarefas...</h4></div>
            </div>
          </div>
        </div>
      `;

      let currentView = 'all';
      const service = {
        async getTasks({ view }) {
          const today = new Date();
          const start = new Date(today.getFullYear(), today.getMonth(), today.getDate());
          const end = new Date(today.getFullYear(), today.getMonth(), today.getDate() + 1);
          const params = { pageSize: 100 };
          if (view === 'my-tasks' && !AuthStore.user?.id) return [];
          if (view === 'my-tasks') params.assignedToId = AuthStore.user?.id;
          if (view === 'today') { params.dueFrom = start.toISOString(); params.dueTo = end.toISOString(); }
          if (view === 'overdue') params.isOverdue = true;
          if (view === 'completed') params.status = 2;
          const result = await Api.crm.tasks.list(params);
          return (result.items || []).map(t => ({
            id: t.id,
            title: t.title,
            completed: t.isCompleted,
            priority: ['low', 'medium', 'high', 'urgent'][Number(t.priority)] || 'medium',
            dueDate: formatDate(t.dueAt),
            assignee: t.assignedToId === AuthStore.user?.id ? AuthStore.user.displayName : (t.assignedToId ? 'Outro colaborador' : 'Não atribuído'),
            entityType: t.leadId ? 'Lead' : t.contactId ? 'Contato' : t.opportunityId ? 'Oportunidade' : t.organizationId ? 'Empresa' : '—',
            entityName: t.leadId || t.contactId || t.opportunityId || t.organizationId || 'Nenhum'
          }));
        },
        createTask(data) {
          return Api.crm.tasks.create({ title: data.title, description: data.description || null, priority: Number(data.priority), dueAt: new Date(data.dueAt).toISOString(), assignedToId: data.assignToMe ? AuthStore.user?.id : null });
        },
        toggleTask(id, completed) {
          return completed ? Api.crm.tasks.reopen(id) : Api.crm.tasks.complete(id);
        }
      };

      const loadTasks = async () => {
        const target = document.getElementById('tasksListContainer');
        if (!target) return;

        try {
          const list = service ? await service.getTasks({ view: currentView }) : [];
          if (!list.length) {
            target.innerHTML = `<div class="state-box"><h4>Nenhuma tarefa encontrada</h4><p>Sem itens nesta visualização.</p></div>`;
            return;
          }

          target.innerHTML = `
            <div class="task-list-table">
              ${list.map(t => `
                <div class="task-row" data-id="${t.id}">
                  <input type="checkbox" class="task-check" ${t.completed ? 'checked' : ''} data-id="${t.id}" />
                  <div class="task-details">
                    <div class="task-title ${t.completed ? 'done' : ''}">${escapeHtml(t.title)}</div>
                    <div class="task-meta-tags">
                      <span class="priority-tag ${t.priority}">${t.priority.toUpperCase()}</span>
                      <span>Vencimento: <strong>${escapeHtml(t.dueDate)}</strong></span>
                      <span>Responsável: <strong>${escapeHtml(t.assignee)}</strong></span>
                      <span>Vínculo: <strong>${escapeHtml(t.entityName)} (${escapeHtml(t.entityType)})</strong></span>
                    </div>
                  </div>
                </div>
              `).join('')}
            </div>
          `;

          target.querySelectorAll('.task-check').forEach(chk => {
            chk.addEventListener('change', async () => {
              chk.disabled = true;
              try {
                const current = list.find(task => task.id === chk.dataset.id);
                await service.toggleTask(chk.dataset.id, current?.completed);
                await loadTasks();
                toast('Status da tarefa atualizado.');
              } catch (error) {
                chk.checked = !chk.checked;
                chk.disabled = false;
                toast(error.message, 'error');
              }
            });
          });
        } catch (err) {
          target.innerHTML = `<div class="state-box"><h4 class="error-text">Falha ao carregar tarefas</h4><p>${escapeHtml(err.message)}</p></div>`;
        }
      };

      container.querySelectorAll('.task-tab').forEach(tab => {
        tab.addEventListener('click', () => {
          container.querySelectorAll('.task-tab').forEach(t => t.classList.remove('active'));
          tab.classList.add('active');
          currentView = tab.dataset.view;
          loadTasks();
        });
      });

      document.getElementById('newTaskBtn')?.addEventListener('click', () => {
        openModal('Criar Nova Tarefa Operacional', `
          <form id="newTaskForm" class="entity-form">
            <label class="form-span">Título da Tarefa<input name="title" class="form-control" placeholder="Ex: Ligar para confirmar proposta" required /></label>
            <label>Prioridade
              <select name="priority" class="form-control">
                <option value="2">Alta</option>
                <option value="1" selected>Média</option>
                <option value="0">Baixa</option>
              </select>
            </label>
            <label>Data Limite<input name="dueAt" type="datetime-local" class="form-control" required /></label>
            <label class="form-span">Descrição<textarea name="description" class="form-control"></textarea></label>
            <label class="form-span check-label"><input name="assignToMe" type="checkbox" /> Atribuir a mim</label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Adicionar Tarefa</button>
            </div>
          </form>
        `);

        bindForm('newTaskForm', async (data) => {
          if (service) await service.createTask(data);
          closeModal();
          toast('Tarefa criada com sucesso.');
          await loadTasks();
        });
      });

      await loadTasks();
    },

    // -----------------------------------------------------------------------
    // CRM COMMUNICATION / INBOX VIEW (Unified WhatsApp, Email & Handoff)
    // -----------------------------------------------------------------------
    async renderInbox(container) {
      if (window.__waPoll) { clearInterval(window.__waPoll); window.__waPoll = null; }
      WhatsAppUsage.mountOnPage(container);
      container.innerHTML = `
        <div id="inboxUsageSlot"></div>
        <section class="wa-connect-card" id="waConnectCard">
          <div>
            <h3>WhatsApp corporativo</h3>
            <p id="waConnectStatus">Verificando a conexão...</p>
          </div>
          <div class="wa-connect-actions">
            <button type="button" class="btn btn-emerald" id="waPrepareBtn">Gerar QR Code para Conectar</button>
            <button type="button" class="btn btn-secondary" id="waDisconnectBtn" hidden>Desconectar</button>
          </div>
          <img id="waQrImage" class="wa-qr-image" alt="QR Code do WhatsApp" hidden />
          <p id="waQrHint" class="wa-qr-hint"></p>
        </section>
        <div class="inbox-workspace">
          <!-- Pane 1: Conversations List -->
          <div class="inbox-sidebar">
            <div class="inbox-sidebar-header">
              <input type="text" class="form-control" id="inboxSearchInput" placeholder="Buscar conversas..." style="padding:8px 12px; font-size:0.84rem;" />
            </div>
            <div class="inbox-conv-list" id="inboxConvListContainer">
              <div class="state-box"><span class="spinner"></span></div>
            </div>
          </div>

          <!-- Pane 2: Active Chat -->
          <div class="inbox-chat-pane" id="inboxChatPaneContainer">
            <div class="state-box" style="margin:auto;"><h4>Selecione uma conversa</h4><p>Escolha um contato para interagir.</p></div>
          </div>

          <!-- Pane 3: Contact & Opportunity Context -->
          <div class="inbox-contact-context" id="inboxContactContextContainer">
            <h4>Contexto do Contato</h4>
            <p style="font-size:0.82rem; color:var(--titanium-500);">Selecione uma conversa para visualizar dados 360° do CRM.</p>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.CommunicationService;
      let activeConvId = 'conv-1';

      const renderChat = async (convId) => {
        activeConvId = convId;
        const conv = service ? await service.getConversation(convId) : null;
        if (!conv) return;

        // Render Conversation List Active State
        container.querySelectorAll('.inbox-conv-item').forEach(el => {
          el.classList.toggle('active', el.dataset.id === convId);
        });

        // Render Chat Header & Messages
        const chatPane = document.getElementById('inboxChatPaneContainer');
        chatPane.innerHTML = `
          <div class="inbox-chat-header">
            <div>
              <strong style="color:#fff; font-size:0.95rem;">${escapeHtml(conv.contactName)}</strong>
              <div style="font-size:0.78rem; color:var(--titanium-400);">${escapeHtml(conv.organization)} · Canal: <span class="channel-tag ${conv.channel}">${conv.channel.toUpperCase()}</span></div>
            </div>
            <div style="display:flex; gap:8px; align-items:center;">
              ${waButton(conv.phone || conv.contactPhone, conv.contactName, { label: 'WhatsApp' })}
              <button type="button" class="btn btn-secondary" id="toggleHandoffBtn" style="padding:6px 12px; font-size:0.78rem;">
                ${conv.status === 'bot_active' ? '🤖 Bot Ativo (Assumir)' : '👤 Humano Ativo (Devolver ao Bot)'}
              </button>
            </div>
          </div>

          <div class="inbox-messages-area" id="chatMessagesArea">
            ${conv.messages.map(m => `
              <div class="chat-bubble ${m.isMe ? 'outbound' : 'inbound'} wa-bubble ${m.isMe ? 'wa-out' : 'wa-in'}">
                <span>${escapeHtml(m.text)}</span>
                <span class="chat-time">${escapeHtml(m.time)}</span>
              </div>
            `).join('')}
          </div>

          <div class="inbox-composer">
            <div class="composer-toolbar">
              <button type="button" class="btn btn-secondary" id="useTemplateBtn" style="padding:4px 10px; font-size:0.75rem;">
                📋 Inserir Modelo
              </button>
            </div>
            <form id="chatMessageForm" style="display:flex; gap:8px;">
              <input type="text" id="chatMessageInput" class="form-control" placeholder="Escreva uma mensagem..." required autocomplete="off" />
              <button type="submit" class="btn btn-emerald" style="padding:8px 16px;">Enviar</button>
            </form>
          </div>
        `;

        // Render Context Pane
        const contextPane = document.getElementById('inboxContactContextContainer');
        contextPane.innerHTML = `
          <div style="display:flex; flex-direction:column; gap:6px;">
            <strong style="font-size:1.05rem; color:#fff;">${escapeHtml(conv.contactName)}</strong>
            <span style="font-size:0.84rem; color:var(--titanium-400);">${escapeHtml(conv.organization)}</span>
            <span class="crm-nav-badge badge-real" style="align-self:flex-start; margin-top:4px;">Lead Qualificado</span>
          </div>

          <div style="border-top:1px solid var(--line); padding-top:12px; display:flex; flex-direction:column; gap:8px; font-size:0.82rem;">
            <div><small style="color:var(--titanium-500); display:block;">Responsável</small><strong>${escapeHtml(conv.assignedTo)}</strong></div>
            <div><small style="color:var(--titanium-500); display:block;">Oportunidade Vinculada</small><strong>Contrato Enterprise (R$ 84.000)</strong></div>
            <div><small style="color:var(--titanium-500); display:block;">Canal Preferencial</small><strong>${conv.channel === 'whatsapp' ? 'WhatsApp Business API' : 'E-mail Comercial'}</strong></div>
          </div>

          <div style="margin-top:auto; display:flex; flex-direction:column; gap:8px;">
            <a href="/app/leads" data-link class="btn btn-secondary" style="width:100%; text-align:center; font-size:0.8rem;">Ver Lead no CRM</a>
            <a href="/app/pipeline" data-link class="btn btn-secondary" style="width:100%; text-align:center; font-size:0.8rem;">Ver no Pipeline</a>
          </div>
        `;

        // Scroll to bottom of messages
        const msgArea = document.getElementById('chatMessagesArea');
        if (msgArea) msgArea.scrollTop = msgArea.scrollHeight;

        // Toggle Handoff listener
        document.getElementById('toggleHandoffBtn')?.addEventListener('click', async () => {
          if (service) await service.toggleHandoff(convId);
          await renderChat(convId);
          toast('Modo de atendimento (Handoff) alternado.');
        });

        // Use template listener
        document.getElementById('useTemplateBtn')?.addEventListener('click', async () => {
          const templates = service ? await service.getTemplates() : [];
          openModal('Modelos Rápidos de Resposta', `
            <div style="display:flex; flex-direction:column; gap:10px;">
              ${templates.map(tpl => `
                <div class="entity-card" data-tpl-id="${tpl.id}" style="cursor:pointer;">
                  <strong>${escapeHtml(tpl.title)}</strong>
                  <span style="font-size:0.8rem; color:var(--titanium-400);">${escapeHtml(tpl.content)}</span>
                </div>
              `).join('')}
            </div>
          `);

          document.querySelectorAll('[data-tpl-id]').forEach(card => {
            card.addEventListener('click', () => {
              const tpl = templates.find(t => t.id === card.dataset.tplId);
              if (tpl) {
                const input = document.getElementById('chatMessageInput');
                if (input) input.value = tpl.content.replace('{{nome}}', conv.contactName).replace('{{empresa}}', conv.organization).replace('{{usuario}}', 'Alex');
              }
              closeModal();
            });
          });
        });

        // Message submit
        document.getElementById('chatMessageForm')?.addEventListener('submit', async (e) => {
          e.preventDefault();
          const input = document.getElementById('chatMessageInput');
          const text = input.value.trim();
          if (!text) return;
          input.value = '';

          if (service) await service.sendMessage(convId, text);
          await renderChat(convId);
          await loadConvList();
        });
      };

      const loadConvList = async () => {
        const listContainer = document.getElementById('inboxConvListContainer');
        if (!listContainer) return;

        let convs = service ? await service.getConversations() : [];
        try {
          const page = await Api.request('/api/crm/communication/messages?pageSize=100');
          const messages = page.items || page.Items || [];
          if (messages.length) {
            const groups = new Map();
            messages.forEach(m => {
              const key = m.leadId || m.contactId || m.sender || m.id;
              const inbound = String(m.direction).toLowerCase() === 'inbound' || m.direction === 0;
              const current = groups.get(key) || { id: String(key), contactName: inbound ? m.sender : m.recipient, phone: inbound ? m.sender : m.recipient, organization: m.channel || 'WhatsApp', channel: 'whatsapp', timestamp: '', lastMessage: '', status: 'human_active', assignedTo: 'Equipe', messages: [] };
              current.messages.push({ text: m.body, time: formatDate(m.createdAtUtc), isMe: !inbound, direction: inbound ? 'Inbound' : 'Outbound', body: m.body, createdAtUtc: m.createdAtUtc, channel: 'WhatsApp' });
              current.lastMessage = m.body || current.lastMessage;
              current.timestamp = formatDate(m.createdAtUtc);
              groups.set(key, current);
            });
            convs = [...groups.values()];
            activeConvId = convs[0]?.id || activeConvId;
          }
        } catch (_) { /* mantém a lista local quando a API não responde */ }
        listContainer.innerHTML = convs.map(c => `
          <div class="inbox-conv-item ${c.id === activeConvId ? 'active' : ''}" data-id="${c.id}">
            <div class="conv-item-top">
              <span class="conv-name">${escapeHtml(c.contactName)}</span>
              <span class="conv-time">${escapeHtml(c.timestamp)}</span>
            </div>
            <div class="conv-last-msg">${escapeHtml(c.lastMessage)}</div>
            <div class="conv-badges">
              <span class="channel-tag ${c.channel}">${c.channel.toUpperCase()}</span>
              <span class="handoff-badge">${c.status === 'bot_active' ? 'BOT' : 'HUMANO'}</span>
            </div>
          </div>
        `).join('');

        listContainer.querySelectorAll('.inbox-conv-item').forEach(el => {
          el.addEventListener('click', () => renderChat(el.dataset.id));
        });
      };

      const paintConnection = snapshot => {
        const status = document.getElementById('waConnectStatus');
        const image = document.getElementById('waQrImage');
        const hint = document.getElementById('waQrHint');
        const disconnect = document.getElementById('waDisconnectBtn');
        if (!status) return;
        if (snapshot?.isConnected) {
          status.textContent = `WhatsApp conectado${snapshot.connectedPhone ? `: ${snapshot.connectedPhone}` : ''}`;
          if (image) image.hidden = true;
          if (hint) hint.textContent = '';
          if (disconnect) disconnect.hidden = false;
          if (window.__waPoll) { clearInterval(window.__waPoll); window.__waPoll = null; }
          return;
        }
        status.textContent = snapshot?.qrCodeBase64 ? 'Aguardando a leitura do QR Code.' : 'Aguardando conexão.';
        if (disconnect) disconnect.hidden = true;
        if (image && snapshot?.qrCodeBase64 && image.dataset.qr !== snapshot.qrCodeBase64) {
          image.dataset.qr = snapshot.qrCodeBase64;
          image.src = snapshot.qrCodeBase64;
          image.hidden = false;
          if (hint) hint.textContent = `QR Code atualizado ${new Date().toLocaleTimeString('pt-BR')}`;
        }
        if (snapshot?.qrCodeBase64 && !window.__waPoll) window.__waPoll = setInterval(refreshConnection, 8000);
      };
      const refreshConnection = async () => {
        try { paintConnection(await Api.request('/api/crm/whatsapp/status')); }
        catch (err) { const status = document.getElementById('waConnectStatus'); if (status) status.textContent = err.message; }
      };
      document.getElementById('waPrepareBtn')?.addEventListener('click', async () => {
        const status = document.getElementById('waConnectStatus');
        if (status) status.textContent = 'Gerando QR Code...';
        try {
          paintConnection(await Api.request('/api/crm/whatsapp/prepare', { method: 'POST' }));
          if (window.__waPoll) clearInterval(window.__waPoll);
          window.__waPoll = setInterval(refreshConnection, 8000);
        } catch (err) { if (status) status.textContent = err.message; }
      });
      document.getElementById('waDisconnectBtn')?.addEventListener('click', async () => {
        try { paintConnection(await Api.request('/api/crm/whatsapp/disconnect', { method: 'POST' })); }
        catch (err) { toast(err.message, 'error'); }
      });
      await refreshConnection();

      await loadConvList();
      if (activeConvId) await renderChat(activeConvId);
    },

    // -----------------------------------------------------------------------
    // CRM TEMPLATES VIEW
    // -----------------------------------------------------------------------
    async renderTemplates(container) {
      const service = window.M2K_Mocks?.CommunicationService;
      const templates = service ? await service.getTemplates() : [];

      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Modelos de Mensagem (Templates)</h3>
              <p>Textos padronizados para WhatsApp e E-mail comercial com variáveis dinâmicas.</p>
            </div>
            <button class="btn btn-emerald" id="newTemplateBtn">+ Novo Modelo</button>
          </div>

          <div class="entity-cards">
            ${templates.map(t => `
              <div class="entity-card">
                <div style="display:flex; justify-content:space-between; align-items:center;">
                  <strong>${escapeHtml(t.title)}</strong>
                  <span class="channel-tag ${t.channel}">${t.channel.toUpperCase()}</span>
                </div>
                <p style="font-size:0.84rem; color:var(--titanium-300); margin-top:6px; line-height:1.4;">${escapeHtml(t.content)}</p>
              </div>
            `).join('')}
          </div>
        </div>
      `;

      document.getElementById('newTemplateBtn')?.addEventListener('click', () => {
        openModal('Criar Novo Modelo de Mensagem', `
          <form id="newTplForm" class="entity-form">
            <label>Título do Modelo<input name="title" class="form-control" required /></label>
            <label>Canal<select name="channel" class="form-control"><option value="whatsapp">WhatsApp</option><option value="email">E-mail</option></select></label>
            <label class="form-span">Conteúdo (use {{nome}}, {{empresa}}, {{usuario}})<textarea name="content" class="form-control" required></textarea></label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Salvar Modelo</button>
            </div>
          </form>
        `);

        bindForm('newTplForm', async (data) => {
          templates.push({ id: 'tpl-' + Date.now(), ...data });
          closeModal();
          toast('Modelo cadastrado.');
          Views.renderTemplates(container);
        });
      });
    },

    // -----------------------------------------------------------------------
    // CRM FORMS & CAPTURE VIEW (Web Forms, Landing Pages, Fields, QR & Embed)
    // -----------------------------------------------------------------------
    async renderForms(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Formulários & Captura de Leads</h3>
              <p>Crie formulários públicos, colete leads diretamente nas landing pages e conecte ao funil comercial.</p>
            </div>
            <button type="button" class="btn btn-emerald" id="newFormBtn" style="padding:8px 14px;">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
              Novo Formulário
            </button>
          </div>

          <div class="workspace-toolbar">
            <input type="text" class="form-control" id="formSearchInput" placeholder="Buscar por título ou slug..." />
            <select class="form-control" id="formFilterStatus">
              <option value="">Todos os status</option>
              <option value="active">Ativos</option>
              <option value="paused">Pausados</option>
            </select>
          </div>

          <div class="forms-grid" id="formsListContainer">
            <div class="state-box"><span class="spinner"></span><h4>Carregando formulários...</h4></div>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.forms;
      const listContainer = document.getElementById('formsListContainer');

      const loadForms = async () => {
        const forms = service ? await service.getForms() : [];
        const searchVal = document.getElementById('formSearchInput')?.value.toLowerCase().trim() || '';
        const statusVal = document.getElementById('formFilterStatus')?.value || '';

        const filtered = forms.filter(f => {
          const matchSearch = !searchVal || f.title.toLowerCase().includes(searchVal) || f.slug.toLowerCase().includes(searchVal);
          const matchStatus = !statusVal || f.status === statusVal;
          return matchSearch && matchStatus;
        });

        if (!filtered.length) {
          listContainer.innerHTML = `
            <div class="state-box" style="grid-column: 1 / -1;">
              <h4>Nenhum formulário encontrado</h4>
              <p>Crie seu primeiro formulário para capturar leads no site ou landing pages.</p>
            </div>
          `;
          return;
        }

        listContainer.innerHTML = filtered.map(f => `
          <div class="form-card" data-id="${f.id}">
            <div class="form-card-header">
              <div class="form-card-title">${escapeHtml(f.title)}</div>
              <span class="badge-mock">${f.status === 'active' ? 'PUBLICADO' : 'PAUSADO'}</span>
            </div>
            <div class="form-card-slug"><code>/f/${escapeHtml(f.slug)}</code></div>
            
            <div class="form-card-stats">
              <div class="form-stat">
                <span class="stat-value">${f.submissionsCount}</span>
                <span class="stat-label">Submissões</span>
              </div>
              <div class="form-stat">
                <span class="stat-value" style="color:var(--emerald-400);">${f.conversionRate}</span>
                <span class="stat-label">Conversão</span>
              </div>
              <div class="form-stat">
                <span class="stat-value">${f.fields.length}</span>
                <span class="stat-label">Campos</span>
              </div>
            </div>

            <div class="form-card-pipeline">
              <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="22 12 18 12 15 21 9 3 6 12 2 12"/></svg>
              <span>Destino: <strong>${escapeHtml(f.targetPipeline)}</strong> &rarr; ${escapeHtml(f.targetStage)}</span>
            </div>

            <div class="form-card-actions">
              <button type="button" class="btn btn-secondary btn-sm preview-form-btn" data-id="${f.id}">Visualizar & Embed</button>
              <button type="button" class="btn btn-secondary btn-sm edit-fields-btn" data-id="${f.id}">Editar Campos</button>
            </div>
          </div>
        `).join('');

        // Wire Preview & Embed
        listContainer.querySelectorAll('.preview-form-btn').forEach(btn => {
          btn.addEventListener('click', async () => {
            const form = await service.getFormById(btn.dataset.id);
            if (!form) return;
            openModal(`Formulário: ${form.title}`, `
              <div style="display:flex; flex-direction:column; gap:16px;">
                <div class="lead-detail-section">
                  <h4>Campos do Formulário</h4>
                  <div style="display:flex; flex-direction:column; gap:10px; margin-top:8px;">
                    ${form.fields.map(f => `
                      <div style="display:flex; justify-content:space-between; align-items:center; background:rgba(255,255,255,0.03); padding:8px 12px; border-radius:6px; border:1px solid var(--line);">
                        <span style="font-weight:600; color:#fff;">${escapeHtml(f.label)} ${f.required ? '<span style="color:#ef4444;">*</span>' : ''}</span>
                        <span class="badge-mock">${escapeHtml(f.type.toUpperCase())}</span>
                      </div>
                    `).join('')}
                  </div>
                </div>

                <div class="lead-detail-section">
                  <h4>URL Pública de Captura</h4>
                  <div style="display:flex; gap:8px; margin-top:8px;">
                    <input class="form-control" value="${escapeHtml(form.publicUrl)}" readonly />
                    <button type="button" class="btn btn-secondary copy-btn" onclick="navigator.clipboard.writeText('${form.publicUrl}'); alert('URL copiada!');">Copiar</button>
                  </div>
                </div>

                <div class="lead-detail-section">
                  <h4>Código de Incorporação (iFrame)</h4>
                  <textarea class="form-control" style="font-family:monospace; font-size:0.8rem; height:75px;" readonly>${escapeHtml(form.embedSnippet)}</textarea>
                </div>
              </div>
            `);
          });
        });

        // Wire Edit Fields
        listContainer.querySelectorAll('.edit-fields-btn').forEach(btn => {
          btn.addEventListener('click', async () => {
            const form = await service.getFormById(btn.dataset.id);
            if (!form) return;
            openModal(`Configurar Campos — ${form.title}`, `
              <form id="editFormFieldsModal" class="entity-form">
                <label class="form-span">Título do Formulário<input name="title" class="form-control" value="${escapeHtml(form.title)}" required /></label>
                <label>Pipeline Alvo<input name="targetPipeline" class="form-control" value="${escapeHtml(form.targetPipeline)}" required /></label>
                <label>Estágio Inicial<input name="targetStage" class="form-control" value="${escapeHtml(form.targetStage)}" required /></label>
                <div class="form-span">
                  <h4 style="font-size:0.85rem; color:var(--titanium-300); margin-bottom:8px;">Campos Ativos (${form.fields.length})</h4>
                  <p style="font-size:0.78rem; color:var(--titanium-500);">Os campos configurados alimentam automaticamente as propriedades do Lead no módulo CRM Core.</p>
                </div>
                <div class="form-actions form-span">
                  <button type="submit" class="btn btn-emerald">Salvar Alterações</button>
                </div>
              </form>
            `);

            bindForm('editFormFieldsModal', async (data) => {
              await service.updateForm(form.id, data);
              closeModal();
              toast('Formulário atualizado com sucesso.');
              await loadForms();
            });
          });
        });
      };

      document.getElementById('formSearchInput')?.addEventListener('input', loadForms);
      document.getElementById('formFilterStatus')?.addEventListener('change', loadForms);

      document.getElementById('newFormBtn')?.addEventListener('click', () => {
        openModal('Novo Formulário de Captura', `
          <form id="createFormModal" class="entity-form">
            <label class="form-span">Nome do Formulário<input name="title" class="form-control" placeholder="Ex: Formulário de Contato Comercial" required /></label>
            <label>Pipeline de Destino<input name="targetPipeline" class="form-control" value="Pipeline Comercial Padrão" required /></label>
            <label>Estágio Inicial<input name="targetStage" class="form-control" value="Novo Lead" required /></label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Criar Formulário</button>
            </div>
          </form>
        `);

        bindForm('createFormModal', async (data) => {
          await service.createForm(data);
          closeModal();
          toast('Formulário criado com sucesso.');
          await loadForms();
        });
      });

      await loadForms();
    },

    // -----------------------------------------------------------------------
    // CRM AUTOMATION & WORKFLOWS VIEW (Triggers, Conditions, Actions, n8n Bridge)
    // -----------------------------------------------------------------------
    async renderAutomation(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Automação & Workflows (n8n Bridge)</h3>
              <p>Orquestre regras de negócio com triggers, condições e webhooks para o motor n8n autônomo.</p>
            </div>
            <div style="display:flex; gap:10px;">
              <button type="button" class="btn btn-emerald" id="newWorkflowBtn" style="padding:8px 14px;">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
                Novo Workflow
              </button>
            </div>
          </div>

          <div class="tasks-tabs-bar" style="margin-top:12px;">
            <button class="task-tab-btn active" id="wfTabList">Regras & Workflows</button>
            <button class="task-tab-btn" id="wfTabExec">Histórico de Execuções (Audit Log)</button>
          </div>

          <!-- Tab 1: Workflows List -->
          <div id="workflowsTabContent" style="margin-top:16px;">
            <div class="workflows-list" id="workflowsListContainer">
              <div class="state-box"><span class="spinner"></span><h4>Carregando workflows...</h4></div>
            </div>
          </div>

          <!-- Tab 2: Executions History -->
          <div id="executionsTabContent" style="display:none; margin-top:16px;">
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Data / Hora</th>
                    <th>Fluxo</th>
                    <th>Status</th>
                    <th>Duração</th>
                    <th>Detalhes da Operação</th>
                  </tr>
                </thead>
                <tbody id="executionsTableBody">
                  <!-- Populated dynamically -->
                </tbody>
              </table>
            </div>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.automation;
      const wfListContainer = document.getElementById('workflowsListContainer');
      const execTableBody = document.getElementById('executionsTableBody');

      const renderWfList = async () => {
        const workflows = service ? await service.getWorkflows() : [];
        if (!workflows.length) {
          wfListContainer.innerHTML = `<div class="state-box"><h4>Nenhum fluxo configurado</h4><p>Crie um workflow para automatizar rotinas comerciais.</p></div>`;
          return;
        }

        wfListContainer.innerHTML = workflows.map(wf => `
          <div class="workflow-card" data-id="${wf.id}">
            <div class="wf-card-top">
              <div>
                <div class="wf-name">${escapeHtml(wf.name)}</div>
                <div class="wf-meta">Criado em ${escapeHtml(wf.createdAt)} · ${wf.stats.executions} execuções (${wf.stats.successRate} sucesso)</div>
              </div>
              <div style="display:flex; align-items:center; gap:12px;">
                <span class="badge-mock ${wf.status === 'active' ? 'status-active' : ''}">${wf.status === 'active' ? 'ATIVO' : 'PAUSADO'}</span>
                <button type="button" class="btn btn-secondary btn-sm toggle-wf-btn" data-id="${wf.id}">
                  ${wf.status === 'active' ? 'Pausar' : 'Ativar'}
                </button>
              </div>
            </div>

            <!-- Visual Pipeline of Trigger -> Condition -> Action -->
            <div class="wf-flow-visual">
              <div class="wf-flow-step trigger">
                <span class="step-label">1. DISPARO (TRIGGER)</span>
                <span class="step-desc">${escapeHtml(wf.trigger.label)}</span>
              </div>
              <div class="wf-flow-arrow">&rarr;</div>
              <div class="wf-flow-step condition">
                <span class="step-label">2. CONDIÇÃO</span>
                <span class="step-desc">${escapeHtml(wf.condition.label)}</span>
              </div>
              <div class="wf-flow-arrow">&rarr;</div>
              <div class="wf-flow-step action">
                <span class="step-label">3. AÇÃO (N8N / CRM)</span>
                <span class="step-desc">${escapeHtml(wf.action.label)}</span>
              </div>
            </div>

            <div class="wf-card-bottom">
              <span style="color:var(--titanium-400); font-size:0.75rem;">Última execução: ${escapeHtml(wf.stats.lastRun)}</span>
              <button type="button" class="btn btn-secondary btn-sm run-test-btn" data-id="${wf.id}">Simular Teste (Dry-run)</button>
            </div>
          </div>
        `).join('');

        // Wire Toggle
        wfListContainer.querySelectorAll('.toggle-wf-btn').forEach(btn => {
          btn.addEventListener('click', async () => {
            await service.toggleWorkflowStatus(btn.dataset.id);
            toast('Status do workflow alterado com sucesso.');
            await renderWfList();
          });
        });

        // Wire Dry run
        wfListContainer.querySelectorAll('.run-test-btn').forEach(btn => {
          btn.addEventListener('click', () => {
            toast('Simulação executada com sucesso! Webhook n8n validado.');
          });
        });
      };

      const renderExecHistory = async () => {
        const executions = service ? await service.getExecutions() : [];
        if (!executions.length) {
          execTableBody.innerHTML = `<tr><td colspan="5" style="text-align:center; padding:24px;">Nenhuma execução registrada.</td></tr>`;
          return;
        }

        execTableBody.innerHTML = executions.map(ex => `
          <tr>
            <td style="font-family:var(--font-mono); font-size:0.78rem;">${escapeHtml(ex.timestamp)}</td>
            <td><strong>${escapeHtml(ex.workflowName)}</strong></td>
            <td><span class="badge-mock ${ex.status === 'success' ? 'status-active' : ''}">${ex.status.toUpperCase()}</span></td>
            <td style="font-family:var(--font-mono); font-size:0.78rem;">${escapeHtml(ex.duration)}</td>
            <td style="font-size:0.82rem; color:var(--titanium-300);">${escapeHtml(ex.details)}</td>
          </tr>
        `).join('');
      };

      // Tab switching
      const tabList = document.getElementById('wfTabList');
      const tabExec = document.getElementById('wfTabExec');
      const contentList = document.getElementById('workflowsTabContent');
      const contentExec = document.getElementById('executionsTabContent');

      tabList?.addEventListener('click', () => {
        tabList.classList.add('active');
        tabExec.classList.remove('active');
        contentList.style.display = 'block';
        contentExec.style.display = 'none';
      });

      tabExec?.addEventListener('click', async () => {
        tabExec.classList.add('active');
        tabList.classList.remove('active');
        contentList.style.display = 'none';
        contentExec.style.display = 'block';
        await renderExecHistory();
      });

      // New Workflow Modal
      document.getElementById('newWorkflowBtn')?.addEventListener('click', () => {
        openModal('Novo Workflow de Automação', `
          <form id="createWfModal" class="entity-form">
            <label class="form-span">Nome do Fluxo<input name="name" class="form-control" placeholder="Ex: Roteamento de Lead High-Ticket" required /></label>
            <label class="form-span">Gatilho (Trigger)
              <select name="triggerType" class="form-control">
                <option value="lead_created">Quando um Lead for criado</option>
                <option value="opportunity_stage_changed">Quando mudar o estágio do negócio</option>
                <option value="task_overdue">Quando uma tarefa vencer</option>
              </select>
            </label>
            <label class="form-span">Ação n8n / CRM
              <select name="actionType" class="form-control">
                <option value="webhook_n8n">Disparar Webhook para n8n Workflow</option>
                <option value="send_whatsapp">Enviar Template de WhatsApp Automático</option>
                <option value="create_task">Criar Tarefa de Follow-up</option>
              </select>
            </label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Salvar & Ativar Workflow</button>
            </div>
          </form>
        `);

        bindForm('createWfModal', async (data) => {
          await service.createWorkflow({
            name: data.name,
            triggerType: data.triggerType,
            triggerLabel: 'Disparo configurado no CRM',
            actionType: data.actionType,
            actionLabel: 'Ação executada via motor n8n'
          });
          closeModal();
          toast('Workflow criado com sucesso.');
          await renderWfList();
        });
      });

      await renderWfList();
    },

    // -----------------------------------------------------------------------
    // CRM AI ASSISTANT VIEW (Summarization, Velocity Insights, Next Best Action)
    // -----------------------------------------------------------------------
    // Central da IA: how the assistant answers, a real test chat, live conversations, homologation mode and recent answers.
    async renderAi(container) {
      const ico = d => `<svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${d}</svg>`;
      const ICON = {
        spark: ico('<path d="M12 3l1.9 4.6L18.5 9l-4.6 1.9L12 15.5l-1.9-4.6L5.5 9l4.6-1.4z"/><path d="M19 15l.8 2 2 .8-2 .8-.8 2-.8-2-2-.8 2-.8z"/>'),
        clock: ico('<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>'),
        flask: ico('<path d="M9 3h6"/><path d="M10 3v6L4.5 19a1.5 1.5 0 0 0 1.3 2h12.4a1.5 1.5 0 0 0 1.3-2L14 9V3"/>'),
        users: ico('<path d="M17 21v-2a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v2"/><circle cx="10" cy="7" r="4"/><path d="M21 21v-2a4 4 0 0 0-3-3.9"/><path d="M16 3.1a4 4 0 0 1 0 7.8"/>')
      };
      const SAMPLES = ['Qual o horário de atendimento?', 'Vocês entregam? Quanto custa o frete?', 'Quero agendar uma consulta amanhã', 'Quais são as formas de pagamento?'];
      const DAY = ['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'];

      container.innerHTML = `
        <div class="att-page aic-page" id="aicRoot">
          <header class="att-hero">
            <div class="att-hero-icon">${ICON.spark}</div>
            <div><h2>Assistente IA</h2><p>Como a IA atende no WhatsApp, o teste e as conversas em um lugar só.</p></div>
            <div class="att-hero-actions">
              <span class="att-ai-pill" id="aicPill">IA —</span>
              <button type="button" class="btn btn-secondary" id="aicToggle" disabled>Carregando...</button>
              <a href="/app/attendance" data-link class="btn btn-emerald">Editar regras</a>
            </div>
          </header>

          <section class="att-metrics" aria-label="Resumo da IA">
            <article class="att-metric"><span class="att-metric-icon">${ICON.spark}</span><div><small>Estado da IA</small><strong id="aicState">Carregando...</strong><em id="aicStateNote">Resposta automática no WhatsApp</em></div></article>
            <article class="att-metric"><span class="att-metric-icon">${ICON.clock}</span><div><small>Atendimento agora</small><strong id="aicOpen">—</strong><em id="aicToday">Fuso de São Paulo</em></div></article>
            <article class="att-metric"><span class="att-metric-icon">${ICON.flask}</span><div><small>Modo de teste</small><strong id="aicTestState">—</strong><em id="aicTestNote">Só o número autorizado recebe resposta</em></div></article>
            <article class="att-metric"><span class="att-metric-icon">${ICON.users}</span><div><small>Aguardando atendente</small><strong id="aicWaiting">0</strong><em id="aicPaused">0 com a IA pausada</em></div></article>
          </section>

          <div class="aic-usage">${WhatsAppUsage.html('aic')}</div>

          <section class="data-card att-card">
            <h3><span>1</span>Como a IA responde</h3>
            <dl class="aic-rules" id="aicRules"><div><dt>Carregando regras...</dt><dd></dd></div></dl>
            <p class="att-hint" id="aicPlanNote" hidden></p>
          </section>

          <section class="data-card att-card">
            <h3><span>2</span>Testar a IA</h3>
            <div class="aic-chat" id="aicChat" aria-live="polite"><p class="aic-chat-empty">Escreva como o cliente escreveria e veja a resposta. Nada é enviado a clientes reais.</p></div>
            <div class="att-chips" id="aicSamples">${SAMPLES.map(t => `<button type="button" class="att-quick" data-sample="${attr(t)}">${escapeHtml(t)}</button>`).join('')}</div>
            <form class="aic-send" id="aicForm" novalidate>
              <input id="aicInput" class="form-control" maxlength="2000" placeholder="Mensagem do cliente (simulada)" autocomplete="off" aria-label="Mensagem do cliente simulada">
              <button type="submit" class="btn btn-emerald" id="aicSend">Enviar</button>
            </form>
          </section>

          <section class="data-card att-card">
            <h3><span>3</span>Conversas em tempo real</h3>
            <p class="att-hint">Pause a IA numa conversa para assumir você mesmo; religue quando terminar.</p>
            <div class="aic-convos" id="aicConvos" aria-live="polite"><p class="aic-empty">Carregando conversas...</p></div>
          </section>

          <section class="data-card att-card">
            <h3><span>4</span>Teste seguro (homologação)</h3>
            ${TestModeCard.html('aic')}
          </section>

          <section class="data-card att-card aic-wide">
            <h3><span>5</span>Últimas respostas da IA</h3>
            <div class="aic-history" id="aicHistory"><p class="aic-empty">Carregando...</p></div>
          </section>
        </div>`;

      const $ = id => container.querySelector('#' + id);
      const alive = () => !!document.getElementById('aicRoot');
      const money = v => Number(v || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
      let profile = null;
      let chats = [];
      let timer = null;

      WhatsAppUsage.bind(container, 'aic').load();
      const testCard = TestModeCard.bind(container, 'aic');
      testCard.load();

      // ---- how the AI answers: the saved rules, read-only (edited in Atendimento Virtual)
      const paintRules = () => {
        const s = profile?.settings || {};
        const days = (s.serviceDays || []);
        const hours = s.serviceStart && s.serviceEnd ? `${s.serviceStart} às ${s.serviceEnd}` : 'Sempre aberto';
        const dayText = !days.length || days.length === 7 ? 'todos os dias' : days.map(d => DAY[d]).join(', ');
        const freight = s.originZipCode && Number(s.pricePerKm) > 0
          ? `Frete por CEP: base ${money(s.baseFee)}, franquia ${s.franchiseKm || 0} km, ${money(s.pricePerKm)} por km extra`
          : 'Frete desligado (falta CEP de origem e valor por km)';
        const eta = [s.deliveryEstimateMinutes ? `entrega ${s.deliveryEstimateMinutes} min` : '', s.pickupEstimateMinutes ? `retirada ${s.pickupEstimateMinutes} min` : ''].filter(Boolean).join(' · ') || 'A IA não informa prazo';
        const instructions = (profile?.instructions || '').trim();
        const rows = [
          ['Horário', `${hours} · ${dayText}`],
          ['Entrega e frete', freight],
          ['Retirada', s.pickupAddress || 'Endereço não informado'],
          ['Prazos', eta],
          ['Boas-vindas', s.aiWelcomeMessage ? `“${s.aiWelcomeMessage}”` : 'Mensagem padrão do sistema'],
          ['Instruções da empresa', instructions ? (instructions.length > 180 ? instructions.slice(0, 180) + '…' : instructions) : 'Roteiro padrão do CRM']
        ];
        $('aicRules').innerHTML = rows.map(([k, v]) => `<div><dt>${escapeHtml(k)}</dt><dd>${escapeHtml(v)}</dd></div>`).join('');
        const note = $('aicPlanNote');
        note.hidden = profile?.canCustomizeAi === true;
        if (!note.hidden) note.textContent = 'No plano Start a IA responde com o texto padrão (cardápio, horário e frete). Boas-vindas e tom próprios ficam no plano Pro ou Enterprise.';
      };

      const paintStatus = () => {
        const on = profile?.enabled !== false;
        const pill = $('aicPill');
        pill.textContent = on ? 'IA ligada' : 'IA desligada';
        pill.classList.toggle('is-off', !on);
        $('aicState').textContent = on ? 'Ligada' : 'Desligada';
        $('aicState').className = on ? 'att-open' : 'att-closed';
        $('aicStateNote').textContent = on ? 'Responde sozinha no WhatsApp' : 'Ninguém recebe resposta automática';
        const toggle = $('aicToggle');
        toggle.disabled = false;
        toggle.textContent = on ? 'Desligar IA' : 'Ligar IA';
        const s = profile?.settings || {};
        const open = AttendanceCalc.isOpen(s.serviceDays || [], s.serviceStart || '', s.serviceEnd || '');
        $('aicOpen').textContent = open ? 'Aberto' : 'Fechado';
        $('aicOpen').className = open ? 'att-open' : 'att-closed';
        $('aicToday').textContent = AttendanceCalc.describeToday(s.serviceDays || [], s.serviceStart || '', s.serviceEnd || '');
        const test = s.aiTestMode === true;
        $('aicTestState').textContent = test ? 'Ligado' : 'Desligado';
        $('aicTestState').className = test ? 'att-closed' : 'att-open';
        $('aicTestNote').textContent = test ? `Só ${s.aiTestNumbers || 'o número autorizado'} recebe resposta` : 'Todos os clientes recebem resposta';
      };

      const loadProfile = async () => {
        try { profile = await Api.request('/api/crm/whatsapp/assistant-profile'); paintStatus(); paintRules(); }
        catch (err) { $('aicRules').innerHTML = `<div><dt>Não foi possível carregar</dt><dd>${escapeHtml(err.message || '')}</dd></div>`; }
      };

      $('aicToggle').addEventListener('click', async () => {
        const next = !(profile?.enabled !== false);
        const btn = $('aicToggle');
        btn.disabled = true;
        try {
          const saved = await Api.request('/api/crm/whatsapp/assistant', { method: 'PUT', body: JSON.stringify({ enabled: next }) });
          profile = { ...(profile || {}), enabled: !!saved?.enabled };
          paintStatus();
          toast(next ? 'Inteligência artificial ligada.' : 'Inteligência artificial desligada.');
        } catch (err) { toast(err.message || 'Não foi possível alterar a IA.', 'error'); btn.disabled = false; }
      });

      // ---- test chat (single message, same endpoint as the WhatsApp drawer)
      const chat = $('aicChat');
      const addMsg = (who, text, meta = '') => {
        chat.querySelector('.aic-chat-empty')?.remove();
        const row = document.createElement('div');
        row.className = `aic-msg is-${who}`;
        row.innerHTML = `<p>${escapeHtml(text)}</p>${meta ? `<small>${escapeHtml(meta)}</small>` : ''}`;
        chat.appendChild(row);
        chat.scrollTop = chat.scrollHeight;
        return row;
      };
      const ask = async text => {
        const message = String(text || '').trim();
        if (!message) return;
        const send = $('aicSend');
        send.disabled = true;
        $('aicInput').value = '';
        addMsg('user', message);
        const pending = addMsg('ai', 'Pensando...');
        try {
          const r = await Api.request('/api/crm/ai/suggest-reply', { method: 'POST', body: JSON.stringify({ incomingMessage: message }) });
          pending.querySelector('p').textContent = r?.suggestedReply || '(sem resposta)';
          pending.insertAdjacentHTML('beforeend', `<small>IA${r?.tokensUsed ? ` · ${escapeHtml(String(r.tokensUsed))} tokens` : ''}</small>`);
          loadHistory();
        } catch (err) {
          pending.classList.add('is-error');
          pending.querySelector('p').textContent = err.message || 'Não foi possível gerar a resposta agora.';
        } finally { send.disabled = false; $('aicInput').focus(); }
      };
      $('aicForm').addEventListener('submit', e => { e.preventDefault(); ask($('aicInput').value); });
      $('aicSamples').querySelectorAll('[data-sample]').forEach(b => b.addEventListener('click', () => ask(b.dataset.sample)));

      // ---- live conversations: one tap pauses or resumes the AI for a customer
      const ago = value => {
        if (!value) return '';
        const min = Math.max(0, Math.round((Date.now() - new Date(value).getTime()) / 60000));
        if (min < 1) return 'agora';
        if (min < 60) return `há ${min} min`;
        if (min < 1440) return `há ${Math.floor(min / 60)} h`;
        return `há ${Math.floor(min / 1440)} d`;
      };
      const paintChats = () => {
        const waiting = chats.filter(c => c.needsHumanAttention).length;
        $('aicWaiting').textContent = String(waiting);
        $('aicWaiting').className = waiting ? 'att-closed' : '';
        $('aicPaused').textContent = `${chats.filter(c => c.isAiMuted).length} com a IA pausada`;
        const box = $('aicConvos');
        if (!chats.length) { box.innerHTML = '<p class="aic-empty">Nenhuma conversa ativa. As mensagens recebidas aparecem aqui.</p>'; return; }
        box.innerHTML = chats.slice(0, 12).map(c => `
          <article class="aic-convo${c.needsHumanAttention ? ' is-waiting' : ''}" data-phone="${attr(c.phone)}">
            <div class="aic-convo-main">
              <strong>${escapeHtml(c.displayName || c.phone)}</strong>
              ${c.needsHumanAttention ? `<span class="aic-tag">${escapeHtml(c.reasonLabel || 'Pediu atendente')}</span>` : ''}
              <small>${escapeHtml(c.lastMessage || 'Sem mensagens')}${c.lastMessageAt ? ` · ${ago(c.lastMessageAt)}` : ''}</small>
            </div>
            <button type="button" class="aic-switch${c.isAiMuted ? '' : ' is-on'}" data-toggle aria-pressed="${!c.isAiMuted}" title="${c.isAiMuted ? 'IA pausada: clique para religar' : 'IA ativa: clique para pausar'}">${c.isAiMuted ? 'IA pausada' : 'IA ativa'}</button>
          </article>`).join('');
        box.querySelectorAll('.aic-convo').forEach(row => row.querySelector('[data-toggle]').addEventListener('click', async e => {
          const btn = e.currentTarget;
          const chat = chats.find(c => c.phone === row.dataset.phone);
          if (!chat || btn.disabled) return;
          const next = !chat.isAiMuted;
          btn.disabled = true;
          chat.isAiMuted = next;
          paintChats();
          try {
            const r = await Api.request(`/api/crm/attendance/${encodeURIComponent(chat.phone)}/ai-toggle`, { method: 'PATCH', body: JSON.stringify({ isAiMuted: next }) });
            if (typeof r?.isAiMuted === 'boolean') chat.isAiMuted = r.isAiMuted;
            toast(chat.isAiMuted ? 'IA pausada para este cliente.' : 'IA religada para este cliente.');
          } catch (err) { chat.isAiMuted = !next; toast(err.message || 'Não foi possível alterar a IA deste cliente.', 'error'); }
          paintChats();
        }));
      };
      const loadChats = async () => {
        try {
          const rows = await Api.request('/api/crm/attendance');
          if (!alive()) return;
          chats = Array.isArray(rows) ? rows : [];
          paintChats();
        } catch (err) {
          if (alive()) $('aicConvos').innerHTML = `<p class="aic-empty">${err.status === 403 ? 'Seu perfil não pode ver as conversas.' : 'Não foi possível carregar as conversas agora.'}</p>`;
        }
      };

      // ---- what the AI answered recently (real log, no mock)
      const loadHistory = async () => {
        const box = $('aicHistory');
        if (!box) return;
        try {
          const page = await Api.request('/api/crm/ai/history?pageSize=8');
          const items = page?.items || [];
          box.innerHTML = items.length ? items.map(i => `
            <article class="aic-hist">
              <div class="aic-hist-q">${escapeHtml(String(i.prompt || '').slice(0, 160))}</div>
              <div class="aic-hist-a">${escapeHtml(String(i.response || '').slice(0, 320))}</div>
              <small>${escapeHtml(i.feature || 'IA')} · ${i.tokensUsed ? `${i.tokensUsed} tokens · ` : ''}${i.latencyMs ? `${i.latencyMs} ms · ` : ''}${new Date(i.createdAtUtc).toLocaleString('pt-BR')}</small>
            </article>`).join('') : '<p class="aic-empty">Ainda não há respostas registradas. Use o teste ao lado para gerar a primeira.</p>';
        } catch (err) { box.innerHTML = `<p class="aic-empty">${err.status === 403 ? 'Seu perfil não pode ver o histórico da IA.' : 'Não foi possível carregar o histórico agora.'}</p>`; }
      };

      await Promise.all([loadProfile(), loadChats(), loadHistory()]);
      timer = setInterval(() => { if (!alive()) { clearInterval(timer); return; } if (!document.hidden) { loadChats(); loadProfile(); } }, 15000);
    },

    // -----------------------------------------------------------------------
    // CRM PRODUCTS & SERVICES VIEW (Catalog, Pricing, Billing Cycles)
    // -----------------------------------------------------------------------
    async renderProducts(container) {
      const tenant = AuthStore.activeTenant || {};
      const branding = tenant.branding || {};
      const slug = tenant.slug || '';
      const shortLink = slug ? `${window.location.origin}/c/${encodeURIComponent(slug)}` : '';
      const roleName = String(tenant.role ?? '').toLowerCase();
      const canEditCatalog = ['owner', 'admin', '0', '1'].includes(roleName);
      const catalogColor = Branding.isValid(branding.catalogPrimaryColorHex) ? branding.catalogPrimaryColorHex : (Branding.isValid(branding.primaryColorHex) ? branding.primaryColorHex : Branding.DEFAULT_PRIMARY);
      // Readable text on the company color (primary buttons).
      const brandNow = getComputedStyle(document.documentElement).getPropertyValue('--brand-primary').trim();
      const onBrand = (() => {
        if (!Branding.isValid(brandNow)) return '#04130d';
        const n = parseInt(brandNow.slice(1), 16);
        const lum = (0.2126 * ((n >> 16) & 255) + 0.7152 * ((n >> 8) & 255) + 0.0722 * (n & 255)) / 255;
        return lum > 0.6 ? '#0b1220' : '#ffffff';
      })();

      const ic = (paths, size = 16) => `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;
      const ICON = {
        link: ic('<path d="M10 13a5 5 0 0 0 7.07 0l3-3a5 5 0 0 0-7.07-7.07l-1.7 1.7"/><path d="M14 11a5 5 0 0 0-7.07 0l-3 3a5 5 0 0 0 7.07 7.07l1.7-1.7"/>'),
        gear: ic('<circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 4.68 15a1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.65 1.65 0 0 0 9 4.68a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.65 1.65 0 0 0 19.4 9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/>'),
        folder: ic('<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>'),
        folderWarn: ic('<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/><line x1="12" y1="10.5" x2="12" y2="14"/><line x1="12" y1="16.6" x2="12.01" y2="16.6"/>', 34),
        box: ic('<path d="M21 8l-9-5-9 5v8l9 5 9-5z"/><path d="M3.3 7.5L12 12.5l8.7-5"/><line x1="12" y1="22" x2="12" y2="12.5"/>'),
        eye: ic('<path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7S1 12 1 12z"/><circle cx="12" cy="12" r="3"/>'),
        camera: ic('<path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"/><circle cx="12" cy="13" r="4"/>'),
        back: ic('<line x1="19" y1="12" x2="5" y2="12"/><polyline points="12 19 5 12 12 5"/>'),
        edit: ic('<path d="M12 20h9"/><path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4z"/>'),
        plus: ic('<line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/>'),
        copy: ic('<rect x="9" y="9" width="13" height="13" rx="2"/><path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"/>'),
        external: ic('<path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/>'),
        download: ic('<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/>'),
        search: ic('<circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>'),
        trash: ic('<polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6M14 11v6"/><path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2"/>')
      };

      container.innerHTML = `
        <div class="vit" style="--vit-on:${onBrand}">
          <header class="vit-head">
            <div class="vit-head-text">
              <h2>Vitrine &amp; Cardápio</h2>
              <p>Organize seus itens por categoria e escolha o que aparece para os clientes.</p>
            </div>
            <div class="vit-head-actions">
              <button type="button" class="vit-btn" id="vitrineLookBtn" ${canEditCatalog ? '' : 'disabled'} title="${canEditCatalog ? 'Cor do cardápio' : 'Somente o administrador altera a aparência'}">${ICON.gear}<span>Aparência</span></button>
              <button type="button" class="vit-btn is-primary" id="vitrineLinkBtn">${ICON.link}<span>Link do Cardápio</span></button>
            </div>
          </header>
          <div class="vit-metrics" id="vitrineMetrics" aria-label="Resumo da vitrine"></div>
          <div id="vitrineHome">
            <div class="vit-section-head">
              <h3>Categorias</h3>
              <button type="button" class="vit-btn is-accent" id="newCategoryBtn">${ICON.plus}<span>Nova Categoria</span></button>
            </div>
            <label class="vit-search">${ICON.search}<input type="search" id="productSearchInput" placeholder="Buscar item por nome, código ou categoria…" aria-label="Buscar produto" autocomplete="off"></label>
            <div class="vit-grid" id="vitrineGrid"><div class="vit-empty"><span class="spinner"></span></div></div>
          </div>
          <section class="vit-open" id="vitrineOpen" hidden></section>
        </div>
      `;

      const home = document.getElementById('vitrineHome');
      const grid = document.getElementById('vitrineGrid');
      const openPane = document.getElementById('vitrineOpen');
      const metrics = document.getElementById('vitrineMetrics');
      const NONE = '__none__';
      const typeKey = value => ({ 0: 'product', 1: 'service', 2: 'subscription', Product: 'product', Service: 'service', Subscription: 'subscription' }[value] || 'service');
      const typeValue = value => ({ product: 0, service: 1, subscription: 2 }[value] ?? 1);
      const money = (value, currency) => Number(value).toLocaleString('pt-BR', { style: 'currency', currency: currency || 'BRL' });
      const plural = (n, one, many) => `${n} ${n === 1 ? one : many}`;
      const ACCENT_IDEAS = ['Destaque', 'Mais Vendido', 'Promoção', 'Novo'];
      const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
      const IMAGE_MAX_BYTES = 5 * 1024 * 1024;
      let products = [];
      let categories = [];
      let openKey = null;
      let query = '';

      const thumbHtml = (p, cls = '') => `<span class="prod-thumb ${cls} ${p.imageUrl ? '' : 'is-fallback'}">${p.imageUrl ? `<img src="${attr(p.imageUrl)}" alt="" loading="lazy">` : ''}<b>${escapeHtml(initialsOf(p.name))}</b></span>`;

      // Items whose category is missing (never linked, or the category was deleted) are gathered in "Sem Categoria".
      const orphans = () => {
        const known = new Set(categories.map(c => c.id));
        return products.filter(p => !p.categoryId || !known.has(p.categoryId));
      };
      const rowsOf = key => (key === NONE ? orphans() : products.filter(p => p.categoryId === key));
      const countOf = list => ({ total: list.length, visible: list.filter(p => p.isActive).length });

      const paintMetrics = () => {
        const visible = products.filter(p => p.isActive).length;
        const missing = products.filter(p => !p.imageUrl).length;
        metrics.innerHTML = `
          <span class="vit-chip">${ICON.folder}<b>${categories.length}</b> ${categories.length === 1 ? 'Categoria' : 'Categorias'}</span>
          <span class="vit-chip">${ICON.box}<b>${products.length}</b> ${products.length === 1 ? 'Produto' : 'Produtos'}</span>
          <span class="vit-chip">${ICON.eye}<b>${visible}</b> ${visible === 1 ? 'Visível' : 'Visíveis'} no Cardápio</span>
          <button type="button" class="vit-chip is-action ${missing ? 'is-warn' : 'is-ok'}" id="missingPhotosChip" ${missing ? '' : 'disabled'} title="${missing ? 'Enviar fotos dos itens que ainda não têm' : 'Todos os itens têm foto'}">${ICON.camera}<b>${missing}</b> Sem Foto</button>`;
        document.getElementById('missingPhotosChip')?.addEventListener('click', openMissingPhotos);
      };

      const coverHtml = c => `<div class="vit-cover ${c.imageUrl ? '' : 'is-fallback'}">${c.imageUrl ? `<img src="${attr(c.imageUrl)}" alt="" loading="lazy">` : `<b>${escapeHtml(initialsOf(c.name))}</b>`}</div>`;

      const paintGrid = () => {
        paintMetrics();
        const lost = orphans();

        const term = query.trim().toLowerCase();
        if (term) {
          const hits = products.filter(p => `${p.name} ${p.sku || ''} ${p.category || ''}`.toLowerCase().includes(term));
          grid.classList.add('is-results');
          grid.innerHTML = hits.length
            ? `<ul class="vit-list">${hits.map(rowHtml).join('')}</ul>`
            : '<div class="vit-empty"><strong>Nenhum item encontrado</strong><p>Tente outro nome, código ou categoria.</p></div>';
          bindRows(grid);
          return;
        }
        grid.classList.remove('is-results');
        const cards = [];
        if (lost.length) {
          const n = countOf(lost);
          cards.push(`
            <article class="vit-card is-orphan">
              <div class="vit-cover is-orphan">${ICON.folderWarn}</div>
              <div class="vit-card-body">
                <strong>Sem Categoria</strong>
                <small>${plural(n.total, 'item', 'itens')} · ${plural(n.visible, 'visível', 'visíveis')}</small>
                <button type="button" class="vit-btn is-small" data-open-cat="${NONE}">Abrir</button>
              </div>
            </article>`);
        }
        categories.forEach(c => {
          const n = countOf(rowsOf(c.id));
          cards.push(`
            <article class="vit-card ${c.isActive === false ? 'is-hidden' : ''}">
              ${coverHtml(c)}
              <div class="vit-card-body">
                <strong>${escapeHtml(c.name)}${c.isActive === false ? ' <span class="vit-pill is-off">Oculta</span>' : ''}</strong>
                <small>${plural(n.total, 'item', 'itens')} · ${plural(n.visible, 'visível', 'visíveis')}</small>
                <button type="button" class="vit-btn is-small" data-open-cat="${attr(c.id)}">Abrir</button>
              </div>
            </article>`);
        });

        grid.innerHTML = cards.length ? cards.join('') : `
          <div class="vit-empty">
            ${ICON.folder.replace('width="16" height="16"', 'width="34" height="34"')}
            <strong>Sua vitrine está vazia</strong>
            <p>Crie a primeira categoria (ex.: Consultas, Pizzas, Bebidas) e depois adicione os itens dela.</p>
          </div>`;
        grid.querySelectorAll('[data-open-cat]').forEach(btn => btn.addEventListener('click', () => openCategory(btn.dataset.openCat)));
      };

      const closeCategory = () => {
        openKey = null;
        openPane.hidden = true;
        home.hidden = false;
      };

      const productPayload = (current, overrides = {}) => ({
        name: current.name,
        sku: current.sku,
        category: current.category,
        type: typeValue(typeKey(current.type)),
        unitPrice: current.unitPrice,
        currency: current.currency,
        billingCycle: current.billingCycle,
        description: current.description,
        imageUrl: current.imageUrl || '',
        accentLabel: current.accentLabel,
        displayOrder: current.displayOrder,
        estimatedDurationMinutes: current.estimatedDurationMinutes,
        serviceModalities: typeKey(current.type) === 'service' ? current.serviceModalities : undefined,
        preparationNotes: typeKey(current.type) === 'service' ? current.preparationNotes : undefined,
        ...overrides
      });

      const checkImage = file => {
        if (!IMAGE_TYPES.includes(file.type)) throw new Error('Formato não permitido. Use JPG, PNG ou WEBP.');
        if (file.size > IMAGE_MAX_BYTES) throw new Error('A imagem passa de 5 MB.');
      };

      // Photo straight from a list row: upload, then save it on the product.
      const sendProductPhoto = async (productId, file) => {
        checkImage(file);
        const uploaded = await Api.crm.products.uploadImage(file);
        const current = await Api.crm.products.get(productId);
        await Api.crm.products.update(current.id, productPayload(current, { imageUrl: uploaded.url }));
      };

      const rowHtml = p => `
        <li class="vit-row ${p.isActive ? '' : 'is-off'}">
          ${thumbHtml(p, 'vit-thumb')}
          <div class="vit-row-main">
            <strong>${escapeHtml(p.name)}</strong>
            <span class="vit-row-line">
              <b class="vit-price">${money(p.unitPrice, p.currency)}</b>
              ${p.accentLabel ? `<span class="vit-pill">${escapeHtml(p.accentLabel)}</span>` : ''}
              ${p.isActive ? '' : '<span class="vit-pill is-off">Oculto</span>'}
            </span>
            ${p.description ? `<p class="vit-row-desc">${escapeHtml(p.description)}</p>` : ''}
          </div>
          <div class="vit-row-actions">
            <label class="vit-icon-btn" title="${p.imageUrl ? 'Trocar foto' : 'Enviar foto'}">${ICON.camera}<span class="sr-only">${p.imageUrl ? 'Trocar foto' : 'Enviar foto'} de ${escapeHtml(p.name)}</span>
              <input type="file" accept="image/jpeg,image/png,image/webp" data-photo="${attr(p.id)}" hidden>
            </label>
            <button type="button" class="vit-icon-btn is-labeled" data-edit="${attr(p.id)}" title="Editar item">${ICON.edit}<span>Editar</span></button>
            <label class="ios-switch" title="${p.isActive ? 'Visível no cardápio' : 'Oculto do cardápio'}">
              <input type="checkbox" data-status="${attr(p.id)}" aria-label="Visível no cardápio: ${attr(p.name)}" ${p.isActive ? 'checked' : ''}>
              <span></span>
            </label>
          </div>
        </li>`;

      const bindRows = scope => {
        scope.querySelectorAll('[data-edit]').forEach(btn => btn.addEventListener('click', () => openProductModal(btn.dataset.edit)));
        scope.querySelectorAll('[data-status]').forEach(input => input.addEventListener('change', async () => {
          input.disabled = true;
          try {
            await Api.crm.products.setStatus(input.dataset.status, input.checked);
            await refresh();
          } catch (err) {
            input.checked = !input.checked;
            toast(err.message, 'error');
            input.disabled = false;
          }
        }));
        scope.querySelectorAll('[data-photo]').forEach(input => input.addEventListener('change', async () => {
          const file = input.files?.[0];
          if (!file) return;
          const button = input.closest('.vit-icon-btn');
          button?.classList.add('is-busy');
          try {
            await sendProductPhoto(input.dataset.photo, file);
            toast('Foto enviada.');
            await refresh();
          } catch (err) {
            toast(err.message, 'error');
            button?.classList.remove('is-busy');
            input.value = '';
          }
        }));
      };

      const openCategory = key => {
        const isNone = key === NONE;
        const category = isNone ? null : categories.find(c => c.id === key);
        if (!isNone && !category) return;
        openKey = key;
        home.hidden = true;
        openPane.hidden = false;
        const rows = rowsOf(key);
        const n = countOf(rows);
        openPane.innerHTML = `
          <button type="button" class="vit-btn" id="closeCategoryBtn">${ICON.back}<span>Voltar para Categorias</span></button>
          <header class="vit-open-head">
            ${isNone ? `<div class="vit-cover is-orphan is-mini">${ICON.folderWarn}</div>` : coverHtml(category).replace('vit-cover', 'vit-cover is-mini')}
            <div class="vit-open-title">
              <h3>${isNone ? 'Sem Categoria' : escapeHtml(category.name)}</h3>
              <p>${plural(n.total, 'item', 'itens')} · ${plural(n.visible, 'visível', 'visíveis')}${isNone ? ' · escolha uma categoria para cada item' : ''}</p>
            </div>
            <div class="vit-open-actions">
              ${isNone ? '' : `<button type="button" class="vit-btn" id="editCategoryBtn">${ICON.edit}<span>Editar categoria</span></button>
              <button type="button" class="vit-btn is-primary" id="newProductInCategory">${ICON.plus}<span>Novo Produto nesta categoria</span></button>`}
            </div>
          </header>
          <ul class="vit-list">
            ${rows.length ? rows.map(rowHtml).join('') : '<li class="vit-empty"><strong>Categoria vazia</strong><p>Adicione o primeiro produto desta categoria.</p></li>'}
          </ul>`;
        document.getElementById('closeCategoryBtn').addEventListener('click', closeCategory);
        document.getElementById('newProductInCategory')?.addEventListener('click', () => openProductModal(null, category.name));
        document.getElementById('editCategoryBtn')?.addEventListener('click', () => openCategoryModal(category));
        bindRows(openPane);
      };

      const refresh = async () => {
        const [cats, page] = await Promise.all([
          Api.crm.categories.list(),
          Api.crm.products.list({ pageNumber: 1, pageSize: 200 })
        ]);
        categories = Array.isArray(cats) ? cats : [];
        products = page.items || page.Items || [];
        paintGrid();
        if (openKey === NONE && !orphans().length) {
          closeCategory();
          toast('Todos os itens já estão em uma categoria.');
        } else if (openKey && openKey !== NONE && !categories.some(c => c.id === openKey)) {
          closeCategory();
        } else if (openKey) {
          openCategory(openKey);
        }
      };

      // ---- bulk photo upload (items without a picture, all categories) ------------------------------------------
      const openMissingPhotos = async () => {
        let rows = [];
        try { rows = await Api.crm.products.missingPhotos(); } catch (err) { toast(err.message, 'error'); return; }
        const byId = new Map(products.map(p => [p.id, p]));
        const itemHtml = p => `
          <li data-row="${attr(p.id)}">
            ${thumbHtml(byId.get(p.id) || p, 'vit-thumb')}
            <span class="vit-missing-main"><strong>${escapeHtml(p.name)}</strong><small>${escapeHtml(p.category || 'Sem categoria')}</small></span>
            <label class="vit-btn is-small">${ICON.camera}<span>Enviar foto</span>
              <input type="file" accept="image/jpeg,image/png,image/webp" data-photo="${attr(p.id)}" hidden>
            </label>
          </li>`;
        openModal(`Itens sem foto (${rows.length})`, `
          <p class="vit-modal-hint">Escolha uma imagem (JPG, PNG ou WEBP, até 5 MB) para cada item. Cada foto é salva na hora.</p>
          <ul class="vit-missing">
            ${rows.length ? rows.map(itemHtml).join('') : '<li class="vit-empty"><strong>Todos os itens têm foto.</strong></li>'}
          </ul>`);
        document.querySelectorAll('.vit-missing [data-photo]').forEach(input => input.addEventListener('change', async () => {
          const file = input.files?.[0];
          if (!file) return;
          const label = input.closest('label');
          const row = input.closest('li');
          label.classList.add('is-busy');
          label.querySelector('span').textContent = 'Enviando...';
          try {
            await sendProductPhoto(input.dataset.photo, file);
            row.remove();
            toast('Foto enviada.');
            const left = document.querySelectorAll('.vit-missing [data-photo]').length;
            const title = document.querySelector('#crmModal .modal-panel > header h3');
            if (title) title.textContent = `Itens sem foto (${left})`;
            if (!left) document.querySelector('.vit-missing').innerHTML = '<li class="vit-empty"><strong>Todos os itens têm foto.</strong></li>';
            await refresh();
          } catch (err) {
            toast(err.message, 'error');
            label.classList.remove('is-busy');
            label.querySelector('span').textContent = 'Enviar foto';
            input.value = '';
          }
        }));
      };

      // ---- public link: QR for the counter, short link, copy, open --------------------------------------------
      document.getElementById('vitrineLinkBtn')?.addEventListener('click', () => {
        if (!shortLink) { toast('Esta empresa ainda não tem um endereço (slug) para o cardápio.', 'error'); return; }
        let qrSvg = '';
        try { qrSvg = QrCode.svg(shortLink, 'QR Code do cardápio'); } catch (_) { qrSvg = ''; }
        openModal('Link do Cardápio', `
          <div class="vit-link">
            <div class="vit-qr" id="vitQr">${qrSvg || '<p class="vit-modal-hint">Não foi possível gerar o QR Code. Use o link abaixo.</p>'}</div>
            <p class="vit-modal-hint vit-center">Aponte a câmera do celular para o QR Code. Imprima e deixe no balcão ou nas mesas.</p>
            <label class="vit-field">Link do cardápio
              <span class="vit-copy-row">
                <input class="form-control" id="vitrineShort" readonly value="${attr(shortLink)}">
                <button type="button" class="vit-btn is-primary" id="copyShortLink">${ICON.copy}<span>Copiar Link</span></button>
              </span>
            </label>
            <div class="vit-link-actions">
              <a class="vit-btn" href="${attr(shortLink)}" target="_blank" rel="noopener">${ICON.external}<span>Abrir Catálogo em Nova Aba</span></a>
              <button type="button" class="vit-btn" id="downloadQr" ${qrSvg ? '' : 'disabled'}>${ICON.download}<span>Baixar QR Code</span></button>
            </div>
            <p class="vit-modal-hint vit-center">Clientes que falam com você no WhatsApp recebem um link pessoal automaticamente.</p>
          </div>`);
        document.getElementById('copyShortLink')?.addEventListener('click', async () => {
          const input = document.getElementById('vitrineShort');
          try { await navigator.clipboard.writeText(input.value); toast('Link copiado.'); }
          catch { input.focus(); input.select(); toast('Selecione o link e copie com Ctrl+C.', 'error'); }
        });
        document.getElementById('downloadQr')?.addEventListener('click', () => {
          try {
            const a = document.createElement('a');
            a.href = QrCode.png(shortLink, 16);
            a.download = `qr-cardapio-${slug}.png`;
            document.body.appendChild(a);
            a.click();
            a.remove();
          } catch (err) { toast(err.message, 'error'); }
        });
      });

      // ---- appearance: only the accent color (the public page is always the warm light layout) -----------------
      document.getElementById('vitrineLookBtn')?.addEventListener('click', () => {
        const SWATCHES = ['#10b981', '#0ea5e9', '#6366f1', '#f59e0b', '#ef4444', '#ec4899', '#18181b'];
        openModal('Aparência do cardápio', `
          <form id="vitrineLookForm" class="vit-look">
            <p class="vit-modal-hint">A cor aparece em detalhes do cardápio: faixa do topo, etiquetas e destaques. O fundo é sempre claro e os botões pretos, para boa leitura no celular.</p>
            <div class="vit-swatches" role="group" aria-label="Cores sugeridas">
              ${SWATCHES.map(c => `<button type="button" class="vit-swatch" data-color="${c}" style="--sw:${c}" aria-label="Usar ${c}"></button>`).join('')}
              <label class="vit-swatch is-custom" title="Escolher outra cor"><input type="color" name="color" id="vitColor" value="${attr(catalogColor)}"></label>
            </div>
            <div class="vit-look-preview" id="vitLookPreview" style="--acc:${attr(catalogColor)}">
              <span class="vit-look-strip"></span>
              <div><strong>Sua empresa</strong><span class="vit-look-tag">Mais Vendido</span></div>
            </div>
            <div class="form-actions"><button class="vit-btn is-primary" type="submit"><span>Salvar</span></button></div>
          </form>`);
        const color = document.getElementById('vitColor');
        const preview = document.getElementById('vitLookPreview');
        const sync = () => { preview.style.setProperty('--acc', color.value); };
        color.addEventListener('input', sync);
        document.querySelectorAll('.vit-swatch[data-color]').forEach(b => b.addEventListener('click', () => { color.value = b.dataset.color; sync(); }));
        bindForm('vitrineLookForm', async data => {
          const saved = await Api.request('/api/tenant/catalog-appearance', {
            method: 'PUT',
            body: JSON.stringify({ catalogPrimaryColorHex: data.color, whatsappNumber: tenant.whatsappNumber || '' })
          });
          if (AuthStore.activeTenant) {
            AuthStore.activeTenant.branding = { ...(AuthStore.activeTenant.branding || {}), catalogPrimaryColorHex: saved?.catalogPrimaryColorHex || data.color };
          }
          closeModal();
          toast('Aparência do cardápio salva.');
        });
      });

      // ---- category create / edit / delete -----------------------------------------------------------------------
      const openCategoryModal = category => {
        const editing = !!category;
        const photo = { file: null, objectUrl: null, removed: false };
        openModal(editing ? 'Editar categoria' : 'Nova categoria', `
          <form id="categoryForm" class="vit-cat-form" novalidate>
            <div class="vit-cat-photo">
              <button type="button" class="vit-cat-preview" id="catPreview" aria-label="Escolher foto da categoria"></button>
              <div class="vit-cat-photo-info">
                <strong>Foto da categoria</strong>
                <small>Aparece na vitrine do cardápio. JPG, PNG ou WEBP até 5 MB.</small>
                <span class="vit-inline">
                  <button type="button" class="vit-btn is-small" id="catPick">${ICON.camera}<span>Escolher foto</span></button>
                  <button type="button" class="vit-btn is-small" id="catRemove" hidden>Remover</button>
                </span>
                <input type="file" id="catFile" accept="image/jpeg,image/png,image/webp" hidden>
                <small class="error-text" id="catPhotoError" role="alert"></small>
              </div>
            </div>
            <label class="vit-field">Nome da categoria<input name="name" class="form-control" maxlength="100" required placeholder="Ex: Consultas, Pizzas, Bebidas" value="${attr(category?.name || '')}"></label>
            ${editing ? `<label class="vit-check"><input type="checkbox" name="visible" ${category.isActive === false ? '' : 'checked'}> Visível no cardápio</label>` : ''}
            <div class="vit-modal-actions">
              ${editing ? `<button type="button" class="vit-btn is-danger" id="catDelete">${ICON.trash}<span>Excluir</span></button>` : '<span></span>'}
              <button type="submit" class="vit-btn is-primary"><span>${editing ? 'Salvar' : 'Criar categoria'}</span></button>
            </div>
          </form>`);
        const form = document.getElementById('categoryForm');
        const preview = document.getElementById('catPreview');
        const fileInput = document.getElementById('catFile');
        const err = document.getElementById('catPhotoError');
        const current = () => (photo.removed ? '' : (photo.objectUrl || category?.imageUrl || ''));
        const paint = () => {
          const src = current();
          preview.classList.toggle('is-fallback', !src);
          preview.innerHTML = `${src ? `<img src="${attr(src)}" alt="">` : ''}<b>${escapeHtml(initialsOf(form.name.value || category?.name || 'C'))}</b>`;
          document.getElementById('catRemove').hidden = !src;
          document.getElementById('catPick').querySelector('span').textContent = src ? 'Trocar foto' : 'Escolher foto';
        };
        const setPhoto = file => {
          if (!file) return;
          try { checkImage(file); } catch (e) { err.textContent = e.message; return; }
          err.textContent = '';
          if (photo.objectUrl) URL.revokeObjectURL(photo.objectUrl);
          photo.file = file; photo.objectUrl = URL.createObjectURL(file); photo.removed = false;
          paint();
        };
        paint();
        preview.addEventListener('click', () => fileInput.click());
        document.getElementById('catPick').addEventListener('click', () => fileInput.click());
        fileInput.addEventListener('change', () => { setPhoto(fileInput.files[0]); fileInput.value = ''; });
        document.getElementById('catRemove').addEventListener('click', () => {
          if (photo.objectUrl) URL.revokeObjectURL(photo.objectUrl);
          photo.file = null; photo.objectUrl = null; photo.removed = true; err.textContent = '';
          paint();
        });
        form.name.addEventListener('input', () => { if (!current()) paint(); });
        document.getElementById('catDelete')?.addEventListener('click', async () => {
          const n = countOf(rowsOf(category.id)).total;
          const ok = await confirmModal({
            title: 'Excluir categoria',
            message: n ? `A categoria “${category.name}” será excluída. ${n === 1 ? 'O item dela não será apagado: vai' : `Os ${n} itens dela não serão apagados: vão`} para “Sem Categoria”.` : `Excluir a categoria “${category.name}”?`,
            confirmText: 'Excluir',
            isDestructive: true
          });
          if (!ok) return;
          try {
            await Api.crm.categories.remove(category.id);
            toast('Categoria excluída.');
            await refresh();
          } catch (e) { toast(e.message, 'error'); }
        });
        bindForm('categoryForm', async data => {
          const name = String(data.name || '').trim();
          if (!name) throw new Error('Informe o nome da categoria.');
          let imageUrl = photo.removed ? '' : (category?.imageUrl || '');
          if (photo.file) imageUrl = (await Api.crm.products.uploadImage(photo.file)).url;
          if (editing) {
            await Api.crm.categories.update(category.id, { name, imageUrl, displayOrder: category.displayOrder ?? 0, isActive: data.visible === 'on' });
          } else {
            await Api.crm.categories.create({ name, imageUrl, displayOrder: categories.length });
          }
          if (photo.objectUrl) URL.revokeObjectURL(photo.objectUrl);
          closeModal();
          toast(editing ? 'Categoria atualizada.' : 'Categoria criada.');
          await refresh();
        });
      };
      document.getElementById('newCategoryBtn')?.addEventListener('click', () => openCategoryModal(null));

      // ---- one modal for product create and edit -----------------------------------------------------------------
      const openProductModal = async (productId, presetCategory = '') => {
        let existing = null;
        if (productId) {
          try { existing = await Api.crm.products.get(productId); } catch (err) { toast(err.message, 'error'); return; }
        }
        const selectedType = existing ? typeKey(existing.type) : 'service';
        const serviceModalities = Array.isArray(existing?.serviceModalities) && existing.serviceModalities.length ? existing.serviceModalities : ['presencial'];
        // Category choices: the real categories, plus the item's old free-text name when it has no category yet.
        const names = categories.map(c => c.name);
        const legacy = (existing?.category || '').trim();
        const legacyIsNew = !!legacy && !names.some(n => n.toLowerCase() === legacy.toLowerCase());
        const wanted = (presetCategory || legacy).trim().toLowerCase();
        const preselected = names.find(n => n.toLowerCase() === wanted) || (legacyIsNew && !presetCategory ? legacy : '');
        openModal(existing ? 'Editar Produto ou Serviço' : 'Novo Produto ou Serviço', `
          <form id="productModalForm" class="entity-form prod-form" novalidate>
            <div class="prod-photo form-span">
              <button type="button" class="prod-photo-preview" id="pfPreview" aria-label="Escolher foto do item"></button>
              <div class="prod-photo-info">
                <strong>Foto do item</strong>
                <small>JPG, PNG ou WEBP até 5 MB. Aparece na vitrine do catálogo. Arraste uma imagem para cá ou escolha do computador.</small>
                <div class="prod-photo-actions">
                  <button type="button" class="btn btn-secondary" id="pfPick">Escolher foto</button>
                  <button type="button" class="btn btn-secondary" id="pfRemove" hidden>Remover</button>
                </div>
                <input type="file" id="pfFile" accept="image/jpeg,image/png,image/webp" hidden>
                <small id="pfStatus" class="prod-photo-status" role="status" aria-live="polite"></small>
              </div>
            </div>
            <label class="form-span">Nome do Item<input name="name" class="form-control" placeholder="Ex: Consulta Médica Geral" maxlength="200" required value="${attr(existing?.name || '')}" /></label>
            <label>Código SKU<input name="code" class="form-control" placeholder="Ex: SRV-01" maxlength="100" required value="${attr(existing?.sku || '')}" /></label>
            <label>Categoria
              <select name="categoryChoice" id="pfCategory" class="form-control" required>
                <option value="" ${preselected ? '' : 'selected'} disabled>Escolha uma categoria…</option>
                ${names.map(n => `<option value="${attr(n)}" ${n === preselected ? 'selected' : ''}>${escapeHtml(n)}</option>`).join('')}
                ${legacyIsNew ? `<option value="${attr(legacy)}" ${legacy === preselected ? 'selected' : ''}>${escapeHtml(legacy)} (criar categoria)</option>` : ''}
                <option value="__new__">+ Nova categoria…</option>
              </select>
              <input name="categoryNew" id="pfCategoryNew" class="form-control" maxlength="100" placeholder="Nome da nova categoria" hidden />
            </label>
            <label>Tipo
              <select name="type" class="form-control" id="pfType">
                <option value="service" ${selectedType === 'service' ? 'selected' : ''}>Serviço</option>
                <option value="subscription" ${selectedType === 'subscription' ? 'selected' : ''}>Assinatura Mensal</option>
                <option value="product" ${selectedType === 'product' ? 'selected' : ''}>Produto / Licença</option>
              </select>
            </label>
            <label>Preço Unitário (R$)<input name="price" type="number" step="0.01" min="0" class="form-control" placeholder="0,00" required value="${attr(existing ? existing.unitPrice : '')}" /></label>
            <label class="form-span">Etiqueta de destaque
              <input name="accent" id="pfAccent" class="form-control" maxlength="40" placeholder="Ex: Mais Vendido" value="${attr(existing?.accentLabel || '')}" />
              <span class="prod-chips" aria-label="Sugestões de etiqueta">${ACCENT_IDEAS.map(t => `<button type="button" class="prod-chip" data-accent="${attr(t)}">${escapeHtml(t)}</button>`).join('')}</span>
            </label>
            <label>Ordem na vitrine<input name="order" type="number" min="0" max="100000" step="1" class="form-control" placeholder="0" value="${attr(existing?.displayOrder ?? 0)}" /><small class="prod-hint">Menor número aparece primeiro.</small></label>
            <label id="pfDurationWrap" ${selectedType === 'service' ? '' : 'hidden'}>Duração estimada (minutos)
              <input name="duration" id="pfDuration" type="number" min="1" max="1440" step="1" class="form-control" placeholder="Ex: 30" value="${attr(existing?.estimatedDurationMinutes || '')}" />
              <span class="prod-chips">${[15, 30, 45, 60, 90].map(m => `<button type="button" class="prod-chip" data-minutes="${m}">${m} min</button>`).join('')}</span>
            </label>
            <fieldset id="pfServiceWrap" class="form-span prod-service" ${selectedType === 'service' ? '' : 'hidden'}>
              <legend>Como o serviço é prestado</legend>
              <div class="prod-modalities">
                ${[['presencial', 'Presencial na unidade'], ['online', 'Online por vídeo'], ['domicilio', 'Domiciliar']].map(([key, label]) => `
                  <label class="check-label"><input type="checkbox" name="mod_${key}" ${serviceModalities.includes(key) ? 'checked' : ''}> ${label}</label>`).join('')}
              </div>
              <label>Orientações e requisitos prévios
                <textarea name="preparation" class="form-control" maxlength="500" placeholder="Ex: Jejum necessário de 8 horas. Trazer exames anteriores.">${escapeHtml(existing?.preparationNotes || '')}</textarea>
                <small class="prod-hint">Aparece no cardápio, antes de o cliente pedir o agendamento.</small>
              </label>
            </fieldset>
            <label class="form-span">Descrição Comercial<textarea name="description" class="form-control" placeholder="O que está incluído, preparo, orientações...">${escapeHtml(existing?.description || '')}</textarea></label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald" id="pfSave">${existing ? 'Salvar alterações' : 'Salvar Item'}</button>
            </div>
          </form>
        `);

        const form = document.getElementById('productModalForm');
        const preview = document.getElementById('pfPreview');
        const fileInput = document.getElementById('pfFile');
        const status = document.getElementById('pfStatus');
        const removeBtn = document.getElementById('pfRemove');
        const photo = { file: null, objectUrl: null, removed: false };
        const currentImage = () => (photo.removed ? '' : (photo.objectUrl || existing?.imageUrl || ''));
        const paintPreview = () => {
          const src = currentImage();
          const initials = escapeHtml(initialsOf(form.name.value || existing?.name || 'Item'));
          preview.classList.toggle('is-fallback', !src);
          preview.innerHTML = `${src ? `<img src="${attr(src)}" alt="Pré-visualização da foto">` : ''}<b>${initials}</b>`;
          preview.querySelector('img')?.addEventListener('error', e => { preview.classList.add('is-fallback'); e.target.remove(); });
          removeBtn.hidden = !src;
          document.getElementById('pfPick').textContent = src ? 'Trocar foto' : 'Escolher foto';
        };
        const setPhoto = file => {
          if (!file) return;
          if (!IMAGE_TYPES.includes(file.type)) { status.textContent = 'Formato não permitido. Use JPG, PNG ou WEBP.'; status.classList.add('error-text'); return; }
          if (file.size > IMAGE_MAX_BYTES) { status.textContent = 'A imagem passa de 5 MB.'; status.classList.add('error-text'); return; }
          if (photo.objectUrl) URL.revokeObjectURL(photo.objectUrl);
          photo.file = file; photo.objectUrl = URL.createObjectURL(file); photo.removed = false;
          status.classList.remove('error-text');
          status.textContent = `${file.name} · será enviada ao salvar.`;
          paintPreview();
        };
        paintPreview();
        preview.addEventListener('click', () => fileInput.click());
        document.getElementById('pfPick').addEventListener('click', () => fileInput.click());
        fileInput.addEventListener('change', () => { setPhoto(fileInput.files[0]); fileInput.value = ''; });
        removeBtn.addEventListener('click', () => {
          if (photo.objectUrl) URL.revokeObjectURL(photo.objectUrl);
          photo.file = null; photo.objectUrl = null; photo.removed = true;
          status.classList.remove('error-text'); status.textContent = existing?.imageUrl ? 'A foto será removida ao salvar.' : '';
          paintPreview();
        });
        ['dragenter', 'dragover'].forEach(ev => preview.addEventListener(ev, e => { e.preventDefault(); preview.classList.add('is-drag'); }));
        ['dragleave', 'drop'].forEach(ev => preview.addEventListener(ev, e => { e.preventDefault(); preview.classList.remove('is-drag'); }));
        preview.addEventListener('drop', e => setPhoto(e.dataTransfer?.files?.[0]));
        form.name.addEventListener('input', () => { if (!currentImage()) paintPreview(); });
        form.querySelectorAll('[data-accent]').forEach(b => b.addEventListener('click', () => { form.accent.value = b.dataset.accent; form.accent.focus(); }));
        form.querySelectorAll('[data-minutes]').forEach(b => b.addEventListener('click', () => { form.duration.value = b.dataset.minutes; }));
        document.getElementById('pfType').addEventListener('change', e => {
          document.getElementById('pfDurationWrap').hidden = e.target.value !== 'service';
          document.getElementById('pfServiceWrap').hidden = e.target.value !== 'service';
        });
        const newCat = document.getElementById('pfCategoryNew');
        document.getElementById('pfCategory').addEventListener('change', e => {
          newCat.hidden = e.target.value !== '__new__';
          if (!newCat.hidden) newCat.focus();
        });

        bindForm('productModalForm', async data => {
          const type = typeValue(data.type);
          const order = data.order === '' ? 0 : Number(data.order);
          const minutes = data.duration === '' || data.duration === undefined ? 0 : Number(data.duration);
          const category = data.categoryChoice === '__new__' ? String(data.categoryNew || '').trim() : String(data.categoryChoice || '').trim();
          if (!category) throw new Error(data.categoryChoice === '__new__' ? 'Digite o nome da nova categoria.' : 'Escolha uma categoria para o item.');
          if (!Number.isInteger(order) || order < 0 || order > 100000) throw new Error('A ordem na vitrine deve ser um número inteiro de 0 a 100000.');
          if (type === 1 && minutes && (!Number.isInteger(minutes) || minutes < 1 || minutes > 1440)) throw new Error('A duração deve ficar entre 1 e 1440 minutos.');
          const chosenModalities = ['presencial', 'online', 'domicilio'].filter(key => data[`mod_${key}`] === 'on');
          if (type === 1 && !chosenModalities.length) throw new Error('Marque ao menos uma modalidade: presencial, online ou domiciliar.');
          const saveBtn = document.getElementById('pfSave');
          let imageUrl; // undefined keeps the current photo on edit
          if (photo.file) {
            saveBtn.textContent = 'Enviando foto...';
            imageUrl = (await Api.crm.products.uploadImage(photo.file)).url;
          } else if (photo.removed) {
            imageUrl = '';
          }
          saveBtn.textContent = 'Salvando...';
          const sameType = existing && typeKey(existing.type) === data.type;
          const payload = {
            name: data.name,
            sku: data.code,
            category,
            type,
            unitPrice: Number(data.price),
            currency: existing?.currency || 'BRL',
            billingCycle: sameType ? existing.billingCycle : (data.type === 'subscription' ? 'monthly' : 'one-time'),
            description: data.description || null,
            displayOrder: order,
            accentLabel: (data.accent || '').trim() || (existing ? '' : null),
            estimatedDurationMinutes: type === 1 && minutes ? minutes : (existing ? 0 : null)
          };
          if (type === 1) {
            payload.serviceModalities = chosenModalities;
            payload.preparationNotes = (data.preparation || '').trim();
          }
          if (imageUrl !== undefined) payload.imageUrl = imageUrl;
          if (existing) await Api.crm.products.update(existing.id, payload);
          else await Api.crm.products.create(payload);
          if (photo.objectUrl) URL.revokeObjectURL(photo.objectUrl);
          closeModal();
          toast(existing ? 'Item atualizado.' : 'Item adicionado ao catálogo.');
          await refresh();
        });
      };

      let searchTimer = null;
      document.getElementById('productSearchInput')?.addEventListener('input', e => {
        query = e.target.value;
        clearTimeout(searchTimer);
        searchTimer = setTimeout(paintGrid, 120);
      });

      try { await refresh(); }
      catch (err) { grid.innerHTML = `<div class="vit-empty"><strong class="error-text">Falha ao carregar a vitrine</strong><p>${escapeHtml(err.message || '')}</p></div>`; }
    },

    // -----------------------------------------------------------------------
    // CRM DOCUMENTS & FILES VIEW (Vault, Contracts, Proposals & Attachments)
    // -----------------------------------------------------------------------
    async renderFiles(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Cofre de Documentos & Anexos</h3>
              <p>Gerencie minutas contratuais, propostas assinadas e materiais vinculados a empresas e negócios.</p>
            </div>
            <button type="button" class="btn btn-emerald" id="uploadFileBtn" style="padding:8px 14px;">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="17 8 12 3 7 8"/><line x1="12" y1="3" x2="12" y2="15"/></svg>
              Upload de Arquivo
            </button>
          </div>

          <div class="files-grid" id="filesGridContainer">
            <div class="state-box"><span class="spinner"></span><h4>Carregando documentos...</h4></div>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.business;
      const gridContainer = document.getElementById('filesGridContainer');

      const loadFiles = async () => {
        const files = service ? await service.getFiles() : [];
        if (!files.length) {
          gridContainer.innerHTML = `<div class="state-box" style="grid-column:1/-1;"><h4>Nenhum documento encontrado</h4><p>Faça upload do primeiro arquivo da conta.</p></div>`;
          return;
        }

        gridContainer.innerHTML = files.map(f => `
          <div class="file-card">
            <div class="file-card-icon ${f.type}">
              <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/></svg>
            </div>
            <div class="file-card-info">
              <div class="file-name" title="${escapeHtml(f.name)}">${escapeHtml(f.name)}</div>
              <div class="file-meta">${escapeHtml(f.size)} · Vinculado a: <strong>${escapeHtml(f.relatedEntity)}</strong></div>
              <div class="file-author">Enviado por ${escapeHtml(f.uploadedBy)} em ${escapeHtml(f.uploadedAt)}</div>
            </div>
            <div class="file-card-actions">
              <button type="button" class="btn btn-secondary btn-sm" onclick="alert('Download seguro simulado no protótipo.');">Baixar</button>
            </div>
          </div>
        `).join('');
      };

      document.getElementById('uploadFileBtn')?.addEventListener('click', () => {
        openModal('Novo Documento / Anexo', `
          <form id="uploadFileModal" class="entity-form">
            <label class="form-span">Nome do Documento<input name="name" class="form-control" placeholder="Ex: Proposta_Comercial_2026.pdf" required /></label>
            <label>Tipo / Extensão
              <select name="type" class="form-control">
                <option value="pdf">PDF Document</option>
                <option value="doc">Word / DOCX</option>
                <option value="xls">Planilha / Excel</option>
              </select>
            </label>
            <label>Vínculo CRM<input name="relatedEntity" class="form-control" placeholder="Ex: TechCorp Logística ou Oportunidade X" required /></label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Registrar Arquivo</button>
            </div>
          </form>
        `);

        bindForm('uploadFileModal', async (data) => {
          await service.uploadFile(data);
          closeModal();
          toast('Arquivo armazenado no cofre.');
          await loadFiles();
        });
      });

      await loadFiles();
    },

    // -----------------------------------------------------------------------
    // CRM REPORTS & ANALYTICS VIEW (Zero Paper Daily Sales Calendar + Funnel)
    // -----------------------------------------------------------------------
    async renderReports(container) {
      const todayIso = () => {
        const now = new Date(Date.now() - 3 * 3600 * 1000);
        return now.toISOString().slice(0, 10);
      };
      const shiftIsoDate = (isoDate, deltaDays) => {
        const [y, m, d] = isoDate.split('-').map(Number);
        const dt = new Date(Date.UTC(y, m - 1, d + deltaDays));
        return dt.toISOString().slice(0, 10);
      };
      const moneyFmt = val => Number(val || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

      let selectedDate = todayIso();
      let currentDailyReport = null;
      let currentMonthlySummary = null;

      container.innerHTML = `
        <div class="rep-page" id="reportsPage">
          <!-- Cabeçalho + Seletor de Calendário Zero Paper -->
          <header class="rep-header">
            <div class="rep-title-lockup">
              <h2>📈 Análise de Vendas & Fechamento por Calendário</h2>
              <p class="rep-subtitle">Fechamento diário de caixa, ticket médio, divisão produtos vs serviços e histórico mensal (Padrão Zero Paper)</p>
            </div>
            <div class="rep-calendar-bar" role="toolbar" aria-label="Navegação de calendário de vendas">
              <button type="button" class="btn btn-sm btn-secondary" id="repYesterdayBtn" data-rep-quick="yesterday">Ontem</button>
              <button type="button" class="btn btn-sm btn-secondary is-active" id="repTodayBtn" data-rep-quick="today">Hoje</button>
              <div class="rep-date-picker-group">
                <button type="button" class="btn btn-sm btn-subtle" id="repPrevDayBtn" title="Dia anterior">◀</button>
                <input type="date" id="repDatePicker" value="${selectedDate}" class="rep-date-input" aria-label="Data do relatório" />
                <button type="button" class="btn btn-sm btn-subtle" id="repNextDayBtn" title="Próximo dia">▶</button>
              </div>
              <button type="button" class="btn btn-sm btn-emerald" id="repExportCsvBtn" title="Exportar fechamento do dia em CSV">📥 Exportar CSV</button>
            </div>
          </header>

          <!-- Grid de KPIs Gerenciais (Zero Paper) -->
          <section class="rep-kpi-grid" aria-label="KPIs Gerenciais do Dia">
            <article class="rep-kpi-card is-highlight">
              <span class="rep-kpi-label">💰 Faturamento do Dia (R$)</span>
              <strong class="rep-kpi-value" id="repTotalSales">R$ 0,00</strong>
              <small class="rep-kpi-sub">Liquidado: <b id="repPaidAmount">R$ 0,00</b> · Pendente: <b id="repPendingAmount">R$ 0,00</b></small>
            </article>
            <article class="rep-kpi-card">
              <span class="rep-kpi-label">🎯 Ticket Médio por Cliente (R$)</span>
              <strong class="rep-kpi-value" id="repAverageTicket">R$ 0,00</strong>
              <small class="rep-kpi-sub" id="repPaidOrdersLabel">0 pedido(s) pago(s)</small>
            </article>
            <article class="rep-kpi-card">
              <span class="rep-kpi-label">📦 Total de Pedidos / Agendamentos</span>
              <strong class="rep-kpi-value" id="repOrdersCount">0</strong>
              <small class="rep-kpi-sub" id="repCancelledOrdersLabel">0 cancelado(s)</small>
            </article>
            <article class="rep-kpi-card">
              <span class="rep-kpi-label">🛵 Total de Frete Arrecadado (R$)</span>
              <strong class="rep-kpi-value" id="repFreightAmount">R$ 0,00</strong>
              <small class="rep-kpi-sub">Separado do valor de produtos</small>
            </article>
          </section>

          <!-- Divisão Produtos vs Serviços + Resumo Visual por Meio de Pagamento -->
          <div class="rep-split-grid">
            <section class="data-card rep-breakdown-card">
              <div class="data-card-header">
                <div>
                  <h4>Composição da Receita: Produtos vs Serviços</h4>
                  <p>Segregação financeira entre mercadorias físicas, serviços agendados e taxas de entrega</p>
                </div>
              </div>
              <div class="rep-breakdown-items">
                <div class="rep-breakdown-item">
                  <span>🛍️ Produtos Físicos</span>
                  <strong id="repProductsTotal">R$ 0,00</strong>
                </div>
                <div class="rep-breakdown-item">
                  <span>🗓️ Serviços / Agendamentos</span>
                  <strong id="repServicesTotal">R$ 0,00</strong>
                </div>
                <div class="rep-breakdown-item">
                  <span>🛵 Frete de Entrega</span>
                  <strong id="repBreakdownFreight">R$ 0,00</strong>
                </div>
              </div>
              <div class="rep-split-bar" id="repSplitBar" aria-label="Proporção entre produtos, serviços e frete">
                <div class="rep-split-seg is-products" style="width: 100%"></div>
              </div>
            </section>

            <section class="data-card rep-methods-card">
              <div class="data-card-header">
                <div>
                  <h4>Resumo Visual por Meio de Pagamento</h4>
                  <p>Participação percentual e volume liquidado por Pix, Cartão e Dinheiro</p>
                </div>
              </div>
              <div class="rep-methods-list" id="repPaymentMethodsList">
                <div class="rep-empty">Carregando meios de pagamento...</div>
              </div>
            </section>
          </div>

          <!-- Calendário Histórico do Mês -->
          <section class="data-card rep-month-card">
            <div class="data-card-header">
              <div>
                <h4>📅 Calendário Histórico do Mês (<span id="repMonthTitleLabel">--/----</span>)</h4>
                <p>Clique em qualquer dia do mês para inspecionar o fechamento detalhado daquela data</p>
              </div>
              <div class="rep-month-totals">
                <span>Acumulado no Mês: <strong id="repMonthTotalSales">R$ 0,00</strong> (<span id="repMonthOrdersCount">0</span> pedidos)</span>
              </div>
            </div>
            <div class="rep-month-grid" id="repMonthDaysGrid"></div>
          </section>

          <!-- Tabela Discriminada de Pedidos do Dia -->
          <section class="data-card rep-orders-card">
            <div class="data-card-header">
              <div>
                <h4>📋 Tabela de Pedidos e Agendamentos do Dia (<span id="repSelectedDateLabel">${selectedDate}</span>)</h4>
                <p>Lista discriminada com horário, cliente, itens, frete, total e status de pagamento</p>
              </div>
            </div>
            <div class="data-table-container">
              <table class="data-table rep-orders-table">
                <thead>
                  <tr>
                    <th>Código</th>
                    <th>Horário</th>
                    <th>Cliente</th>
                    <th>Modalidade</th>
                    <th>Itens (Produtos / Serviços)</th>
                    <th>Frete</th>
                    <th>Total</th>
                    <th>Pagamento / Status</th>
                  </tr>
                </thead>
                <tbody id="repOrdersTableBody">
                  <tr><td colspan="8" class="rep-empty">Carregando pedidos do dia...</td></tr>
                </tbody>
              </table>
            </div>
          </section>

          <!-- Funil Comercial & Inteligência de Aquisição (Complementar) -->
          <div class="data-card">
            <div class="data-card-header">
              <div>
                <h3>Relatórios Comerciais & Inteligência de Negócios</h3>
                <p>Análise de conversão do funil, retorno por canal de aquisição e velocidade do ciclo de vendas.</p>
              </div>
              <div style="display:flex; align-items:center; gap:8px;">
                <select class="form-control" id="reportPeriodSelect" style="font-size:0.82rem; padding:6px 10px;">
                  <option value="last_30_days">Últimos 30 Dias</option>
                  <option value="last_7_days">Últimos 7 Dias</option>
                  <option value="this_year">Ano Corrente (2026)</option>
                </select>
              </div>
            </div>

            <div id="reportMetricsContainer" class="metrics-row" style="margin-top:16px;">
              <div class="state-box"><span class="spinner"></span><h4>Carregando métricas...</h4></div>
            </div>

            <div class="dashboard-sections-grid" style="margin-top:16px;">
              <!-- Funnel Drop-off Analysis -->
              <div class="data-card">
                <div class="data-card-header">
                  <div>
                    <h4>Taxa de Queda por Estágio (Drop-off Funnel)</h4>
                    <p>Volume acumulado e taxa de evasão entre etapas</p>
                  </div>
                </div>
                <div id="reportFunnelContainer" class="funnel-list" style="margin-top:12px;"></div>
              </div>

              <!-- Win/Loss Breakdown -->
              <div class="data-card">
                <div class="data-card-header">
                  <div>
                    <h4>Motivos de Perda de Negócios</h4>
                    <p>Principais objeções comerciais mapeadas</p>
                  </div>
                </div>
                <div id="reportLossContainer" style="display:flex; flex-direction:column; gap:10px; margin-top:12px;"></div>
              </div>
            </div>

            <!-- Channel ROI Table -->
            <div class="data-card" style="margin-top:16px;">
              <div class="data-card-header">
                <div>
                  <h4>Retorno Comercial por Canal de Aquisição (ROI)</h4>
                  <p>Performance comparativa de leads, contratos fechados e receita faturada</p>
                </div>
              </div>
              <div class="data-table-container">
                <table class="data-table">
                  <thead>
                    <tr>
                      <th>Canal / Fonte</th>
                      <th>Leads Gerados</th>
                      <th>Negócios Ganhos</th>
                      <th>Taxa Conversão</th>
                      <th>Receita Gerada</th>
                    </tr>
                  </thead>
                  <tbody id="reportSourcesTableBody"></tbody>
                </table>
              </div>
            </div>
          </div>
        </div>
      `;

      const datePicker = document.getElementById('repDatePicker');
      const todayBtn = document.getElementById('repTodayBtn');
      const yesterdayBtn = document.getElementById('repYesterdayBtn');

      const updateQuickButtonState = () => {
        const today = todayIso();
        const yesterday = shiftIsoDate(today, -1);
        todayBtn?.classList.toggle('is-active', selectedDate === today);
        yesterdayBtn?.classList.toggle('is-active', selectedDate === yesterday);
      };

      const renderDailyView = (rep) => {
        currentDailyReport = rep;
        const setTxt = (id, text) => {
          const el = document.getElementById(id);
          if (el) el.textContent = text;
        };

        setTxt('repTotalSales', moneyFmt(rep.totalSalesAmount));
        setTxt('repPaidAmount', moneyFmt(rep.paidAmount));
        setTxt('repPendingAmount', moneyFmt(rep.pendingAmount));
        setTxt('repAverageTicket', moneyFmt(rep.averageTicket));
        setTxt('repPaidOrdersLabel', `${rep.paidOrdersCount || 0} pedido(s) pago(s)`);
        setTxt('repOrdersCount', String(rep.ordersCount || 0));
        setTxt('repCancelledOrdersLabel', `${rep.cancelledOrdersCount || 0} cancelado(s)`);
        setTxt('repFreightAmount', moneyFmt(rep.deliveryFreightAmount));

        setTxt('repProductsTotal', moneyFmt(rep.productsTotal));
        setTxt('repServicesTotal', moneyFmt(rep.servicesTotal));
        setTxt('repBreakdownFreight', moneyFmt(rep.deliveryFreightAmount));
        setTxt('repSelectedDateLabel', rep.referenceDate || selectedDate);

        // Split bar proportions
        const splitBar = document.getElementById('repSplitBar');
        if (splitBar) {
          const total = Math.max(0.01, Number(rep.productsTotal || 0) + Number(rep.servicesTotal || 0) + Number(rep.deliveryFreightAmount || 0));
          const prodPct = Math.round((Number(rep.productsTotal || 0) / total) * 100);
          const servPct = Math.round((Number(rep.servicesTotal || 0) / total) * 100);
          const freightPct = Math.max(0, 100 - prodPct - servPct);
          splitBar.innerHTML = `
            <div class="rep-split-seg is-products" style="width:${prodPct}%" title="Produtos: ${prodPct}%"></div>
            <div class="rep-split-seg is-services" style="width:${servPct}%" title="Serviços: ${servPct}%"></div>
            <div class="rep-split-seg is-freight" style="width:${freightPct}%" title="Frete: ${freightPct}%"></div>
          `;
        }

        // Payment method progress bars (% Pix, % Cartão, % Dinheiro)
        const methodsContainer = document.getElementById('repPaymentMethodsList');
        if (methodsContainer) {
          const methods = rep.paymentMethods || [];
          const findMethod = keys => methods.filter(m => keys.includes(m.method));
          const sumAmt = arr => arr.reduce((acc, m) => acc + Number(m.amount || 0), 0);
          const sumCnt = arr => arr.reduce((acc, m) => acc + Number(m.ordersCount || 0), 0);
          const paidBase = Math.max(0, Number(rep.paidAmount || 0));

          const pixItems = findMethod(['pix']);
          const cardItems = findMethod(['credit_card', 'debit_card']);
          const moneyItems = findMethod(['money']);

          const buckets = [
            { key: 'pix', label: '⚡ Pix', cls: 'is-pix', amount: sumAmt(pixItems), count: sumCnt(pixItems) },
            { key: 'card', label: '💳 Cartão (Crédito / Débito)', cls: 'is-card', amount: sumAmt(cardItems), count: sumCnt(cardItems) },
            { key: 'money', label: '💵 Dinheiro', cls: 'is-money', amount: sumAmt(moneyItems), count: sumCnt(moneyItems) }
          ];

          methodsContainer.innerHTML = buckets.map(b => {
            const pct = paidBase > 0 ? Math.round((b.amount / paidBase) * 1000) / 10 : 0;
            return `
              <div class="rep-method-row" data-method-key="${b.key}">
                <div class="rep-method-head">
                  <span class="rep-method-name">${b.label} <small>(${b.count} transação/ões)</small></span>
                  <span class="rep-method-stats"><b class="rep-method-pct">${pct.toFixed(1)}%</b> · <strong class="rep-method-amount">${moneyFmt(b.amount)}</strong></span>
                </div>
                <div class="rep-method-bar">
                  <div class="rep-method-fill ${b.cls}" style="width: ${Math.min(100, pct)}%;"></div>
                </div>
              </div>
            `;
          }).join('');
        }

        // Orders Table of the Day
        const tbody = document.getElementById('repOrdersTableBody');
        if (tbody) {
          const orders = rep.orders || [];
          if (orders.length === 0) {
            tbody.innerHTML = `<tr><td colspan="8" class="rep-empty">Nenhum pedido ou agendamento registrado em ${escapeHtml(rep.referenceDate || selectedDate)}.</td></tr>`;
          } else {
            tbody.innerHTML = orders.map(o => {
              const timeStr = o.createdAtUtc
                ? new Date(o.createdAtUtc).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
                : '--:--';
              const kindLabel = o.kind === 'service' ? '🗓️ Serviço' : (o.kind === 'delivery' ? '🛵 Delivery' : '🛍️ Retirada');
              const isCancelled = String(o.status).toLowerCase() === 'cancelled';
              const isPaid = String(o.paymentStatus).toLowerCase() === 'paid';
              const statusBadge = isCancelled
                ? '<span class="cash-badge is-other">Cancelado</span>'
                : (isPaid
                  ? `<span class="cash-badge is-pix">✅ Pago (${escapeHtml(o.paymentLabel || 'Pix')})</span>`
                  : `<span class="cash-badge is-money">⏳ Pendente (${escapeHtml(o.paymentLabel || 'A definir')})</span>`);

              return `
                <tr class="${isCancelled ? 'is-cancelled-row' : ''}">
                  <td><code>#${escapeHtml(o.code || '')}</code></td>
                  <td>${escapeHtml(timeStr)}</td>
                  <td>
                    <strong>${escapeHtml(o.customerName || '')}</strong>
                    ${o.customerPhone ? `<br><small style="color:var(--titanium-400)">${escapeHtml(o.customerPhone)}</small>` : ''}
                  </td>
                  <td>${kindLabel}</td>
                  <td>${escapeHtml((o.items || []).join(', ') || 'Sem itens')}</td>
                  <td>${moneyFmt(o.freightAmount || 0)}</td>
                  <td><strong>${moneyFmt(o.total || 0)}</strong></td>
                  <td>${statusBadge}</td>
                </tr>
              `;
            }).join('');
          }
        }
      };

      const renderMonthlyCalendar = (summary) => {
        currentMonthlySummary = summary;
        const titleEl = document.getElementById('repMonthTitleLabel');
        if (titleEl && summary) {
          titleEl.textContent = `${String(summary.month).padStart(2, '0')}/${summary.year}`;
        }
        const totalEl = document.getElementById('repMonthTotalSales');
        if (totalEl && summary) totalEl.textContent = moneyFmt(summary.totalSalesAmount);
        const countEl = document.getElementById('repMonthOrdersCount');
        if (countEl && summary) countEl.textContent = String(summary.ordersCount || 0);

        const grid = document.getElementById('repMonthDaysGrid');
        if (!grid || !summary) return;

        grid.innerHTML = (summary.days || []).map(d => {
          const dayNum = d.date.slice(8, 10);
          const isSelected = d.date === selectedDate;
          const hasSales = Number(d.totalSalesAmount || 0) > 0;
          return `
            <button type="button" class="rep-day-cell ${isSelected ? 'is-selected' : ''} ${hasSales ? 'has-sales' : ''}" data-rep-day="${attr(d.date)}" title="${attr(d.date)}: ${moneyFmt(d.totalSalesAmount)} (${d.ordersCount} pedidos)">
              <span class="rep-day-num">${escapeHtml(dayNum)}</span>
              <strong class="rep-day-val">${hasSales ? moneyFmt(d.totalSalesAmount) : '—'}</strong>
            </button>
          `;
        }).join('');
      };

      const loadDailyAndMonth = async (newDate) => {
        if (newDate) {
          selectedDate = newDate;
          if (datePicker) datePicker.value = selectedDate;
        }
        updateQuickButtonState();

        const [yearStr, monthStr] = selectedDate.split('-');
        const year = Number(yearStr);
        const month = Number(monthStr);

        try {
          const daily = await Api.crm.reports.dailySales(selectedDate);
          if (daily) renderDailyView(daily);
        } catch (_) {
          renderDailyView({
            referenceDate: selectedDate,
            totalSalesAmount: 0,
            paidAmount: 0,
            pendingAmount: 0,
            averageTicket: 0,
            ordersCount: 0,
            paidOrdersCount: 0,
            cancelledOrdersCount: 0,
            deliveryFreightAmount: 0,
            productsTotal: 0,
            servicesTotal: 0,
            paymentMethods: [],
            orders: []
          });
        }

        try {
          if (!currentMonthlySummary || currentMonthlySummary.year !== year || currentMonthlySummary.month !== month) {
            const monthly = await Api.crm.reports.monthlySummary(year, month);
            if (monthly) renderMonthlyCalendar(monthly);
          } else {
            renderMonthlyCalendar(currentMonthlySummary);
          }
        } catch (_) { /* ignore */ }
      };

      // Calendar navigation listeners
      datePicker?.addEventListener('change', e => {
        if (e.target.value) loadDailyAndMonth(e.target.value);
      });
      todayBtn?.addEventListener('click', () => loadDailyAndMonth(todayIso()));
      yesterdayBtn?.addEventListener('click', () => loadDailyAndMonth(shiftIsoDate(todayIso(), -1)));
      document.getElementById('repPrevDayBtn')?.addEventListener('click', () => loadDailyAndMonth(shiftIsoDate(selectedDate, -1)));
      document.getElementById('repNextDayBtn')?.addEventListener('click', () => loadDailyAndMonth(shiftIsoDate(selectedDate, 1)));

      document.getElementById('repMonthDaysGrid')?.addEventListener('click', e => {
        const btn = e.target.closest('[data-rep-day]');
        if (btn && btn.dataset.repDay) {
          loadDailyAndMonth(btn.dataset.repDay);
        }
      });

      // CSV Export
      document.getElementById('repExportCsvBtn')?.addEventListener('click', () => {
        const rep = currentDailyReport;
        if (!rep) return;
        const rows = [
          ['Data', 'Codigo', 'Cliente', 'Telefone', 'Modalidade', 'Status', 'StatusPagamento', 'MeioPagamento', 'Frete', 'Total', 'Itens']
        ];
        (rep.orders || []).forEach(o => {
          rows.push([
            rep.referenceDate || selectedDate,
            `#${o.code || ''}`,
            o.customerName || '',
            o.customerPhone || '',
            o.kind || '',
            o.status || '',
            o.paymentStatus || '',
            o.paymentLabel || '',
            Number(o.freightAmount || 0).toFixed(2),
            Number(o.total || 0).toFixed(2),
            (o.items || []).join(' | ')
          ]);
        });
        const csvContent = rows.map(r => r.map(v => `"${String(v).replace(/"/g, '""')}"`).join(';')).join('\n');
        const blob = new Blob(['\uFEFF' + csvContent], { type: 'text/csv;charset=utf-8;' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `fechamento-vendas-${rep.referenceDate || selectedDate}.csv`;
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
        toast('Relatório CSV exportado com sucesso!', 'success');
      });

      // Complementary Funnel & ROI Report
      const service = window.M2K_Mocks?.reports;
      const periodSelect = document.getElementById('reportPeriodSelect');

      const loadReport = async () => {
        const period = periodSelect?.value || 'last_30_days';
        const data = service ? await service.getReport(period) : null;
        if (!data) return;

        // Render KPI row
        const metricsContainer = document.getElementById('reportMetricsContainer');
        metricsContainer.innerHTML = `
          <div class="metric-card">
            <div class="metric-card-header"><span class="metric-card-label">Receita Fechada</span></div>
            <div class="metric-card-value">${escapeHtml(data.overview.totalRevenue)}</div>
            <div class="metric-card-subtext">Negócios no período</div>
          </div>
          <div class="metric-card">
            <div class="metric-card-header"><span class="metric-card-label">Ticket Médio</span></div>
            <div class="metric-card-value">${escapeHtml(data.overview.avgDealSize)}</div>
            <div class="metric-card-subtext">Por contrato ganho</div>
          </div>
          <div class="metric-card">
            <div class="metric-card-header"><span class="metric-card-label">Taxa de Conversão Geral</span></div>
            <div class="metric-card-value" style="color:var(--emerald-400);">${escapeHtml(data.overview.winRate)}</div>
            <div class="metric-card-subtext">Win rate comercial</div>
          </div>
          <div class="metric-card">
            <div class="metric-card-header"><span class="metric-card-label">Ciclo Médio de Venda</span></div>
            <div class="metric-card-value">${escapeHtml(data.overview.salesCycleDays)}</div>
            <div class="metric-card-subtext">Do lead ao fechamento</div>
          </div>
        `;

        // Render Funnel
        const funnelContainer = document.getElementById('reportFunnelContainer');
        funnelContainer.innerHTML = data.funnelStages.map(f => `
          <div class="funnel-row">
            <div class="funnel-label-row">
              <span class="funnel-stage-name">${escapeHtml(f.stage)}</span>
              <span class="funnel-stage-count">${f.count} leads (queda de ${escapeHtml(f.dropoffRate)})</span>
            </div>
            <div class="funnel-bar-bg">
              <div class="funnel-bar-fill" style="width: ${Math.max(12, Math.round((f.count / 780) * 100))}%;"></div>
            </div>
          </div>
        `).join('');

        // Render Loss Reasons
        const lossContainer = document.getElementById('reportLossContainer');
        lossContainer.innerHTML = data.lossReasons.map(l => `
          <div style="background:rgba(255,255,255,0.02); border:1px solid var(--line); border-radius:6px; padding:10px 14px; display:flex; justify-content:space-between; align-items:center;">
            <span style="font-size:0.85rem; color:#fff;">${escapeHtml(l.reason)}</span>
            <span style="font-weight:700; color:#ef4444; font-family:var(--font-mono);">${escapeHtml(l.percentage)}</span>
          </div>
        `).join('');

        // Render Sources ROI Table
        const sourcesTable = document.getElementById('reportSourcesTableBody');
        sourcesTable.innerHTML = data.sourcesRoi.map(s => `
          <tr>
            <td><strong>${escapeHtml(s.source)}</strong></td>
            <td>${s.leads}</td>
            <td>${s.wonDeals}</td>
            <td><span class="badge-mock" style="color:var(--emerald-400);">${escapeHtml(s.conversionRate)}</span></td>
            <td style="font-family:var(--font-mono); font-weight:600; color:#fff;">${escapeHtml(s.revenue)}</td>
          </tr>
        `).join('');
      };

      periodSelect?.addEventListener('change', loadReport);
      await Promise.all([loadDailyAndMonth(selectedDate), loadReport()]);
    },

    // -----------------------------------------------------------------------
    // CRM CUSTOM FIELDS & TAGS VIEW (Custom Fields, Tags & Pipeline Stages)
    // -----------------------------------------------------------------------
    async renderCustomFields(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Campos Personalizados, Tags & Estágios</h3>
              <p>Configure a taxonomia do CRM: campos dinâmicos por entidade, tags de segmentação e estágios de pipeline.</p>
            </div>
          </div>

          <div class="tasks-tabs-bar" style="margin-top:12px;">
            <button class="task-tab-btn active" id="cfgTabFields">Campos Personalizados</button>
            <button class="task-tab-btn" id="cfgTabTags">Tags Corporativas</button>
            <button class="task-tab-btn" id="cfgTabStages">Estágios do Funil</button>
          </div>

          <!-- Tab 1: Custom Fields -->
          <div id="cfgFieldsContent" style="margin-top:16px;">
            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:12px;">
              <span style="font-size:0.85rem; color:var(--titanium-300);">Campos ativos que enriquecem Leads, Oportunidades e Empresas:</span>
              <button type="button" class="btn btn-emerald btn-sm" id="newFieldBtn">Adicionar Campo</button>
            </div>
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Entidade</th>
                    <th>Rótulo do Campo</th>
                    <th>Identificador Chave</th>
                    <th>Tipo de Dado</th>
                    <th>Obrigatório</th>
                  </tr>
                </thead>
                <tbody id="customFieldsTableBody"></tbody>
              </table>
            </div>
          </div>

          <!-- Tab 2: Tags -->
          <div id="cfgTagsContent" style="display:none; margin-top:16px;">
            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:12px;">
              <span style="font-size:0.85rem; color:var(--titanium-300);">Tags utilizadas para etiquetar contatos e negócios:</span>
              <button type="button" class="btn btn-emerald btn-sm" id="newTagBtn">Nova Tag</button>
            </div>
            <div id="tagsContainer" style="display:flex; flex-wrap:wrap; gap:10px;"></div>
          </div>

          <!-- Tab 3: Stages -->
          <div id="cfgStagesContent" style="display:none; margin-top:16px;">
            <div style="margin-bottom:12px;">
              <span style="font-size:0.85rem; color:var(--titanium-300);">Estágios padrão do funil Kanban comercial e suas probabilidades:</span>
            </div>
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Ordem</th>
                    <th>Nome do Estágio</th>
                    <th>Probabilidade Padrão</th>
                    <th>Cor Visual</th>
                  </tr>
                </thead>
                <tbody id="stagesTableBody"></tbody>
              </table>
            </div>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.customization;

      const renderFields = async () => {
        const fields = service ? await service.getCustomFields() : [];
        const tbody = document.getElementById('customFieldsTableBody');
        tbody.innerHTML = fields.map(f => `
          <tr>
            <td><span class="badge-mock">${escapeHtml(f.targetEntity)}</span></td>
            <td><strong>${escapeHtml(f.label)}</strong></td>
            <td><code>${escapeHtml(f.key)}</code></td>
            <td>${escapeHtml(f.type.toUpperCase())}</td>
            <td>${f.required ? '<span style="color:#ef4444; font-weight:bold;">SIM</span>' : '<span style="color:var(--titanium-500);">NÃO</span>'}</td>
          </tr>
        `).join('');
      };

      const renderTags = async () => {
        const tags = service ? await service.getTags() : [];
        const containerEl = document.getElementById('tagsContainer');
        containerEl.innerHTML = tags.map(t => `
          <div style="display:flex; align-items:center; gap:8px; background:rgba(255,255,255,0.03); border:1px solid var(--line); padding:6px 12px; border-radius:9999px;">
            <span style="width:10px; height:10px; border-radius:50%; background:${t.color};"></span>
            <span style="font-weight:600; font-size:0.85rem; color:#fff;">${escapeHtml(t.name)}</span>
            <span style="font-size:0.7rem; color:var(--titanium-400);">${t.usageCount} usos</span>
          </div>
        `).join('');
      };

      const renderStages = async () => {
        const stages = service ? await service.getPipelineStages() : [];
        const tbody = document.getElementById('stagesTableBody');
        tbody.innerHTML = stages.map(s => `
          <tr>
            <td style="font-family:var(--font-mono); font-weight:bold;">#${s.order}</td>
            <td><strong style="color:#fff;">${escapeHtml(s.name)}</strong></td>
            <td style="font-family:var(--font-mono); color:var(--emerald-400); font-weight:600;">${s.probability}%</td>
            <td><span style="display:inline-block; width:16px; height:16px; border-radius:4px; background:${s.color}; vertical-align:middle;"></span></td>
          </tr>
        `).join('');
      };

      // Tabs wiring
      const tabF = document.getElementById('cfgTabFields');
      const tabT = document.getElementById('cfgTabTags');
      const tabS = document.getElementById('cfgTabStages');
      const cF = document.getElementById('cfgFieldsContent');
      const cT = document.getElementById('cfgTagsContent');
      const cS = document.getElementById('cfgStagesContent');

      tabF?.addEventListener('click', () => {
        tabF.classList.add('active'); tabT.classList.remove('active'); tabS.classList.remove('active');
        cF.style.display = 'block'; cT.style.display = 'none'; cS.style.display = 'none';
      });

      tabT?.addEventListener('click', async () => {
        tabT.classList.add('active'); tabF.classList.remove('active'); tabS.classList.remove('active');
        cF.style.display = 'none'; cT.style.display = 'block'; cS.style.display = 'none';
        await renderTags();
      });

      tabS?.addEventListener('click', async () => {
        tabS.classList.add('active'); tabF.classList.remove('active'); tabT.classList.remove('active');
        cF.style.display = 'none'; cT.style.display = 'none'; cS.style.display = 'block';
        await renderStages();
      });

      // Modals
      document.getElementById('newFieldBtn')?.addEventListener('click', () => {
        openModal('Adicionar Campo Customizado', `
          <form id="createFieldModal" class="entity-form">
            <label>Entidade Alvo
              <select name="targetEntity" class="form-control">
                <option value="Lead">Lead</option>
                <option value="Opportunity">Oportunidade</option>
                <option value="Contact">Contato</option>
                <option value="Organization">Empresa / Conta</option>
              </select>
            </label>
            <label>Rótulo do Campo<input name="label" class="form-control" placeholder="Ex: Ramo de Atuação" required /></label>
            <label>Tipo
              <select name="type" class="form-control">
                <option value="text">Texto</option>
                <option value="number">Numérico</option>
                <option value="date">Data</option>
                <option value="select">Seleção (Dropdown)</option>
              </select>
            </label>
            <label style="display:flex; align-items:center; gap:8px; margin-top:24px;">
              <input type="checkbox" name="required" /> Campo Obrigatório
            </label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Criar Campo</button>
            </div>
          </form>
        `);

        bindForm('createFieldModal', async (data) => {
          await service.createCustomField(data);
          closeModal();
          toast('Campo adicionado.');
          await renderFields();
        });
      });

      document.getElementById('newTagBtn')?.addEventListener('click', () => {
        openModal('Nova Tag Corporativa', `
          <form id="createTagModal" class="entity-form">
            <label class="form-span">Nome da Tag<input name="name" class="form-control" placeholder="Ex: VIP / Decisor" required /></label>
            <label>Cor Identificadora<input name="color" type="color" value="#10b981" class="form-control" style="height:42px;" /></label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Salvar Tag</button>
            </div>
          </form>
        `);

        bindForm('createTagModal', async (data) => {
          await service.createTag(data);
          closeModal();
          toast('Tag criada.');
          await renderTags();
        });
      });

      await renderFields();
    },

    // -----------------------------------------------------------------------
    // CRM TEAM & PERMISSIONS VIEW (Users, Roles Matrix, Invitations)
    // -----------------------------------------------------------------------
    async renderTeam(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Equipe & Gestão de Acessos</h3>
              <p>Membros do tenant corporativo, matriz de papéis (Admin, Gerente, Closer, SDR) e convites.</p>
            </div>
            <button type="button" class="btn btn-emerald" id="inviteUserBtn" style="padding:8px 14px;">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><line x1="20" y1="8" x2="20" y2="14"/><line x1="23" y1="11" x2="17" y2="11"/></svg>
              Convidar Membro
            </button>
          </div>

          <div class="tasks-tabs-bar" style="margin-top:12px;">
            <button class="task-tab-btn active" id="teamTabMembers">Colaboradores Ativos</button>
            <button class="task-tab-btn" id="teamTabRoles">Matriz de Papéis & Permissões</button>
            <button class="task-tab-btn" id="teamTabInvites">Convites Pendentes</button>
          </div>

          <!-- Tab 1: Members -->
          <div id="teamMembersContent" style="margin-top:16px;">
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Colaborador</th>
                    <th>E-mail</th>
                    <th>Papel / Perfil</th>
                    <th>Departamento</th>
                    <th>Último Acesso</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody id="teamMembersTableBody"></tbody>
              </table>
            </div>
          </div>

          <!-- Tab 2: Roles Matrix -->
          <div id="teamRolesContent" style="display:none; margin-top:16px;">
            <div style="display:grid; grid-template-columns:repeat(auto-fill, minmax(280px, 1fr)); gap:16px;" id="teamRolesGrid"></div>
          </div>

          <!-- Tab 3: Invites -->
          <div id="teamInvitesContent" style="display:none; margin-top:16px;">
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>E-mail Convidado</th>
                    <th>Papel Atribuído</th>
                    <th>Data do Envio</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody id="teamInvitesTableBody"></tbody>
              </table>
            </div>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.team;

      const renderMembers = async () => {
        const members = service ? await service.getMembers() : [];
        const tbody = document.getElementById('teamMembersTableBody');
        tbody.innerHTML = members.map(m => `
          <tr>
            <td>
              <div style="display:flex; align-items:center; gap:10px;">
                <div style="width:30px; height:30px; border-radius:50%; background:color-mix(in srgb, var(--brand-primary) 15%, transparent); border:1px solid color-mix(in srgb, var(--brand-primary) 30%, transparent); color:var(--emerald-400); display:flex; align-items:center; justify-content:center; font-size:0.75rem; font-weight:bold;">${escapeHtml(m.avatar)}</div>
                <strong style="color:#fff;">${escapeHtml(m.name)}</strong>
              </div>
            </td>
            <td style="font-family:var(--font-mono); font-size:0.8rem;">${escapeHtml(m.email)}</td>
            <td><span class="badge-mock ${m.role.includes('Admin') ? 'status-active' : ''}">${escapeHtml(m.role)}</span></td>
            <td>${escapeHtml(m.department)}</td>
            <td style="font-size:0.78rem; color:var(--titanium-400);">${escapeHtml(m.lastLogin)}</td>
            <td><span class="badge-mock status-active">ATIVO</span></td>
          </tr>
        `).join('');
      };

      const renderRoles = async () => {
        const roles = service ? await service.getRoles() : [];
        const grid = document.getElementById('teamRolesGrid');
        grid.innerHTML = roles.map(r => `
          <div class="form-card">
            <div style="display:flex; justify-content:space-between; align-items:center;">
              <strong style="color:#fff; font-size:0.95rem;">${escapeHtml(r.name)}</strong>
              <span class="badge-mock" style="color:var(--emerald-400);">${r.permissionsCount} permissões</span>
            </div>
            <p style="font-size:0.8rem; color:var(--titanium-400); line-height:1.4;">${escapeHtml(r.description)}</p>
            <div style="padding-top:8px; border-top:1px solid var(--line); font-size:0.72rem; color:var(--titanium-500);">
              Permissões autoritativas gerenciadas pelo backend.
            </div>
          </div>
        `).join('');
      };

      const renderInvites = async () => {
        const invites = service ? await service.getInvites() : [];
        const tbody = document.getElementById('teamInvitesTableBody');
        tbody.innerHTML = invites.map(i => `
          <tr>
            <td style="font-family:var(--font-mono); font-size:0.82rem; color:#fff;">${escapeHtml(i.email)}</td>
            <td><span class="badge-mock">${escapeHtml(i.role)}</span></td>
            <td style="font-size:0.78rem; color:var(--titanium-400);">${escapeHtml(i.sentAt)}</td>
            <td><span class="badge-mock" style="color:#f59e0b;">PENDENTE</span></td>
          </tr>
        `).join('');
      };

      // Tabs wiring
      const tabM = document.getElementById('teamTabMembers');
      const tabR = document.getElementById('teamTabRoles');
      const tabI = document.getElementById('teamTabInvites');
      const cM = document.getElementById('teamMembersContent');
      const cR = document.getElementById('teamRolesContent');
      const cI = document.getElementById('teamInvitesContent');

      tabM?.addEventListener('click', () => {
        tabM.classList.add('active'); tabR.classList.remove('active'); tabI.classList.remove('active');
        cM.style.display = 'block'; cR.style.display = 'none'; cI.style.display = 'none';
      });

      tabR?.addEventListener('click', async () => {
        tabR.classList.add('active'); tabM.classList.remove('active'); tabI.classList.remove('active');
        cM.style.display = 'none'; cR.style.display = 'block'; cI.style.display = 'none';
        await renderRoles();
      });

      tabI?.addEventListener('click', async () => {
        tabI.classList.add('active'); tabM.classList.remove('active'); tabR.classList.remove('active');
        cM.style.display = 'none'; cR.style.display = 'none'; cI.style.display = 'block';
        await renderInvites();
      });

      // Invite Modal
      document.getElementById('inviteUserBtn')?.addEventListener('click', () => {
        openModal('Convidar Novo Colaborador', `
          <form id="inviteUserModal" class="entity-form">
            <label class="form-span">E-mail Corporativo<input name="email" type="email" class="form-control" placeholder="colaborador@suaempresa.com.br" required /></label>
            <label class="form-span">Papel Comercial
              <select name="role" class="form-control">
                <option value="SDR / Pré-vendas">SDR / Pré-vendas</option>
                <option value="Closer / Executivo de Contas">Closer / Executivo de Contas</option>
                <option value="Gerente Comercial">Gerente Comercial</option>
                <option value="Owner / Admin">Owner / Administrador</option>
              </select>
            </label>
            <div class="form-actions form-span">
              <button type="submit" class="btn btn-emerald">Enviar Convite</button>
            </div>
          </form>
        `);

        bindForm('inviteUserModal', async (data) => {
          await service.inviteMember(data);
          closeModal();
          toast('Convite corporativo enviado com sucesso.');
          await renderInvites();
        });
      });

      await renderMembers();
    },

    // -----------------------------------------------------------------------
    // CRM INTEGRATIONS VIEW (n8n, WhatsApp Cloud, Stripe, Webhooks)
    // -----------------------------------------------------------------------
    async renderIntegrations(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Catálogo de Integrações & Conectores Externos</h3>
              <p>Conecte o CRM M2K com o motor de workflows n8n, API oficial do WhatsApp e webhooks corporativos.</p>
            </div>
          </div>

          <div class="forms-grid" id="integrationsGrid" style="margin-top:16px;"></div>
        </div>
      `;

      const service = window.M2K_Mocks?.admin;
      const grid = document.getElementById('integrationsGrid');

      const loadIntegrations = async () => {
        const integrations = service ? await service.getIntegrations() : [];
        grid.innerHTML = integrations.map(item => `
          <div class="form-card">
            <div style="display:flex; justify-content:space-between; align-items:flex-start;">
              <div>
                <strong style="color:#fff; font-size:1rem;">${escapeHtml(item.name)}</strong>
                <div style="font-size:0.75rem; color:var(--titanium-400); margin-top:2px;">${escapeHtml(item.category)}</div>
              </div>
              <span class="badge-mock ${item.status === 'connected' ? 'status-active' : ''}">${item.status === 'connected' ? 'CONECTADO' : 'DESCONECTADO'}</span>
            </div>

            <p style="font-size:0.82rem; color:var(--titanium-300); line-height:1.4;">${escapeHtml(item.description)}</p>

            <div style="background:rgba(0,0,0,0.2); border:1px solid var(--line); border-radius:6px; padding:8px 12px; font-size:0.78rem;">
              <span style="color:var(--titanium-400);">Endpoint / Config:</span>
              <div style="font-family:var(--font-mono); color:#fff; word-break:break-all; margin-top:2px;">${escapeHtml(item.endpoint)}</div>
            </div>

            <div style="display:flex; justify-content:space-between; align-items:center; margin-top:auto; padding-top:8px; border-top:1px solid var(--line);">
              <span style="font-size:0.72rem; color:var(--titanium-500);">Última sync: ${escapeHtml(item.lastSync)}</span>
              <button type="button" class="btn btn-secondary btn-sm toggle-int-btn" data-id="${item.id}">
                ${item.status === 'connected' ? 'Desconectar' : 'Conectar'}
              </button>
            </div>
          </div>
        `).join('');

        grid.querySelectorAll('.toggle-int-btn').forEach(btn => {
          btn.addEventListener('click', async () => {
            await service.toggleIntegration(btn.dataset.id);
            toast('Status da integração atualizado.');
            await loadIntegrations();
          });
        });
      };

      await loadIntegrations();
    },

    // -----------------------------------------------------------------------
    // CRM WORKSPACE & AUDIT LOG VIEW (Tenant Security, Sessions & History)
    // -----------------------------------------------------------------------
    async renderWorkspace(container) {
      container.innerHTML = `
        <div class="data-card">
          <div class="data-card-header">
            <div>
              <h3>Administração do Workspace & Auditoria</h3>
              <p>Segurança corporativa do tenant, sessões ativas com autenticação JWT e trilha de auditoria imutável.</p>
            </div>
          </div>

          <div class="tasks-tabs-bar" style="margin-top:12px;">
            <button class="task-tab-btn active" id="admTabAudit">Trilha de Auditoria (Audit Log)</button>
            <button class="task-tab-btn" id="admTabSessions">Sessões Conectadas</button>
          </div>

          <!-- Tab 1: Audit Log -->
          <div id="admAuditContent" style="margin-top:16px;">
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Data / Hora</th>
                    <th>Usuário</th>
                    <th>IP Origem</th>
                    <th>Ação Executada</th>
                    <th>Detalhes do Evento</th>
                  </tr>
                </thead>
                <tbody id="auditTableBody"></tbody>
              </table>
            </div>
          </div>

          <!-- Tab 2: Sessions -->
          <div id="admSessionsContent" style="display:none; margin-top:16px;">
            <div class="data-table-container">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>Dispositivo / Navegador</th>
                    <th>Endereço IP</th>
                    <th>Localização Estimada</th>
                    <th>Início da Sessão</th>
                    <th>Ação</th>
                  </tr>
                </thead>
                <tbody id="sessionsTableBody"></tbody>
              </table>
            </div>
          </div>
        </div>
      `;

      const service = window.M2K_Mocks?.admin;

      const renderAudit = async () => {
        const logs = service ? await service.getAuditLogs() : [];
        const tbody = document.getElementById('auditTableBody');
        tbody.innerHTML = logs.map(l => `
          <tr>
            <td style="font-family:var(--font-mono); font-size:0.78rem;">${escapeHtml(l.timestamp)}</td>
            <td><strong>${escapeHtml(l.user)}</strong></td>
            <td style="font-family:var(--font-mono); font-size:0.78rem; color:var(--titanium-400);">${escapeHtml(l.ip)}</td>
            <td><span class="badge-mock status-active">${escapeHtml(l.action)}</span></td>
            <td style="font-size:0.82rem; color:var(--titanium-300);">${escapeHtml(l.details)}</td>
          </tr>
        `).join('');
      };

      const renderSessions = async () => {
        const sessions = service ? await service.getSessions() : [];
        const tbody = document.getElementById('sessionsTableBody');
        tbody.innerHTML = sessions.map(s => `
          <tr>
            <td>
              <strong style="color:#fff;">${escapeHtml(s.device)}</strong>
              ${s.isCurrent ? '<span class="badge-mock status-active" style="margin-left:8px;">ESTA SESSÃO</span>' : ''}
            </td>
            <td style="font-family:var(--font-mono); font-size:0.8rem;">${escapeHtml(s.ip)}</td>
            <td>${escapeHtml(s.location)}</td>
            <td style="font-size:0.8rem; color:var(--titanium-400);">${escapeHtml(s.startedAt)}</td>
            <td>
              ${s.isCurrent ? '<span style="font-size:0.75rem; color:var(--titanium-500);">Ativa</span>' : `<button type="button" class="btn btn-secondary btn-sm revoke-btn" data-id="${s.id}">Revogar</button>`}
            </td>
          </tr>
        `).join('');

        tbody.querySelectorAll('.revoke-btn').forEach(btn => {
          btn.addEventListener('click', async () => {
            await service.revokeSession(btn.dataset.id);
            toast('Sessão revogada com sucesso.');
            await renderSessions();
          });
        });
      };

      // Tabs wiring
      const tabA = document.getElementById('admTabAudit');
      const tabS = document.getElementById('admTabSessions');
      const cA = document.getElementById('admAuditContent');
      const cS = document.getElementById('admSessionsContent');

      tabA?.addEventListener('click', () => {
        tabA.classList.add('active'); tabS.classList.remove('active');
        cA.style.display = 'block'; cS.style.display = 'none';
      });

      tabS?.addEventListener('click', async () => {
        tabS.classList.add('active'); tabA.classList.remove('active');
        cA.style.display = 'none'; cS.style.display = 'block';
        await renderSessions();
      });

      await renderAudit();
    },

    // -----------------------------------------------------------------------
    // REAL CRM DATA PROOF: LEADS LIST (Loading, Empty, Success, Error states)
    // -----------------------------------------------------------------------
    // -----------------------------------------------------------------------
    // CUSTOMERS (route /app/leads): one customer per WhatsApp number, with orders, appointments and notes
    // -----------------------------------------------------------------------
    async renderLeads(container) {
      const ic = (paths, size = 18) => `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;
      const ICON = {
        users: ic('<path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>', 22),
        flame: ic('<path d="M8.5 14.5A2.5 2.5 0 0 0 11 12c0-1.38-.5-2-1-3-1.07-2.14-.22-4.05 2-6 .5 2.5 2 4.9 4 6.5 2 1.6 3 3.5 3 5.5a7 7 0 1 1-14 0c0-1.15.43-2.29 1-3a2.5 2.5 0 0 0 2.5 2.5z"/>', 22),
        star: ic('<polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>', 22),
        cash: ic('<line x1="12" y1="1" x2="12" y2="23"/><path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6"/>', 22),
        search: ic('<circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>'),
        plus: ic('<line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/>'),
        phone: ic('<path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72c.13.96.36 1.9.7 2.81a2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45c.91.34 1.85.57 2.81.7A2 2 0 0 1 22 16.92z"/>', 16),
        close: ic('<line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>'),
        pin: ic('<path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/><circle cx="12" cy="10" r="3"/>', 16),
        calendar: ic('<rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/>', 14)
      };
      const WA = '<svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M17.47 14.38c-.3-.15-1.76-.87-2.03-.97-.27-.1-.47-.15-.67.15-.2.3-.77.97-.94 1.17-.17.2-.35.22-.65.07-.3-.15-1.26-.46-2.4-1.48-.89-.79-1.49-1.77-1.66-2.07-.17-.3-.02-.46.13-.61.14-.13.3-.35.45-.52.15-.17.2-.3.3-.5.1-.2.05-.37-.02-.52-.08-.15-.67-1.62-.92-2.22-.24-.58-.49-.5-.67-.51h-.57c-.2 0-.52.07-.8.37-.27.3-1.04 1.02-1.04 2.48 0 1.47 1.07 2.88 1.22 3.08.15.2 2.1 3.2 5.08 4.49.71.31 1.26.49 1.69.63.71.23 1.36.2 1.87.12.57-.08 1.76-.72 2.01-1.41.25-.7.25-1.29.17-1.41-.07-.12-.27-.2-.57-.35zM12.04 2C6.5 2 2 6.5 2 12.04c0 1.77.46 3.5 1.34 5.02L2 22l5.05-1.32a10 10 0 0 0 4.99 1.27C17.58 21.95 22 17.46 22 11.92 22 6.45 17.54 2 12.04 2z"/></svg>';
      const CHANNEL = {
        whatsapp: ['📱', 'WhatsApp'], instagram_bio: ['📸', 'Link da Bio'], qr_balcao: ['🏪', 'Balcão'],
        catalogo: ['🛒', 'Catálogo'], site: ['🌐', 'Site'], manual: ['✍️', 'Manual']
      };
      const FILTERS = [['todos', 'Todos'], ['recorrentes', 'Recorrentes'], ['novos', 'Novos'], ['whatsapp', 'WhatsApp']];
      const brl = value => Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
      const when = value => {
        if (!value) return '';
        const diff = Date.now() - new Date(value).getTime();
        const min = Math.round(diff / 60000);
        if (min < 1) return 'agora';
        if (min < 60) return `há ${min} min`;
        if (min < 1440) return `há ${Math.round(min / 60)} h`;
        const days = Math.round(min / 1440);
        return days < 30 ? `há ${days} ${days === 1 ? 'dia' : 'dias'}` : new Date(value).toLocaleDateString('pt-BR');
      };
      const dateTime = value => new Date(value).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' });
      const channelBadge = key => { const [emoji, label] = CHANNEL[key] || CHANNEL.manual; return `<span class="cus-chan is-${attr(key in CHANNEL ? key : 'manual')}">${emoji} ${label}</span>`; };
      const recurrenceBadge = c => c.statusBadge === 'recorrente'
        ? `<span class="cus-tag is-rec">⭐ Recorrente (${c.totalOrders} ${c.totalOrders === 1 ? 'compra' : 'compras'})</span>`
        : '<span class="cus-tag">Novo</span>';
      const waHref = (number, name) => number ? `https://wa.me/${encodeURIComponent(number)}?text=${encodeURIComponent(name ? `Olá ${name}, tudo bem? Aqui é da equipe.` : 'Olá, tudo bem?')}` : '';
      const waLinkHtml = (number, name, cls = '') => {
        const href = waHref(number, name);
        return href ? `<a class="cus-wa ${cls}" data-wa href="${attr(href)}" target="_blank" rel="noopener noreferrer" aria-label="Chamar ${attr(name)} no WhatsApp">${WA}<span>WhatsApp</span></a>` : '';
      };

      container.innerHTML = `
        <div class="cus">
          <header class="cus-head">
            <div>
              <h2>Clientes</h2>
              <p>Cada cliente aparece uma vez, pelo WhatsApp, com tudo o que já comprou ou agendou.</p>
            </div>
            <button type="button" class="cus-btn is-primary" id="createLeadBtn">${ICON.plus}<span>Novo cliente</span></button>
          </header>
          <div class="cus-metrics" id="cusMetrics" aria-label="Resumo dos clientes"></div>
          <div class="cus-toolbar">
            <label class="cus-search">${ICON.search}<input id="leadSearch" type="search" placeholder="Buscar cliente por nome ou WhatsApp..." autocomplete="off" aria-label="Buscar cliente por nome ou WhatsApp"></label>
            <div class="cus-pills" id="cusPills" role="group" aria-label="Filtros rápidos">
              ${FILTERS.map(([key, label]) => `<button type="button" class="cus-pill ${key === 'todos' ? 'is-active' : ''}" data-filter="${key}" aria-pressed="${key === 'todos'}">${label}</button>`).join('')}
            </div>
          </div>
          <div id="cusList" class="cus-list" aria-live="polite"></div>
        </div>`;
      // The sheet lives on <body> so no page element can paint above it.
      document.getElementById('cusOverlay')?.remove();
      const overlayEl = document.createElement('div');
      overlayEl.id = 'cusOverlay';
      overlayEl.className = 'cus-overlay';
      overlayEl.hidden = true;
      overlayEl.innerHTML = '<aside class="cus-drawer" id="cusDrawer" role="dialog" aria-modal="true" aria-label="Ficha do cliente"></aside>';
      document.body.appendChild(overlayEl);

      const metrics = document.getElementById('cusMetrics');
      const list = document.getElementById('cusList');
      const overlay = document.getElementById('cusOverlay');
      const drawer = document.getElementById('cusDrawer');
      let filter = 'todos';
      let overview = null;
      let lastFocus = null;

      const paintMetrics = () => {
        const s = overview?.summary || { totalCustomers: 0, newThisWeek: 0, recurringCount: 0, totalRevenue: 0 };
        const card = (icon, value, label, tone) => `<div class="cus-metric is-${tone}"><span class="cus-metric-icon">${icon}</span><div><strong>${value}</strong><small>${label}</small></div></div>`;
        metrics.innerHTML =
          card(ICON.users, s.totalCustomers, 'Clientes únicos', 'blue') +
          card(ICON.flame, s.newThisWeek, 'Novos esta semana', 'orange') +
          card(ICON.star, s.recurringCount, 'Recorrentes', 'gold') +
          card(ICON.cash, brl(s.totalRevenue), 'Faturamento total', 'green');
      };

      const cardHtml = c => `
        <article class="cus-card" tabindex="0" role="button" data-id="${attr(c.id)}" aria-label="Abrir ficha de ${attr(c.name)}">
          <span class="cus-avatar">${escapeHtml(initialsOf(c.name))}</span>
          <div class="cus-main">
            <strong>${escapeHtml(c.name)}</strong>
            <span class="cus-phone">${escapeHtml(c.phone || 'Sem WhatsApp')}</span>
            <span class="cus-badges">${channelBadge(c.sourceChannel)}${recurrenceBadge(c)}</span>
          </div>
          <div class="cus-side">
            <b class="cus-total">${brl(c.totalSpent)}</b>
            <small>${escapeHtml(when(c.lastInteractionAt))}</small>
            ${waLinkHtml(c.whatsappPhone, c.name)}
          </div>
        </article>`;

      const paintList = () => {
        const items = overview?.items || [];
        if (!items.length) {
          const empty = !(overview?.summary?.totalCustomers);
          list.innerHTML = `<div class="cus-empty">${ICON.users}<strong>${empty ? 'Nenhum cliente ainda' : 'Nenhum cliente encontrado'}</strong><p>${empty ? 'Quando alguém pedir pelo catálogo, agendar ou falar com você no WhatsApp, ele aparece aqui automaticamente.' : 'Tente outro nome, número ou filtro.'}</p></div>`;
          return;
        }
        list.innerHTML = items.map(cardHtml).join('');
        list.querySelectorAll('.cus-card').forEach(card => {
          const open = () => openDrawer(card.dataset.id, card);
          card.addEventListener('click', e => { if (!e.target.closest('[data-wa]')) open(); });
          card.addEventListener('keydown', e => { if ((e.key === 'Enter' || e.key === ' ') && e.target === card) { e.preventDefault(); open(); } });
        });
      };

      let requestSeq = 0;
      const load = async () => {
        const seq = ++requestSeq;
        if (!overview) list.innerHTML = '<div class="cus-empty"><span class="spinner"></span></div>';
        try {
          const result = await Api.crm.customers.list({ search: document.getElementById('leadSearch').value.trim(), filter });
          if (seq !== requestSeq) return;
          overview = result;
          paintMetrics();
          paintList();
        } catch (err) {
          if (seq !== requestSeq) return;
          list.innerHTML = err.status === 403
            ? `<div class="cus-empty"><strong class="error-text">Acesso restrito</strong><p>Seu perfil não tem a permissão <code>crm.leads.read</code> para ver os clientes.</p></div>`
            : `<div class="cus-empty"><strong class="error-text">Falha ao carregar os clientes</strong><p>${escapeHtml(err.message || 'Erro inesperado ao consultar a API.')}</p><button type="button" class="cus-btn" id="cusRetry">Tentar novamente</button></div>`;
          document.getElementById('cusRetry')?.addEventListener('click', load);
        }
      };

      // ---- customer sheet ---------------------------------------------------------------------------------------
      const closeDrawer = () => {
        overlay.hidden = true;
        drawer.innerHTML = '';
        document.body.classList.remove('cus-lock');
        if (lastFocus?.isConnected) lastFocus.focus({ preventScroll: true });
      };

      const orderHtml = o => {
        const status = { open: ['Em andamento', 'is-open'], won: ['Concluído', 'is-won'], lost: ['Cancelado', 'is-lost'] }[o.status] || ['—', ''];
        return `
          <li class="cus-order">
            <div class="cus-order-top">
              <strong>${o.kind === 'appointment' ? 'Agendamento' : 'Pedido'} · ${escapeHtml(dateTime(o.at))}</strong>
              <span class="cus-status ${status[1]}">${status[0]}</span>
            </div>
            <p class="cus-order-title">${escapeHtml(o.title)}</p>
            ${o.items?.length ? `<ul class="cus-order-items">${o.items.map(i => `<li>${escapeHtml(i)}</li>`).join('')}</ul>` : ''}
            <div class="cus-order-bottom">
              <span>${o.scheduledFor ? `${ICON.calendar} ${escapeHtml(dateTime(o.scheduledFor))}` : (o.payment ? escapeHtml(o.payment) : '')}</span>
              ${o.amount > 0 ? `<b>${brl(o.amount)}</b>` : ''}
            </div>
          </li>`;
      };

      const openDrawer = async (id, source) => {
        lastFocus = source || document.activeElement;
        overlay.hidden = false;
        document.body.classList.add('cus-lock');
        drawer.innerHTML = '<div class="cus-empty"><span class="spinner"></span></div>';
        let h;
        try { h = await Api.crm.customers.history(id); }
        catch (err) { drawer.innerHTML = `<div class="cus-empty"><strong class="error-text">Não foi possível abrir a ficha</strong><p>${escapeHtml(err.message || '')}</p><button type="button" class="cus-btn" data-close>Fechar</button></div>`; drawer.querySelector('[data-close]')?.addEventListener('click', closeDrawer); return; }
        const address = h.address
          ? `${escapeHtml([h.address.street, h.address.number].filter(Boolean).join(', '))}${h.address.complement ? ` — ${escapeHtml(h.address.complement)}` : ''}<br><small>${escapeHtml([h.address.district, h.address.city].filter(Boolean).join(' · '))}${h.address.zipCode ? ` · CEP ${escapeHtml(h.address.zipCode)}` : ''}</small>`
          : '';
        drawer.innerHTML = `
          <header class="cus-d-head">
            <button type="button" class="cus-close" data-close aria-label="Fechar ficha">${ICON.close}</button>
            <span class="cus-avatar is-lg">${escapeHtml(initialsOf(h.name))}</span>
            <div class="cus-d-id">
              <h3>${escapeHtml(h.name)}</h3>
              <span class="cus-phone">${escapeHtml(h.phone || 'Sem WhatsApp')}${h.email ? ` · ${escapeHtml(h.email)}` : ''}</span>
              <span class="cus-badges">${channelBadge(h.sourceChannel)}${recurrenceBadge(h)}<span class="cus-lgpd ${h.hasPersonalLink ? 'is-on' : ''}" title="${h.hasPersonalLink ? 'O cliente tem um link pessoal ativo' : 'Sem link pessoal'}">${h.hasPersonalLink ? '🔒 Link pessoal ativo' : 'Sem link pessoal'}</span></span>
            </div>
            <div class="cus-d-actions">
              ${waLinkHtml(h.whatsappPhone, h.name, 'is-big')}
              ${h.whatsappPhone ? `<a class="cus-btn" href="tel:+${attr(h.whatsappPhone)}">${ICON.phone}<span>Ligar</span></a>` : ''}
            </div>
          </header>
          <div class="cus-d-body">
            <section class="cus-d-stats">
              <div><strong>${h.totalOrders}</strong><small>${h.totalOrders === 1 ? 'pedido' : 'pedidos'}</small></div>
              <div><strong>${brl(h.totalSpent)}</strong><small>total gasto</small></div>
              <div><strong>${escapeHtml(new Date(h.firstContactAt).toLocaleDateString('pt-BR'))}</strong><small>cliente desde</small></div>
            </section>
            <section>
              <h4>${ICON.pin} Endereço padrão</h4>
              <p class="cus-address">${address || '<span class="cus-muted">Nenhum endereço salvo. Ele é guardado quando o cliente ativa o link pessoal.</span>'}</p>
            </section>
            <section>
              <h4>Pedidos e agendamentos</h4>
              ${h.orders.length ? `<ol class="cus-timeline">${h.orders.map(orderHtml).join('')}</ol>` : '<p class="cus-muted">Ainda não há pedidos ou agendamentos para este cliente.</p>'}
            </section>
            <section>
              <h4>Anotações rápidas</h4>
              <textarea id="cusNotes" class="form-control" rows="3" maxlength="1000" placeholder="Ex: Prefere atendimento matutino. Sem cebola nos pedidos.">${escapeHtml(h.preferenceNotes || '')}</textarea>
              <div class="cus-notes-row"><small class="cus-muted" id="cusNotesCount"></small><button type="button" class="cus-btn is-primary" id="cusSaveNotes">Salvar anotações</button></div>
            </section>
          </div>
          <footer class="cus-d-foot">
            <button type="button" class="cus-btn" id="cusEdit">Editar cadastro</button>
            <button type="button" class="cus-btn" id="cusLead">Qualificar / converter</button>
          </footer>`;
        drawer.querySelectorAll('[data-close]').forEach(b => b.addEventListener('click', closeDrawer));
        drawer.querySelector('.cus-close')?.focus({ preventScroll: true });
        const notes = document.getElementById('cusNotes');
        const count = document.getElementById('cusNotesCount');
        const paintCount = () => { count.textContent = `${notes.value.length}/1000`; };
        notes.addEventListener('input', paintCount);
        paintCount();
        document.getElementById('cusSaveNotes').addEventListener('click', async e => {
          e.target.disabled = true;
          try { await Api.crm.customers.setPreferences(id, notes.value); toast('Anotações salvas.'); }
          catch (err) { toast(err.message, 'error'); }
          finally { e.target.disabled = false; }
        });
        document.getElementById('cusEdit').addEventListener('click', async () => {
          try { const lead = await Api.crm.leads.get(id); closeDrawer(); Views.editLead(lead, load); } catch (err) { toast(err.message, 'error'); }
        });
        document.getElementById('cusLead').addEventListener('click', () => { closeDrawer(); Views.openLead(id, load); });
      };

      overlay.addEventListener('click', e => { if (e.target === overlay) closeDrawer(); });
      document.addEventListener('keydown', function onKey(e) {
        if (!document.getElementById('cusOverlay')) { document.removeEventListener('keydown', onKey); return; }
        if (e.key === 'Escape' && !overlay.hidden) closeDrawer();
      });

      // ---- new customer: only what a WhatsApp customer needs -----------------------------------------------------
      document.getElementById('createLeadBtn').addEventListener('click', () => {
        openModal('Novo cliente', `
          <form id="newCustomerForm" class="entity-form">
            <label class="form-span">Nome<input name="name" class="form-control" required maxlength="200" placeholder="Ex: Maria Silva"></label>
            <label>WhatsApp<input name="phone" class="form-control" required inputmode="tel" placeholder="(11) 99999-9999" maxlength="20"></label>
            <label>Como chegou até você?
              <select name="source" class="form-control">
                <option value="WhatsApp">WhatsApp</option>
                <option value="Instagram (link da bio)">Link da Bio</option>
                <option value="QR do balcão">Balcão (QR Code)</option>
                <option value="Manual">Cadastro manual</option>
              </select>
            </label>
            <div class="form-actions form-span"><button class="btn btn-emerald" type="submit">Cadastrar cliente</button></div>
          </form>`);
        bindForm('newCustomerForm', async data => {
          if (String(data.phone || '').replace(/\D/g, '').length < 10) throw new Error('Informe o WhatsApp com DDD.');
          await Api.crm.leads.create({ name: data.name, phone: data.phone, source: data.source });
          closeModal();
          toast('Cliente cadastrado.');
          load();
        });
      });

      document.getElementById('leadSearch').addEventListener('input', debounce(load, 250));
      document.getElementById('cusPills').addEventListener('click', e => {
        const pill = e.target.closest('[data-filter]');
        if (!pill) return;
        filter = pill.dataset.filter;
        document.querySelectorAll('#cusPills .cus-pill').forEach(p => { const on = p === pill; p.classList.toggle('is-active', on); p.setAttribute('aria-pressed', String(on)); });
        load();
      });

      paintMetrics();
      load();
    },

    async editLead(lead, refresh) {
      const current = lead || { name: '', email: '', phone: '', companyName: '', source: '', notes: '' };
      openModal(lead ? 'Editar lead' : 'Novo lead', `
        <form id="leadForm" class="entity-form">
          <label>Nome<input name="name" class="form-control" value="${attr(current.name)}" required maxlength="200"></label>
          <label>E-mail<input name="email" type="email" class="form-control" value="${attr(current.email)}"></label>
          <label>Telefone<input name="phone" class="form-control" value="${attr(current.phone)}"></label>
          <label>Empresa (Opcional)<input name="companyName" class="form-control" value="${attr(current.companyName)}"></label>
          ${lead
            ? `<label>Origem (somente leitura)<input class="form-control" value="${attr(current.source || '-')}" readonly></label>`
            : `<label>Origem<select name="source" class="form-control"><option value="">Não informada</option>${['WhatsApp', 'Formulário', 'Manual', 'Indicação', 'n8n'].map(source => `<option value="${attr(source)}">${escapeHtml(source)}</option>`).join('')}</select></label>`}
          <label class="form-span">Notas<textarea name="notes" class="form-control">${escapeHtml(current.notes || '')}</textarea></label>
          <div class="form-actions form-span"><button class="btn btn-emerald" type="submit">Salvar</button></div>
        </form>`);
      bindForm('leadForm', async data => {
        if (lead) await Api.crm.leads.update(lead.id, data); else await Api.crm.leads.create(data);
        closeModal(); toast('Lead salvo com sucesso.'); refresh?.();
      });
    },

    async openLead(id, refresh) {
      try {
        const lead = await Api.crm.leads.get(id);
        openModal(lead.name, `<div class="detail-grid">
          ${detailItem('Status', formatStatus(lead.status))}${detailItem('Empresa', lead.companyName?.trim() || '-')}
          ${detailItem('Origem', lead.source)}
          ${detailItem('E-mail', lead.email)}${detailItem('Telefone', lead.phone)}
          ${detailItem('Criado em', formatDate(lead.createdAtUtc))}${detailItem('Notas', lead.notes)}
        </div>${conversationHtml(lead.messages)}<div class="detail-actions">
          ${waButton(lead.phone, lead.name, { label: 'Chamar no WhatsApp' })}
          <button class="btn btn-secondary" id="editLeadAction">Editar</button>
          ${lead.status < 2 ? '<button class="btn btn-emerald" id="qualifyLeadAction">Qualificar</button>' : ''}
          ${lead.status !== 3 && lead.status !== 4 ? '<button class="btn btn-secondary" id="loseLeadAction">Marcar perdido</button>' : ''}
          ${lead.status === 2 ? '<button class="btn btn-emerald" id="convertLeadAction">Converter</button>' : ''}
        </div>`);
        document.getElementById('editLeadAction')?.addEventListener('click', () => Views.editLead(lead, refresh));
        document.getElementById('qualifyLeadAction')?.addEventListener('click', async () => runAction(() => Api.crm.leads.qualify(id), 'Lead qualificado.', refresh));
        document.getElementById('loseLeadAction')?.addEventListener('click', async () => {
          const reason = prompt('Motivo da perda:'); if (reason === null) return;
          await runAction(() => Api.crm.leads.disqualify(id, reason), 'Lead marcado como perdido.', refresh);
        });
        document.getElementById('convertLeadAction')?.addEventListener('click', () => Views.convertLead(lead));
      } catch (err) { toast(err.message, 'error'); }
    },

    async convertLead(lead) {
      try {
        const pipelines = await Api.crm.pipelines.list(true);
        if (!pipelines.length) return toast('Crie um pipeline antes de converter o lead.', 'error');
        const first = await Api.crm.pipelines.get(pipelines[0].id);
        openModal('Converter lead', `<form id="convertLeadForm" class="entity-form">
          <label>Pipeline<select name="pipelineId" id="conversionPipeline" class="form-control">${pipelines.map(p => `<option value="${p.id}">${escapeHtml(p.name)}</option>`).join('')}</select></label>
          <label>Etapa<select name="pipelineStageId" id="conversionStage" class="form-control">${options(first.stages, 'id', 'name')}</select></label>
          <label>Nome da oportunidade<input name="opportunityName" class="form-control" value="${attr(`${lead.name} - Oportunidade`)}" required></label>
          <label>Valor<input name="opportunityAmount" type="number" min="0" step="0.01" class="form-control" value="0"></label>
          <label>Moeda<input name="opportunityCurrency" class="form-control" value="BRL" maxlength="3" required></label>
          <label>Organização (Opcional)<input name="organizationName" class="form-control" value="" placeholder="Deixe em branco para converter sem empresa"><small>Uma organização só será criada se você informar um nome.</small></label>
          <label class="check-label"><input name="createContact" type="checkbox" checked> Criar contato com os dados do lead</label>
          <div class="form-actions form-span"><button class="btn btn-emerald" type="submit">Converter agora</button></div>
        </form>`);
        document.getElementById('conversionPipeline').addEventListener('change', async e => {
          const pipeline = await Api.crm.pipelines.get(e.target.value);
          document.getElementById('conversionStage').innerHTML = options(pipeline.stages, 'id', 'name');
        });
        bindForm('convertLeadForm', async data => {
          data.opportunityAmount = Number(data.opportunityAmount || 0); data.createContact = data.createContact === 'on';
          data.organizationName = data.organizationName?.trim() || null;
          await Api.crm.leads.convert(lead.id, data);
          closeModal(); toast('Lead convertido com sucesso.');
          Router.navigate('/app/pipeline');
        });
      } catch (err) { toast(err.message, 'error'); }
    },

    renderContacts(container) { Views.renderDirectory(container, 'contacts'); },
    renderOrganizations(container) { Views.renderDirectory(container, 'organizations'); },

    async renderDirectory(container, type) {
      const isContact = type === 'contacts';
      const api = Api.crm[type];
      const noun = isContact ? 'Contato' : 'Organização';
      let pageNumber = 1;
      container.innerHTML = `<div class="data-card"><div class="data-card-header"><div><h3>${noun}s</h3><p>Dados reais e visão 360°.</p></div><button id="newDirectory" class="btn btn-emerald">Novo ${noun.toLowerCase()}</button></div>
        <div class="workspace-toolbar"><input id="directorySearch" class="form-control" placeholder="Buscar ${noun.toLowerCase()}..."></div><div id="directoryData"></div></div>`;
      const load = async () => {
        const target = document.getElementById('directoryData'); loading(target, `Carregando ${noun.toLowerCase()}s...`);
        try {
          const result = await api.getPaged({ pageNumber, pageSize: 15, searchTerm: document.getElementById('directorySearch').value });
          if (!result.items?.length) return empty(target, `Nenhum ${noun.toLowerCase()} cadastrado.`);
          target.innerHTML = `<div class="entity-cards">${result.items.map(item => `<button class="entity-card" data-id="${item.id}"><strong>${escapeHtml(item.name)}</strong><span>${escapeHtml(isContact ? (item.email || item.phone || 'Sem contato informado') : (item.industry || item.website || 'Sem detalhes adicionais'))}</span></button>`).join('')}</div>${paginationHtml(result, pageNumber)}`;
          target.querySelectorAll('[data-id]').forEach(x => x.addEventListener('click', () => Views.openDirectory(type, x.dataset.id, load)));
          bindPagination(target, p => { pageNumber = p; load(); });
        } catch (err) { errorState(target, err); }
      };
      document.getElementById('newDirectory').addEventListener('click', () => Views.editDirectory(type, null, load));
      document.getElementById('directorySearch').addEventListener('input', debounce(() => { pageNumber = 1; load(); }, 300));
      load();
    },

    async editDirectory(type, entity, refresh) {
      const isContact = type === 'contacts';
      let organizations = [];
      if (isContact) organizations = (await Api.crm.organizations.getPaged({ pageSize: 100 })).items || [];
      openModal(`${entity ? 'Editar' : 'Novo'} ${isContact ? 'contato' : 'organização'}`, `<form id="directoryForm" class="entity-form">
        <label>Nome<input name="name" class="form-control" value="${attr(entity?.name)}" required></label>
        ${isContact ? `<label>E-mail<input name="email" type="email" class="form-control" value="${attr(entity?.email)}"></label><label>Telefone<input name="phone" class="form-control" value="${attr(entity?.phone)}"></label><label>Organização<select name="organizationId" class="form-control"><option value="">Sem organização</option>${options(organizations, 'id', 'name', entity?.organizationId)}</select></label>` : `<label>Segmento<input name="industry" class="form-control" value="${attr(entity?.industry)}"></label><label>Website<input name="website" class="form-control" value="${attr(entity?.website)}"></label>`}
        <div class="form-actions form-span"><button class="btn btn-emerald" type="submit">Salvar</button></div></form>`);
      bindForm('directoryForm', async data => {
        data.organizationId = data.organizationId || null;
        if (entity) await Api.crm[type].update(entity.id, data); else await Api.crm[type].create(data);
        closeModal(); toast('Registro salvo.'); refresh?.();
      });
    },

    async openDirectory(type, id, refresh) {
      try {
        const item = await Api.crm[type].get(id);
        const isContact = type === 'contacts';
        openModal(item.name, `<div class="detail-grid">${isContact ? `${detailItem('E-mail', item.email)}${detailItem('Telefone', item.phone)}${detailItem('Organização', item.organizationName)}` : `${detailItem('Segmento', item.industry)}${detailItem('Website', item.website)}`}</div>
          ${relatedSection(isContact ? 'Oportunidades' : 'Contatos', isContact ? item.opportunities : item.contacts)}
          ${!isContact ? relatedSection('Oportunidades', item.opportunities) : ''}
          ${timelineHtml(item.recentActivities)}
          <div class="detail-actions"><button class="btn btn-secondary" id="editDirectory">Editar</button><button class="btn btn-emerald" id="addRelatedActivity">Nova atividade</button></div>`);
        document.getElementById('editDirectory').addEventListener('click', () => Views.editDirectory(type, item, refresh));
        document.getElementById('addRelatedActivity').addEventListener('click', () => Views.activityForm({ [isContact ? 'contactId' : 'organizationId']: id }, () => Views.openDirectory(type, id, refresh)));
      } catch (err) { toast(err.message, 'error'); }
    },

    refreshShellProfile() {
      const user = AuthStore.user || {};
      const name = user.displayName || 'Usuário';
      const wrapper = document.querySelector('#crmProfileBtn .user-avatar-wrapper');
      if (wrapper) wrapper.innerHTML = avatarHtml(user.avatarUrl, name) + '<span class="online-status-dot" title="Online"></span>';
      const nameEl = document.querySelector('#crmProfileBtn .user-name');
      if (nameEl) { nameEl.textContent = name; nameEl.title = name; }
      const tenantEl = document.querySelector('#crmProfileBtn .user-tenant');
      const tenantName = AuthStore.activeTenant?.name;
      if (tenantEl && tenantName) { tenantEl.textContent = tenantName; tenantEl.title = tenantName; }
      const btn = document.getElementById('crmProfileBtn');
      if (btn) btn.title = `${name} · Ver Perfil e Empresa`;
    },

    renderProfile(container) {
      const user = AuthStore.user || {};
      const tenant = AuthStore.activeTenant || {};
      const branding = tenant.branding || {};
      const prefs = ProfilePrefs.load();
      const name = user.displayName || 'Usuário';
      const serverPrimary = Branding.isValid(branding.primaryColorHex) ? branding.primaryColorHex : Branding.DEFAULT_PRIMARY;
      const serverSecondary = Branding.isValid(branding.secondaryColorHex) ? branding.secondaryColorHex : Branding.DEFAULT_SECONDARY;
      const primary = Branding.isValid(prefs.primaryColorHex) ? prefs.primaryColorHex : serverPrimary;
      const secondary = Branding.isValid(prefs.secondaryColorHex) ? prefs.secondaryColorHex : serverSecondary;
      const canEditCatalog = ['Owner', 'Admin'].includes(tenant.role);
      const catalogColor = Branding.isValid(branding.catalogPrimaryColorHex) ? branding.catalogPrimaryColorHex : serverPrimary;
      const appThemeServer = branding.themeMode === 'light' ? 'light' : 'dark';
      const catalogUrl = tenant.slug ? `${window.location.origin}/c/${tenant.slug}` : '';
      const logo = isImageSrc(prefs.logoUrl) ? prefs.logoUrl : (isImageSrc(branding.logoUrl) ? branding.logoUrl : '');
      const themeMode = prefs.themeMode === 'light' || prefs.themeMode === 'dark' ? prefs.themeMode : appThemeServer;
      const planName = ({ 0: 'Básico', 1: 'Pro', 2: 'Avançado', 3: 'Custom' })[Number(tenant.plan)] || 'Básico';
      const pill = (nameAttr, value, current, icon, label) => `<button type="button" class="pf-pill ${current === value ? 'is-on' : ''}" data-pill="${nameAttr}" data-value="${value}" aria-pressed="${current === value}">${icon} ${label}</button>`;

      container.innerHTML = `
        <form id="profileForm" class="pf" novalidate>
          <div class="pf-tabs" role="tablist">
            <button type="button" role="tab" class="pf-tab is-on" data-profile-tab="me" aria-selected="true">Meu Perfil</button>
            <button type="button" role="tab" class="pf-tab" data-profile-tab="company" aria-selected="false">Minha Empresa</button>
          </div>

          <section data-profile-panel="me" role="tabpanel" class="pf-stack">
            <article class="pf-card">
              <div class="pf-media">
                <div class="pf-frame" id="profileAvatarPreview">${avatarHtml(user.avatarUrl, name)}</div>
                <div class="pf-media-actions">
                  <button type="button" class="btn btn-secondary" id="profilePickPhoto">Enviar foto</button>
                  <button type="button" class="btn btn-danger" id="profileRemovePhoto">Remover foto</button>
                </div>
                <input type="file" accept="image/png,image/jpeg,image/webp" id="profilePhotoFileInput" hidden>
                <input type="hidden" name="avatarUrl" value="">
              </div>
              <div class="pf-grid">
                <label>Nome completo<input name="displayName" class="form-control" maxlength="100" required value="${attr(name)}"></label>
                <label>E-mail<input class="form-control" value="${attr(user.email || '')}" readonly></label>
              </div>
              <div class="pf-actions">
                <button type="submit" class="btn btn-emerald" id="profileSave">Salvar Alterações</button>
                <button type="button" class="btn btn-danger" id="profileLogoutBtn">Encerrar Sessão / Sair</button>
              </div>
              <p class="pf-status" id="profileStatus" role="status"></p>
            </article>
            <article class="pf-card">
              <h3>Segurança da Conta</h3>
              <div class="pf-grid pf-pass" id="profilePassBox">
                <label>Senha atual<input type="password" name="currentPassword" class="form-control" autocomplete="current-password"></label>
                <label>Nova senha<input type="password" name="newPassword" class="form-control" autocomplete="new-password" minlength="12"></label>
              </div>
              <div class="pf-actions"><button type="button" class="btn btn-emerald" id="profilePasswordSave">Atualizar Senha</button></div>
            </article>
          </section>

          <section data-profile-panel="company" role="tabpanel" hidden class="pf-stack">
            <article class="pf-card">
              <div class="pf-media">
                <div class="pf-frame pf-logo" id="companyLogoFrame">${logo ? `<img class="profile-logo" id="companyLogoPreview" src="${attr(logo)}" alt="">` : `<div class="tenant-avatar-badge profile-logo" id="companyLogoPreview">${escapeHtml((tenant.name || 'M').charAt(0).toUpperCase())}</div>`}</div>
                <div class="pf-media-actions">
                  <button type="button" class="btn btn-secondary" id="companyLogoPick">Enviar logo</button>
                  <button type="button" class="btn btn-danger" id="companyLogoRemove">Remover logo</button>
                </div>
                <input type="file" accept="image/png,image/jpeg,image/webp" id="companyLogoFileInput" hidden>
                <input type="hidden" name="logoUrl" value="">
              </div>
              <div class="pf-grid">
                <label>Nome da empresa<input name="companyName" class="form-control" maxlength="200" value="${attr(prefs.companyName || tenant.name || '')}"></label>
                <label>WhatsApp oficial<input name="whatsappNumber" inputmode="tel" class="form-control" maxlength="16" placeholder="(11) 99999-9999" value="${attr(tenant.whatsappNumber ? formatPhone(String(tenant.whatsappNumber).replace(/^55/, '')) : '')}" ${canEditCatalog ? '' : 'readonly'}></label>
              </div>
            </article>
            <article class="pf-card">
              <h3>Marca e cores</h3>
              <div class="pf-row">
                <span class="pf-label">Tema do app</span>
                <div class="pf-pills">
                  ${pill('themeMode', 'light', themeMode, '☀️', 'Claro')}
                  ${pill('themeMode', 'dark', themeMode, '🌙', 'Escuro')}
                </div>
                <input type="hidden" name="themeMode" value="${themeMode}">
              </div>
              <div class="pf-colors">
                <label>Cor principal<input type="color" name="primaryColorHex" value="${attr(primary)}"></label>
                <label>Cor secundária<input type="color" name="secondaryColorHex" value="${attr(secondary)}"></label>
                <label>Cor do catálogo<input type="color" name="catalogColorHex" value="${attr(catalogColor)}" ${canEditCatalog ? '' : 'disabled'}></label>
                <span class="pf-swatch" id="catalogPreview"><b style="background:var(--pv)">Aa</b></span>
              </div>
              <div class="pf-plan"><span>Plano atual</span><strong class="admin-plan-badge">${escapeHtml(planName)}</strong></div>
              <div class="pf-actions">
                <button type="submit" class="btn btn-emerald">Salvar Alterações</button>
                <button type="button" class="btn btn-secondary" id="profileResetColors">Cores padrão</button>
              </div>
            </article>
            <article class="pf-card">
              <h3>Catálogo público</h3>
              <div class="pf-link">
                <input class="form-control" id="catalogLinkInput" readonly value="${attr(catalogUrl)}">
                <button type="button" class="btn btn-secondary" id="catalogLinkCopy">Copiar Link</button>
                ${catalogUrl ? `<a class="btn btn-secondary" href="${attr(catalogUrl)}" target="_blank" rel="noopener">Abrir Catálogo ↗</a>` : ''}
              </div>
              <p class="pf-status" id="profileStatusCompany" role="status"></p>
            </article>
          </section>
        </form>`;

      const modal = container;
      const form = modal.querySelector('#profileForm');
      const status = modal.querySelector('#profileStatus');
      const preview = modal.querySelector('#profileAvatarPreview');
      form.avatarUrl.value = isImageSrc(user.avatarUrl) ? user.avatarUrl : '';
      form.logoUrl.value = logo;
      const readImageFile = file => new Promise((resolve, reject) => {
        if (!file || !/^image\/(png|jpeg|webp)$/.test(file.type)) { reject(new Error('Use PNG, JPG ou WEBP.')); return; }
        const reader = new FileReader();
        reader.onload = () => {
          const img = new Image();
          img.onload = () => {
            const max = 512;
            const scale = Math.min(1, max / Math.max(img.width, img.height));
            const canvas = document.createElement('canvas');
            canvas.width = Math.max(1, Math.round(img.width * scale));
            canvas.height = Math.max(1, Math.round(img.height * scale));
            canvas.getContext('2d').drawImage(img, 0, 0, canvas.width, canvas.height);
            resolve(canvas.toDataURL('image/jpeg', 0.85));
          };
          img.onerror = () => reject(new Error('Não foi possível ler a imagem.'));
          img.src = reader.result;
        };
        reader.onerror = () => reject(new Error('Não foi possível ler o arquivo.'));
        reader.readAsDataURL(file);
      });
      const refreshPreview = () => { preview.innerHTML = avatarHtml(form.avatarUrl.value.trim(), form.displayName.value || name); };
      const refreshLogo = () => {
        const frame = modal.querySelector('#companyLogoFrame');
        const src = form.logoUrl.value.trim();
        frame.innerHTML = isImageSrc(src)
          ? `<img class="profile-logo" id="companyLogoPreview" src="${src}" alt="">`
          : `<div class="tenant-avatar-badge profile-logo" id="companyLogoPreview">${escapeHtml((form.companyName.value || tenant.name || 'M').charAt(0).toUpperCase())}</div>`;
      };
      modal.querySelector('#profilePhotoFileInput').addEventListener('change', async () => {
        try { form.avatarUrl.value = await readImageFile(modal.querySelector('#profilePhotoFileInput').files[0]); refreshPreview(); }
        catch (err) { status.textContent = err.message; }
      });
      modal.querySelector('#companyLogoFileInput').addEventListener('change', async () => {
        try { form.logoUrl.value = await readImageFile(modal.querySelector('#companyLogoFileInput').files[0]); refreshLogo(); }
        catch (err) { status.textContent = err.message; }
      });
      modal.querySelector('#profilePickPhoto').addEventListener('click', () => modal.querySelector('#profilePhotoFileInput').click());
      modal.querySelector('#companyLogoPick').addEventListener('click', () => modal.querySelector('#companyLogoFileInput').click());
      modal.querySelector('#profileRemovePhoto').addEventListener('click', () => { form.avatarUrl.value = ''; refreshPreview(); });
      modal.querySelector('#companyLogoRemove').addEventListener('click', () => { form.logoUrl.value = ''; refreshLogo(); });
      form.displayName.addEventListener('input', refreshPreview);
      form.whatsappNumber.addEventListener('input', () => { form.whatsappNumber.value = formatPhone(form.whatsappNumber.value); });
      const setPill = (group, value) => {
        form.elements[group].value = value;
        modal.querySelectorAll(`[data-pill="${group}"]`).forEach(btn => {
          const on = btn.dataset.value === value;
          btn.classList.toggle('is-on', on);
          btn.setAttribute('aria-pressed', String(on));
        });
        if (group === 'themeMode') document.documentElement.dataset.theme = value;
      };
      modal.querySelectorAll('[data-pill]').forEach(btn => btn.addEventListener('click', () => setPill(btn.dataset.pill, btn.dataset.value)));
      PlanGate.lockBrandColors(modal, form);
      modal.querySelector('#profileResetColors').addEventListener('click', () => {
        form.primaryColorHex.value = serverPrimary;
        form.secondaryColorHex.value = serverSecondary;
        paintCatalogPreview();
      });
      const paintCatalogPreview = () => {
        const box = modal.querySelector('#catalogPreview');
        if (!box) return;
        box.style.setProperty('--pv', form.catalogColorHex.value);
        box.style.setProperty('--on-pv', getContrastColor(form.catalogColorHex.value));
      };
      form.catalogColorHex.addEventListener('input', paintCatalogPreview);
      form.primaryColorHex.addEventListener('input', () => {
        Branding.paint('primary', form.primaryColorHex.value);
        if (Branding.clashesWithBackground(form.primaryColorHex.value, form.themeMode.value)) toast('Essa cor é quase igual ao fundo do sistema: botões e textos podem sumir. Escolha uma cor mais forte.', 'error');
      });
      form.secondaryColorHex.addEventListener('input', () => {
        Branding.paint('secondary', form.secondaryColorHex.value);
      });
      paintCatalogPreview();
      modal.querySelector('#catalogLinkCopy')?.addEventListener('click', async () => {
        const input = modal.querySelector('#catalogLinkInput');
        if (!input.value) return;
        try { await navigator.clipboard.writeText(input.value); toast('Link copiado.'); }
        catch (_) { input.select(); toast('Selecione e copie o link (Ctrl+C).'); }
      });
      modal.querySelector('#profileLogoutBtn').addEventListener('click', () => document.getElementById('crmLogoutBtn')?.click());
      modal.querySelector('#profilePasswordSave').addEventListener('click', () => {
        status.textContent = AuthStore.isPlatformAdmin
          ? 'A troca de senha do SuperAdmin fica em Administração, com código por e-mail.'
          : 'Peça ao administrador da plataforma para redefinir a senha.';
      });
      modal.querySelectorAll('[data-profile-tab]').forEach(tab => tab.addEventListener('click', () => {
        modal.querySelectorAll('[data-profile-tab]').forEach(t => {
          const on = t === tab;
          t.classList.toggle('is-on', on);
          t.setAttribute('aria-selected', String(on));
        });
        modal.querySelectorAll('[data-profile-panel]').forEach(panel => { panel.hidden = panel.dataset.profilePanel !== tab.dataset.profileTab; });
      }));
      form.addEventListener('submit', async e => {
        e.preventDefault();
        const displayName = form.displayName.value.trim();
        const avatarUrl = form.avatarUrl.value.trim();
        const fail = message => { status.textContent = message; status.classList.add('error-text'); };
        status.classList.remove('error-text');
        status.textContent = '';
        if (!displayName) return fail('Informe o nome.');
        if (avatarUrl && !isImageSrc(avatarUrl)) return fail('A foto precisa ser uma imagem.');
        const companyWa = form.whatsappNumber.value.replace(/\D/g, '');
        const logoUrl = form.logoUrl.value.trim();
        if (logoUrl && !isImageSrc(logoUrl)) return fail('A logo precisa ser uma imagem.');
        if (companyWa && (companyWa.length < 10 || companyWa.length > 13)) return fail('WhatsApp inválido.');
        if (Branding.clashesWithBackground(form.primaryColorHex.value, form.themeMode.value)) return fail('A cor principal é quase igual ao fundo do sistema e deixaria botões e textos invisíveis. Escolha uma cor mais forte.');
        const saveBtn = e.submitter;
        if (saveBtn) saveBtn.disabled = true;
        const next = {
          displayName, avatarUrl, phone: prefs.phone || '',
          companyName: form.companyName.value.trim(),
          logoUrl,
          themeMode: form.themeMode.value === 'light' ? 'light' : 'dark',
          primaryColorHex: form.primaryColorHex.value === serverPrimary ? '' : form.primaryColorHex.value,
          secondaryColorHex: form.secondaryColorHex.value === serverSecondary ? '' : form.secondaryColorHex.value
        };
        if (!ProfilePrefs.save(next)) { if (saveBtn) saveBtn.disabled = false; return fail('Não foi possível salvar neste navegador.'); }
        AuthStore.user.avatarUrl = avatarUrl;
        Branding.paint('primary', next.primaryColorHex || serverPrimary);
        Branding.paint('secondary', next.secondaryColorHex || serverSecondary);
        document.documentElement.dataset.theme = next.themeMode;
        ProfilePrefs.apply();
        Views.refreshShellProfile();
        const catalogChanged = canEditCatalog && (
          form.catalogColorHex.value !== catalogColor ||
          companyWa !== String(tenant.whatsappNumber || '').replace(/\D/g, '').replace(/^55(?=\d{10,11}$)/, ''));
        if (catalogChanged) {
          try {
            const saved = await Api.request('/api/tenant/catalog-appearance', {
              method: 'PUT',
              body: JSON.stringify({ catalogPrimaryColorHex: form.catalogColorHex.value, whatsappNumber: companyWa })
            });
            if (AuthStore.activeTenant) {
              AuthStore.activeTenant.whatsappNumber = saved?.whatsappNumber || '';
              AuthStore.activeTenant.branding = { ...(AuthStore.activeTenant.branding || {}), catalogPrimaryColorHex: saved?.catalogPrimaryColorHex };
            }
          } catch (err) {
            if (saveBtn) saveBtn.disabled = false;
            return fail(`Preferências do app salvas, mas o catálogo público não: ${err.message}`);
          }
        }
        if (saveBtn) saveBtn.disabled = false;
        toast('Alterações salvas.');
        status.textContent = 'Salvo.';
      });
    },

    // LIVE ORDERS (route /app/orders, the landing screen): operational belt
    // Recebido -> Em preparo -> Pronto -> Concluído. Catalog orders and bookings land here, not in the sales Kanban.
    // -----------------------------------------------------------------------
    renderAlerts(container) {
      const WA = '<svg width="15" height="15" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M17.47 14.38c-.3-.15-1.76-.87-2.03-.97-.27-.1-.47-.15-.67.15-.2.3-.77.97-.94 1.17-.17.2-.35.22-.65.07-.3-.15-1.27-.47-2.42-1.49-.9-.8-1.5-1.78-1.67-2.08-.17-.3-.02-.46.13-.61.14-.13.3-.35.45-.52.15-.17.2-.3.3-.5.1-.2.05-.37-.02-.52-.08-.15-.67-1.62-.92-2.22-.24-.58-.49-.5-.67-.51h-.57c-.2 0-.52.07-.8.37-.27.3-1.04 1.02-1.04 2.48s1.07 2.88 1.22 3.08c.15.2 2.1 3.2 5.08 4.49.71.31 1.26.49 1.7.63.71.23 1.36.2 1.87.12.57-.08 1.76-.72 2.01-1.41.25-.7.25-1.29.17-1.41-.07-.12-.27-.2-.57-.35zM12.04 21.8a9.9 9.9 0 0 1-5.04-1.38l-.36-.21-3.74.98 1-3.65-.24-.38a9.86 9.86 0 0 1-1.51-5.26c0-5.45 4.44-9.88 9.9-9.88 2.64 0 5.12 1.03 6.99 2.9a9.82 9.82 0 0 1 2.89 6.99c0 5.45-4.44 9.89-9.89 9.89z"/></svg>';
      const waHref = (phone, text) => {
        const digits = String(phone || '').replace(/\D/g, '');
        return digits ? `https://wa.me/${digits}${text ? `?text=${encodeURIComponent(text)}` : ''}` : '';
      };
      const ago = value => {
        if (!value) return '';
        const min = Math.max(0, Math.round((Date.now() - new Date(value).getTime()) / 60000));
        if (min < 1) return 'agora';
        if (min < 60) return `há ${min} min`;
        if (min < 1440) return `há ${Math.floor(min / 60)} h`;
        return `há ${Math.floor(min / 1440)} d`;
      };
      const brl = (value, currency) => Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: currency || 'BRL' });
      const KIND = { delivery: 'Entrega', pickup: 'Retirada', service: 'Agendamento' };

      container.innerHTML = `
        <div class="alr" id="alrRoot">
          <header class="alr-head">
            <div>
              <h2>Central de Alertas</h2>
              <p>O que precisa de uma pessoa agora: clientes esperando atendente e pedidos que ainda ninguém aceitou.</p>
            </div>
            <button type="button" class="ord-btn" id="alrRefresh">Atualizar</button>
          </header>
          <div class="alr-summary" id="alrSummary" aria-live="polite"></div>
          <div class="alr-grid">
            <section class="alr-card" aria-labelledby="alrChatsTitle">
              <header><h3 id="alrChatsTitle">Atendimento</h3><span class="ord-count" id="alrChatsCount">0</span></header>
              <div class="alr-list" id="alrChats"><div class="ord-empty">Carregando...</div></div>
            </section>
            <section class="alr-card" aria-labelledby="alrOrdersTitle">
              <header><h3 id="alrOrdersTitle">Pedidos novos</h3><span class="ord-count" id="alrOrdersCount">0</span></header>
              <div class="alr-list" id="alrOrders"><div class="ord-empty">Carregando...</div></div>
            </section>
          </div>
          <section class="alr-card alr-owner" aria-labelledby="alrOwnerTitle">
            <header><h3 id="alrOwnerTitle">WhatsApp do gestor</h3></header>
            <form class="alr-owner-form" id="alrOwnerForm" novalidate>
              <label class="alr-owner-row" for="alrOwnerPhone">
                <span>Número</span>
                <input id="alrOwnerPhone" class="form-control" type="tel" inputmode="numeric" placeholder="5511999999999" maxlength="30" autocomplete="off" disabled>
              </label>
              <label class="alr-check"><input type="checkbox" id="alrOwnerEnabled" disabled><span>Avisar quando a IA pedir atendente</span></label>
              <button type="submit" class="ord-primary" id="alrOwnerSave" disabled>Salvar</button>
              <p class="alr-owner-status" id="alrOwnerStatus" role="status"></p>
            </form>
          </section>
        </div>`;

      const $ = id => document.getElementById(id);
      const chatsEl = $('alrChats'), ordersEl = $('alrOrders'), summaryEl = $('alrSummary');
      const gone = () => !document.getElementById('alrRoot');

      const paint = () => {
        const data = OrderWatch.data;
        const chats = OrderWatch.attention || [];
        const orders = (data?.items || []).filter(o => o.status === 'received');
        const waiting = chats.filter(c => c.needsHumanAttention);
        const paused = chats.filter(c => !c.needsHumanAttention);
        $('alrChatsCount').textContent = String(chats.length);
        $('alrOrdersCount').textContent = String(orders.length);
        summaryEl.innerHTML = [
          [waiting.length, 'esperando atendente', waiting.length > 0],
          [orders.length, 'pedidos para aceitar', orders.length > 0],
          [paused.length, 'com a IA pausada', false]
        ].map(([n, label, hot]) => `<span class="ord-chip${hot ? ' is-new' : ' is-muted'}"><b>${n}</b> ${label}</span>`).join('');

        chatsEl.innerHTML = chats.length ? [...waiting, ...paused].map(c => {
          const name = c.displayName || c.phone;
          const href = waHref(c.phone);
          return `<article class="alr-item${c.needsHumanAttention ? ' is-hot' : ''}" data-phone="${attr(c.phone)}">
            <div class="alr-item-main">
              <strong>${escapeHtml(name)}</strong>
              <span class="alr-tag">${c.needsHumanAttention ? escapeHtml(c.reasonLabel || 'Pediu atendente') : 'IA pausada'}</span>
              <small>${escapeHtml(c.phone)}${c.lastMessageAt ? ` · ${ago(c.lastMessageAt)}` : ''}</small>
              ${c.lastMessage ? `<p>${escapeHtml(String(c.lastMessage).slice(0, 140))}</p>` : ''}
            </div>
            <div class="ord-actions">
              ${href ? `<a class="ord-primary alr-link" href="${attr(href)}" target="_blank" rel="noopener noreferrer">${WA}<span>Abrir conversa</span></a>` : ''}
              <button type="button" class="ord-btn" data-resume="${attr(c.phone)}">Religar IA</button>
            </div>
          </article>`;
        }).join('') : '<div class="ord-empty">Nenhum cliente esperando atendente. Tudo sob controle.</div>';

        ordersEl.innerHTML = orders.length ? orders.map(o => {
          const href = waHref(o.whatsappPhone, `Olá ${o.customerName}, recebemos o seu pedido!`);
          return `<article class="alr-item is-hot" data-id="${attr(o.id)}">
            <div class="alr-item-main">
              <strong>${escapeHtml(o.customerName)}</strong>
              <span class="alr-tag">${escapeHtml(KIND[o.kind] || 'Pedido')} · ${escapeHtml(brl(o.total, o.currency))}</span>
              <small>#${escapeHtml(o.code)} · ${ago(o.createdAtUtc)}</small>
              <p>${escapeHtml((o.items || []).slice(0, 2).join(' · '))}</p>
            </div>
            <div class="ord-actions">
              <button type="button" class="ord-primary" data-accept="${attr(o.id)}">${o.kind === 'service' ? 'Confirmar' : 'Aceitar e preparar'}</button>
              ${href ? `<a class="ord-icon is-wa" href="${attr(href)}" target="_blank" rel="noopener noreferrer" aria-label="Chamar ${attr(o.customerName)} no WhatsApp">${WA}</a>` : ''}
            </div>
          </article>`;
        }).join('') : '<div class="ord-empty">Nenhum pedido esperando aceite.</div>';

        container.querySelectorAll('[data-accept]').forEach(btn => btn.addEventListener('click', async () => {
          btn.disabled = true;
          try {
            await Api.crm.orders.setStatus(btn.dataset.accept, 'preparing');
            toast('Pedido aceito. Ele já está em Em Preparo.');
            await OrderWatch.poll();
          } catch (err) { btn.disabled = false; toast(err.message || 'Não foi possível aceitar o pedido.', 'error'); }
        }));
        container.querySelectorAll('[data-resume]').forEach(btn => btn.addEventListener('click', async () => {
          btn.disabled = true;
          try {
            await Api.request(`/api/crm/attendance/${encodeURIComponent(btn.dataset.resume)}/ai-toggle`, { method: 'PATCH', body: JSON.stringify({ isAiMuted: false }) });
            toast('IA religada para este cliente.');
            await OrderWatch.poll();
          } catch (err) { btn.disabled = false; toast(err.message || 'Não foi possível religar a IA.', 'error'); }
        }));
      };

      const off = OrderWatch.subscribe(() => { if (gone()) { off(); return; } paint(); });
      $('alrRefresh').addEventListener('click', () => OrderWatch.poll());
      const tick = setInterval(() => { if (gone()) { clearInterval(tick); return; } paint(); }, 30000);

      // ---- manager WhatsApp (OwnerAlertPhone) ----
      const form = $('alrOwnerForm'), phoneInput = $('alrOwnerPhone'), enabledInput = $('alrOwnerEnabled'), saveBtn = $('alrOwnerSave'), status = $('alrOwnerStatus');
      const say = (text, kind = '') => { status.textContent = text; status.dataset.kind = kind; };
      const fillOwner = profile => {
        const allowed = profile?.canCustomizeAi === true;
        phoneInput.value = profile?.settings?.ownerAlertPhone || '';
        enabledInput.checked = profile?.settings?.enableHumanHandoffAlerts !== false;
        [phoneInput, enabledInput, saveBtn].forEach(el => { el.disabled = !allowed; });
        say(allowed ? (phoneInput.value ? 'Os avisos vão para este número.' : 'Nenhum número cadastrado: você só vê os alertas aqui no painel.')
          : 'O aviso no WhatsApp do gestor está nos planos Pro e Avançado.', allowed ? '' : 'warn');
      };
      (async () => {
        try { fillOwner(await Api.request('/api/crm/whatsapp/assistant-profile')); }
        catch (err) { if (!gone()) say(err.status === 403 ? 'Seu perfil não pode ver estas configurações.' : `Não foi possível carregar: ${err.message}`, 'error'); }
      })();
      form.addEventListener('submit', async event => {
        event.preventDefault();
        const digits = phoneInput.value.replace(/\D/g, '');
        if (digits && (digits.length < 10 || digits.length > 15)) { say('Use o número com DDD, por exemplo 5511999999999.', 'error'); return; }
        saveBtn.disabled = true; say('Salvando...');
        try {
          // Fresh read so the rest of the assistant settings are written back untouched.
          const current = await Api.request('/api/crm/whatsapp/assistant-profile');
          const saved = await Api.request('/api/crm/whatsapp/assistant-profile', {
            method: 'PUT',
            body: JSON.stringify({
              enabled: !!current?.enabled,
              instructions: current?.instructions || '',
              settings: { ...(current?.settings || {}), ownerAlertPhone: digits || null, enableHumanHandoffAlerts: enabledInput.checked }
            })
          });
          fillOwner(saved);
          say(digits ? 'Salvo. Os próximos pedidos e transbordos avisam este número.' : 'Número removido.', 'ok');
          toast('WhatsApp de alertas atualizado.');
        } catch (err) { say(err.message || 'Não foi possível salvar.', 'error'); saveBtn.disabled = false; }
      });

      if (OrderWatch.data) paint(); else { chatsEl.innerHTML = ordersEl.innerHTML = '<div class="ord-empty">Carregando...</div>'; }
      OrderWatch.start();
      OrderWatch.poll();
    },

    // Daily operational cash register (Caixa Diário) based on Zero Paper architecture
    async renderCash(container) {
      const ic = (paths, size = 16) => `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;
      const WA = '<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M17.47 14.38c-.3-.15-1.76-.87-2.03-.97-.27-.1-.47-.15-.67.15-.2.3-.77.97-.94 1.17-.17.2-.35.22-.65.07-.3-.15-1.27-.47-2.42-1.49-.9-.8-1.5-1.78-1.67-2.08-.17-.3-.02-.46.13-.61.14-.13.3-.35.45-.52.15-.17.2-.3.3-.5.1-.2.05-.37-.02-.52-.08-.15-.67-1.62-.92-2.22-.24-.58-.49-.5-.67-.51h-.57c-.2 0-.52.07-.8.37-.27.3-1.04 1.02-1.04 2.48s1.07 2.88 1.22 3.08c.15.2 2.1 3.2 5.08 4.49.71.31 1.26.49 1.7.63.71.23 1.36.2 1.87.12.57-.08 1.76-.72 2.01-1.41.25-.7.25-1.29.17-1.41-.07-.12-.27-.2-.57-.35zM12.04 21.8a9.9 9.9 0 0 1-5.04-1.38l-.36-.21-3.74.98 1-3.65-.24-.38a9.86 9.86 0 0 1-1.51-5.26c0-5.45 4.44-9.88 9.9-9.88 2.64 0 5.12 1.03 6.99 2.9a9.82 9.82 0 0 1 2.89 6.99c0 5.45-4.44 9.89-9.89 9.89z"/></svg>';

      const pad2 = n => String(n).padStart(2, '0');
      const getTodayDateStr = () => {
        const d = new Date();
        return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
      };

      let selectedDate = getTodayDateStr();
      let cashData = null;
      let filterTerm = '';

      const moneyFmt = val => 'R$ ' + (Number(val || 0)).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
      const methodLabel = method => {
        const m = String(method || '').toLowerCase();
        if (m === 'pix') return 'Pix';
        if (m === 'money') return 'Dinheiro';
        if (m === 'debit_card') return 'Cartão Débito';
        if (m === 'credit_card') return 'Cartão Crédito';
        return method || 'Outro';
      };
      const methodBadge = method => {
        const m = String(method || '').toLowerCase();
        if (m === 'pix') return '<span class="cash-badge is-pix">⚡ Pix</span>';
        if (m === 'money') return '<span class="cash-badge is-money">💵 Dinheiro</span>';
        if (m === 'debit_card') return '<span class="cash-badge is-debit">💳 Débito</span>';
        if (m === 'credit_card') return '<span class="cash-badge is-credit">💳 Crédito</span>';
        return `<span class="cash-badge is-other">${escapeHtml(method || 'Outro')}</span>`;
      };
      const kindLabel = kind => {
        if (kind === 'delivery') return '<span class="cash-kind-tag is-delivery">Delivery</span>';
        if (kind === 'service') return '<span class="cash-kind-tag is-service">Serviço</span>';
        return '<span class="cash-kind-tag is-pickup">Retirada</span>';
      };

      container.innerHTML = `
        <div class="cash-page" id="cashPage">
          <header class="cash-header">
            <div class="cash-title-lockup">
              <h2>💵 Caixa Diário Operacional</h2>
              <p class="cash-subtitle">Controle de recebimentos no balcão e conciliação por turno</p>
            </div>
            <div class="cash-header-actions">
              <div class="cash-date-nav">
                <button type="button" class="btn-icon" id="cashPrevDayBtn" title="Dia anterior">${ic('<polyline points="15 18 9 12 15 6"/>')}</button>
                <input type="date" id="cashDatePicker" value="${selectedDate}" class="cash-date-input" aria-label="Data do caixa" />
                <button type="button" class="btn-icon" id="cashNextDayBtn" title="Próximo dia">${ic('<polyline points="9 18 15 12 9 6"/>')}</button>
                <button type="button" class="btn btn-sm btn-secondary" id="cashTodayBtn">Hoje</button>
              </div>
              <button type="button" class="btn btn-sm btn-secondary" id="cashRefreshBtn" title="Atualizar dados do caixa">${ic('<polyline points="23 4 23 10 17 10"/><path d="M20.49 15a9 9 0 1 1-2.12-9.36L23 10"/>')}<span>Atualizar</span></button>
              <button type="button" class="btn btn-sm btn-emerald" id="cashMarkAllPaidBtn" title="Liquidar todos os pedidos pendentes deste turno">${ic('<polyline points="20 6 9 17 4 12"/>')}<span>Liquidar Todos do Turno</span></button>
            </div>
          </header>

          <!-- Barra de Totais no Topo (Padrão Zero Paper) -->
          <section class="cash-totals-bar" aria-label="Totais do Caixa">
            <div class="cash-stat-card">
              <span class="cash-stat-label">⚡ Pix</span>
              <strong class="cash-stat-val" id="cashTotalPix">R$ 0,00</strong>
            </div>
            <div class="cash-stat-card">
              <span class="cash-stat-label">💵 Dinheiro</span>
              <strong class="cash-stat-val" id="cashTotalDinheiro">R$ 0,00</strong>
            </div>
            <div class="cash-stat-card">
              <span class="cash-stat-label">💳 Cartão Débito</span>
              <strong class="cash-stat-val" id="cashTotalDebito">R$ 0,00</strong>
            </div>
            <div class="cash-stat-card">
              <span class="cash-stat-label">💳 Cartão Crédito</span>
              <strong class="cash-stat-val" id="cashTotalCredito">R$ 0,00</strong>
            </div>
            <div class="cash-stat-card is-highlight">
              <span class="cash-stat-label">💰 Total em Caixa</span>
              <strong class="cash-stat-val" id="cashTotalGeral">R$ 0,00</strong>
              <small class="cash-stat-sub" id="cashPaidCountLabel">0 pedido(s) liquidado(s)</small>
            </div>
          </section>

          <div class="cash-pending-banner">
            <span>Aguardando Pagamento:</span> <b id="cashTotalPendente">R$ 0,00</b> (<span id="cashPendingCountLabel">0 pendente(s)</span>)
          </div>

          <!-- Barra de Busca -->
          <div class="cash-search-bar">
            ${ic('<circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>')}
            <input type="search" id="cashSearchInput" placeholder="Buscar pedido por cliente, telefone, código (#) ou itens..." class="cash-search-input" />
          </div>

          <!-- Duas Colunas Operacionais (Zero Paper) -->
          <div class="cash-columns-grid">
            <!-- Coluna 1: Aguardando Pagamento -->
            <div class="cash-column" id="cashPendingCol">
              <div class="cash-col-header">
                <h3>⏳ Aguardando Pagamento <span class="cash-col-badge" id="cashPendingBadge">0</span></h3>
                <span class="cash-col-total" id="cashPendingColTotal">R$ 0,00</span>
              </div>
              <div class="cash-col-list" id="cashPendingList">
                <div class="cash-empty">Carregando pedidos...</div>
              </div>
            </div>

            <!-- Coluna 2: Pagos no Dia -->
            <div class="cash-column" id="cashPaidCol">
              <div class="cash-col-header">
                <h3>✅ Pagos no Dia <span class="cash-col-badge is-paid" id="cashPaidBadge">0</span></h3>
                <span class="cash-col-total is-paid" id="cashPaidColTotal">R$ 0,00</span>
              </div>
              <div class="cash-col-list" id="cashPaidList">
                <div class="cash-empty">Carregando pedidos...</div>
              </div>
            </div>
          </div>
        </div>
      `;

      const matches = (order, term) => {
        if (!term) return true;
        const target = `${order.code || ''} ${order.customerName || ''} ${order.phone || ''} ${(order.items || []).join(' ')} ${order.notes || ''}`.toLowerCase();
        return target.includes(term);
      };

      const paint = () => {
        if (!document.getElementById('cashPage')) return;
        const s = cashData?.summary || { totalPix: 0, totalDinheiro: 0, totalDebito: 0, totalCredito: 0, totalPendente: 0, totalGeral: 0, pendingCount: 0, paidCount: 0 };
        
        const elPix = document.getElementById('cashTotalPix');
        if (elPix) elPix.textContent = moneyFmt(s.totalPix);
        const elDinheiro = document.getElementById('cashTotalDinheiro');
        if (elDinheiro) elDinheiro.textContent = moneyFmt(s.totalDinheiro);
        const elDebito = document.getElementById('cashTotalDebito');
        if (elDebito) elDebito.textContent = moneyFmt(s.totalDebito);
        const elCredito = document.getElementById('cashTotalCredito');
        if (elCredito) elCredito.textContent = moneyFmt(s.totalCredito);
        const elGeral = document.getElementById('cashTotalGeral');
        if (elGeral) elGeral.textContent = moneyFmt(s.totalGeral);
        const elPendente = document.getElementById('cashTotalPendente');
        if (elPendente) elPendente.textContent = moneyFmt(s.totalPendente);

        const elPendingBadge = document.getElementById('cashPendingBadge');
        if (elPendingBadge) elPendingBadge.textContent = String(s.pendingCount);
        const elPendingColTotal = document.getElementById('cashPendingColTotal');
        if (elPendingColTotal) elPendingColTotal.textContent = moneyFmt(s.totalPendente);
        const elPendingCountLabel = document.getElementById('cashPendingCountLabel');
        if (elPendingCountLabel) elPendingCountLabel.textContent = `${s.pendingCount} pendente(s)`;

        const elPaidBadge = document.getElementById('cashPaidBadge');
        if (elPaidBadge) elPaidBadge.textContent = String(s.paidCount);
        const elPaidColTotal = document.getElementById('cashPaidColTotal');
        if (elPaidColTotal) elPaidColTotal.textContent = moneyFmt(s.totalGeral);
        const elPaidCountLabel = document.getElementById('cashPaidCountLabel');
        if (elPaidCountLabel) elPaidCountLabel.textContent = `${s.paidCount} pedido(s) liquidado(s)`;

        const markAllBtn = document.getElementById('cashMarkAllPaidBtn');
        if (markAllBtn) markAllBtn.disabled = s.pendingCount === 0;

        const term = filterTerm.toLowerCase().trim();
        const pendingList = (cashData?.pendingOrders || []).filter(o => matches(o, term));
        const paidList = (cashData?.paidOrders || []).filter(o => matches(o, term));

        const pendingContainer = document.getElementById('cashPendingList');
        if (pendingContainer) {
          if (!pendingList.length) {
            pendingContainer.innerHTML = `<div class="cash-empty">${term ? 'Nenhum pedido pendente encontrado para a busca.' : 'Nada para cobrar nesta data. Novos pedidos aparecerão aqui.'}</div>`;
          } else {
            pendingContainer.innerHTML = pendingList.map(o => `
              <article class="cash-card" data-order-id="${attr(o.id)}">
                <div class="cash-card-top">
                  <span class="cash-card-code">#${escapeHtml(o.code)}</span>
                  ${kindLabel(o.kind)}
                  ${o.notes && o.notes.includes('[SIMULAÇÃO/TESTE]') ? '<span class="ord-tag is-test">Teste</span>' : ''}
                </div>
                <div class="cash-card-body">
                  <strong class="cash-card-name">${escapeHtml(o.customerName)}</strong>
                  ${o.phone ? `<span class="cash-card-phone">${waButton(o.phone, o.customerName, { compact: true })} 📞 ${escapeHtml(o.phone)}</span>` : ''}
                  <ul class="cash-card-items">
                    ${(o.items || []).slice(0, 3).map(i => `<li>${escapeHtml(i)}</li>`).join('')}
                    ${(o.items || []).length > 3 ? `<li class="cash-card-more">+ ${(o.items || []).length - 3} itens</li>` : ''}
                  </ul>
                  ${o.paymentLabel ? `<small class="cash-card-pref">Preferência cliente: <b>${escapeHtml(o.paymentLabel)}</b></small>` : ''}
                  <div class="cash-card-price-row">
                    <span class="cash-card-price">${moneyFmt(o.total)}</span>
                  </div>
                </div>
                <div class="cash-card-actions">
                  <div class="cash-quick-pay">
                    <span class="cash-actions-label">Receber:</span>
                    <button type="button" class="btn btn-sm btn-emerald" data-cash-pay="${attr(o.id)}" data-method="pix" title="Liquidar com Pix">⚡ Pix</button>
                    <button type="button" class="btn btn-sm btn-secondary" data-cash-pay="${attr(o.id)}" data-method="money" title="Liquidar com Dinheiro">💵 Dinheiro</button>
                    <button type="button" class="btn btn-sm btn-secondary" data-cash-pay="${attr(o.id)}" data-method="debit_card" title="Liquidar com Cartão de Débito">💳 Débito</button>
                    <button type="button" class="btn btn-sm btn-secondary" data-cash-pay="${attr(o.id)}" data-method="credit_card" title="Liquidar com Cartão de Crédito">💳 Crédito</button>
                  </div>
                  <button type="button" class="btn btn-sm btn-subtle" data-cash-adjust="${attr(o.id)}" data-total="${attr(o.total)}" title="Ajustar valor do pedido">✏️ Ajustar Valor</button>
                </div>
              </article>
            `).join('');
          }
        }

        const paidContainer = document.getElementById('cashPaidList');
        if (paidContainer) {
          if (!paidList.length) {
            paidContainer.innerHTML = `<div class="cash-empty">${term ? 'Nenhum pedido liquidado encontrado para a busca.' : 'Nenhum pedido liquidado nesta data.'}</div>`;
          } else {
            paidContainer.innerHTML = paidList.map(o => `
              <article class="cash-card is-paid" data-order-id="${attr(o.id)}">
                <div class="cash-card-top">
                  <span class="cash-card-code">#${escapeHtml(o.code)}</span>
                  ${methodBadge(o.paymentMethod)}
                  ${kindLabel(o.kind)}
                </div>
                <div class="cash-card-body">
                  <strong class="cash-card-name">${escapeHtml(o.customerName)}</strong>
                  <ul class="cash-card-items">
                    ${(o.items || []).slice(0, 3).map(i => `<li>${escapeHtml(i)}</li>`).join('')}
                    ${(o.items || []).length > 3 ? `<li class="cash-card-more">+ ${(o.items || []).length - 3} itens</li>` : ''}
                  </ul>
                  <div class="cash-card-price-row">
                    <span class="cash-card-price is-paid">${moneyFmt(o.paidAmount || o.total)}</span>
                    ${o.paidAtUtc ? `<small class="cash-card-time">Liquidado às ${new Date(o.paidAtUtc).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })}</small>` : ''}
                  </div>
                </div>
                <div class="cash-card-actions">
                  <button type="button" class="btn btn-sm btn-secondary" data-cash-edit-payment="${attr(o.id)}" data-current-method="${attr(o.paymentMethod || 'pix')}">🔄 Trocar Pagamento</button>
                </div>
              </article>
            `).join('');
          }
        }
      };

      const load = async () => {
        try {
          cashData = await Api.crm.cash.daily(selectedDate);
          paint();
        } catch (err) {
          toast(err.message || 'Falha ao carregar o caixa diário.', 'error');
        }
      };

      // Event Listeners
      const dateInput = document.getElementById('cashDatePicker');
      dateInput?.addEventListener('change', () => {
        selectedDate = dateInput.value || getTodayDateStr();
        load();
      });

      document.getElementById('cashPrevDayBtn')?.addEventListener('click', () => {
        const d = new Date(selectedDate + 'T12:00:00');
        d.setDate(d.getDate() - 1);
        selectedDate = `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
        if (dateInput) dateInput.value = selectedDate;
        load();
      });

      document.getElementById('cashNextDayBtn')?.addEventListener('click', () => {
        const d = new Date(selectedDate + 'T12:00:00');
        d.setDate(d.getDate() + 1);
        selectedDate = `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
        if (dateInput) dateInput.value = selectedDate;
        load();
      });

      document.getElementById('cashTodayBtn')?.addEventListener('click', () => {
        selectedDate = getTodayDateStr();
        if (dateInput) dateInput.value = selectedDate;
        load();
      });

      document.getElementById('cashRefreshBtn')?.addEventListener('click', load);

      document.getElementById('cashSearchInput')?.addEventListener('input', e => {
        filterTerm = e.target.value;
        paint();
      });

      // Quick Pay Click
      container.addEventListener('click', async e => {
        const payBtn = e.target.closest('[data-cash-pay]');
        if (payBtn) {
          const id = payBtn.dataset.cashPay;
          const method = payBtn.dataset.method;
          const order = (cashData?.pendingOrders || []).find(o => o.id === id);
          if (!id || !method) return;
          try {
            await Api.crm.cash.pay(id, method, order?.total);
            toast(`Pedido #${order?.code || ''} liquidado via ${methodLabel(method)}!`);
            await load();
          } catch (err) {
            toast(err.message || 'Erro ao liquidar pedido.', 'error');
          }
          return;
        }

        const adjustBtn = e.target.closest('[data-cash-adjust]');
        if (adjustBtn) {
          const id = adjustBtn.dataset.cashAdjust;
          const currentTotal = Number(adjustBtn.dataset.total || 0);
          const order = (cashData?.pendingOrders || []).find(o => o.id === id);
          openModal('Ajustar Valor do Pedido', `
            <form id="cashAdjustForm" style="display:flex; flex-direction:column; gap:14px;">
              <p style="font-size:0.88rem; color:var(--titanium-300);">Pedido <b>#${escapeHtml(order?.code || '')}</b> de <b>${escapeHtml(order?.customerName || '')}</b></p>
              <label>
                <span style="display:block; font-size:0.85rem; color:var(--titanium-300); margin-bottom:4px;">Novo Valor Total (R$)</span>
                <input type="number" step="0.01" min="0" id="cashAdjustInput" value="${currentTotal.toFixed(2)}" class="form-control" required style="width:100%;" />
              </label>
              <label>
                <span style="display:block; font-size:0.85rem; color:var(--titanium-300); margin-bottom:4px;">Motivo do Ajuste / Desconto (Obrigatório)</span>
                <textarea id="cashAdjustReason" class="form-control" placeholder="Ex: Desconto de fidelidade, item removido no balcão, etc." required rows="3" style="width:100%;"></textarea>
              </label>
              <div class="detail-actions" style="margin-top:8px;">
                <button type="button" class="btn btn-secondary" id="cashAdjustCancel">Cancelar</button>
                <button type="submit" class="btn btn-emerald" id="cashAdjustSubmit">Salvar Ajuste</button>
              </div>
            </form>
          `);
          document.getElementById('cashAdjustCancel')?.addEventListener('click', closeModal);
          document.getElementById('cashAdjustForm')?.addEventListener('submit', async ev => {
            ev.preventDefault();
            const newTotal = Number(document.getElementById('cashAdjustInput')?.value);
            const reason = document.getElementById('cashAdjustReason')?.value.trim();
            if (isNaN(newTotal) || newTotal < 0) { toast('Informe um valor válido.', 'error'); return; }
            if (!reason) { toast('O motivo do ajuste é obrigatório.', 'error'); return; }
            closeModal();
            try {
              await Api.crm.cash.adjust(id, newTotal, reason);
              toast('Valor ajustado com sucesso!');
              await load();
            } catch (err) {
              toast(err.message || 'Erro ao ajustar valor.', 'error');
            }
          });
          return;
        }

        const editPaymentBtn = e.target.closest('[data-cash-edit-payment]');
        if (editPaymentBtn) {
          const id = editPaymentBtn.dataset.cashEditPayment;
          const currentMethod = editPaymentBtn.dataset.currentMethod;
          const order = (cashData?.paidOrders || []).find(o => o.id === id);
          openModal('Trocar Forma de Pagamento', `
            <form id="cashMethodForm" style="display:flex; flex-direction:column; gap:14px;">
              <p style="font-size:0.88rem; color:var(--titanium-300);">Pedido <b>#${escapeHtml(order?.code || '')}</b> de <b>${escapeHtml(order?.customerName || '')}</b></p>
              <label>
                <span style="display:block; font-size:0.85rem; color:var(--titanium-300); margin-bottom:4px;">Forma de Pagamento Real Utilizada</span>
                <select id="cashMethodSelect" class="form-control" style="width:100%;">
                  <option value="pix" ${currentMethod === 'pix' ? 'selected' : ''}>⚡ Pix</option>
                  <option value="money" ${currentMethod === 'money' ? 'selected' : ''}>💵 Dinheiro</option>
                  <option value="debit_card" ${currentMethod === 'debit_card' ? 'selected' : ''}>💳 Cartão Débito</option>
                  <option value="credit_card" ${currentMethod === 'credit_card' ? 'selected' : ''}>💳 Cartão Crédito</option>
                </select>
              </label>
              <div class="detail-actions" style="margin-top:8px;">
                <button type="button" class="btn btn-secondary" id="cashMethodCancel">Cancelar</button>
                <button type="submit" class="btn btn-emerald" id="cashMethodSubmit">Confirmar Troca</button>
              </div>
            </form>
          `);
          document.getElementById('cashMethodCancel')?.addEventListener('click', closeModal);
          document.getElementById('cashMethodForm')?.addEventListener('submit', async ev => {
            ev.preventDefault();
            const selected = document.getElementById('cashMethodSelect')?.value;
            closeModal();
            try {
              await Api.crm.cash.changePaymentMethod(id, selected);
              toast(`Forma de pagamento alterada para ${methodLabel(selected)}!`);
              await load();
            } catch (err) {
              toast(err.message || 'Erro ao trocar forma de pagamento.', 'error');
            }
          });
          return;
        }
      });

      document.getElementById('cashMarkAllPaidBtn')?.addEventListener('click', async () => {
        const pendingCount = cashData?.summary?.pendingCount || 0;
        if (pendingCount === 0) {
          toast('Não há pedidos pendentes para liquidar.', 'info');
          return;
        }
        if (!(await confirmModal({
          title: 'Liquidar Turno',
          message: `Deseja marcar todos os ${pendingCount} pedidos pendentes deste turno como liquidados?`,
          confirmText: 'Sim, liquidar todos',
          cancelText: 'Voltar',
          isDestructive: false
        }))) return;

        try {
          const res = await Api.crm.cash.markAllPaid(selectedDate, 'money');
          toast(`${res.paidOrdersCount || pendingCount} pedidos foram liquidados no caixa!`);
          await load();
        } catch (err) {
          toast(err.message || 'Erro ao liquidar pedidos.', 'error');
        }
      });

      await load();
    },
    renderOrders(container) { Views.renderLiveBoard(container, 'orders'); },
    renderAgenda(container) { Views.renderLiveBoard(container, 'agenda'); },

    // One board for both live screens: "orders" shows products, "agenda" shows service bookings (same drag and drop,
    // same watcher, same sound). Only the vocabulary, the filter and the header switch change.
    renderLiveBoard(container, mode = 'orders') {
      const agendaMode = mode === 'agenda';
      const ic = (paths, size = 16) => `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;
      const ICON = {
        bell: ic('<path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/>'),
        bellOff: ic('<path d="M13.73 21a2 2 0 0 1-3.46 0"/><path d="M18.63 13A17.89 17.89 0 0 1 18 8"/><path d="M6.26 6.26A5.86 5.86 0 0 0 6 8c0 7-3 9-3 9h14"/><path d="M18 8a6 6 0 0 0-9.33-5"/><line x1="1" y1="1" x2="23" y2="23"/>'),
        refresh: ic('<polyline points="23 4 23 10 17 10"/><path d="M20.49 15a9 9 0 1 1-2.12-9.36L23 10"/>'),
        search: ic('<circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>'),
        external: ic('<path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/>'),
        pin: ic('<path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/><circle cx="12" cy="10" r="3"/>', 13),
        calendar: ic('<rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/>', 13),
        undo: ic('<polyline points="1 4 1 10 7 10"/><path d="M3.51 15a9 9 0 1 0 2.13-9.36L1 10"/>', 14),
        close: ic('<line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>', 14)
      };
      const WA = '<svg width="15" height="15" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M17.47 14.38c-.3-.15-1.76-.87-2.03-.97-.27-.1-.47-.15-.67.15-.2.3-.77.97-.94 1.17-.17.2-.35.22-.65.07-.3-.15-1.26-.46-2.4-1.48-.89-.79-1.49-1.77-1.66-2.07-.17-.3-.02-.46.13-.61.14-.13.3-.35.45-.52.15-.17.2-.3.3-.5.1-.2.05-.37-.02-.52-.08-.15-.67-1.62-.92-2.22-.24-.58-.49-.5-.67-.51h-.57c-.2 0-.52.07-.8.37-.27.3-1.04 1.02-1.04 2.48 0 1.47 1.07 2.88 1.22 3.08.15.2 2.1 3.2 5.08 4.49.71.31 1.26.49 1.69.63.71.23 1.36.2 1.87.12.57-.08 1.76-.72 2.01-1.41.25-.7.25-1.29.17-1.41-.07-.12-.27-.2-.57-.35zM12.04 2C6.5 2 2 6.5 2 12.04c0 1.77.46 3.5 1.34 5.02L2 22l5.05-1.32a10 10 0 0 0 4.99 1.27C17.58 21.95 22 17.46 22 11.92 22 6.45 17.54 2 12.04 2z"/></svg>';
      const ORDER_COLUMNS = [
        { key: 'received', title: 'Recebido', hint: 'Novos pedidos chegam aqui' },
        { key: 'preparing', title: 'Em Preparo', hint: 'Em andamento' },
        { key: 'ready', title: 'Pronto', hint: 'Aguardando retirada ou entrega' },
        { key: 'completed', title: 'Entregue / Concluído', hint: 'Últimas 24 horas' }
      ];
      const AGENDA_COLUMNS = [
        { key: 'received', title: 'Aguardando Confirmação', hint: 'Novos agendamentos chegam aqui' },
        { key: 'preparing', title: 'Confirmado', hint: 'Horário confirmado com o cliente' },
        { key: 'ready', title: 'Em Atendimento', hint: 'Cliente sendo atendido agora' },
        { key: 'completed', title: 'Atendido / Concluído', hint: 'Últimas 24 horas' }
      ];
      const COLUMNS = agendaMode ? AGENDA_COLUMNS : ORDER_COLUMNS;
      const WORDS = agendaMode
        ? { subject: 'agendamento', cancelZone: 'Solte aqui para cancelar o agendamento', cancelTitle: 'Cancelar agendamento', cancelMessage: 'O horário sai da agenda e o cliente continua na lista de clientes. Deseja cancelar o agendamento?', cancelConfirm: 'Cancelar agendamento', search: 'Buscar cliente, serviço ou código...', summary: ['Aguardando', 'Confirmados', 'Em atendimento', 'Atendidos hoje'], lead: 'Agendamentos de serviços chegam direto do catálogo. Arraste o card entre as etapas ou use os botões.' }
        : { subject: 'pedido', cancelZone: 'Solte aqui para cancelar o pedido', cancelTitle: 'Cancelar pedido', cancelMessage: 'O pedido sai da esteira e o cliente continua na lista de clientes. Deseja cancelar?', cancelConfirm: 'Cancelar pedido', search: 'Buscar cliente, item ou código...', summary: ['Recebidos', 'Em preparo', 'Prontos', 'Concluídos hoje'], lead: 'Pedidos do catálogo entram direto aqui. Avance cada etapa com um toque.' };
      const NEXT = { received: 'preparing', preparing: 'ready', ready: 'completed' };
      const PREV = { preparing: 'received', ready: 'preparing', completed: 'ready', cancelled: 'received' };
      // Mirrors CustomerOrder.MoveTo: one step at a time, cancelling from anything that is not completed yet.
      const ALLOWED = {
        received: ['preparing', 'cancelled'],
        preparing: ['received', 'ready', 'cancelled'],
        ready: ['preparing', 'completed', 'cancelled'],
        completed: ['ready'],
        cancelled: []
      };
      const isService = isServiceOrder;
      // A service is not "prepared": the same four columns read as waiting / confirmed / in session / done.
      const SERVICE_STATE = { received: 'Aguardando confirmação', preparing: 'Confirmado', ready: 'Em atendimento', completed: 'Atendido', cancelled: 'Cancelado' };
      const MODALITY = { presencial: ['🏥', 'Presencial'], online: ['💻', 'Online'], domicilio: ['🏠', 'Em Domicílio'] };
      const modalityKey = o => String(o.serviceModality || 'presencial').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
      const modalityOf = o => MODALITY[modalityKey(o)] || ['🏥', o.serviceModality || 'Presencial'];
      const pad = n => String(n).padStart(2, '0');
      const dayLabel = value => {
        const d = new Date(value);
        const weekday = d.toLocaleDateString('pt-BR', { weekday: 'short' }).replace('.', '');
        return `${weekday}, ${pad(d.getDate())}/${pad(d.getMonth() + 1)}`;
      };
      const timeLabel = value => { const d = new Date(value); return `${pad(d.getHours())}:${pad(d.getMinutes())}`; };
      // Minutes until the appointment (negative when it already started).
      const untilSlot = value => Math.round((new Date(value).getTime() - Date.now()) / 60000);
      const slotHint = o => {
        if (['completed', 'cancelled'].includes(o.status)) return '';
        const min = untilSlot(o.scheduledAt);
        if (min < 0) return `horário passou há ${Math.abs(min) < 60 ? `${Math.abs(min)} min` : `${Math.floor(Math.abs(min) / 60)} h`}`;
        if (min < 60) return `começa em ${Math.max(min, 1)} min`;
        if (min < 1440) return `em ${Math.floor(min / 60)} h`;
        return '';
      };
      const brl = (value, currency) => Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: currency || 'BRL' });
      const KIND = { delivery: ['🛵', 'Entrega'], pickup: ['🏪', 'Retirada'], service: ['📅', 'Agendamento'] };
      const advanceLabel = o => ({
        received: o.kind === 'service' ? 'Confirmar' : 'Iniciar preparo',
        preparing: o.kind === 'service' ? 'Em atendimento' : 'Marcar pronto',
        ready: o.kind === 'service' ? 'Atendido' : (o.kind === 'delivery' ? 'Entregue' : 'Retirado')
      }[o.status]);
      const ago = value => {
        const min = Math.max(0, Math.round((Date.now() - new Date(value).getTime()) / 60000));
        if (min < 1) return 'agora';
        if (min < 60) return `há ${min} min`;
        if (min < 1440) return `há ${Math.floor(min / 60)} h`;
        return `há ${Math.floor(min / 1440)} d`;
      };
      const when = value => new Date(value).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });
      const waText = o => {
        const hello = `Olá, ${o.customerName}! `;
        if (isService(o) && o.scheduledAt) {
          const slot = `${dayLabel(o.scheduledAt)} às ${timeLabel(o.scheduledAt)}`;
          if (o.status === 'received') return `${hello}Recebemos o seu pedido de agendamento para ${slot}. Podemos confirmar esse horário?`;
          if (o.status === 'preparing') return `${hello}Seu horário está confirmado: ${slot}. Te esperamos!`;
          if (o.status === 'ready') return `${hello}Já estamos prontos para o seu atendimento (${slot}).`;
          if (o.status === 'completed') return `${hello}Obrigado por ter vindo! Qualquer dúvida é só chamar.`;
        }
        if (o.status === 'preparing') return `${hello}Seu pedido #${o.code} está em preparo.`;
        if (o.status === 'ready') return `${hello}Seu pedido #${o.code} está pronto${o.kind === 'delivery' ? ' e já vai sair para entrega' : o.kind === 'pickup' ? ' para retirada' : ''}!`;
        if (o.status === 'completed') return `${hello}Obrigado pelo pedido #${o.code}!`;
        return `${hello}Recebemos o seu pedido #${o.code}. Já estamos cuidando dele.`;
      };

      container.innerHTML = `
        <div class="ord">
          <header class="ord-head">
            <div>
              <h2>${agendaMode ? 'Agenda ao Vivo' : 'Pedidos ao Vivo'}</h2>
              <p>${WORDS.lead}</p>
            </div>
            <nav class="ord-switch" id="ordSwitch" aria-label="Alternar entre pedidos e agenda">
              <a href="/app/orders" data-link class="ord-switch-btn ${agendaMode ? '' : 'is-active'}" ${agendaMode ? '' : 'aria-current="page"'}>📦 Pedidos ao Vivo <b id="ordSwitchOrders" hidden></b></a>
              <a href="/app/agenda" data-link class="ord-switch-btn ${agendaMode ? 'is-active' : ''}" ${agendaMode ? 'aria-current="page"' : ''}>🗓️ Agenda ao Vivo <b id="ordSwitchAgenda" hidden></b></a>
            </nav>
            <div class="ord-tools">
              <label class="ord-search">${ICON.search}<input id="ordSearch" type="search" placeholder="${attr(WORDS.search)}" autocomplete="off" aria-label="Buscar ${WORDS.subject}"></label>
              <a class="ord-btn" id="ordCatalog" href="${attr('/c/' + (AuthStore.activeTenant?.slug || ''))}" target="_blank" rel="noopener noreferrer" title="Abrir o cardápio público">${ICON.external}<span>Abrir Cardápio</span></a>
              ${agendaMode ? '' : '<button type="button" class="ord-btn" id="ordSimulate" title="Criar um pedido de teste na coluna Recebido">+ Simular Pedido de Teste</button>'}
              <button type="button" class="ord-btn" id="ordSound" aria-pressed="false" title="Aviso sonoro de novo ${WORDS.subject}"></button>
              <button type="button" class="ord-btn" id="ordRefresh" title="Atualizar agora">${ICON.refresh}<span>Atualizar</span></button>
            </div>
          </header>
          <div class="ord-summary" id="ordSummary" aria-live="polite"></div>
          <div class="ord-cancel-zone" id="ordCancelZone" data-drop="cancelled" hidden>${ICON.close}<span>${WORDS.cancelZone}</span></div>
          <div class="ord-board" id="ordBoard"><div class="ord-empty"><span class="spinner"></span></div></div>
        </div>`;

      const board = document.getElementById('ordBoard');
      const summary = document.getElementById('ordSummary');
      const soundBtn = document.getElementById('ordSound');
      const search = document.getElementById('ordSearch');
      let data = OrderWatch.data;
      let fresh = new Set();
      let seen = new Set((data?.items || []).map(o => o.id));

      const paintSound = () => {
        const on = OrderWatch.soundOn();
        soundBtn.setAttribute('aria-pressed', String(on));
        soundBtn.classList.toggle('is-on', on);
        soundBtn.innerHTML = `${on ? ICON.bell : ICON.bellOff}<span>${on ? 'Som ligado' : 'Som desligado'}</span>`;
      };

      const matches = (o, term) => {
        if (!term) return true;
        const digits = term.replace(/\D/g, '');
        return `${o.customerName} ${o.code} ${(o.items || []).join(' ')}`.toLowerCase().includes(term)
          || (digits.length >= 3 && String(o.phone || '').replace(/\D/g, '').includes(digits));
      };

      const cardHtml = o => {
        const service = isService(o);
        const kind = KIND[o.kind] || KIND.pickup;
        const [modIcon, modLabel] = modalityOf(o);
        const hint = service && o.scheduledAt ? slotHint(o) : '';
        const pending = ['received', 'preparing'].includes(o.status);
        // Products: waiting more than 10 minutes since the order arrived. Services: the appointment time passed.
        const late = service
          ? (pending || o.status === 'ready') && !!o.scheduledAt && untilSlot(o.scheduledAt) < 0
          : pending && Date.now() - new Date(o.createdAtUtc).getTime() > 10 * 60000;
        const items = (o.items || []).slice(0, 3);
        const more = (o.items || []).length - items.length;
        const cancelled = o.status === 'cancelled';
        const next = NEXT[o.status];
        const waHref = o.whatsappPhone ? `https://wa.me/${encodeURIComponent(o.whatsappPhone)}?text=${encodeURIComponent(waText(o))}` : '';
        return `
          <article class="ord-card ${service ? 'is-service' : 'is-product'} ${fresh.has(o.id) ? 'is-new' : ''} ${late ? 'is-late' : ''} ${cancelled ? 'is-cancelled' : ''}" data-id="${attr(o.id)}" ${cancelled ? '' : 'draggable="true"'}>
            <div class="ord-card-top">
              <span class="ord-code">#${escapeHtml(o.code)}</span>
              ${service
                ? `<span class="ord-kind is-service">${ICON.calendar} Agendamento</span>`
                : `<span class="ord-kind is-${attr(o.kind || 'pickup')}">${o.kind === 'delivery' ? '🛵 Entrega' : '🏪 Retirada no Balcão'}</span>`}
              <span class="ord-age" title="${attr(when(o.createdAtUtc))}">${late && !service ? '⚠ ' : ''}${escapeHtml(ago(o.createdAtUtc))}</span>
            </div>
            ${service && o.scheduledAt ? `
            <div class="ord-slot ${late ? 'is-late' : ''}">
              <span class="ord-slot-day">${escapeHtml(dayLabel(o.scheduledAt))}</span>
              <strong class="ord-slot-time">${escapeHtml(timeLabel(o.scheduledAt))}</strong>
              <span class="ord-slot-hint">${escapeHtml(hint)}</span>
            </div>
            <div class="ord-chips"><span class="ord-chip-mod is-${modalityKey(o)}">${modIcon} ${escapeHtml(modLabel)}</span><span class="ord-chip-state">${escapeHtml(SERVICE_STATE[o.status] || '')}</span></div>` : ''}
            <strong class="ord-name">${escapeHtml(o.customerName)}${String(o.notes || '').includes('[SIMULAÇÃO/TESTE]') ? ' <span class="ord-tag is-test">Teste</span>' : ''}${cancelled ? ' <span class="ord-tag">Cancelado</span>' : ''}</strong>
            <ul class="ord-items">${items.map(i => `<li>${escapeHtml(i)}</li>`).join('')}${more > 0 ? `<li class="ord-more">+ ${more} ${more === 1 ? 'item' : 'itens'}</li>` : ''}</ul>
            ${service && o.phone ? `<span class="ord-meta ord-phone">📞 ${escapeHtml(o.phone)}</span>` : ''}
            ${o.scheduledAt && !service ? `<span class="ord-meta">${ICON.calendar} ${escapeHtml(when(o.scheduledAt))}</span>` : ''}
            ${o.fulfillmentText && (!service || modLabel === 'Presencial') ? `<span class="ord-meta" title="${attr(o.fulfillmentText)}">${ICON.pin} ${escapeHtml(o.fulfillmentText.split('\n')[0])}</span>` : ''}
            ${o.notes ? `<p class="ord-notes" title="${attr(o.notes)}">“${escapeHtml(o.notes)}”</p>` : ''}
            <div class="ord-card-foot">
              <b>${brl(o.total, o.currency)}</b>
              <span class="ord-pay">${escapeHtml(o.paymentLabel || '')}</span>
            </div>
            <div class="ord-actions">
              ${next ? `<button type="button" class="ord-primary" data-move="${next}">${escapeHtml(advanceLabel(o))}</button>` : ''}
              ${cancelled ? '<button type="button" class="ord-primary" data-move="received">Reabrir</button>' : ''}
              ${PREV[o.status] && !cancelled ? `<button type="button" class="ord-icon" data-move="${PREV[o.status]}" title="Voltar uma etapa" aria-label="Voltar uma etapa">${ICON.undo}</button>` : ''}
              ${waHref ? `<a class="ord-icon is-wa" href="${attr(waHref)}" target="_blank" rel="noopener noreferrer" title="Chamar no WhatsApp" aria-label="Chamar ${attr(o.customerName)} no WhatsApp">${WA}</a>` : ''}
              ${o.status !== 'completed' && !cancelled ? `<button type="button" class="ord-icon is-danger" data-move="cancelled" title="Cancelar pedido" aria-label="Cancelar pedido">${ICON.close}</button>` : ''}
            </div>
          </article>`;
      };

      const paint = () => {
        if (typeof dragId !== 'undefined' && dragId) { repaintAfterDrag = true; return; }
        const all = data?.items || [];
        const items = all.filter(o => agendaMode === isService(o));
        const term = search.value.trim().toLowerCase();
        const visible = items.filter(o => matches(o, term));
        const count = status => items.filter(o => o.status === status).length;
        const s = { received: count('received'), preparing: count('preparing'), ready: count('ready'), completed: count('completed') };
        summary.innerHTML = `
          <span class="ord-chip is-new"><b>${s.received}</b> ${WORDS.summary[0]}</span>
          <span class="ord-chip"><b>${s.preparing}</b> ${WORDS.summary[1]}</span>
          <span class="ord-chip"><b>${s.ready}</b> ${WORDS.summary[2]}</span>
          <span class="ord-chip is-muted"><b>${s.completed}</b> ${WORDS.summary[3]}</span>`;
        // The header switch shows how many are waiting on the other side.
        const waiting = pred => all.filter(o => o.status === 'received' && pred(isService(o))).length;
        const setBadge = (id, n) => { const el = document.getElementById(id); if (el) { el.textContent = String(n); el.hidden = n === 0; } };
        setBadge('ordSwitchOrders', waiting(svc => !svc));
        setBadge('ordSwitchAgenda', waiting(svc => svc));
        const scrolls = [...board.querySelectorAll('.ord-col-body')].map(el => el.scrollTop);
        board.innerHTML = COLUMNS.map(col => {
          const list = visible
            .filter(o => col.key === 'completed' ? (o.status === 'completed' || o.status === 'cancelled') : o.status === col.key)
            .sort((a, b) => {
              if (col.key === 'completed') return new Date(b.statusChangedAtUtc) - new Date(a.statusChangedAtUtc);
              // The most urgent first: a product by how long it waits, an appointment by how soon it starts.
              const when = o => new Date(isService(o) && o.scheduledAt ? o.scheduledAt : o.createdAtUtc).getTime();
              return when(a) - when(b);
            });
          return `
            <section class="ord-col is-${col.key}" aria-label="${attr(col.title)}" data-drop="${col.key}">
              <header><strong>${col.title}</strong><span class="ord-count">${list.length}</span></header>
              <div class="ord-col-body">
                ${list.length ? list.map(cardHtml).join('') : `<div class="ord-empty"><small>${term ? 'Nada encontrado' : col.hint}</small></div>`}
              </div>
            </section>`;
        }).join('');
        board.querySelectorAll('.ord-col-body').forEach((el, i) => { el.scrollTop = scrolls[i] || 0; });
        board.querySelectorAll('.ord-card').forEach(card => {
          card.querySelectorAll('[data-move]').forEach(btn => btn.addEventListener('click', () => moveOrder(card.dataset.id, btn.dataset.move)));
        });
      };

      // Moves a card (button or drag): optimistic on screen, rolled back when the server refuses.
      const inflight = new Map();
      const moveOrder = async (id, target) => {
        const order = (data?.items || []).find(o => o.id === id);
        if (!order || order.status === target || inflight.has(id)) return;
        if (!(ALLOWED[order.status] || []).includes(target)) { toast('Mova o pedido uma etapa de cada vez.', 'error'); return; }
        if (target === 'cancelled' && !(await confirmModal({ title: WORDS.cancelTitle, message: WORDS.cancelMessage, confirmText: WORDS.cancelConfirm, cancelText: 'Voltar', isDestructive: true }))) return;
        const before = { status: order.status, changed: order.statusChangedAtUtc };
        order.status = target;
        order.statusChangedAtUtc = new Date().toISOString();
        inflight.set(id, target);
        paint();
        try {
          await Api.crm.orders.setStatus(id, target);
          inflight.delete(id);
          await OrderWatch.poll();
        } catch (err) {
          inflight.delete(id);
          order.status = before.status;
          order.statusChangedAtUtc = before.changed;
          paint();
          toast(err.message || 'Não foi possível mover o pedido. Ele voltou para a coluna anterior.', 'error');
        }
      };

      // ---- Native HTML5 drag and drop (the move buttons stay for touch screens and keyboard)
      const cancelZone = document.getElementById('ordCancelZone');
      let dragId = null;
      let dragStatus = null;
      let repaintAfterDrag = false;
      const clearDragUi = () => {
        board.querySelectorAll('.is-dragging, .is-dragover, .is-drop-ok, .is-drop-no').forEach(el => el.classList.remove('is-dragging', 'is-dragover', 'is-drop-ok', 'is-drop-no'));
        cancelZone.classList.remove('is-dragover');
        cancelZone.hidden = true;
      };
      const canDrop = target => !!dragId && target !== dragStatus && (ALLOWED[dragStatus] || []).includes(target);
      board.addEventListener('dragstart', e => {
        const card = e.target.closest?.('.ord-card[draggable="true"]');
        if (!card) return;
        dragId = card.dataset.id;
        dragStatus = (data?.items || []).find(o => o.id === dragId)?.status || null;
        e.dataTransfer.setData('text/plain', dragId);
        e.dataTransfer.effectAllowed = 'move';
        card.classList.add('is-dragging');
        board.querySelectorAll('.ord-col').forEach(col => col.classList.add(canDrop(col.dataset.drop) ? 'is-drop-ok' : 'is-drop-no'));
        cancelZone.hidden = !canDrop('cancelled');
      });
      board.addEventListener('dragend', () => {
        dragId = null; dragStatus = null;
        clearDragUi();
        if (repaintAfterDrag) { repaintAfterDrag = false; paint(); }
      });
      const over = e => {
        const zone = e.target.closest?.('[data-drop]');
        if (!zone || !dragId) return;
        const ok = canDrop(zone.dataset.drop);
        e.dataTransfer.dropEffect = ok ? 'move' : 'none';
        if (ok) { e.preventDefault(); zone.classList.add('is-dragover'); }
      };
      const leave = e => {
        const zone = e.target.closest?.('[data-drop]');
        if (zone && !zone.contains(e.relatedTarget)) zone.classList.remove('is-dragover');
      };
      const drop = e => {
        const zone = e.target.closest?.('[data-drop]');
        if (!zone || !dragId) return;
        e.preventDefault();
        const id = e.dataTransfer.getData('text/plain') || dragId;
        const target = zone.dataset.drop;
        const ok = canDrop(target);
        clearDragUi();
        if (ok) moveOrder(id, target);
      };
      [board, cancelZone].forEach(el => {
        el.addEventListener('dragover', over);
        el.addEventListener('dragenter', over);
        el.addEventListener('dragleave', leave);
        el.addEventListener('drop', drop);
      });

      const receive = incoming => {
        if (!document.getElementById('ordBoard')) { off(); return; }
        fresh = new Set(incoming.items.filter(o => o.status === 'received' && !seen.has(o.id)).map(o => o.id));
        seen = new Set(incoming.items.map(o => o.id));
        data = incoming;
        // A card that is still being saved keeps the column the user dropped it in.
        inflight.forEach((status, id) => { const o = data.items.find(x => x.id === id); if (o) o.status = status; });
        paint();
        if (fresh.size) setTimeout(() => { fresh = new Set(); document.querySelectorAll('.ord-card.is-new').forEach(c => c.classList.remove('is-new')); }, 8000);
      };
      const off = OrderWatch.subscribe(receive);

      soundBtn.addEventListener('click', () => { OrderWatch.setSound(!OrderWatch.soundOn()); paintSound(); if (OrderWatch.soundOn()) OrderWatch.beep(); });
      document.getElementById('ordRefresh').addEventListener('click', () => OrderWatch.poll());
      search.addEventListener('input', debounce(paint, 150));
      // Relative times ("há 3 min") stay honest between polls.
      const tick = setInterval(() => { if (!document.getElementById('ordBoard')) { clearInterval(tick); return; } paint(); }, 30000);

      paintSound();
      document.getElementById('ordSimulate')?.addEventListener('click', async () => {
        const button = document.getElementById('ordSimulate');
        if (!button || button.disabled) return;
        button.disabled = true;
        OrderWatch.unlockAudio();
        try {
          await Api.crm.orders.simulate();
          await OrderWatch.poll();
          OrderWatch.beep(true);
          toast('Pedido de teste entrou em Recebido.');
        } catch (err) { toast(err.message, 'error'); }
        finally { button.disabled = false; }
      });
      if (data) paint();
      OrderWatch.start();
      OrderWatch.poll();
    },

    async renderPipeline(container) {
      container.innerHTML = `<div class="data-card"><div class="data-card-header"><div><h3>Pipeline Kanban</h3><p>Negociações e vendas consultivas. Pedidos do catálogo ficam em Pedidos ao Vivo.</p></div><div class="inline-actions"><input type="search" id="kanbanSearch" class="form-control" placeholder="Buscar por título, cliente, valor ou telefone..." style="max-width:280px;" autocomplete="off"><select id="pipelineSelect" class="form-control" style="max-width:240px;"></select><button id="newDeal" class="btn btn-emerald">+ Negócio</button></div></div><div id="kanbanRoot"></div></div>`;
      let pipelines = [];
      let board = null;
      const colPages = {};
      const pageSize = 15;
      const select = document.getElementById('pipelineSelect');
      const loadPipelines = async preferred => {
        try {
          pipelines = await Api.crm.pipelines.list(true);
          if (!pipelines.length) {
            // Auto-provision default 4-stage pipeline so the user never gets an empty/broken board
            const created = await Api.crm.pipelines.create({
              name: 'Pipeline Comercial',
              initialStages: ['Novo', 'Qualificação', 'Proposta', 'Fechamento']
            });
            pipelines = await Api.crm.pipelines.list(true);
            if (created && created.id) preferred = created.id;
          }
          if (pipelines.length <= 1) {
            select.style.display = 'none';
          } else {
            select.style.display = '';
          }
          select.innerHTML = pipelines.length ? options(pipelines, 'id', 'name', preferred) : '<option value="">Pipeline Comercial</option>';
          if (pipelines.length) await loadBoard(select.value);
        } catch (err) { errorState(document.getElementById('kanbanRoot'), err); }
      };
      const matchesQuery = (card, query) => {
        if (!query) return true;
        const digits = query.replace(/\D/g, '');
        const amount = Number(card.amount) || 0;
        const text = [card.name, card.leadName, card.contactName, card.organizationName, card.leadPhone,
          String(amount), amount.toLocaleString('pt-BR', { minimumFractionDigits: 2 })].filter(Boolean).join(' ').toLocaleLowerCase('pt-BR');
        if (text.includes(query)) return true;
        return digits.length >= 3 && String(card.leadPhone || '').replace(/\D/g, '').includes(digits);
      };
      const paintBoard = () => {
        const root = document.getElementById('kanbanRoot');
        if (!root || !board) return;
        const query = (document.getElementById('kanbanSearch')?.value || '').trim().toLocaleLowerCase('pt-BR');
        // Each column scrolls on its own: keep where it was when the board repaints (load more, drag, filter).
        const scrolls = {};
        root.querySelectorAll('.kanban-column').forEach(column => { scrolls[column.dataset.stageId] = column.querySelector('.kanban-dropzone')?.scrollTop || 0; });
        const personIcon = '<svg class="kanban-ico" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><circle cx="12" cy="8" r="4"/><path d="M4 21c0-4 4-6 8-6s8 2 8 6"/></svg>';
        const buildingIcon = '<svg class="kanban-ico" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><rect x="4" y="3" width="16" height="18" rx="2"/><path d="M9 8h2M13 8h2M9 12h2M13 12h2M10 21v-4h4v4"/></svg>';
        root.innerHTML = `<div class="kanban-board">${board.stages.map((stage, stageIndex) => {
          const all = stage.opportunities || [];
          const matched = all.filter(card => matchesQuery(card, query));
          // 15 cards per column; "Carregar mais" reveals the next 15.
          const shown = Math.min(matched.length, (colPages[stage.id] || 1) * pageSize);
          const slice = matched.slice(0, shown);
          const remaining = matched.length - shown;
          const byCurrency = {};
          matched.forEach(card => { const cur = card.currency || 'BRL'; byCurrency[cur] = (byCurrency[cur] || 0) + (Number(card.amount) || 0); });
          const totalLabel = Object.keys(byCurrency).length ? Object.entries(byCurrency).map(([cur, total]) => money(total, cur)).join(' · ') : money(0, 'BRL');
          const countLabel = query ? `${matched.length}/${all.length}` : String(all.length);
          return `<section class="kanban-column stage-step-${stageIndex % 4}" data-stage-id="${stage.id}">
            <header>
              <div class="kanban-column-title">
                <strong class="kanban-stage-name">${escapeHtml(stage.name)}</strong>
                <small class="kanban-total">${totalLabel}</small>
              </div>
              <span class="kanban-count">${countLabel}</span>
              <button type="button" class="btn-icon kanban-add" data-stage-id="${stage.id}" title="+ Negócio nesta etapa" aria-label="Novo negócio em ${attr(stage.name)}">+</button>
            </header>
            <div class="kanban-dropzone">
              ${slice.map(card => `<article class="opportunity-card" draggable="true" data-opportunity-id="${card.id}" data-amount="${Number(card.amount) || 0}" data-currency="${attr(card.currency || 'BRL')}">
                <strong>${escapeHtml(card.name)}</strong>
                <b>${money(card.amount, card.currency)}</b>
                ${(card.leadName || card.contactName) ? `<span class="kanban-party" title="${card.leadName ? 'Lead' : 'Contato'}">${personIcon}${escapeHtml(card.leadName || card.contactName)}</span>` : ''}
                ${card.organizationName ? `<span class="kanban-org" title="Empresa">${buildingIcon}${escapeHtml(card.organizationName)}</span>` : ''}
                ${card.leadPhone ? `<span class="kanban-phone">${escapeHtml(formatPhone(String(card.leadPhone).replace(/^55(?=\d{10,11}$)/, '')) || card.leadPhone)}</span>` : ''}
                ${card.lastMessage ? `<p class="kanban-lastmsg" title="${attr(card.lastMessage)}">“${escapeHtml(card.lastMessage)}”</p>` : ''}
                ${card.status !== 'Open' ? `<span class="kanban-closed">${card.status === 'Won' ? 'Ganho' : 'Perdido'}</span>` : ''}
                ${(isWhatsAppSource(card.leadSource) || card.leadPhone) ? `<div class="kanban-card-actions">${isWhatsAppSource(card.leadSource) ? '<span class="channel-badge channel-whatsapp">WhatsApp</span>' : ''}${waButton(card.leadPhone, card.leadName, { compact: true })}</div>` : ''}
              </article>`).join('')}
              <div class="kanban-empty-hint" style="${matched.length ? 'display:none;' : ''}"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M12 4v12m0 0l-4-4m4 4l4-4M5 20h14"/></svg><span>${query ? 'Nenhum resultado nesta etapa' : 'Solte aqui para mover'}</span></div>
            </div>
            ${remaining > 0 ? `<footer class="kanban-col-pagination">
              <button type="button" class="kanban-page-btn kanban-load-more" data-col-more="${stage.id}">Carregar mais (${remaining})</button>
            </footer>` : ''}
          </section>`;
        }).join('')}</div>`;
        const pipelineId = document.getElementById('pipelineSelect')?.value;
        root.querySelectorAll('.kanban-add').forEach(btn => btn.addEventListener('click', () => Views.editOpportunity(null, () => loadBoard(pipelineId), { pipelineId, pipelineStageId: btn.dataset.stageId })));
        root.querySelectorAll('[data-col-more]').forEach(btn => btn.addEventListener('click', () => { colPages[btn.dataset.colMore] = (colPages[btn.dataset.colMore] || 1) + 1; paintBoard(); }));
        root.querySelectorAll('.kanban-column').forEach(column => { column.querySelector('.kanban-dropzone').scrollTop = scrolls[column.dataset.stageId] || 0; });
        bindKanban(root, async (opportunityId, newStageId) => {
          try { await Api.crm.opportunities.changeStage(opportunityId, newStageId); toast('Etapa atualizada.'); await loadBoard(pipelineId); }
          catch (err) { toast(err.message, 'error'); await loadBoard(pipelineId); }
        });
        root.querySelectorAll('.opportunity-card').forEach(card => card.addEventListener('click', e => {
          if (e.target.closest('[data-wa]')) return;
          if (card.dataset.justDragged === 'true') {
            card.removeAttribute('data-just-dragged');
            return;
          }
          Views.openOpportunity(card.dataset.opportunityId, () => loadBoard(pipelineId));
        }));
      };
      const loadBoard = async id => {
        const root = document.getElementById('kanbanRoot'); loading(root, 'Carregando Kanban...');
        try {
          board = await Api.crm.pipelines.board(id);
          paintBoard();
        } catch (err) { errorState(root, err); }
      };
      document.getElementById('kanbanSearch').addEventListener('input', () => { Object.keys(colPages).forEach(id => { colPages[id] = 1; }); paintBoard(); });
      select.addEventListener('change', () => loadBoard(select.value));
      document.getElementById('newDeal').addEventListener('click', () => { if (!select.value) return toast('Aguarde carregar o pipeline.', 'error'); Views.editOpportunity(null, () => loadBoard(select.value), { pipelineId: select.value }); });
      loadPipelines();
    },

    async renderOpportunities(container) {
      let pageNumber = 1;
      container.innerHTML = `<div class="data-card"><div class="data-card-header"><div><h3>Oportunidades</h3><p>Negócios reais, valores e relacionamentos.</p></div><button id="newOpportunity" class="btn btn-emerald">Nova oportunidade</button></div><div class="workspace-toolbar"><input id="opportunitySearch" class="form-control" placeholder="Buscar oportunidade"><select id="opportunityStatus" class="form-control"><option value="">Todos os status</option><option value="0">Aberta</option><option value="1">Ganha</option><option value="2">Perdida</option></select></div><div id="opportunityData"></div></div>`;
      const load = async () => {
        const target = document.getElementById('opportunityData'); loading(target, 'Carregando oportunidades...');
        try {
          const result = await Api.crm.opportunities.getPaged({ pageNumber, pageSize: 15, searchTerm: document.getElementById('opportunitySearch').value, status: document.getElementById('opportunityStatus').value });
          if (!result.items.length) return empty(target, 'Nenhuma oportunidade encontrada.');
          target.innerHTML = `<div class="entity-cards">${result.items.map(x => `<button class="entity-card" data-id="${x.id}"><strong>${escapeHtml(x.name)}</strong><span>${money(x.amount, x.currency)} · ${opportunityStatus(x.status)}</span></button>`).join('')}</div>${paginationHtml(result, pageNumber)}`;
          target.querySelectorAll('[data-id]').forEach(x => x.addEventListener('click', () => Views.openOpportunity(x.dataset.id, load)));
          bindPagination(target, p => { pageNumber = p; load(); });
        } catch (err) { errorState(target, err); }
      };
      document.getElementById('newOpportunity').addEventListener('click', () => Views.editOpportunity(null, load));
      document.getElementById('opportunitySearch').addEventListener('input', debounce(() => load(), 300));
      document.getElementById('opportunityStatus').addEventListener('change', load);
      load();
    },

    async editOpportunity(entity, refresh, preset = {}) {
      const [pipelines, contacts, organizations] = await Promise.all([Api.crm.pipelines.list(true), Api.crm.contacts.getPaged({ pageSize: 100 }), Api.crm.organizations.getPaged({ pageSize: 100 })]);
      if (!entity && !pipelines.length) return toast('Crie um pipeline antes da oportunidade.', 'error');
      const pipeline = !entity ? await Api.crm.pipelines.get(preset.pipelineId || pipelines[0].id) : null;
      openModal(entity ? 'Editar oportunidade' : 'Nova oportunidade', `<form id="opportunityForm" class="entity-form">
        <label>Nome<input name="name" class="form-control" value="${attr(entity?.name)}" required></label><label>Valor<input name="amount" type="number" min="0" step="0.01" class="form-control" value="${entity?.amount ?? 0}" required></label><label>Moeda<input name="currency" class="form-control" maxlength="3" value="${attr(entity?.currency || 'BRL')}" required></label>
        ${!entity ? `<label>Pipeline<select name="pipelineId" id="oppPipeline" class="form-control">${options(pipelines, 'id', 'name', pipeline.id)}</select></label><label>Etapa<select name="pipelineStageId" id="oppStage" class="form-control">${options(pipeline.stages, 'id', 'name', preset.pipelineStageId)}</select></label>` : ''}
        <label>Contato<select name="contactId" class="form-control"><option value="">Sem contato</option>${options(contacts.items, 'id', 'name', entity?.contactId)}</select></label><label>Organização<select name="organizationId" class="form-control"><option value="">Sem organização</option>${options(organizations.items, 'id', 'name', entity?.organizationId)}</select></label><div class="form-actions form-span"><button class="btn btn-emerald">Salvar</button></div></form>`);
      document.getElementById('oppPipeline')?.addEventListener('change', async e => { const p = await Api.crm.pipelines.get(e.target.value); document.getElementById('oppStage').innerHTML = options(p.stages, 'id', 'name'); });
      bindForm('opportunityForm', async data => { data.amount = Number(data.amount); data.contactId ||= null; data.organizationId ||= null; if (entity) await Api.crm.opportunities.update(entity.id, data); else await Api.crm.opportunities.create(data); closeModal(); toast('Oportunidade salva.'); refresh?.(); });
    },

    async openOpportunity(id, refresh) {
      try {
        const item = await Api.crm.opportunities.get(id);
        openModal(item.name, `<div class="detail-grid">${detailItem('Valor', money(item.amount, item.currency))}${detailItem('Status', opportunityStatus(item.status))}${detailItem('Pipeline', item.pipelineName)}${detailItem('Etapa', item.stageName)}${detailItem('Lead', item.leadName)}${detailItem('Contato', item.contactName)}${detailItem('Organização', item.organizationName)}</div>${conversationHtml(item.messages)}${timelineHtml(item.recentActivities)}<div class="detail-actions">${item.status === 0 ? '<button id="editOpp" class="btn btn-secondary">Editar</button><button id="changeOppStage" class="btn btn-secondary">Mudar etapa</button><button id="winOpp" class="btn btn-emerald">Marcar ganha</button><button id="loseOpp" class="btn btn-secondary">Marcar perdida</button>' : ''}<button id="activityOpp" class="btn btn-emerald">Nova atividade</button>${waButton(item.leadPhone, item.leadName, { label: 'Chamar no WhatsApp' })}</div>`);
        document.getElementById('editOpp')?.addEventListener('click', () => Views.editOpportunity(item, refresh));
        document.getElementById('changeOppStage')?.addEventListener('click', async () => { const pipeline = await Api.crm.pipelines.get(item.pipelineId); const target = prompt(`Etapa: ${pipeline.stages.map((x, i) => `${i + 1}-${x.name}`).join(', ')}`); const stage = pipeline.stages[Number(target) - 1]; if (stage) await runAction(() => Api.crm.opportunities.changeStage(id, stage.id), 'Etapa atualizada.', refresh); });
        document.getElementById('winOpp')?.addEventListener('click', () => runAction(() => Api.crm.opportunities.markWon(id), 'Oportunidade ganha.', refresh));
        document.getElementById('loseOpp')?.addEventListener('click', () => { const reason = prompt('Motivo da perda:'); if (reason) runAction(() => Api.crm.opportunities.markLost(id, reason), 'Oportunidade perdida.', refresh); });
        document.getElementById('activityOpp')?.addEventListener('click', () => Views.activityForm({ opportunityId: id }, () => Views.openOpportunity(id, refresh)));
      } catch (err) { toast(err.message, 'error'); }
    },

    async renderActivities(container) {
      container.innerHTML = `<div class="data-card"><div class="data-card-header"><div><h3>Linha do tempo</h3><p>Histórico operacional real do CRM.</p></div><button id="newActivity" class="btn btn-emerald">Nova atividade</button></div><div class="workspace-toolbar"><select id="activityType" class="form-control"><option value="">Todos os tipos</option>${['Nota','Ligação','Reunião','E-mail','Tarefa','Evento do sistema'].map((x,i)=>`<option value="${i}">${x}</option>`).join('')}</select></div><div id="activityData"></div></div>`;
      const load = async () => { const target = document.getElementById('activityData'); loading(target, 'Carregando atividades...'); try { const result = await Api.crm.activities.list({ pageNumber: 1, pageSize: 50, type: document.getElementById('activityType').value }); target.innerHTML = result.items.length ? timelineHtml(result.items) : ''; if (!result.items.length) empty(target, 'Nenhuma atividade registrada.'); } catch (err) { errorState(target, err); } };
      document.getElementById('activityType').addEventListener('change', load);
      document.getElementById('newActivity').addEventListener('click', () => Views.activityForm({}, load));
      load();
    },

    async activityForm(links = {}, refresh) {
      const [leads, contacts, organizations, opportunities] = await Promise.all([Api.crm.leads.getPaged({ pageSize: 100 }), Api.crm.contacts.getPaged({ pageSize: 100 }), Api.crm.organizations.getPaged({ pageSize: 100 }), Api.crm.opportunities.getPaged({ pageSize: 100 })]);
      openModal('Nova atividade', `<form id="activityForm" class="entity-form"><label>Tipo<select name="type" class="form-control">${['Nota','Ligação','Reunião','E-mail','Tarefa','Evento do sistema'].map((x,i)=>`<option value="${i}">${x}</option>`).join('')}</select></label><label>Título<input name="title" class="form-control" required></label><label class="form-span">Descrição<textarea name="description" class="form-control"></textarea></label><label>Lead<select name="leadId" class="form-control"><option value="">Nenhum</option>${options(leads.items,'id','name',links.leadId)}</select></label><label>Contato<select name="contactId" class="form-control"><option value="">Nenhum</option>${options(contacts.items,'id','name',links.contactId)}</select></label><label>Organização<select name="organizationId" class="form-control"><option value="">Nenhuma</option>${options(organizations.items,'id','name',links.organizationId)}</select></label><label>Oportunidade<select name="opportunityId" class="form-control"><option value="">Nenhuma</option>${options(opportunities.items,'id','name',links.opportunityId)}</select></label><div class="form-actions form-span"><button class="btn btn-emerald">Registrar</button></div></form>`);
      bindForm('activityForm', async data => { data.type = Number(data.type); ['leadId','contactId','organizationId','opportunityId'].forEach(k => data[k] ||= null); if (!data.leadId && !data.contactId && !data.organizationId && !data.opportunityId) throw new Error('Selecione ao menos uma entidade relacionada.'); await Api.crm.activities.create(data); closeModal(); toast('Atividade registrada.'); refresh?.(); });
    },

    // -----------------------------------------------------------------------
    // API-backed first-pass screens. Each section keeps its own backend contract.
    // Only configured fields are displayed; integration secrets never reach the UI.
    async renderConnectedModule(container, moduleName) {
      const module = LIVE_MODULES[moduleName];
      const capability = MODULE_STATUS[moduleName];
      container.innerHTML = `<div class="connected-workspace">
        <div class="calendar-header-actions"><div><h3>${escapeHtml(module.title)}</h3><p>${escapeHtml(module.note || 'Dados do workspace conectados ao CRM.')}</p></div>
          <button type="button" class="btn btn-secondary" id="connectedRefresh">Atualizar</button></div>
        <div class="capability-explainer"><span class="crm-nav-badge ${capability.level === 'Real' ? 'badge-real' : 'badge-mock'}">${capability.level}</span>
          <div><strong>Funciona agora</strong><p>${escapeHtml(capability.working)}</p></div>
          <div><strong>Ainda não funciona nesta tela</strong><p>${escapeHtml(capability.missing)}</p></div></div>
        <div class="workspace-toolbar"><input id="connectedSearch" class="form-control" type="search" placeholder="Buscar nesta tela" aria-label="Buscar nesta tela"></div>
        <div id="connectedGroups" class="connected-groups"></div>
      </div>`;
      const groupsRoot = container.querySelector('#connectedGroups');
      let groups = [];
      const displayValue = value => {
        if (value === null || value === undefined || value === '') return '—';
        if (typeof value === 'boolean') return value ? 'Sim' : 'Não';
        if (typeof value === 'object') return value.name || value.displayName || value.id || '—';
        if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}T/.test(value)) return formatDate(value);
        return String(value);
      };
      const detailButton = (definition, items, item) => `<button type="button" class="btn btn-secondary connected-detail" data-group="${module.groups.indexOf(definition)}" data-index="${items.indexOf(item)}">Ver detalhes</button>`;
      const renderCards = (definition, items, visible) => `<div class="connected-card-grid">${visible.map(item => `<article class="connected-record-card">
        <div class="connected-record-head"><div><strong>${escapeHtml(displayValue(item[definition.fields[0][0]]))}</strong><small>${escapeHtml(displayValue(item[definition.fields[1]?.[0]]))}</small></div>${detailButton(definition, items, item)}</div>
        <dl>${definition.fields.slice(2).map(([key, label]) => `<div><dt>${escapeHtml(label)}</dt><dd>${escapeHtml(displayValue(item[key]))}</dd></div>`).join('')}</dl>
      </article>`).join('')}</div>`;
      const renderTable = (definition, items, visible) => `<div class="connected-table-scroll"><table class="connected-table"><thead><tr>${definition.fields.map(([, label]) => `<th>${escapeHtml(label)}</th>`).join('')}<th></th></tr></thead><tbody>
        ${visible.map(item => `<tr>${definition.fields.map(([key]) => `<td title="${attr(displayValue(item[key]))}">${escapeHtml(displayValue(item[key]))}</td>`).join('')}<td>${detailButton(definition, items, item)}</td></tr>`).join('')}
      </tbody></table></div>`;
      const paint = () => {
        if (!container.isConnected) return;
        const query = container.querySelector('#connectedSearch').value.trim().toLocaleLowerCase('pt-BR');
        groupsRoot.innerHTML = groups.map(({ definition, items, error }) => {
          const visible = items.filter(item => definition.fields.some(([key]) => displayValue(item[key]).toLocaleLowerCase('pt-BR').includes(query)));
          let content = error
            ? `<div class="state-box"><h4 class="error-text">Não foi possível carregar</h4><p>${escapeHtml(error.message)}</p></div>`
            : !visible.length
              ? `<div class="state-box"><h4>${query ? 'Nenhum resultado' : 'Nenhum registro por enquanto'}</h4></div>`
              : ['templates', 'forms', 'products', 'files', 'custom-fields', 'integrations'].includes(moduleName) || (moduleName === 'automation' && definition.title === 'Regras') || (moduleName === 'team' && definition.title === 'Colaboradores')
                ? renderCards(definition, items, visible)
                : renderTable(definition, items, visible);
          if (!error && visible.length && moduleName === 'inbox') content = `<div class="connected-message-list">${visible.map(item => `<article class="connected-message"><div><strong>${escapeHtml(displayValue(item.sender))}</strong><span>${escapeHtml(displayValue(item.channel))} · ${escapeHtml(displayValue(item.createdAtUtc))}</span></div><p>${escapeHtml(displayValue(item.body))}</p><small>Para ${escapeHtml(displayValue(item.recipient))}</small>${detailButton(definition, items, item)}</article>`).join('')}</div>`;
          if (!error && visible.length && moduleName === 'reports' && definition.title === 'Resumo comercial') content = renderCards(definition, items, visible);
          if (!error && visible.length && moduleName === 'workspace') content = renderCards(definition, items, visible);
          return `<section class="data-card"><div class="data-card-header"><div><h3>${escapeHtml(definition.title)}</h3><p>${error ? 'Falha na API' : `${items.length} registro(s) carregado(s)`}</p></div></div>${content}</section>`;
        }).join('');
        groupsRoot.querySelectorAll('.connected-detail').forEach(button => button.addEventListener('click', async () => {
          const group = groups[Number(button.dataset.group)];
          let item = group?.items[Number(button.dataset.index)];
          if (!item) return;
          if (group.definition.detail && item.id) {
            try { item = await Api.request(group.definition.detail(item.id)); }
            catch (error) { toast(error.message, 'error'); return; }
          }
          const details = group.definition.fields.map(([key, label]) => detailItem(label, displayValue(item[key]))).join('');
          openModal(group.definition.title, `<div class="detail-grid">${details}</div>`);
        }));
      };
      const load = async () => {
        if (!container.isConnected) return;
        groupsRoot.innerHTML = '<div class="state-box"><span class="spinner"></span><h4>Carregando dados...</h4></div>';
        const results = await Promise.all(module.groups.map(async definition => {
          try {
            const response = await Api.request(definition.path);
            const selected = definition.select ? definition.select(response) : response.items || response;
            return { definition, items: Array.isArray(selected) ? selected : [], error: null };
          } catch (error) { return { definition, items: [], error }; }
        }));
        groups = results;
        paint();
      };
      container.querySelector('#connectedSearch').addEventListener('input', paint);
      container.querySelector('#connectedRefresh').addEventListener('click', load);
      await load();
    },

    bindAdminPasswordSecurity(container) {
      const requestButton = container.querySelector('#adminRequestOtp');
      const status = container.querySelector('#adminOtpStatus');
      const form = container.querySelector('#adminChangePasswordForm');
      const password = form.elements.newPassword;
      const requirements = container.querySelector('#adminPasswordRequirements');
      let countdown = null;
      const strongPassword = value => value.length >= 12 && /[A-Z]/.test(value) && /[a-z]/.test(value) && /[0-9]/.test(value) && /[^A-Za-z0-9]/.test(value);

      requestButton.addEventListener('click', async () => {
        requestButton.disabled = true;
        status.textContent = 'Solicitando código...';
        try {
          const result = await Api.adminSecurity.requestOtp();
          form.hidden = false;
          const expiry = new Date(result.expiresAtUtc).getTime();
          clearInterval(countdown);
          const updateCountdown = () => {
            if (!container.isConnected) { clearInterval(countdown); return; }
            const remaining = Math.max(0, Math.ceil((expiry - Date.now()) / 1000));
            status.textContent = remaining ? `Código enviado. Expira em ${Math.floor(remaining / 60)}:${String(remaining % 60).padStart(2, '0')}.` : 'Código expirado. Solicite outro.';
            if (!remaining) clearInterval(countdown);
          };
          updateCountdown();
          countdown = setInterval(updateCountdown, 1000);
          form.elements.code.focus();
        } catch (error) {
          status.textContent = error.message;
        } finally {
          requestButton.disabled = false;
        }
      });

      password.addEventListener('input', () => {
        requirements.textContent = strongPassword(password.value)
          ? 'Requisitos atendidos.' : 'Mínimo 12 caracteres, com maiúscula, minúscula, número e símbolo.';
      });
      form.addEventListener('submit', async event => {
        event.preventDefault();
        const code = form.elements.code.value.trim();
        if (!/^[0-9]{6}$/.test(code) || !strongPassword(password.value)) {
          status.textContent = 'Confira o código e os requisitos da nova senha.';
          return;
        }
        const button = form.querySelector('button[type="submit"]');
        button.disabled = true;
        try {
          const result = await Api.adminSecurity.changePassword({ code, newPassword: password.value });
          clearInterval(countdown);
          AuthStore.clearSession();
          Router.navigate('/login');
          toast(result.message || 'Senha alterada. Entre novamente com a nova senha.');
        } catch (error) {
          status.textContent = error.message;
          button.disabled = false;
        }
      });
    },

    // MODULE PLACEHOLDER VIEW
    // -----------------------------------------------------------------------
    renderModulePlaceholder(container, moduleName) {
      const titles = {
        dashboard: 'Dashboard Operacional',
        contacts: 'Gestão de Contatos',
        organizations: 'Gestão de Empresas',
        pipeline: 'Pipeline de Oportunidades',
        activities: 'Linha do Tempo de Atividades'
      };

      const title = titles[moduleName] || capitalize(moduleName);

      container.innerHTML = `
        <div class="crm-placeholder">
          <div class="brand-symbol" style="width:50px; height:50px; margin-bottom:8px;">
            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke-width="1.8" style="stroke:var(--brand-primary)">
              <rect x="2" y="3" width="20" height="14" rx="2" ry="2"/>
              <line x1="8" y1="21" x2="16" y2="21"/>
              <line x1="12" y1="17" x2="12" y2="21"/>
            </svg>
          </div>
          <h3>${title}</h3>
          <p>
            Módulo preparado na arquitetura do CRM Shell. A camada de backend já suporta modelos e eventos para esta área. Os componentes operacionais especializados (@foundation/kanban, @foundation/data-workspace) serão ativados nos próximos checkpoints.
          </p>
          <a href="/app/leads" data-link class="btn btn-emerald" style="margin-top:12px;">
            Ver Módulo Conectado (Leads)
          </a>
          <!-- Navigation References: href="/app/dashboard" href="/app/contacts" href="/app/organizations" href="/app/pipeline" href="/app/activities" -->
        </div>
      `;
    }
  };

  // =========================================================================
  // 5. HELPER FUNCTIONS
  // =========================================================================
  function capitalize(str) {
    if (!str) return '';
    return str.charAt(0).toUpperCase() + str.slice(1);
  }

  function escapeHtml(str) {
    if (!str) return '';
    return String(str)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  }

  function getStatusClass(status) {
    switch (status) {
      case 0:
      case 'New': return 'new';
      case 1:
      case 'Contacted': return 'contacted';
      case 2:
      case 'Qualified': return 'qualified';
      case 3:
      case 'Converted': return 'converted';
      case 4:
      case 'Lost': return 'lost';
      default: return 'new';
    }
  }

  function formatStatus(status) {
    switch (status) {
      case 0:
      case 'New': return 'Novo';
      case 1:
      case 'Contacted': return 'Em Contato';
      case 2:
      case 'Qualified': return 'Qualificado';
      case 3:
      case 'Converted': return 'Convertido';
      case 4:
      case 'Lost': return 'Perdido';
      default: return String(status);
    }
  }

  function attr(value) { return escapeHtml(value ?? ''); }
  function formatDate(value) { return value ? new Date(value).toLocaleString('pt-BR') : '-'; }
  function money(amount, currency) { try { return new Intl.NumberFormat('pt-BR', { style: 'currency', currency: currency || 'BRL' }).format(amount || 0); } catch (_) { return `${amount || 0} ${currency || ''}`; } }
  function opportunityStatus(status) { return ['Aberta', 'Ganha', 'Perdida'][Number(status)] || String(status); }
  function dateBoundary(value, end) { return value ? `${value}T${end ? '23:59:59.999' : '00:00:00.000'}Z` : ''; }
  function debounce(fn, delay) { let timer; return (...args) => { clearTimeout(timer); timer = setTimeout(() => fn(...args), delay); }; }
  function options(items = [], valueKey, labelKey, selected) { return items.map(x => `<option value="${attr(x[valueKey])}" ${String(x[valueKey]) === String(selected) ? 'selected' : ''}>${escapeHtml(x[labelKey])}</option>`).join(''); }
  function detailItem(label, value) { return `<div class="detail-item"><small>${escapeHtml(label)}</small><strong>${escapeHtml(value || '-')}</strong></div>`; }
  function relatedSection(title, items = []) { return `<section class="related-section"><h4>${escapeHtml(title)}</h4>${items?.length ? `<div class="related-list">${items.map(x => `<div><strong>${escapeHtml(x.name || x.title)}</strong><span>${x.amount !== undefined ? money(x.amount, x.currency) : escapeHtml(x.email || x.phone || '')}</span></div>`).join('')}</div>` : '<p>Nenhum registro relacionado.</p>'}</section>`; }
  // WhatsApp quick action: national numbers (10/11 digits) get the 55 country code.
  const WA_ICON = '<svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M19.05 4.91A9.82 9.82 0 0 0 12.04 2C6.58 2 2.13 6.45 2.13 11.91c0 1.75.46 3.45 1.32 4.95L2.05 22l5.25-1.38a9.87 9.87 0 0 0 4.74 1.21h.01c5.46 0 9.9-4.45 9.9-9.91 0-2.65-1.03-5.14-2.9-7.01zM12.05 20.15h-.01a8.2 8.2 0 0 1-4.18-1.15l-.3-.18-3.11.82.83-3.04-.2-.31a8.2 8.2 0 0 1-1.26-4.38c0-4.54 3.7-8.23 8.24-8.23 2.2 0 4.27.86 5.82 2.42a8.19 8.19 0 0 1 2.42 5.82c0 4.54-3.7 8.23-8.24 8.23zm4.52-6.16c-.25-.12-1.47-.72-1.69-.81-.23-.08-.39-.12-.56.12-.17.25-.64.81-.79.97-.14.17-.29.19-.54.06-.25-.12-1.05-.39-1.99-1.23-.74-.66-1.23-1.47-1.38-1.72-.14-.25-.02-.38.11-.5.11-.11.25-.29.37-.43.12-.15.16-.25.25-.42.08-.17.04-.31-.02-.43-.06-.12-.56-1.34-.76-1.84-.2-.48-.4-.42-.56-.43-.14-.01-.31-.01-.48-.01a.92.92 0 0 0-.66.31c-.23.25-.87.85-.87 2.07 0 1.22.89 2.4 1.01 2.56.12.17 1.75 2.67 4.23 3.74.59.26 1.05.41 1.41.52.59.19 1.13.16 1.56.1.48-.07 1.47-.6 1.67-1.18.21-.58.21-1.07.15-1.18-.07-.11-.23-.17-.48-.29z"/></svg>';
  function waLink(phone, text) {
    let digits = String(phone || '').replace(/\D/g, '');
    if (digits.length < 10 || digits.length > 13) return '';
    if (digits.length <= 11) digits = `55${digits}`;
    return `https://wa.me/${digits}${text ? `?text=${encodeURIComponent(text)}` : ''}`;
  }
  const isWhatsAppSource = source => String(source || '').toLowerCase() === 'whatsapp';
  function waButton(phone, name, { label = '', compact = false } = {}) {
    const href = waLink(phone, name ? `Olá ${name}, tudo bem? Aqui é da equipe.` : 'Olá, tudo bem?');
    if (!href) return '';
    return `<a class="wa-quick${compact ? ' wa-quick-compact' : ''}" data-wa href="${attr(href)}" target="_blank" rel="noopener noreferrer" title="Chamar no WhatsApp" aria-label="Chamar ${attr(name || 'cliente')} no WhatsApp">${WA_ICON}${label ? `<span>${escapeHtml(label)}</span>` : ''}</a>`;
  }
  function conversationHtml(messages = []) {
    if (!messages?.length) return '';
    return `<section class="wa-thread"><h4>Conversa</h4>${messages.map(m => `<div class="wa-bubble ${m.direction === 'Inbound' ? 'wa-in' : 'wa-out'}"><p>${escapeHtml(m.body)}</p><small>${m.channel === 'WhatsApp' ? 'WhatsApp · ' : ''}${formatDate(m.createdAtUtc)}</small></div>`).join('')}</section>`;
  }
  // Attendance rules shared by the screen and its live summary. They mirror the server (WhatsAppServiceWindow / WhatsAppFreight).
  const AttendanceCalc = {
    DAYS: [['Dom', 0], ['Seg', 1], ['Ter', 2], ['Qua', 3], ['Qui', 4], ['Sex', 5], ['Sáb', 6]],
    // Accepts "1.234,56" and "2,5". Empty means "not informed".
    num(value) { const t = String(value ?? '').trim().replace(/\./g, '').replace(',', '.'); return t === '' ? null : Number(t); },
    dec(value) { const t = String(value ?? '').trim().replace(',', '.'); return t === '' ? null : Number(t); },
    maskZip(value) { const d = String(value || '').replace(/\D/g, '').slice(0, 8); return d.length > 5 ? `${d.slice(0, 5)}-${d.slice(5)}` : d; },
    saoPauloNow() {
      const parts = new Intl.DateTimeFormat('en-US', { timeZone: 'America/Sao_Paulo', weekday: 'short', hour: '2-digit', minute: '2-digit', hour12: false }).formatToParts(new Date());
      const get = t => parts.find(p => p.type === t)?.value;
      return { dow: ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'].indexOf(get('weekday')), minutes: (Number(get('hour')) % 24) * 60 + Number(get('minute')) };
    },
    // No day marked = every day; no time = always open; overnight windows allowed.
    isOpen(days, start, end) {
      const { dow, minutes } = this.saoPauloNow();
      if (days.length && !days.includes(dow)) return false;
      if (!start || !end) return true;
      const toMin = t => { const [h, m] = t.split(':').map(Number); return h * 60 + m; };
      const a = toMin(start), b = toMin(end);
      return a <= b ? minutes >= a && minutes < b : minutes >= a || minutes < b;
    },
    describeToday(days, start, end) {
      const { dow } = this.saoPauloNow();
      const name = this.DAYS.find(d => d[1] === dow)?.[0] || '';
      if (days.length && !days.includes(dow)) return `Hoje (${name}): sem atendimento`;
      if (!start || !end) return `Hoje (${name}): 24 horas`;
      return `Hoje (${name}): ${start} às ${end}`;
    },
    // Whole kilometers are billed, the franchise is deducted from them.
    freight(km, baseFee, franchise, perKm) {
      const billed = Math.ceil(Math.max(0, km));
      return Math.round(((baseFee || 0) + Math.ceil(Math.max(0, billed - (franchise || 0))) * (perKm || 0)) * 100) / 100;
    }
  };

  function timelineHtml(items = []) { return `<section class="timeline"><h4>Atividades recentes</h4>${items?.length ? items.map(x => `<article><span class="timeline-dot"></span><div><strong>${escapeHtml(x.title)}</strong><p>${escapeHtml(x.description || '')}</p><small>${formatDate(x.occurredAt)}</small></div></article>`).join('') : '<p>Nenhuma atividade registrada.</p>'}</section>`; }
  function paginationHtml(result, page) { const pages = result.totalPages || Math.ceil((result.totalCount || 0) / (result.pageSize || 15)); return pages > 1 ? `<nav class="pagination"><button data-page="${page - 1}" ${page <= 1 ? 'disabled' : ''}>Anterior</button><span>Página ${page} de ${pages}</span><button data-page="${page + 1}" ${page >= pages ? 'disabled' : ''}>Próxima</button></nav>` : ''; }
  function bindPagination(root, callback) { root.querySelectorAll('[data-page]').forEach(btn => btn.addEventListener('click', () => callback(Number(btn.dataset.page)))); }
  function loading(target, message) { target.innerHTML = `<div class="state-box"><span class="spinner"></span><h4>${escapeHtml(message)}</h4></div>`; }
  function empty(target, message) { target.innerHTML = `<div class="state-box"><h4>${escapeHtml(message)}</h4><p>Use as ações desta tela para começar.</p></div>`; }
  function errorState(target, err) { target.innerHTML = `<div class="state-box"><h4 class="error-text">Falha ao carregar</h4><p>${escapeHtml(err.message)}</p></div>`; }
  function openModal(title, body) { closeModal(); const modal = document.createElement('div'); modal.id = 'crmModal'; modal.className = 'modal-backdrop'; modal.innerHTML = `<section class="modal-panel" role="dialog" aria-modal="true"><header><h3>${escapeHtml(title)}</h3><button id="closeModal" class="btn-icon" aria-label="Fechar">×</button></header><div class="modal-body">${body}</div></section>`; document.body.appendChild(modal); document.getElementById('closeModal').addEventListener('click', closeModal); modal.addEventListener('click', e => { if (e.target === modal) closeModal(); }); }
  function confirmModal({ title = 'Confirmação', message = 'Tem certeza que deseja continuar?', confirmText = 'Confirmar', cancelText = 'Cancelar', isDestructive = false }) {
    return new Promise(resolve => {
      closeModal();
      const modal = document.createElement('div');
      modal.id = 'crmModal';
      modal.className = 'modal-backdrop';
      modal.innerHTML = `
        <section class="modal-panel confirm-dialog" role="dialog" aria-modal="true">
          <header>
            <h3 class="${isDestructive ? 'error-text' : ''}">${escapeHtml(title)}</h3>
            <button id="closeConfirmX" class="btn-icon" aria-label="Fechar">×</button>
          </header>
          <div class="modal-body">
            <p style="margin: 0 0 24px; color: var(--titanium-200); line-height: 1.5;">${escapeHtml(message)}</p>
            <div class="form-actions" style="justify-content: flex-end; gap: 12px;">
              <button type="button" id="confirmCancelBtn" class="btn btn-outline">${escapeHtml(cancelText)}</button>
              <button type="button" id="confirmOkBtn" class="btn ${isDestructive ? 'btn-danger' : 'btn-primary'}">${escapeHtml(confirmText)}</button>
            </div>
          </div>
        </section>`;
      document.body.appendChild(modal);
      const close = (confirmed) => {
        modal.remove();
        resolve(confirmed);
      };
      modal.querySelector('#confirmCancelBtn').addEventListener('click', () => close(false));
      modal.querySelector('#closeConfirmX').addEventListener('click', () => close(false));
      modal.querySelector('#confirmOkBtn').addEventListener('click', () => close(true));
      modal.addEventListener('click', e => { if (e.target === modal) close(false); });
    });
  }
  function closeModal() { document.getElementById('crmModal')?.remove(); }
  function toast(message, type = 'success') { const old = document.getElementById('crmToast'); old?.remove(); const el = document.createElement('div'); el.id = 'crmToast'; el.className = `crm-toast ${type}`; el.textContent = message; document.body.appendChild(el); setTimeout(() => el.remove(), 3500); }
  function bindForm(id, handler) { const form = document.getElementById(id); form?.addEventListener('submit', async e => { e.preventDefault(); const button = form.querySelector('[type="submit"], button:not([type])'); button.disabled = true; const data = Object.fromEntries(new FormData(form).entries()); try { await handler(data); } catch (err) { toast(err.message, 'error'); button.disabled = false; } }); }
  async function runAction(action, message, refresh) { try { await action(); closeModal(); toast(message); await refresh?.(); } catch (err) { toast(err.message, 'error'); } }
  function updateKanbanTotals(root) {
    root.querySelectorAll('.kanban-column').forEach(column => {
      const cards = [...column.querySelectorAll('.opportunity-card')];
      const byCurrency = {};
      cards.forEach(card => { const cur = card.dataset.currency || 'BRL'; byCurrency[cur] = (byCurrency[cur] || 0) + (Number(card.dataset.amount) || 0); });
      column.querySelector('.kanban-count').textContent = cards.length;
      column.querySelector('.kanban-total').textContent = Object.keys(byCurrency).length ? Object.entries(byCurrency).map(([cur, total]) => money(total, cur)).join(' · ') : money(0, 'BRL');
      const emptyHint = column.querySelector('.kanban-empty-hint');
      if (emptyHint) emptyHint.style.display = cards.length ? 'none' : 'grid';
    });
  }
  function bindKanban(root, onDrop) {
    let dragged = null;
    root.querySelectorAll('[draggable="true"]').forEach(card => {
      card.addEventListener('dragstart', e => {
        dragged = card;
        card.classList.add('dragging');
        if (e.dataTransfer) {
          e.dataTransfer.effectAllowed = 'move';
          e.dataTransfer.setData('text/plain', card.dataset.opportunityId);
        }
      });
      card.addEventListener('dragend', () => {
        card.classList.remove('dragging');
        card.dataset.justDragged = 'true';
        setTimeout(() => card.removeAttribute('data-just-dragged'), 200);
        root.querySelectorAll('.kanban-column.drag-over').forEach(c => c.classList.remove('drag-over'));
      });
    });
    root.querySelectorAll('.kanban-column').forEach(column => {
      column.addEventListener('dragover', e => {
        e.preventDefault();
        if (e.dataTransfer) e.dataTransfer.dropEffect = 'move';
        column.classList.add('drag-over');
      });
      column.addEventListener('dragleave', e => { if (!column.contains(e.relatedTarget)) column.classList.remove('drag-over'); });
      column.addEventListener('drop', e => {
        e.preventDefault();
        column.classList.remove('drag-over');
        if (!dragged) return;
        const card = dragged;
        dragged = null;
        card.classList.remove('dragging');
        const previous = card.parentElement;
        if (previous.closest('.kanban-column') === column) return;
        const dropzone = column.querySelector('.kanban-dropzone');
        dropzone.insertBefore(card, dropzone.querySelector('.kanban-empty-hint') || null);
        updateKanbanTotals(root);
        card.classList.add('kanban-saving');
        onDrop(card.dataset.opportunityId, column.dataset.stageId)
          .catch(() => { previous.appendChild(card); updateKanbanTotals(root); card.classList.add('kanban-drop-error'); })
          .finally(() => card.classList.remove('kanban-saving'));
      });
    });
  }

  // =========================================================================
  // 6. INITIALIZATION ENTRY POINT
  // =========================================================================
  document.addEventListener('DOMContentLoaded', () => {
    AuthStore.init();
    Router.init();
    Router.resolve();
  });

  // Expose global namespace for automated testing and inspection
  window.M2K = {
    AuthStore,
    Api,
    Router,
    Views
  };
})();
