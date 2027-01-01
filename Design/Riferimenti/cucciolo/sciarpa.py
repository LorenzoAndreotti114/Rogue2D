# Sciarpa piu' visibile sulla variante D, coi rossi del mantello del cavaliere. Uso: uv run --with pillow python -B sciarpa.py
from PIL import Image, ImageDraw, ImageFont
L,M,S,K=(224,48,44),(196,22,23),(122,8,9),(5,9,13)
base=Image.open('cucciolo_D.png').convert('RGBA')
# riga: [(x iniziale, colori)]
collo={14:[(13,'LM')],15:[(13,'LLM')],16:[(13,'MLLM')],17:[(14,'MLLLMM')],18:[(15,'SMMLLLLMM')],19:[(16,'SSMMMMMS')],20:[(16,'KKKKKKKK')]}
# coda al vento: esce dal nodo dietro il collo e passa davanti all'ala
coda={14:[(7,'LLLM')],15:[(4,'LLLLMMMMM')],16:[(1,'LLLMMMMMMMMS')],17:[(-1,'LLMMMMSSSSMMS')],18:[(-2,'MMMSS'),(6,'SSSS')],19:[(-1,'SS')]}
def dipingi(im,righe,dx,contorno):
    col=dict(L=L,M=M,S=S,K=K); px={(x+i+dx,y):col[c] for y,v in righe.items() for x,t in v for i,c in enumerate(t)}
    if contorno:
        for x,y in px:
            for a,b in ((1,0),(-1,0),(0,1),(0,-1)):
                if (x+a,y+b) not in px: im.putpixel((x+a,y+b),K+(255,))
    for p,c in px.items(): im.putpixel(p,c+(255,))
for nome,con in (('D1',False),('D2',True)):
    im=Image.new('RGBA',(32,32)); im.paste(base,(3,0))
    if con: dipingi(im,coda,3,True)
    dipingi(im,collo,3,False); im.save(f'cucciolo_{nome}.png')
def ritaglia(p):
    s=Image.open(p).convert('RGBA'); return s.crop(s.getbbox())
z=8; c=42; alto=56; terra=50
voci=[('Cavaliere','../cavaliere_A2.png',0),('D di prima','cucciolo_D.png',10),('D1','cucciolo_D1.png',10),('D2','cucciolo_D2.png',10)]
o=Image.new('RGB',(len(voci)*c*z,alto*z+40),'#3a3743'); d=ImageDraw.Draw(o); f=ImageFont.load_default(26)
d.rectangle((0,40+terra*z,o.width,o.height),fill='#25232d')
for n,(t,p,v) in enumerate(voci):
    s=ritaglia(p); print(t,s.size); g=s.resize((s.width*z,s.height*z),0)
    o.paste(g,(n*c*z+(c-s.width)//2*z,40+(terra-v-s.height)*z),g); d.text((n*c*z+c*z//2,22),t,fill='#ffd866',font=f,anchor='mm')
o.save('sciarpa.png')
