# sec.py <is.jsonl> <rapor.json> <teslim> [--liste f.jsonl tohum] : her satırın en iyi kaydını seçer; sorunluları yeni tohumla listeye yazar
import json,sys,os,statistics as st,collections
J=[json.loads(l) for l in open(sys.argv[1])]; R=json.load(open(sys.argv[2])); F=collections.defaultdict(list)
for j in J:
    r=R.get(j['f']); 
    if r and r['f0']: F[j['ses']].append(r['f0'])
M={k:st.median(v) for k,v in F.items()}; H={k:st.median([R[j['f']]['hizlama'] for j in J if j['ses']==k and j['f'] in R] or [13]) for k in M}
import math
G={k:st.median([R[j['f']]['guven'] for j in J if j['ses']==k and j['f'] in R] or [0]) for k in M}
def not_(j,r):
    k=len(j['t']); s=[]
    if r['cer']>(.05 if k>25 else .12): s.append('okuma')
    if r['kuyruk']<50: s.append('kuyruk')
    if r['f0'] and abs(12*math.log2(r['f0']/M[j['ses']]))>(5 if k>20 else 7): s.append('perde')
    if not .6*H[j['ses']]<r['hizlama']<1.6*H[j['ses']] and k>12: s.append('hız')
    if r['bosluk']>1100: s.append('boşluk')
    if r['guven']<G[j['ses']]-1.5 and r['cer']>0: s.append('güven')
    return s
puan=lambda j,r:(len([x for x in not_(j,r) if x in('okuma','kuyruk','boşluk')]),len(not_(j,r)),r['cer'],abs(math.log2((r['f0'] or 1)/M[j['ses']])),-r['guven'])
A=collections.defaultdict(list)
for j in J:
    for s in (7,11,13,17,19,23,29,31,41,43,47):
        f=j['f'].rsplit('_',1)[0]+f'_{s}.wav'
        if f in R: A[j['key']].append((puan(j,R[f]),f,j))
kotu=[];S={}
for k,a in A.items():
    p,f,j=min(a,key=lambda x:x[0]); S[k]=f; n=not_(j,R[f])
    if n: kotu.append((j,f,n))
json.dump(S,open(sys.argv[3],'w'),indent=0)
print('seçilen',len(S),'/',len(J),'sorunlu',len(kotu),collections.Counter(x for *_,n in kotu for x in n))
for j,f,n in kotu[:int(os.environ.get('N','12'))]: print(j['who'],n,round(R[f]['cer'],2),'|',j['t'][:60],'→',R[f]['duy'][:60])
if '--liste' in sys.argv:
    i=sys.argv.index('--liste'); s=int(sys.argv[i+2])
    with open(sys.argv[i+1],'w') as o:
        for j,f,n in kotu: o.write(json.dumps({**j,'f':j['f'].rsplit('_',1)[0]+f'_{s}.wav','s':s},ensure_ascii=False)+'\n')
