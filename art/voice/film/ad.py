# ad.py yaz|sec : arkadaş adının net duyulmadığı kayıtları bulur (yaz → y_ad.jsonl, dört yeni tohum), denetlenince adı duyulan en iyi kaydı seçer
import json,re,sys
R=json.load(open('tam.json'));J={j['key']:j for j in map(json.loads,open('tam.jsonl'))};S=json.load(open('secim.json'))
low=lambda t:t.replace('I','ı').replace('İ','i').lower()
def duyuldu(k,f):
    d=low(R[f]['duy']); return all(re.search(r'(?<!\w)'+low(a)+r"(?!z)",d) for a in('Çıt','Seki','Tını','Kömür') if a in J[k]['t'])
B=[k for k,f in S.items() if not duyuldu(k,f)]
if sys.argv[1]=='yaz':
    with open('y_ad.jsonl','w') as o:
        for s in (23,29,31,41):
            for k in B: o.write(json.dumps({**J[k],'f':f'tam/{k}_{s}.wav','s':s},ensure_ascii=False)+'\n')
else:
    for k in B:
        a=sorted((R[f]['cer'],max(0,100-R[f]['kuyruk'])/100,f) for f in R if f.startswith(f'tam/{k}_') and duyuldu(k,f))
        if a: S[k]=a[0][2]
        print(k[:5],J[k]['t'][:44],'→',S[k][-6:-4],R[S[k]]['duy'][:44],round(R[S[k]]['cer'],2),R[S[k]]['kuyruk'],round(R[S[k]]['f0']),len(a))
    json.dump(S,open('secim.json','w'),indent=0)
