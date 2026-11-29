"""Beri label versi pada setiap installer di rilis GitHub.

Versi dibaca dari info versi di dalam file .exe itu sendiri (ProductVersion /
FileVersion), jadi label selalu sama dengan file yang benar-benar diunduh.
Label ditulis "NamaFile.exe (v1.2.3)"; nama file dan link download tidak berubah.
Katalog (katalog-danny.pages.dev) membaca label ini lewat GitHub API.

Pemakaian: python label_versi.py <owner/repo> <tag> [--dry-run]
Butuh env GH_TOKEN (contents: write) kecuali --dry-run.
"""
import json, os, re, sys, urllib.request

import pefile

API = 'https://api.github.com'
RANGE = 8 * 1024 * 1024  # info versi installer ada di stub awal file


def gh(method, path, body=None):
    req = urllib.request.Request(API + path, method=method,
                                 data=json.dumps(body).encode() if body is not None else None)
    req.add_header('Accept', 'application/vnd.github+json')
    if body is not None:
        req.add_header('Content-Type', 'application/json')
    tok = os.environ.get('GH_TOKEN')
    if tok:
        req.add_header('Authorization', 'Bearer ' + tok)
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)


def download(url, full=False):
    req = urllib.request.Request(url)
    if not full:
        req.add_header('Range', 'bytes=0-%d' % (RANGE - 1))
    with urllib.request.urlopen(req, timeout=600) as r:
        return r.read()


def norm(v):
    v = re.sub(r'[^0-9.]', '', str(v or '').split(' ')[0].replace(',', '.')).strip('.')
    parts = v.split('.') if v else []
    while len(parts) > 3 and parts[-1] == '0':
        parts.pop()
    return '.'.join(parts) if len(parts) >= 2 else ''


def pe_version(data):
    pe = pefile.PE(data=data, fast_load=True)
    pe.parse_data_directories(directories=[pefile.DIRECTORY_ENTRY['IMAGE_DIRECTORY_ENTRY_RESOURCE']])
    found = {}
    for fi in getattr(pe, 'FileInfo', None) or []:
        for entry in fi:
            for st in getattr(entry, 'StringTable', []) or []:
                for k, v in st.entries.items():
                    found[k.decode(errors='ignore')] = v.decode(errors='ignore')
    for key in ('ProductVersion', 'FileVersion'):
        v = norm(found.get(key))
        if v:
            return v
    if hasattr(pe, 'VS_FIXEDFILEINFO') and pe.VS_FIXEDFILEINFO:
        f = pe.VS_FIXEDFILEINFO[0]
        return norm('%d.%d.%d.%d' % (f.ProductVersionMS >> 16, f.ProductVersionMS & 0xFFFF,
                                     f.ProductVersionLS >> 16, f.ProductVersionLS & 0xFFFF))
    return ''


def main():
    repo, tag = sys.argv[1], sys.argv[2]
    dry = '--dry-run' in sys.argv
    rel = gh('GET', f'/repos/{repo}/releases/tags/{tag}')
    gagal = 0
    for a in rel['assets']:
        name = a['name']
        if not name.lower().endswith('.exe'):
            continue
        ver = ''
        for full in (False, True):
            try:
                ver = pe_version(download(a['browser_download_url'], full))
            except Exception as e:  # file terpotong / bukan PE
                print(f'  {name}: baca {"penuh" if full else "awal"} gagal: {e}')
            if ver:
                break
        if not ver:
            print(f'{name}: versi tidak ditemukan, label dibiarkan'); gagal += 1
            continue
        label = f'{name} (v{ver})'
        if a.get('label') == label:
            print(f'{name}: sudah {label}')
            continue
        print(f'{name}: {a.get("label") or "-"} -> {label}')
        if not dry:
            gh('PATCH', f'/repos/{repo}/releases/assets/{a["id"]}', {'name': name, 'label': label})
    sys.exit(1 if gagal else 0)


if __name__ == '__main__':
    main()
