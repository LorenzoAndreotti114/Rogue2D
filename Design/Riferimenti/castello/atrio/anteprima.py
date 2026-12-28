# Anteprima dell'atrio rifatto. Uso: uv run --with pillow --with numpy python anteprima.py
# Misure, tessere e luci sono quelle di CostruttoreCastello.cs; 1 unita' = 16 pixel. Non tocca Unity.
import os, math
import numpy as np
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
R = '../../../../Assets/Sprites/'; U = 16
X0, X1, Y0, Y1 = -12, 48, -2, 13            # zona mostrata, in unita'
W, H = (X1 - X0) * U, (Y1 - Y0) * U
rng = np.random.default_rng(4)
def apri(p): return Image.open(p).convert('RGBA')
def px(x): return round((x - X0) * U)
def py(y): return round((Y1 - y) * U)
def tinta(im, m, livelli=None):
    a = np.asarray(im).astype(float).copy(); c = a[..., :3]
    if livelli: c = np.round(c / livelli) * livelli
    a[..., :3] = np.clip(c * m, 0, 255); a[..., 3] = (a[..., 3] > 127) * 255
    return Image.fromarray(a.astype(np.uint8))

# ---------- terreno
pieni = np.ones((80, 60), bool)              # colonne da -16, righe da -20
def segna(x0, x1, y0, y1, v): pieni[x0+16:x1+16, y0+20:y1+20] = v
def riempi(*a): segna(*a, True)
def scava(*a): segna(*a, False)
scava(-12, -6, 0, 4); scava(-6, 44, 0, 11); riempi(-6, -1, 4, 5); riempi(18, 20, 0, 1); riempi(20, 24, 0, 2)
riempi(27, 31, 0, 2); scava(44, 48, 0, 2); scava(4, 8, 11, 22); riempi(8, 10, 3, 11); riempi(4, 6, 0, 1)
scava(48, 60, 0, 11)
TESSERE = [-1, 15, 8, 9, 0, 11, 14, 7, 13, 4, 1, 10, 3, 2, 5, 6]
foglio = apri(R + 'Pavimento_Castello.png')
def terreno():
    o = Image.new('RGBA', (W, H)); p = lambda x, y: int(pieni[x+16, y+20])
    for x in range(X0, X1 + 1):
        for y in range(Y0, Y1 + 1):
            t = TESSERE[p(x-1, y) | p(x, y)*2 | p(x-1, y-1)*4 | p(x, y-1)*8]
            if t >= 0:
                o.paste(foglio.crop((t%4*U, t//4*U, t%4*U+U, t//4*U+U)), (px(x)-8, py(y)-8))
    return o

# ---------- parete nuova: conci di pietra, cornice in alto, zoccolo in basso
def hexa(*h): return np.array([[int(c[i:i+2], 16) for i in (0, 2, 4)] for c in h], float)
PIETRA = hexa('1d1e29', '292a37', '313341', '393b49', '434552', '4f505b')   # fuga, ombra, tre toni, luce
def conci(w, h, riga, minimo, massimo, seme):
    r = np.random.default_rng(seme); v = np.zeros((h, w), int)
    for n, y in enumerate(range(0, h, riga)):
        x = -int(r.integers(0, massimo))
        while x < w:
            l = int(r.integers(minimo, massimo + 1)); a, b = max(x, 0), min(x + l - 1, w); g = min(y + riga - 1, h)
            if b > a:
                t = int(r.choice([2, 2, 2, 3, 3, 4], p=[.27, .27, .2, .13, .12, .01])); v[y:g, a:b] = t
                v[y, a:b] = t + 1; v[g-1, a:b] = 1
                if x >= 0: v[y:g, a] = min(t + 1, 5)
                if x + l - 1 < w: v[y:g, b-1] = 1
                for ax, ay in ((a, y), (b-1, y), (a, g-1), (b-1, g-1)): v[ay, ax] = 0     # angoli smussati
                for _ in range(int(r.integers(0, 4))):                                  # scheggiature
                    cx, cy = int(r.integers(a, b)), int(r.integers(y+1, max(y+2, g-1))); v[cy, cx:min(cx+int(r.integers(1, 4)), b-1)] = max(t-1, 1)
                if r.random() < .09 and b - a > 14:                                      # crepa
                    cx = int(r.integers(a+4, b-4))
                    for cy in range(y, g):
                        v[cy, cx] = 0; cx = int(np.clip(cx + r.integers(-1, 2), a+1, b-2))
            x += l
    return v
def parete():
    v = conci(W, H, 16, 20, 36, 3)
    b, t = py(0), py(11)
    z = conci(W, 26, 26, 38, 52, 8); v[b-26:b] = z                                       # zoccolo a lastre grandi
    for k, q in enumerate((0, 5, 4, 3, 1, 0)): v[b-31+k] = q
    for k, q in enumerate((3, 3, 2, 1, 0, 4, 3, 2, 1, 0)): v[t+k] = q                    # cornice
    for x in range(0, W, 12): v[t+10:t+14, x:x+6] = [[4], [3], [2], [0]]                 # dentelli
    q = PIETRA[np.clip(v, 0, 5)]
    # umidita' che scende dalla cornice e muschio sullo zoccolo
    for _ in range(16):
        x, l, a = int(rng.integers(0, W-8)), int(rng.integers(3, 8)), int(rng.integers(24, 70))
        for y in range(a):
            if (y + x) % 2 or y < a * .6: q[t+14+y, x:x+max(1, round(l*(1-y/a)))] *= .88
    for _ in range(26):
        x, l = int(rng.integers(0, W-14)), int(rng.integers(5, 14))
        for i in range(l):
            for k in range(int(rng.integers(1, 5))): q[b-1-k, x+i] = (46, 58, 48) if (i+k) % 3 else (58, 72, 54)
    return Image.fromarray(q.astype(np.uint8)).convert('RGBA')

# ---------- pezzi generati con Pixellab, ripuliti
def finestra():
    im = apri('gen/finestra.png'); a = np.asarray(im).astype(int).copy(); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    viola = (a[..., 3] > 127) & (np.minimum(r, b) - g > 45)
    vetro = viola & (np.minimum(r, b) > 150)
    a[viola & ~vetro, :3] = (34, 30, 38); a[vetro] = 0
    m = Image.fromarray((vetro * 255).astype(np.uint8))
    box = im.getbbox()
    return tinta(Image.fromarray(a.astype(np.uint8)), (.62, .62, .70), 8).crop(box), m.crop(box)
def colonna(crepe):
    im = apri('gen/colonna.png'); im = im.crop(im.getbbox()); m = U * 11 - im.height; o = Image.new('RGBA', (im.width, U*11)); k = 92
    o.paste(im.crop((0, 0, im.width, k)), (0, 0))
    for i in range(m): o.paste(im.crop((0, k, im.width, k+1)), (0, k+i))
    o.paste(im.crop((0, k, im.width, im.height)), (0, k+m))
    a = np.asarray(o).copy()
    for cx, y0, l, s in crepe:
        r = np.random.default_rng(s)
        for y in range(y0, y0+l): a[y, cx, :3] = (92, 92, 96); cx = int(np.clip(cx + r.integers(-1, 2), 11, 23))
    return tinta(Image.fromarray(a), (.47, .47, .54), 10)
def stendardo():
    a = np.asarray(apri('gen/stendardo.png')).copy(); c = a[..., :3].astype(int)
    a[(c.min(-1) > 200) & (np.arange(96)[:, None] > 50), :3] = (32, 57, 41)               # puntino bianco
    im = Image.fromarray(a); return tinta(im.crop(im.getbbox()), (.80, .80, .84), 6)
def ondeggia(im, t, fase):
    o = Image.new('RGBA', (im.width + 4, im.height))
    for y in range(im.height):
        q = max(0, y - 8) / im.height
        o.paste(im.crop((0, y, im.width, y+1)), (2 + round(1.7 * q * math.sin(t*1.7 + fase - y*.055)), y))
    return o

# ---------- disposizione (unita')
FINESTRE = [14.5, 25.5, 36.5]; COLONNE = [2.9, 11.5, 17.5, 22.5, 28.5, 33.5, 39.5]
STENDARDI = [1.0, 20.0, 31.0, 41.6]; BASE_FINESTRA = 2.6
TORCE_NUOVE = [(2.9, 5.2), (11.5, 5.2), (22.5, 5.2), (28.5, 5.2), (39.5, 5.2), (6, 9), ]
TORCE_VECCHIE = [(x, 5) for x in (5, 13, 22, 29, 38)] + [(6, 9)]
SOLE = (1.0, .62, .34)

YY, XX = np.mgrid[0:H, 0:W]; MX = X0 + (XX + .5) / U; MY = Y1 - (YY + .5) / U
def punto(x, y, col, forza, raggio):
    d = np.clip((np.hypot(MX - x, MY - y) - .5) / (raggio - .5), 0, 1)
    return (forza * (1 - d) ** 2 * (1 + d))[..., None] * np.array(col)
def tremolio(x, y, t): return 1 - .1 * (1 + math.sin(t*7 + x*1.7) * math.sin(t*4.3 + y + x))

fin, vetro = finestra(); FW, FH = fin.size
def raggi():
    """fasci di sole dalle finestre: scendono verso destra e si fermano sul terreno"""
    o = np.zeros((H, W)); p = 1.05
    for x in FINESTRE:
        for a, b in ((-1.05, -.2), (.2, 1.05)):              # una striscia per anta
            for quota0, quota1 in ((BASE_FINESTRA + 1.1, 7.0),):
                alto = quota1; giu = np.clip(alto - MY, 0, 99); u = MX - x - giu * p / 1.6
                dentro = (u > a) & (u < b + .9) & (MY < alto)
                bordo = np.minimum(u - a, b + .9 - u) / .45
                o = np.maximum(o, dentro * np.clip(bordo, 0, 1) * np.clip(giu / 1.2, 0, 1) * np.clip(1 - giu / 9.5, 0, 1))
    return np.round(o * 6) / 6                               # a gradini, come il resto della pixel art

def cielo():
    o = Image.new('RGBA', (512, 216))
    for n in ('Cielo', 'Lontano'): o.alpha_composite(apri(R + f'Giardini_Sfondo_{n}.png'))
    return o

ter = terreno(); solido = np.asarray(ter)[..., 3] > 0
RAGGI = raggi() * ~solido
sprite = {n: apri(R + f + '.png') for n, f in dict(torcia='Prova_Torcia', spuntoni='Prova_Spuntoni', braciere='Braciere',
    guardia='Guardia_Idle', cavaliere='Cavaliere_Idle_Destra', balestriere='Balestriere_Idle').items() if os.path.exists(R + f + '.png')}
def fot(n, w, i): s = sprite[n]; return s.crop((i*w, 0, i*w+w, s.height))
def poggia(o, im, x, y, specchia=False):
    if specchia: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    b = im.getbbox(); o.alpha_composite(im, (max(0, px(x) - im.width//2), py(y) - b[3]))
par_nuova, ste, cie = parete(), stendardo(), cielo()
# quattro colonne diverse solo per le crepe: x, y, lunghezza, seme
COL = [colonna(c) for c in ((), ((14, 40, 15, 1), (12, 128, 14, 9)), ((20, 84, 22, 5),), ((13, 62, 12, 7), (21, 110, 16, 2)))]
v = apri(R + 'Prova_PareteCastello.png'); par_vecchia = Image.new('RGBA', (W, H))
for x in range(0, W, 64):
    for y in range(-16, H, 64): par_vecchia.paste(v, (x, y))
polvere = [(x + rng.uniform(-1, 5), rng.uniform(.5, 7), rng.uniform(.1, .35), rng.uniform(0, 6)) for x in FINESTRE for _ in range(16)]

def scena(t, nuovo=True, camera=None):
    """camera: x sinistra in pixel, per far scorrere il cielo dietro le finestre"""
    o = (par_nuova if nuovo else par_vecchia).copy(); emette = np.zeros((H, W), bool); cx = 270 if camera is None else camera
    if nuovo:
        fondo = Image.new('RGBA', (W, H)); s = round(cx * .92) % 512
        for k in range(-1, 4): fondo.paste(cie, (k*512 + s - 150, py(0) - 152), cie)
        for x in FINESTRE:
            q = (px(x) - FW//2, py(BASE_FINESTRA) - FH)
            om = np.asarray(fin)[..., 3] > 0                      # ombra della cornice sulla parete
            omb = Image.fromarray((om * 90).astype(np.uint8)); nero = Image.new('RGBA', fin.size, (12, 12, 20, 255)); o.paste(nero, (q[0]+2, q[1]+3), omb)
            m = Image.new('L', (W, H)); m.paste(vetro, q); o.paste(fondo, (0, 0), m); emette |= np.asarray(m) > 0
            o.alpha_composite(fin, q)
        ombra = Image.new('RGBA', (6, U*11), (12, 12, 20, 80))
        for n, x in enumerate(COLONNE):
            col = COL[(0, 2, 1, 0, 3, 2, 1)[n]]
            o.alpha_composite(ombra, (px(x) + 9, py(11))); o.alpha_composite(col, (px(x) - col.width//2, py(11)))
        for n, x in enumerate(STENDARDI):
            i = ondeggia(ste, t, n*1.9); q = (px(x) - i.width//2, py(10.0)); a = np.asarray(i)[..., 3]
            o.paste(Image.new('RGBA', i.size, (12, 12, 20, 255)), (q[0]+2, q[1]+2), Image.fromarray((a > 0).astype(np.uint8)*80)); o.alpha_composite(i, q)
    torce = TORCE_NUOVE if nuovo else TORCE_VECCHIE
    for x, y in torce:
        i = fot('torcia', 16, int((t + x*1.7 + y) / .12) % 4); q = (px(x)-8, py(y)-16)
        o.alpha_composite(i, q); a = np.asarray(i).astype(int); emette[q[1]:q[1]+32, q[0]:q[0]+16] |= (a[..., 3] > 0) & (a[..., 0] > 180)
    i = fot('braciere', 48, 9 + int(t / .1) % 8); poggia(o, i, 1, 0)
    for x in range(24, 27): o.alpha_composite(sprite['spuntoni'], (px(x), py(1)))
    poggia(o, fot('guardia', 96, int(t/.15) % 6), 14, 0, True); poggia(o, fot('cavaliere', 64, int(t/.15) % 11), -3, 0)
    if 'balestriere' in sprite: poggia(o, fot('balestriere', 96, int(t/.15) % 8), 40, 0, True)
    o.alpha_composite(ter)
    # luce, come le Light2D di Unity: colore del disegno per la somma delle luci
    base = (.52, (.78, .84, 1)) if nuovo else (.6, (.8, .86, 1))
    L = np.ones((H, W, 3)) * base[0] * np.array(base[1])
    for x, y in torce: L += punto(x, y + .5, (1, .7, .4), (1.45 if nuovo else 1.6) * tremolio(x, y, t), 6.5 if nuovo else 7.5)
    L += punto(-11, 2.5, SOLE, 1.1, 9) + punto(1, 3.2, (.45, .75, 1), .8 * tremolio(1, 3, t), 5)
    if nuovo:
        for x in FINESTRE:
            L += punto(x, 6, SOLE, .75, 5) + punto(x + 3.2, 1.2, SOLE, .8, 4.5)
        L += RAGGI[..., None] * np.array(SOLE) * .55
    a = np.asarray(o)[..., :3].astype(float); r = np.where(emette[..., None], a * .95, a * L)
    if nuovo:
        r += (RAGGI * ~emette)[..., None] * np.array((255, 176, 104)) * .13
        for x, y, vel, f in polvere:
            X, Y = px(x + .4*math.sin(t*.5 + f)), py((y - t*vel) % 7);
            if 0 <= Y < H and RAGGI[Y, X] > .15: r[Y, X] += np.array((150, 110, 70)) * (.6 + .4*math.sin(t*2 + f))
    return Image.fromarray(np.clip(r, 0, 255).astype(np.uint8))

if __name__ == '__main__':
    A, B = scena(0, False), scena(0, True)
    B.resize((W*2, H*2), 0).save('atrio_dopo.png'); c = Image.new('RGB', (W*2, H*4 + 12), (255, 255, 255))
    c.paste(A.resize((W*2, H*2), 0), (0, 0)); c.paste(B.resize((W*2, H*2), 0), (0, H*2 + 12)); c.save('prima_dopo.png')
    # telecamera vera: 427x240 pixel, scorre da sinistra a destra
    VW, passi, fps = 427, 108, 12; ff = []
    for n in range(passi):
        k = min(max((n - 10) / (passi - 24), 0), 1); k = k*k*(3 - 2*k); x = round(k * (W - VW))
        ff.append(scena(n / fps, True, x).crop((x, 0, x + VW, H)))
    misto = Image.new('RGB', (VW*4, H)); [misto.paste(ff[i], (j*VW, 0)) for j, i in enumerate((0, 40, 65, 107))]
    pal = misto.quantize(256, method=Image.Quantize.MEDIANCUT)
    gg = [f.quantize(palette=pal, dither=Image.Dither.NONE).resize((VW*2, H*2), 0) for f in ff]
    gg[0].save('anteprima.gif', save_all=True, append_images=gg[1:], duration=1000//fps, loop=0)
    ff[52].resize((VW*3, H*3), 0).save('inquadratura.png')
    print(os.path.getsize('anteprima.gif') / 1e6, 'MB')
