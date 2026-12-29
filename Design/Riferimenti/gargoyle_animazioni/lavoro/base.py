# Base delle animazioni: D ripulita (un pixel bianco sparso), tela 128x128, piedi sulla riga 111. Uso: uv run --with pillow python -B base.py
from PIL import Image
im=Image.open('../../gargoyle/prove/10.png').convert('RGBA')
im.putpixel((37,55),im.getpixel((36,55))); im.save('../../gargoyle.png'); im.save('../../gargoyle/gargoyle_D.png')
def tela(i): o=Image.new('RGBA',(128,128)); o.paste(i,(32,50)); return o
tela(im).save('sveglia.png')
im.putpixel((51,23),(28,38,50,255)); im.putpixel((52,24),(28,38,50,255)); tela(im).save('statua.png')
