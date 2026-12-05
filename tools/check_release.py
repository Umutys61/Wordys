"""Wordys Android yayın ayarlarını derleme yapmadan denetler."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from urllib.error import URLError
from urllib.request import urlopen


# 31 Ağustos 2026'dan itibaren telefon uygulamalarının yeni yayın ve güncellemeleri:
# https://support.google.com/googleplay/android-developer/answer/11926878
PLAY_MIN_TARGET = 36
PACKAGE = "com.umutys.wordys"
GOOGLE_TEST_PUBLISHER = "3940256099942544"
LIVE_ADS_DEFINE = "WORDYS_LIVE_ADS"
PRIVACY_URL = "https://umutys61.github.io/Wordys/privacy/"
ROOT = Path(__file__).resolve().parents[1]


def scalar(settings, key, indent=2):
    match = re.search(rf"^ {{{indent}}}{re.escape(key)}:[ \t]*([^\r\n]*)", settings, re.M)
    return match[1].strip().strip("'\"") if match else ""


def number(value):
    return int(value) if re.fullmatch(r"[0-9]+", value) else None


def installed_sdk():
    version = scalar((ROOT / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8-sig"),
                     "m_EditorVersion", indent=0)
    platforms = (Path(os.environ.get("ProgramFiles", r"C:\Program Files"))
                 / "Unity/Hub/Editor" / version / "Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platforms")
    if not platforms.is_dir():
        return None
    return max((int(match[1]) for path in platforms.iterdir()
                if path.is_dir() and (match := re.fullmatch(r"android-([0-9]+)", path.name))),
               default=None)


def check_settings(report, last_code):
    settings = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8-sig")
    identifiers = re.search(r"^  applicationIdentifier:[ \t]*\n((?:^ {4}[^\n]*\n?)*)", settings, re.M)
    package = scalar(identifiers[1], "Android", indent=4) if identifiers else ""
    if package == PACKAGE:
        report("TAMAM", f"Android paket adı {package}")
    elif package.endswith(".dev"):
        report("HATA", "Android paket adı .dev ile bitiyor (test derlemesi ayarı)")
    else:
        report("HATA", f"Android paket adı {PACKAGE} olmalı")

    version = scalar(settings, "bundleVersion")
    code = number(scalar(settings, "AndroidBundleVersionCode"))
    version_label = f"bundleVersion={version or 'eksik'}, AndroidBundleVersionCode={code}"
    if not version or not code:
        report("HATA", f"Sürüm alanları geçersiz ({version_label})")
    elif last_code is not None and code <= last_code:
        report("HATA", f"{version_label}, son yüklenen koddan ({last_code}) büyük olmalı")
    else:
        report("TAMAM", version_label)

    minimum = number(scalar(settings, "AndroidMinSdkVersion"))
    target = number(scalar(settings, "AndroidTargetSdkVersion"))
    sdk_label = f"AndroidMinSdkVersion={minimum}, AndroidTargetSdkVersion={target}"
    if target == 0:
        installed = installed_sdk()
        report("UYARI", f"{sdk_label}, Unity Hub SDK en yüksek API: {installed or 'bulunamadı'}")
        target = installed
    if not minimum or target is None or target < max(minimum, PLAY_MIN_TARGET):
        report("HATA", f"{sdk_label}, etkin hedef Google Play için en az API {PLAY_MIN_TARGET} olmalı")
    else:
        report("TAMAM", f"{sdk_label}, etkin hedef API {target} (Play alt sınırı {PLAY_MIN_TARGET})")

    raw_keystore = scalar(settings, "AndroidKeystoreName")
    if not raw_keystore:
        report("HATA", "AndroidKeystoreName boş")
        return
    key = Path(os.path.expandvars(raw_keystore)).expanduser()
    key = (ROOT / key).resolve()
    if key.is_relative_to(ROOT):
        report("HATA", "AndroidKeystoreName depo dışındaki bir dosyayı göstermeli")
    elif not key.is_file():
        report("HATA", "AndroidKeystoreName dosyası bulunamadı")
    else:
        report("TAMAM", "AndroidKeystoreName depo dışında ve dosya mevcut")


def check_ads(report, ads_mode):
    settings = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8-sig")
    defines = re.search(r"^  scriptingDefineSymbols:[ \t]*\n((?:^ {4}[^\n]*\n?)*)", settings, re.M)
    android_defines = scalar(defines[1], "Android", indent=4).split(";") if defines else []
    if LIVE_ADS_DEFINE in android_defines:
        report("HATA", f"{LIVE_ADS_DEFINE} ProjectSettings'e kaydedilmiş: her derleme gerçek reklam ister; "
                       "yalnızca derleme betiğinin -Ads live seçeneği eklemeli")
    else:
        report("TAMAM", f"{LIVE_ADS_DEFINE} kalıcı ayarlarda yok (yalnızca -Ads live ile derlemeye girer)")
    if ads_mode == "live":
        report("UYARI", "Reklam modu GERÇEK: bu AAB yalnızca üretim kanalına yüklenmeli")
    elif ads_mode == "test":
        report("TAMAM", "Reklam modu TEST: AAB yalnızca Google test reklamları gösterir (kapalı/dahili test)")

    config = json.loads((ROOT / "Assets/Resources/ads_config.json").read_text(encoding="utf-8-sig"))
    if not isinstance(config, dict):
        report("HATA", "ads_config.json bir JSON nesnesi olmalı")
        return
    for field, separator in (("appId", "~"), ("rewarded", "/"), ("interstitial", "/"), ("banner", "/")):
        value = config.get(field)
        match = re.fullmatch(rf"ca-app-pub-([0-9]{{16}}){separator}([0-9]{{10}})", value) if isinstance(value, str) else None
        if not match:
            report("HATA", f"AdMob {field} eksik veya biçimi geçersiz ({separator} bekleniyor)")
        elif match[1] == GOOGLE_TEST_PUBLISHER:
            report("HATA", f"AdMob {field} Google test kimliği (…{match[2][-4:]})")
        else:
            report("TAMAM", f"AdMob {field} (…{match[2][-4:]})")


def check_tracked_files(report):
    result = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, capture_output=True, check=True)
    tracked = [Path(name) for name in result.stdout.decode("utf-8").split("\0") if name]
    keystores = [path for path in tracked if path.suffix.lower() in {".keystore", ".jks"}]
    firebase = [path for path in tracked
                if path.name.lower() in {"google-services.json", "google-services-desktop.json"}
                or (path.parent.as_posix().lower() == "packages/firebase" and path.suffix.lower() == ".tgz")]
    for files, label in ((keystores, "keystore"), (firebase, "Firebase yapılandırma/SDK")):
        if files:
            report("HATA", f"Git tarafından izlenen {label} dosyası var ({len(files)})")
        else:
            report("TAMAM", f"Git tarafından izlenen {label} dosyası yok")


def check_privacy(report):
    html = (ROOT / "docs/privacy/index.html").read_text(encoding="utf-8-sig")
    html = re.sub(r"<!--.*?-->", "", html, flags=re.S)
    for lang, notifications in (("tr", "bildirimler"), ("en", "notifications")):
        section = re.search(rf"""<section\b[^>]*\bid\s*=\s*["']{lang}["'][^>]*>(.*?)</section\s*>""",
                            html, re.S | re.I)
        headings = re.findall(r"<h[2-6]\b[^>]*>(.*?)</h[2-6]>", section[1], re.S | re.I) if section else []
        text = " ".join(headings).casefold()
        missing = [topic for topic in ("AdMob", "Firebase", notifications) if topic.casefold() not in text]
        if missing:
            report("HATA", f"Gizlilik metni {lang.upper()}: eksik başlıklar {', '.join(missing)}")
        else:
            report("TAMAM", f"Gizlilik metni {lang.upper()}: AdMob, Firebase, bildirimler")


def check_online_privacy(report):
    try:
        with urlopen(PRIVACY_URL, timeout=10) as response:
            status = response.status
    except (OSError, URLError) as exc:
        status = getattr(exc, "code", None)
    report("TAMAM" if status == 200 else "HATA",
           f"Yayındaki gizlilik sayfası HTTP {status}" if status else "Yayındaki gizlilik sayfasına erişilemedi")


def check_scripts(report):
    for script in ("check_localization.py", "check_analytics.py"):
        result = subprocess.run([sys.executable, "-X", "utf8", str(ROOT / "tools" / script)],
                                cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
        if result.returncode:
            count = re.search(r"^Hatalar \(([0-9]+)\)$", result.stdout, re.M)
            summary = f"{count[1]} hata" if count else f"çıkış kodu {result.returncode}"
            report("HATA", f"{script}: {summary}, ayrıntılar için betiği doğrudan çalıştır")
        else:
            report("TAMAM", f"{script}: hata bildirmedi")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--last-code", type=int, metavar="N", help="Play Console'a son yüklenen sürüm kodu")
    parser.add_argument("--online", action="store_true", help="Yayındaki gizlilik sayfasını da denetle")
    parser.add_argument("--ads", choices=("test", "live"),
                        help="Derlenecek AAB'nin reklam modu (build_android.ps1 -Ads)")
    args = parser.parse_args()
    totals = dict.fromkeys(("TAMAM", "UYARI", "HATA"), 0)

    def report(status, message):
        print(f"{status}  {message}")
        totals[status] += 1

    checks = (
        ("Proje ayarları", lambda: check_settings(report, args.last_code)),
        ("AdMob", lambda: check_ads(report, args.ads)),
        ("Git", lambda: check_tracked_files(report)),
        ("Gizlilik metni", lambda: check_privacy(report)),
        ("Alt denetimler", lambda: check_scripts(report)),
    )
    for label, check in checks:
        try:
            check()
        except (OSError, ValueError, subprocess.CalledProcessError):
            report("HATA", f"{label} okunamadı veya denetim çalıştırılamadı")

    if (ROOT / "Assets/google-services.json").is_file():
        report("TAMAM", "Assets/google-services.json diskte mevcut")
    else:
        report("HATA", "Assets/google-services.json eksik (tools/get_firebase.ps1)")
    if args.online:
        check_online_privacy(report)

    print("Özet · " + " / ".join(f"{count} {status}" for status, count in totals.items()))
    return int(totals["HATA"] > 0)


if __name__ == "__main__":
    raise SystemExit(main())
