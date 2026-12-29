#!/usr/bin/env bash
# WebGL önizlemesini Artifact'a uygun pakete çevirir.
# Artifact yalnızca belirli uzantıları sunar ve .js dosyasında ikili veri kabul etmez; Unity'nin
# gzip'li .unityweb dosyaları bu yüzden .wasm uzantısıyla yayınlanır (loader içerikten tanır).
# Kullanım: bash tools/preview/pack.sh <çıktı-klasörü>
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${1:?çıktı klasörü}"
git -C "$ROOT" fetch -q origin +webgl-preview:refs/remotes/origin/webgl-preview   # dal her derlemede yeniden yazılır
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT   # geçici arşiv her çalışmada ~150 MB: disk dolmasın
git -C "$ROOT" archive origin/webgl-preview | tar -x -C "$TMP"
rm -rf "$OUT" && mkdir -p "$OUT/Build"
B="$TMP/PofiAdasi/Build"
# CI 100 MB üstü dosyaları parçalı yazar (ci.yml "Önizleme bilgisini yaz"): yeniden birleştir
for first in "$B"/*.part00; do
  [ -e "$first" ] || continue
  base="${first%.part00}"
  # Bash dizisi sayısal sırayı korur (part99, part100).
  parts=()
  for f in "$base".part[0-9]*; do
    suffix="${f##*.part}"
    [[ "$suffix" =~ ^[0-9]+$ ]] || continue
    parts[10#$suffix]="$f"
  done
  cat "${parts[@]}" > "$base"; rm -f "${parts[@]}"
done
cp "$B/PofiAdasi.loader.js" "$OUT/Build/" && python3 -I "$ROOT/tools/preview/yukle.py" "$OUT/Build/PofiAdasi.loader.js"
cp "$B/PofiAdasi.framework.js.unityweb" "$OUT/Build/PofiAdasi.framework.wasm"
# Veri dosyası 14 MB'lık parçalara bölünür (önizleme sayfası tek dosyada 15 MB sınırı); sayfa parts.json'a göre birleştirir
# 26 Ekim 2026: veri gzip'ten açılarak yayınlanır (dokular zaten sıkışık, gzip yalnız %13 kazandırıyordu). Gzip'li veriyi Unity
# tarayıcıda açarken sıkışık + açık iki kopya bellekte duruyordu; iPhone'da sayfa çöküyordu. Yükleyici işaretsiz veriyi olduğu gibi kullanır.
gzip -dc < "$B/PofiAdasi.data.unityweb" > "$TMP/data.raw"
# BSD ve GNU split için sabit genişlikli harf eklerini sırayla numarala.
export LC_ALL=C
split -b 14000000 -a 5 "$TMP/data.raw" "$TMP/chunk-"
rm -f "$TMP/data.raw"
n=0
for f in "$TMP"/chunk-*; do
  [ -e "$f" ] || continue
  mv "$f" "$OUT/Build/PofiAdasi.data.part$n.wasm"
  n=$((n+1))
done
echo "{\"parts\": $n}" > "$OUT/Build/parts.json"
cp "$B/PofiAdasi.wasm.unityweb" "$OUT/Build/PofiAdasi.code.wasm"
cp "$ROOT/tools/preview/index.html" "$OUT/index.html"
cp "$ROOT/tools/preview/keyart.jpg" "$OUT/keyart.jpg"   # yükleme ekranı tam ekran görseli (art/scripts/keyart.py)
mkdir -p "$OUT/load" && cp "$ROOT"/Assets/_Pofi/Resources/Art/load_*.jpg "$OUT/load/" && cp "$ROOT/Assets/_Pofi/Resources/Art/logo.png" "$OUT/load/logo.png" && cp "$ROOT/store/simge/sekme_96.png" "$OUT/load/sekme.png" && cp "$ROOT/store/simge/apple_touch_180.png" "$OUT/load/simge.png"   # web sekmesi ve ana ekran simgesi; Y1–Y5 dönüşümlü yükleme görselleri
cat "$TMP/preview.json"; echo
ls -la "$OUT/Build"
