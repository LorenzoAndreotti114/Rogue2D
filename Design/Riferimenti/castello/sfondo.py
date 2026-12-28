# Sfondo di tutto il castello: un'unica parete continua, arredata stanza per stanza.
# Uso: uv run --with pillow --with numpy python -B sfondo.py
# Legge la pianta da CostruttoreCastello.cs; salva le immagini in Assets/Sprites e i posti di luci e
# decorazioni in Assets/Editor/ArrediCastello.json, che CostruttoreArredi.cs mette nella scena.
import json, math, os, re, sys
import numpy as np
from PIL import Image
QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI + '/atrio')
import anteprima as A                       # pezzi dell'atrio approvato: colonna, finestra, stendardo, conci
os.chdir(QUI)
S = '../../../Assets/Sprites/'; U = 16
X0, X1, Y0, Y1 = -20, 169, -21, 55
W, H = (X1 - X0) * U, (Y1 - Y0) * U
def px(x): return round((x - X0) * U)
def py(y): return round((Y1 - y) * U)

# ---------- pianta, letta dal C#
cs = open('../../../Assets/Editor/CostruttoreCastello.cs', encoding='utf8').read()
K = {}
for riga in re.findall(r'const int ([^;]+);', cs):
    for n, v in re.findall(r'(\w+)\s*=\s*(-?\w+)', riga): K[n] = int(v)
pieni = np.ones((400, 400), bool)
for riga in cs.splitlines():
    for f, a in re.findall(r'^\s+(Riempi|Scava)\(([^)]*)\)', riga):
        if 'int ' in a: continue
        x0, x1, y0, y1 = (eval(k, {}, K) for k in a.split(',')); pieni[x0+100:x1+100, y0+100:y1+100] = f == 'Riempi'
libero = np.zeros((H, W), bool)
for x in range(X0, X1):
    for y in range(Y0, Y1):
        if not pieni[x+100, y+100]: libero[py(y+1):py(y), px(x):px(x+1)] = True

# ---------- arredi
def pezzo(n, m=.66, passo=8):
    im = A.apri(f'arredi/{n}.png'); return A.tinta(im.crop(im.getbbox()), (m, m, m * 1.06), passo)
def buca(im):
    """toglie il magenta: resta il buco da cui si vede il cielo"""
    a = np.asarray(im).astype(int).copy(); v = (np.minimum(a[..., 0], a[..., 2]) - a[..., 1] > 45) & (a[..., 3] > 127)
    forte = v & (np.minimum(a[..., 0], a[..., 2]) > 150); a[v & ~forte, :3] = (34, 30, 38); a[forte] = 0
    return Image.fromarray(a.astype(np.uint8)), forte
arco, vuoto_arco = buca(A.apri('arredi/arco.png')); b = arco.getbbox()
arco = A.tinta(arco, (.55, .55, .63), 8).crop(b); vuoto_arco = vuoto_arco[b[1]:b[3], b[0]:b[2]]
finestra, vuoto_finestra = A.fin, np.asarray(A.vetro) > 0
rng = np.random.default_rng(21)
def rotta(seme):
    """finestra col piombo sfondato: qualche losanga non c'e' piu'"""
    r = np.random.default_rng(seme); a = np.asarray(finestra).copy(); v = vuoto_finestra.copy(); h, w = v.shape
    Y, X = np.mgrid[0:h, 0:w]; dentro = np.zeros_like(v)
    for x0, x1 in ((9, 23), (28, 43)): dentro[34:96, x0:x1] = True
    for _ in range(3):
        cx, cy, l = r.integers(12, 42), r.integers(42, 90), r.integers(7, 12)
        z = (np.abs(X - cx) + np.abs(Y - cy) * .8 < l + r.random((h, w)) * 2) & dentro; v |= z; a[z] = 0
    return Image.fromarray(a), v
def feritoia(w=14, h=42):
    """finestrella stretta ad arco, con la stessa pietra delle finestre grandi"""
    a = np.zeros((h, w, 4), np.uint8); v = np.zeros((h, w), bool); c = (w - 1) / 2
    for y in range(h):
        for x in range(w):
            d = abs(x - c); r = w / 2
            est = y >= r and d <= r or math.hypot(x - c, (y - r) * .9) <= r
            r2 = w / 2 - 4; inn = 6 <= y < h - 6 and (d <= r2 if y >= 6 + r2 else math.hypot(x - c, y - 6 - r2) <= r2 + .3)
            if inn: v[y, x] = True
            elif est:
                giunto = y % 8 == 0; col = (98, 93, 98) if x < c else (80, 77, 86)
                if giunto or d > r - 1.2 or y == h - 1: col = (34, 32, 42)
                a[y, x] = (*col, 255)
    a[h-6:h-1, :, :] = (104, 98, 100, 255); a[h-2:, :] = (34, 32, 42, 255); a[h-6, :] = (122, 114, 112, 255)
    return Image.fromarray(a), v
def grata(w=34, h=20):
    """presa d'aria con le sbarre: ne scende luce fredda"""
    a = np.zeros((h, w, 4), np.uint8); a[...] = (70, 76, 82, 255); a[[0, -1]] = (30, 34, 42, 255); a[:, [0, -1]] = (30, 34, 42, 255); a[1, 1:-1] = (96, 102, 104, 255)
    a[4:-4, 4:-4] = (150, 186, 204, 255); a[4:7, 4:-4] = (196, 222, 230, 255); a[-6:-4, 4:-4] = (104, 140, 164, 255)
    for x in range(8, w-5, 6): a[4:-4, x:x+2] = (32, 32, 40, 255)
    return Image.fromarray(a)
def colonna(h, n):
    c = A.COL[n % 4]; o = Image.new('RGBA', (c.width, h)); su = min(h // 2, 92)
    if h <= c.height:
        o.paste(c.crop((0, 0, c.width, su)), (0, 0)); o.paste(c.crop((0, c.height - (h - su), c.width, c.height)), (0, su))
    else:
        o.paste(c.crop((0, 0, c.width, su)), (0, 0)); m = h - c.height
        for i in range(m): o.paste(c.crop((0, su, c.width, su + 1)), (0, su + i))
        o.paste(c.crop((0, su, c.width, c.height)), (0, su + m))
    return o
def scala(h):
    a = np.zeros((h, 14, 4), np.uint8)
    for x in (0, 11): a[:, x:x+3] = (74, 50, 36, 255); a[:, x] = (102, 70, 46, 255); a[:, x+2] = (38, 27, 26, 255)
    for y in range(5, h - 3, 9): a[y:y+2, 3:11] = (88, 60, 42, 255); a[y+2, 3:11] = (34, 25, 26, 255)
    return Image.fromarray(a)

# ---------- parete: gli stessi conci dappertutto
v = A.conci(W, H, 16, 20, 36, 3); legno = np.zeros((H, W), bool)
STANZE = [  # x0, x1, pavimento, soffitto, tipo
    (-12, -6, 0, 4, 'liscia'), (-6, 48, 0, 11, 'sala'), (48, 92, 0, 11, 'sala'), (92, 122, 0, 7, 'sala'),
    (104, 122, -18, -8, 'cella'), (100, 104, -18, -16, 'liscia'), (52, 100, -18, -8, 'cella'), (48, 52, -18, -16, 'liscia'),
    (42, 48, -18, -8, 'cella'), (24, 42, -18, -6, 'cella'), (4, 24, -18, -8, 'cella'), (0, 4, -18, -16, 'liscia'), (-19, 0, -18, -8, 'cella'),
    (4, 96, 22, 34, 'legno'), (96, 118, 27, 34, 'sala'), (118, 146, 22, 34, 'legno'), (146, 168, 48, 54, 'sala')]
for x0, x1, p, s, tipo in STANZE:
    a, b, t, g = px(x0), px(x1), py(s), py(p); w = b - a
    if tipo == 'legno':
        for k, q in enumerate((0, 5, 4, 2, 1)): v[g-42+k, a:b] = q
        z = np.full((37, w), 2); z[:, ::1] = 2
        for x in range(0, w, 24):
            z[:, x:x+2] = [[4, 1]] if x + 2 <= w else z[:, x:x+2]
            z[5:32, x+6:x+19] = 1; z[5, x+6:x+19] = 0; z[5:32, x+6:x+7] = 0; z[31, x+6:x+19] = 4; z[5:32, x+18:x+19] = 3; z[8:29, x+9:x+16] = 2
        z[0] = 3; z[34:] = 3; z[34] = 4; z[36] = 0; v[g-37:g, a:b] = z; legno[g-41:g, a:b] = True
    else:
        v[g-26:g, a:b] = A.conci(w, 26, 26, 38, 52, 100 + int(x0))
        for k, q in enumerate((0, 5, 4, 3, 1, 0)): v[g-31+k, a:b] = q
    if tipo in ('sala', 'legno'):
        for k, q in enumerate((3, 3, 2, 1, 0, 4, 3, 2, 1, 0)): v[t+k, a:b] = q
        for x in range(a - a % 12 + 12, b - 6, 12): v[t+10:t+14, x:x+6] = [[4], [3], [2], [0]]
    if tipo == 'cella':
        for k, q in enumerate((2, 2, 1, 0, 3, 2, 1, 0)): v[t+k, a:b] = q
par = A.PIETRA[np.clip(v, 0, 5)].copy()
LEGNO = A.hexa('17131a', '241b20', '33252a', '432f2e', '573d36', '6d4d3f'); par[legno] = LEGNO[np.clip(v, 0, 5)][legno]

# colore della zona: cambia di una fila di pietre alla volta, senza stacchi
def dolce(a, b, z): t = np.clip((z - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
filaY = Y1 - (np.arange(H) // 16 + .5); filaX = X0 + (np.arange(W) // 16 + .5)
prig = dolce(0, -9, filaY)[:, None, None]; gall = dolce(11, 22, filaY)[:, None, None]
torre = (dolce(30, 46, filaY)[:, None] * dolce(136, 143, filaX)[None])[..., None]
zona = np.array((1., .985, .97)) * (1 - prig) + np.array((.74, .90, .87)) * prig
zona = zona * (1 - gall) + np.array((1.04, .96, .93)) * gall
zona = zona * (1 - torre) + np.array((.80, .90, 1.10)) * torre

img = Image.fromarray(np.clip(par, 0, 255).astype(np.uint8)).convert('RGBA'); buco = np.zeros((H, W), bool)
dati = {k: [] for k in ('torce', 'finestre', 'archi', 'feritoie', 'grate', 'stendardi', 'neri', 'lampadari', 'gocce', 'armature')}
def ombra(im, q, forza=90, d=(2, 3)):
    m = Image.fromarray(((np.asarray(im)[..., 3] > 0) * forza).astype(np.uint8)); img.paste(Image.new('RGBA', im.size, (12, 12, 20, 255)), (q[0]+d[0], q[1]+d[1]), m)
def metti(im, x, y, vuoto=None, su=False, d=(2, 3)):
    """x = centro; y = base, oppure cima se su"""
    q = (px(x) - im.width // 2, py(y) - (0 if su else im.height)); ombra(im, q, d=d); img.alpha_composite(im, q)
    if vuoto is not None: buco[q[1]:q[1]+im.height, q[0]:q[0]+im.width] |= vuoto
    return q
def terra(im, x, y): return metti(im, x, y, d=(2, 0))
def finestre(quota, posti, rotte=()):
    for n, x in enumerate(posti):
        im, vu = rotta(int(x)) if x in rotte else (finestra, vuoto_finestra)
        metti(im, x, quota + 2.625, vu); dati['finestre'].append((x, quota))
nc = 0
def colonne(p, s, *posti):
    global nc
    for x in posti: metti(colonna((s - p) * U, (0, 2, 1, 0, 3, 2, 1)[nc % 7]), x, p, d=(5, 0)); nc += 1
def torce(y, *posti): dati['torce'] += [(x, y) for x in posti]
def catena(x, y0, y1):
    c = A.tinta(A.apri(S + 'Castello_Catena.png'), (.6, .6, .66));
    for k in range(py(y1), py(y0), c.height): img.alpha_composite(c.crop((0, 0, c.width, min(c.height, py(y0) - k))), (px(x) - c.width // 2, k))

# ---------- piano terra
finestre(0, (14.5, 25.5, 36.5)); colonne(0, 11, 2.875, 11.5, 17.5, 22.5, 28.5, 33.5, 39.5)
dati['stendardi'] += [(x, 10) for x in (1, 20, 31, 41.625)]
torce(5.1875, 2.875, 11.5, 22.5, 28.5, 39.5); torce(9, 6); torce(17, 6)
finestre(0, (57.5, 69.5, 80.5)); colonne(0, 11, 53.25, 61.75, 66.5, 72.5, 77.5, 83.5, 89.5)
torce(5.1875, 53.25, 61.75, 72.5, 83.5, 89.5)
rast, trof, araz = pezzo('rastrelliera', .72), pezzo('trofeo', .72), pezzo('arazzo', .8)
terra(rast, 50.6, 0); metti(trof, 50.6, 6); metti(araz, 64.125, 5); terra(rast, 75, 0); metti(trof, 75, 6); metti(araz.transpose(Image.FLIP_LEFT_RIGHT), 86.5, 5)
dati['armature'] += [(64.1, 0), (86.6, 0)]
colonne(0, 7, 93.25, 98.75, 107.9, 117.0); torce(4.1, 98.75, 107.9, 117.0)
ing = pezzo('ingranaggi', .74)
for x in (96, 106, 115): metti(ing, x - .8, 4.35)
FER, VFER = feritoia()
for x in (101.5, 110.5): metti(FER, x, 2.6, VFER); dati['feritoie'].append((x, 2.6 + 1.3))
# ---------- prigioni
cella, ceppi, ossa, GR = pezzo('cella', .66), pezzo('ceppi', .72), pezzo('ossa', .74), grata()
P = -18
colonne(P, -8, 106.4, 113.5, 120.4); [terra(cella, x, P) for x in (110, 117)]; torce(P + 5.1, 106.4, 120.4); terra(ossa, 113.6, P)
colonne(P, -8, 53.6, 60.6, 69.4, 81.2, 97.6); [terra(cella, x, P) for x in (57.1, 64.9, 74)]
[metti(ceppi, x, P + 4) for x in (67.9, 78.2)]; [terra(ossa, x, P) for x in (61.9, 71.6)]
torce(P + 5.1, 60.6, 69.4, 81.2, 97.6)
for x in (87, 92): metti(GR, x, -10.4); dati['grate'].append((x, -10.4 + .6))
[metti(ceppi, x, P + 3.2) for x in (89.5,)]
colonne(P, -8, 46.6); torce(P + 5.1, 46.6)
torce(P + 7.5, 34)
for x in (30, 39.5): metti(GR, x, -8.6); dati['grate'].append((x, -8.0))
metti(ceppi, 26, P + 3.5); terra(ossa, 25.9, P)
colonne(P, -8, 5.2, 13.2, 22.2); [terra(cella, x, P) for x in (9.2, 17.7)]; torce(P + 5.1, 5.2, 13.2, 22.2); terra(ossa, 20.3, P)
statua = pezzo('statua', .70); colonne(P, -8, -11.2, -3.8); metti(statua, -7.5, P + 2, d=(3, 0)); torce(P + 5.1, -11.2, -3.8)
terra(ossa, -1.9, P); terra(ossa.transpose(Image.FLIP_LEFT_RIGHT), -13.3, P); metti(ceppi, -13.4, P + 4)
torce(-13, -17); torce(-6, -17); torce(1, -17); torce(7.5, -17); torce(8, -9)
metti(ceppi, -17, -4); torce(-5, 120)
dati['gocce'] += [(x, -8, P) for x in (108.2, 66.8, 71.7, 11.1, -5.6, -14.3)] + [(27.3, -6, P), (85.2, -8, P-2+1), (94.6, -8, P-2+1), (-17.9, 0, P)]
# ---------- galleria
G = 22
scaf, ritr, lib = pezzo('scaffale', .66), pezzo('ritratto', .84), pezzo('libri', .8)
finestre(G, (12.8, 26, 41.4)); colonne(G, 34, 9.8, 15.8, 23, 29, 38.7); torce(G + 5.1875, 9.8, 15.8, 23, 38.7); torce(G + 9, 32)
metti(ritr, 19.4, 25.5)
def lampadario(x, y): catena(x, y + .3, 33.2); dati['lampadari'].append((x, y))
finestre(G, (60, 66.3, 82.6)); colonne(G, 34, 57.1, 69.9, 79.4, 85.8); torce(G + 5.1875, 57.1, 69.9, 79.4, 85.8)
[terra(scaf if n % 2 else scaf.transpose(Image.FLIP_LEFT_RIGHT), x, G) for n, x in enumerate((50.4, 54.4, 72.6, 76.6, 88.5, 92.6))]
terra(scala(128), 74.6, G); terra(scala(128), 52.4, G)
terra(lib, 53.6, G); terra(lib, 90.6, G); terra(lib.transpose(Image.FLIP_LEFT_RIGHT), 76.2, G)
lampadario(19.4, 32.4); lampadario(52.4, 32.2); lampadario(74.6, 32.2); lampadario(90.6, 32.2)
for x in (98.5, 103, 107.5, 112, 116.4): metti(arco, x, 27, vuoto_arco); dati['archi'].append((x, 27))
torce(30.2, 100.75, 109.75)
finestre(G, (122.8, 136), rotte=(122.8, 136)); colonne(G, 34, 119.6, 126, 132.8, 139.2); torce(G + 5.1875, 119.6, 126, 132.8, 139.2)
metti(ritr, 129.4, 24.9); dati['neri'] += [(127.875, 33), (130.9375, 33)]
# ---------- pozzo della torre
for y in (28.5, 37.5, 43): metti(FER, 144, y - 1.3, VFER); dati['feritoie'].append((144, y))
torce(25, 144); torce(32.6, 144); torce(40, 144); torce(47, 144)
colonne(48, 54, 148, 155.5, 163.5); torce(51.4, 148, 155.5, 163.5)
for x in (151.75, 159.5): metti(FER, x, 50, VFER); dati['feritoie'].append((x, 51.3))

# ---------- usura: acqua, muschio, ragnatele
a = np.asarray(img).astype(float)[..., :3].copy(); r = np.random.default_rng(5)
for x0, x1, p, s, tipo in STANZE:
    umida = tipo in ('cella',) or p < 0; a0, b0, t, g = px(x0), px(x1), py(s), py(p)
    for _ in range(int((x1 - x0) * (.55 if umida else .22))):
        x, l, h = int(r.integers(a0, b0 - 7)), int(r.integers(3, 8)), int(r.integers(24, 110 if umida else 70))
        for y in range(min(h, g - t - 14)):
            if (y + x) % 2 or y < h * .6: a[t+10+y, x:x+max(1, round(l*(1-y/h)))] *= .82 if umida else .88
    if tipo != 'legno':
        for _ in range(int((x1 - x0) * (1.1 if umida else .4))):
            x, l = int(r.integers(a0, b0 - 14)), int(r.integers(5, 14))
            for i in range(l):
                for k in range(int(r.integers(1, 7 if umida else 5))): a[g-1-k, x+i] = (48, 66, 52) if (i+k) % 3 else (62, 84, 60)
    if umida:                                                        # muschio che scende dal soffitto
        for _ in range(int((x1 - x0) * .5)):
            x = int(r.integers(a0, b0 - 10))
            for i in range(int(r.integers(4, 10))):
                for k in range(int(r.integers(2, 12))): a[t+8+k, x+i] = (44, 62, 50) if (i+k) % 3 else (58, 78, 58)
    if s - p > 5:                                                    # ragnatele negli angoli
        for lato, x in ((1, a0), (-1, b0 - 1)):
            for k in range(0, 15):
                for i in range(0, 15 - k):
                    if (i + k == 14 or i + k == 9 or i == k or i == 2*k or k == 2*i) and r.random() < .85: a[t+14+k, x + lato*i] = a[t+14+k, x + lato*i] * .55 + np.array((120, 124, 134)) * .45
a *= zona
o = np.zeros((H, W, 4), np.uint8); o[..., :3] = np.clip(a, 0, 255).round(); o[..., 3] = np.where(buco, 0, 255)
# sotto la pietra piena non serve disegno: un margine basta, il file resta piccolo
vicino = np.zeros_like(libero); m = 20
for d in (-m, 0, m):
    for e in (-m, 0, m): vicino |= np.roll(np.roll(libero, d, 0), e, 1)
o[~vicino] = (20, 20, 31, 255)
im = Image.fromarray(o); meta = W // 2
im.crop((0, 0, meta, H)).save(S + 'Castello_Parete_Ovest.png'); im.crop((meta, 0, W, H)).save(S + 'Castello_Parete_Est.png')

# ---------- raggi delle finestre, tagliati dal terreno
def raggi(nome, x0, x1, y0, y1, passo_x):
    w, h = (x1 - x0) * U, (y1 - y0) * U; Y, X = np.mgrid[0:h, 0:w]; mx, my = x0 + (X + .5) / U, y1 - (Y + .5) / U; o = np.zeros((h, w))
    for x, q in dati['finestre']:
        if not (x0 < x < x1 and y0 <= q < y1): continue
        alto = q + 7
        for a, b in ((-1.05, -.2), (.2, 1.05)):
            giu = np.clip(alto - my, 0, 99); u = mx - x - giu * passo_x; den = (u > a) & (u < b + .9) & (my < alto)
            o = np.maximum(o, den * np.clip(np.minimum(u - a, b + .9 - u) / .45, 0, 1) * np.clip(giu / 1.2, 0, 1) * np.clip(1 - giu / 9.5, 0, 1))
    o = np.round(o * 6) / 6 * libero[py(y1):py(y0), px(x0):px(x1)]
    a = np.full((h, w, 4), 255, np.uint8); a[..., 3] = (o * 255).round(); Image.fromarray(a).save(S + f'Castello_Raggi_{nome}.png')
raggi('Terra', 10, 92, 0, 11, .656); raggi('Galleria', 8, 96, 20, 34, .656); raggi('Fondo', 118, 142, 22, 34, .656)

# ---------- cieli: crepuscolo (galleria) e notte (torre), dal tramonto dei giardini
def mappa(im, scala_, *tinte):
    a = np.asarray(im).astype(float); l = (a[..., 0]*.35 + a[..., 1]*.45 + a[..., 2]*.2) / 255 * scala_; t = A.hexa(*tinte); k = np.clip((l - .25) / .7, 0, 1) * (len(t) - 1)
    o = np.asarray(im).copy(); o[..., :3] = t[np.round(k).astype(int)]; return o
def stelle(a, n, sotto, seme):
    r = np.random.default_rng(seme)
    for _ in range(n):
        x, y = int(r.integers(0, a.shape[1])), int(r.integers(0, sotto)); c = [(150, 160, 200), (205, 212, 235), (250, 246, 225)][int(r.integers(0, 3))]; a[y, x, :3] = c
        if r.random() < .12:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)): a[(y+dy) % a.shape[0], (x+dx) % a.shape[1], :3] = (110, 120, 165)
cie, lon = A.apri(S + 'Giardini_Sfondo_Cielo.png'), A.apri(S + 'Giardini_Sfondo_Lontano.png')
c = mappa(cie, 1, '2a2448', '3a2c5a', '523668', '744473', '9c5574', 'c46c70', 'e08d72'); g = np.linspace(.62, 1.05, 216)[:, None, None]
c[..., :3] = np.clip(c[..., :3] * g, 0, 255); stelle(c, 70, 90, 3); Image.fromarray(c).save(S + 'Castello_Crepuscolo_Cielo.png')
Image.fromarray(mappa(lon, 1, '1c1a36', '272344', '352c54', '463661', '5a406b')).save(S + 'Castello_Crepuscolo_Lontano.png')
h = 384; t = A.hexa('111a3a', '17244c', '1f305f', '2a4076', '38528c'); Y, X = np.mgrid[0:h, 0:512]
bay = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16
n = np.zeros((h, 512, 4), np.uint8); n[..., 3] = 255; n[..., :3] = t[np.clip(np.floor(Y / h * 4 + bay[Y % 4, X % 4]), 0, 4).astype(int)]
stelle(n, 520, h, 9); d = np.hypot(X - 330, Y - 70); n[d < 15] = (226, 230, 236, 255); n[np.hypot(X - 336, Y - 66) < 4] = (196, 204, 218, 255); n[np.hypot(X - 325, Y - 76) < 3] = (196, 204, 218, 255)
Image.fromarray(n).save(S + 'Castello_Notte.png')

# ---------- pezzi che si muovono: stendardi del re e lampadario
re_ = np.asarray(A.ste).astype(int).copy(); verde = (re_[..., 1] > re_[..., 0] + 6) & (re_[..., 1] > re_[..., 2]); l = re_[..., 1].copy()
for k, m in enumerate((1.05, .22, .30)): re_[..., k][verde] = (l * m)[verde]
def onde(im, nome):
    f = [A.ondeggia(im, i / 16 * 2 * math.pi / 1.7, 0) for i in range(16)]; o = Image.new('RGBA', (f[0].width * 16, f[0].height))
    for i, k in enumerate(f): o.paste(k, (i * k.width, 0))
    o.save(S + nome)
onde(A.ste, 'Castello_Stendardo.png'); onde(Image.fromarray(re_.clip(0, 255).astype(np.uint8)), 'Castello_StendardoRe.png')
la = A.apri('arredi/lampadario.png'); la = la.crop((0, 0, 64, 48)); b = np.asarray(la).astype(int)
fiamma = (b[..., 0] > 200) & (b[..., 1] > 110) & (b[..., 2] < 140) & (b[..., 3] > 0); fg = Image.new('RGBA', (64 * 4, 48)); spento = np.asarray(la).copy()
spento[..., :3] = np.where(fiamma[..., None], spento[..., :3], (spento[..., :3] * .8).astype(np.uint8))
for i in range(4):
    q = spento.copy()
    for z in range(4):
        zona_ = fiamma & (np.arange(64)[None] // 16 == z)
        if (i + z) % 4 == 0:                                        # guizzo: la fiamma si allunga di un pixel
            su = np.roll(zona_, -1, 0) & ~zona_; q[su] = np.roll(spento, -1, 0)[su]
        elif (i + z) % 4 == 2:                                      # e si accorcia
            cima = zona_ & ~np.roll(zona_, 1, 0); q[cima] = 0
    fg.paste(Image.fromarray(q), (i * 64, 0))
fg.save(S + 'Castello_Lampadario.png')
A.apri('arredi/medaglione.png').save(S + 'Castello_Medaglione.png')

out = {k: [dict(x=float(p[0]), y=float(p[1]), z=float(p[2]) if len(p) > 2 else 0.) for p in v] for k, v in dati.items()}
out['centroOvest'] = dict(x=X0 + meta / U / 2, y=(Y0 + Y1) / 2, z=0); out['centroEst'] = dict(x=X0 + (meta + (W - meta) / 2) / U, y=(Y0 + Y1) / 2, z=0)
json.dump(out, open('../../../Assets/Editor/ArrediCastello.json', 'w'), indent=1)
print(W, H, {k: len(v) for k, v in dati.items()})

if __name__ == '__main__':
    # controllo veloce, senza luci: parete col terreno sopra
    z = np.asarray(im).copy(); z[~libero] = (10, 10, 14, 255); z[buco & libero] = (230, 150, 90, 255)
    Image.fromarray(z).convert('RGB').save(os.environ.get('CONTROLLO', 'controllo.png'))
