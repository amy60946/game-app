# denet.py <is.jsonl> <rapor.json> : her kaydı ölçer (okuma, son kuyruk, uzayan ünlü, hız, perde). Kaldığı yerden sürer.
import sys,os,json,re,time,numpy as np,librosa,soundfile as sf,parselmouth,torch,torchaudio
A=os.path.dirname(os.path.abspath(__file__)); os.chdir(A); sys.path.insert(0,A); sys.argv,ar=[sys.argv[0]],sys.argv[1:]
from faster_whisper import WhisperModel
import hece_lib as HL, kisalt as KS
wm=WhisperModel("medium",device="cpu",compute_type="int8",cpu_threads=4)
def lev(a,b):
    p=list(range(len(b)+1))
    for i,x in enumerate(a,1):
        q=[i]
        for j,y in enumerate(b,1): q.append(min(p[j]+1,q[-1]+1,p[j-1]+(x!=y)))
        p=q
    return p[-1]
SAYI={'0':'sıfır','1':'bir','2':'iki','3':'üç','4':'dört','5':'beş','6':'altı','7':'yedi','8':'sekiz','9':'dokuz','10':'on','20':'yirmi','100':'yüz'}
AD=[('kız kaç','kıskaç'),('kızkaç','kıskaç'),('kızgaç','kıskaç'),('kıskaş','kıskaç'),('siz mi','sis mi'),('okty','okti'),('oktay','okti'),('tospi','tosbi'),('puss','pus')]
def ayni(t):
    t=' '.join(HL.temiz(re.sub(r'\d+',lambda m:SAYI.get(m[0],m[0]),t)))
    for x,y in AD: t=t.replace(x,y)
    return t.replace(' ','')
R=json.load(open(ar[1])) if os.path.exists(ar[1]) else {}
son=time.time()
while True:
    J=[json.loads(l) for l in open(ar[0]) if l.strip()]; B=[j for j in J if j['f'] not in R and os.path.exists(j['f'])]
    if not B:
        if all(j['f'] in R for j in J) or '--bir' in ar: break
        time.sleep(10); continue
    for j in B:
        y,sr=sf.read(j['f']); y=y if y.ndim==1 else y.mean(1); y16=librosa.resample(y,orig_sr=sr,target_sr=16000).astype('float32'); sn=len(y)/sr
        s,_=wm.transcribe(y16,language='tr',beam_size=5,condition_on_previous_text=False); duy=' '.join(x.text.strip() for x in s)
        a,b=ayni(j['t']),ayni(duy); cer=lev(a,b)/max(1,len(a))
        r=HL.hizala(y16,j['t']); uz,m=KS.tara(r)
        e=librosa.feature.rms(y=y16,frame_length=320,hop_length=160)[0]; db=20*np.log10(e/e.max()+1e-6); ii=np.where(db>-30)[0]; kuy=int((len(db)-1-ii[-1])*10); bas=int(ii[0]*10)
        ses=db[ii[0]:ii[-1]+1]; bos=0;enb=0
        for v in ses: bos=bos+1 if v<-35 else 0; enb=max(enb,bos)
        p=parselmouth.Sound(y,sr).to_pitch(.01,65,700).selected_array['frequency']; p=p[p>0]
        R[j['f']]=dict(cer=round(cer,3),duy=duy,kuyruk=kuy,bas=bas,uzun=[(w,c,d,h) for i,w,c,d,h in uz],hizlama=round(len(a)/max(.3,(ii[-1]-ii[0])/100),1),bosluk=enb*10,f0=round(float(np.median(p)),1) if len(p) else 0,guven=round(float(np.mean([x[3] for x in r])),2),sn=round(sn,2),hece=r)
        if time.time()-son>20: json.dump(R,open(ar[1]+'.t','w'),ensure_ascii=False); os.rename(ar[1]+'.t',ar[1]); son=time.time()
    json.dump(R,open(ar[1]+'.t','w'),ensure_ascii=False); os.rename(ar[1]+'.t',ar[1])
print('DENETİM BİTTİ',len(R))
