# Capriola del companion: corsa, posa china, palla che gira a passi di 45 gradi, posa china, idle.
# Uso: uv run --with pillow --with numpy python -B capriola.py
# palla.png e china.png vengono da Pixellab; il giro è fatto qui, così il personaggio non cambia da un fotogramma all'altro.
import os
import numpy as np
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
L, TERRA, DURATA = 96, 90, 0.6

def apri(nome, i=0): return Image.open(nome).convert('RGBA').crop((i * L, 0, i * L + L, L))

def raddoppia(a):       # Scale2x: ingrandisce senza colori nuovi
    p = np.pad(a, ((1, 1), (1, 1), (0, 0)), mode='edge')
    su, giu, sx, dx = p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]
    ug = lambda x, y: (x == y).all(-1)
    e = np.repeat(np.repeat(a, 2, 0), 2, 1)
    for (r, c), (x, y, z, w) in {(0, 0): (su, sx, dx, giu), (0, 1): (su, dx, sx, giu),
                                 (1, 0): (giu, sx, dx, su), (1, 1): (giu, dx, sx, su)}.items():
        m = ug(x, y) & ~ug(x, z) & ~ug(y, w)
        e[r::2, c::2][m] = x[m]
    return e

def gira(im, gradi):    # verso destra = senso orario; poi la palla torna ad appoggiarsi a terra
    x0, y0, x1, y1 = im.getbbox()
    q = Image.new('RGBA', (64, 64)); q.paste(im.crop((x0, y0, x1, y1)), (32 - (x1 - x0) // 2, 32 - (y1 - y0) // 2))
    if gradi % 90 == 0:
        r = q.rotate(-gradi)
    else:
        a = np.array(q); a[a[..., 3] == 0] = 0
        for _ in range(3): a = raddoppia(a)
        r = Image.fromarray(a).rotate(-gradi, Image.NEAREST)
        r = Image.fromarray(np.array(r)[4::8, 4::8])
    f = Image.new('RGBA', (L, L)); f.paste(r, (48 - 32, TERRA - r.getbbox()[3])); return f

palla, china = apri('palla.png'), apri('china.png')
china_giu = Image.new('RGBA', (L, L)); china_giu.paste(china, (0, TERRA - china.getbbox()[3]))
corsa, idle = apri('../Companion_Corsa.png'), apri('../Companion_Idle.png')
f = [corsa, china_giu] + [gira(palla, g) for g in range(45, 361, 45)] + [china_giu, idle]
striscia = Image.new('RGBA', (L * len(f), L))
for i, x in enumerate(f): striscia.paste(x, (i * L, 0))
striscia.save('../Companion_Capriola.png')

# Anteprima in movimento: corre, rotola per 6 unità sotto un passaggio basso di 2 unità, riparte.
W, H, SUOLO, Z = 384, 100, 80, 3
def corsa_f(t): return apri('../Companion_Corsa.png', int(t / 0.06) % 11)
def scena(im, x):
    s = Image.new('RGBA', (W, H), '#3a3f55')
    s.paste('#5a5f6d', (0, SUOLO, W, H))
    s.alpha_composite(im, (int(round(x)) - 48, SUOLO - TERRA)) if SUOLO >= TERRA else s.paste(im, (int(round(x)) - 48, SUOLO - TERRA), im)
    s.paste('#6b7080', (170, 0, 218, SUOLO - 32))
    return s.convert('RGB').resize((W * Z, H * Z), 0)
g, dt, x, v = [], 0.05, 40.0, 5.5 * 16
while x < 145: g.append(scena(corsa_f(len(g) * dt), x)); x += v * dt
for im in f: g.append(scena(im, x)); x += 96 / len(f)
while x < W + 20: g.append(scena(corsa_f(len(g) * dt), x)); x += v * dt
g[0].save('../anteprima_capriola.gif', save_all=True, append_images=g[1:], duration=50, loop=0)
print(len(f), 'fotogrammi,', DURATA, 's')
