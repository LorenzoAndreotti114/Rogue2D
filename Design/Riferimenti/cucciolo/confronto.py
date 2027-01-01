# Foglio di tutte le prove. Uso: uv run --with pillow python -B confronto.py USCITA
import sys
from PIL import Image, ImageDraw, ImageFont
z=5; c=34*z; im=Image.new('RGB',(8*c,8*(c+18)),'#3a3743'); d=ImageDraw.Draw(im); f=ImageFont.load_default(16)
for n in range(64):
    s=Image.open(f'prove/{n+1:02}.png').convert('RGBA'); x,y=n%8*c,n//8*(c+18)
    s=s.resize((s.width*z,s.height*z),0); im.paste(s,(x+z,y+18),s); d.text((x+4,y),f'{n+1:02}',fill='#ffd866',font=f)
im.save(sys.argv[1])
