# Sciarpa della D rifatta con Pixellab. Uso: uv run --with pillow python -B sciarpa_pixellab.py
from PIL import Image, ImageDraw, ImageFont
def ritaglia(p):
    s=Image.open(p).convert('RGBA'); return s.crop(s.getchannel('A').point(lambda a:255*(a>40)).getbbox())
z=7; c=42; alto=56; terra=50
voci=[('Cavaliere','../cavaliere_A2.png',0),('D di prima','cucciolo_D.png',10)]+[(str(n),f'prove/sciarpa_{n}.png',10) for n in (1,2,3,4)]
o=Image.new('RGB',(len(voci)*c*z,alto*z+40),'#3a3743'); d=ImageDraw.Draw(o); f=ImageFont.load_default(26)
d.rectangle((0,40+terra*z,o.width,o.height),fill='#25232d')
for n,(t,p,v) in enumerate(voci):
    s=ritaglia(p); print(t,Image.open(p).size,s.size); g=s.resize((s.width*z,s.height*z),0)
    o.paste(g,(n*c*z+(c-s.width)//2*z,40+(terra-v-s.height)*z),g); d.text((n*c*z+c*z//2,22),t,fill='#ffd866',font=f,anchor='mm')
o.save('sciarpa_pixellab.png')
