import numpy as np, math, os
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
R='../../../Assets/Sprites/'; U=16
rng=np.random.default_rng(7)
def apri(p): return Image.open(p).convert('RGBA')
# ---------- tavolozza roccia (fredda, scura)
def rampa(*h): return np.array([[int(c[i:i+2],16) for i in(0,2,4)] for c in h],float)
LONTANO=rampa('0f1a22','14232c','1a2d36','213842')
MEDIO  =rampa('0d1218','131b22','1a242b','232f35')
VICINO =rampa('0b0c10','14151a','1e1f23','2a2a2d')
def voronoi(w,h,passo,seme,sy=.7):
    r=np.random.default_rng(seme); nx,ny=w//passo+3,int(h/(passo*sy))+3
    px=(np.arange(nx)[None,:]+r.random((ny,nx))-1)*passo; py=(np.arange(ny)[:,None]+r.random((ny,nx))-1)*passo*sy
    P=np.stack([px.ravel(),py.ravel()],1); tono=r.random(len(P))
    Y,X=np.mgrid[0:h,0:w]; cx=(X/passo).astype(int)+1; cy=(Y/(passo*sy)).astype(int)+1
    d1=np.full((h,w),1e9); d2=d1.copy(); q=np.zeros((h,w),int)
    for i in range(-3,4):          # solo le celle vicine, non tutte
        for j in range(-2,3):
            k=np.clip(cy+i,0,ny-1)*nx+np.clip(cx+j,0,nx-1)
            d=(X-P[k,0])**2+((Y-P[k,1])*1.3)**2
            meglio=(d<d1); d2=np.where(meglio,d1,np.where((k!=q)&(d<d2),d,d2)); q=np.where(meglio,k,q); d1=np.where(meglio,d,d1)
    return np.sqrt(d2)-np.sqrt(d1), tono[q], (X-P[q,0])/passo, (Y-P[q,1])/passo
def liscio(n,passo,seme):
    r=np.random.default_rng(seme).random(n//passo+3); x=np.arange(n)/passo; i=x.astype(int); f=x-i; f=f*f*(3-2*f)
    return r[i]*(1-f)+r[i+1]*f
def strato(w,h,ramp,passo,seme,sopra,sotto,punte,colonne):
    """roccia col vuoto in mezzo: profilo sopra e sotto, punte, colonne che si stringono al centro"""
    s=sopra+10*(liscio(w,23,seme)-.5)+6*(liscio(w,7,seme+1)-.5); g=sotto+8*(liscio(w,29,seme+2)-.5)+5*(liscio(w,6,seme+3)-.5)
    r=np.random.default_rng(seme+9)
    for x0,l,a,su in punte:
        x=np.abs(np.arange(w)-x0+1.5*np.sin(np.arange(w)))
        p=a*np.clip(1-x/l,0,1)**1.35
        if su: s=np.maximum(s,sopra+p)
        else: g=np.maximum(g,sotto+p)
    Y,X=np.mgrid[0:h,0:w]; m=(Y<s)|(Y>h-g)
    for x0,l in colonne:
        t=np.abs(np.arange(h)/h-.5)*2; lar=l*(.5+.9*t**2.2)+3*(liscio(h,9,seme+int(x0))-.5)
        c=x0+4*(liscio(h,31,seme+int(x0)+1)-.5); m|=np.abs(X-c[:,None])<lar[:,None]
    e,t,lx,ly=voronoi(w,h,passo,seme)
    v=1+(t>.45)+(t>.88)*1-((lx+ly)>.55)*1; v=np.where(e<1.1,0,v); v=np.where((-(lx+ly)>.62)&(e>1.1),v+1,v)
    su_=np.roll(m,1,0); sn=np.roll(m,1,1); giu=np.roll(m,-1,0)
    v=np.where(m&~sn,v+1,v); v=np.where(m&~giu,0,v); v=np.clip(v,0,3).astype(int)
    o=np.zeros((h,w,4),np.uint8); o[...,:3]=ramp[v]; o[...,3]=m*255
    return Image.fromarray(o)
W,H=384,160     # interno: 24x10 unita'
def fondo_lontano(w,h):
    Y,X=np.mgrid[0:h,0:w]
    a=np.exp(-(((X-w*.36)/95)**2+((Y-h*.52)/50)**2))+.75*np.exp(-(((X-w*.78)/60)**2+((Y-h*.6)/42)**2))
    bay=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16
    ramp=rampa('0a1016','0e1820','13222b','193039','214049'); q=np.clip(a*4.3+(bay[Y%4,X%4]-.5)*.7,0,4).round().astype(int)
    return Image.fromarray(ramp[q].astype(np.uint8)).convert('RGBA')
WL=W+64
lontano=fondo_lontano(WL,H)
lontano.alpha_composite(strato(WL,H,LONTANO,13,21,20,12,
  [(60,9,46,1),(92,7,30,1),(150,12,58,1),(178,6,26,1),(232,8,40,1),(300,11,52,1),(372,8,36,1),
   (74,9,30,0),(128,12,44,0),(205,8,26,0),(262,12,38,0),(338,9,30,0),(392,9,40,0)],[(30,13),(268,9),(425,12)]))
medio=strato(W,H,MEDIO,17,55,16,9,
  [(44,10,50,1),(70,6,24,1),(128,7,34,1),(196,9,30,1),(222,6,44,1),(286,10,40,1),(345,8,30,1),
   (92,12,24,0),(180,10,18,0),(250,9,30,0),(330,12,22,0)],[(6,17),(112,11),(312,13),(378,16)])
# ---------- pezzi Pixellab portati sui colori della roccia
def tinta(im,f):
    a=np.array(im).astype(float); a[...,:3]=np.clip(f(a[...,:3]),0,255); return Image.fromarray(a.astype(np.uint8))
def smorza(c):
    l=c.mean(2,keepdims=True); k=np.where(l>105,.62,1.0)       # orlo di pietra meno bianco
    return c*k*np.array([.93,1.0,1.04])
roccia=tinta(apri('gen/roccia.png'),smorza)
def pietra(c):
    l=c.mean(2,keepdims=True); return (l*.62+6)*np.array([1.0,.97,.95])
stalat=tinta(apri('gen/stalattiti.png'),pietra); stalag=tinta(apri('gen/stalagmiti.png'),pietra)
b=stalat.getbbox(); stalat=stalat.crop(b); b=stalag.getbbox(); stalag=stalag.crop(b)
funghi=apri('gen/funghi.png'); funghi=funghi.crop(funghi.getbbox())
def smf(c):
    verde=(c[...,1:2]>c[...,2:3]*1.25)
    return np.where(verde,c*np.array([.45,.55,.6]),c*np.array([.9,.86,.86]))
funghi=tinta(funghi,smf)
ombra=tinta(stalag,lambda c:(c.mean(2,keepdims=True)*.36+8)*np.array([.75,1.0,1.2]))
# ---------- mondo: x -46..-10, y -3..15
X0,X1,Y0,Y1=-47,-10,-5,21
def px(x): return round((x-X0)*U)
def py(y): return round((Y1-y)*U)
pieni=np.zeros((80,80),bool)
def riempi(a,b,c,d,v=True): pieni[a+60:b+60,c+20:d+20]=v
riempi(-52,-7,-16,2); riempi(-52,-14,0,24)
riempi(-18,-14,2,4,False); riempi(-42,-18,2,12,False)
for q in [(-42,-39,11,12),(-36,-34,11,12),(-23,-21,11,12),(-21,-18,10,12),       # soffitto irregolare
          (-42,-40,2,4),(-38,-34,5,6),(-32,-28,7,8),(-26,-22,5,6)]: riempi(*q)    # masso e piattaforme
TES=[-1,15,8,9,0,11,14,7,13,4,1,10,3,2,5,6]
erba=apri(R+'Giardini_Terreno.png')
def terreno(f):
    o=Image.new('RGBA',(px(X1),py(Y0)),(0,0,0,0)); P=lambda x,y:pieni[x+60,y+20]
    for x in range(X0,X1+1):
        for y in range(Y0,Y1+1):
            a=P(x-1,y)*1|P(x,y)*2|P(x-1,y-1)*4|P(x,y-1)*8; t=TES[a]
            if t<0: continue
            tt=f.crop((t%4*16,t//4*16,t%4*16+16,t//4*16+16)); X=px(x-.5); Y=py(y+.5)
            o.paste(tt,(X,Y))
    return o
ra,te=np.array(terreno(roccia)),np.array(terreno(erba))
hh,ww=ra.shape[:2]; _,to,_,_=voronoi(ww,hh,9,3)
_X=np.mgrid[0:hh,0:ww][1]; conf=px(-17.4)+9*(liscio(hh,19,4)-.5)[:,None]+(to-.5)*22
ter=Image.fromarray(np.where((_X<conf)[...,None],ra,te))
# la roccia si perde nel buio allontanandosi dalla grotta
def buio(t):
    from collections import deque
    a=np.array(t).astype(float); h,w=a.shape[:2]; vuoto=np.zeros((h,w),bool)
    for x in range(X0,X1):
        for y in range(Y0,Y1):
            if not pieni[x+60,y+20]: vuoto[py(y+1):py(y),px(x):px(x+1)]=True
    d=np.where(vuoto,0,999.)
    for _ in range(2):
        for i in range(1,h): d[i]=np.minimum(d[i],d[i-1]+1)
        for i in range(h-2,-1,-1): d[i]=np.minimum(d[i],d[i+1]+1)
        for i in range(1,w): d[:,i]=np.minimum(d[:,i],d[:,i-1]+1)
        for i in range(w-2,-1,-1): d[:,i]=np.minimum(d[:,i],d[:,i+1]+1)
    Y,X=np.mgrid[0:h,0:w]; bay=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16
    l=np.clip((d-12)/8+bay[Y%4,X%4]-.5,0,4).round(); k=np.array([1,.78,.58,.42,.3])[l.astype(int)]
    k=np.where(_X<conf,k,1-(1-k)*np.clip(1-(_X-conf)/12+(bay[Y%4,X%4]-.5)*.5,0,1)); a[...,:3]*=k[...,None]; return Image.fromarray(a.astype(np.uint8))
ter=buio(ter)
def appoggia(o,im,x,y,sopra=False,specchio=False):
    if specchio: im=im.transpose(0)
    o.alpha_composite(im,(max(0,px(x)-im.width//2),py(y) if sopra else py(y)-im.height))
radici=apri(R+'Giardini_RadiciPendenti.png')
def pezzo(i):    # una stalattite sola
    c=[(0,26),(24,42),(40,58),(55,74),(72,96)][i]; q=stalat.crop((min(c[0],stalat.width-4),0,min(c[1],stalat.width),stalat.height)); return q.crop(q.getbbox())
FUNGHI=[(-41,4),(-36,6),(-33.7,2),(-23,6),(-20,2)]
cav=apri(R+'Cavaliere_Idle_Sinistra.png').crop((0,0,64,64)); can=apri(R+'Cane_Idle.png').crop((0,0,64,64)); gua=apri(R+'Guardia_Idle.png').crop((0,0,96,96)); cuo=apri(R+'Giardini_Cuore.png')
GOCCE=[(-37.3,11,6,.0),(-30.7,12,8,.4),(-24,12,6,.7)]
def alone(o,luci):
    a=np.array(o).astype(float); h,w=a.shape[:2]; Y,X=np.mgrid[0:h,0:w]
    for x,y,r,c,f in luci:
        d=np.sqrt((X-px(x))**2+(Y-py(y))**2)/(r*U); k=np.clip(1-d,0,1)**2*f; k=(k*8).round()/8
        a[...,:3]=a[...,:3]*(1+k[...,None]*np.array(c))+k[...,None]*np.array(c)*9
    a[...,3]=255; return Image.fromarray(np.clip(a,0,255).astype(np.uint8))
def decori():      # tutto cio' che sta fermo davanti alla parete
    dietro=Image.new('RGBA',(px(X1),py(Y0)))
    for x,y,s in[(-37.5,2,0),(-26.5,2,1)]: appoggia(dietro,ombra,x,y-.1,specchio=s)
    for i,x,y in[(0,-38.3,12),(1,-33,12),(3,-31.9,12),(4,-29,12),(2,-27.7,12),(1,-24,12),(3,-22,11),(4,-40.3,11),(0,-20,10)]: appoggia(dietro,pezzo(i),x,y+.2,True)
    for i,x,y in[(4,-36.8,5),(2,-30.9,7),(4,-29,7),(4,-23.2,5)]:
        s=pezzo(i); appoggia(dietro,s.crop((0,s.height//2,s.width,s.height)),x,y+.15,True)
    for x,y in[(-34.6,11.9),(-25.6,11.9),(-19.5,10)]: appoggia(dietro,radici,x,y+.3,True)
    return dietro
def fondo_largo(im):    # mezza unita' in piu' per lato, dietro l'orlo della roccia
    g=im.resize((im.width+16,im.height+16),0); g.paste(im,(8,8)); return g
def passaggio():
    q=Image.new('RGBA',(72,40),(13,18,24,255)); pas=medio.crop((0,0,64,32)); q.alpha_composite(pas,(0,8)); q.alpha_composite(pas.crop((0,0,64,8)).transpose(1)); return q
def scena(t=0.,cam=0.,personaggi=True):
    o=Image.new('RGBA',(px(X1),py(Y0)),(254,177,101,255))
    f=Image.new('RGBA',(W,H)); f.paste(lontano.crop((32+round(cam),0,32+round(cam)+W,H)),(0,0)); f.alpha_composite(medio)
    g=f.resize((W+16,H+16),0); g.paste(f,(8,8)); o.paste(g,(px(-42.5),py(12.5)))
    o.paste(passaggio(),(px(-18.5),py(4.5)))
    o.alpha_composite(decori())
    for x,y in FUNGHI: appoggia(o,funghi,x,y-.15)
    if personaggi:
        appoggia(o,cuo,-30,8.9)
        appoggia(o,cav,-31,2-.3); appoggia(o,can,-37.5,2-.3); appoggia(o,gua,-23.5,2-.55,specchio=True)
    o.alpha_composite(ter)
    P=o.load()
    for x,a,b,fa in GOCCE:
        k=(t+fa)%1; y=a-1.8-(a-1.8-b)*min(1,(k/.55)**2)
        if k<.55:
            for j in(0,1): P[px(x),py(y)-j]=(140,200,205,255)
        elif k<.7:
            e=1+int((k-.55)*20)
            for s in(-1,1): P[px(x)+s*e,py(b)-2]=(140,200,205,255)
    puls=.9+.18*math.sin(t*2*math.pi)
    luci=[(x,y+1,4.2,(.35,1.25,1.3),puls) for x,y in FUNGHI]
    if personaggi: luci.append((-30,9.2,3.2,(1.3,.35,.35),.9))
    return alone(o,luci)
N=24
def fot(i):
    t=i/N; return scena(t,14*math.sin(2*math.pi*t)).convert('RGB').crop((px(-44),py(14),px(-44)+427,py(14)+240))
if __name__=='__main__':
    s=scena().crop((px(-46),py(15),px(-10),py(-3))); s.convert('RGB').resize((s.width*2,s.height*2),0).save('scena.png')
    F=[fot(i) for i in range(N)]
    tav=Image.new('RGB',(427,240*3+120)); [tav.paste(F[k],(0,240*n)) for n,k in enumerate((0,6,14))]
    # cuore e cavaliere ingranditi: cosi' i rossi entrano nella tavolozza
    c=F[0].crop((px(-31)-px(-44)-22,192-46,px(-31)-px(-44)+26,194)); tav.paste(c.resize((190,120),0),(0,720))
    c=F[0].crop((px(-30)-px(-44)-9,py(9.9)-py(14),px(-30)-px(-44)+9,py(8.7)-py(14))); tav.paste(c.resize((230,120),0),(195,720))
    pal=tav.quantize(255,method=Image.Quantize.MEDIANCUT,kmeans=2,dither=0)
    G=[q.quantize(palette=pal,dither=0).resize((854,480),0) for q in F]
    G[0].save('anteprima.gif',save_all=True,append_images=G[1:],duration=110,loop=0)
    # immagini per Unity
    def salva(im,nome): im.save(R+'Giardini_Grotta'+nome+'.png')
    def taglia(im,x0,x1,y0,y1): return im.crop((px(x0),py(y1),px(x1),py(y0)))
    salva(taglia(ter,-46.5,-13.5,-4.5,20.5),'Roccia')
    salva(taglia(ter,-18.5,-13.5,3.5,8.5),'Soffitto')
    par=Image.new('RGBA',ter.size); par.alpha_composite(fondo_largo(medio),(px(-42.5),py(12.5)))
    par.paste(passaggio(),(px(-18.5),py(4.5))); par.alpha_composite(decori())
    salva(taglia(par,-42.5,-14,1.5,12.5),'Parete')
    salva(fondo_largo(lontano),'Fondo')
    f=Image.new('RGBA',(funghi.width+funghi.width%2,funghi.height+funghi.height%2)); f.paste(funghi,(0,f.height-funghi.height)); salva(f,'Funghi')
    salva(Image.new('RGBA',(2,2),(140,200,205,255)),'Goccia')
    print(f.size)
