"""senaryo.txt -> Resources/Data/story.json (sahneler, bölümler, yarım işler, bekçinin sayfaları; istekler, sürprizler ve öteki alanlar korunur).
Kullanım (depo kökünden): python3 -I docs/hikaye/kur.py
Satır biçimi:  # kimlik bölüm tetik[:değer] [after= before= until= nextDay fresh side job= page= art=] | özet
               konuşan: metin | kısa (8 yaş ve altı) | 13+ (yalnız esprili farkı varsa)"""
import json,os
K=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(K,'../../Assets/_Pofi/Resources/Data/story.json')
st=json.load(open(R,encoding='utf-8'))
sc=[];cur=None
for ln in open(os.path.join(K,'senaryo.txt'),encoding='utf-8'):
    ln=ln.rstrip('\n')
    if not ln.strip(): continue
    if ln.startswith('# '):
        head,summ=ln[2:].split(' | ',1); p=head.split()
        t,_,arg=p[2].partition(':')
        cur={'id':p[0],'chapter':int(p[1]),'trigger':t}
        if arg: cur['arg']=arg
        for x in p[3:]:
            k,_,v=x.partition('='); cur[k]=v if v else True
        cur['summary']=summ; cur['lines']=[]; sc.append(cur); continue
    who,rest=ln.split(': ',1); f=[x.strip() for x in rest.split(' | ')]
    l={'who':who,'text':f[0]}
    if len(f)>1 and f[1]!=f[0]: l['a']=f[1]
    if len(f)>2: l['c']=f[2]
    cur['lines'].append(l)
st['version']=2
st['names']['nur']='Bekçi Nur'
st['chapters']=[dict(n=i+1,title=t,hint=h,job=j) for i,((t,h),j) in enumerate(zip([
 ('Hapşıran sis','Kumsalda başlar'),('Yarım kulübe','Kıskaç\'a yardım edince açılır'),('Ben koyunum','Koydaki sis kalkınca açılır'),
 ('Tosbi Dede\'nin köprüsü','Pus\'la tanışınca açılır'),('Mağaranın yankısı','Köprü bitince açılır'),('Bağıran fener','Mağaranın yolu aydınlanınca açılır'),
 ('Saklambaç','Fener yanınca açılır'),('Fısıldayan ışık','Ada şenliğinden sonra açılır')],
 ['Kıskaç\'a iki Hindistan cevizi getir','Mavi\'nin kulübesini bitir','Koydaki sisi kaldır','Köprüyü onar','Mağaranın yolunu aydınlat','Feneri yak','Pus\'u bul, şenliğe çağır','Fenere fısıldamayı öğret']))]
st['jobs']=[dict(skill=k,who=w,title=t,steps=s) for k,w,t,s in [
 ('teamwork','kiskac','Kıskaç\'ın tabelası',['DÜK','DÜKK','DÜKKÂ','DÜKKÂN (ters)','DÜKKÂN']),
 ('knowledge','mavi','Mavi\'nin mektubu',['Boş kâğıt','Sevgili...','Sevgili arkadaşım','Zarf hazır','Mektup sana geldi']),
 ('stamina','tosbi','Tosbi Dede\'nin masalı',['Henüz başlamadı','Bir varmış...','...bir yokmuş','En heyecanlı yeri','Masal bitti']),
 ('strength','pitir','Pıtır\'ın boyu',['Yalnız kumu görüyor','Bir yaprak uzadı','Denizin yarısını gördü','Feneri gördü','Her yeri görüyor']),
 ('focus','hisir','Hışır\'ın şarkısı',['Yalnız yankı','İlk nota','Kelebek böldü','Kaldığı yeri buldu','Şarkı bitti']),
 ('kindness','pus','Pus\'un atkısı',['Bir yumak ip','İlk ilmek','Bir kol boyu','Kumsaldan tepeye','Herkese yetti'])]]
st['pages']=[dict(id='page_%d'%n,n=n,text=t,where=w,chapter=c) for n,t,w,c in [
 (1,'Feneri ben... Bunu sonra yazarım.','scene',4),
 (2,'Mavi mektupları hep yanlış kapıya bırakıyor. Böylece herkes birbiriyle tanıştı.','sparkle',4),
 (3,'Zirvede küçük, beyaz bir bulut yaşıyor. Geceleri fenere bakıp gözlerini kısıyor.','region:region_coconut_grove',4),
 (4,'Bu gece gök gürledi. Bulut bir kabardı, bir titredi. Fener de tam gözüne giriyor.','sparkle',5),
 (5,'Merdivenleri üçer üçer çıktım. Kolu tuttum ve... Mürekkebim bitti.','region:region_pier',5),
 (6,'Sabah zirveye baktım. Küçük bulutu göremedim. Her yer bembeyazdı.','sparkle',6),
 (7,'Biraz düşünmek için denize açıldım. Düşünmek uzun sürdü.','region:region_festival',7),
 (8,'Söyleyemediğim söz, söylediğim sözden ağırmış. Söyleyince kayık bile hafifledi.','region:region_mountain',8),
 (9,'Son sayfayı boş bıraktım. İstersen buraya kendi ada hikâyeni yazabilirsin.','lighthouse',1)]]
tips={'load_okti':'Evdeki işin onaylanınca adada bir taş ışıldar.','load_residents':'Her adalının yarım kalmış bir işi var. Defter\'e bak!','load_pier':'Tosbi Dede uyuyorsa sessiz ol. Ya da olma, duymaz.','load_cave':'Mağaranın yolunda altı ışık seni bekliyor.','load_ski':'Tepeden bakınca sis battaniyeye benziyor.'}
for a in st['arts']:
    if a['id'] in tips: a['tip']=tips[a['id']]
    if a['id']=='load_cave': a['chapter']=5
st['scenes']=sc
order=['version','chapters','jobs','names','scenes','pages']
out={k:st[k] for k in order}; out.update({k:v for k,v in st.items() if k not in out})
json.dump(out,open(R,'w',encoding='utf-8'),ensure_ascii=False,indent=1); open(R,'a').write('\n')
w=lambda x:len(x.split())
print(len(sc),'sahne',sum(len(s['lines']) for s in sc),'satır')
for s in sc:
    if len(s['lines'])>6: print('SATIR',s['id'])
    for l in s['lines']:
        if w(l['text'])>14: print('UZUN',s['id'],l['text'])
        if w(l.get('a',l['text']))>8: print('kısa uzun',s['id'],w(l.get('a',l['text'])),l.get('a',l['text']))
