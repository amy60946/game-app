#!/usr/bin/env python3
"""Android derlemesi (CI): Firebase ayarını oyunun Android kitaplığına kaynak dosyası olarak yazar (docs/android/README.md).

google-services Gradle eklentisinin yaptığı işin aynısı: res/values/firebase.xml (google_app_id, google_api_key,
gcm_defaultSenderId, project_id). Değerler gizli değildir (uygulama paketinin içinde durur); dosya yine de depoya
girmez (.gitignore), her derlemede secret ANDROID_GOOGLE_SERVICES_JSON'dan yazılır. Secret yoksa ya da içinde
com.gameapp.oyun yoksa dosya yazılmaz: oyun derlenir, Android'de çocuğa bildirim kapalı kalır (PushBridge.Native false).
Kullanım: GOOGLE_SERVICES_JSON='…' python3 -I tools/android/firebase_res.py
"""
import json, os, sys
from xml.sax.saxutils import escape

PACKAGE = "com.gameapp.oyun"
OUT = "Assets/_Pofi/Plugins/Android/PofiNative.androidlib/src/main/res/values/firebase.xml"

raw = os.environ.get("GOOGLE_SERVICES_JSON", "").strip()
if not raw:
    print("::notice::ANDROID_GOOGLE_SERVICES_JSON yok: Android'de çocuğa bildirim bu derlemede kapalı.")
    sys.exit(0)
try:
    j = json.loads(raw)
    client = next(c for c in j["client"] if c["client_info"]["android_client_info"]["package_name"] == PACKAGE)
    values = {
        "google_app_id": client["client_info"]["mobilesdk_app_id"],
        "google_api_key": client["api_key"][0]["current_key"],
        "gcm_defaultSenderId": j["project_info"]["project_number"],
        "project_id": j["project_info"]["project_id"],
    }
except StopIteration:
    print(f"::warning::google-services.json içinde {PACKAGE} yok (Firebase'de Android uygulaması olarak eklenmeli): bildirim kapalı.")
    sys.exit(0)
except (ValueError, KeyError, IndexError, TypeError):
    print("::error::ANDROID_GOOGLE_SERVICES_JSON biçimi beklenmedik (Firebase'den indirilen google-services.json'ın tamamı olmalı).")
    sys.exit(1)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8") as f:
    f.write('<?xml version="1.0" encoding="utf-8"?>\n<!-- CI yazar (tools/android/firebase_res.py); elle düzenlenmez. -->\n<resources>\n')
    for k, v in values.items():
        f.write(f'    <string name="{k}" translatable="false">{escape(str(v))}</string>\n')
    f.write("</resources>\n")
print(f"Firebase ayarı yazıldı: {PACKAGE} (proje {values['project_id']})")
