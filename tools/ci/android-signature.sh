#!/usr/bin/env bash
# Google Play'e gidecek AAB gerçekten yükleme anahtarıyla mı imzalı? (24 Aralık 2026)
# Kullanım: bash tools/ci/android-signature.sh <klasör ya da .aab> [parmak izinin yazılacağı dosya]
# İmza doğruysa AAB'nin yolunu yazar (ve istenmişse parmak izi dosyasını); değilse hata verip durur, dosya yazılmaz.
# Beklenen değer sertifikanın parmak izidir, gizli değildir (her AAB'nin içinde açıkça durur). Anahtar yenilenirse
# Play Console › Uygulama bütünlüğü › Yükleme anahtarı sertifikasındaki yeni SHA-256 buraya yazılır.
set -euo pipefail
EXPECTED="F3:4E:A8:D3:8E:D6:91:1B:74:55:A1:7D:9C:F6:57:94:19:7F:A6:7A:00:73:D8:F1:77:FB:9E:69:F1:0D:49:4B"
fail() { echo "::error::$1" >&2; exit 1; }

[ $# -ge 1 ] && [ $# -le 2 ] || fail "Kullanım: android-signature.sh <klasör ya da .aab> [parmak izi dosyası]"
list=$(find "$1" -type f -name '*.aab')
[ -n "$list" ] || fail "AAB yok: imza secret'ları eksikse yalnız deneme APK'sı derlenir, o da Play'e yüklenemez."
[ "$(printf '%s\n' "$list" | wc -l)" -eq 1 ] || fail "Birden çok AAB var, hangisinin yükleneceği belli değil: $list"

# içerik imzadan sonra değişmiş mi, imzasız dosya var mı (jarsigner imzasız dosyada da 0 döner: metne bakılır)
out=$(LC_ALL=C jarsigner -verify "$list" 2>&1) || fail "AAB imzası doğrulanamadı: $(printf '%s' "$out" | tail -1)"
grep -q '^jar verified' <<<"$out" || fail "AAB imzasız."
! grep -qi 'unsigned entries' <<<"$out" || fail "AAB içinde imzalanmamış dosya var."

got=$(LC_ALL=C keytool -printcert -jarfile "$list" 2>/dev/null | sed -n 's/^[[:space:]]*SHA256:[[:space:]]*//p' | sort -u) || fail "AAB'nin sertifikası okunamadı."
[ "$got" = "$EXPECTED" ] || fail "AAB beklenen yükleme anahtarıyla imzalanmamış. Beklenen $EXPECTED, dosyadaki ${got:-yok}."
echo "::notice::AAB yükleme anahtarıyla imzalı (SHA-256 $got)" >&2
if [ $# -eq 2 ]; then echo "$got" > "$2"; fi
echo "$list"
