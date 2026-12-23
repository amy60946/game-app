# son_isle.py <secim.json> <teslim> [anahtar…] : seçilen kayıtlar → uzayan ünlü kısaltma, yaşlandırma (Nur, Tosbi), dip sesi temizliği, uç kırpma → teslim/ses + teslim.json
import sys,json,os,subprocess,numpy as np,soundfile as sf,librosa
A=os.path.dirname(os.path.abspath(__file__)); os.chdir(A); sys.path.insert(0,A); ar=sys.argv[1:]; sys.argv=sys.argv[:1]
import kisalt as KS, yasli as Y
S=json.load(open(ar[0])); D=ar[1]; R=json.load(open('tam.json')); T={j['key']:j for j in map(json.loads,open('tam.jsonl'))}; L={l['key']:l for l in json.load(open('satirlar_tum.json'))}
YAS={'tosbi2c':(.94,.96,1.05),'nur6c':(.95,.97,1.04)}; TEMIZ={'tosbi2c','nur6c','hisirc'}
os.makedirs(D+'/ses',exist_ok=True); os.makedirs('k',exist_ok=True); out=[];kis=0
pi,pn=map(int,os.environ.get('PARCA','0/1').split('/'))
for k in (ar[2:] or list(S)[pi::pn]):
    f=S[k]; j=T[k]; r=R[f]; t=f'k/_s_{k}.wav'; o=f'{D}/ses/{k}.wav'
    if os.path.exists(f'oyunlu/{k}.wav'):
        y,sr=sf.read(f'oyunlu/{k}.wav'); sf.write(o,y,sr); out.append(dict(key=k,role=L[k]['role'],who=L[k]['who'],text=L[k]['text'],tts=L[k]['tts'],ses='film',file=f'ses/{k}.wav',cer=0.0,sn=round(len(y)/sr,2))); continue
    kis+=bool(KS.isle(f,r['hece'],t)); y,sr=sf.read(t)
    if j['ses'] in YAS: y=Y.agir(y,sr,*YAS[j['ses']]); sf.write(t,y,sr)
    if j['ses'] in TEMIZ:
        subprocess.run(['ffmpeg','-v','error','-y','-i',t,'-af','highpass=f=70,afftdn=nr=12:nf=-42:tn=1',t+'.wav'],check=True); os.replace(t+'.wav',t); y,sr=sf.read(t)
    e=librosa.feature.rms(y=y,frame_length=int(.02*sr),hop_length=int(.01*sr))[0]; db=20*np.log10(e/e.max()+1e-7); i=np.where(db>-42)[0]
    a=max(0,int((i[0]*.01-.05)*sr)); b=min(len(y),int((i[-1]*.01+.14)*sr)); y=y[a:b].copy(); n=int(.008*sr); y[:n]*=np.linspace(0,1,n); m=int(.05*sr); y[-m:]*=np.linspace(1,0,m)**.7
    y=np.concatenate([y,np.zeros(int(.06*sr))]); y=y/max(1,np.abs(y).max()/.97); sf.write(o,y,sr); os.remove(t)
    out.append(dict(key=k,role=L[k]['role'],who=L[k]['who'],text=L[k]['text'],tts=L[k]['tts'],ses='film',file=f'ses/{k}.wav',cer=r['cer'],sn=round(len(y)/sr,2)))
json.dump(out,open(D+('/teslim.json' if pn==1 else f'/teslim_{pi}.json'),'w'),ensure_ascii=False,indent=1); print(len(out),'satır, ünlüsü kısaltılan',kis,round(sum(x['sn'] for x in out)/60,1),'dk')
