# Salva in Assets/Sprites i pezzi della sala approvati nell'anteprima.
# Uso: uv run --with pillow --with numpy python -B esporta.py
import sala as S
import numpy as np
from PIL import Image
px, py = S.px, S.py
# parete: solo dietro al vuoto della sala e del pozzetto, altrimenti si vedrebbe nell'atrio
visibile = np.zeros((S.H, S.W), bool)
for x0, x1, y0, y1 in ((19.5, 48.5, 12.5, 19.5), (44.5, 48.5, 11, 12.5)): visibile[py(y1):py(y0), px(x0):px(x1)] = True
a = np.asarray(S.par).copy(); a[~visibile] = 0
S_ = S.R + 'Castello_Sala'
Image.fromarray(a).save(S_ + '_Parete.png'); S.GRATA.save(S_ + '_Grata.png'); S.USCITA.save(S_ + '_Saracinesca.png'); S.CUORE.save(S.R + 'Castello_Cuore.png')
v = S.BUCO[8:, 8:48]; m = np.full((48, 40, 4), 255, np.uint8); m[..., 3] = v * 255; Image.fromarray(m).save(S_ + '_Apertura.png')
# candele: solo le fiammelle, 4 fotogrammi da 64x48; la cima dell'altare sta a meta' altezza
o = Image.new('RGBA', (256, 48))
for f in range(4):
    for n, (x, y) in enumerate(S.CANDELE):
        h = 1 + ((f + n * 3) % 4 > 1); X, Y = f * 64 + 7 + x, 16 + y
        o.paste((255, 226, 130, 255), (X, Y - 1 - h, X + 1, Y - 1)); o.putpixel((X, Y - 1), (240, 130, 50, 255))
o.save(S_ + '_Candele.png')
print(a.shape, S.qa)
