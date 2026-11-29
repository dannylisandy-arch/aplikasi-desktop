#!/usr/bin/env python3
"""SaveAll - pemasang paket Python tanpa pip (untuk Python "embeddable" di SaveAll Desktop).

Mengambil wheel murni (py3-none-any) dari PyPI, memilih versi terbaru yang cocok dengan versi Python
yang menjalankan skrip ini (mis. Python 3.8 untuk Windows 7), memeriksa SHA-256 dari PyPI, lalu
mengekstraknya ke folder tujuan.

    python paket.py --target DIR [nama ...]

Tanpa nama: yt-dlp, gallery-dl beserta paket pendukungnya.
Credit to Danny Lisandy.
"""
import hashlib
import io
import json
import os
import re
import shutil
import sys
import urllib.request
import zipfile

PYPI = "https://pypi.org/pypi/%s/json"
FILES_HOST = re.compile(r"^https://files\.pythonhosted\.org/")
# Paket utama + pendukung murni (tanpa bagian C). Yang tidak punya wheel murni dilewati.
DEFAULT = ["yt-dlp", "gallery-dl", "requests", "urllib3", "idna", "charset-normalizer", "certifi", "mutagen", "websockets"]
REQUIRED = {"yt-dlp", "gallery-dl"}
MAX_WHEEL = 60 * 1024 * 1024
PYVER = sys.version_info[:3]


def vtuple(v):
    """'2024.10.7' -> (2024, 10, 7). Versi pra-rilis (a/b/rc/dev) -> None (dilewati)."""
    if re.search(r"(a|b|rc|dev|alpha|beta|pre)\d*", v, re.I):
        return None
    parts = re.findall(r"\d+", v.split("+")[0])
    return tuple(int(x) for x in parts) if parts else None


def py_ok(spec):
    """Cek syarat requires_python sederhana (>=, >, <=, <, ==, !=, ~=, dengan .*)."""
    if not spec:
        return True
    for clause in spec.split(","):
        clause = clause.strip()
        m = re.match(r"^(~=|==|!=|>=|<=|>|<)\s*([0-9][0-9.]*)(\.\*)?$", clause)
        if not m:
            continue                                  # syarat yang tidak dikenali: abaikan
        op, ver, star = m.group(1), m.group(2), m.group(3)
        want = tuple(int(x) for x in ver.split(".") if x != "")
        have = PYVER[:len(want)] if (star or op in ("==", "!=")) else PYVER
        if star:
            ok = have == want
            if op == "!=":
                ok = not ok
            if not ok:
                return False
            continue
        cmp = (have > want) - (have < want) if op not in ("==", "!=") else 0
        if op == ">=" and cmp < 0: return False
        if op == ">" and cmp <= 0: return False
        if op == "<=" and cmp > 0: return False
        if op == "<" and cmp >= 0: return False
        if op == "==" and PYVER[:len(want)] != want: return False
        if op == "!=" and PYVER[:len(want)] == want: return False
        if op == "~=" and (PYVER < want or PYVER[:len(want) - 1] != want[:-1]): return False
    return True


def get(url, limit):
    req = urllib.request.Request(url, headers={"User-Agent": "SaveAll-Desktop", "Accept": "application/json"})
    with urllib.request.urlopen(req, timeout=60) as r:
        data = r.read(limit + 1)
    if len(data) > limit:
        raise RuntimeError("jawaban terlalu besar: " + url)
    return data


def pick(name):
    """Versi terbaru dengan wheel murni yang cocok dengan Python ini -> (versi, info file)."""
    d = json.loads(get(PYPI % name, 30 * 1024 * 1024).decode("utf-8"))
    best = None
    for ver, files in (d.get("releases") or {}).items():
        vt = vtuple(ver)
        if not vt:
            continue
        for f in files or []:
            fn = f.get("filename") or ""
            if f.get("packagetype") != "bdist_wheel" or f.get("yanked"):
                continue
            if not re.search(r"-(py3|py2\.py3)-none-any\.whl$", fn):
                continue
            if not py_ok(f.get("requires_python")):
                continue
            if best is None or vt > best[0]:
                best = (vt, ver, f)
    if not best:
        return None, None
    return best[1], best[2]


def installed(target, name):
    norm = re.sub(r"[-_.]+", "_", name).lower()
    for d in os.listdir(target) if os.path.isdir(target) else []:
        m = re.match(r"^(.+?)-([^-]+)\.dist-info$", d)
        if m and re.sub(r"[-_.]+", "_", m.group(1)).lower() == norm:
            return m.group(2), d
    return None, None


def install(target, name, force=False):
    ver, f = pick(name)
    if not f:
        if name in REQUIRED:
            raise RuntimeError("%s: tidak ada versi yang cocok untuk Python %d.%d" % ((name,) + PYVER[:2]))
        print("  - %s: dilewati (tidak ada wheel murni untuk Python ini)" % name)
        return False
    have, info_dir = installed(target, name)
    if have == ver and not force:
        print("  = %s %s sudah terpasang" % (name, ver))
        return False
    url = f.get("url") or ""
    if not FILES_HOST.match(url):
        raise RuntimeError("alamat unduhan tidak resmi: " + url)
    want = ((f.get("digests") or {}).get("sha256") or "").lower()
    if not re.match(r"^[0-9a-f]{64}$", want):
        raise RuntimeError("%s: PyPI tidak memberi SHA-256" % name)
    data = get(url, MAX_WHEEL)
    if hashlib.sha256(data).hexdigest() != want:
        raise RuntimeError("%s: SHA-256 tidak cocok, unduhan dibatalkan" % name)
    z = zipfile.ZipFile(io.BytesIO(data))
    tops = set()
    for n in z.namelist():
        if n.startswith("/") or ".." in n.replace("\\", "/").split("/"):
            raise RuntimeError("%s: isi wheel tidak aman" % name)
        tops.add(n.replace("\\", "/").split("/")[0])
    os.makedirs(target, exist_ok=True)
    if info_dir:                                       # hapus versi lama dulu
        shutil.rmtree(os.path.join(target, info_dir), ignore_errors=True)
    for t in tops:
        p = os.path.join(target, t)
        if os.path.isdir(p) and not t.endswith((".dist-info", ".data")):
            shutil.rmtree(p, ignore_errors=True)
    z.extractall(target)
    print("  + %s %s terpasang (SHA-256 cocok)" % (name, ver))
    return True


def main(argv):
    target, names, force = None, [], False
    i = 0
    while i < len(argv):
        a = argv[i]
        if a == "--target":
            target = argv[i + 1]; i += 2; continue
        if a == "--force":
            force = True
        else:
            names.append(a)
        i += 1
    if not target:
        print("pemakaian: python paket.py --target FOLDER [nama ...]")
        return 2
    target = os.path.abspath(target)
    print("Python %d.%d.%d -> %s" % (PYVER + (target,)))
    changed, errors = 0, 0
    for n in names or DEFAULT:
        try:
            changed += 1 if install(target, n, force) else 0
        except Exception as e:
            print("  ! %s: %s" % (n, e))
            errors += 1 if n in REQUIRED else 0
    print("Selesai: %d paket diperbarui%s." % (changed, ", %d GAGAL" % errors if errors else ""))
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
