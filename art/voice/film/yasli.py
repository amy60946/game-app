# yasli.py girdi çıktı perde_oranı formant hız : Praat ile ses rengini ağırlaştırır
import sys,soundfile as sf,parselmouth,numpy as np
from parselmouth.praat import call
def agir(y,sr,p,f,t):
    s=parselmouth.Sound(y,sr); pi=s.to_pitch(.01,65,500).selected_array['frequency']; m=float(np.median(pi[pi>0]))
    return call(s,'Change gender',65,500,f,m*p,1.0,t).values[0]
if __name__=='__main__':
    y,sr=sf.read(sys.argv[1]); sf.write(sys.argv[2],agir(y,sr,*map(float,sys.argv[3:6])),sr)
