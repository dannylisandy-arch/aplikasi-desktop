/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// ShieldAll - YouTube (berjalan di halaman): buang data iklan dari respons pemutar sebelum dipakai YouTube.
// Browser lama (Chrome < 111 / Firefox < 128) mengabaikan pengaturan "MAIN world", sehingga skrip ini
// berjalan di dunia ekstensi dan tidak bisa membaca halaman. Bila begitu, sisipkan dirinya ke halaman.
if (globalThis.chrome?.runtime?.id) {
  const s = document.createElement('script');
  s.src = chrome.runtime.getURL('yt-main.js');
  s.onload = () => s.remove();
  (document.head || document.documentElement).appendChild(s);
} else
(() => {
  if (window.__tanpaIklanYT) return;
  window.__tanpaIklanYT = true;
  const KEYS = ['adPlacements', 'adSlots', 'playerAds', 'adBreakHeartbeatParams'];
  function prune(o) {
    try {
      if (!o || typeof o !== 'object') return o;
      for (const k of KEYS) if (k in o) delete o[k];
      if (o.playerResponse && typeof o.playerResponse === 'object') prune(o.playerResponse);
      if (Array.isArray(o)) for (const x of o) if (x && typeof x === 'object' && x.playerResponse) prune(x.playerResponse);
    } catch (_) {}
    return o;
  }
  // 1) JSON.parse
  const parse = JSON.parse;
  JSON.parse = function () { return prune(parse.apply(this, arguments)); };
  // 2) fetch ke API pemutar
  const origFetch = window.fetch;
  window.fetch = async function (...args) {
    const res = await origFetch.apply(this, args);
    try {
      const u = (args[0] && args[0].url) || String(args[0] || '');
      if (/\/youtubei\/v1\/(player|next)/.test(u) && res.ok) {
        const txt = await res.clone().text();
        const data = prune(parse(txt));
        return new Response(JSON.stringify(data), { status: res.status, statusText: res.statusText, headers: res.headers });
      }
    } catch (_) {}
    return res;
  };
  // 3) data awal halaman
  let initial;
  try {
    Object.defineProperty(window, 'ytInitialPlayerResponse', {
      configurable: true, get() { return initial; }, set(v) { initial = prune(v); }
    });
  } catch (_) {}
})();
