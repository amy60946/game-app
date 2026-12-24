# vurgu.py <denetim.json> <sözcük kökü> dosya... : sözcükteki her ünlünün süresini ve perdesini (cümle ortancasına göre yarım ton) ölçer
import json,sys,numpy as np,parselmouth
R=json.load(open(sys.argv[1])); kok=sys.argv[2]
def olc(f,kok=kok):
    s=parselmouth.Sound(f); p=s.to_pitch_ac(time_step=.005,pitch_floor=60,pitch_ceiling=600); T=p.xs(); F=p.selected_array['frequency']; m=np.median(F[F>0])
    H=R[f]['hece']; son=s.duration*1000; out=[]; i=0
    while i<len(H):
        n=i+1
        while n<len(H) and H[n][0]==H[i][0] and not(n-i>=len(H[i][0])): n+=1
        if H[i][0].startswith(kok):
            for q in range(i,n):
                if H[q][1] in 'aeıioöuü':
                    a=H[q][2]; b=H[q+1][2] if q+1<len(H) else min(son,a+200); w=F[(T*1000>=a-10)&(T*1000<=b)]; w=w[w>0]
                    out.append((H[q][1],b-a,round(12*np.log2(np.median(w)/m),1) if len(w) else None))
        i=n
    st=12*np.log2(F[F>0]/m); return out,round(float(np.percentile(st,95)-np.percentile(st,5)),1),round(R[f].get('hizlama',0),1)
if __name__=='__main__':
    for f in sys.argv[3:]: o,a,h=olc(f); print(f.split('/')[-1][:-4],' '.join(f'{u}{int(d)}ms{p:+}' if p is not None else f'{u}{int(d)}ms?' for u,d,p in o),'| cümle açıklığı',a,'yt | hız',h)
