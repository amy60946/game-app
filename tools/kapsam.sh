#!/usr/bin/env bash
# Kural kodundaki (Scripts/Logic) her işlevi testler en az bir kez çalıştırıyor mu? Ek kurulum gerekmez (Microsoft.CodeCoverage test paketiyle gelir).
# bash tools/kapsam.sh [sonuç klasörü]   Çıktı: işlev sayısı, çalışan, satır %, hiç çalışmayanların listesi. Yeni işlev eklenince 0 kalmalı.
set -euo pipefail
cd "$(dirname "$0")/.."; o="${1:-$(mktemp -d)}"
dotnet test tests-dotnet --nologo --collect "Code Coverage;Format=cobertura" --results-directory "$o" --logger "console;verbosity=${AYRINTI:-minimal}"
python3 -I - "$o" <<'P'
import sys, glob, collections, xml.etree.ElementTree as T
f = max(glob.glob(sys.argv[1] + '/**/*.xml', recursive=True), key=lambda x: __import__('os').path.getmtime(x)); top = vur = lt = lv = 0; sifir = collections.defaultdict(list)
for c in T.parse(f).getroot().iter('class'):
    fn = c.get('filename') or ''
    if '/Scripts/Logic/' not in fn: continue
    for m in c.iter('method'):
        L = m.findall('.//line'); h = sum(int(l.get('hits')) > 0 for l in L); lt += len(L); lv += h
        if not L: continue
        top += 1; vur += h > 0
        if h == 0: sifir[fn.split('/Logic/')[-1]].append(m.get('name') + ':' + L[0].get('number'))
print('işlev', top, '· çalışan', vur, '· satır %', round(100 * lv / max(1, lt), 1))
for k, v in sorted(sifir.items(), key=lambda x: -len(x[1])): print(len(v), k, ' '.join(v))
if top < 1000: sys.exit('ölçüm okunamadı')
if sifir: print('::error::Testlerin hiç çalıştırmadığı işlev var: test ekleyin (Assets/Tests/EditMode/Logic/EveryFunctionTests.cs) ya da kullanılmıyorsa silin.'); sys.exit(1)
P
