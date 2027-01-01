# foglio.py USCITA CARTELLE... : tutti i fotogrammi grezzi, una riga per cartella. Uso: uv run --with pillow python -B foglio.py ...
import sys,glob
from PIL import Image,ImageDraw
R=[(c,sorted(glob.glob(c+'/*.png'))) for c in sys.argv[2:]]; z=3; n=9
R=[(c,r[i:i+n],i) for c,r in R for i in range(0,len(r),n)]
o=Image.new('RGB',(n*64*z,len(R)*64*z),'#3a3743'); d=ImageDraw.Draw(o)
for y,(c,r,k) in enumerate(R):
    for x,f in enumerate(r):
        i=Image.open(f).convert('RGBA'); i=i.resize((i.width*z,i.height*z),0); o.paste(i,(x*64*z,y*64*z),i)
        d.rectangle((x*64*z,y*64*z,(x+1)*64*z,(y+1)*64*z),outline='#55505f'); d.text((x*64*z+4,y*64*z+2),f'{c.split("/")[-1]} {x+k}',fill='white')
o.save(sys.argv[1])
