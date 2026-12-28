# Disegni provvisori della torre grezza: gargoyle, gabbia, montacarichi, campana, porta del re, faccia per la barra del companion.
# Uso: uv run --with pillow python -B provvisori.py . Saranno sostituiti dalla grafica vera.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__)))
S = '../../../Assets/Sprites/'
N, G1, G2, G3 = '#14141f', '#4a4f63', '#6d738a', '#969cb0'
FE1, FE2, LE1, LE2, ORO = '#3a3d4c', '#737a8c', '#4a3022', '#7a5236', '#d9a441'
def tela(w, h): im = Image.new('RGBA', (w, h)); return im, ImageDraw.Draw(im)
def bordo(im):          # contorno scuro di un pixel, come gli altri disegni
    o = Image.new('RGBA', im.size); p, q = im.load(), o.load()
    for y in range(im.height):
        for x in range(im.width):
            if p[x, y][3]: q[x, y] = p[x, y]
            elif any(0 <= x+a < im.width and 0 <= y+b < im.height and p[x+a, y+b][3] for a, b in ((1,0),(-1,0),(0,1),(0,-1))):
                q[x, y] = (0x14, 0x14, 0x1f, 255)
    return o
def ala(d, punti, chiaro=G2): d.polygon(punti, fill=G1); d.line(punti, fill=chiaro)

def gargoyle(posa):     # 64x48, piedi in basso al centro, guarda a destra
    im, d = tela(64, 48); occhi = ORO if posa != 'Statua' else G1
    if posa in ('Statua', 'Sveglia'):
        ala(d, [(28, 26), (16, 14), (13, 34), (20, 44), (28, 38)])
        d.ellipse((24, 22, 41, 46), fill=G2); d.rectangle((26, 43, 42, 46), fill=G1)
        d.ellipse((31, 11, 45, 25), fill=G2); d.polygon([(33, 13), (31, 5), (37, 11)], fill=G3); d.polygon([(40, 12), (43, 4), (44, 13)], fill=G3)
        d.rectangle((41, 16, 43, 18), fill=occhi); d.line((36, 28, 40, 42), fill=G3)
    elif posa in ('AliAperte', 'AliBasse'):
        su = posa == 'AliAperte'
        ala(d, [(30, 24), (4, 4 if su else 38), (10, 20 if su else 44), (20, 26 if su else 40), (30, 34)])
        ala(d, [(36, 24), (60, 4 if su else 38), (55, 20 if su else 44), (46, 26 if su else 40), (36, 34)])
        d.ellipse((25, 19, 40, 39), fill=G2); d.line((29, 38, 27, 45), fill=G1, width=3); d.line((36, 38, 38, 45), fill=G1, width=3)
        d.ellipse((30, 8, 44, 22), fill=G2); d.polygon([(32, 10), (30, 2), (36, 8)], fill=G3); d.polygon([(39, 9), (42, 1), (43, 10)], fill=G3)
        d.rectangle((40, 13, 42, 15), fill=occhi)
    elif posa == 'Picchiata':
        ala(d, [(26, 22), (4, 2), (2, 18), (14, 28)]); ala(d, [(32, 18), (22, 0), (36, 8), (38, 18)])
        d.polygon([(14, 20), (36, 18), (44, 32), (30, 36)], fill=G2); d.line((40, 34, 48, 45), fill=G3, width=3); d.line((34, 36, 40, 46), fill=G3, width=3)
        d.ellipse((38, 22, 52, 36), fill=G2); d.polygon([(40, 24), (34, 17), (43, 22)], fill=G3); d.rectangle((48, 28, 50, 30), fill=occhi)
    else:               # a terra, scoperto
        ala(d, [(24, 38), (4, 30), (2, 46), (22, 46)]); ala(d, [(34, 38), (44, 24), (54, 46), (36, 46)])
        d.ellipse((18, 32, 42, 47), fill=G2); d.ellipse((38, 32, 52, 46), fill=G2); d.polygon([(41, 34), (37, 27), (45, 32)], fill=G3)
        d.rectangle((47, 38, 49, 39), fill=G1)
    bordo(im).save(S + f'Prova_Gargoyle_{posa}.png')
for p in ('Statua', 'Sveglia', 'AliAperte', 'AliBasse', 'Picchiata', 'ATerra'): gargoyle(p)

im, d = tela(64, 64)    # gabbia intera
d.rectangle((4, 58, 59, 62), fill=FE1); d.rectangle((4, 6, 59, 10), fill=FE1); d.arc((26, 0, 37, 10), 0, 360, fill=FE2)
for x in range(6, 60, 8): d.rectangle((x, 11, x + 1, 57), fill=FE2)
d.rectangle((4, 32, 59, 33), fill=FE1); d.rectangle((40, 29, 46, 37), fill=ORO); bordo(im).save(S + 'Prova_Gabbia.png')
im, d = tela(64, 64)    # rotta
d.rectangle((4, 58, 59, 62), fill=FE1)
for x, y in ((6, 11), (14, 40), (22, 51), (30, 54), (38, 52), (46, 44), (54, 11)): d.rectangle((x, y, x + 1, 57), fill=FE2)
d.rectangle((4, 6, 14, 10), fill=FE1); d.rectangle((50, 6, 59, 10), fill=FE1); d.line((24, 57, 36, 55), fill=FE2, width=2); bordo(im).save(S + 'Prova_GabbiaRotta.png')

im, d = tela(64, 80)    # montacarichi
d.rectangle((6, 70, 57, 77), fill=LE2); d.line((6, 73, 57, 73), fill=LE1)
for x in (6, 54): d.rectangle((x, 12, x + 3, 70), fill=LE1)
d.rectangle((4, 8, 59, 12), fill=LE2); d.line((10, 13, 53, 69), fill='#3a2619'); d.line((53, 13, 10, 69), fill='#3a2619'); d.rectangle((30, 0, 33, 8), fill=FE2)
bordo(im).save(S + 'Prova_Montacarichi.png')

im, d = tela(64, 72)    # campana
d.rectangle((29, 0, 34, 10), fill=LE1); d.polygon([(22, 12), (41, 12), (47, 46), (56, 60), (7, 60), (16, 46)], fill='#8a6a2c')
d.polygon([(24, 12), (30, 12), (24, 46), (18, 60), (10, 60), (18, 46)], fill=ORO); d.rectangle((7, 57, 56, 61), fill='#6b4f22'); d.ellipse((28, 60, 35, 68), fill=FE1)
bordo(im).save(S + 'Prova_Campana.png')

im, d = tela(48, 80)    # porta chiusa del re
d.rectangle((2, 14, 45, 79), fill=LE1); d.pieslice((2, 0, 45, 30), 180, 360, fill=LE1)
for x in (12, 23, 34): d.line((x, 4, x, 79), fill='#2e1d14')
for y in (24, 56): d.rectangle((2, y, 45, y + 3), fill=FE1)
d.polygon([(16, 44), (16, 36), (20, 40), (23, 34), (27, 40), (31, 36), (31, 44)], fill=ORO); bordo(im).save(S + 'Prova_PortaRe.png')

f = Image.open('../companion_animazioni/Companion_Idle.png').convert('RGBA').crop((39, 40, 54, 58))   # testa del companion
f.crop(f.getbbox()).save('../../../Assets/Resources/BarraCompanion_Faccia.png')
