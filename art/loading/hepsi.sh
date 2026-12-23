#!/bin/bash
# Beş yükleme görselini baştan üretir.  bash art/loading/hepsi.sh [örnek=220] [ölçek=1.5] [sahne ...]
#   PY = bpy 4.2 + numpy + PIL kurulu python; YUK_ONBELLEK = çalışma klasörü (bulut levhaları, ada arazisi, ham kareler, teslim)
D=$(cd "$(dirname "$0")" && pwd)
PY=${PY:-python3.11}; export YUK_ONBELLEK=${YUK_ONBELLEK:-${TMPDIR:-/tmp}/moyo_yukleme} ROCK_SUB=${ROCK_SUB:-2}; O=$YUK_ONBELLEK; mkdir -p $O/bulut $O/ada $O/ham
N=${1:-220}; K=${2:-1.5}; shift 2 2>/dev/null; L=${*:-s1_kumsal s2_orman s3_magara s4_cayir s5_ada}
bulut() { [ -f $O/bulut/$1.png ] || "$PY" -I $D/bulut.py -- $O/bulut/$1.png ornek=128 olcek=1 en=1600 boyp=900 "${@:2}" > /dev/null 2>&1; }
bulut g1 tohum=3 azim=120 elev=42 asin=0.45; bulut g2 tohum=5 azim=120 elev=42 kule=8 gen=1.7 lens=42 boy=0.8; bulut g3 tohum=8 azim=120 elev=42 kule=4 gen=0.8 boy=1.2 lens=52
bulut g4 tohum=21 azim=120 elev=42 kule=9 gen=2.0 lens=38 boy=0.55; bulut g5 tohum=33 azim=120 elev=42 kule=3 gen=0.9 boy=0.7 asin=0.7 lens=70
bulut a1 gun=aksam tohum=5 azim=72 elev=12 kule=8 gen=1.7 lens=42 boy=0.8; bulut a2 gun=aksam tohum=3 azim=72 elev=12 asin=0.45; bulut a3 gun=aksam tohum=21 azim=72 elev=12 kule=9 gen=2.0 lens=38 boy=0.55; bulut a4 gun=aksam tohum=33 azim=72 elev=12 kule=3 gen=0.9 boy=0.7 asin=0.7 lens=70
[ -f $O/ada/ada.npz ] || "$PY" $D/../code3d/v6/terrain_v6.py $O/ada/ada.npz > /dev/null
for s in $L; do "$PY" -I $D/$s.py -- $O/ham/${s%%_*}.png ornek=$N olcek=$K esik=0.006 2>&1 | grep -a "çekim bitti\|Error\|line "; done
"$PY" $D/bitir.py $O/ham $O 2>&1 | grep -a "KB\|özet"
# Açılış filminin 4 karesi (23 Aralık 2026): aynı bulut levhaları ve ada arazisiyle; teslim f_ortak.py (1376 × 768, Resources/Art/film_*.jpg).
#   yalnız film:  FILM="f1_ada f3_sis" bash art/loading/hepsi.sh 200 1.5 -      kapatmak için FILM=
#   sonra python3 art/scripts/film_soft.py (altyazı arkasındaki bulanık kopyalar)
F=${FILM-f1_ada f2_firtina f3_sis f4_misafir}; FO=${FILM_CIKTI:-$O/film}
if [ -n "$F" ]; then
  mkdir -p $FO
  for s in $F; do "$PY" -I $D/$s.py -- $O/ham/${s%%_*}.png ornek=$N olcek=$K esik=0.006 2>&1 | grep -a "çekim bitti\|Error\|line "; done
  "$PY" $D/f_ortak.py $O/ham $FO $(for s in $F; do echo ${s%%_*}; done)
fi
