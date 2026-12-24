from PIL import Image, ImageDraw, ImageFont
import os
S=os.environ['PANO_GIRDI']+'/'; D=os.environ['PANO_CIKTI']+'/'; F='Assets/_Pofi/Resources/Fonts/Baloo2-ExtraBold.ttf'
def f(n): return ImageFont.truetype(F,n)
def pano(ad, bas, satir, W=2400):
    y=130; P=[]
    for dosya, et in satir:
        im=Image.open(S+dosya).convert('RGB'); im=im.resize((W,round(im.height*W/im.width)),Image.LANCZOS); P.append((im,et,y)); y+=im.height+110
    c=Image.new('RGB',(W,y),'#F7F4EC'); d=ImageDraw.Draw(c); d.text((W/2,66),bas,font=f(60),fill='#24325C',anchor='mm')
    for im,et,yy in P:
        c.paste(im,(0,yy)); n=len(et)
        for i,t in enumerate(et): d.text((W*(i+.5)/n,yy+im.height+52),t,font=f(40),fill='#24325C',anchor='mm')
    c.save(D+ad,optimize=True); print(ad,c.size)
pano('1-okti-durus-secenekleri.png','Okti: üç kol duruşu',[('k1.png',['A · yana açılan','B · yukarı kıvrık','C · aşağı dökülen']),('f1b.png',['Uzun A','Uzun B','Uzun C','A yandan','A arkadan'])])
pano('2-okti-ve-bes-arkadas.png','Okti ve beş yeni arkadaş',[('f2.png',['Okti','Çıt','Seki','Tını','Kömür','Yel'])],3000)
pano('3-yakindan-yuzler.png','Yakından yüzler',[('f3a.png',['Okti','Çıt','Seki']),('f3b.png',['Tını','Kömür','Yel'])])
