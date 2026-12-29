#!/bin/bash
# bl.sh <betik.py> <çıktı> [ad…]: Blender'ı başsız çalıştırır, yalnız ">>" satırlarını ve hataları yazar
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 3 --python "$1" -- "${@:2}" 2>&1 | grep -E "^>>|Error|error|Traceback|File \"|line [0-9]" | head -${SATIR:-60}
