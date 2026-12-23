"""AAB'yi Google Play'in DAHİLİ TEST kanalına yükler (Play Developer API). Başka kanala yüklemez; mağaza yayını Play
Console'da elle yapılır (canlıya alma elle, kullanıcı kararı 2 Kasım 2026).
Sürüm testçilere hemen açılır. Uygulama Play'de henüz "taslak" ise Google buna izin vermez: o zaman taslak yüklenir, uyarı yazılır.
Kullanım: python3 play_upload.py <hizmet-hesabı.json> <paket adı> <aab> [internal]
Paketler: play-requirements.txt. Moyo, Moyo Mercek ve Moyo Oyun aynı betiği kullanır.
"""
import os
import sys

# Dahili testin API'deki adı: Google belgesinde "qa" (https://developers.google.com/android-publisher/tracks), yanıtlarda
# "internal" da görülüyor. Hangisi geçerliyse uygulamanın kanal listesinden seçilir.
DAHILI = ("internal", "qa")
SCOPE = "https://www.googleapis.com/auth/androidpublisher"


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


def upload(edits, package: str, aab: str, media) -> tuple:
    """(kanal, versionCode, durum) döndürür. Hata olursa açık düzenleme silinir, Play'de iz kalmaz."""
    edit = edits.insert(packageName=package, body={}).execute()["id"]
    done = False
    try:
        listed = [t["track"] for t in edits.tracks().list(packageName=package, editId=edit).execute().get("tracks", [])]
        track = pick_track(listed)
        version = edits.bundles().upload(packageName=package, editId=edit, media_body=media(aab)).execute()["versionCode"]

        def release(status: str) -> None:
            edits.tracks().update(packageName=package, editId=edit, track=track, body={
                "track": track, "releases": [{"versionCodes": [str(version)], "status": status}]}).execute()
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


def connect(key: str):
    from google.oauth2 import service_account
    from googleapiclient.discovery import build
    from googleapiclient.http import MediaFileUpload
    try:
        creds = service_account.Credentials.from_service_account_file(key, scopes=[SCOPE])
    except Exception as error:  # ayrıntı yazılmaz: anahtar dosyasının içeriği loga düşmesin
        raise Dur(f"Hizmet hesabı dosyası okunamadı ({type(error).__name__}). PLAY_SERVICE_ACCOUNT_JSON'a JSON dosyasının tamamı yapıştırılmalı.") from None
    api = build("androidpublisher", "v3", credentials=creds, cache_discovery=False)
    return api.edits(), lambda path: MediaFileUpload(path, mimetype="application/octet-stream", resumable=True)


def one_line(text: object) -> str:
    return " ".join(str(text).split())


def main(argv: list) -> int:
    if len(argv) not in (3, 4):
        print("::error::Kullanım: play_upload.py <hizmet-hesabı.json> <paket adı> <aab> [internal]")
        return 2
    key, package, aab = argv[:3]
    try:
        check_track(argv[3] if len(argv) == 4 else DAHILI[0])
        if not os.path.isfile(aab):
            raise Dur(f"AAB yok: {aab}")
        edits, media = connect(key)
        track, version, status = upload(edits, package, aab, media)
    except Dur as error:
        print(f"::error::{one_line(error)}")
        return 1
    except Exception as error:
        print(f"::error::Google Play yüklemesi başarısız: {one_line(error)}")
        return 1
    if status == "draft":
        print(f"::warning::{package} {version} dahili teste TASLAK yüklendi: uygulama Play'de henüz taslak. "
              "Play Console › Dahili test'te sürümü elle yayınla.")
    else:
        print(f"::notice::{package} {version} dahili testte ({track}). Testçiler Play Store'dan güncelleyebilir.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
