# Due attacchi e due danni a confronto: ../anteprima_attacco_danno.gif. Uso: uv run --with pillow python -B confronto_azioni.py [FOGLIO]
import sys
from PIL import Image, ImageDraw, ImageFont
from monta import g, A, L, TERRA
V=A['Volo']; volo=[(i,m,-1) for i,m in zip(V[0],V[1])]
def s(f,ms,dx): return list(zip(f,ms,dx))
N={ # (fotogrammi, millisecondi, spostamento in pixel solo per l'anteprima)
 'Attacco 1: testata':volo+s(g('attaccoA',1,2,3,4,5),[60,60,80,110,50],[0,-1,-3,-4,0])
   +s(g('attaccoA',7,8,9,10),[55]*4,[8,16,24,30])+s(g('rimbalzo',2,3,4,5,6,7),[50,60,60,70,70,70],[30,24,17,10,5,2]),
 'Attacco 2: artigli':volo+s(g('attaccoB',2,3,5,6),[60,60,70,110],[0,-1,-3,-4])
   +s(g('attaccoB',7,8,9,10,11,12,13,14,15),[60,60,50,50,50,60,60,60,60],[14,20,22,22,20,16,11,6,2]),
 'Danno 1: leggero':volo+s(g('dannoA',2,3,4,5,6,7),[40,60,90,60,60,60],[-2,-6,-9,-7,-4,-2]),
 'Danno 2: forte':volo+s(g('dannoB',1,2,3,4,5,6,7),[50,50,70,90,60,60,60],[-2,-6,-10,-12,-9,-5,-2])}
z=5; W,H=104,70; passo=50; cw,ch=W*z,H*z+36; f=ImageFont.load_default(24); out=[]
for t in range(0,6000,passo):
    o=Image.new('RGB',(2*cw,2*ch),'#3a3743'); d=ImageDraw.Draw(o)
    for q,(tit,seq) in enumerate(N.items()):
        x0,y0=q%2*cw,q//2*ch; suolo=y0+36+60*z
        d.text((x0+cw//2,y0+20),tit,fill='#ffd866',font=f,anchor='mm'); d.rectangle((x0,suolo,x0+cw-1,y0+ch),fill='#25232d')
        u=t%sum(a[1] for a in seq)
        for im,ms,dx in seq:
            if u<ms: break
            u-=ms
        dx=(-14 if q<2 else 0)+max(dx,-12); k=im.resize((L*z,L*z),0); o.paste(k,(x0+((W-L)//2+dx)*z,suolo-(TERRA+13)*z),k)
    out.append(o)
p=Image.new('RGB',(2*cw,2*ch*6))
for k in range(6): p.paste(out[k*9],(0,k*2*ch))
p=p.quantize(128); q=[i.quantize(palette=p,dither=0) for i in out]
q[0].save('../anteprima_attacco_danno.gif',save_all=True,append_images=q[1:],duration=passo,loop=0)
for t,a in N.items(): print(t,sum(x[1] for x in a[7:]),'ms')
if len(sys.argv)>1:
    F=Image.new('RGB',(4*cw//2*2,3*ch))
    for j,i in enumerate([9,11,13,16,18,20]): F.paste(out[i].resize((cw,ch)),(j%4*cw,j//4*ch))
    F.save(sys.argv[1])
