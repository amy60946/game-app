# oyuncu sesli cümleleri parçalardan kurar: (anahtar, [parça | saniye…])
import json,glob,sys,subprocess,numpy as np,soundfile as sf,librosa
def oku(f,db0=-40):
    y,sr=sf.read(f); e=librosa.feature.rms(y=y,frame_length=int(.02*sr),hop_length=int(.01*sr))[0]; db=20*np.log10(e/e.max()+1e-7); i=np.where(db>db0)[0]
    y=y[max(0,int((i[0]*.01-.03)*sr)):int((i[-1]*.01+.1)*sr)].copy(); n=int(.008*sr); m=int(.04*sr); y[:n]*=np.linspace(0,1,n); y[-m:]*=np.linspace(1,0,m)
    r=librosa.feature.rms(y=y)[0]; return y/np.percentile(r,85)*.11,sr
SEC=json.load(open('parsec.json'))
H7,H9,H8='ref/efekt_h_pus_0_11.flac',None,None; P=lambda a:f"dene/p_{a}_{SEC[a]}.wav"
K={'42d1f30e6b589a06':[H7,.35,P('kum')],'8baf641a38b7e453':[H7],'136db2c4dbfc96d2':[P('koy1'),.35,H7],'5923ca19ca4933d2':[P('koy2'),.35,H7],'5f545a49854b0f8e':[P('pus1'),.25,H7],'7db6c8f6981a8b5e':[P('pus2'),.25,H7],
 '1e8e57bacdfbbc99':[P('tavan'),.4,P('mee')],'d45e4085dee38309':[P('kris'),.4,P('mee')],'a9d93dad7730f960':[P('hor')]}
import os; os.makedirs('oyunlu',exist_ok=True)
for k,ps in K.items():
    Y=[]; 
    for p in ps:
        if isinstance(p,float): Y.append(np.zeros(int(p*sr)))
        else: y,sr=oku(p); Y.append(y*(.68 if '/h_' in p or 'p_mee' in p else 1))
    y=np.concatenate(Y); y=y/max(1,np.abs(y).max()/.95); sf.write(f'oyunlu/{k}.wav',y,sr); print(k,round(len(y)/sr,1))
