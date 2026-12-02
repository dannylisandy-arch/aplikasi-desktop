/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// ShieldAll popup
const VERSION = chrome.runtime.getManifest().version;
// HP (Firefox Android / layar sentuh): popup mengikuti lebar layar
if (/Android|Mobile/i.test(navigator.userAgent) || matchMedia('(pointer: coarse)').matches) document.documentElement.classList.add('m');
const $ = (id) => document.getElementById(id);
const send = (msg) => chrome.runtime.sendMessage(msg);
const esc = (s) => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const isEn = () => !!(window.__i18n && __i18n.lang() === 'en');
const num = (n) => Number(n || 0).toLocaleString(isEn() ? 'en-US' : 'id-ID');

const CHANGELOG = [
  {
    v: '1.5.4', d: '2026-12-02', items: [
      "Baru: cadangan pengaturan. Di ⚙ Pengaturan ada tombol \"Ekspor ke file\" dan \"Impor dari file\" untuk menyimpan dan memulihkan pengaturan, situs yang dikecualikan, elemen yang disembunyikan dan situs yang dipercaya.",
      "File cadangan disimpan ke folder Downloads. Saat impor, hanya isi yang valid yang dipakai."
    ]
  },
  {
    v: '1.5.3', d: '2026-10-31', items: [
      'Chrome Web Store: kalimat "Credit to Danny Lisandy." dihapus dari ringkasan di paket toko (dianggap kata kunci berlebihan oleh toko). Credit tetap tampil di popup, LICENSE dan README.',
      'Deskripsi toko (store/CHROME-WEB-STORE.txt) diperbarui: memakai "Pengembang: Danny Lisandy." dan petunjuk upload ulang.',
      'Fitur dan perlindungan tidak berubah.'
    ]
  },
  {
    v: '1.5.2', d: '2026-10-30', items: [
      'Tampilan: keterangan "Situs palsu bank & e-wallet" kini tanpa daftar nama merek (aturan Chrome Web Store tentang kata kunci berlebihan). Perlindungannya tidak berubah.',
      'Deskripsi toko, screenshot dan gambar promo diperbarui tanpa deretan nama merek.'
    ]
  },
  {
    v: '1.5.1', d: '2026-10-29', items: [
      'Perbaikan untuk addons.mozilla.org: daftar di popup (changelog, elemen yang disembunyikan, situs dikecualikan, situs dipercaya) kini dibuat tanpa innerHTML, sehingga peringatan "Unsafe assignment to innerHTML" hilang.',
      'Keamanan: nama situs & elemen tampil sebagai teks biasa, tidak pernah ditafsirkan sebagai kode HTML.'
    ]
  },
  {
    v: '1.5.0', d: '2026-10-29', items: [
      'Ganti nama: TanpaIklan kini bernama ShieldAll, karena perlindungannya kini lebih dari iklan (pelacak, phishing, situs palsu, virus & unduhan berbahaya). Pengaturan dan folder pasang tetap sama.',
      'Baru: pilihan bahasa tampilan Indonesia / Inggris. Klik ID atau EN di bagian atas popup; halaman peringatan situs berbahaya dan pemilih elemen ikut berganti.',
      'Bahasa awal mengikuti bahasa browser (Indonesia untuk browser berbahasa Indonesia, selain itu Inggris). Nama add-on di halaman ekstensi & toko juga mengikuti bahasa browser.',
      'Keamanan: penerjemah hanya mengganti teks di bagian ShieldAll sendiri, tidak pernah mengubah halaman web yang Anda buka, dan tidak menyentuh tulisan credit.'
    ]
  },
  {
    v: '1.4.2', d: '2026-10-28', items: [
      'Paket khusus Chrome Web Store: ShieldAll-chromestore-v1.4.2.zip (manifest.json langsung di dalam ZIP, kode terbaca sesuai aturan toko). ZIP utama tidak bisa diupload ke toko karena berisi versi Chrome dan Firefox sekaligus.',
      'Folder store/: 4 screenshot 1280x800, kebijakan privasi (privacy.html), dan CHROME-WEB-STORE.txt berisi semua isian formulir toko (deskripsi, kategori, alasan tiap izin, jawaban privasi).'
    ]
  },
  {
    v: '1.4.1', d: '2026-10-28', items: [
      'Baru: PASANG.bat, pemasang sekali klik untuk Chrome, Opera, Opera GX, Edge, Brave dan Vivaldi. Menyalin add-on ke folder tetap (%LOCALAPPDATA%\\Ekstensi\\TanpaIklan), mencari browser yang terpasang, membuka halaman ekstensinya, dan menyalin lokasi folder ke clipboard; tinggal "Load unpacked" lalu Ctrl+V sekali.',
      'Versi baru cukup jalankan PASANG.bat lagi lalu klik reload. HAPUS.bat untuk menghapus folder add-on.',
      'Keamanan: pemasang tidak butuh hak admin, tidak mengunduh apa pun, hanya menulis ke folder Ekstensi miliknya sendiri; HAPUS.bat hanya menghapus folder yang berisi add-on ini.'
    ]
  },
  {
    v: '1.4.0', d: '2026-10-28', items: [
      'Baru: Keamanan. Blokir situs penipuan (phishing) dan situs penyebar virus memakai daftar publik (OpenPhish, PhishTank, URLhaus) berisi lebih dari 27 ribu situs, diperbarui otomatis tiap 12 jam.',
      'Baru: Deteksi situs palsu yang meniru bank & e-wallet (BCA, BRI, Mandiri, BNI, BSI, DANA, OVO, GoPay, Shopee, Tokopedia, dll.) dan layanan populer: salah ketik (kIikbca.com), huruf asing yang mirip, alamat resmi dipakai sebagai awalan (klikbca.com.login-aman.top), atau nama merek + kata pancingan (bca-hadiah.xyz).',
      'Baru: Periksa unduhan program (exe, msi, apk, dll.): file bernama dobel (faktur.pdf.exe) atau dari situs berbahaya dibatalkan; program yang diunduh tanpa enkripsi (http) dijeda dan ditanyakan dulu.',
      'Halaman peringatan berbahasa Indonesia dengan tombol "Kembali ke tempat aman"; ada pilihan "tetap buka" (sekali) dan "selalu percaya situs ini" untuk situs resmi yang terdeteksi keliru. Daftar situs yang dipercaya bisa dihapus di Pengaturan.',
      'Popup: kartu "Keamanan" (sakelar tiap fitur, jumlah situs dalam daftar, jumlah pemblokiran, tombol "Perbarui sekarang") dan status keamanan situs yang sedang dibuka.',
      'Privasi: pemeriksaan dilakukan di komputer/HP Anda; alamat situs yang dibuka tidak dikirim ke mana pun.',
      'Izin baru: "alarms" (pembaruan daftar tiap 12 jam) dan "downloads" (memeriksa unduhan). Di Firefox Android pemeriksaan unduhan tidak tersedia; perlindungan situs tetap jalan.',
      'Keamanan: perintah keamanan hanya diterima dari halaman ShieldAll sendiri; alamat & nama situs divalidasi; "tetap buka" hanya untuk alamat http/https.'
    ]
  },
  {
    v: '1.3.0', d: '2026-10-28', items: [
      'Bisa dipakai di HP Android lewat Firefox untuk Android (versi 120 ke atas). Paket Firefox kini ditandai cocok untuk Firefox Android; saat upload ke AMO centang juga "Firefox for Android".',
      'Tampilan popup menyesuaikan lebar layar HP, dengan tombol dan sakelar yang lebih besar untuk jari.',
      'Pemilih elemen bisa dipakai dengan ketuk di layar sentuh: ketuk bagian yang mengganggu (ketuk lagi untuk ganti), lalu "Sembunyikan". Bilahnya melebar dan pindah baris di layar kecil.',
      'Iklan YouTube versi HP (m.youtube.com) ikut dibuang/dilewati.',
      'Keamanan: tidak ada izin atau perintah baru; semua validasi sebelumnya tetap berlaku.'
    ]
  },
  {
    v: '1.2.0', d: '2026-10-28', items: [
      'Perlindungan credit: bila tulisan "Credit to Danny Lisandy" diubah, dihapus, atau disembunyikan (termasuk lewat CSS), ShieldAll menampilkan peringatan dan pemblokiran iklan dimatikan sampai dipasang ulang dari paket asli.',
      'Versi Chrome/Opera (folder "extension"): kode dikecilkan dan diacak, dan nama pembuat di pemeriksa credit disandikan, sehingga cari-ganti nama di semua file tidak lolos. Versi Firefox tetap kode terbaca (aturan Mozilla) dan dilindungi tanda tangan Mozilla.',
      'Credit ditambahkan di lebih banyak tempat: keterangan hak cipta di setiap file kode, file LICENSE.txt, toolbar pemilih elemen.',
      'Daftar filter kini dinyalakan oleh background setelah pemeriksaan credit (tidak lagi otomatis dari manifest).'
    ]
  },
  {
    v: '1.1.3', d: '2026-10-28', items: [
      'Perbaikan susunan ZIP: ZIP langsung berisi folder "ShieldAll" (tanpa folder berversi tambahan). Hasil ekstrak: ShieldAll-v1.1.3 > ShieldAll > isi paket.'
    ]
  },
  {
    v: '1.1.2', d: '2026-10-28', items: [
      'Susunan ZIP baru: folder "ShieldAll" berisi seluruh paket. Folder "ShieldAll" tinggal disalin dan DITIMPA ke tempat yang sama setiap ada versi baru.',
      'README.txt ada di dalam folder aplikasi dan di luar (langsung terlihat saat ZIP dibuka); cara memperbarui di README sudah disesuaikan.'
    ]
  },
  {
    v: '1.1.1', d: '2026-10-28', items: [
      'Perbaikan: paket Firefox ditolak AMO ("File is too large to parse"). Daftar filter kini dipecah menjadi beberapa file kecil (maks 3 MB; batas AMO 5 MB). Jumlah aturan tetap sama.',
      'Perbaikan: file sisa pengujian (_metadata) tidak lagi ikut terkemas, sehingga ukuran ZIP jauh lebih kecil.'
    ]
  },
  {
    v: '1.1.0', d: '2026-10-28', items: [
      'Bisa dipasang di Windows 7: Chrome 109 / Opera lama (Chromium 109) dan Firefox ESR 115 (sebelumnya minimal Chrome 111 / Firefox 128).',
      'Firefox 115-126: halaman "Beri izin akses situs" muncul otomatis setelah dipasang (versi Firefox itu tidak memberi izin secara otomatis), plus pengingat di popup bila izin belum diberikan.',
      'Iklan YouTube di Firefox lama: bila browser belum mendukung "MAIN world", skrip pembuang iklan menyisipkan dirinya sendiri; iklan yang lolos tetap dilewati otomatis.',
      'Chrome 109: bila browser menolak jumlah aturan yang besar, perlindungan iklan tetap aktif dan popup memberi tahu.',
      'Keamanan: tidak ada izin baru; skrip yang dibuka untuk halaman hanya bisa diakses youtube.com dan tidak membawa data apa pun.'
    ]
  },
  {
    v: '1.0.1', d: '2026-10-28', items: [
      'Keamanan: perintah ke background hanya diterima dari popup & pemilih elemen milik ShieldAll sendiri.',
      'Keamanan: elemen pilihan pengguna divalidasi sebelum dijadikan CSS; situsnya diambil dari tab, bukan dari isi pesan.',
      'Keamanan: hanya pengaturan yang dikenal yang bisa diubah; nama situs yang dikecualikan divalidasi.',
      'Izin dikurangi (activeTab tidak dipakai, dihapus).'
    ]
  },
  {
    v: '1.0.0', d: '2026-10-28', items: [
      'Rilis pertama: Chrome, Edge, Brave, Opera/Opera GX, Vivaldi, dan Firefox 128+.',
      'Blokir iklan (EasyList + ABPindo untuk iklan situs Indonesia) dan pelacak (EasyPrivacy) langsung di level jaringan.',
      'Sembunyikan kotak iklan yang tersisa di halaman (aturan umum + khusus ribuan situs).',
      'Iklan YouTube: data iklan dibuang dari pemutar; bila tetap muncul, iklan dilewati otomatis.',
      'Pengecualian per situs, hitungan iklan yang diblokir per halaman, dan "Pilih elemen untuk disembunyikan".'
    ]
  }
];

let tab = null, state = null;

document.title = `ShieldAll v${VERSION}`;
$('ver').textContent = 'v' + VERSION;
$('credVer').textContent = 'ShieldAll v' + VERSION;
// Elemen dibuat lewat DOM (tanpa innerHTML): aman dari sisipan kode dan sesuai aturan addons.mozilla.org
const h = (tag, props = {}, ...kids) => {
  const e = document.createElement(tag);
  for (const [k, v] of Object.entries(props)) {
    if (k === 'class') e.className = v; else if (k.startsWith('data-')) e.setAttribute(k, v); else e[k] = v;
  }
  for (const c of kids.flat()) if (c != null) e.append(c);
  return e;
};
const fill = (el, nodes) => el.replaceChildren(...nodes);
const none = () => [h('li', { class: 'muted small' }, 'Belum ada.')];
fill($('logList'), CHANGELOG.map(c => h('div', { class: 'log-item' }, h('b', {}, 'v' + c.v), h('span', { class: 'd' }, c.d),
  h('ul', {}, c.items.map(i => h('li', {}, i))))));

function toggle(id, btn) {
  const show = $(id).classList.contains('hidden');
  ['settings', 'changelog'].forEach(p => $(p).classList.add('hidden'));
  ['btnSet', 'btnLog'].forEach(b => $(b).classList.remove('on'));
  if (show) { $(id).classList.remove('hidden'); btn.classList.add('on'); }
}
$('btnSet').onclick = () => toggle('settings', $('btnSet'));
$('btnLog').onclick = () => toggle('changelog', $('btnLog'));

function render() {
  const S = state.settings, on = S.enabled;
  $('power').classList.toggle('off', !on);
  $('stTitle').textContent = on ? 'Perlindungan aktif' : 'Perlindungan nonaktif';
  $('stSub').textContent = on ? `${num(state.stats.ads_rules + state.stats.privacy_rules)} aturan blokir siap` : 'Iklan tidak diblokir di semua situs';

  // situs ini
  const web = !!state.host;
  $('siteCard').classList.toggle('hidden', !web);
  if (web) {
    $('host').textContent = state.host;
    $('siteOn').checked = on && !state.allowed;
    $('siteOn').disabled = !on;
    $('blocked').textContent = state.allowed || !on ? '0' : (state.blocked == null ? '-' : num(state.blocked));
    $('siteNote').textContent = !on ? '' : state.allowed ? 'Situs ini dikecualikan: iklan tidak diblokir.' : '';
    $('btnPick').disabled = !on || state.allowed;
    $('mineWrap').classList.toggle('hidden', !state.mine.length);
    fill($('mine'), state.mine.map((m, i) => h('li', { class: 'item' }, h('code', { title: m.selector }, m.selector),
      h('button', { 'data-i': String(i), title: 'Tampilkan lagi' }, '✕'))));
    $('mine').querySelectorAll('button').forEach(b => b.onclick = async () => {
      const m = state.mine[+b.dataset.i];
      await send({ type: 'removeFilter', domain: m.domain, selector: m.selector });
      chrome.tabs.reload(tab.id);
      load();
    });
  }

  $('limitNote').textContent = state.limitNote || '';
  $('limitNote').classList.toggle('hidden', !state.limitNote || !on);

  // jenis perlindungan
  document.querySelectorAll('#filters input[data-k]').forEach(i => { i.checked = !!S[i.dataset.k]; i.disabled = !on; });
  $('cAds').textContent = `${num(state.stats.ads_rules)} aturan · EasyList + ABPindo`;
  $('cPriv').textContent = `${num(state.stats.privacy_rules)} aturan · EasyPrivacy`;
  $('cCos').textContent = `${num(state.stats.generic_hide)} umum + ${num(state.stats.specific_hide)} khusus situs`;

  // pengaturan
  fill($('allowlist'), S.allowlist.length
    ? S.allowlist.map(d => h('li', { class: 'item' }, h('span', {}, d), h('button', { 'data-d': d, title: 'Blokir iklan lagi di situs ini' }, '✕')))
    : none());
  $('allowlist').querySelectorAll('button').forEach(b => b.onclick = async () => { await send({ type: 'allow', host: b.dataset.d, on: false }); load(); });
  fill($('lists'), [`EasyList & EasyPrivacy (diperbarui ${state.stats.easylist}), ABPindo (diperbarui ${state.stats.abpindo}).`, h('br'),
    'Lisensi daftar filter: GPLv3 / CC BY-SA 3.0. Daftar diperbarui bersama versi ShieldAll berikutnya.']);
}

// ---------- keamanan ----------
let sec = null;
const tglPendek = (t) => {
  if (!t) return '-';
  const d = new Date(t), B = isEn() ? ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
    : ['Jan', 'Feb', 'Mar', 'Apr', 'Mei', 'Jun', 'Jul', 'Agu', 'Sep', 'Okt', 'Nov', 'Des'];
  if (isNaN(d)) return '-';
  return `${String(d.getDate()).padStart(2, '0')} ${B[d.getMonth()]} ${String(d.getFullYear()).slice(2)} ${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
};
function renderSec() {
  if (!sec) return;
  document.querySelectorAll('#secCard input[data-k]').forEach(i => { i.checked = !!sec[i.dataset.k]; });
  if (!chrome.downloads) $('optSecDl').classList.add('hidden');      // mis. Firefox Android
  $('cSecList').textContent = `${num(sec.phishing)} situs phishing \u00B7 ${num(sec.malware)} situs virus`;
  $('secInfo').textContent = `Daftar: ${tglPendek(sec.fetched || sec.updated)} \u00B7 ${num(sec.blocked)} kali diblokir`;
  const s = sec.site, el = $('secSite');
  if (!s) { el.textContent = ''; el.className = 'secline'; }
  else if (s.trusted) { el.textContent = '\u2714 Situs ini Anda percayai'; el.className = 'secline info'; }
  else if (s.list && sec.secPhish) { el.textContent = '\u26A0 Situs ini terdaftar ' + (s.list === 'malware' ? 'menyebarkan virus' : 'sebagai phishing'); el.className = 'secline bad'; }
  else if (s.look && sec.secLook) { el.textContent = '\u26A0 Alamat ini meniru merek terkenal'; el.className = 'secline bad'; }
  else { el.textContent = sec.secPhish ? '\u2714 Tidak ada di daftar situs berbahaya' : ''; el.className = 'secline ok'; }
  fill($('trustList'), (sec.trust || []).length
    ? sec.trust.map(d => h('li', { class: 'item' }, h('span', {}, d), h('button', { 'data-trust': d, title: 'Berhenti mempercayai' }, '\u2715')))
    : none());
  $('trustList').querySelectorAll('[data-trust]').forEach(b => b.onclick = async () => { await send({ type: 'secTrust', host: b.dataset.trust, on: false }); loadSec(); });
}
async function loadSec() {
  const r = await send({ type: 'secState', url: tab?.url || '' });
  if (r?.ok) { sec = r.sec; renderSec(); }
}
document.querySelectorAll('#secCard input[data-k]').forEach(i => i.onchange = async () => {
  await send({ type: 'set', key: i.dataset.k, value: i.checked });
  loadSec();
});
$('btnSecUpd').onclick = async () => {
  $('btnSecUpd').disabled = true; $('btnSecUpd').textContent = 'Memperbarui\u2026';
  const r = await send({ type: 'secUpdateNow' });
  $('btnSecUpd').disabled = false;
  $('btnSecUpd').textContent = r?.ok ? 'Diperbarui \u2714' : 'Gagal, coba lagi';
  setTimeout(() => { $('btnSecUpd').textContent = 'Perbarui sekarang'; }, 2500);
  loadSec();
};

async function load() {
  [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  const r = await send({ type: 'state', tabId: tab?.id, url: tab?.url || '' });
  if (r?.ok) { state = r; render(); }
  if (!sec) loadSec();
}

$('power').onclick = async () => { await send({ type: 'set', key: 'enabled', value: !state.settings.enabled }); await load(); if (tab?.id != null) chrome.tabs.reload(tab.id); };
$('siteOn').onchange = async () => {
  await send({ type: 'allow', host: state.host, on: !$('siteOn').checked });
  await load();
  chrome.tabs.reload(tab.id);
};
document.querySelectorAll('#filters input[data-k]').forEach(i => i.onchange = async () => {
  await send({ type: 'set', key: i.dataset.k, value: i.checked });
  await load();
});
$('btnPick').onclick = async () => {
  const r = await send({ type: 'pick', tabId: tab.id });
  if (r?.ok) window.close();
  else alert('Tidak bisa memilih elemen di halaman ini.');
};

load();
setInterval(load, 2000);   // perbarui hitungan iklan yang diblokir
if (window.__i18n) __i18n.onChange(() => { try { renderSec(); } catch (_) {} });   // ganti bahasa: angka & tanggal ikut berganti

// ---------- Cadangan pengaturan: ekspor / impor file .json ----------
// File disimpan ke folder Downloads; impor hanya mengambil nilai yang lolos pemeriksaan di background.
(function () {
  const exp = document.getElementById('btnExp'), imp = document.getElementById('btnImp');
  const file = document.getElementById('impFile'), out = document.getElementById('bakMsg');
  if (!exp || !imp || !file || !out) return;
  const say = (t, err) => { out.textContent = t; out.style.color = err ? '#e5484d' : ''; };
  exp.onclick = async () => {
    let r;
    try { r = await chrome.runtime.sendMessage({ type: 'export' }); } catch (e) { r = { error: String(e.message || e) }; }
    if (!r || !r.ok) { say((r && r.error) || 'Gagal membuat cadangan.', true); return; }
    const blob = new Blob([JSON.stringify(r.data, null, 2)], { type: 'application/json' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = r.data.app + '-cadangan-' + new Date().toISOString().slice(0, 10) + '.json';
    document.body.appendChild(a); a.click(); a.remove();
    setTimeout(() => URL.revokeObjectURL(a.href), 10000);
    say('Cadangan disimpan ke folder Downloads.');
  };
  imp.onclick = () => {
    // Firefox menutup popup saat jendela pilih file terbuka: buka halaman ini di tab dulu
    if (typeof browser !== 'undefined' && location.hash !== '#tab') {
      chrome.tabs.create({ url: chrome.runtime.getURL('popup.html#tab') });
      window.close();
      return;
    }
    file.click();
  };
  file.onchange = async () => {
    const f = file.files && file.files[0];
    file.value = '';
    if (!f) return;
    if (f.size > 3e6) { say('File terlalu besar untuk cadangan.', true); return; }
    let data;
    try { data = JSON.parse(await f.text()); } catch (_) { say('File cadangan tidak valid.', true); return; }
    let r;
    try { r = await chrome.runtime.sendMessage({ type: 'import', data }); } catch (e) { r = { error: String(e.message || e) }; }
    if (!r || !r.ok) { say((r && r.error) || 'Gagal memulihkan.', true); return; }
    say('Pengaturan dipulihkan.');
    setTimeout(() => location.reload(), 900);
  };
  if (location.hash === '#tab') { const b = document.getElementById('btnSet'); if (b) b.click(); }
})();
