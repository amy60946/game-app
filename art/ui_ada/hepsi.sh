#!/usr/bin/env bash
# Ada Atölyesi: bütün arayüz parçaları + simgeler (~8 dk, Apple GPU). PY = bpy 4.2 + Pillow + numpy kurulu python.
#   PY=/yol/python bash art/ui_ada/hepsi.sh          → çiz + oyuna kur + denetim sayfaları
set -euo pipefail
cd "$(dirname "$0")/../.."
PY="${PY:-python3.11}"
"$PY" art/ui_ada/parcalar.py --kur
"$PY" art/ui_ada/simgeler.py --kur
"$PY" art/ui_ada/masa.py hepsi --kur
# deliği olmayan simgenin maskesini icon_holes.py siler; yalnız delikliler verilir
"$PY" art/scripts/icon_holes.py ui_bag ui_board ui_garden ui_lock ui_shop ui_trophy
"$PY" art/ui_ada/denetim.py parca
"$PY" art/ui_ada/denetim.py simge
