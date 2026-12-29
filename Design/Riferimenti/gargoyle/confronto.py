# Confronto delle varianti: tutti appoggiati sull'ultimo pixel visibile. Uso: uv run --with pillow python -B confronto.py
import os, sys
from PIL import Image, ImageDraw, ImageFont
os.chdir(os.path.dirname(os.path.abspath(__file__)))
def foglio(voci, nome, colonne, z=4, cella=76, alto=72):
    righe = -(-len(voci)//colonne); im = Image.new('RGB', (colonne*cella*z, righe*(alto*z+44)), '#3a3743'); d = ImageDraw.Draw(im)
    f = ImageFont.load_default(24)
    for n, (t, p) in enumerate(voci):
        x0, y0 = (n % colonne)*cella*z, (n//colonne)*(alto*z+44)
        s = Image.open(p).convert('RGBA'); s = s.crop(s.getchannel('A').point(lambda a: 255*(a > 40)).getbbox())
        print(t, s.size)
        s = s.resize((s.width*z, s.height*z), 0); terra = y0+44+(alto-6)*z
        d.rectangle((x0, terra, x0+cella*z, terra+6*z), fill='#25232d')
        im.paste(s, (x0+(cella*z-s.width)//2, terra-s.height), s)
        d.text((x0+cella*z//2, y0+24), t, fill='#ffd866', font=f, anchor='mm')
    im.save(nome)
if __name__ == '__main__':
    foglio([(f'{i:02}', f'prove/{i:02}.png') for i in range(1, 17)], sys.argv[1], 6, 3)
