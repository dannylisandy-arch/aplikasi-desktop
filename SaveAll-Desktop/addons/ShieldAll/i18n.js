/*! Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// Pilihan bahasa tampilan (Indonesia / English). Teks asli ditulis dalam bahasa Indonesia;
// bila bahasa Inggris dipilih, teks yang tampil diterjemahkan memakai kamus __EN (persis) dan __ENRX (pola).
// Hanya mengganti teks yang terlihat; tidak pernah menyentuh tulisan credit "Credit to Danny Lisandy".
(function (g) {
  if (g.__i18n) return;
  var api = typeof chrome !== 'undefined' && chrome.storage ? chrome : (typeof browser !== 'undefined' ? browser : null);
  var lang = 'id';
  var listeners = [];
  var roots = [];
  var ATTRS = ['title', 'placeholder', 'aria-label', 'alt'];
  var src = new WeakMap();      // node/elemen -> teks asli (Indonesia)
  var shown = new WeakMap();    // node/elemen -> teks yang terakhir kami tampilkan

  function defLang() {
    var n = (g.navigator && (g.navigator.language || '')) || '';
    return /^(id|ms)\b/i.test(n) ? 'id' : 'en';
  }
  function tr(s) {
    if (lang !== 'en' || s == null) return s;
    s = String(s);
    var core = s.trim().replace(/\s+/g, ' ');
    if (!core) return s;
    var lead = s.match(/^\s*/)[0], trail = s.match(/\s*$/)[0];
    var d = g.__EN || {}, out = Object.prototype.hasOwnProperty.call(d, core) ? d[core] : null;
    if (out == null) {
      var rx = g.__ENRX || [];
      for (var i = 0; i < rx.length; i++) {
        if (rx[i][0].test(core)) {
          out = core.replace(rx[i][0], function () {
            var a = arguments, rep = rx[i][1];
            if (typeof rep === 'function') return rep.apply(null, a);
            return rep.replace(/\$(\d)/g, function (_, k) { return tr(a[+k] == null ? '' : a[+k]); });
          });
          break;
        }
      }
    }
    return out == null ? s : lead + out + trail;
  }
  function skip(el) {
    for (var e = el; e && e.nodeType === 1; e = e.parentElement) {
      if (/^(SCRIPT|STYLE|TEXTAREA|CODE)$/.test(e.tagName) || (e.classList && (e.classList.contains('credit') || e.classList.contains('no-tr')))) return true;
      if (e.isContentEditable) return true;
    }
    return false;
  }
  function doText(n) {
    var v = n.nodeValue;
    if (!v || !v.trim()) return;
    if (!src.has(n) || shown.get(n) !== v) src.set(n, v);          // teks baru dari kode halaman
    var want = lang === 'en' ? tr(src.get(n)) : src.get(n);
    shown.set(n, want);
    if (v !== want) n.nodeValue = want;
  }
  function doAttrs(el) {
    for (var i = 0; i < ATTRS.length; i++) {
      var a = ATTRS[i];
      if (!el.hasAttribute || !el.hasAttribute(a)) continue;
      var v = el.getAttribute(a), key = el;
      var m = src.get(key) || {}, s = shown.get(key) || {};
      if (m[a] == null || s[a] !== v) m[a] = v;
      var want = lang === 'en' ? tr(m[a]) : m[a];
      s[a] = want; src.set(key, m); shown.set(key, s);
      if (v !== want) el.setAttribute(a, want);
    }
  }
  function walk(node) {
    if (!node) return;
    if (node.nodeType === 3) { if (!skip(node.parentElement)) doText(node); return; }
    if (node.nodeType !== 1 && node.nodeType !== 11 && node.nodeType !== 9) return;
    if (node.nodeType === 1) { if (skip(node)) return; doAttrs(node); }
    var kids = node.childNodes;
    for (var i = 0; i < kids.length; i++) walk(kids[i]);
  }
  function observe(root) {
    if (!root || roots.indexOf(root) >= 0) return;
    roots.push(root);
    walk(root);
    new MutationObserver(function (list) {
      for (var i = 0; i < list.length; i++) {
        var m = list[i];
        if (m.type === 'characterData') { if (!skip(m.target.parentElement)) doText(m.target); }
        else if (m.type === 'attributes') { if (!skip(m.target)) doAttrs(m.target); }
        else for (var k = 0; k < m.addedNodes.length; k++) walk(m.addedNodes[k]);
      }
    }).observe(root, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ATTRS });
  }
  // Tombol pilihan bahasa: <span class="lang-sw"><button data-l="id">ID</button><button data-l="en">EN</button></span>
  function switches() {
    if (!g.document || !g.document.querySelectorAll) return;
    var bs = g.document.querySelectorAll('.lang-sw button[data-l]');
    for (var i = 0; i < bs.length; i++) {
      var b = bs[i];
      if (!b.__lsw) { b.__lsw = 1; b.addEventListener('click', (function (l) { return function () { setLang(l, true); }; })(b.getAttribute('data-l'))); }
      b.classList.toggle('on', b.getAttribute('data-l') === lang);
    }
  }
  function apply() {
    if (g.document && g.document.documentElement) g.document.documentElement.lang = lang;
    switches();
    for (var i = 0; i < roots.length; i++) walk(roots[i]);
    for (var k = 0; k < listeners.length; k++) { try { listeners[k](lang); } catch (_) {} }
  }
  function setLang(l, save) {
    l = l === 'en' ? 'en' : 'id';
    var changed = l !== lang;
    lang = l;
    if (save && api) try { api.storage.local.set({ lang: l }); } catch (_) {}
    if (changed) apply();
  }
  var ready = new Promise(function (res) {
    if (!api) { lang = defLang(); return res(lang); }
    try {
      Promise.resolve(api.storage.local.get('lang')).then(function (r) {
        setLang(r && r.lang ? r.lang : defLang());
        res(lang);
      }, function () { res(lang); });
      api.storage.onChanged.addListener(function (ch, area) { if (area === 'local' && ch.lang) setLang(ch.lang.newValue); });
    } catch (_) { res(lang); }
  });

  // Dialog bawaan ikut diterjemahkan
  if (g.alert) { var a0 = g.alert, c0 = g.confirm; g.alert = function (m) { return a0.call(g, tr(m)); }; g.confirm = function (m) { return c0.call(g, tr(m)); }; }

  g.__i18n = { t: tr, lang: function () { return lang; }, set: function (l) { setLang(l, true); }, ready: ready,
    observe: observe, onChange: function (f) { listeners.push(f); } };
  // Halaman add-on sendiri diterjemahkan otomatis; di halaman web (skrip konten) hanya elemen GrabAll yang didaftarkan lewat observe()
  var own = /^(chrome|moz)-extension:$/.test((g.location && g.location.protocol) || '');
  if (own && g.document && g.document.documentElement && !/background/i.test((g.location && g.location.pathname) || '')) {
    var start = function () { ready.then(function () { switches(); observe(g.document.documentElement); }); };
    if (g.document.readyState === 'loading') g.document.addEventListener('DOMContentLoaded', start); else start();
  }
})(globalThis);
