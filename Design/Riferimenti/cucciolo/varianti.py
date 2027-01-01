# Le quattro varianti accanto a cavaliere e gargoyle adulto, stessa scala. Uso: uv run --with pillow python -B varianti.py
from PIL import Image, ImageDraw, ImageFont
def ritaglia(p):
    s=Image.open(p).convert('RGBA'); return s.crop(s.getchannel('A').point(lambda a:255*(a>40)).getbbox())
z=6; c=46; alto=62; terra=54
voci=[('Cavaliere','../cavaliere_A2.png',0),('Gargoyle','../gargoyle_animazioni/piccolo/B_meta/Gargoyle_Statua.png',0)]+[(k,f'cucciolo_{k}.png',12) for k in 'ABCD']
im=Image.new('RGB',(len(voci)*c*z,alto*z+40),'#3a3743'); d=ImageDraw.Draw(im); f=ImageFont.load_default(26)
d.rectangle((0,40+terra*z,im.width,im.height),fill='#25232d')
for n,(t,p,volo) in enumerate(voci):
    s=ritaglia(p); print(t,s.size); x=n*c*z
    g=s.resize((s.width*z,s.height*z),0); im.paste(g,(x+(c-s.width)//2*z,40+(terra-volo-s.height)*z),g)
    d.text((x+c*z//2,22),t,fill='#ffd866',font=f,anchor='mm')
im.save('varianti.png')
