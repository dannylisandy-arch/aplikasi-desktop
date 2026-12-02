#!/usr/bin/env python3
"""SaveAll native messaging host.

Dipanggil oleh ekstensi Chrome lewat Native Messaging. Menjalankan yt-dlp untuk
membaca info video dan mengunduhnya, lalu mengirim progres balik ke ekstensi.
"""
import glob
import json
import os
import platform
import re
import shutil
import struct
import subprocess
import sys
import threading
import time
import traceback
import uuid

HOST_VERSION = "2.10.5"
IS_WIN = os.name == "nt"
HERE = os.path.dirname(os.path.abspath(__file__))
# Folder data (log, torrent, sementara). SaveAll Desktop memasang helper di Program Files (hanya-baca),
# jadi datanya dipindah ke folder pengguna lewat SAVEALL_DATA. Tanpa variabel itu: folder helper seperti biasa.
DATA = os.path.abspath(os.path.expanduser(os.environ.get("SAVEALL_DATA") or HERE))
try:
    os.makedirs(DATA, exist_ok=True)
except OSError:
    DATA = HERE
LOG_FILE = os.path.join(DATA, "host.log")
# SaveAll Desktop: versi yt-dlp/gallery-dl yang diperbarui disimpan di folder pengguna dan dipakai lebih dulu
PKGS = os.environ.get("SAVEALL_PKGS") or ""
if PKGS and os.path.isdir(PKGS) and PKGS not in sys.path:
    sys.path.insert(0, PKGS)
HOST_FILE = os.path.abspath(__file__)


# ---------------------------------------------------------------- DNS aman (DNS over HTTPS)
# Provider internet bisa membelokkan DNS biasa ke halaman blokir (error "Hostname mismatch" /
# CERTIFICATE_VERIFY_FAILED). Bila aktif, helper (dan yt-dlp / gallery-dl yang dijalankannya) mencari alamat
# situs lewat DoH Cloudflare/Google yang terenkripsi. Gagal? otomatis kembali ke DNS Windows biasa.
# Hanya nama situs yang dikirim ke server DNS, tidak ada data lain. Sertifikat HTTPS situs tetap diperiksa penuh.
import socket
import ipaddress
DOH_SERVERS = (("1.1.1.1", "/dns-query"), ("1.0.0.1", "/dns-query"), ("8.8.8.8", "/resolve"), ("8.8.4.4", "/resolve"))
_doh_cache, _doh_lock, _doh_bad = {}, threading.Lock(), {}
_orig_gai = socket.getaddrinfo
HOST_RE = re.compile(r"^(?=.{1,253}$)([A-Za-z0-9-]{1,63}\.)+[A-Za-z0-9-]{1,63}\.?$")


def doh_on():
    """Aktif bila diizinkan pengguna DAN server DoH bisa dicapai (dicek sekali saat helper mulai)."""
    return os.environ.get("SAVEALL_DOH", "1") != "0" and os.environ.get("SAVEALL_DOH_OK", "1") != "0"


def doh_check():
    """Uji DoH sekali di latar belakang; bila semua server DoH diblokir, yt-dlp tidak perlu menunggu timeout."""
    try:
        ips, _ = _doh_query("one.one.one.one", "A")
        os.environ["SAVEALL_DOH_OK"] = "1" if ips else "0"
    except Exception:
        os.environ["SAVEALL_DOH_OK"] = "0"
    try:
        log("doh", "aktif" if os.environ["SAVEALL_DOH_OK"] == "1" else "tidak bisa dicapai, pakai DNS biasa")
    except Exception:
        pass


def _doh_wanted(h):
    if not h or not HOST_RE.match(h):
        return False
    try:
        ipaddress.ip_address(h)
        return False                          # sudah berupa IP
    except ValueError:
        pass
    hl = h.lower().rstrip(".")
    return not (hl == "localhost" or hl.endswith((".local", ".localhost", ".lan", ".home", ".internal", ".arpa")))


def _doh_query(host, qtype):
    import http.client
    import ssl
    import urllib.parse
    q = "?name=%s&type=%s" % (urllib.parse.quote(host), qtype)
    for ip, path in DOH_SERVERS:
        if _doh_bad.get(ip, 0) > time.time():
            continue
        try:
            c = http.client.HTTPSConnection(ip, 443, timeout=4, context=ssl.create_default_context())
            c.request("GET", path + q, headers={"Accept": "application/dns-json"})
            r = c.getresponse()
            data = json.loads(r.read(200000).decode("utf-8", "replace")) if r.status == 200 else None
            c.close()
            if not isinstance(data, dict):
                raise ValueError("jawaban DoH tidak valid")
            want = 1 if qtype == "A" else 28
            ans = [a for a in data.get("Answer") or [] if isinstance(a, dict) and a.get("type") == want]
            ips = []
            for a in ans:
                try:
                    ips.append(str(ipaddress.ip_address(str(a.get("data", "")).strip())))
                except ValueError:
                    pass
            ttl = min([int(a.get("TTL") or 300) for a in ans] or [60])
            return ips, max(30, min(ttl, 600))
        except Exception:
            _doh_bad[ip] = time.time() + 60   # server ini sedang tidak bisa dicapai: coba yang lain
    return None, 0


def doh_resolve(host, family=0):
    host = host.rstrip(".").lower()
    qtypes = ["AAAA"] if family == socket.AF_INET6 else ["A"]
    out = []
    for qt in qtypes:
        key = (host, qt)
        with _doh_lock:
            hit = _doh_cache.get(key)
        if hit and hit[0] > time.time():
            out += hit[1]
            continue
        ips, ttl = _doh_query(host, qt)
        if ips is None:
            return None                       # DoH tidak tersedia: pakai DNS biasa
        with _doh_lock:
            _doh_cache[key] = (time.time() + ttl, ips)
            if len(_doh_cache) > 2000:
                _doh_cache.clear()
        out += ips
    return out


def _gai(host, port, family=0, type=0, proto=0, flags=0):
    h = host.decode("idna") if isinstance(host, bytes) else host
    if doh_on() and isinstance(h, str) and _doh_wanted(h):
        try:
            ips = doh_resolve(h, family)
        except Exception:
            ips = None
        if ips:
            res = []
            for ip in ips:
                try:
                    res += _orig_gai(ip, port, family, type, proto, flags | socket.AI_NUMERICHOST)
                except OSError:
                    pass
            if res:
                return res
    return _orig_gai(host, port, family, type, proto, flags)


socket.getaddrinfo = _gai

# Mode peluncur: "graball_host.py --run yt_dlp ..." menjalankan yt-dlp/gallery-dl dengan DNS aman di atas.
if __name__ == "__main__" and len(sys.argv) > 2 and sys.argv[1] == "--run" and sys.argv[2] in ("yt_dlp", "gallery_dl"):
    import runpy
    mod = sys.argv[2]
    sys.argv = [mod] + sys.argv[3:]
    runpy.run_module(mod, run_name="__main__", alter_sys=True)
    sys.exit(0)

if IS_WIN:
    import msvcrt
    msvcrt.setmode(sys.stdin.fileno(), os.O_BINARY)
    msvcrt.setmode(sys.stdout.fileno(), os.O_BINARY)

_out_lock = threading.Lock()
_downloads = {}          # id -> Popen
_cancelled = set()
_cache = {}
ANSI = re.compile(r"\x1b\[[0-9;]*[A-Za-z]")


def log(*a):
    try:
        if os.path.exists(LOG_FILE) and os.path.getsize(LOG_FILE) > 1_000_000:   # batasi ukuran log
            os.replace(LOG_FILE, LOG_FILE + ".1")
        with open(LOG_FILE, "a", encoding="utf-8") as f:
            f.write(time.strftime("%Y-%m-%d %H:%M:%S ") + " ".join(str(x) for x in a) + "\n")
    except Exception:
        pass


_out_closed = [False]


def send(obj):
    """Kirim pesan ke ekstensi. Bila browser sudah ditutup, pesan diabaikan dan unduhan tetap jalan sampai selesai."""
    if _out_closed[0]:
        return
    data = json.dumps(obj, ensure_ascii=False).encode("utf-8")
    with _out_lock:
        try:
            sys.stdout.buffer.write(struct.pack("@I", len(data)))
            sys.stdout.buffer.write(data)
            sys.stdout.buffer.flush()
        except (OSError, ValueError):
            _out_closed[0] = True


def read_msg():
    raw = sys.stdin.buffer.read(4)
    if len(raw) < 4:
        return None
    n = struct.unpack("@I", raw)[0]
    return json.loads(sys.stdin.buffer.read(n).decode("utf-8"))


# ---------------------------------------------------------------- tools
def find_tool(name):
    """Cari ffmpeg / deno, termasuk lokasi umum yang tidak ada di PATH Chrome."""
    exe = name + (".exe" if IS_WIN else "")
    p = shutil.which(name)
    if p:
        return p
    home = os.path.expanduser("~")
    cands = [os.path.join(HERE, "bin", exe)]  # ffmpeg/deno portable dari installer
    if IS_WIN:
        la = os.environ.get("LOCALAPPDATA", os.path.join(home, "AppData", "Local"))
        cands += [
            os.path.join(la, "Microsoft", "WinGet", "Links", exe),
            os.path.join(home, ".deno", "bin", exe),
            os.path.join("C:\\", "ffmpeg", "bin", exe),
            os.path.join(os.environ.get("ProgramFiles", "C:\\Program Files"), "ffmpeg", "bin", exe),
        ]
        cands += glob.glob(os.path.join(la, "Microsoft", "WinGet", "Packages", "*", "**", exe), recursive=True)
    else:
        cands += [
            "/opt/homebrew/bin/" + exe, "/usr/local/bin/" + exe, "/usr/bin/" + exe,
            os.path.join(home, ".deno", "bin", exe), os.path.join(home, ".local", "bin", exe),
        ]
    for c in cands:
        if os.path.isfile(c):
            return c
    return None


def tools():
    if "tools" not in _cache:
        _cache["tools"] = {"ffmpeg": find_tool("ffmpeg"), "deno": find_tool("deno"), "aria2": find_tool("aria2c")}
    return _cache["tools"]


def popen_kwargs():
    env = dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONUTF8="1")
    kw = {"env": env}
    if IS_WIN:
        kw["creationflags"] = 0x08000000  # CREATE_NO_WINDOW
    else:
        kw["start_new_session"] = True
    return kw


def run(args, timeout):
    return subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace",
                          timeout=timeout, stdin=subprocess.DEVNULL, **popen_kwargs())


def ytdlp_version():
    if "ver" not in _cache:
        try:
            r = run([sys.executable, HOST_FILE, "--run", "yt_dlp", "--version"], 60)
            _cache["ver"] = r.stdout.strip() if r.returncode == 0 else None
        except Exception:
            _cache["ver"] = None
    return _cache["ver"]


def supports_js_runtimes():
    if "jsr" not in _cache:
        try:
            _cache["jsr"] = "--js-runtimes" in run([sys.executable, HOST_FILE, "--run", "yt_dlp", "--help"], 60).stdout
        except Exception:
            _cache["jsr"] = False
    return _cache["jsr"]


_IMP = None


def can_impersonate():
    """True bila curl_cffi terpasang: yt-dlp bisa menyamar sebagai Chrome (sidik TLS & header sama)."""
    global _IMP
    if _IMP is None:
        try:
            import importlib.util
            _IMP = importlib.util.find_spec("curl_cffi") is not None
        except Exception:
            _IMP = False
    return _IMP


IMP_RETRY_RE = re.compile(r"HTTP Error 403|403: Forbidden|\b403\b.*(?:Forbidden|refused)|Cloudflare|cf-mitigated|"
                          r"Got HTTP Error 403|impersonat", re.I)


def base_args(playlist=False):
    t = tools()
    a = [sys.executable, HOST_FILE, "--run", "yt_dlp", "--yes-playlist" if playlist else "--no-playlist", "--no-warnings", "--newline"]
    if t["ffmpeg"]:
        a += ["--ffmpeg-location", os.path.dirname(t["ffmpeg"])]
    if t["deno"] and supports_js_runtimes():
        a += ["--js-runtimes", "deno:" + t["deno"]]
    return a


def check_url(url):
    """Hanya terima URL http/https (mencegah URL disalahartikan sebagai opsi program)."""
    url = str(url or "").strip()
    if not re.match(r"^https?://[^\s]+$", url, re.I):
        raise RuntimeError("URL tidak valid (harus http/https).")
    return url


def default_dir():
    old = os.path.join(os.path.expanduser("~"), "Downloads", "GrabAll")     # nama lama: tetap dipakai bila sudah ada
    return old if os.path.isdir(old) else os.path.join(os.path.expanduser("~"), "Downloads", "SaveAll")


def last_error(text):
    errs = [l for l in text.splitlines() if "ERROR" in l]
    if errs:
        return ANSI.sub("", errs[-1]).strip()
    lines = [l for l in text.strip().splitlines() if l.strip()]
    return ANSI.sub("", lines[-1]).strip() if lines else "yt-dlp gagal"


# ---------------------------------------------------------------- X / Twitter
X_STATUS_RE = re.compile(r"^https?://(?:www\.|mobile\.|m\.)?(?:x|twitter|fixupx|fxtwitter|vxtwitter)\.com/"
                         r"(?:[A-Za-z0-9_]{1,30}|i(?:/web)?)/status(?:es)?/(\d{5,25})", re.I)
# Error yt-dlp yang layak dicoba ulang dengan cara lain (API cadangan)
X_RETRY_RE = re.compile(r"No video could be found|NSFW tweet requires authentication|Requested tweet is unavailable|"
                        r"NsfwLoggedOut|Bad guest token|guest token|HTTP Error (?:403|404|429)|Unable to (?:download|extract)|"
                        r"Error\(s\) while querying API|Video #\d+ is unavailable", re.I)
X_VIDEO_HOST_RE = re.compile(r"^https://video\.twimg\.com/[^\s]+$", re.I)


def x_status_id(url):
    mm = X_STATUS_RE.match(str(url or "").strip())
    return mm.group(1) if mm else None


def _x_json(url):
    """Ambil JSON kecil (maks. 2 MB) dari API cadangan. Hanya nomor postingan yang dikirim, tanpa cookie/login."""
    req = urllib.request.Request(url, headers={"User-Agent": "SaveAll-Desktop", "Accept": "application/json"})
    with urllib.request.urlopen(req, timeout=25) as r:
        data = r.read(2 * 1024 * 1024 + 1)
    if len(data) > 2 * 1024 * 1024:
        raise RuntimeError("jawaban terlalu besar")
    return json.loads(data.decode("utf-8", "replace"))


def x_mirror_video(twid):
    """Cari alamat video langsung (video.twimg.com) lewat API cadangan publik fxtwitter / vxtwitter.
    Dipakai hanya bila yt-dlp gagal. Mengembalikan (url, judul) atau (None, None)."""
    def pick(videos):
        best, area = None, -1
        for v in videos or []:
            if not isinstance(v, dict):
                continue
            u = str(v.get("url") or "")
            if not X_VIDEO_HOST_RE.match(u) or len(u) > 2000:
                continue
            a = (v.get("width") or 0) * (v.get("height") or 0)
            if a > area:
                best, area = u, a
        return best
    try:
        d = _x_json("https://api.fxtwitter.com/status/" + twid)
        t = d.get("tweet") or {}
        for tw in (t, t.get("quote") or {}):
            u = pick((tw.get("media") or {}).get("videos"))
            if u:
                return u, "%s - %s" % ((t.get("author") or {}).get("name") or "X", t.get("text") or twid)
    except Exception as e:
        log("x-fx", twid, e)
    try:
        d = _x_json("https://api.vxtwitter.com/Twitter/status/" + twid)
        vids = [v for v in d.get("media_extended") or [] if isinstance(v, dict) and v.get("type") in ("video", "gif")]
        qrt = d.get("qrt") or {}
        vids += [v for v in qrt.get("media_extended") or [] if isinstance(v, dict) and v.get("type") in ("video", "gif")]
        for v in vids:
            sz = v.get("size") or {}
            v.setdefault("width", sz.get("width") or 0)
            v.setdefault("height", sz.get("height") or 0)
        u = pick(vids)
        if u:
            return u, "%s - %s" % (d.get("user_name") or "X", d.get("text") or twid)
    except Exception as e:
        log("x-vx", twid, e)
    return None, None


def x_name(title, twid):
    """Nama file aman dari teks postingan (tanpa link, karakter kontrol & pemisah folder)."""
    t = re.sub(r"https?://\S+", "", str(title or ""))
    t = re.sub(r"[\x00-\x1f\x7f/\\]+", " ", t)
    t = re.sub(r"\s+", " ", t).strip(" .")[:110].strip(" .")
    return (t.replace("%", "%%") + " [%s]" % twid) if t else "X %s" % twid


def x_error(err, logged_in):
    """Pesan gagal X/Twitter yang mudah dipahami."""
    e = str(err or "")
    if re.search(r"protected tweet|Protected", e):
        return ("Postingan X ini dikunci (akun privat). Hanya pengikut akun itu yang bisa melihatnya; "
                "pakai login akun yang mengikuti, lalu coba lagi.")
    if re.search(r"tombstone|Twitter API says|deleted|suspended|does not exist|Requested tweet is unavailable", e, re.I) \
            and not re.search(r"NSFW", e):
        return "Postingan X ini sudah dihapus, disembunyikan, atau akunnya ditangguhkan, jadi videonya tidak bisa diambil."
    if logged_in:
        return ("Video di postingan X ini tidak bisa diambil, walau sudah memakai login Anda. Biasanya postingan itu "
                "hanya berisi foto, atau videonya ada di postingan lain (balasan/kutipan): buka postingan yang "
                "videonya benar-benar diputar, lalu unduh dari sana.")
    return ("Video X ini butuh login (biasanya konten sensitif/18+). Cara mengatasi: buka postingannya di browser, "
            "klik ikon SaveAll di pojok kanan atas, tekan \"Pakai login saya di x.com\" lalu Izinkan, kemudian "
            "unduh lagi. Bila postingannya hanya berisi foto, pakai Unduh gambar.")


# ---------------------------------------------------------------- commands
def cmd_ping(m):
    t = tools()
    return {"host_version": HOST_VERSION, "ytdlp": ytdlp_version(), "gallerydl": gallerydl_version(), "ffmpeg": bool(t["ffmpeg"]),
            "deno": bool(t["deno"]), "aria2": bool(t["aria2"]), "torrent": True, "doh": os.environ.get("SAVEALL_DOH", "1") != "0", "doh_ok": os.environ.get("SAVEALL_DOH_OK", "1") != "0", "default_dir": default_dir(),
            "python": platform.python_version(), "os": platform.system(), "desktop": _desktop_exe() is not None}


DESK_PIPE = r"\\.\pipe\SaveAllDesktop-DannyLisandy"
_DESK_KINDS = ("file", "download", "torrent")
_DESK_KEYS = ("kind", "url", "title", "filename", "referer", "headers", "cookies", "preset", "playlist", "subs", "thumb",
              "subLangs", "dir", "tdata", "viaAd")


def _desktop_exe():
    """SaveAll Desktop mendaftarkan helper ini dengan SAVEALL_DESKTOP = alamat SaveAll.exe."""
    p = os.environ.get("SAVEALL_DESKTOP", "")
    if os.name != "nt" or not p or is_network_path(p) or not p.lower().endswith(".exe") or not os.path.isfile(p):
        return None
    return p


def _desk_item(it):
    if not isinstance(it, dict):
        raise RuntimeError("Data unduhan tidak valid.")
    kind = str(it.get("kind") or "")
    url = str(it.get("url") or "")
    if kind not in _DESK_KINDS:
        raise RuntimeError("Jenis unduhan tidak didukung SaveAll Desktop.")
    if len(url) > 8192 or not re.match(r"(?i)^(https?://|magnet:\?)", url) and not (kind == "torrent" and (it.get("tdata") or it.get("tfile"))):
        raise RuntimeError("Alamat unduhan tidak valid.")
    out = {k: it[k] for k in _DESK_KEYS if k in it and it[k] is not None}
    if kind == "torrent" and not out.get("tdata") and it.get("tfile"):
        out["tdata"] = base64.b64encode(_given_torrent({"tfile": it["tfile"]})).decode("ascii")
    elif out.get("tdata"):
        _check_torrent(base64.b64decode(str(out["tdata"])))
    if isinstance(out.get("cookies"), list) and len(out["cookies"]) > 3000:
        out["cookies"] = out["cookies"][:3000]
    return out


def _desk_write(data):
    with open(DESK_PIPE, "wb", buffering=0) as f:
        f.write(data)


def _desk_launch(exe):
    flags = 0x00000008 | 0x01000000 | 0x00000200   # DETACHED_PROCESS | CREATE_BREAKAWAY_FROM_JOB | NEW_PROCESS_GROUP
    try:
        subprocess.Popen([exe, "--tray"], close_fds=True, creationflags=flags, cwd=os.path.dirname(exe))
    except OSError:
        subprocess.Popen(["explorer.exe", exe], close_fds=True)


def cmd_deskadd(m):
    """Kirim unduhan dari extension ke daftar SaveAll Desktop (seperti IDM). Buka aplikasinya di tray bila belum jalan."""
    exe = _desktop_exe()
    if not exe:
        raise RuntimeError("SaveAll Desktop tidak terpasang.")
    items = m.get("items")
    if not isinstance(items, list) or not items:
        raise RuntimeError("Tidak ada unduhan.")
    data = json.dumps({"type": "jobs", "source": "extension", "items": [_desk_item(i) for i in items[:100]]},
                      ensure_ascii=False).encode("utf-8")
    if len(data) > 16 * 1024 * 1024:
        raise RuntimeError("Data unduhan terlalu besar.")
    launched = False
    end = time.time() + 15
    while True:
        try:
            _desk_write(data)
            return {"ok": True, "count": min(len(items), 100), "launched": launched}
        except FileNotFoundError:
            if not launched:
                _desk_launch(exe)
                launched = True
        except OSError:
            pass   # pipe sibuk melayani kiriman lain
        if time.time() > end:
            raise RuntimeError("SaveAll Desktop tidak menjawab. Buka SaveAll Desktop lalu coba lagi.")
        time.sleep(0.3)


def cookie_file(m):
    """Tulis cookie login (dari ekstensi) ke file sementara berformat Netscape."""
    c = m.get("cookies")
    if not c:
        return None
    d = os.path.join(DATA, "tmp")
    os.makedirs(d, exist_ok=True)
    path = os.path.join(d, "c_%d_%d.txt" % (os.getpid(), time.time_ns()))
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(c)
    try:
        os.chmod(path, 0o600)
    except OSError:
        pass
    return path


def drop(path):
    if path:
        try:
            os.remove(path)
        except OSError:
            pass


PLAYLIST_RE = re.compile(r"[?&]list=|/playlist\b|/(@[^/]+|channel/[^/]+|c/[^/]+|user/[^/]+)/(videos|shorts|streams)?/?$|/sets/|/album/", re.I)


def cmd_info(m):
    url = check_url(m["url"])
    cf = cookie_file(m)
    try:
        r = run(base_args() + (["--cookies", cf] if cf else []) + ["-J", "--playlist-items", "1", "--", url], 150)
        pl = None
        if PLAYLIST_RE.search(url):
            try:
                rp = run(base_args(True) + (["--cookies", cf] if cf else []) + ["-J", "--flat-playlist", "--", url], 150)
                if rp.returncode == 0:
                    dp = json.loads(rp.stdout)
                    if dp.get("_type") == "playlist":
                        pl = {"playlist_title": dp.get("title"),
                              "playlist_count": dp.get("playlist_count") or len(dp.get("entries") or [])}
            except Exception:
                pass
    finally:
        drop(cf)
    if r.returncode != 0:
        if pl:   # halaman playlist/channel tanpa video tunggal
            return {"title": pl["playlist_title"], "heights": [], "webpage_url": url, "only_playlist": True, **pl}
        err = last_error(r.stderr or r.stdout)
        twid = x_status_id(url)
        if twid and X_RETRY_RE.search(err):
            cf = cookie_file(m)
            try:
                r = run(base_args() + (["--cookies", cf] if cf else []) +
                        ["--extractor-args", "twitter:api=syndication", "-J", "--", url], 150)
            finally:
                drop(cf)
            if r.returncode != 0:
                vurl, vtitle = x_mirror_video(twid)
                if vurl:
                    return {"title": x_name(vtitle, twid).replace("%%", "%"), "heights": [], "webpage_url": url,
                            "extractor": "Twitter"}
                raise RuntimeError(x_error(err, bool(m.get("cookies"))))
        else:
            raise RuntimeError(err)
    d = json.loads(r.stdout)
    if d.get("_type") == "playlist" and d.get("entries"):
        d = d["entries"][0] or d
    heights = sorted({f.get("height") for f in d.get("formats") or []
                      if f.get("height") and f.get("vcodec") not in (None, "none")})
    subs = sorted(set(list((d.get("subtitles") or {}).keys()) + list((d.get("automatic_captions") or {}).keys())))
    out = {"title": d.get("title"), "thumbnail": d.get("thumbnail"), "duration": d.get("duration"),
           "uploader": d.get("uploader") or d.get("channel"), "extractor": d.get("extractor_key"),
           "heights": heights, "webpage_url": d.get("webpage_url") or url,
           "has_subs": bool(subs), "sub_langs": subs[:200]}
    if pl:
        out.update(pl)
    return out


AUDIO_PRESETS = ("mp3", "mp3_128", "m4a")


def preset_args(preset, m=None):
    """Argumen yt-dlp untuk preset + tambahan (subtitle/thumbnail). Mengembalikan (args, peringatan)."""
    m = m or {}
    has_ff = bool(tools()["ffmpeg"])
    langs = (m.get("subLangs") or "id,en").replace(" ", "")
    langs = ",".join(x if x.endswith(".*") or x == "all" else x + ".*" for x in langs.split(",") if x)
    subs = ["--write-subs", "--write-auto-subs", "--sub-langs", langs] + (["--convert-subs", "srt"] if has_ff else [])
    thumb = ["--write-thumbnail"] + (["--convert-thumbnails", "jpg"] if has_ff else [])
    if preset == "subs_only":
        return ["--skip-download"] + subs, None
    if preset == "thumb_only":
        return ["--skip-download"] + thumb, None
    extra = (subs if m.get("subs") else []) + (thumb if m.get("thumb") else [])
    if preset in AUDIO_PRESETS:
        if not has_ff:
            return ["-f", "ba[ext=m4a]/ba/b"] + extra, "ffmpeg tidak ada, audio disimpan dalam format aslinya."
        meta = ["--embed-metadata", "--embed-thumbnail"]
        if preset == "m4a":
            return ["-f", "ba[ext=m4a]/ba/b", "-x", "--audio-format", "m4a"] + meta + extra, None
        q = "128K" if preset == "mp3_128" else "0"
        return ["-f", "ba/b", "-x", "--audio-format", "mp3", "--audio-quality", q] + meta + extra, None
    if not has_ff:
        return ["-f", "b[ext=mp4]/b"] + extra, "ffmpeg tidak ada, kualitas dibatasi ke file tunggal (biasanya 360p-720p)."
    mm = re.fullmatch(r"h(\d{3,4})", preset or "")
    # Kualitas dipilih lewat urutan (-S res:N), bukan filter tinggi: "res" = sisi terpendek video,
    # sehingga video tegak (Shorts / drama vertikal 1080x1920) tetap dapat 1080p dan tidak gagal
    # "Requested format is not available". Bila tidak ada yang <= N, otomatis ambil yang terdekat.
    sort = f"res:{mm.group(1)},ext:mp4:m4a" if mm else "res,ext:mp4:m4a"
    return ["-f", "bv*+ba/b", "-S", sort, "--merge-output-format", "mp4"] + extra, None


def kill_tree(p):
    try:
        if IS_WIN:
            subprocess.run(["taskkill", "/PID", str(p.pid), "/T", "/F"], capture_output=True,
                           creationflags=0x08000000)
        else:
            import signal
            os.killpg(os.getpgid(p.pid), signal.SIGTERM)
    except Exception:
        try:
            p.kill()
        except Exception:
            pass


STREAM_ORIGIN_RE = re.compile(r"^https?://[A-Za-z0-9.\-]+(:\d{1,5})?$")


def stream_args(m):
    """Unduhan hasil "Tangkap stream": kirim Referer/Origin/User-Agent seperti pemutar di halaman.
    Mengembalikan (argumen yt-dlp, nama file atau None). Semua nilai divalidasi."""
    s = m.get("stream")
    if not isinstance(s, dict):
        return [], None
    a = ["--concurrent-fragments", "4"]
    ref = str(s.get("referer") or "").strip()
    if ref and len(ref) <= 2000:
        a += ["--referer", check_url(ref)]
    org = str(s.get("origin") or "").strip()
    if STREAM_ORIGIN_RE.match(org):
        a += ["--add-header", "Origin:" + org]
    ua = str(s.get("ua") or "").strip()
    if ua and len(ua) <= 400 and re.fullmatch(r"[\x20-\x7e]+", ua):
        a += ["--user-agent", ua]
    t = re.sub(r"[\x00-\x1f\x7f/\\]+", " ", str(s.get("title") or ""))   # tanpa karakter kontrol & pemisah folder
    t = re.sub(r"\s*\|\s*", " - ", t)                                      # "Judul | Situs" -> "Judul - Situs"
    t = re.sub(r"\s+", " ", t).strip(" .")[:120].strip(" .")
    name = t.replace("%", "%%") if t else None                           # % adalah tanda khusus di templat yt-dlp
    return a, name


def do_download(m):
    jid = m["id"]
    cf = None
    try:
        out_dir = os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
        os.makedirs(out_dir, exist_ok=True)
        preset = m.get("preset", "best")
        playlist = bool(m.get("playlist"))
        pargs, warning = preset_args(preset, m)
        suffix = " (audio)" if preset in AUDIO_PRESETS else ""
        sargs, sname = stream_args(m)
        name_tpl = ("%(playlist_title,playlist_id|Playlist).120B/%(playlist_index|0)03d - %(title).120B [%(id)s]" if playlist
                    else sname or "%(title).150B [%(id)s]") + suffix + ".%(ext)s"
        tmp_dir = os.path.join(out_dir, ".graball-tmp", jid)  # file sementara terpisah per unduhan
        cf = cookie_file(m)
        url = check_url(m["url"])
        twid = None if playlist or sargs else x_status_id(url)
        xtry, xargs, xerr = 0, [], ""
        imp = False                       # sudah dicoba menyamar sebagai Chrome?
        while True:
            args = base_args(playlist) + (["--cookies", cf] if cf else []) + sargs + xargs + pargs + [
                "--no-mtime", "--progress", "--windows-filenames", "--ignore-errors" if playlist else "--abort-on-error",
                "--progress-template",
                "download:VG|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s|%(info.playlist_index)s|%(info.n_entries)s|%(progress.downloaded_bytes)s|%(progress.total_bytes,progress.total_bytes_estimate)s|%(info.playlist_title,info.title)s",
                "--print", "after_move:VGFILE|%(filepath)s",
                "-P", out_dir, "-P", "temp:" + tmp_dir, "-o", name_tpl,
                "--", url,
            ]
            log("download", jid, url, m.get("preset"), "x-try %d" % xtry if xtry else "")
            p = subprocess.Popen(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL,
                                 text=True, encoding="utf-8", errors="replace", bufsize=1, **popen_kwargs())
            _downloads[jid] = p
            last_send, last_pct, part, file_path, tail, done_files = 0.0, 0.0, 1, None, [], 0
            for raw in p.stdout:
                line = ANSI.sub("", raw).strip()
                if not line:
                    continue
                if line.startswith("VG|"):
                    bits = line.split("|")
                    try:
                        pct = float(re.sub(r"[^\d.]", "", bits[1]) or 0)
                    except ValueError:
                        pct = 0.0
                    if pct + 30 < last_pct:
                        part += 1
                    last_pct = pct
                    now = time.time()
                    if now - last_send > 0.4 or pct >= 100:
                        last_send = now
                        clean = lambda s: "" if (s or "").strip() in ("N/A", "Unknown", "NA") else (s or "").strip()
                        idx = clean(bits[4] if len(bits) > 4 else "")
                        tot = clean(bits[5] if len(bits) > 5 else "")
                        phase = ("Video %s/%s \u00B7 %d%%" % (idx, tot, pct)) if playlist and idx.isdigit() and tot.isdigit() else ""
                        def num(i):
                            try:
                                return int(float(bits[i])) if len(bits) > i and clean(bits[i]) else None
                            except ValueError:
                                return None
                        title = clean("|".join(bits[8:]))[:300]           # judul video (boleh berisi "|")
                        send({"type": "progress", "id": jid, "pct": pct, "part": part, "phase": phase,
                              "speed": clean(bits[2] if len(bits) > 2 else ""),
                              "eta": clean(bits[3] if len(bits) > 3 else ""),
                              "got": num(6), "size": num(7), "title": title or None})
                elif line.startswith("VGFILE|"):
                    file_path = line[7:].strip()
                    done_files += 1
                else:
                    tail = (tail + [line])[-40:]
                    if line.startswith("[Merger]"):
                        send({"type": "progress", "id": jid, "pct": 100, "phase": "Menggabungkan video + audio\u2026"})
                    elif line.startswith("[ExtractAudio]") and not playlist:
                        send({"type": "progress", "id": jid, "pct": 100, "phase": "Mengonversi audio\u2026"})
            rc = p.wait()
            _downloads.pop(jid, None)
            # X/Twitter: bila yt-dlp tidak menemukan video (sering karena konten sensitif tanpa login),
            # coba API syndication, lalu alamat video langsung dari API cadangan publik.
            # Server menolak (403) program selain browser: coba sekali lagi menyamar sebagai Chrome (curl_cffi)
            if (rc != 0 and not done_files and jid not in _cancelled and not imp and not twid and can_impersonate()
                    and IMP_RETRY_RE.search("\n".join(tail))):
                imp = True
                xargs = xargs + ["--impersonate", "chrome"]
                log("impersonate", jid)
                send({"type": "progress", "id": jid, "pct": 0, "phase": "Server menolak, mencoba lagi sebagai Chrome\u2026"})
                shutil.rmtree(tmp_dir, ignore_errors=True)
                continue
            if twid and rc != 0 and not done_files and jid not in _cancelled and xtry < 2:
                err = last_error("\n".join(tail))
                if xtry == 0 and not X_RETRY_RE.search(err):
                    break
                xerr = xerr or err
                xtry += 1
                send({"type": "progress", "id": jid, "pct": 0, "phase": "Video X belum ketemu, mencoba cara lain\u2026"})
                if xtry == 1:
                    xargs = ["--extractor-args", "twitter:api=syndication"]
                    continue
                vurl, vtitle = x_mirror_video(twid)
                if vurl:
                    log("x-mirror", jid, vurl)
                    url, xargs = vurl, ["--referer", "https://x.com/"]
                    name_tpl = x_name(vtitle, twid) + suffix + ".%(ext)s"
                    continue
            break
        drop(cf)
        shutil.rmtree(tmp_dir, ignore_errors=True)
        try:
            os.rmdir(os.path.dirname(tmp_dir))
        except OSError:
            pass
        if jid in _cancelled:
            send({"type": "cancelled", "id": jid})
        elif rc == 0 or (playlist and done_files):
            if playlist and file_path:
                file_path = os.path.dirname(file_path)   # buka folder playlist
            note = ("%d video tersimpan." % done_files) if playlist else ""
            if playlist and rc != 0:
                note += " Sebagian video gagal (privat/dihapus)."
            fsize = os.path.getsize(file_path) if file_path and os.path.isfile(file_path) else None
            send({"type": "done", "id": jid, "file": file_path or out_dir, "size": fsize,
                  "warning": " ".join(x for x in (warning, note) if x)})
        else:
            err = last_error("\n".join(tail))
            if twid and (xerr or X_RETRY_RE.search(err)):
                log("fail-x", jid, xerr or err)
                err = x_error(xerr or err, bool(m.get("cookies")))
            log("fail", jid, err)
            send({"type": "error", "id": jid, "msg": err})
    except Exception as e:
        log("exception", traceback.format_exc())
        _downloads.pop(jid, None)
        drop(cf)
        try:
            send({"type": "error", "id": jid, "msg": str(e)})
        except Exception:
            pass


def cmd_cancel(m):
    jid = m.get("id")
    st = _files.get(jid)
    if st:
        st["stop"] = "cancel"
        if st.get("ev"):
            st["ev"].set()
        return
    if m.get("meta") and str(m["meta"]).endswith(".tmeta"):   # torrent yang sedang dijeda
        torrent_discard(m["meta"])
        return
    if m.get("meta"):            # unduhan file yang sedang dijeda: hapus sisa file
        meta = m["meta"]
        drop(meta[:-len(".vgmeta")] + ".vgpart") if meta.endswith(".vgmeta") else None
        drop(meta)
        return
    p = _downloads.get(jid)
    if p:
        _cancelled.add(jid)
        kill_tree(p)


# ================================================================ unduhan file (ala IDM)
import urllib.request, urllib.parse, urllib.error, ssl, base64, mimetypes, email.utils

_files = {}           # id -> state dict (stop flag)
UA = ("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) "
      "Chrome/130.0 Safari/537.36")
BAD_CHARS = re.compile(r'[<>:"/\\|?*\x00-\x1f]')


def _req(url, headers, rng=None, method="GET"):
    h = {"User-Agent": UA, "Accept": "*/*"}
    h.update({k: v for k, v in (headers or {}).items() if v})
    if rng:
        h["Range"] = rng
    return urllib.request.Request(url, headers=h, method=method)


class _SafeRedirect(urllib.request.HTTPRedirectHandler):
    """Saat dialihkan ke domain lain, jangan bawa Cookie/Authorization (cegah kebocoran login)."""
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        new = super().redirect_request(req, fp, code, msg, headers, newurl)
        if new is not None and urllib.parse.urlparse(newurl).hostname != urllib.parse.urlparse(req.full_url).hostname:
            for h in ("Cookie", "Authorization"):
                new.remove_header(h)
        return new


_OPENER = urllib.request.build_opener(_SafeRedirect, urllib.request.HTTPSHandler(context=ssl.create_default_context()))


def _open(req, timeout=30):
    if urllib.parse.urlparse(req.full_url).scheme not in ("http", "https"):
        raise RuntimeError("URL tidak valid (harus http/https).")
    return _OPENER.open(req, timeout=timeout)


def safe_name(name, fallback="unduhan"):
    name = BAD_CHARS.sub("_", (name or "").strip()).strip(". ") or fallback
    return name[:180]


_WIN_RESERVED = re.compile(r"^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\..*)?$", re.I)


def win_part(p):
    """Satu bagian nama folder/file yang aman di Windows: tanpa < > : " / \\ | ? *, tanpa spasi/titik di akhir,
    bukan nama khusus (CON, NUL, ...), tidak terlalu panjang. ".." menjadi "_" (tidak bisa keluar folder tujuan)."""
    p = BAD_CHARS.sub("_", p or "").strip(" ").rstrip(" .")
    if not p.strip(" ."):
        p = "_"
    if _WIN_RESERVED.match(p):
        p = "_" + p
    if len(p) > 150:
        stem, ext = os.path.splitext(p)
        ext = ext if len(ext) <= 12 else ""
        p = stem[:150 - len(ext)].rstrip(" .") + ext
    return p


def _torrent_fix_paths(gid, out_dir):
    """Nama di dalam torrent kadang tidak boleh dipakai di Windows (mis. nama folder berakhiran spasi, ada tanda ? atau :).
    aria2 lalu gagal membuat folder ("Failed to make the directory"). Nama seperti itu diganti lewat index-out.
    Hasil: daftar 'nomor=path' untuk aria2, dan peta nomor -> lokasi akhir."""
    iout, where = [], {}
    for f in rpc("getFiles", gid):
        pth = f.get("path") or ""
        if not pth:
            continue
        rel = os.path.relpath(pth, out_dir)
        parts = [x for x in re.split(r"[\\/]+", rel) if x not in ("", ".")]
        fixed = [win_part(x) for x in parts]
        where[int(f["index"])] = os.path.join(out_dir, *fixed) if fixed else pth
        if fixed != parts:
            iout.append("%s=%s" % (f["index"], "/".join(fixed)))
    return iout, where


def name_from(resp_headers, url, ctype=""):
    cd = resp_headers.get("Content-Disposition") or ""
    m = re.search(r"filename\*\s*=\s*[^']*''([^;]+)", cd, re.I)
    if m:
        name = urllib.parse.unquote(m.group(1).strip().strip('"'))
    else:
        m = re.search(r'filename\s*=\s*"?([^";]+)"?', cd, re.I)
        name = m.group(1) if m else urllib.parse.unquote(os.path.basename(urllib.parse.urlparse(url).path))
    name = safe_name(name)
    if "." not in name and ctype:
        mt = ctype.split(";")[0].strip().lower()
        # daftar Windows kadang memberi ".jfif" untuk JPEG: pakai ekstensi umum untuk jenis yang sering dipakai
        ext = {"image/jpeg": ".jpg", "image/png": ".png", "image/webp": ".webp", "image/gif": ".gif", "image/avif": ".avif",
               "video/mp4": ".mp4", "audio/mpeg": ".mp3"}.get(mt) or mimetypes.guess_extension(mt) or ""
        name += ext
    return name


def img_kind(head):
    """Jenis gambar dari byte awal: 'webp', 'webp-anim' (bergerak), 'avif', atau None."""
    if head[:4] == b"RIFF" and head[8:12] == b"WEBP":
        return "webp-anim" if b"ANIM" in head[:64] or (len(head) > 20 and head[12:16] == b"VP8X" and head[20] & 0x02) else "webp"
    if head[4:12] in (b"ftypavif", b"ftypavis"):
        return "avif"
    return None


def conv_image(path, fmt):
    """Ubah gambar WebP/AVIF (format web) menjadi JPG atau PNG pakai ffmpeg. File asli dihapus bila berhasil.
    Gambar lain (JPG, PNG, GIF) dan WebP bergerak dibiarkan. Gagal = file asli tetap dipakai."""
    if fmt not in ("jpg", "png") or not path or not os.path.isfile(path):
        return path
    try:
        with open(path, "rb") as f:
            kind = img_kind(f.read(64))
        ff = tools()["ffmpeg"]
        if kind not in ("webp", "avif") or not ff:
            return path
        folder, name = os.path.split(path)
        stem, ext0 = os.path.splitext(name)
        same = ext0.lower() in ((".jpg", ".jpeg") if fmt == "jpg" else (".png",))   # isi WebP tapi bernama .jpg: timpa saja
        out = path if same else unique_path(folder, stem + "." + fmt)
        tmp = out + ".vgconv." + fmt
        args = [ff, "-nostdin", "-v", "error", "-y", "-i", path, "-frames:v", "1"]
        args += ["-q:v", "2", "-pix_fmt", "yuvj444p"] if fmt == "jpg" else []
        kw = popen_kwargs(); kw.pop("start_new_session", None)
        r = subprocess.run(args + [tmp], stdout=subprocess.DEVNULL, stderr=subprocess.PIPE, timeout=60, **kw)
        if r.returncode != 0 or not os.path.exists(tmp) or os.path.getsize(tmp) == 0:
            log("conv gagal", path, r.stderr[-300:])
            drop(tmp)
            return path
        os.replace(tmp, out)
        if not same:
            os.remove(path)
        return out
    except Exception:
        log("conv error", path, traceback.format_exc())
        return path


def unique_path(folder, name):
    base, ext = os.path.splitext(name)
    path, i = os.path.join(folder, name), 1
    while os.path.exists(path) or os.path.exists(path + ".vgpart"):
        path = os.path.join(folder, "%s (%d)%s" % (base, i, ext))
        i += 1
    return path


def probe(url, headers):
    """Cari ukuran, dukungan Range, nama file, URL akhir."""
    try:
        r = _open(_req(url, headers, rng="bytes=0-0"))
        status, hdr, final = r.status, r.headers, r.geturl()
        r.close()
    except urllib.error.HTTPError as e:
        if e.code == 416:
            r = _open(_req(url, headers)); status, hdr, final = r.status, r.headers, r.geturl(); r.close()
        else:
            raise RuntimeError("Server menolak (HTTP %d)" % e.code)
    ctype = hdr.get("Content-Type", "")
    size, ranges = None, False
    clen = (hdr.get("Content-Length") or "").strip()
    mt = re.search(r"/\s*(\d+)\s*$", hdr.get("Content-Range") or "")
    log("probe", status, "len=" + clen, "range=" + (hdr.get("Content-Range") or "-"), "accept=" + (hdr.get("Accept-Ranges") or "-"))
    if status == 206 and mt and int(mt.group(1)) > 1:
        size, ranges = int(mt.group(1)), True              # "bytes 0-0/12345": ukuran total jelas
    elif status == 200 and clen.isdigit() and int(clen) > 1:
        size = int(clen)                                     # server mengabaikan Range: kirim file utuh
    else:
        # Ukuran belum jelas: jawaban sebagian tanpa total, atau server mengaku file 1 byte
        # (panjang potongan terbaca sebagai ukuran). Tanya lagi tanpa Range, hanya baca headernya.
        try:
            r2 = _open(_req(url, headers))
            c2 = (r2.headers.get("Content-Length") or "").strip()
            log("probe2", r2.status, "len=" + c2)
            if r2.status == 200 and c2.isdigit():
                size = int(c2)
                ranges = status == 206 and clen == "1" and size > 1   # Range terbukti jalan: boleh banyak koneksi
                ctype = r2.headers.get("Content-Type", "") or ctype
            r2.close()
        except Exception as e:
            log("probe2 gagal", e)
    if "text/html" in ctype.lower() and (size or 0) < 2_000_000:
        raise RuntimeError("Link ini mengarah ke halaman web, bukan file (mungkin perlu login).")
    return {"size": size, "ranges": ranges, "name": name_from(hdr, final, ctype), "final": final}


def url_variants(url):
    """Alamat cadangan untuk gambar yang sering gagal dalam bentuk aslinya.
    X/Twitter (pbs.twimg.com/media): "name=orig" dengan format=webp sering ditolak (404); ukuran asli
    tersedia sebagai JPG atau PNG. Urutan: JPG asli, PNG asli, alamat semula, lalu ukuran besar."""
    out = [url]
    try:
        u = urllib.parse.urlsplit(url)
        if (u.hostname or "").lower() == "pbs.twimg.com" and u.path.startswith("/media/"):
            q = dict(urllib.parse.parse_qsl(u.query))
            base = re.sub(r"\.(jpe?g|png|webp)$", "", u.path, flags=re.I)
            mk = lambda fmt, size: urllib.parse.urlunsplit((u.scheme, u.netloc, base, urllib.parse.urlencode({"format": fmt, "name": size}), ""))
            fmt0 = (q.get("format") or re.search(r"\.(jpe?g|png|webp)$", u.path, re.I) and re.search(r"\.(jpe?g|png|webp)$", u.path, re.I).group(1) or "jpg").lower()
            fmt0 = "jpg" if fmt0 == "jpeg" else fmt0
            first = [mk(fmt0, "orig")] if fmt0 in ("jpg", "png") else []          # format asli diketahui: coba itu dulu
            out = first + [mk("jpg", "orig"), mk("png", "orig"), url, mk("jpg", "4096x4096"), mk("jpg", "large")]
    except Exception:
        pass
    return list(dict.fromkeys(out))


def probe_any(url, headers):
    """probe() untuk alamat semula, atau alamat cadangan bila server menolak (mis. gambar X/Twitter)."""
    err = None
    for i, u in enumerate(url_variants(url)):
        try:
            info = probe(u, headers)
            if i:
                log("pakai alamat cadangan", u)
            return u, info
        except RuntimeError as e:
            err = e
            if "HTTP 4" not in str(e):
                break
    raise err


def probe_watch(url, headers, jid, st, tries=3, wait=40):
    """probe_any() dengan pengawas: server yang diam saja (mis. batas koneksi AllDebrid / server sibuk)
    tidak membuat unduhan tertahan di "Menghubungi server" selamanya. Dicoba ulang, lalu gagal dengan jelas."""
    last = None
    for n in range(1, tries + 1):
        box = {}

        def run():
            try:
                box["ok"] = probe_any(url, headers)
            except Exception as e:
                box["err"] = e

        t = threading.Thread(target=run, daemon=True)
        t.start()
        t.join(wait)
        if st["stop"]:
            return url, None
        if "ok" in box:
            return box["ok"]
        err = box.get("err")
        if isinstance(err, RuntimeError) and "HTTP 4" in str(err):
            raise err                                    # ditolak server (404/403…): mencoba lagi tidak menolong
        last = "server tidak menjawab" if t.is_alive() else str(err)
        log("probe", "percobaan", n, "gagal:", last)
        if n < tries:
            send({"type": "progress", "id": jid, "pct": 0,
                  "phase": "Server belum menjawab, mencoba lagi (%d/%d)…" % (n + 1, tries)})
            for _ in range(min(15, 5 * n) * 2):
                if st["stop"]:
                    return url, None
                time.sleep(0.5)
    why = "" if last == "server tidak menjawab" else " (%s)" % last
    raise RuntimeError("Server tidak menjawab%s. Biasanya server sedang sibuk atau batas koneksi AllDebrid "
                       "tercapai; klik Coba lagi sebentar lagi." % why)


def do_file(m):
    """Unduh satu file dengan beberapa koneksi sekaligus, bisa dijeda & dilanjutkan."""
    jid = m["id"]
    st = {"stop": None}
    _files[jid] = st
    meta_path = None
    try:
        url, headers = m["url"], m.get("headers") or {}
        out_dir = os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
        os.makedirs(out_dir, exist_ok=True)
        meta_path = m.get("resume_meta")
        meta = None
        if meta_path and os.path.exists(meta_path):
            with open(meta_path, encoding="utf-8") as f:
                meta = json.load(f)
        if not meta:
            send({"type": "progress", "id": jid, "pct": 0, "phase": "Menghubungi server…"})
            url, info = probe_watch(url, headers, jid, st)
            if st["stop"]:
                send({"type": "cancelled", "id": jid})
                return
            name = safe_name(m.get("filename")) if m.get("filename") else info["name"]
            if m.get("filename") and not os.path.splitext(name)[1] and os.path.splitext(info["name"])[1]:
                name += os.path.splitext(info["name"])[1]          # nama tanpa ekstensi (mis. gambar X): ikuti jenis file dari server
            path = unique_path(out_dir, name)
            conns = max(1, min(16, int(m.get("conns") or 8)))
            fh = (urllib.parse.urlparse(info["final"]).hostname or "").lower()
            if fh.endswith((".debrid.it", ".alldebrid.com")):
                conns = min(conns, 4)          # server AllDebrid membatasi jumlah koneksi; terlalu banyak = macet
            size = info["size"]
            if not info["ranges"] or not size or size < 2_000_000:
                conns = 1
            segs = []
            if size and info["ranges"]:
                step = -(-size // conns)
                segs = [{"s": i * step, "e": min(size, (i + 1) * step) - 1, "d": 0} for i in range(conns) if i * step < size]
            meta = {"url": info["final"], "path": path, "size": size, "ranges": info["ranges"], "segs": segs}
            meta_path = path + ".vgmeta"
            with open(path + ".vgpart", "wb") as f:
                if size and info["ranges"]:
                    f.truncate(size)
        # Bila file ternyata ada di domain lain (hasil pengalihan), cookie login tidak ikut dikirim ke sana
        if urllib.parse.urlparse(meta["url"]).hostname != urllib.parse.urlparse(url).hostname:
            headers = {k: v for k, v in headers.items() if k.lower() not in ("cookie", "authorization")}
        path, part = meta["path"], meta["path"] + ".vgpart"
        send({"type": "started", "id": jid, "file": path, "meta": meta_path, "size": meta["size"],
              "conns": max(1, len(meta["segs"]))})

        lock = threading.Lock()
        got = [sum(sg["d"] for sg in meta["segs"])] if meta["segs"] else [0]
        errors = []

        def save_meta():
            with lock:
                with open(meta_path, "w", encoding="utf-8") as f:
                    json.dump(meta, f)

        def worker(sg):
            tries = 0
            while sg["s"] + sg["d"] <= sg["e"] and not st["stop"]:
                try:
                    r = _open(_req(meta["url"], headers, rng="bytes=%d-%d" % (sg["s"] + sg["d"], sg["e"])))
                    if r.status != 206:
                        raise RuntimeError("server tidak mendukung unduhan per bagian")
                    with open(part, "r+b") as f:
                        f.seek(sg["s"] + sg["d"])
                        while not st["stop"]:
                            chunk = r.read(262144)
                            if not chunk:
                                break
                            f.write(chunk)
                            sg["d"] += len(chunk)
                            with lock:
                                got[0] += len(chunk)
                    r.close()
                    tries = 0
                except Exception as e:
                    tries += 1
                    if tries > 5:
                        errors.append(str(e))
                        return
                    time.sleep(min(10, 2 * tries))

        def single():
            r = _open(_req(meta["url"], headers))
            with open(part, "wb") as f:
                while not st["stop"]:
                    chunk = r.read(262144)
                    if not chunk:
                        break
                    f.write(chunk)
                    with lock:
                        got[0] += len(chunk)
            r.close()

        threads = [threading.Thread(target=worker, args=(sg,), daemon=True) for sg in meta["segs"]] or \
                  [threading.Thread(target=single, daemon=True)]
        for t in threads:
            t.start()
        size = meta["size"]
        last_t, last_b, last_meta, speed = time.time(), got[0], time.time(), 0.0
        stall_b, stall_t = got[0], time.time()
        while any(t.is_alive() for t in threads):
            time.sleep(0.5)
            now = time.time()
            if got[0] != stall_b:
                stall_b, stall_t = got[0], now
            elif now - stall_t > 150 and not st["stop"]:
                st["stop"] = "stall"                       # 2,5 menit tanpa data sama sekali: hentikan, bisa dilanjutkan
                errors.append("tidak ada data masuk selama 2,5 menit")
                break
            dt = now - last_t
            if dt >= 0.5:
                inst = (got[0] - last_b) / dt
                speed = inst if not speed else speed * 0.7 + inst * 0.3
                last_t, last_b = now, got[0]
            if size and got[0] > size and not meta["segs"]:    # server ternyata mengirim lebih dari ukuran yang disebut
                size = meta["size"] = None
            pct = (got[0] * 100.0 / size) if size else 0
            eta = max(0, int((size - got[0]) / speed)) if size and speed > 1 else None
            segs = [[round(sg["s"] / size, 5), round((sg["e"] - sg["s"] + 1) / size, 5),
                     round(min(1.0, sg["d"] / max(1, sg["e"] - sg["s"] + 1)), 4)] for sg in meta["segs"]] if size else []
            send({"type": "progress", "id": jid, "pct": round(pct, 1),
                  "speed": fmt_size(speed) + "/s" if speed else "",
                  "eta": ("%d:%02d" % divmod(eta, 60)) if eta is not None and eta < 360000 else "",
                  "phase": "" if size else fmt_size(got[0]), "got": got[0], "size": size, "segs": segs})
            if meta["segs"] and now - last_meta > 3:
                save_meta(); last_meta = now
        if st["stop"] == "pause":
            if meta["segs"]:
                save_meta()
                send({"type": "paused", "id": jid, "pct": round(got[0] * 100.0 / size, 1) if size else 0, "meta": meta_path})
            else:   # tanpa dukungan Range: tidak bisa dilanjutkan
                drop(part)
                send({"type": "error", "id": jid, "msg": "Server tidak mendukung jeda; unduhan dibatalkan."})
            return
        if st["stop"] == "cancel":
            drop(part); drop(meta_path)
            send({"type": "cancelled", "id": jid})
            return
        if errors or (size and got[0] < size):
            save_meta() if meta["segs"] else None
            raise RuntimeError("Koneksi terputus: " + (errors[0] if errors else "data belum lengkap") +
                               (" (bisa dilanjutkan)" if meta["segs"] else ""))
        os.replace(part, path)
        drop(meta_path)
        if m.get("conv"):
            path = conv_image(path, m.get("conv"))
        send({"type": "done", "id": jid, "file": path, "size": os.path.getsize(path),
              "segs": [[round(sg["s"] / size, 5), round((sg["e"] - sg["s"] + 1) / size, 5), 1] for sg in meta["segs"]] if size else []})
    except Exception as e:
        log("file error", jid, traceback.format_exc())
        resumable = bool(meta_path and os.path.exists(meta_path))
        send({"type": "error", "id": jid, "msg": str(e), "resumable": resumable, "meta": meta_path if resumable else None})
    finally:
        _files.pop(jid, None)


def fmt_size(n):
    n = float(n or 0)
    for u in ("B", "KB", "MB", "GB"):
        if n < 1024 or u == "GB":
            return ("%.0f %s" if u in ("B", "KB") else "%.1f %s") % (n, u)
        n /= 1024


def cmd_pause(m):
    st = _files.get(m.get("id"))
    if st:
        st["stop"] = "pause"


# ================================================================ banyak gambar sekaligus
def do_images(m):
    jid = m["id"]
    st = {"stop": None}
    _files[jid] = st
    try:
        urls = [u for u in (m.get("urls") or []) if u]
        out_dir = os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
        sub = safe_name(m.get("subfolder") or "", "")
        if sub:
            out_dir = os.path.join(out_dir, sub)
        os.makedirs(out_dir, exist_ok=True)
        headers = m.get("headers") or {}
        done, failed, lock = [0], [0], threading.Lock()
        q = list(enumerate(urls))

        def worker():
            while not st["stop"]:
                with lock:
                    if not q:
                        return
                    i, u = q.pop(0)
                try:
                    if u.startswith("data:"):
                        head, b64 = u.split(",", 1)
                        data = base64.b64decode(b64)
                        ext = mimetypes.guess_extension(head[5:].split(";")[0]) or ".jpg"
                        name = "gambar_%03d%s" % (i + 1, ext)
                    else:
                        r = _open(_req(u, headers), timeout=40)
                        data = r.read()
                        name = name_from(r.headers, r.geturl(), r.headers.get("Content-Type", ""))
                        r.close()
                        if "." not in name:
                            name += ".jpg"
                    with lock:
                        path = unique_path(out_dir, "%03d_%s" % (i + 1, name))
                        with open(path, "wb") as f:
                            f.write(data)
                        done[0] += 1
                    if m.get("conv"):
                        conv_image(path, m.get("conv"))
                except Exception:
                    with lock:
                        failed[0] += 1

        threads = [threading.Thread(target=worker, daemon=True) for _ in range(min(6, max(1, len(urls))))]
        for t in threads:
            t.start()
        while any(t.is_alive() for t in threads):
            time.sleep(0.4)
            n = done[0] + failed[0]
            send({"type": "progress", "id": jid, "pct": round(n * 100.0 / max(1, len(urls)), 1),
                  "phase": "%d/%d gambar" % (n, len(urls))})
        if st["stop"] == "cancel":
            send({"type": "cancelled", "id": jid}); return
        if not done[0]:
            raise RuntimeError("Tidak ada gambar yang berhasil diunduh.")
        send({"type": "done", "id": jid, "file": out_dir,
              "warning": "%d gambar tersimpan%s." % (done[0], (", %d gagal" % failed[0]) if failed[0] else "")})
    except Exception as e:
        send({"type": "error", "id": jid, "msg": str(e)})
    finally:
        _files.pop(jid, None)


# ================================================================ galeri (gallery-dl)
def gallerydl_version():
    if "gdl" not in _cache:
        try:
            r = run([sys.executable, HOST_FILE, "--run", "gallery_dl", "--version"], 60)
            _cache["gdl"] = r.stdout.strip() if r.returncode == 0 else None
        except Exception:
            _cache["gdl"] = None
    return _cache["gdl"]


def do_gallery(m):
    jid = m["id"]
    cf = None
    try:
        if not gallerydl_version():
            raise RuntimeError("gallery-dl belum terpasang. Jalankan lagi helper\\install.bat.")
        out_dir = os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
        os.makedirs(out_dir, exist_ok=True)
        cf = cookie_file(m)
        args = [sys.executable, HOST_FILE, "--run", "gallery_dl", "--no-mtime", "-d", out_dir] + (["--cookies", cf] if cf else []) + ["--", check_url(m["url"])]
        p = subprocess.Popen(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL,
                             text=True, encoding="utf-8", errors="replace", bufsize=1, **popen_kwargs())
        _downloads[jid] = p
        count, last_file, tail = 0, None, []
        for raw in p.stdout:
            line = ANSI.sub("", raw).strip()
            if not line:
                continue
            tail = (tail + [line])[-30:]
            cand = line[2:] if line.startswith("# ") else line
            if os.path.isabs(cand) and os.path.splitext(cand)[1]:
                count += 1
                last_file = cand
                send({"type": "progress", "id": jid, "pct": 0, "phase": "%d file" % count})
        rc = p.wait()
        _downloads.pop(jid, None)
        if jid in _cancelled:
            send({"type": "cancelled", "id": jid})
        elif count:
            send({"type": "done", "id": jid, "file": os.path.dirname(last_file) if last_file else out_dir,
                  "warning": "%d file tersimpan." % count})
        else:
            err = next((l for l in reversed(tail) if "error" in l.lower()), "") or (tail[-1] if tail else "")
            raise RuntimeError(err or "Tidak ada file yang ditemukan (mungkin perlu login).")
    except Exception as e:
        send({"type": "error", "id": jid, "msg": str(e)})
    finally:
        _downloads.pop(jid, None)
        drop(cf)


# ================================================================ torrent & magnet (aria2)
import atexit, secrets, socket, hashlib

TOR_DIR = os.path.join(DATA, "torrents")          # info torrent & data jeda (bukan folder unduhan pengguna)
MAGNET_RE = re.compile(r"^magnet:\?[^\s<>\"'`]{10,8000}$", re.I)
BTIH_RE = re.compile(r"[?&]xt=urn:bt(ih|mh):[0-9a-z]{32,}", re.I)
TRACKERS = ["udp://tracker.opentrackr.org:1337/announce", "udp://open.stealth.si:80/announce",
            "udp://tracker.torrent.eu.org:451/announce", "udp://exodus.desync.com:6969/announce",
            "udp://open.demonii.com:1337/announce", "udp://tracker.openbittorrent.com:6969/announce",
            "udp://open.tracker.cl:1337/announce", "udp://tracker.dler.org:6969/announce",
            "udp://explodie.org:6969/announce", "http://tracker.opentrackr.org:1337/announce"]
DHT_ROUTERS = [("router.bittorrent.com", 6881), ("dht.transmissionbt.com", 6881), ("router.utorrent.com", 6881)]


def ip_trackers(urls):
    """Tracker UDP/HTTP dengan nama yang dicari lewat DNS aman: provider yang membelokkan DNS tracker
    tidak bisa lagi membuat torrent tanpa peer. Tracker asli tetap dipakai juga."""
    import urllib.parse
    out = []
    if not doh_on():
        return out
    for u in urls:
        try:
            p = urllib.parse.urlsplit(u)
            if p.scheme not in ("udp", "http") or not p.hostname or not _doh_wanted(p.hostname):
                continue
            ips = doh_resolve(p.hostname, socket.AF_INET) or []
            if ips:
                out.append(urllib.parse.urlunsplit((p.scheme, "%s:%d" % (ips[0], p.port or (80 if p.scheme == "http" else 6969)),
                                                    p.path, p.query, "")))
        except Exception:
            pass
    return out


def dht_entry():
    """Titik awal DHT (lewat DNS aman) supaya aria2 bisa menemukan peer walau belum punya dht.dat."""
    for host, port in DHT_ROUTERS:
        try:
            ips = doh_resolve(host, socket.AF_INET) if doh_on() else None
            if ips:
                return "%s:%d" % (ips[0], port)
        except Exception:
            pass
    return "%s:%d" % DHT_ROUTERS[0]
_aria = {"p": None, "port": None, "secret": None}
_aria_lock = threading.Lock()
_RPC = urllib.request.build_opener(urllib.request.ProxyHandler({}))   # localhost: jangan lewat proxy


def _free_port():
    s = socket.socket()
    s.bind(("127.0.0.1", 0))
    port = s.getsockname()[1]
    s.close()
    return port


def rpc(method, *params, timeout=20):
    body = json.dumps({"jsonrpc": "2.0", "id": "g", "method": "aria2." + method,
                       "params": ["token:" + _aria["secret"]] + list(params)}).encode()
    req = urllib.request.Request("http://127.0.0.1:%d/jsonrpc" % _aria["port"], data=body,
                                 headers={"Content-Type": "application/json"})
    try:
        with _RPC.open(req, timeout=timeout) as r:
            res = json.loads(r.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        res = json.loads(e.read().decode("utf-8") or "{}")
    if res.get("error"):
        raise RuntimeError(res["error"].get("message") or "aria2 error")
    return res.get("result")


def _aria_stop():
    p = _aria.get("p")
    if p and p.poll() is None:
        try:
            rpc("shutdown", timeout=3)
            p.wait(5)
        except Exception:
            kill_tree(p)


atexit.register(_aria_stop)


def aria_start(seed=False):
    """Jalankan aria2 (sekali per helper). RPC hanya di 127.0.0.1 dan memakai kata sandi acak."""
    with _aria_lock:
        p = _aria["p"]
        if p and p.poll() is None:
            return
        exe = tools().get("aria2") or find_tool("aria2c")
        if not exe:
            raise RuntimeError("aria2 belum terpasang. Jalankan lagi helper\\install.bat dari paket terbaru.")
        os.makedirs(TOR_DIR, exist_ok=True)
        _aria["port"], _aria["secret"] = _free_port(), secrets.token_hex(16)
        args = [exe, "--no-conf=true", "--enable-rpc=true", "--rpc-listen-all=false",
                "--rpc-listen-port=%d" % _aria["port"], "--rpc-secret=" + _aria["secret"],
                "--rpc-allow-origin-all=false", "--rpc-max-request-size=32M", "--quiet=true",
                "--stop-with-process=%d" % os.getpid(), "--enable-dht=true", "--bt-enable-lpd=false",
                "--dht-file-path=" + os.path.join(TOR_DIR, "dht.dat"), "--dht-entry-point=" + dht_entry(),
                "--bt-tracker=" + ",".join(TRACKERS + ip_trackers(TRACKERS)),
                "--seed-time=0", "--file-allocation=none", "--auto-file-renaming=false", "--allow-overwrite=false",
                "--max-concurrent-downloads=8", "--check-certificate=true", "--follow-torrent=true",
                "--rpc-save-upload-metadata=false",
                # DNS publik untuk tracker: mengurangi kegagalan karena DNS provider yang memblokir situs torrent
                "--async-dns=true", "--async-dns-server=1.1.1.1,8.8.8.8,9.9.9.9"]
        log("aria2 start", exe)
        _aria["p"] = subprocess.Popen(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                                      stdin=subprocess.DEVNULL, **popen_kwargs())
        for _ in range(50):
            time.sleep(0.2)
            if _aria["p"].poll() is not None:
                raise RuntimeError("aria2 gagal berjalan (port bentrok atau diblokir antivirus/firewall).")
            try:
                rpc("getVersion", timeout=2)
                return
            except Exception:
                pass
        raise RuntimeError("aria2 tidak merespons.")


def _inside(path, folder):
    try:
        path, folder = os.path.realpath(path), os.path.realpath(folder)
        return os.path.commonpath([path, folder]) == folder and path != folder
    except ValueError:
        return False


def _gone(gid):
    """Hentikan unduhan di aria2 (file yang sudah terunduh tetap ada) dan tunggu sampai benar-benar berhenti."""
    try:
        rpc("forceRemove", gid)
    except Exception:
        pass
    for _ in range(50):
        try:
            if rpc("tellStatus", gid, ["status"])["status"] in ("removed", "complete", "error"):
                break
        except Exception:
            break
        time.sleep(0.2)
    try:
        rpc("removeDownloadResult", gid)
    except Exception:
        pass


def torrent_discard(meta_path):
    """Batal: hapus file setengah jadi milik torrent ini saja (hanya di dalam folder tujuannya)."""
    meta_path = os.path.realpath(str(meta_path or ""))
    if not (meta_path.endswith(".tmeta") and _inside(meta_path, TOR_DIR) and os.path.isfile(meta_path)):
        return
    try:
        with open(meta_path, encoding="utf-8") as f:
            meta = json.load(f)
    except Exception:
        meta = {}
    out_dir = meta.get("dir") or ""
    if out_dir and not meta.get("complete"):
        for fp in meta.get("files") or []:
            if _inside(fp, out_dir):
                drop(fp)
        if meta.get("name"):
            top = os.path.join(out_dir, safe_name(meta["name"]))
            drop(top + ".aria2")
            if os.path.isdir(top) and _inside(top, out_dir):
                for root, dirs, files in os.walk(top, topdown=False):   # hapus folder yang kini kosong
                    try:
                        os.rmdir(root)
                    except OSError:
                        pass
    tp = meta.get("torrent") or ""
    if tp and _inside(tp, TOR_DIR):
        drop(tp)
    drop(meta_path)


def _check_torrent(data):
    if not data or len(data) > 20 * 1024 * 1024 or not data.startswith(b"d") or b"4:info" not in data:
        raise RuntimeError("Link ini bukan file .torrent yang valid.")
    return data


class _MagnetFound(Exception):
    """Alamat .torrent ternyata mengalihkan ke link magnet (mis. link unduh Jackett/Prowlarr)."""
    def __init__(self, uri):
        super().__init__("magnet")
        self.uri = uri


class _MagnetCatch(_SafeRedirect):
    def http_error_302(self, req, fp, code, msg, headers):
        loc = (headers.get("Location") or headers.get("URI") or "").strip()
        if loc.lower().startswith("magnet:"):
            raise _MagnetFound(loc)
        return super().http_error_302(req, fp, code, msg, headers)
    http_error_301 = http_error_303 = http_error_307 = http_error_308 = http_error_302


_TOR_OPENER = urllib.request.build_opener(_MagnetCatch, urllib.request.HTTPSHandler(context=ssl.create_default_context()))


def _fetch_torrent(url, headers):
    """Ambil isi .torrent. Bila server mengalihkan ke link magnet, _MagnetFound dilempar (dipakai sebagai magnet)."""
    r = _TOR_OPENER.open(_req(check_url(url), headers), timeout=40)
    data = r.read(20 * 1024 * 1024 + 1)
    r.close()
    return _check_torrent(data)


def _given_torrent(m):
    """Isi .torrent yang sudah diambil browser (lolos blokir DNS provider): data base64 atau file unduhan browser."""
    if m.get("tdata"):
        return _check_torrent(base64.b64decode(str(m["tdata"])))
    p = str(m.get("tfile") or "")
    if is_network_path(p) or not os.path.isfile(p) or os.path.getsize(p) > 20 * 1024 * 1024:
        raise RuntimeError("File .torrent dari browser tidak ditemukan.")
    with open(p, "rb") as f:
        return _check_torrent(f.read())


def _save_torrent(data):
    os.makedirs(TOR_DIR, exist_ok=True)
    path = os.path.join(TOR_DIR, hashlib.sha1(data).hexdigest() + ".torrent")
    with open(path, "wb") as f:
        f.write(data)
    return path


def do_torrent(m):
    """Unduh torrent / magnet lewat aria2: pilih isi, progres, jeda/lanjut, batal, seeding opsional."""
    jid = m["id"]
    st = {"stop": None, "sel": None, "ev": threading.Event()}
    _files[jid] = st
    gid = None
    meta_path = os.path.join(TOR_DIR, re.sub(r"[^0-9a-z]", "", jid.lower())[:40] + ".tmeta")
    meta = None
    try:
        seed = m.get("seed") if m.get("seed") in ("r1", "r2") else "off"
        opts = {"seed-time": "0"} if seed == "off" else {"seed-ratio": "1.0" if seed == "r1" else "2.0", "seed-time": "240"}
        resume = m.get("resume_meta")
        if resume and os.path.isfile(resume) and _inside(resume, TOR_DIR):
            with open(resume, encoding="utf-8") as f:
                meta = json.load(f)
            meta_path = os.path.realpath(resume)
        out_dir = (meta or {}).get("dir") or os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
        if is_network_path(out_dir):
            raise RuntimeError("Lokasi jaringan tidak bisa dipakai demi keamanan.")
        os.makedirs(out_dir, exist_ok=True)
        send({"type": "progress", "id": jid, "pct": 0, "phase": "Menyiapkan torrent…"})
        aria_start()
        if meta:                                                     # lanjutkan: aria2 meneruskan dari file kontrol
            if not os.path.isfile(meta.get("torrent") or ""):
                raise RuntimeError("Data torrent untuk melanjutkan tidak ditemukan.")
            o = dict(opts, dir=out_dir, pause="true")
            if meta.get("iout"):
                o["index-out"] = meta["iout"]
            if meta.get("sel"):
                o["select-file"] = ",".join(str(i) for i in meta["sel"])
            if not os.path.isfile(os.path.join(out_dir, safe_name(meta.get("name") or "")) + ".aria2"):
                o["check-integrity"] = "true"      # file kontrol tidak ada (mis. sudah selesai saat dijeda): periksa isi file yang ada
            with open(meta["torrent"], "rb") as f:
                gid = rpc("addTorrent", base64.b64encode(f.read()).decode(), [], o)
            tpath = meta["torrent"]
        else:
            uri = str(m.get("url") or "").strip()
            pre = None
            if re.match(r"^https?://", uri, re.I) and not (m.get("tdata") or m.get("tfile")):
                send({"type": "progress", "id": jid, "pct": 0, "phase": "Mengambil file .torrent…"})
                try:
                    pre = _fetch_torrent(uri, m.get("headers") or {})
                except _MagnetFound as e:
                    uri = e.uri                          # link unduh dialihkan ke magnet: lanjut sebagai magnet
                    send({"type": "magnet", "id": jid, "url": uri if MAGNET_RE.match(uri) else ""})
            if MAGNET_RE.match(uri):
                if not BTIH_RE.search(uri):
                    raise RuntimeError("Link magnet tidak valid (tidak ada kode torrent).")
                mdir = os.path.join(TOR_DIR, "meta_" + re.sub(r"[^0-9a-z]", "", jid.lower())[:40])
                shutil.rmtree(mdir, ignore_errors=True)
                os.makedirs(mdir, exist_ok=True)
                import urllib.parse as _up
                own = [t for t in _up.parse_qs(_up.urlsplit(uri).query).get("tr", []) if re.match(r"^(udp|https?)://", t)][:30]
                trk = list(dict.fromkeys(TRACKERS + ip_trackers(TRACKERS) + ip_trackers(own)))
                g0 = rpc("addUri", [uri], dict(opts, dir=mdir, **{"bt-save-metadata": "true", "pause-metadata": "true",
                                                                  "bt-tracker": ",".join(trk)}))
                gid = g0
                t0 = time.time()
                while True:
                    if st["stop"]:
                        _gone(g0)
                        shutil.rmtree(mdir, ignore_errors=True)
                        send({"type": "cancelled", "id": jid})
                        return
                    s = rpc("tellStatus", g0, ["status", "followedBy", "errorMessage", "connections"])
                    if s.get("followedBy"):
                        gid = s["followedBy"][0]
                        break
                    if s["status"] == "error":
                        raise RuntimeError("Gagal mengambil info torrent: " + (s.get("errorMessage") or "tidak ada peer"))
                    if time.time() - t0 > 600:
                        _gone(g0)
                        raise RuntimeError("Tidak ada peer yang membagikan torrent ini (sudah dicoba 10 menit).")
                    conns = s.get("connections", "0")
                    hint = " Belum ada peer: torrent mungkin sudah mati, atau tracker diblokir provider (coba Cloudflare WARP)." \
                        if str(conns) == "0" and time.time() - t0 > 90 else ""
                    send({"type": "progress", "id": jid, "pct": 0,
                          "phase": "Mengambil info torrent dari peer… (%s koneksi)" % conns + hint})
                    time.sleep(1)
                for _ in range(30):                                  # tunggu file .torrent tersimpan
                    saved = glob.glob(os.path.join(mdir, "*.torrent"))
                    if saved:
                        break
                    time.sleep(0.2)
                try:
                    rpc("removeDownloadResult", g0)
                except Exception:
                    pass
                if not saved:
                    raise RuntimeError("Info torrent tidak tersimpan.")
                with open(saved[0], "rb") as f:
                    data = f.read()
                _gone(gid)                                           # unduhan lanjutan dibuat ulang di folder tujuan
                shutil.rmtree(mdir, ignore_errors=True)
                tpath = _save_torrent(data)
                gid = rpc("addTorrent", base64.b64encode(data).decode(), [], dict(opts, dir=out_dir, pause="true"))
            elif (m.get("tdata") or m.get("tfile")) and not uri:  # file .torrent dari komputer pengguna / dari SaveAll Desktop
                data = _given_torrent(m)
                tpath = _save_torrent(data)
                gid = rpc("addTorrent", base64.b64encode(data).decode(), [], dict(opts, dir=out_dir, pause="true"))
            elif re.match(r"^https?://", uri, re.I):
                send({"type": "progress", "id": jid, "pct": 0, "phase": "Mengambil file .torrent…"})
                data = _given_torrent(m) if (m.get("tdata") or m.get("tfile")) else (pre or _fetch_torrent(uri, m.get("headers") or {}))
                tpath = _save_torrent(data)
                gid = rpc("addTorrent", base64.b64encode(data).decode(), [], dict(opts, dir=out_dir, pause="true"))
            else:
                raise RuntimeError("Bukan link magnet atau file .torrent.")
        iout, where = _torrent_fix_paths(gid, out_dir)
        if (meta or {}).get("iout"):
            iout = meta["iout"]                    # lanjutkan: nama pengganti sudah dipasang saat menambah torrent
        elif iout:
            rpc("changeOption", gid, {"index-out": iout})
            log("torrent: nama diganti agar aman di Windows", iout[:5])
        s = rpc("tellStatus", gid, ["bittorrent", "infoHash"])
        name = safe_name(((s.get("bittorrent") or {}).get("info") or {}).get("name") or s.get("infoHash") or "torrent")
        files = rpc("getFiles", gid)
        sel = (meta or {}).get("sel")
        if not meta and len(files) > 1 and m.get("ask", True):
            lst = [{"i": int(f["index"]), "p": os.path.relpath(f["path"], out_dir)[:300] if f.get("path") else "",
                    "s": int(f["length"])} for f in files[:1000]]
            send({"type": "tfiles", "id": jid, "name": name, "files": lst, "more": max(0, len(files) - 1000)})
            st["ev"].wait(1800)
            if st["stop"]:
                _gone(gid)
                drop(tpath)
                send({"type": "cancelled", "id": jid})
                return
            if st["sel"] is None:
                _gone(gid)
                drop(tpath)
                raise RuntimeError("Waktu memilih isi torrent habis (30 menit). Silakan ulangi.")
            valid = {int(f["index"]) for f in files}
            sel = sorted({i for i in st["sel"] if i in valid})
            if not sel:
                raise RuntimeError("Tidak ada file yang dipilih.")
            if len(sel) < len(files):
                rpc("changeOption", gid, {"select-file": ",".join(map(str, sel))})
        files = rpc("getFiles", gid)
        chosen = [f for f in files if f.get("selected") == "true"]
        size = sum(int(f["length"]) for f in chosen)
        meta = {"torrent": tpath, "dir": out_dir, "sel": sel, "name": name, "iout": iout,
                "files": [where.get(int(f["index"]), f["path"]) for f in chosen if f.get("path")]}

        def save_meta():
            with open(meta_path, "w", encoding="utf-8") as f:
                json.dump(meta, f)
        save_meta()
        rpc("unpause", gid)
        target = where.get(int(chosen[0]["index"]), chosen[0]["path"]) if len(chosen) == 1 and chosen[0].get("path") else os.path.join(out_dir, name)
        send({"type": "started", "id": jid, "file": target, "meta": meta_path, "size": size, "conns": 0, "name": name})
        done_sent, speed, got = False, 0.0, 0
        while True:
            if st["stop"] == "pause" and not done_sent:
                try:
                    s0 = rpc("tellStatus", gid, ["status", "totalLength", "completedLength"])
                    if s0["status"] == "complete" or int(s0["totalLength"] or 0) and int(s0["completedLength"]) >= int(s0["totalLength"]):
                        st["stop"] = None                            # sudah selesai: abaikan jeda
                        continue
                except Exception:
                    pass
                _gone(gid)
                save_meta()
                s2 = size and min(100.0, got * 100.0 / size)
                send({"type": "paused", "id": jid, "pct": round(s2 or 0, 1), "meta": meta_path})
                return
            if st["stop"] == "cancel":
                _gone(gid)
                if done_sent:                                        # hanya berhenti berbagi; file tetap utuh
                    drop(tpath)
                else:
                    torrent_discard(meta_path)
                    send({"type": "cancelled", "id": jid})
                return
            try:
                s = rpc("tellStatus", gid, ["status", "totalLength", "completedLength", "downloadSpeed", "uploadSpeed",
                                            "connections", "numSeeders", "seeder", "errorMessage"])
            except Exception:
                if done_sent:
                    break
                raise
            if s["status"] == "error":
                em = s.get("errorMessage") or "kesalahan aria2"
                if re.search(r"already exist|exists", em, re.I):
                    em = "file dengan nama yang sama sudah ada di folder tujuan. Pindahkan/hapus dulu atau pilih folder lain."
                raise RuntimeError("Torrent gagal: " + em)
            if s["status"] == "removed":
                break
            total = int(s.get("totalLength") or 0) or size
            got = int(s.get("completedLength") or 0)
            speed = float(s.get("downloadSpeed") or 0)
            finished = s["status"] == "complete" or s.get("seeder") == "true" or (total and got >= total)
            if finished and not done_sent:
                done_sent = True
                meta["complete"] = True
                drop(meta_path)
                seeding = s["status"] != "complete" and seed != "off"
                send({"type": "done", "id": jid, "file": target, "size": total,
                      "warning": "Berbagi balik (seeding) berjalan di latar sampai rasio tercapai." if seeding else ""})
                if not seeding:
                    break
            if s["status"] == "complete":
                break
            if not done_sent:
                eta = int((total - got) / speed) if total and speed > 1 else None
                send({"type": "progress", "id": jid, "pct": round(got * 100.0 / total, 1) if total else 0,
                      "speed": fmt_size(speed) + "/s" if speed else "",
                      "eta": ("%d:%02d:%02d" % (eta // 3600, eta % 3600 // 60, eta % 60) if eta >= 3600 else "%d:%02d" % divmod(eta, 60))
                      if eta is not None and eta < 8640000 else "",
                      "phase": "Peer %s · Seed %s" % (s.get("connections", "0"), s.get("numSeeders", "0")),
                      "conns": int(s.get("connections") or 0), "got": got, "size": total})
            time.sleep(1)
        try:
            rpc("removeDownloadResult", gid)
        except Exception:
            pass
        drop(tpath)
    except Exception as e:
        log("torrent error", jid, traceback.format_exc())
        if re.search(r"already registered", str(e), re.I):
            e = RuntimeError("Torrent yang sama sedang diunduh (lihat daftar unduhan).")
        resumable = bool(meta and gid and os.path.isfile(meta_path))
        if gid and resumable:
            _gone(gid)
        send({"type": "error", "id": jid, "msg": str(e), "resumable": resumable, "meta": meta_path if resumable else None})
    finally:
        _files.pop(jid, None)


def cmd_tselect(m):
    """Pilihan isi torrent dari pengguna (daftar nomor file)."""
    st = _files.get(m.get("id"))
    if not st or "ev" not in st:
        raise RuntimeError("Torrent ini tidak sedang menunggu pilihan.")
    sel = m.get("sel")
    if not isinstance(sel, list) or not all(isinstance(i, int) and 0 < i < 100000 for i in sel):
        raise RuntimeError("Pilihan tidak valid.")
    st["sel"] = sel[:100000]
    st["ev"].set()
    return {}


# ================================================================ cadangan riwayat & pengaturan
STATE_FILE = os.path.join(DATA, "state.json")
STATE_MAX = 8 * 1024 * 1024


def cmd_state_get(m):
    """Cadangan riwayat & pengaturan SaveAll (dipulihkan bila add-on dipasang ulang)."""
    try:
        with open(STATE_FILE, encoding="utf-8") as f:
            st = json.load(f)
        return {"state": st if isinstance(st, dict) else {}}
    except (OSError, ValueError):
        return {"state": {}}


def cmd_state_put(m):
    st = m.get("state")
    if not isinstance(st, dict):
        raise RuntimeError("Data cadangan tidak valid.")
    data = json.dumps(st, ensure_ascii=False)
    if len(data) > STATE_MAX:
        raise RuntimeError("Data cadangan terlalu besar.")
    tmp = STATE_FILE + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        f.write(data)
    os.replace(tmp, STATE_FILE)        # tulis utuh atau tidak sama sekali
    return {"saved": True}


def cmd_savedata(m):
    """Simpan data (mis. gambar blob/data: dari halaman) ke folder tujuan."""
    out_dir = os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
    os.makedirs(out_dir, exist_ok=True)
    head, b64 = m["data"].split(",", 1)
    ext = mimetypes.guess_extension(head[5:].split(";")[0]) or ""
    name = safe_name(m.get("filename") or ("gambar" + ext))
    path = unique_path(out_dir, name if os.path.splitext(name)[1] else name + ext)
    with open(path, "wb") as f:
        f.write(base64.b64decode(b64))
    if m.get("conv"):
        path = conv_image(path, m.get("conv"))
    return {"file": path}


PS_PICK = r"""
Add-Type -AssemblyName System.Windows.Forms
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$owner = New-Object System.Windows.Forms.Form
$owner.TopMost = $true; $owner.ShowInTaskbar = $false; $owner.Opacity = 0
$owner.StartPosition = 'CenterScreen'; $owner.Size = New-Object System.Drawing.Size(1,1)
$owner.Show(); $owner.Activate()
$d = New-Object System.Windows.Forms.FolderBrowserDialog
$d.Description = 'SaveAll - pilih folder untuk menyimpan video'
$d.ShowNewFolderButton = $true
if ($env:VG_INITIAL -and (Test-Path -LiteralPath $env:VG_INITIAL)) { $d.SelectedPath = $env:VG_INITIAL }
if ($d.ShowDialog($owner) -eq [System.Windows.Forms.DialogResult]::OK) { Write-Output $d.SelectedPath }
$owner.Close()
"""

MAC_PICK = (
    'set p to system attribute "VG_INITIAL"\n'
    'try\n'
    '  set f to choose folder with prompt "SaveAll - pilih folder untuk menyimpan video" default location (POSIX file p)\n'
    'on error number n\n'
    '  if n is -128 then error number -128\n'
    '  set f to choose folder with prompt "SaveAll - pilih folder untuk menyimpan video"\n'
    'end try\n'
    'POSIX path of f'
)


def cmd_pickdir(m):
    """Buka jendela pilih folder bawaan sistem. Mengembalikan {dir} atau {cancelled: True}."""
    initial = os.path.expanduser((m.get("initial") or "").strip()) or default_dir()
    if not os.path.isdir(initial):
        initial = os.path.expanduser("~")
    env = dict(os.environ, VG_INITIAL=initial)
    kw = {"capture_output": True, "text": True, "encoding": "utf-8", "errors": "replace",
          "env": env, "stdin": subprocess.DEVNULL, "timeout": 900}
    if IS_WIN:
        r = subprocess.run(["powershell", "-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-Command", PS_PICK],
                           creationflags=0x08000000, **kw)
        out = r.stdout.strip().splitlines()[-1].strip() if r.stdout.strip() else ""
    elif sys.platform == "darwin":
        r = subprocess.run(["osascript", "-e", MAC_PICK], **kw)
        out = r.stdout.strip() if r.returncode == 0 else ""
    else:
        out = ""
        if shutil.which("zenity"):
            r = subprocess.run(["zenity", "--file-selection", "--directory",
                                "--title=SaveAll - pilih folder simpan", "--filename=" + initial.rstrip("/") + "/"], **kw)
            out = r.stdout.strip() if r.returncode == 0 else ""
        elif shutil.which("kdialog"):
            r = subprocess.run(["kdialog", "--getexistingdirectory", initial], **kw)
            out = r.stdout.strip() if r.returncode == 0 else ""
        else:
            try:
                import tkinter
                from tkinter import filedialog
                root = tkinter.Tk(); root.withdraw(); root.attributes("-topmost", True)
                out = filedialog.askdirectory(initialdir=initial, title="SaveAll - pilih folder simpan") or ""
                root.destroy()
            except Exception:
                raise RuntimeError("Jendela pilih folder tidak tersedia. Pasang zenity, atau isi folder di Pengaturan.")
    if not out:
        return {"cancelled": True}
    out = os.path.normpath(out)
    if not os.path.isdir(out):
        raise RuntimeError("Folder tidak ditemukan: " + out)
    return {"dir": out}


RISKY_EXT = {".exe", ".msi", ".bat", ".cmd", ".com", ".ps1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".scr",
             ".pif", ".jar", ".lnk", ".reg", ".hta", ".cpl", ".sh", ".command", ".app", ".dmg", ".pkg", ".deb", ".appimage"}


def is_network_path(p):
    """Lokasi jaringan (\\\\server\\share, //server) tidak dibuka: mencegah kebocoran login Windows (NTLM)."""
    return str(p or "").startswith(("\\\\", "//"))


def cmd_openfile(m):
    """Buka file hasil unduhan dengan aplikasi bawaan. File program (exe, msi, skrip, dll)
    TIDAK dijalankan otomatis: foldernya saja yang dibuka, demi keamanan."""
    path = (m.get("path") or "").strip()
    if is_network_path(path):
        raise RuntimeError("Lokasi jaringan tidak dibuka demi keamanan.")
    if not path or not os.path.isfile(path):
        raise RuntimeError("File tidak ditemukan (mungkin sudah dipindah atau dihapus).")
    if os.path.splitext(path)[1].lower() in RISKY_EXT:
        cmd_open({"path": path})
        return {"revealed": True}
    if IS_WIN:
        os.startfile(path)
    elif sys.platform == "darwin":
        subprocess.Popen(["open", path])
    else:
        subprocess.Popen(["xdg-open", path])
    return {"revealed": False}


def cmd_open(m):
    path = (m.get("path") or "").strip()
    target_dir = os.path.expanduser((m.get("dir") or "").strip()) or default_dir()
    if is_network_path(path) or is_network_path(target_dir):
        raise RuntimeError("Lokasi jaringan tidak dibuka demi keamanan.")
    if path and os.path.isfile(path):
        if IS_WIN:
            subprocess.Popen(["explorer", "/select,", path])
        elif sys.platform == "darwin":
            subprocess.Popen(["open", "-R", path])
        else:
            subprocess.Popen(["xdg-open", os.path.dirname(path)])
        return {}
    d = path if path and os.path.isdir(path) else target_dir
    os.makedirs(d, exist_ok=True)
    if IS_WIN:
        os.startfile(d)
    elif sys.platform == "darwin":
        subprocess.Popen(["open", d])
    else:
        subprocess.Popen(["xdg-open", d])
    return {}


def cmd_update(m):
    if PKGS:                                    # SaveAll Desktop (Python embeddable tanpa pip)
        os.makedirs(PKGS, exist_ok=True)
        r = run([sys.executable, os.path.join(HERE, "paket.py"), "--target", PKGS, "yt-dlp", "gallery-dl"], 600)
    else:
        r = run([sys.executable, "-m", "pip", "install", "-U", "yt-dlp[default]", "gallery-dl"], 400)
    _cache.pop("gdl", None)
    _cache.pop("ver", None)
    _cache.pop("jsr", None)
    _cache.pop("tools", None)
    if r.returncode != 0:
        raise RuntimeError(last_error(r.stderr or r.stdout))
    return {"ytdlp": ytdlp_version()}


# ---------------------------------------------------------------- cari torrent
# Sumber: Internet Archive (bawaan, konten legal/domain publik) dan indexer Torznab milik pengguna
# (Jackett / Prowlarr). Helper hanya membaca hasil pencarian; unduhan tetap lewat alur torrent biasa.
TS_MAX_BYTES = 5_000_000
TS_MAX_RESULTS = 100


def _ts_get(url, timeout=20):
    import urllib.parse
    if urllib.parse.urlparse(url).scheme not in ("http", "https"):
        raise RuntimeError("Alamat sumber harus http/https.")
    r = _open(_req(url, {"Accept": "application/json, application/xml, text/xml, */*"}), timeout=timeout)
    try:
        data = r.read(TS_MAX_BYTES + 1)
    finally:
        r.close()
    if len(data) > TS_MAX_BYTES:
        raise RuntimeError("Jawaban sumber terlalu besar.")
    return data


def _ts_link_ok(u):
    u = str(u or "").strip()
    return u if re.match(r"^(magnet:\?|https?://)\S+$", u, re.I) and len(u) <= 8000 else ""


def _ts_ia(q):
    import urllib.parse
    url = ("https://archive.org/advancedsearch.php?q=" + urllib.parse.quote(q) +
           "&fl[]=identifier&fl[]=title&fl[]=item_size&fl[]=downloads&fl[]=publicdate&fl[]=mediatype"
           "&rows=60&page=1&output=json&sort[]=downloads+desc")
    d = json.loads(_ts_get(url).decode("utf-8", "replace"))
    out = []
    for it in (d.get("response") or {}).get("docs") or []:
        ident = str(it.get("identifier") or "")
        if not re.match(r"^[A-Za-z0-9._-]{1,200}$", ident):
            continue
        title = it.get("title")
        title = title[0] if isinstance(title, list) and title else title
        out.append({"name": str(title or ident)[:300], "size": int(it.get("item_size") or 0) or None,
                    "seeders": None, "leechers": None, "peers": None, "date": str(it.get("publicdate") or "")[:10],
                    "link": "https://archive.org/download/%s/%s_archive.torrent" % (ident, ident),
                    "page": "https://archive.org/details/" + ident, "kind": str(it.get("mediatype") or ""),
                    "src": "Internet Archive"})
    return out


def _ts_torznab(src, q):
    import urllib.parse
    import xml.etree.ElementTree as ET
    base = str(src.get("url") or "").strip()
    if not re.match(r"^https?://[^\s]+$", base, re.I):
        raise RuntimeError("Alamat Torznab tidak valid.")
    path = base.split("?")[0].rstrip("/")
    base = base if path.endswith("/api") else path + "/api" + (("?" + base.split("?", 1)[1]) if "?" in base else "")   # Jackett/Prowlarr: .../api
    sep = "&" if "?" in base else "?"
    url = base + sep + "t=search&q=" + urllib.parse.quote(q) + "&limit=" + str(TS_MAX_RESULTS)
    if src.get("key"):
        url += "&apikey=" + urllib.parse.quote(str(src["key"]))
    data = _ts_get(url, 40)
    if b"<!DOCTYPE" in data[:300].upper() or b"<!ENTITY" in data.upper():
        raise RuntimeError("Jawaban Torznab tidak valid.")         # tolak DTD/entity (cegah serangan XML)
    root = ET.fromstring(data)
    if root.tag == "error":
        raise RuntimeError("Torznab: " + (root.get("description") or "error"))
    name = str(src.get("name") or urllib.parse.urlparse(base).hostname or "Torznab")[:40]
    out = []
    for it in root.iter("item"):
        attrs = {}
        for a in it:
            if a.tag.endswith("}attr") or a.tag == "attr":
                attrs[a.get("name")] = a.get("value")
        enc = it.find("enclosure")
        link = _ts_link_ok(attrs.get("magneturl")) or _ts_link_ok(it.findtext("link")) or \
            _ts_link_ok(enc.get("url") if enc is not None else "")
        if not link:
            continue
        def num(v):
            try:
                return int(float(v))
            except (TypeError, ValueError):
                return None
        size = num(it.findtext("size")) or num(attrs.get("size")) or (num(enc.get("length")) if enc is not None else None)
        seed, peers = num(attrs.get("seeders")), num(attrs.get("peers"))
        leech = num(attrs.get("leechers"))
        if leech is None and seed is not None and peers is not None:
            leech = max(0, peers - seed)          # Torznab: peers = seeder + leecher
        out.append({"name": (it.findtext("title") or "")[:300], "size": size, "seeders": seed, "leechers": leech,
                    "peers": peers, "date": (it.findtext("pubDate") or "")[:16],
                    "link": link, "page": _ts_link_ok(it.findtext("comments")) or _ts_link_ok(it.findtext("guid")),
                    "kind": it.findtext("category") or "", "src": name, "via": it.findtext("jackettindexer") or ""})
    return out[:TS_MAX_RESULTS]


def cmd_tsearch(m):
    q = re.sub(r"\s+", " ", str(m.get("q") or "")).strip()[:200]
    if len(q) < 2:
        raise RuntimeError("Ketik minimal 2 huruf.")
    srcs = [s for s in (m.get("sources") or []) if isinstance(s, dict)][:6]
    results, errors, lock = [], [], threading.Lock()

    def run_src(s):
        label = "Internet Archive" if s.get("type") == "ia" else str(s.get("name") or s.get("url") or "Torznab")[:40]
        try:
            r = _ts_ia(q) if s.get("type") == "ia" else _ts_torznab(s, q)
            with lock:
                results.extend(r)
        except Exception as e:
            log("tsearch", label, e)
            with lock:
                errors.append("%s: %s" % (label, str(e)[:160]))

    ts = [threading.Thread(target=run_src, args=(s,), daemon=True) for s in srcs]
    for t in ts:
        t.start()
    for t in ts:
        t.join(45)
    return {"results": results, "errors": errors}


def cmd_config(m):
    """Pengaturan dari ekstensi: DNS aman (DoH) on/off. Ikut ke yt-dlp/gallery-dl lewat variabel lingkungan."""
    if "doh" in m:
        os.environ["SAVEALL_DOH"] = "1" if m.get("doh") else "0"
    return {"doh": os.environ.get("SAVEALL_DOH", "1") != "0", "doh_ok": os.environ.get("SAVEALL_DOH_OK", "1") != "0"}


# ---------------- AllDebrid: torrent diunduh di server AllDebrid, lalu hasilnya diunduh ke komputer ----------------
AD_API = "https://api.alldebrid.com"
AD_KEY_RE = re.compile(r"^[A-Za-z0-9]{10,80}$")
AD_ERR = {
    "AUTH_BAD_APIKEY": "API key AllDebrid salah. Periksa lagi di Pengaturan SaveAll.",
    "AUTH_MISSING_APIKEY": "API key AllDebrid belum diisi di Pengaturan SaveAll.",
    "AUTH_BLOCKED": "AllDebrid memblokir API key ini (geo/IP). Buka alldebrid.com, login, lalu setujui akses dari lokasi baru.",
    "AUTH_USER_BANNED": "Akun AllDebrid ini diblokir.",
    "MAGNET_MUST_BE_PREMIUM": "Fitur torrent AllDebrid hanya untuk akun premium.",
    "MUST_BE_PREMIUM": "Fitur ini hanya untuk akun premium AllDebrid.",
    "MAGNET_TOO_MANY_ACTIVE": "Terlalu banyak torrent aktif di AllDebrid (maks. 30). Hapus sebagian di alldebrid.com.",
    "MAGNET_INVALID_FILE": "AllDebrid menolak file .torrent ini (tidak valid).",
    "MAGNET_INVALID_URI": "AllDebrid menolak link magnet ini (tidak valid).",
    "MAGNET_NO_SERVER": "Server AllDebrid sedang penuh. Coba lagi beberapa menit lagi.",
    "MAGNET_FILE_UPLOAD_FAILED": "Gagal mengirim file .torrent ke AllDebrid. Coba lagi.",
    "LINK_DOWN": "File sudah tidak tersedia (dihapus atau link salah).",
    "LINK_ERROR": "AllDebrid gagal membuka link ini.",
    "LINK_HOST_FULL": "Server AllDebrid untuk situs ini sedang penuh. Coba lagi beberapa menit lagi.",
    "LINK_IS_MISSING": "Link kosong.",
    "LINK_TEMPORARY_UNAVAILABLE": "Link ini sementara tidak tersedia di AllDebrid. Coba lagi nanti.",
    "LINK_HOST_UNAVAILABLE": "Situs ini sedang tidak tersedia di AllDebrid. Coba lagi nanti.",
    "LINK_NOT_SUPPORTED": "Link ini tidak didukung AllDebrid.",
    "LINK_PASS_PROTECTED": "Link ini dilindungi kata sandi.",
    "LINK_HOST_NOT_SUPPORTED": "Situs ini tidak didukung AllDebrid.",
    "LINK_HOST_LIMIT_REACHED": "Batas unduhan harian AllDebrid untuk sumber ini tercapai.",
}
AD_FAIL = {5: "AllDebrid gagal mengunggah hasil torrent.", 6: "AllDebrid gagal membuka arsip.",
           7: "Torrent tidak mulai terunduh di AllDebrid dalam 20 menit (tidak ada peer).",
           8: "File torrent terlalu besar untuk akun AllDebrid ini.", 9: "Terjadi kesalahan di server AllDebrid.",
           10: "Torrent di AllDebrid butuh lebih dari 72 jam, dihentikan.", 11: "File torrent sudah dihapus di AllDebrid.",
           12: "AllDebrid gagal memproses torrent.", 13: "AllDebrid gagal memproses torrent.",
           14: "AllDebrid tidak bisa menghubungi tracker torrent ini.",
           15: "Tidak ada peer yang membagikan torrent ini (juga dari server AllDebrid)."}


class _NoRedirect(urllib.request.HTTPRedirectHandler):
    """API AllDebrid tidak boleh dialihkan ke alamat lain (API key ikut terkirim)."""
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        raise RuntimeError("AllDebrid mengalihkan permintaan ke alamat lain; dibatalkan demi keamanan API key.")


_AD_OPENER = urllib.request.build_opener(_NoRedirect, urllib.request.HTTPSHandler(context=ssl.create_default_context()))


def _ad(path, key, fields=None, files=None, timeout=40, get=False):
    """Panggil API AllDebrid (POST). Hanya ke api.alldebrid.com, kunci lewat header Authorization."""
    if not AD_KEY_RE.match(key or ""):
        raise RuntimeError(AD_ERR["AUTH_MISSING_APIKEY"] if not key else AD_ERR["AUTH_BAD_APIKEY"])
    headers = {"Authorization": "Bearer " + key, "User-Agent": "SaveAll/" + HOST_VERSION, "Accept": "application/json"}
    if files:
        bnd = "----SaveAll" + uuid.uuid4().hex
        parts = []
        for k, v in (fields or []):
            parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"\r\n\r\n%s\r\n" % (bnd, k, v)).encode())
        for k, fname, data in files:
            parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"; filename=\"%s\"\r\n"
                          "Content-Type: application/x-bittorrent\r\n\r\n" % (bnd, k, fname)).encode() + data + b"\r\n")
        body = b"".join(parts) + ("--%s--\r\n" % bnd).encode()
        headers["Content-Type"] = "multipart/form-data; boundary=" + bnd
    elif get:
        body = None
        if fields:
            path += "?" + urllib.parse.urlencode(fields, doseq=True)
    else:
        body = urllib.parse.urlencode(fields or [], doseq=True).encode()
        headers["Content-Type"] = "application/x-www-form-urlencoded"
    req = urllib.request.Request(AD_API + path, data=body, headers=headers, method="GET" if get else "POST")
    try:
        with _AD_OPENER.open(req, timeout=timeout) as r:
            res = json.loads(r.read(4_000_000).decode("utf-8", "replace"))
    except urllib.error.HTTPError as e:
        try:
            res = json.loads(e.read(200_000).decode("utf-8", "replace"))
        except Exception:
            raise RuntimeError("AllDebrid menjawab HTTP %s." % e.code)
    except (urllib.error.URLError, socket.timeout, OSError) as e:
        raise RuntimeError("Tidak bisa menghubungi AllDebrid (%s). Periksa internet, atau coba Cloudflare WARP." % getattr(e, "reason", e))
    if res.get("status") != "success":
        err = res.get("error") or {}
        raise RuntimeError(AD_ERR.get(err.get("code"), "AllDebrid: " + str(err.get("message") or err.get("code") or "gagal")))
    return res.get("data") or {}


def cmd_adcheck(m):
    """Cek API key AllDebrid: nama akun & status premium."""
    u = (_ad("/v4/user", str(m.get("apikey") or "").strip()).get("user") or {})
    return {"user": str(u.get("username") or ""), "premium": bool(u.get("isPremium")),
            "until": int(u.get("premiumUntil") or 0)}


def cmd_adhosts(m):
    """Daftar domain situs file hosting yang didukung AllDebrid untuk akun ini (Rapidgator, 1fichier, ...)."""
    hosts = _ad("/v4.1/user/hosts", str(m.get("apikey") or "").strip(), get=True).get("hosts") or {}
    doms = set()
    for h in (hosts.values() if isinstance(hosts, dict) else hosts):
        if not isinstance(h, dict) or h.get("status") is False:
            continue
        for d in h.get("domains") or []:
            d = str(d).strip().lower().lstrip(".")
            if re.match(r"^[a-z0-9.-]{3,80}$", d) and "." in d:
                doms.add(d)
    return {"domains": sorted(doms)[:5000]}


def cmd_adunlock(m):
    """Buka link file hosting (mis. Rapidgator) lewat AllDebrid -> link unduhan langsung (https)."""
    url = str(m.get("url") or "").strip()
    if not re.match(r"^https?://", url, re.I) or len(url) > 2000:
        raise RuntimeError("Link tidak valid.")
    fields = [("link", url)] + ([("password", str(m["password"])[:200])] if m.get("password") else [])
    key = str(m.get("apikey") or "").strip()
    d = _ad("/v4/link/unlock", key, fields)
    direct, fname, fsize = d.get("link"), d.get("filename"), d.get("filesize")
    if not direct and d.get("delayed"):
        direct, fname, fsize = _ad_unlock(key, url, {"stop": None})
    if not direct:
        raise RuntimeError("AllDebrid tidak memberi link unduhan untuk link ini.")
    if not re.match(r"^https://", direct, re.I):
        raise RuntimeError("Link unduhan dari AllDebrid tidak aman (bukan https).")
    return {"url": direct, "filename": safe_name(fname) if fname else "", "size": int(fsize or 0), "host": str(d.get("host") or "")}


def _ad_flatten(nodes, base=()):
    """Pohon file AllDebrid (n=nama, s=ukuran, l=link, e=isi folder) -> daftar (bagian path aman, ukuran, link)."""
    out = []
    for n in nodes or []:
        name = win_part(str(n.get("n") or "file"))
        if n.get("e") is not None:
            out += _ad_flatten(n["e"], base + (name,))
        elif n.get("l"):
            out.append((base + (name,), int(n.get("s") or 0), str(n["l"])))
    return out


def _ad_unlock(key, link, st):
    d = _ad("/v4/link/unlock", key, [("link", link)])
    if d.get("link"):
        return d["link"], d.get("filename"), d.get("filesize")
    if d.get("delayed"):                                   # link sedang disiapkan AllDebrid
        for _ in range(120):
            if st["stop"]:
                return None, None, None
            time.sleep(3)
            r = _ad("/v4/link/delayed", key, [("id", d["delayed"])])
            if int(r.get("status") or 0) == 2 and r.get("link"):
                return r["link"], d.get("filename"), d.get("filesize")
            if int(r.get("status") or 0) == 3:
                break
    raise RuntimeError("AllDebrid tidak memberi link unduhan untuk " + str(d.get("filename") or "file ini") + ".")


_AD_ACTIVE = {}                 # id torrent di AllDebrid -> id unduhan SaveAll yang sedang menunggunya
_AD_LOCK = threading.Lock()


def do_debrid(m):
    """Kirim torrent/magnet ke AllDebrid, tunggu selesai di server mereka, lalu kirim link unduhan langsung
    ke extension (diunduh sebagai unduhan file biasa dengan beberapa koneksi)."""
    jid = m["id"]
    st = {"stop": None}
    _files[jid] = st
    key = str(m.get("apikey") or "").strip()
    mid = None
    try:
        send({"type": "progress", "id": jid, "pct": 0, "phase": "Mengirim torrent ke AllDebrid…"})
        uri = str(m.get("url") or "").strip()
        data = None
        rm = m.get("resume_meta")
        if rm and os.path.isfile(rm) and _inside(rm, TOR_DIR):          # torrent yang tadinya diunduh sendiri
            with open(rm, encoding="utf-8") as f:
                tp = json.load(f).get("torrent") or ""
            if tp and _inside(tp, TOR_DIR) and os.path.isfile(tp):
                with open(tp, "rb") as f:
                    data = _check_torrent(f.read())
        if data is None and (m.get("tdata") or m.get("tfile")):
            data = _given_torrent(m)
        if data is None and re.match(r"^https?://", uri, re.I):
            try:
                data = _fetch_torrent(uri, m.get("headers") or {})
            except _MagnetFound as e:
                uri = e.uri
        if data is not None:
            f0 = (_ad("/v4/magnet/upload/file", key, files=[("files[]", "torrent.torrent", data)]).get("files") or [{}])[0]
        elif MAGNET_RE.match(uri) and BTIH_RE.search(uri):
            f0 = (_ad("/v4/magnet/upload", key, [("magnets[]", uri)]).get("magnets") or [{}])[0]
        else:
            raise RuntimeError("Bukan link magnet atau file .torrent.")
        if f0.get("error"):
            err = f0["error"]
            raise RuntimeError(AD_ERR.get(err.get("code"), "AllDebrid: " + str(err.get("message") or "gagal")))
        mid = f0.get("id")
        if not mid:
            raise RuntimeError("AllDebrid tidak menerima torrent ini.")
        name = str(f0.get("name") or f0.get("filename") or "Torrent")
        with _AD_LOCK:                                                  # torrent yang sama dikirim dua kali: cukup satu
            other = _AD_ACTIVE.get(mid)
            if other and other in _files:
                mid = None                                              # jangan hapus torrent milik unduhan yang lain
                send({"type": "debrid_dup", "id": jid, "of": other})
                return
            _AD_ACTIVE[mid] = jid
        send({"type": "debrid_up", "id": jid, "name": name, "size": int(f0.get("size") or 0)})
        last = 0
        while True:                                                     # tunggu selesai di server AllDebrid
            if st["stop"]:
                try:
                    _ad("/v4/magnet/delete", key, [("id", mid)])
                except Exception:
                    pass
                send({"type": "cancelled", "id": jid})
                return
            if time.time() - last >= 3:
                last = time.time()
                mg = _ad("/v4.1/magnet/status", key, [("id", mid)]).get("magnets") or {}
                if isinstance(mg, list):
                    mg = mg[0] if mg else {}
                code = int(mg.get("statusCode") or 0)
                size, got = int(mg.get("size") or 0), int(mg.get("downloaded") or 0)
                name = str(mg.get("filename") or name)
                if code == 4:
                    break
                if code >= 5:
                    raise RuntimeError(AD_FAIL.get(code, "AllDebrid gagal: " + str(mg.get("status") or code)))
                pct = round(got * 100 / size, 1) if size else 0
                spd = int(mg.get("downloadSpeed") or 0)
                what = {0: "antre", 1: "mengunduh", 2: "memproses", 3: "menyiapkan file"}.get(code, "memproses")
                send({"type": "progress", "id": jid, "pct": min(pct, 99.9) if code == 1 else pct, "size": size,
                      "speed": ("%.1f MB/s" % (spd / 1e6)) if spd else "",
                      "phase": "AllDebrid %s di server: %s%% · %s seeder" % (what, pct, int(mg.get("seeders") or 0))})
            time.sleep(0.5)
        send({"type": "progress", "id": jid, "pct": 100, "phase": "Selesai di AllDebrid, menyiapkan link unduhan…"})
        mf = (_ad("/v4/magnet/files", key, [("id[]", mid)]).get("magnets") or [{}])[0]
        items = _ad_flatten(mf.get("files") or [])
        if not items:
            raise RuntimeError("AllDebrid tidak memberi daftar file torrent ini.")
        top = win_part(name)
        out = []
        for i, (parts, size, link) in enumerate(items[:200]):
            if st["stop"]:
                send({"type": "cancelled", "id": jid})
                return
            send({"type": "progress", "id": jid, "pct": 100, "phase": "Menyiapkan link %d dari %d…" % (i + 1, len(items))})
            direct, fname, fsize = _ad_unlock(key, link, st)
            if not direct:
                send({"type": "cancelled", "id": jid})
                return
            if not re.match(r"^https://", direct, re.I):
                raise RuntimeError("Link unduhan dari AllDebrid tidak aman (bukan https).")
            sub = list(parts[:-1])
            if len(items) > 1 and (not sub or sub[0] != top):
                sub = [top] + sub                                       # banyak file: simpan dalam satu folder
            out.append({"url": direct, "name": parts[-1], "sub": "/".join(sub), "size": int(fsize or size or 0)})
        send({"type": "debrid_done", "id": jid, "name": name, "files": out})
    except Exception as e:
        log("debrid error", traceback.format_exc())
        send({"type": "error", "id": jid, "msg": str(e)})
    finally:
        with _AD_LOCK:
            if mid is not None and _AD_ACTIVE.get(mid) == jid:
                _AD_ACTIVE.pop(mid, None)
        _files.pop(jid, None)


HANDLERS = {"deskadd": cmd_deskadd, "adcheck": cmd_adcheck, "adhosts": cmd_adhosts, "adunlock": cmd_adunlock, "config": cmd_config, "tsearch": cmd_tsearch, "ping": cmd_ping, "info": cmd_info, "open": cmd_open, "update": cmd_update, "pickdir": cmd_pickdir,
            "savedata": cmd_savedata, "openfile": cmd_openfile, "tselect": cmd_tselect,
            "state_get": cmd_state_get, "state_put": cmd_state_put}
JOBS = {"download": do_download, "file": do_file, "images": do_images, "gallery": do_gallery, "torrent": do_torrent, "debrid": do_debrid}


def handle_request(m):
    rid = m.get("rid")
    try:
        res = HANDLERS[m["cmd"]](m) or {}
        send({"rid": rid, **res})
    except Exception as e:
        log("request error", m.get("cmd"), traceback.format_exc())
        send({"rid": rid, "error": str(e)})


def main():
    log("host start", HOST_VERSION, sys.executable)
    threading.Thread(target=doh_check, daemon=True).start()
    workers = []
    while True:
        try:
            m = read_msg()
        except Exception:
            log("read error", traceback.format_exc())
            break
        if m is None:
            break
        cmd = m.get("cmd")
        if cmd in JOBS:
            t = threading.Thread(target=JOBS[cmd], args=(m,))  # non-daemon: selesai walau browser ditutup
            t.start()
            workers.append(t)
        elif cmd == "cancel":
            cmd_cancel(m)
        elif cmd == "pause":
            cmd_pause(m)
        elif cmd in HANDLERS:
            threading.Thread(target=handle_request, args=(m,), daemon=True).start()
        else:
            send({"rid": m.get("rid"), "error": "unknown command"})
    log("host stdin closed, waiting for downloads")
    for t in workers:
        t.join()


if __name__ == "__main__":
    main()
