/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// ShieldAll - Perlindungan keamanan:
//   1) situs phishing & situs penyebar virus (daftar publik, diperbarui otomatis tiap 12 jam)
//   2) situs palsu yang meniru bank / e-wallet / layanan populer (kIikbca.com, bca-hadiah.xyz, huruf mirip, dll.)
//   3) unduhan program berbahaya (dari situs berbahaya, nama dobel "faktur.pdf.exe", atau tanpa enkripsi)
// Semua pemeriksaan dilakukan di komputer pengguna. Alamat situs yang dibuka TIDAK dikirim ke mana pun.

const SEC_SOURCES = {
  phishing: ['https://curbengh.github.io/phishing-filter/phishing-filter-domains.txt',
    'https://malware-filter.pages.dev/phishing-filter-domains.txt',
    'https://malware-filter.gitlab.io/malware-filter/phishing-filter-domains.txt'],
  malware: ['https://curbengh.github.io/urlhaus-filter/urlhaus-filter-domains.txt',
    'https://malware-filter.pages.dev/urlhaus-filter-domains.txt',
    'https://malware-filter.gitlab.io/malware-filter/urlhaus-filter-domains.txt']
};
const SEC_HOST_RE = /^(?=.{1,253}$)[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?(\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)+$/;
const SEC_KEYS = ['secPhish', 'secLook', 'secDl'];
let SECL = null, secLoading = null;

// ---------------------------------------------------------------- daftar situs berbahaya
function secParse(text) {
  const out = [];
  for (const l of String(text).split('\n')) {
    const s = l.trim().toLowerCase();
    if (s && s[0] !== '#' && SEC_HOST_RE.test(s) && !/^\d+\.\d+\.\d+\.\d+$/.test(s)) out.push(s);
  }
  return out;
}
async function secLoad() {
  if (SECL) return SECL;
  if (!secLoading) {
    secLoading = (async () => {
      const { secLists } = await chrome.storage.local.get('secLists');
      let ph, mw, updated;
      if (secLists && secLists.phishing) {
        ph = secLists.phishing.split('\n'); mw = (secLists.malware || '').split('\n'); updated = secLists.updated;
      } else {   // daftar bawaan paket
        const get = (f) => fetch(chrome.runtime.getURL('security/' + f)).then(r => r.text());
        const [a, b, m] = await Promise.all([get('phishing.txt'), get('malware.txt'), get('meta.json')]);
        ph = secParse(a); mw = secParse(b); updated = JSON.parse(m).phishing_updated;
      }
      SECL = { phishing: new Set(ph.filter(Boolean)), malware: new Set(mw.filter(Boolean)), updated: updated || '' };
      return SECL;
    })().finally(() => { secLoading = null; });
  }
  return secLoading;
}
async function secUpdate(force = false) {
  const { secLists } = await chrome.storage.local.get('secLists');
  if (!force && secLists && secLists.fetched && Date.now() - secLists.fetched < 11 * 3600e3) return { skipped: true };
  const get = async (urls, min) => {
    for (const u of urls) {
      try {
        const r = await fetch(u, { cache: 'no-store', credentials: 'omit', signal: AbortSignal.timeout(30000) });
        if (!r.ok) continue;
        const t = await r.text();
        const list = secParse(t);
        if (list.length >= min) return { list, updated: (t.match(/#\s*Updated:\s*(\S+)/i) || [])[1] || '' };
      } catch (_) {}
    }
    return null;
  };
  const [p, m] = await Promise.all([get(SEC_SOURCES.phishing, 1000), get(SEC_SOURCES.malware, 100)]);
  if (!p && !m) throw new Error('Daftar situs berbahaya tidak bisa diunduh. Cek koneksi internet.');
  const cur = await secLoad();
  const ph = p ? p.list : [...cur.phishing], mw = m ? m.list : [...cur.malware];
  await chrome.storage.local.set({ secLists: { phishing: ph.join('\n'), malware: mw.join('\n'), updated: (p && p.updated) || cur.updated, fetched: Date.now() } });
  SECL = null;
  await secLoad();
  return { phishing: ph.length, malware: mw.length };
}
function secChain(host) {
  const p = host.split('.'), out = [];
  for (let i = 0; i < p.length - 1; i++) out.push(p.slice(i).join('.'));
  return out;
}
async function secListVerdict(host) {
  const s = await secLoad();
  for (const d of secChain(host)) {
    if (s.malware.has(d)) return 'malware';
    if (s.phishing.has(d)) return 'phishing';
  }
  return null;
}

// ---------------------------------------------------------------- situs palsu (mirip merek terkenal)
const SEC_SUFFIX2 = new Set(['co.id', 'go.id', 'ac.id', 'or.id', 'web.id', 'my.id', 'biz.id', 'sch.id', 'net.id', 'mil.id', 'desa.id', 'ponpes.id',
  'co.uk', 'org.uk', 'com.au', 'com.sg', 'com.my', 'co.jp', 'com.br', 'co.in', 'com.ph', 'co.th', 'com.vn', 'com.hk', 'com.tw', 'com.mx', 'com.tr']);
// Layanan hosting/subdomain gratis: tiap subdomain = situs milik orang berbeda
const SEC_HOSTING = new Set(['weebly.com', 'wixsite.com', 'blogspot.com', 'github.io', 'netlify.app', 'vercel.app', 'pages.dev', 'web.app',
  'firebaseapp.com', 'glitch.me', '000webhostapp.com', 'herokuapp.com', 'ngrok-free.app', 'ngrok.io', 'workers.dev', 'square.site',
  'godaddysites.com', 'framer.website', 'webflow.io', 'carrd.co', 'mystrikingly.com', 'wordpress.com', 'jimdosite.com', 'site123.me',
  'r2.dev', 'surge.sh', 'repl.co', 'replit.app', 'onrender.com', 'fly.dev', 'azurewebsites.net', 'appspot.com', 'duckdns.org', 'ddns.net',
  'trycloudflare.com', 'canva.site', 'my.canva.site', 'gitbook.io', 'notion.site', 'temp.domains', 'blogspot.co.id']);
const SEC_SUS_TLD = new Set(['xyz', 'top', 'site', 'online', 'click', 'info', 'live', 'shop', 'icu', 'buzz', 'rest', 'cfd', 'sbs', 'vip', 'cc', 'ws',
  'link', 'club', 'store', 'website', 'space', 'fun', 'monster', 'pw', 'tk', 'ml', 'ga', 'cf', 'gq', 'cyou', 'bond', 'lol', 'today', 'life',
  'work', 'support', 'help', 'my.id', 'biz.id', 'web.id', 'xin', 'mom', 'beauty', 'hair', 'quest', 'autos', 'boats', 'homes', 'skin']);
const SEC_SUS_WORDS = ['login', 'signin', 'logon', 'verif', 'secure', 'update', 'akun', 'account', 'konfirmasi', 'confirm', 'hadiah', 'promo',
  'bonus', 'undian', 'gratis', 'klaim', 'claim', 'reward', 'poin', 'point', 'blokir', 'aktivasi', 'activation', 'reset', 'support', 'helpdesk',
  'layanan', 'pemenang', 'kuis', 'pengaduan', 'refund', 'unlock', 'wallet', 'recovery', 'auth', 'otp', 'token', 'pin', 'limit', 'kartu',
  'card', 'billing', 'payment', 'pembayaran', 'tagihan', 'cashback', 'voucher', 'giveaway', 'event', 'official', 'resmi', 'cs', 'care'];
// Situs asli yang namanya kebetulan mirip merek lain (tidak diperingatkan)
const SEC_SAFE = ['paypay.jp', 'paypay.ne.jp', 'genius.com', 'finance.com', 'cloud.com'];
// [nama, domain resmi, kata kunci]
const SEC_BRANDS = [
  ['BCA', ['bca.co.id', 'klikbca.com', 'bcasyariah.co.id', 'bcadigital.co.id', 'blubybcadigital.id', 'bcafinance.co.id', 'bcainsurance.co.id', 'bcasekuritas.co.id'], ['klikbca', 'bca', 'mybca', 'bcamobile']],
  ['BRI', ['bri.co.id', 'bri.id', 'brisyariah.co.id', 'briins.co.id', 'brilife.co.id', 'bridanareksasekuritas.co.id'], ['bri', 'brimo', 'bankbri']],
  ['Bank Mandiri', ['bankmandiri.co.id', 'mandirisekuritas.co.id', 'mandiri-investasi.co.id', 'mandiriutama.co.id'], ['bankmandiri', 'mandiri', 'livin']],
  ['BNI', ['bni.co.id', 'bnisyariah.co.id', 'bnilife.co.id', 'bnisekuritas.co.id'], ['bni', 'wondr']],
  ['BSI', ['bankbsi.co.id', 'bsi.co.id'], ['bsi', 'bankbsi']],
  ['BTN', ['btn.co.id'], ['btn']],
  ['CIMB Niaga', ['cimbniaga.co.id', 'cimb.com'], ['cimbniaga', 'octo']],
  ['Danamon', ['danamon.co.id'], ['danamon']],
  ['PermataBank', ['permatabank.com', 'permatanet.com'], ['permatabank', 'permata']],
  ['OCBC', ['ocbc.id', 'ocbc.com'], ['ocbc', 'ocbcnisp']],
  ['Jenius', ['jenius.com', 'btpn.com'], ['jenius']],
  ['Bank Jago', ['jago.com', 'bankjago.com'], ['bankjago']],
  ['SeaBank', ['seabank.co.id'], ['seabank']],
  ['DANA', ['dana.id'], ['dana']],
  ['OVO', ['ovo.id'], ['ovo']],
  ['GoPay / Gojek', ['gopay.co.id', 'gojek.com'], ['gopay', 'gojek']],
  ['LinkAja', ['linkaja.id', 'linkaja.com'], ['linkaja']],
  ['Shopee', ['shopee.co.id', 'shopee.com', 'shopeepay.co.id', 'shopee.sg', 'shopee.com.my', 'shopee.ph', 'shopee.vn', 'shopee.co.th', 'shopee.tw', 'shopee.com.br', 'shopee.com.mx'], ['shopee', 'shopeepay']],
  ['Tokopedia', ['tokopedia.com', 'tokopedia.net'], ['tokopedia']],
  ['Bukalapak', ['bukalapak.com'], ['bukalapak']],
  ['Lazada', ['lazada.co.id', 'lazada.com', 'lazada.sg', 'lazada.com.my', 'lazada.com.ph', 'lazada.vn', 'lazada.co.th'], ['lazada']],
  ['Blibli', ['blibli.com'], ['blibli']],
  ['DJP (Pajak)', ['pajak.go.id', 'kemenkeu.go.id'], ['djponline', 'pajak', 'coretax']],
  ['BPJS', ['bpjsketenagakerjaan.go.id', 'bpjs-kesehatan.go.id'], ['bpjs']],
  ['PayPal', ['paypal.com', 'paypal.me', 'paypalobjects.com'], ['paypal']],
  ['Facebook', ['facebook.com', 'fb.com', 'fb.me', 'facebook.net', 'fbcdn.net', 'meta.com'], ['facebook']],
  ['Instagram', ['instagram.com', 'cdninstagram.com'], ['instagram']],
  ['WhatsApp', ['whatsapp.com', 'whatsapp.net', 'wa.me'], ['whatsapp']],
  ['Google', ['google.com', 'google.co.id', 'googleusercontent.com', 'gstatic.com', 'youtube.com', 'gmail.com', 'googleapis.com', 'goo.gl', 'g.co'], ['google', 'gmail']],
  ['Apple', ['apple.com', 'icloud.com'], ['apple', 'icloud', 'appleid']],
  ['Microsoft', ['microsoft.com', 'live.com', 'outlook.com', 'office.com', 'microsoftonline.com', 'office365.com', 'sharepoint.com', 'windows.net', 'msn.com', 'skype.com'], ['microsoft', 'outlook', 'office365', 'microsoftonline']],
  ['Netflix', ['netflix.com'], ['netflix']],
  ['Telegram', ['telegram.org', 't.me', 'telegram.me'], ['telegram']],
  ['Steam', ['steampowered.com', 'steamcommunity.com'], ['steamcommunity', 'steampowered']],
  ['Binance', ['binance.com'], ['binance']]
];
// Huruf yang mirip (Cyrillic/Yunani/dll.) dan angka pengganti huruf
const SEC_CONFUSE = { 'а': 'a', 'е': 'e', 'о': 'o', 'р': 'p', 'с': 'c', 'у': 'y', 'х': 'x', 'і': 'i', 'ј': 'j', 'ԁ': 'd', 'һ': 'h', 'ӏ': 'l',
  'ѕ': 's', 'ԛ': 'q', 'ԝ': 'w', 'ɑ': 'a', 'ο': 'o', 'ρ': 'p', 'α': 'a', 'ε': 'e', 'ι': 'i', 'κ': 'k', 'ν': 'v', 'τ': 't', 'υ': 'u', 'χ': 'x',
  'ı': 'i', 'ł': 'l', 'ɡ': 'g', 'ս': 'u', 'օ': 'o', 'ո': 'n', 'ℓ': 'l', 'к': 'k', 'м': 'm', 'н': 'h', 'т': 't', 'в': 'b', 'ь': 'b', 'г': 'r' };
const SEC_LEET = { '0': 'o', '1': 'l', '3': 'e', '4': 'a', '5': 's', '7': 't', '8': 'b', '@': 'a' };

function secPunyDecode(label) {   // RFC 3492
  const base = 36, tMin = 1, tMax = 26, skew = 38, damp = 700;
  let input = label.slice(4), out = [], n = 128, bias = 72, i = 0;
  const b = input.lastIndexOf('-');
  if (b > 0) { out = [...input.slice(0, b)]; input = input.slice(b + 1); }
  const adapt = (delta, num, first) => {
    delta = first ? Math.floor(delta / damp) : delta >> 1; delta += Math.floor(delta / num);
    let k = 0; for (; delta > ((base - tMin) * tMax) >> 1; k += base) delta = Math.floor(delta / (base - tMin));
    return k + Math.floor((base - tMin + 1) * delta / (delta + skew));
  };
  for (let pos = 0; pos < input.length;) {
    const oldi = i;
    for (let w = 1, k = base; ; k += base) {
      const c = input.charCodeAt(pos++);
      const d = c - 48 < 10 ? c - 22 : c - 65 < 26 ? c - 65 : c - 97 < 26 ? c - 97 : base;
      if (d >= base) throw new Error('punycode');
      i += d * w;
      const t = k <= bias ? tMin : k >= bias + tMax ? tMax : k - bias;
      if (d < t) break;
      w *= base - t;
    }
    bias = adapt(i - oldi, out.length + 1, oldi === 0);
    n += Math.floor(i / (out.length + 1)); i %= out.length + 1;
    out.splice(i++, 0, String.fromCodePoint(n));
  }
  return out.join('');
}
function secUnicode(host) {
  return host.split('.').map(l => { try { return l.startsWith('xn--') ? secPunyDecode(l) : l; } catch (_) { return l; } }).join('.');
}
function secSkel(s, one = 'l') {
  s = s.normalize('NFKD').replace(/[̀-ͯ]/g, '');
  let o = '';
  for (const ch of s) o += SEC_CONFUSE[ch] || (ch === '1' ? one : SEC_LEET[ch]) || ch;
  return o.replace(/rn/g, 'm').replace(/vv/g, 'w');
}
function secLev(a, b) {
  if (Math.abs(a.length - b.length) > 2) return 9;
  const d = Array.from({ length: a.length + 1 }, (_, i) => [i]);
  for (let j = 1; j <= b.length; j++) d[0][j] = j;
  for (let i = 1; i <= a.length; i++) for (let j = 1; j <= b.length; j++) {
    d[i][j] = Math.min(d[i - 1][j] + 1, d[i][j - 1] + 1, d[i - 1][j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1));
    if (i > 1 && j > 1 && a[i - 1] === b[j - 2] && a[i - 2] === b[j - 1]) d[i][j] = Math.min(d[i][j], d[i - 2][j - 2] + 1);  // huruf tertukar
  }
  return d[a.length][b.length];
}
function secSite(host) {
  const p = host.split('.');
  let n = SEC_SUFFIX2.has(p.slice(-2).join('.')) ? 3 : 2;
  if (p.length > n && SEC_HOSTING.has(p.slice(-n).join('.'))) n += 1;
  return p.slice(-n).join('.');
}
const secIsUnder = (host, d) => host === d || host.endsWith('.' + d);

// Mengembalikan { brand, why, official } bila host meniru merek terkenal, atau null
function secLookalike(host) {
  host = String(host || '').toLowerCase().replace(/\.$/, '');
  if (!host.includes('.') || /^\d+\.\d+\.\d+\.\d+$/.test(host)) return null;
  for (const [, off] of SEC_BRANDS) if (off.some(d => secIsUnder(host, d))) return null;   // situs resmi
  if (SEC_SAFE.some(d => secIsUnder(host, d))) return null;
  const uni = secUnicode(host), puny = uni !== host;
  const site = secSite(host), siteU = secUnicode(site);
  const label = siteU.split('.')[0];
  const suffix = site.slice(site.indexOf('.') + 1);
  const tld = suffix.split('.').pop();
  const onHosting = site.split('.').length > 2 && SEC_HOSTING.has(suffix);          // subdomain di hosting gratis
  const susTld = SEC_SUS_TLD.has(suffix) || SEC_SUS_TLD.has(tld) || onHosting;
  const lowerU = uni.toLowerCase();
  const tokens = lowerU.split(/[.\-_]+/).filter(Boolean);
  const susWord = tokens.some(t => SEC_SUS_WORDS.some(w => t === w || (w.length >= 4 && t.includes(w))));
  const skels = [secSkel(label, 'l'), secSkel(label, 'i')];
  for (const [brand, off, keys] of SEC_BRANDS) {
    const why = (w) => ({ brand, why: w, official: off.slice(0, 3) });
    // 1) alamat resmi dipakai sebagai awalan domain lain: klikbca.com.login-aman.top, bca.co.id-verifikasi.xyz
    for (const d of off) if (lowerU.startsWith(d + '.') || lowerU.startsWith(d + '-') || lowerU.includes('.' + d + '.') || lowerU.includes('.' + d + '-')) return why('menyamar');
    // 2) huruf mirip (punycode / Cyrillic) yang dibaca seperti nama merek
    if (puny && (keys.includes(skels[0]) || keys.includes(skels[1]) || off.some(d => d.split('.')[0] === skels[0]))) return why('huruf');
    // 3) salah ketik / angka pengganti huruf: kIikbca, kl1kbca, tokopedla, paypa1
    for (const k of keys) {
      if (k.length < 6) continue;
      if (label !== k && (skels[0] === k || skels[1] === k)) return why('ejaan');
      // salah ketik: huruf pertama sama & panjang wajar (mencegah genius.com ~ jenius, finance.com ~ binance)
      const same = (x, y) => x === y || (/[il1|]/.test(x) && /[il1|]/.test(y));      // i, l, 1 tampak sama
      if (label.length < 6 || !same(label[0], k[0])) continue;
      const dist = secLev(label, k);
      if (dist > 0 && dist <= (k.length >= 9 ? 2 : 1)) return why('ejaan');
    }
    // 4) nama merek dicatut + kata pancingan / domain murah: bca-hadiah.xyz, promo-shopee.online
    const hasKey = tokens.some(t => keys.includes(secSkel(t)) || keys.some(k => k.length >= 6 && t !== k && (t.startsWith(k) || t.endsWith(k))));
    if (hasKey && (susWord || susTld)) return why('dicatut');
  }
  return null;
}

// ---------------------------------------------------------------- pengaturan & pengecualian
async function secSettings() {
  const s = await chrome.storage.local.get(SEC_KEYS);
  const o = {};
  for (const k of SEC_KEYS) o[k] = s[k] !== false;
  return o;
}
async function secTrusted(host) {
  const [{ secTrust = [] }, { secPass = [] }] = await Promise.all([chrome.storage.local.get('secTrust'), chrome.storage.session.get('secPass')]);
  return secTrust.some(d => secIsUnder(host, d)) || secPass.includes(host);
}
async function secCount() {
  const { secBlocked = 0 } = await chrome.storage.local.get('secBlocked');
  await chrome.storage.local.set({ secBlocked: secBlocked + 1 });
}
async function secVerdict(host, st) {
  st = st || await secSettings();
  if (await secTrusted(host)) return null;
  if (st.secPhish) { const v = await secListVerdict(host); if (v) return { r: v }; }
  if (st.secLook) { const l = secLookalike(host); if (l) return { r: 'lookalike', b: l.brand, w: l.why, o: l.official }; }
  return null;
}

// ---------------------------------------------------------------- blokir saat membuka situs
const secRecent = new Map();   // tabId -> url terakhir yang dialihkan (cegah dobel)
async function secCheckNav(d) {
  try {
    if (d.frameId !== 0 || !/^https?:/i.test(d.url)) return;
    if (typeof __lg !== 'undefined' && !__lg.okSync()) return;     // credit diubah: fitur berhenti
    const host = new URL(d.url).hostname.toLowerCase();
    const v = await secVerdict(host);
    if (!v) return;
    if (secRecent.get(d.tabId) === d.url) return;
    secRecent.set(d.tabId, d.url);
    setTimeout(() => secRecent.delete(d.tabId), 3000);
    const q = new URLSearchParams({ u: d.url, r: v.r });
    if (v.b) { q.set('b', v.b); q.set('w', v.w); q.set('o', v.o.join(',')); }
    await chrome.tabs.update(d.tabId, { url: chrome.runtime.getURL('blocked.html') + '?' + q });
    secCount();
  } catch (_) { /* tab sudah ditutup, dsb. */ }
}
chrome.webNavigation.onBeforeNavigate.addListener(secCheckNav);
chrome.webNavigation.onCommitted.addListener(secCheckNav);    // pengalihan (redirect) ke situs berbahaya

// ---------------------------------------------------------------- unduhan berbahaya
const SEC_RISKY = /\.(exe|msi|msix|appx|bat|cmd|com|scr|pif|cpl|hta|js|jse|vbs|vbe|wsf|ps1|jar|lnk|reg|apk|xapk|dmg|pkg)$/i;
const SEC_DOUBLE = /\.(pdf|docx?|xlsx?|pptx?|txt|rtf|jpe?g|png|gif|bmp|mp4|mkv|mp3|zip|rar|7z|csv|html?)\.(exe|scr|bat|cmd|com|pif|js|jse|vbs|vbe|hta|lnk|msi|cpl|wsf|ps1|jar|apk)$/i;
const secDlSeen = new Set();
async function secCheckDownload(item, name) {
  try {
    if (secDlSeen.has(item.id) || item.byExtensionId === chrome.runtime.id) return;
    const st = await secSettings();
    if (!st.secDl) return;
    if (typeof __lg !== 'undefined' && !__lg.okSync()) return;
    const src = item.finalUrl || item.url || '';
    let host = '', ref = '';
    try { host = new URL(src).hostname.toLowerCase(); } catch (_) {}
    try { ref = new URL(item.referrer || '').hostname.toLowerCase(); } catch (_) {}
    if (!name) { try { name = decodeURIComponent(new URL(src).pathname.split('/').pop() || ''); } catch (_) { name = ''; } }
    name = String(name).split(/[\\/]/).pop();
    if (!name || !(SEC_RISKY.test(name) || SEC_DOUBLE.test(name))) return;
    const why = [];
    if (SEC_DOUBLE.test(name)) why.push('dobel');
    for (const h of [host, ref].filter(Boolean)) {
      if (await secTrusted(h)) continue;
      const lv = await secListVerdict(h);
      if (lv) { why.push(lv); break; }
      if (secLookalike(h)) { why.push('palsu'); break; }
    }
    if (/^http:/i.test(src)) why.push('http');
    if (!why.length) return;
    secDlSeen.add(item.id);
    const bad = why.some(w => w === 'phishing' || w === 'malware' || w === 'dobel');
    if (bad) await chrome.downloads.cancel(item.id).catch(() => {});      // sumber berbahaya / nama menipu: batalkan dulu
    else await chrome.downloads.pause(item.id).catch(() => {});           // tanpa enkripsi: jeda & tanya
    const q = new URLSearchParams({ mode: 'dl', id: String(item.id), n: name, h: host || ref, why: why.join(','), c: bad ? '1' : '0' });
    await chrome.tabs.create({ url: chrome.runtime.getURL('blocked.html') + '?' + q });
    secCount();
  } catch (_) {}
}
if (chrome.downloads && chrome.downloads.onCreated) {
  chrome.downloads.onCreated.addListener((item) => secCheckDownload(item, item.filename));
  chrome.downloads.onChanged.addListener(async (d) => {          // nama file sering baru diketahui belakangan
    if (!d.filename || !d.filename.current) return;
    const [item] = await chrome.downloads.search({ id: d.id }).catch(() => []);
    if (item && item.state === 'in_progress') secCheckDownload(item, d.filename.current);
  });
}

// ---------------------------------------------------------------- pembaruan otomatis tiap 12 jam
if (chrome.alarms) {
  chrome.alarms.onAlarm.addListener((a) => { if (a.name === 'secUpdate') secUpdate().catch(() => {}); });
  const plan = () => { chrome.alarms.create('secUpdate', { delayInMinutes: 1, periodInMinutes: 720 }); };
  chrome.runtime.onInstalled.addListener(plan);
  chrome.runtime.onStartup.addListener(plan);
}

// ---------------------------------------------------------------- perintah dari popup & halaman peringatan
// Dipanggil dari background.js (pengirim sudah diperiksa: hanya halaman ShieldAll sendiri).
async function secHandle(msg, sender) {
  switch (msg.type) {
    case 'secState': {
      const s = await secLoad();
      const { secBlocked = 0, secTrust = [], secLists } = await chrome.storage.local.get(['secBlocked', 'secTrust', 'secLists']);
      let site = null;
      if (msg.url && /^https?:/i.test(msg.url)) {
        const host = new URL(msg.url).hostname.toLowerCase();
        site = { host, trusted: secTrust.some(d => secIsUnder(host, d)), list: await secListVerdict(host), look: !!secLookalike(host) };
      }
      return { sec: { ...(await secSettings()), phishing: s.phishing.size, malware: s.malware.size, updated: s.updated,
        fetched: secLists && secLists.fetched || 0, blocked: secBlocked, trust: secTrust, site } };
    }
    case 'secUpdateNow':
      return { result: await secUpdate(true) };
    case 'secContinue': {      // "tetap buka" dari halaman peringatan (sekali, sampai browser ditutup)
      const u = new URL(String(msg.url || ''));
      if (!/^https?:$/.test(u.protocol)) throw new Error('alamat tidak valid');
      const { secPass = [] } = await chrome.storage.session.get('secPass');
      await chrome.storage.session.set({ secPass: [...new Set([...secPass, u.hostname.toLowerCase()])].slice(-200) });
      if (sender.tab && sender.tab.id != null) await chrome.tabs.update(sender.tab.id, { url: u.href });
      return {};
    }
    case 'secTrust': {         // "selalu percaya situs ini" / hapus dari daftar percaya
      const host = String(msg.host || '').toLowerCase();
      if (!SEC_HOST_RE.test(host)) throw new Error('nama situs tidak valid');
      const { secTrust = [] } = await chrome.storage.local.get('secTrust');
      const list = msg.on === false ? secTrust.filter(d => d !== host) : [...new Set([...secTrust, host])];
      await chrome.storage.local.set({ secTrust: list.slice(-500) });
      if (msg.open && sender.tab && sender.tab.id != null && /^https?:/i.test(msg.open)) await chrome.tabs.update(sender.tab.id, { url: msg.open });
      return {};
    }
    case 'secDl': {            // tombol di halaman peringatan unduhan
      const id = Number(msg.id);
      if (!Number.isInteger(id)) throw new Error('unduhan tidak valid');
      if (msg.act === 'resume') {
        const [it] = await chrome.downloads.search({ id }).catch(() => []);
        if (it && it.state === 'interrupted' && it.canResume !== true) {      // sudah dibatalkan: unduh ulang
          await chrome.downloads.download({ url: it.finalUrl || it.url });
        } else await chrome.downloads.resume(id).catch(() => chrome.downloads.download({ url: it ? (it.finalUrl || it.url) : '' }));
      } else {
        await chrome.downloads.cancel(id).catch(() => {});
        await chrome.downloads.removeFile(id).catch(() => {});
        await chrome.downloads.erase({ id }).catch(() => {});
      }
      return {};
    }
  }
  return null;
}
