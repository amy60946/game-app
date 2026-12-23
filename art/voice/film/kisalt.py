# kisalt.py hece.json <çıktı klasörü> [dosya…] : uzayan ünlüyü yalnız o ünlüde, perdeyi bozmadan kısaltır (Praat PSOLA + yumuşak geçiş)
import json,sys,os,re,statistics as st,numpy as np,soundfile as sf,parselmouth
from parselmouth.praat import call
U='aeıioöuü'; ALK=float(os.environ.get('ALK','1.05'))
UZUN=dict(buhar=1,dükkan=1,macera=0,misafir=1,tezgah=1,rüzgar=1,hikaye=1,merak=1,lazım=0,zaman=1,selam=1,dünya=1,cesaret=1,hayal=1,hala=0,tane=0,hazır=0,cevab=1,hesab=1,kitab=1,kenar=1,duvar=1,hatıra=0,davet=0,ziyaret=1,mavi=0,liman=1,hazine=1,seyahat=1,ilac=1,beraber=1,sohbet=0,bahar=1,hayat=1,yani=0,karar=1,ihtiyac=2,insan=1,evla=1,şahane=1,tuhaf=1,hatta=1,nihayet=1,mera=1,deva=1,itiraf=2,adalı=2,şaka=1,tamam=1,dikkat=1)
def uzunmu(w,harf): # sözcüğün bu harfi, sözlükte uzun okunan (alıntı) ünlü mü
    u=[j for j,c in enumerate(w) if c in U]
    return any(w.startswith(k) and n<len(u) and u[n]==harf for k,n in UZUN.items())
def tara(r):
    X=[]
    for i,(w,c,o,q) in enumerate(r):
        if c not in U or i in(0,len(r)-1): continue
        p,n=r[i-1],r[i+1]
        if p[0]!=w or n[0]!=w or p[1] in U+'ğ' or n[1] in U+'ğy': continue
        j=i
        while j<len(r) and r[j][0]==w: j+=1
        X.append((n[2]-p[2],w,c,i,not any(x[1] in U for x in r[i+1:j])))
    if len(X)<2: return [],0
    m=st.median([x[0] for x in X]); m=min(m,st.median([x[0] for x in X if not x[4]] or [m])); m=max(95,min(m,140)); R=[]
    for d,w,c,i,son in X:
        k=ALK if uzunmu(w,i-next(q for q in range(i,-1,-1) if q==0 or r[q-1][0]!=w)) else 1.7 if son else 1.35
        if d>k*m and d-k*m>=12: R.append((i,w,c,d,round(k*m)))
    return R,m
def isle(f,r,out):
    R,m=tara(r); y,sr=sf.read(f); y=y if y.ndim==1 else y.mean(1); 
    for i,w,c,d,h in sorted(R,reverse=True):
        a,o,b=r[i-1][2]/1e3,r[i][2]/1e3,r[i+1][2]/1e3; s=a+.2*(b-a); e=b-.1*(b-a); oran=max(.5,1-(d-h)/1e3/(e-s))
        A=max(0,s-.25);B=min(len(y)/sr,e+.25); g=parselmouth.Sound(y[int(A*sr):int(B*sr)],sr); M=call(g,'To Manipulation',.005,70,650); T=call(M,'Extract duration tier'); call(T,'Remove points between',0,9); s1,e1=s-A,e-A; tr=.012
        for t,v in((max(.001,s1-.001),1),(s1+tr,oran),(e1-tr,oran),(e1+.001,1)): call(T,'Add point',t,v)
        call([M,T],'Replace duration tier'); z=call(M,'Get resynthesis (overlap-add)').values[0]; n0=int(s*sr)-int(A*sr); kes=len(y[int(A*sr):int(B*sr)])-len(z)
        n1=int(e*sr)-int(A*sr)-kes; o0=y[int(A*sr):int(B*sr)]; x=int(.008*sr); g1=np.linspace(0,1,x)
        Z=z.copy(); Z[:n0]=o0[:n0]; Z[n0:n0+x]=o0[n0:n0+x]*(1-g1)+z[n0:n0+x]*g1; q=len(Z)-n1; Z[n1:]=o0[-q:]; Z[n1-x:n1]=z[n1-x:n1]*(1-g1)+o0[-q-x:-q]*g1
        y=np.concatenate([y[:int(A*sr)],Z,y[int(B*sr):]])
    os.makedirs(os.path.dirname(out) or '.',exist_ok=True); sf.write(out,y,sr); return R
if __name__=='__main__':
    H=json.load(open(sys.argv[1])); S=sys.argv[3:]
    for f,r in H.items():
        if S and not any(s in f for s in S): continue
        R=isle(f,r,os.path.join(sys.argv[2],os.path.basename(f))); print(os.path.basename(f)[:-4],'|',', '.join(f'{w}/{c} {d}→{h}' for i,w,c,d,h in R))
