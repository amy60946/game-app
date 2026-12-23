# hece_lib.py (hece.py'nin işlev hâli);  <liste.json [[dosya,metin],…]> <çıktı.json> : harf harf hizalama, her ünlünün süresi (ms)
import re,torch,torchaudio
from transformers import Wav2Vec2ForCTC,Wav2Vec2Processor
torch.set_num_threads(4); N='mpoyraz/wav2vec2-xls-r-300m-cv8-turkish'
from transformers import Wav2Vec2FeatureExtractor,Wav2Vec2CTCTokenizer
tk=Wav2Vec2CTCTokenizer.from_pretrained(N); fe=Wav2Vec2FeatureExtractor.from_pretrained(N); m=Wav2Vec2ForCTC.from_pretrained(N).eval(); V=tk.get_vocab()
def temiz(t):
    t=t.replace('I','ı').replace('İ','i').lower().translate(str.maketrans('âîû','aiu')); t=re.sub(r"['’]",'',t); return re.sub(r'[^a-zçğıöşü ]+',' ',t).split()
def hizala(y,t):
    W=temiz(t); seq='|'.join(W); x=fe(y,sampling_rate=16000,return_tensors='pt').input_values
    with torch.no_grad(): lp=torch.log_softmax(m(x).logits,-1)
    ids=[V.get(c,V.get('[UNK]',0)) for c in seq]; a,s=torchaudio.functional.forced_align(lp,torch.tensor([ids]),blank=tk.pad_token_id)
    sp=torchaudio.functional.merge_tokens(a[0],s[0],blank=tk.pad_token_id); k=len(y)/16/lp.shape[1]; r=[];w=0
    for c,p in zip(seq,sp):
        if c=='|': w+=1; continue
        r.append([W[w],c,round((p.start+p.end)/2*k),round(p.score,2)])
    return r
