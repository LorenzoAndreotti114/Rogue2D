# Monta le animazioni del cucciolo: strisce da 64x64 in .., ../anteprima.gif. Chi sta a terra poggia sulla riga 47.
# Uso: uv run --with pillow python -B monta.py
from PIL import Image, ImageDraw, ImageFont
L=64; TERRA=47
def g(n,*k): return [Image.open(f'grezzi/{n}/{i:02}.png').convert('RGBA') for i in k]
def giu(im,dy): o=Image.new('RGBA',(L,L)); o.paste(im,(0,dy)); return o
def piede(im): return im.getbbox()[3]-1
def a_terra(f): return [giu(i,TERRA-piede(i)) for i in f]
def pietra(im,q=1):   # tutto grigio pietra, sciarpa compresa
    o=im.copy(); p=o.load()
    for y in range(L):
        for x in range(L):
            r,v,b,a=p[x,y]
            if a and max(r,v,b)>40:
                l=.3*r+.59*v+.11*b; l=l*1.15+14; t=(l*.97,l,l*1.04)
                p[x,y]=tuple(int(c*(1-q)+min(255,k)*q) for c,k in zip((r,v,b),t))+(255,)
    return o
st=g('statua',2,3,4,6,8); st=[pietra(i,q) for i,q in zip(st,(.25,.5,.75,1,1))]
A={ # nome: (fotogrammi, millisecondi, ciclo)
 'Gabbia':(a_terra(g('seduto',10,9,8,7,8,9)),[260,160,160,260,160,160],1),
 'Decollo':(g('seduto',5,4,3,2,1,0),[70,60,60,60,60,60],0),
 'Volo':(g('volo',0,1,2,3,9,10,11),[70,55,55,70,70,60,60],1),
 'Attacco':(g('attaccoB',2,3,5,6,7,8,9,10,11,12,13,14,15),[60,60,70,110,60,60,50,50,50,60,60,60,60],0),
 'Statua':(a_terra(st),[45,45,45,60,505],0),
 'Risveglio':(a_terra([pietra(i,q) for i,q in zip(g('statua',6,3),(.6,.2))])+g('statua',1),[70,70,70],0),
 'Danno':(g('dannoB',1,2,3,4,5,6,7),[50,50,70,90,60,60,60],0),
 'Caduta':(g('caduta',7,8),[80,80],1),
 'ATerra':(a_terra(g('caduta',9,10,11,12)),[60,70,80,900],0)}
def quota(nome,k,t,n):  # altezza da terra, solo per l'anteprima
    import math
    V=12
    if nome=='Volo': return V+round(2*math.sin(t*2*math.pi))
    if nome in('Gabbia','ATerra','Risveglio'): return 0
    if nome=='Decollo': return round(V*(k+1)/n)
    if nome=='Statua': return max(0,V-5*(k+1))
    if nome=='Caduta': return max(0,V-round(V*t))
    return V
# sequenze dell'anteprima: (titolo, [(animazione, ripetizioni)])
R=[('Nella gabbia, poi libero',[('Gabbia',2),('Decollo',1),('Volo',2)]),('Volo',[('Volo',1)]),
   ('Attacco con gli artigli',[('Volo',1),('Attacco',1)]),
   ('Si difende: statua',[('Volo',1),('Statua',1),('Risveglio',1),('Volo',1)]),
   ('Danno',[('Volo',1),('Danno',1),('Volo',1)]),('Caduta',[('Volo',1),('Caduta',2),('ATerra',1)])]
def tempi(seq):
    o=[]
    for n,rip in seq:
        f,ms,_=A[n]; tot=len(f)*rip; c=0
        for r in range(rip):
            for k,i in enumerate(f):
                t=(c/tot if n=='Caduta' else k/len(f)); o.append((i,ms[k],quota(n,k,t,len(f)),n,c/tot)); c+=1
    return o
if __name__=='__main__':
    for n,(f,ms,c) in A.items():
        s=Image.new('RGBA',(L*len(f),L)); [s.paste(i,(L*k,0)) for k,i in enumerate(f)]; s.save(f'../Cucciolo_{n}.png')
        print(n,len(f),sum(ms),'ms','ciclo' if c else '','piede',[piede(i) for i in f])
    z=4; W,H=104,76; passo=50; durata=6000; ft=ImageFont.load_default(20); T=[tempi(s) for _,s in R]; out=[]
    for t in range(0,durata,passo):
        o=Image.new('RGB',(3*W*z,2*(H*z+30)),'#3a3743'); d=ImageDraw.Draw(o)
        for q,(tit,_) in enumerate(R):
            x0,y0=q%3*W*z,q//3*(H*z+30); d.text((x0+W*z//2,y0+16),tit,fill='#ffd866',font=ft,anchor='mm')
            suolo=y0+30+66*z; d.rectangle((x0,suolo,x0+W*z-1,y0+30+H*z),fill='#25232d')
            tot=sum(a[1] for a in T[q]); u=t%tot
            for im,ms,alt,n,a in T[q]:
                if u<ms: break
                u-=ms
            dx=0
            if q==2: dx=-14+([0,-1,-3,-4,14,20,22,22,20,16,11,6,2][round(a*13)] if n=='Attacco' else 0)
            if q==4 and n=='Danno': dx=[-2,-6,-10,-12,-9,-5,-2][round(a*7)]
            g4=im.resize((L*z,L*z),0); o.paste(g4,(x0+((W-L)//2+dx)*z,suolo-(TERRA+1+alt)*z),g4)
        out.append(o)
    pal=out[0].quantize(64); pal=Image.new('RGB',(out[0].width,out[0].height*4))
    for k in range(4): pal.paste(out[k*len(out)//4],(0,k*out[0].height))
    pal=pal.quantize(128); out=[i.quantize(palette=pal,dither=0) for i in out]
    out[0].save('../anteprima.gif',save_all=True,append_images=out[1:],duration=passo,loop=0)
    import sys
    if len(sys.argv)>1:
        k=[0,14,18,22,26,30,34,40,46,60]; f=Image.new('RGB',(out[0].width//2*2,out[0].height//2*5))
        for j,i in enumerate(k): f.paste(out[i].convert('RGB').resize((out[0].width//2,out[0].height//2)),(j%2*out[0].width//2,j//2*(out[0].height//2)))
        f.save(sys.argv[1])
