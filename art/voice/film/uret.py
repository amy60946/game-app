# uret.py is.jsonl  her satır {"f":çıktı,"ses":kadro kimliği,"ref":dosya,"t":metin,"s":tohum}; var olanı atlar, dosya sonunda yeniden okur
import sys,os,random,json,time; A=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,A); os.chdir(A)
os.environ.setdefault('HF_HUB_OFFLINE','1')
import numpy as np,torch,soundfile as sf
from kadro import K
from voxcpm import VoxCPM
m=VoxCPM.from_pretrained("openbmb/VoxCPM2",load_denoiser=False,optimize=False,device="mps"); sr=m.tts_model.sample_rate
KV=int(os.environ.get('KV','1536')); tm=m.tts_model
if KV:
    from voxcpm.model.voxcpm2 import get_dtype
    for a in(tm.base_lm,tm.residual_lm): a.kv_cache=None; a.setup_cache(1,KV,tm.device,get_dtype(tm.config.dtype))
torch.mps.empty_cache(); say=0
while True:
    J=[json.loads(l) for l in open(sys.argv[1]) if l.strip()]; J=[j for j in J if not os.path.exists(j['f'])]
    if not J: break
    for j in J[:20]:
        s=j['s']; random.seed(s);np.random.seed(s);torch.manual_seed(s); b=time.time()
        if j.get('tas'): w=m.generate(text=f"({j['tas']}){j['t']}",cfg_value=2.0,inference_timesteps=30)
        elif j.get('stil'): w=m.generate(text=f"({j['stil']}){j['t']}",reference_wav_path=j['ref'],cfg_value=2.0,inference_timesteps=j.get('adim',30))
        else: w=m.generate(text=j['t'],prompt_wav_path=j['ref'],prompt_text=j.get('rt') or K[j['ses']][1],reference_wav_path=j['ref'],cfg_value=2.0,inference_timesteps=j.get('adim',30))
        os.makedirs(os.path.dirname(j['f']),exist_ok=True); sf.write(j['f']+'.tmp.wav',w,sr); os.rename(j['f']+'.tmp.wav',j['f']); torch.mps.empty_cache(); say+=1; print(j['f'],round(len(w)/sr,1),'sn',round(time.time()-b),'sn',flush=True)
        if say>=400: os.execv(sys.executable,[sys.executable,'-u']+sys.argv)
print('BİTTİ',flush=True)
