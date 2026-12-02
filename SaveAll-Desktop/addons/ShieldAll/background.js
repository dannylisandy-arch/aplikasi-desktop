/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// ShieldAll - background
// Aturan jaringan: declarativeNetRequest (ruleset statis "ads" & "privacy" + aturan dinamis untuk situs yang dikecualikan).
// Sembunyikan elemen: CSS umum didaftarkan sebagai content script, CSS khusus situs disisipkan saat halaman dibuka.
// Pemeriksa credit (guard.js). Firefox memuatnya lewat daftar background.scripts.
if (typeof importScripts === 'function' && typeof __lg === 'undefined') importScripts('guard.js', 'i18n.js', 'lang-en.js');
if (typeof importScripts === 'function' && typeof secHandle === 'undefined') importScripts('security.js');   // perlindungan keamanan
const CREDIT_PAGES = ["popup.html", "izin.html", "blocked.html"];

const DEF = { enabled: true, ads: true, privacy: true, cosmetic: true, youtube: true, allowlist: [], userFilters: {},
  secPhish: true, secLook: true, secDl: true };
let S = { ...DEF };
let specific = null;
let applying = null;

async function loadSettings() {
  S = { ...DEF, ...(await chrome.storage.local.get(Object.keys(DEF))) };
  return S;
}

async function loadSpecific() {
  if (!specific) {
    try { specific = await (await fetch(chrome.runtime.getURL('cosmetic/specific.json'))).json(); }
    catch (_) { specific = {}; }
  }
  return specific;
}

const cleanHost = (h) => String(h || '').toLowerCase().replace(/^www\./, '');

// Daftar filter dipecah ke beberapa file (ads, ads_2, privacy, privacy_2, ...) - dikelompokkan dari manifest
const RULESETS = { ads: [], privacy: [] };
for (const r of chrome.runtime.getManifest().declarative_net_request?.rule_resources || []) {
  const g = r.id.replace(/_\d+$/, '');
  if (RULESETS[g]) RULESETS[g].push(r.id);
}

// ---------- validasi (keamanan) ----------
const SETTING_KEYS = ['enabled', 'ads', 'privacy', 'cosmetic', 'youtube', 'secPhish', 'secLook', 'secDl'];
const HOST_RE = /^(?=.{1,253}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)(\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)*$/;
const validHost = (h) => HOST_RE.test(h);
// Selector hanya boleh berisi karakter selector biasa: tanpa { } ; @ < atau url( - mencegah sisipan CSS
function validSelector(sel) {
  return typeof sel === 'string' && sel.length > 0 && sel.length <= 300 &&
    !/[{};@<\\]|url\s*\(|expression\s*\(|\/\*/i.test(sel.replace(/\\[0-9a-f]{1,6}\s?|\\./gi, ''));
}
const fromExtensionPage = (sender) => !sender.tab || (sender.url || '').startsWith(chrome.runtime.getURL(''));
const MAX_FILTERS_PER_SITE = 200;
function isAllowed(host) {
  host = cleanHost(host);
  return S.allowlist.some(d => host === d || host.endsWith('.' + d));
}

// Firefox < 128 belum mengenal "world: MAIN" (dan beberapa opsi lain): daftarkan satu per satu,
// buang opsi yang tidak dikenal bila ditolak. yt-main.js lalu menyisipkan dirinya sendiri ke halaman.
async function registerSafe(list) {
  try { await chrome.scripting.registerContentScripts(list); return; } catch (_) {}
  for (const cs of list) {
    try { await chrome.scripting.registerContentScripts([cs]); }
    catch (_) {
      const c = { ...cs }; delete c.world; delete c.persistAcrossSessions;
      try { await chrome.scripting.registerContentScripts([c]); } catch (_) {}
    }
  }
}
// insertCSS dengan origin USER (lebih kuat); browser lama tanpa opsi itu memakai cara biasa
async function insertCssSafe(opts) {
  try { await chrome.scripting.insertCSS({ ...opts, origin: 'USER' }); }
  catch (e) { if (/origin/i.test(String(e?.message))) await chrome.scripting.insertCSS(opts); else throw e; }
}

// ---------- terapkan semua pengaturan ----------
async function applyAll() {
  if (applying) return applying;
  applying = (async () => {
    await loadSettings();
    const creditOk = await __lg.ok(CREDIT_PAGES);          // credit diubah: pemblokiran dimatikan
    const on = S.enabled && creditOk;

    // 1) ruleset statis
    const enable = [], disable = [];
    (on && S.ads ? enable : disable).push(...RULESETS.ads);
    (on && S.privacy ? enable : disable).push(...RULESETS.privacy);
    // Bila browser menolak karena batas jumlah aturan, aktifkan iklan dulu & beri tahu pengguna.
    let limitNote = '';
    try {
      await chrome.declarativeNetRequest.updateEnabledRulesets({ enableRulesetIds: enable, disableRulesetIds: disable });
    } catch (e) {
      try {
        const adsOnly = enable.filter(x => RULESETS.ads.includes(x));
        await chrome.declarativeNetRequest.updateEnabledRulesets({ enableRulesetIds: adsOnly,
          disableRulesetIds: [...disable, ...enable.filter(x => !adsOnly.includes(x))] });
        limitNote = 'Browser membatasi jumlah aturan: perlindungan pelacak belum bisa diaktifkan bersamaan dengan pemblokir iklan.';
      } catch (e2) {
        limitNote = 'Browser menolak mengaktifkan daftar filter: ' + (e2.message || e2);
      }
    }
    if (!creditOk) limitNote = __lg.message();
    await chrome.storage.session.set({ limitNote });

    // 2) situs yang dikecualikan -> izinkan semua permintaan dari situs itu
    const old = await chrome.declarativeNetRequest.getDynamicRules();
    const addRules = S.allowlist.filter(validHost).map((d, i) => ({
      id: i + 1, priority: 100, action: { type: 'allowAllRequests' },
      condition: { requestDomains: [d], resourceTypes: ['main_frame', 'sub_frame'] }
    }));
    await chrome.declarativeNetRequest.updateDynamicRules({ removeRuleIds: old.map(r => r.id), addRules });

    // 3) content script: CSS umum + YouTube
    const excludeMatches = S.allowlist.filter(validHost).flatMap(d => [`*://${d}/*`, `*://*.${d}/*`]);
    const regs = await chrome.scripting.getRegisteredContentScripts();
    if (regs.length) await chrome.scripting.unregisterContentScripts({ ids: regs.map(r => r.id) });
    const list = [];
    if (on && S.cosmetic) {
      list.push({ id: 'generic-css', matches: ['<all_urls>'], excludeMatches, css: ['cosmetic/generic.css'],
        runAt: 'document_start', allFrames: true, persistAcrossSessions: false });
    }
    if (on && S.youtube) {
      list.push({ id: 'yt-main', matches: ['*://*.youtube.com/*'], excludeMatches, js: ['yt-main.js'],
        runAt: 'document_start', world: 'MAIN', allFrames: true, persistAcrossSessions: false });
      list.push({ id: 'yt-skip', matches: ['*://*.youtube.com/*'], excludeMatches, js: ['yt-skip.js'],
        runAt: 'document_idle', allFrames: false, persistAcrossSessions: false });
    }
    if (list.length) await registerSafe(list);

    // 4) ikon & hitungan di ikon
    try { await chrome.declarativeNetRequest.setExtensionActionOptions({ displayActionCountAsBadgeText: on }); } catch (_) {}
    try {
      await chrome.action.setIcon({ path: on ? { 16: 'icons/16.png', 32: 'icons/32.png' } : { 16: 'icons/16-off.png', 32: 'icons/32-off.png' } });
      await chrome.action.setBadgeBackgroundColor({ color: '#059669' });
      if (!on) await chrome.action.setBadgeText({ text: '' });
    } catch (_) {}
  })();
  try { await applying; } finally { applying = null; }
}

chrome.runtime.onInstalled.addListener(() => applyAll());
chrome.runtime.onStartup.addListener(() => applyAll());

// ---------- CSS khusus situs + elemen yang diblok pengguna ----------
async function cssFor(host) {
  host = cleanHost(host);
  const spec = S.cosmetic ? await loadSpecific() : {};
  const sels = new Set();
  const parts = host.split('.');
  for (let i = 0; i < parts.length - 1; i++) {
    const d = parts.slice(i).join('.');
    for (const s of spec[d] || []) sels.add(s);
    for (const s of S.userFilters[d] || []) if (validSelector(s)) sels.add(s);
  }
  return [...sels].map(s => s + '{display:none!important}').join('\n');
}

chrome.webNavigation.onCommitted.addListener(async (d) => {
  try {
    await ready;
    if (!/^https?:/.test(d.url)) return;
    if (!S.enabled || !__lg.okSync()) return;
    const host = new URL(d.url).hostname;
    if (isAllowed(host)) return;
    const css = await cssFor(host);
    if (css) await insertCssSafe({ target: { tabId: d.tabId, frameIds: [d.frameId] }, css });
  } catch (_) { /* tab sudah ditutup, halaman khusus browser, dsb. */ }
});

// ---------- pesan dari popup & pemilih elemen ----------
chrome.runtime.onMessage.addListener((msg, sender, sendResponse) => {
  (async () => {
    if (sender.id !== chrome.runtime.id) throw new Error('ditolak');
    // Perintah pengaturan hanya dari halaman ekstensi (popup); 'addFilter' hanya dari pemilih elemen di tab.
    const fromWebTab = !!sender.tab && /^https?:/i.test(sender.url || sender.tab.url || '');
    if (msg?.type === 'addFilter' ? !fromWebTab : !fromExtensionPage(sender)) throw new Error('ditolak');
    await loadSettings();
    const sr = await secHandle(msg, sender);      // perintah keamanan (security.js)
    if (sr) return sr;
    switch (msg.type) {
      case 'state': {
        const host = msg.url && /^https?:/.test(msg.url) ? cleanHost(new URL(msg.url).hostname) : '';
        let blocked = null;
        if (msg.tabId != null && S.enabled) {
          try { blocked = (await chrome.declarativeNetRequest.getMatchedRules({ tabId: msg.tabId })).rulesMatchedInfo.length; }
          catch (_) { blocked = null; }
        }
        const stats = await (await fetch(chrome.runtime.getURL('rules/stats.json'))).json();
        const parts = host.split('.');
        const mine = [];
        for (let i = 0; i < parts.length - 1; i++) {
          const d = parts.slice(i).join('.');
          for (const s of S.userFilters[d] || []) mine.push({ domain: d, selector: s });
        }
        const { limitNote = '' } = await chrome.storage.session.get('limitNote');
        const active = await chrome.declarativeNetRequest.getEnabledRulesets().catch(() => []);
        return { settings: S, stats, host, allowed: host ? isAllowed(host) : false, blocked, mine, limitNote, active };
      }
      case 'set': {
        if (!SETTING_KEYS.includes(msg.key) || typeof msg.value !== 'boolean') throw new Error('pengaturan tidak dikenal');
        await chrome.storage.local.set({ [msg.key]: msg.value });
        await applyAll();
        return {};
      }
      case 'allow': {
        const host = cleanHost(msg.host);
        if (!validHost(host)) throw new Error('nama situs tidak valid');
        let list = S.allowlist.filter(d => d !== host && !(msg.on === false && host.endsWith('.' + d)));
        if (msg.on) list.push(host);
        await chrome.storage.local.set({ allowlist: [...new Set(list)].sort() });
        await applyAll();
        return {};
      }
      case 'pick': {
        if (!Number.isInteger(msg.tabId)) throw new Error('tab tidak valid');
        await chrome.scripting.executeScript({ target: { tabId: msg.tabId }, files: ['i18n.js', 'lang-en-ov.js', 'picker.js'] });
        return {};
      }
      case 'addFilter': {   // dari pemilih elemen
        // situs diambil dari tab pengirim (bukan dari isi pesan), selector divalidasi
        const host = cleanHost(new URL(sender.tab.url || sender.url).hostname);
        if (!validHost(host) || !validSelector(msg.selector)) throw new Error('elemen tidak valid');
        const uf = { ...S.userFilters };
        uf[host] = [...new Set([...(uf[host] || []), msg.selector])].slice(-MAX_FILTERS_PER_SITE);
        await chrome.storage.local.set({ userFilters: uf });
        if (sender.tab?.id != null) {
          await insertCssSafe({ target: { tabId: sender.tab.id, allFrames: true },
            css: msg.selector + '{display:none!important}' }).catch(() => {});
        }
        return {};
      }
      case 'export': {         // cadangan ke file (popup)
        const { secTrust = [], lang = '' } = await chrome.storage.local.get(['secTrust', 'lang']);
        const data = { app: 'ShieldAll', version: chrome.runtime.getManifest().version, saved: new Date().toISOString(), lang, secTrust };
        for (const k of Object.keys(DEF)) data[k] = S[k];
        return { data };
      }
      case 'import': {         // pulihkan dari file cadangan: hanya nilai yang valid yang dipakai
        const d = msg.data;
        if (!d || typeof d !== 'object' || d.app !== 'ShieldAll') throw new Error('Ini bukan file cadangan ShieldAll.');
        const set = {};
        for (const k of SETTING_KEYS) if (typeof d[k] === 'boolean') set[k] = d[k];
        if (Array.isArray(d.allowlist)) set.allowlist = [...new Set(d.allowlist.map(cleanHost).filter(validHost))].sort().slice(0, 5000);
        if (d.userFilters && typeof d.userFilters === 'object') {
          const uf = {};
          for (const [h, l] of Object.entries(d.userFilters).slice(0, 5000)) {
            const host = cleanHost(h);
            if (!validHost(host) || !Array.isArray(l)) continue;
            const sel = [...new Set(l.filter(x => typeof x === 'string' && validSelector(x)))].slice(-MAX_FILTERS_PER_SITE);
            if (sel.length) uf[host] = sel;
          }
          set.userFilters = uf;
        }
        if (Array.isArray(d.secTrust)) set.secTrust = [...new Set(d.secTrust.map(cleanHost).filter(validHost))].slice(-500);
        if (d.lang === 'id' || d.lang === 'en') set.lang = d.lang;
        await chrome.storage.local.set(set);
        await applyAll();
        return {};
      }
      case 'removeFilter': {
        const uf = { ...S.userFilters };
        uf[msg.domain] = (uf[msg.domain] || []).filter(s => s !== msg.selector);
        if (!uf[msg.domain].length) delete uf[msg.domain];
        await chrome.storage.local.set({ userFilters: uf });
        return {};
      }
      default:
        return { error: 'unknown' };
    }
  })().then(r => sendResponse({ ok: true, ...r }), e => sendResponse({ ok: false, error: String(e.message || e) }));
  return true;
});

// Pengaturan di memori selalu mengikuti yang tersimpan (mis. elemen baru dari pemilih elemen)
let ready = loadSettings();
chrome.storage.onChanged.addListener((ch, area) => { if (area === 'local') ready = loadSettings(); });

// Firefox 115-126: izin akses situs tidak diberikan otomatis -> tampilkan halaman izin sekali setelah dipasang
chrome.runtime.onInstalled.addListener(async () => {
  try {
    const m = chrome.runtime.getManifest();
    const origins = [...new Set([...(m.host_permissions || []), ...(m.content_scripts || []).flatMap(c => c.matches || [])])];
    if (origins.length && !(await chrome.permissions.contains({ origins }))) chrome.tabs.create({ url: chrome.runtime.getURL('izin.html') });
  } catch (_) {}
});

// Credit diubah/disembunyikan di halaman add-on: terapkan ulang (pemblokiran dimatikan)
chrome.storage.onChanged.addListener((ch, area) => { if (area === 'local' && ch[__lg.KEY]) applyAll(); });
