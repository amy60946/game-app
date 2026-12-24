#!/usr/bin/env bash
# server-config.sh: yalnız yayınlanabilir anahtar oyuna yazılır. Anahtarlar burada uydurulur, gerçek anahtar kullanılmaz.
#   bash tools/ci/test-server-config.sh
set -euo pipefail
betik="$(cd "$(dirname "$0")" && pwd)/server-config.sh"
tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT; cd "$tmp"
f=Assets/_Pofi/Resources/Data/server.json; mkdir -p "$(dirname "$f")"
b64() { printf '%s' "$1" | base64 | tr -d '=\n' | tr '/+' '_-'; }
jwt() { printf '%s.%s.imza' "$(b64 '{"alg":"HS256","typ":"JWT"}')" "$(b64 "$1")"; }
hata=0
dene() {   # ad · beklenen (kabul|temiz: boşluğu atılıp yazılır|ret) · anahtar · [mağaza derlemesi]
  echo '{"url":"https://ornek.test","publishableKey":"","demoCodes":true}' > "$f"
  local sonuc=kabul cikti bek=$2 anahtar=${3// /}
  if [ "$bek" = temiz ]; then bek=kabul; fi
  cikti=$(SUPABASE_PUBLISHABLE_KEY="$3" STORE_BUILD="${4:-false}" bash "$betik" 2>&1) || sonuc=ret
  local yazilan; yazilan=$(jq -r .publishableKey "$f")
  if [ "$sonuc" != "$bek" ]; then echo "HATA $1: beklenen $bek, çıkan $sonuc"; hata=1
  elif [ "$bek" = ret ] && [ -n "$yazilan" ]; then echo "HATA $1: reddedilen anahtar dosyaya yazılmış"; hata=1
  elif [ "$bek" = kabul ] && [ "$yazilan" != "$anahtar" ]; then echo "HATA $1: anahtar dosyaya yazılmamış"; hata=1
  elif [ -n "$anahtar" ] && [[ "$cikti" == *"$anahtar"* ]]; then echo "HATA $1: anahtar loga düşmüş"; hata=1
  else echo "tamam $1"; fi
}
dene "yeni yayınlanabilir anahtar"   kabul "sb_publishable_deneme"
dene "eski anon anahtarı"            kabul "$(jwt '{"iss":"supabase","role":"anon"}')"
dene "sonunda boşluk olan anahtar"  temiz "sb_publishable_deneme "
dene "yeni gizli anahtar"            ret   "sb_secret_deneme"
dene "başında boşluk olan gizli"     ret   " sb_secret_deneme"
dene "eski service_role anahtarı"    ret   "$(jwt '{"iss":"supabase","role":"service_role"}')"
dene "boşluklu service_role"         ret   " $(jwt '{"iss":"supabase","role":"service_role"}')"
dene "rolü olmayan anahtar"          ret   "$(jwt '{"iss":"supabase"}')"
dene "önünde yazı olan gizli"         ret   "Bearer sb_secret_deneme"
dene "bozuk anahtar"                 ret   "eyJbozuk"
dene "anahtar yok, deneme derlemesi" kabul ""
dene "anahtar yok, mağaza derlemesi" ret   "" true
# Deneme kodları yalnız mağaza derlemesinde kapanır
for m in true false; do
  echo '{"url":"https://ornek.test","publishableKey":"","demoCodes":true}' > "$f"
  SUPABASE_PUBLISHABLE_KEY="sb_publishable_deneme" STORE_BUILD=$m bash "$betik" > /dev/null
  acik=$(jq -r .demoCodes "$f")
  if [ "$m$acik" = truefalse ] || [ "$m$acik" = falsetrue ]; then echo "tamam mağaza derlemesi=$m: deneme kodları=$acik"
  else echo "HATA mağaza derlemesi=$m: deneme kodları=$acik"; hata=1; fi
done
exit $hata
