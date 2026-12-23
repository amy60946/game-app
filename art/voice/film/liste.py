# liste.py [--hepsi] : oyunun okunacak satırlarından kaydı olmayanları (ya da hepsini) satirlar_tum.json'a yazar
import os,sys,json,tempfile
A=os.path.dirname(os.path.abspath(__file__)); hepsi='--hepsi' in sys.argv; sys.argv=[sys.argv[0],tempfile.mkdtemp()]; sys.path.insert(0,os.path.dirname(A))
import build_voice as B
B.G.set_out(sys.argv[1]); p=os.path.join(B.DST,'index.txt'); var={r.split('\t')[0] for r in open(p,encoding='utf-8') if r.strip()} if os.path.exists(p) else set()
L=[dict(key=l['key'],role=l['role'],who=l.get('who') or l['role'],text=l['text'],tts=l.get('tts') or l['text']) for l in B.catalog() if hepsi or l['key'] not in var]
json.dump(L,open(os.path.join(A,'satirlar_tum.json'),'w'),ensure_ascii=False,indent=1); print(len(L),'satır')
