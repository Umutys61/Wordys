"""Bir Wordys AAB dosyasının hangi reklamlarla derlendiğini paketin içinden okur.

AdsConfig.BuildMarker derlemeye "WORDYS_ADS_BUILD=test" ya da "WORDYS_ADS_BUILD=live" olarak girer
(IL2CPP global-metadata.dat). Dosya adı değiştirilse bile bu işaret değişmez.

Kullanım:  python tools/check_aab_ads.py Builds/Wordys-1.0.1-6-test-ads.aab [--expect test|live]
Çıkış kodu: 0 = işaret okundu (ve --expect verildiyse eşleşti), 1 = eşleşmedi / okunamadı.
"""

import argparse
import re
import sys
import zipfile

METADATA = "base/assets/bin/Data/Managed/Metadata/global-metadata.dat"
MANIFEST = "base/manifest/AndroidManifest.xml"
MARKER = re.compile(rb"WORDYS_ADS_BUILD=(test|live)")
PACKAGE = b"com.umutys.wordys"


def inspect(path):
    with zipfile.ZipFile(path) as bundle:
        metadata = bundle.read(METADATA)
        manifest = bundle.read(MANIFEST)
    modes = {match.decode() for match in MARKER.findall(metadata)}
    app_id = re.search(rb"ca-app-pub-[0-9]{16}~[0-9]{10}", manifest)
    return modes, app_id[0].decode() if app_id else None, PACKAGE in manifest


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("aab")
    parser.add_argument("--expect", choices=("test", "live"))
    args = parser.parse_args()

    try:
        modes, app_id, has_package = inspect(args.aab)
    except (OSError, KeyError, zipfile.BadZipFile) as exc:
        print(f"HATA  AAB okunamadı: {exc}")
        return 1

    print(f"Paket com.umutys.wordys: {'var' if has_package else 'YOK'}")
    print(f"AdMob uygulama kimliği: {'…' + app_id[-4:] if app_id else 'YOK'}")
    if len(modes) != 1:
        found = ", ".join(sorted(modes)) or "işaret yok"
        print(f"HATA  Reklam modu belirsiz ({found}). İşaretsiz AAB'ler bu araçtan önce derlendi: "
              "yayın derlemesi olarak GERÇEK reklam ister.")
        return 1

    mode = modes.pop()
    label = "GERÇEK reklam (yalnızca üretim)" if mode == "live" else "TEST reklamı (kapalı/dahili test)"
    if args.expect and mode != args.expect:
        print(f"HATA  Reklam modu: {label}; beklenen: {args.expect}")
        return 1
    print(f"TAMAM  Reklam modu: {label}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
