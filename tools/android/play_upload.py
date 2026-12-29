"""AAB'yi Google Play'in DAHİLİ TEST kanalına yükler (Play Developer API). Başka kanala yüklemez; mağaza yayını Play
Console'da elle yapılır (canlıya alma elle, kullanıcı kararı 2 Kasım 2026).
Sürüm testçilere hemen açılır. Uygulama Play'de henüz "taslak" ise Google buna izin vermez: o zaman taslak yüklenir, uyarı yazılır.
Kimlik: PLAY_ACCESS_TOKEN ortam değişkeni (kısa ömürlü erişim jetonu; anahtar dosyası yok, docs/android/README.md 6).
Kullanım: PLAY_ACCESS_TOKEN=… python3 play_upload.py <paket adı> <aab> [internal]
Paketler: play-requirements.txt. Leikki, Leikki Mercek ve Leikki Oyun aynı betiği kullanır.
"""
import os
import socket
import sys

# Dahili testin API'deki adı: Google belgesinde "qa" (https://developers.google.com/android-publisher/tracks), yanıtlarda
# "internal" da görülüyor. Hangisi geçerliyse uygulamanın kanal listesinden seçilir.
DAHILI = ("internal", "qa")

# Google AAB'yi işlerken yanıt dakikalar sürer; kitaplığın kendi süresi 60 saniye.
SURE = 600


class Dur(Exception):
    """Kullanıcıya yazılacak, beklenen hata."""


def check_track(name: str) -> None:
    if name not in DAHILI:
        raise Dur(f"Yalnız dahili test kanalına yüklenir; istenen kanal: {name}")


def pick_track(listed: list) -> str:
    for name in DAHILI:
        if name in listed:
            return name
    raise Dur(f"Dahili test kanalı bulunamadı. Play'deki kanallar: {', '.join(listed) or 'yok'}. "
              "Play Console'da ilk sürümü dahili teste elle yükle.")


def draft_only(error: Exception) -> bool:
    """Google: "Only releases with status draft may be created on draft app." """
    text = str(error).lower()
    return "status draft" in text and "draft app" in text


def upload(edits, package: str, aab: str, media, name: str = "") -> tuple:
    """(kanal, versionCode, durum) döndürür. name: Play Console'da görünen sürüm adı (boşsa Play sürüm numarasını yazar). Hata olursa açık düzenleme silinir, Play'de iz kalmaz."""
    edit = edits.insert(packageName=package, body={}).execute()["id"]
    done = False
    named = {"name": name} if name else {}
    try:
        listed = [t["track"] for t in edits.tracks().list(packageName=package, editId=edit).execute().get("tracks", [])]
        track = pick_track(listed)
        version = edits.bundles().upload(packageName=package, editId=edit, media_body=media(aab)) \
            .execute(num_retries=3)["versionCode"]

        def release(status: str) -> None:
            edits.tracks().update(packageName=package, editId=edit, track=track, body={
                "track": track, "releases": [{"versionCodes": [str(version)], "status": status, **named}]}).execute()
            # Varsayılan davranış, incelemedeki mağaza değişikliğini iptal edip yeniden gönderir; burada onun yerine hata verilir
            edits.commit(packageName=package, editId=edit, changesInReviewBehavior="ERROR_IF_IN_REVIEW").execute()

        status = "completed"
        try:
            release(status)
        except Exception as error:  # googleapiclient.errors.HttpError
            if not draft_only(error):
                raise
            status = "draft"
            release(status)
        done = True
        return track, version, status
    finally:
        if not done:
            try:
                edits.delete(packageName=package, editId=edit).execute()
            except Exception:
                pass


def connect(token: str):
    from google.oauth2.credentials import Credentials
    from googleapiclient.discovery import build
    from googleapiclient.http import MediaFileUpload
    socket.setdefaulttimeout(SURE)   # kitaplık bağlantı süresini buradan alır; build'den önce verilmeli
    api = build("androidpublisher", "v3", credentials=Credentials(token=token), cache_discovery=False)
    return api.edits(), lambda path: MediaFileUpload(path, mimetype="application/octet-stream", resumable=True)


def one_line(text: object, token: str = "") -> str:
    line = " ".join(str(text).split())
    return line.replace(token, "***") if token else line   # jeton loga düşmesin


def main(argv: list) -> int:
    if len(argv) not in (2, 3):
        print("::error::Kullanım: play_upload.py <paket adı> <aab> [internal]")
        return 2
    package, aab = argv[:2]
    token = os.environ.get("PLAY_ACCESS_TOKEN", "").strip()
    try:
        check_track(argv[2] if len(argv) == 3 else DAHILI[0])
        if not os.path.isfile(aab):
            raise Dur(f"AAB yok: {aab}")
        if not token:
            raise Dur("PLAY_ACCESS_TOKEN boş: Google girişi yapılmamış.")
        edits, media = connect(token)
        track, version, status = upload(edits, package, aab, media, os.environ.get("PLAY_RELEASE_NAME", "").strip())
    except Dur as error:
        print(f"::error::{one_line(error, token)}")
        return 1
    except Exception as error:
        print(f"::error::Google Play yüklemesi başarısız: {one_line(error, token)}")
        return 1
    if status == "draft":
        print(f"::warning::{package} {version} dahili teste TASLAK yüklendi: uygulama Play'de henüz taslak. "
              "Play Console › Dahili test'te sürümü elle yayınla.")
    else:
        print(f"::notice::{package} {version} dahili testte ({track}). Testçiler Play Store'dan güncelleyebilir.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
