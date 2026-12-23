# is_yaz.py <satirlar.json> <is.jsonl> [tohum] : oyun satırlarını seçilen seslerle üretim işine çevirir
import json,sys,re,os; os.chdir(os.path.dirname(os.path.abspath(__file__)))
SES=dict(narrator=('anlatici_e4',1),okti=('okti3',1),mavi=('mavi3',3),kiskac=('kiskac_s3',1),tosbi=('tosbi',1),pus=('pus',1),nur=('nur4',1),pitir=('pitir4',2),hisir=('hisir',1),resident=('mavi3',3))
if os.path.exists('sesler.json'): SES.update({k:tuple(v) for k,v in json.load(open('sesler.json')).items()})
SAYI=dict(zip(map(str,range(1,13)),'bir iki üç dört beş altı yedi sekiz dokuz on on\u00a0bir on\u00a0iki'.split(' ')))|{'20':'yirmi','30':'otuz','50':'elli','100':'yüz','300':'üç yüz','365':'üç yüz altmış beş','500':'beş yüz','700':'yedi yüz'}
def metin(t):
    t=t.replace('"','').replace('“','').replace('”','').strip(); t=re.sub(r'^\.{2,}\s*','',t); t=re.sub(r'\.{2,}$','.',t); t=re.sub(r'\.{3,}(?=\s)','...',t); t=t.replace("1.300'den",'bin üç yüzden').replace('4.500','dört bin beş yüz').replace(' ›',','); t=re.sub(r'\d+',lambda m:SAYI[m[0]],t)
    t=re.sub(r'\b([A-ZÇĞİÖŞÜ]{2,})\b',lambda m:m[0][0]+m[0][1:].replace('I','ı').replace('İ','i').lower(),t)
    return t.translate(str.maketrans('âîû','aiu')) if os.environ.get('SAPKASIZ') else t
if __name__=='__main__':
    d=json.load(open(sys.argv[1])); d=d if isinstance(d,list) else next(v for v in d.values() if isinstance(v,list)); s=int(sys.argv[3]) if len(sys.argv)>3 else 7; sira={k:i for i,k in enumerate(SES)}
    with open(sys.argv[2],'w') as o:
        for l in sorted(d,key=lambda l:(sira[l['who']],l['key'])):
            v,r=SES[l['who']]; o.write(json.dumps(dict(f=f"tam/{l['key']}_{s}.wav",key=l['key'],who=l['who'],ses=v,ref=f'ref/{v}_{r}.flac',t=metin(l.get('tts') or l['text']),s=s),ensure_ascii=False)+'\n')
    print(len(d))
