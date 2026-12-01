/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// Halaman peringatan: situs berbahaya / situs palsu / unduhan berbahaya
const $ = (id) => document.getElementById(id);
const q = new URLSearchParams(location.search);
const m = chrome.runtime.getManifest();
$('cred').textContent = `${m.short_name} v${m.version}`;
const send = (msg) => chrome.runtime.sendMessage(msg);
const el = (tag, text, cls) => { const e = document.createElement(tag); if (text != null) e.textContent = text; if (cls) e.className = cls; return e; };
const para = (...parts) => { const p = el('p'); for (const x of parts) p.append(typeof x === 'string' ? document.createTextNode(x) : x); return p; };
const strong = (t) => el('b', t);

function goBack() {
  if (history.length > 1) history.back();
  else chrome.tabs.getCurrent().then(t => t && chrome.tabs.remove(t.id)).catch(() => window.close());
}

if (q.get('mode') === 'dl') {
  // ---------- unduhan berbahaya ----------
  const name = q.get('n') || 'file', host = q.get('h') || '-', why = (q.get('why') || '').split(','), cancelled = q.get('c') === '1';
  document.title = 'Unduhan berbahaya - ShieldAll';
  $('title').textContent = cancelled ? 'Unduhan berbahaya dibatalkan' : 'Unduhan dijeda: periksa dulu';
  if (!cancelled) document.body.classList.add('warn');
  $('ico').textContent = '⚠';
  $('host').textContent = name;
  const list = el('ul');
  const R = {
    dobel: 'Nama file menyamar: terlihat seperti dokumen/gambar, padahal sebenarnya PROGRAM (contoh "faktur.pdf.exe"). Trik ini sering dipakai untuk menyebar virus.',
    phishing: 'Berasal dari situs yang terdaftar sebagai situs penipuan (phishing).',
    malware: 'Berasal dari situs yang terdaftar menyebarkan virus/malware.',
    palsu: 'Berasal dari situs yang meniru merek terkenal (situs palsu).',
    http: 'Diunduh tanpa enkripsi (http), sehingga isinya bisa diganti di tengah jalan.'
  };
  for (const w of why) if (R[w]) list.append(el('li', R[w]));
  $('why').append(para('File program dari ', strong(host), ':'), list,
    para(cancelled ? 'File ini sudah dibatalkan agar tidak terbuka tanpa sengaja.' : 'Unduhan dijeda. Pilih tindakan:'));
  $('btnBack').textContent = cancelled ? 'Oke, tutup' : 'Batalkan & hapus file';
  $('btnBack').onclick = async () => { await send({ type: 'secDl', id: q.get('id'), act: 'cancel' }); goBack(); };
  $('moreTxt').textContent = 'Lanjutkan hanya bila Anda yakin file ini dari sumber resmi.';
  $('btnGo').textContent = cancelled ? 'Saya yakin file ini aman, unduh lagi' : 'Saya yakin file ini aman, lanjutkan unduhan';
  $('btnGo').onclick = async () => { await send({ type: 'secDl', id: q.get('id'), act: 'resume' }); $('why').append(para(el('span', '✔ Unduhan dilanjutkan.', 'ok'))); };
} else {
  // ---------- situs berbahaya / palsu ----------
  let url = q.get('u') || '', host = '';
  try { const u = new URL(url); if (!/^https?:$/.test(u.protocol)) throw 0; host = u.hostname; } catch (_) { url = ''; }
  const r = q.get('r');
  $('host').textContent = host || '(alamat tidak dikenal)';
  if (r === 'lookalike') {
    document.body.classList.add('warn');
    const brand = q.get('b') || 'merek terkenal';
    const off = (q.get('o') || '').split(',').filter(Boolean);
    const W = { menyamar: 'memakai alamat resmi sebagai awalan alamat lain', huruf: 'memakai huruf asing yang tampak sama',
      ejaan: 'ejaannya dibuat sangat mirip', dicatut: 'mencatut nama merek dengan kata pancingan' };
    document.title = `Situs palsu ${brand}? - ShieldAll`;
    $('title').textContent = `Hati-hati: ini BUKAN situs resmi ${brand}`;
    $('ico').textContent = '⚠';
    $('why').append(
      para('Alamat ini ', strong(W[q.get('w')] || 'mirip'), ` sehingga terlihat seperti ${brand}, tetapi bukan milik ${brand}.`),
      para('Situs seperti ini biasanya meminta password, PIN, OTP, atau data kartu lalu mencurinya. ', strong('Jangan masukkan data apa pun.')),
      off.length ? para('Alamat resmi ' + brand + ': ', strong(off.join(', '))) : '');
    $('btnTrust').classList.remove('hidden');
  } else {
    const mal = r === 'malware';
    document.title = (mal ? 'Situs penyebar virus' : 'Situs phishing') + ' diblokir - ShieldAll';
    $('title').textContent = mal ? 'Situs penyebar virus diblokir' : 'Situs penipuan (phishing) diblokir';
    $('why').append(mal
      ? para('Situs ini terdaftar ', strong('menyebarkan virus / malware'), '. Membukanya dapat memasang program jahat di perangkat Anda.')
      : para('Situs ini terdaftar sebagai ', strong('situs phishing'), ': situs palsu yang meniru bank, toko online, atau layanan lain untuk mencuri password, PIN, OTP, atau data kartu.'),
      para('Sumber daftar: ' + (mal ? 'URLhaus (abuse.ch)' : 'OpenPhish, PhishTank, IPThreat') + ', diperbarui otomatis tiap 12 jam.'));
  }
  $('btnBack').onclick = goBack;
  $('btnGo').onclick = async () => {
    if (!url) return;
    if (!confirm(`Tetap buka ${host}? Jangan masukkan password, PIN, OTP, atau data kartu di situs ini.`)) return;
    await send({ type: 'secContinue', url });
  };
  $('btnTrust').onclick = async () => {
    if (!url) return;
    if (!confirm(`Selalu percaya ${host}? ShieldAll tidak akan memperingatkan situs ini lagi.`)) return;
    await send({ type: 'secTrust', host, open: url });
  };
}
