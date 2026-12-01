/*! Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// Pemeriksa credit. Bila tulisan "Credit to Danny Lisandy" diubah, dihapus, atau disembunyikan,
// add-on menampilkan peringatan dan fitur utamanya berhenti sampai dipasang ulang dari paket asli.
(function (g) {
  if (g.__lg) return;
  var NAME = 'Danny Lisandy';
  var CREDIT = 'Credit to ' + NAME;
  var KEY = '__gl';
  var api = typeof chrome !== 'undefined' ? chrome : (typeof browser !== 'undefined' ? browser : null);
  var APP = (api && api.runtime && api.runtime.getManifest().short_name) || 'Add-on';

  function norm(t) { return String(t || '').replace(/<[^>]*>/g, ' ').replace(/&nbsp;|&#160;/g, ' ').replace(/\s+/g, ' '); }
  function hasCredit(t) { return norm(t).indexOf(CREDIT) >= 0; }
  function message() {
    return 'Credit pada ' + APP + ' telah diubah atau disembunyikan, jadi ' + APP +
      ' dinonaktifkan. Pasang ulang dari paket asli. ' + CREDIT + '.';
  }

  // ---------- di halaman add-on (popup, manajer, halaman izin) ----------
  function visible(el) {
    if (!el || !el.isConnected) return false;
    var r = el.getBoundingClientRect();
    if (r.width < 60 || r.height < 8 || r.right < 0 || r.bottom < 0) return false;
    if (r.left > (g.innerWidth || 9999)) return false;
    for (var e = el; e && e.nodeType === 1; e = e.parentElement) {
      var s = g.getComputedStyle(e);
      if (s.display === 'none' || s.visibility === 'hidden' || Number(s.opacity) < 0.5) return false;
      if (s.clipPath && s.clipPath !== 'none') return false;
    }
    var fs = parseFloat(g.getComputedStyle(el).fontSize) || 0;
    return fs >= 9;
  }
  function lockPage() {
    if (document.getElementById('__gl_lock')) return;
    var d = document.createElement('div');
    d.id = '__gl_lock';
    d.setAttribute('style', 'position:fixed;inset:0;z-index:2147483647;display:flex;align-items:center;justify-content:center;' +
      'padding:24px;background:#111827;color:#fff;font:600 14px/1.5 system-ui,sans-serif;text-align:center');
    d.textContent = '⚠ ' + message();
    (document.body || document.documentElement).appendChild(d);
    try { api.storage.local.set({ __gl: Date.now() }); } catch (_) {}
  }
  function checkPage() {
    var els = document.querySelectorAll('.credit');
    var ok = false;
    for (var i = 0; i < els.length; i++) if (hasCredit(els[i].textContent) && visible(els[i])) { ok = true; break; }
    if (!ok) lockPage();
    else { var l = document.getElementById('__gl_lock'); if (!l) try { api.storage.local.remove(KEY); } catch (_) {} }
    return ok;
  }
  function watchPage() {
    var run = function () { setTimeout(checkPage, 300); setTimeout(checkPage, 1500); setInterval(checkPage, 4000); };
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', run); else run();
  }

  // ---------- di background: periksa file halaman & data add-on ----------
  var verified = null, lastOk = true;
  function verifyFiles(files) {
    if (verified) return verified;
    verified = (async function () {
      try {
        if (api.runtime.getManifest().author !== NAME) return false;
        for (var i = 0; i < files.length; i++) {
          var t = await (await fetch(api.runtime.getURL(files[i]))).text();
          if (!hasCredit(t) || !/<script[^>]+src=["']?guard\.js/.test(t)) return false;
        }
        return true;
      } catch (_) { return false; }
    })();
    return verified;
  }
  async function ok(files) {
    var good = await verifyFiles(files);
    var st = {};
    try { st = await api.storage.local.get(KEY); } catch (_) {}
    lastOk = good && !st[KEY];
    return lastOk;
  }

  g.__lg = { NAME: NAME, CREDIT: CREDIT, ok: ok, okSync: function () { return lastOk; }, message: message, watchPage: watchPage, KEY: KEY };
  var isBg = typeof document === 'undefined' || /background/i.test((g.location && g.location.pathname) || '');
  if (!isBg && document.querySelector) watchPage();
})(globalThis);
