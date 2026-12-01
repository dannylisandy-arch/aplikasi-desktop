/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// Firefox 115-126 (mis. Firefox ESR 115 di Windows 7): izin akses situs untuk ekstensi MV3
// tidak diberikan otomatis. Fungsi ini memeriksa izin & menampilkan pengingat bila belum diberikan.
const PERM = (() => {
  function origins() {
    const m = chrome.runtime.getManifest();
    const set = new Set(m.host_permissions || []);
    for (const cs of m.content_scripts || []) for (const u of cs.matches || []) set.add(u);
    return [...set];
  }
  async function granted() {
    const o = origins();
    if (!o.length || !chrome.permissions?.contains) return true;
    try { return await chrome.permissions.contains({ origins: o }); } catch (_) { return true; }
  }
  // Pengingat di popup
  async function banner() {
    if (await granted()) return;
    const bar = document.createElement('div');
    bar.style.cssText = 'margin:8px 10px 0;padding:9px 11px;border-radius:9px;background:#7c2d12;color:#fff;' +
      'font:600 12.5px/1.4 system-ui,sans-serif;display:flex;gap:8px;align-items:center';
    const t = document.createElement('span');
    t.style.flex = '1';
    t.textContent = 'Izin akses situs belum diberikan, jadi add-on ini belum bisa bekerja.';
    const b = document.createElement('button');
    b.textContent = 'Beri izin';
    b.style.cssText = 'border:0;border-radius:7px;padding:6px 10px;font:700 12px system-ui;cursor:pointer;background:#fff;color:#7c2d12';
    b.onclick = () => { chrome.tabs.create({ url: chrome.runtime.getURL('izin.html') }); window.close(); };
    bar.append(t, b);
    document.body.prepend(bar);
  }
  return { origins, granted, banner };
})();
if (typeof document !== 'undefined' && document.body && !location.pathname.endsWith('izin.html')) PERM.banner();
