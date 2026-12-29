# foglio.py <uscita> <cartelle o file>: tutti i fotogrammi, una riga per cartella
import sys,os,glob
from PIL import Image,ImageDraw
R=[sorted(glob.glob(a+'/*.png')) if os.path.isdir(a) else [a] for a in sys.argv[2:]]
z=2; n=min(9,max(map(len,R))); R=[r[i:i+n] for r in R for i in range(0,len(r),n)]
o=Image.new('RGB',(n*128*z,len(R)*128*z),'#3a3743'); d=ImageDraw.Draw(o)
for y,r in enumerate(R):
    d.line((0,(y*128+112)*z,o.width,(y*128+112)*z),fill='#6a6070')
    for x,f in enumerate(r):
        i=Image.open(f).convert('RGBA'); print(f,i.size,i.getbbox()) if x==0 else 0
        i=i.resize((i.width*z,i.height*z),0); o.paste(i,(x*128*z,y*128*z),i); d.rectangle((x*128*z,y*128*z,(x+1)*128*z,(y+1)*128*z),outline='#55505f'); d.text((x*128*z+4,y*128*z+4),str(x),fill='white')
o.save(sys.argv[1])
