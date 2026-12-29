# Grafica di tutta la torre: parete unica arredata stanza per stanza, notte fuori, piattaforme e pezzi puliti.
# Uso: uv run --with pillow --with numpy python -B sfondo.py
# Legge la pianta da CostruttoreTorre.cs; salva le immagini Torre_* in Assets/Sprites e i posti di luci e
# decorazioni in Assets/Editor/ArrediTorre.json, che CostruttoreArrediTorre.cs mette nella scena.
import json, math, os, re, sys
import numpy as np
from PIL import Image
QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI + '/../castello/atrio')
import anteprima as A                       # pezzi del castello approvato: colonna, finestra, stendardo, conci
os.chdir(QUI)
S = '../../../Assets/Sprites/'; C = '../castello/arredi/'; U = 16
X0, X1, Y0, Y1 = -20, 72, -8, 72
W, H = (X1 - X0) * U, (Y1 - Y0) * U
def px(x): return round((x - X0) * U)
def py(y): return round((Y1 - y) * U)

# ---------- pianta, letta dal C#
cs = open('../../../Assets/Editor/CostruttoreTorre.cs', encoding='utf8').read()
K = {}
for riga in re.findall(r'const int ([^;]+);', cs):
    for n, v in re.findall(r'(\w+)\s*=\s*(-?\d+)', riga): K[n] = int(v)
pieni = np.zeros((400, 400), bool)          # qui il vuoto e' vuoto: la torre si riempie e poi si scava
for riga in cs.splitlines():
    for f, a in re.findall(r'^\s+(Riempi|Scava)\(([^)]*)\)', riga):
        x0, x1, y0, y1 = (eval(k, {}, K) for k in a.split(',')); pieni[x0+100:x1+100, y0+100:y1+100] = f == 'Riempi'
libero = np.zeros((H, W), bool)
for x in range(X0, X1):
    for y in range(Y0, Y1):
        if not pieni[x+100, y+100]: libero[py(y+1):py(y), px(x):px(x+1)] = True

# ---------- pezzi
def pulito(p): im = A.apri(p); return im.crop(im.getbbox())
def pezzo(n, m=.66, passo=8, base=C): return A.tinta(pulito(f'{base}{n}.png'), (m, m, m * 1.06), passo)
def buca(im):
    """toglie il magenta: resta il buco da cui si vede il cielo"""
    a = np.asarray(im).astype(int).copy(); v = (np.minimum(a[..., 0], a[..., 2]) - a[..., 1] > 40) & (a[..., 3] > 127)
    forte = v & (np.minimum(a[..., 0], a[..., 2]) > 150); a[v & ~forte, :3] = (34, 30, 38); a[forte] = 0
    return Image.fromarray(a.astype(np.uint8)), forte
def traforo(p, m):
    im, v = buca(pulito(p)); return A.tinta(im, m, 8), v
arco, V_ARCO = traforo(C + 'arco.png', (.55, .55, .63)); rosone, V_ROS = traforo('pezzi/rosone.png', (.60, .60, .70))
finestra, V_FIN = A.fin, np.asarray(A.vetro) > 0
def feritoia(w=14, h=42):
    a = np.zeros((h, w, 4), np.uint8); v = np.zeros((h, w), bool); c = (w - 1) / 2
    for y in range(h):
        for x in range(w):
            d = abs(x - c); r = w / 2; est = y >= r and d <= r or math.hypot(x - c, (y - r) * .9) <= r
            r2 = w / 2 - 4; inn = 6 <= y < h - 6 and (d <= r2 if y >= 6 + r2 else math.hypot(x - c, y - 6 - r2) <= r2 + .3)
            if inn: v[y, x] = True
            elif est:
                col = (98, 93, 98) if x < c else (80, 77, 86)
                if y % 8 == 0 or d > r - 1.2 or y == h - 1: col = (34, 32, 42)
                a[y, x] = (*col, 255)
    a[h-6:h-1] = (104, 98, 100, 255); a[h-2:] = (34, 32, 42, 255); a[h-6] = (122, 114, 112, 255)
    return Image.fromarray(a), v
FER, V_FER = feritoia(18, 56)
def colonna(h, n):
    c = A.COL[n % 4]; o = Image.new('RGBA', (c.width, h)); su = min(h // 2, 92); m = max(0, h - c.height)
    o.paste(c.crop((0, 0, c.width, su)), (0, 0))
    for i in range(m): o.paste(c.crop((0, su, c.width, su + 1)), (0, su + i))
    giu = h - su - m; o.paste(c.crop((0, c.height - giu, c.width, c.height)), (0, su + m))
    return o
LE = A.hexa('17131a', '2a1d1e', '3f2b26', '573a2d', '6d4a36', '87603f')          # legno scuro
FE = A.hexa('17171f', '2b2d38', '444857', '666b7a')
def trave(w, h, verso='o', seme=0):
    """trave di legno con venature e testate scure"""
    r = np.random.default_rng(seme); L, T = (w, h) if verso == 'o' else (h, w); v = np.full((T, L), 3)
    for _ in range(max(2, L // 9)):
        x, y, l = int(r.integers(0, L)), int(r.integers(1, max(2, T - 1))), int(r.integers(5, 22)); v[y, x:x+l] = r.choice([2, 2, 4])
    v[1] = 4; v[-2] = 2; v[0] = v[-1] = 0; v[:, 0] = v[:, -1] = 0
    if verso != 'o': v = v.T
    a = np.zeros((*v.shape, 4), np.uint8); a[..., :3] = LE[v]; a[..., 3] = 255; return Image.fromarray(a)
def fascia(w, h):
    a = np.zeros((h, w, 4), np.uint8); a[..., 3] = 255; a[..., :3] = FE[2]; a[0, :, :3] = FE[3]; a[-1, :, :3] = FE[1]; a[:, [0, -1], :3] = FE[0]
    a[2::max(4, h - 5), w // 2, :3] = (150, 154, 166); return Image.fromarray(a)
def catena(h):
    a = np.zeros((h, 5, 4), np.uint8)
    for y in range(h):
        k = y % 8
        if k < 5:
            for x in ((1, 2, 3) if k in (0, 4) else (0, 4)): a[y, x] = (*FE[3 if x < 2 else 2].astype(int), 255)
            if k in (1, 2, 3): a[y, [0, 4]] = (*FE[2].astype(int), 255)
        else: a[y, 2] = (*FE[3].astype(int), 255)
        if k in (3, 4) or k == 0: a[y, 2] = (*FE[2].astype(int), 255)
    return Image.fromarray(a)
def assito(w, seme):
    """piattaforma del campanile: assi, due fasce di ferro, 16 pixel"""
    r = np.random.default_rng(seme); v = np.full((16, w), 3); x = 0
    while x < w:
        l = int(r.integers(12, 20)); t = int(r.choice([3, 3, 4])); v[2:9, x:x+l] = t; v[2:9, x] = 1
        for _ in range(3): y = int(r.integers(4, 8)); q = x + int(r.integers(2, 9)); v[y, q:min(q+5, x+l, w)] = t - 1
        x += l
    v[0] = 5; v[1] = 5; v[1, ::7] = 4; v[8] = 2; v[9] = 0; v[10:15] = 2; v[10] = 3; v[14] = 1; v[15] = 0; v[:, [0, -1]] = 0
    a = np.zeros((16, w, 4), np.uint8); a[..., :3] = LE[v] * 1.12; a[..., 3] = 255; o = Image.fromarray(a)
    for q in (5, w - 13): o.paste(fascia(8, 16), (q, 0))
    return o
def mensola(w, h, m=1.15):
    """beccatello di pietra a quarto di cerchio, sotto una sporgenza"""
    a = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        q = max(3, round(w * (1 - (y / h) ** 2) ** .5)); s = (w - q) // 2; t = 4 if y < 3 else 3 if y < h * .5 else 2
        a[y, s:s+q] = (*np.clip(A.PIETRA[t] * m, 0, 255).astype(int), 255); a[y, [s, s+q-1]] = (*A.PIETRA[0].astype(int), 255); a[y, s+1] = (*np.clip(A.PIETRA[5] * m, 0, 255).astype(int), 255)
    a[-1, a[-1, :, 3] > 0] = (*A.PIETRA[0].astype(int), 255); a[5, a[5, :, 3] > 0] = (*A.PIETRA[1].astype(int), 255); return Image.fromarray(a)

# ---------- parete
STANZE = [  # x0, x1, pavimento, soffitto, tipo
    (44, 68, 0, 10, 'scala'), (44, 68, 11, 21, 'scala'), (44, 68, 22, 32, 'scala'), (40, 44, 22, 28, 'liscia'),
    (14, 40, 22, 33, 'sala'), (44, 68, 33, 57, 'campane'), (44, 68, 58, 64, 'legno')]
v = A.conci(W, H, 16, 20, 36, 11); legno = np.zeros((H, W), bool)
for x0, x1, p, s, tipo in STANZE:
    a, b, t, g = px(x0), px(x1), py(s), py(p); w = b - a
    if tipo == 'legno':
        for k, q in enumerate((0, 5, 4, 2, 1)): v[g-42+k, a:b] = q
        z = np.full((37, w), 2)
        for x in range(0, w, 24):
            z[:, x:x+1] = 4; z[:, x+1:x+2] = 1; z[5:32, x+6:x+19] = 1; z[5, x+6:x+19] = 0; z[5:32, x+6:x+7] = 0; z[31, x+6:x+19] = 4; z[5:32, x+18:x+19] = 3; z[8:29, x+9:x+16] = 2
        z[0] = 3; z[34:] = 3; z[34] = 4; z[36] = 0; v[g-37:g, a:b] = z; legno[g-41:g, a:b] = True
    elif tipo != 'liscia':
        v[g-26:g, a:b] = A.conci(w, 26, 26, 38, 52, 100 + p)
        for k, q in enumerate((0, 5, 4, 3, 1, 0)): v[g-31+k, a:b] = q
    if tipo in ('sala', 'legno', 'scala'):
        for k, q in enumerate((3, 3, 2, 1, 0, 4, 3, 2, 1, 0)): v[t+k, a:b] = q
        for x in range(a - a % 12 + 12, b - 6, 12): v[t+10:t+14, x:x+6] = [[4], [3], [2], [0]]
    if tipo == 'campane':                                            # marcapiano a meta' altezza
        for k, q in enumerate((5, 4, 3, 2, 1, 0)): v[py(44.4)+k, a:b] = q
par = A.PIETRA[np.clip(v, 0, 5)].copy()
LEGNO = A.hexa('17131a', '241b20', '33252a', '432f2e', '573d36', '6d4d3f'); par[legno] = LEGNO[np.clip(v, 0, 5)][legno]
def dolce(a, b, z): t = np.clip((z - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
quota = (Y1 - (np.arange(H) // 16 + .5))[:, None, None]
su = dolce(2, 34, quota); re_ = dolce(57, 59, quota)
zona = np.array((.90, .94, 1.04)) * (1 - su) + np.array((.80, .90, 1.12)) * su
zona = zona * (1 - re_) + np.array((1.06, .95, .95)) * re_

img = Image.fromarray(np.clip(par, 0, 255).astype(np.uint8)).convert('RGBA'); buco = np.zeros((H, W), bool)
davanti = Image.new('RGBA', (W, H))         # piattaforme e beccatelli: vanno sopra le tessere
dati = {k: [] for k in ('torce', 'finestre', 'archi', 'feritoie', 'rosoni', 'stendardi', 'neri', 'lampadari', 'campane')}
def ombra(im, q, forza=95, d=(2, 3)):
    m = Image.fromarray(((np.asarray(im)[..., 3] > 0) * forza).astype(np.uint8)); img.paste(Image.new('RGBA', im.size, (10, 10, 20, 255)), (q[0]+d[0], q[1]+d[1]), m)
def metti(im, x, y, vuoto=None, su=False, d=(2, 3)):
    q = (px(x) - im.width // 2, py(y) - (0 if su else im.height)); ombra(im, q, d=d); img.alpha_composite(im, q)
    if vuoto is not None: buco[q[1]:q[1]+im.height, q[0]:q[0]+im.width] |= vuoto
def terra(im, x, y): metti(im, x, y, d=(2, 0))
def finestre(p, *posti):
    for x in posti: metti(finestra, x, p + 2.625, V_FIN); dati['finestre'].append((x, p))
nc = 0
def colonne(p, s, *posti):
    global nc
    for x in posti: metti(colonna((s - p) * U, (0, 2, 1, 0, 3, 2, 1)[nc % 7]), x, p, d=(5, 0)); nc += 1
def torce(y, *posti): dati['torce'] += [(x, y) for x in posti]
def feritoie(y, *posti):
    for x in posti: metti(FER, x, y, V_FER); dati['feritoie'].append((x, y + 1.75))

def scalinata(x0, y0, x1, y1, rotti, seme):
    """scala incastrata nel muro: scalini di pietra, con un tratto crollato in mezzo (rotti = da, a in unita' x)"""
    r = np.random.default_rng(seme); s = 1 if x1 > x0 else -1; n = round(abs(x1 - x0) * U / 12); alza = (y1 - y0) * U / n
    for i in range(n):
        x = x0 * 1. + s * i * 12 / U; y = y0 + (i + 1) * alza / U; c = x + s * 6 / U
        if rotti[0] < c < rotti[1]: continue
        rotto = min(abs(c - rotti[0]), abs(c - rotti[1])) < .8; h = 15 if rotto else 27; w = 15; a = np.zeros((h, w, 4), np.uint8)
        t = A.PIETRA * 1.75
        a[..., 3] = 255; a[..., :3] = t[2]; a[:5, :, :3] = t[3]; a[0, :, :3] = t[5]; a[1, :, :3] = t[4]; a[5, :, :3] = t[0]; a[6:8, :, :3] = t[1]
        a[5:, [0, -1], :3] = t[1]; a[-4:, :, :3] = t[1]; a[-1, :, :3] = t[0]; a[:5, [0, -1], :3] = t[0]
        for k in range(h - 11, h):                                   # sotto la scala scende in diagonale
            z = k - (h - 11); a[k, slice(w - z, None) if s < 0 else slice(0, z), 3] = 0
            if z < w: a[k, (w - z - 1) if s < 0 else z, :3] = t[0]
        if rotto:                                                    # spigolo spezzato a gradini
            for k in range(h): z = (k // 3) * 2 + int(r.integers(0, 2)); a[k, slice(w - z, None) if c < (rotti[0] + rotti[1]) / 2 else slice(0, z), 3] = 0
        im = Image.fromarray(a); q = (px(min(x, x + s * 12 / U)) - 1, py(y)); ombra(im, q, 80, (3, 5)); img.alpha_composite(im, q)

# ---------- 1. camminamento: fuori non c'e' parete, solo il parapetto, la torretta d'uscita e i contrafforti
fuori = np.zeros((H, W), bool); fuori[:, :px(40)] = True; fuori[py(37):py(18), px(10):px(40)] = False
pietra = img.copy(); base = Image.new('RGBA', (W, H)); buco |= fuori
def muro_fuori(x0, x1, y0, y1, chiaro=1.12):
    a, b, t, g = px(x0), px(x1), py(y1), py(y0); buco[t:g, a:b] = False
    z = np.asarray(img)[t:g, a:b].copy(); z[..., :3] = np.clip(z[..., :3] * chiaro, 0, 255); img.paste(Image.fromarray(z), (a, t))
def riga(x0, x1, y, valori, m=1.2):
    for k, q in enumerate(valori): img.paste(tuple(np.clip(A.PIETRA[q] * m, 0, 255).astype(int)) + (255,), (px(x0), py(y) + k, px(x1), py(y) + k + 1))
muro_fuori(-14, 40, 0, 2.2); riga(-14, 40, 2.2, (0, 5, 5, 4, 2, 1, 0))
for n, x in enumerate(np.arange(-7.5, 36, 3.0)):                    # merli
    alto = 3.45 if n not in (5, 9) else 2.75
    muro_fuori(x, x + 1.75, 2.2, alto); riga(x, x + 1.75, alto, (0, 5, 4, 2, 0))
    for d in (x, x + 1.6875): img.paste((24, 25, 38, 255), (px(d), py(alto), px(d) + 1, py(2.2)))
    if alto > 3: img.paste((20, 21, 33, 255), (px(x + .8), py(3.1), px(x + .8) + 2, py(2.45)))
muro_fuori(-14, -8.25, 0, 9); riga(-14, -7.9, 7.6, (0, 5, 4, 3, 2, 1, 0)); buco[py(7.6):py(7.6)+7, px(-14):px(-7.9)] = False
for x in (-14, -12.2, -10.4, -8.9): muro_fuori(x, x + 1, 9, 9.9); riga(x, x + 1, 9.9, (0, 5, 4, 2))
img.paste((24, 25, 38, 255), (px(-8.25), py(9), px(-8.25) + 1, py(0)))
def portale():
    """arco da cui si esce dal castello: la cornice delle celle, col buio dentro"""
    im = pulito(C + 'cella.png'); a = np.asarray(A.tinta(im, (.72, .72, .80), 8)).copy(); h, w = a.shape[:2]; Y, X = np.mgrid[0:h, 0:w]
    d = np.where(Y > 40, np.abs(X - w/2 + .5) - 27, np.hypot(X - w/2 + .5, Y - 40) - 27); dentro = (d < 0) & (Y > 11)
    a[dentro, :3] = np.where((np.minimum(-d, 14)[..., None] > 5), (10, 10, 18), (20, 20, 32))[dentro]; return Image.fromarray(a)
terra(portale(), -11.2, 0)
muro_fuori(37.2, 40, 0, 18, 1.18); muro_fuori(35.8, 37.2, 0, 7, 1.18); riga(35.8, 40, 7, (0, 5, 4, 2, 0)); riga(37.2, 40, 12, (0, 5, 4, 2, 0))
for x, y in ((37.2, 18), (35.8, 7)): img.paste((24, 25, 38, 255), (px(x), py(y), px(x) + 1, py(7 if y > 7 else 0)))
torce(2.2, 29.4); torce(5.4, 38.7); torce(6.2, -11.2)
metti(colonna(4 * U, 0), 15.5, 0, d=(4, 0)); q = pulito('../castello/atrio/gen/colonna.png').width // 2; buco[py(4):py(0), px(15.5)-q+2:px(15.5)+q-2] = False
def sulretro(im, x, y):
    q = (px(x) - im.width // 2, py(y) - im.height); img.alpha_composite(im, q); buco[q[1]:q[1]+im.height, q[0]:q[0]+im.width] &= ~(np.asarray(im)[..., 3] > 0)
for x in (-5.5, 9.5, 21.5):                                          # aste degli stendardi al vento
    sulretro(trave(5, 7 * U, 'v', int(x) + 30), x, 0); sulretro(trave(38, 5, 'o', int(x) + 31), x + .9, 6.8); dati['neri'].append((x + 1.1, 6.8))
for x in np.arange(11, 40, 2): davanti.alpha_composite(mensola(14, 15, 1.25), (px(x) - 7, py(18)))
for x in (14.5, 16.5): davanti.alpha_composite(mensola(10, 18, 1.25), (px(x) - 5, py(4)))

# ---------- 2. scala crollata
statua, mac = pezzo('statua', .70), pezzo('macerie', .66, 6, 'pezzi/')
scalinata(57.6, 2, 66.8, 9.9, (61.3, 63.2), 1); finestre(0, 53.6); colonne(0, 10, 45.6, 50.2, 57.0)
torce(5.4, 45.6, 57.0); feritoie(5.4, 47.9); terra(mac, 58.2, 0); terra(mac.transpose(0), 51.2, 0); torce(8.0, 66.8)
P = 11
scalinata(61, P, 46.6, P + 9.8, (52.9, 55.2), 2); finestre(P, 64.4); colonne(P, 21, 61.2); terra(statua, 49.2, P); torce(P + 4.6, 45.6, 53.2); torce(P + 5.4, 61.2)
terra(mac, 54.4, P); terra(pezzo('ossa', .70), 58.3, P); dati['neri'].append((58, 20.4))
P = 22
finestre(P, 56.5, 48.9); colonne(P, 32, 45.4, 52.4, 60.6); torce(P + 5.4, 45.4, 52.4, 60.6); scalinata(61.6, P, 67.6, 31.6, (64.8, 65.4), 3)
terra(mac, 60.4, P)
# sala dei gargoyle: il rosone dietro il piedistallo, un arco cieco e uno stendardo per lato
metti(rosone, 26.5, 25.3, V_ROS); dati['rosoni'].append((26.5, 28.4))
colonne(P, 33, 15.6, 22.0, 31.0, 37.6); torce(P + 5.4, 15.6, 22, 31, 37.6)
feritoie(29.0, 19.5, 34.5); dati['neri'] += [(18.6, 27.4), (20.6, 27.4), (33.4, 27.4), (35.4, 27.4)]
for a, b in ((18, 21), (33, 36)):
    for x in (a + .6, b - .6): davanti.alpha_composite(mensola(10, 16), (px(x) - 5, py(28)))

# ---------- 3. campanile: archi aperti sulla notte, castello di travi, campana del re
def travi(x, y, w, h, verso='o', seme=0, d=(3, 4)):
    im = A.tinta(trave(w, h, verso, seme), (.62, .62, .72)); q = (px(x), py(y)); ombra(im, q, 90, d); img.alpha_composite(im, q); buco[q[1]:q[1]+h, q[0]:q[0]+w] = False
def obliqua(x0, y0, x1, y1):
    n = round(max(abs(x1 - x0), abs(y1 - y0)) * U)
    for i in range(n + 1):
        x, y = px(x0 + (x1 - x0) * i / n), py(y0 + (y1 - y0) * i / n)
        for k, q in enumerate((0, 4, 3, 3, 2, 2, 0)): img.putpixel((x, y + k), (*(LE[q] * (.62, .62, .72)).astype(int), 255)); buco[y + k, x] = False
for y in (34.8, 45.4):
    for x in (49.6, 56, 62.4): metti(arco, x, y, V_ARCO); dati['archi'].append((x, y))
for x in (45.0, 52.4, 59.2, 66.2): travi(x, 57, 13, 24 * U, 'v', int(x))
for x0, x1 in ((45.8, 47.8), (53.2, 55.0), (59.0, 57.2), (66.4, 64.4)): obliqua(x0, 53.4, x1, 55.7)
travi(44, 56.4, 24 * U, 14, 'o', 5)
for x in (45.0, 52.4, 59.2, 66.2):
    for y in (56.5, 40.0): f = A.tinta(fascia(17, 16 if y > 50 else 7), (.7, .7, .8)); img.alpha_composite(f, (px(x) - 2, py(y)))
ing = pezzo('ingranaggi', .8); metti(ing, 63.0, 54.0); metti(ing.transpose(0), 48.2, 54.2)
dati['campane'].append((55.4, 55.9))
torce(37.4, 45.4, 66.6); torce(48.6, 45.4, 66.6); torce(41.4, 52.8)
for n, (x0, x1, y, muro, tiro) in enumerate(((50, 55, 37, 0, 44), (57, 62, 41, 0, 44.6), (44, 47, 41, 1, 0), (45, 56, 45, 0, 56), (63, 68, 45, 2, 0),
                                    (56, 61, 49, 0, 56), (48, 53, 53, 0, 56), (65, 68, 53, 2, 0), (58, 62, 54, 0, 56))):
    davanti.alpha_composite(assito((x1 - x0) * U, n), (px(x0), py(y)))
    if muro:                                                         # saettone verso il muro
        for i in range(30):
            x = px(x0) + 3 + i if muro == 1 else px(x1) - 4 - i
            for k, q in enumerate((0, 4, 3, 3, 2, 2, 0)): davanti.putpixel((x, py(y) + 46 - i + k), (*(LE[q] * 1.1).astype(int), 255))
    else:
        for x in (x0 + .5, x1 - .5):
            c = catena(round((tiro - y) * U)); q = (px(x) - 2, py(tiro)); ombra(c, q, 90, (3, 2)); img.alpha_composite(c, q)
            buco[q[1]:q[1]+c.height, q[0]:q[0]+5] &= ~(np.asarray(c)[..., 3] > 0)

# ---------- 4. stanzetta del re
P = 58; ritr = pezzo('ritratto', .9)
colonne(P, 64, 45.2, 51.2, 59.0, 62.8); torce(P + 3.6, 45.2, 51.2, 59.0, 62.8); metti(ritr, 55.1, P + 1.9)
dati['neri'] += [(60.9, 63.0)]

# ---------- usura
a = np.asarray(img).astype(float)[..., :3].copy(); r = np.random.default_rng(8)
for x0, x1, p, s, tipo in STANZE:
    a0, b0, t, g = px(x0), px(x1), py(s), py(p)
    if tipo in ('legno', 'campane'): continue
    for _ in range(int((x1 - x0) * .4)):
        x, l, h = int(r.integers(a0, b0 - 7)), int(r.integers(3, 8)), int(r.integers(24, 80))
        for y in range(min(h, g - t - 14)):
            if (y + x) % 2 or y < h * .6: a[t+10+y, x:x+max(1, round(l*(1-y/h)))] *= .86
    for _ in range(int((x1 - x0) * .5)):
        x, l = int(r.integers(a0, b0 - 14)), int(r.integers(5, 14))
        for i in range(l):
            for k in range(int(r.integers(1, 5))): a[g-1-k, x+i] = (46, 62, 60) if (i+k) % 3 else (60, 80, 72)
    for lato, x in ((1, a0), (-1, b0 - 1)):
        for k in range(15):
            for i in range(15 - k):
                if (i + k in (14, 9) or i == k or i == 2*k or k == 2*i) and r.random() < .85: a[t+14+k, x + lato*i] = a[t+14+k, x + lato*i] * .55 + np.array((120, 124, 134)) * .45
for x in r.integers(px(-14), px(39), 70):                            # erba secca sul camminamento
    for k in range(int(r.integers(2, 7))): a[py(0)-1-k, x] = (52, 70, 66)
a *= zona
o = np.zeros((H, W, 4), np.uint8); o[..., :3] = np.clip(a, 0, 255).round(); o[..., 3] = np.where(buco, 0, 255); o[buco] = 0
vicino = np.zeros_like(libero); m = 20
for d in (-m, 0, m):
    for e in (-m, 0, m): vicino |= np.roll(np.roll(libero, d, 0), e, 1)
o[~vicino & ~buco] = (20, 20, 31, 255); parete = Image.fromarray(o); parete.save(S + 'Torre_Parete.png'); davanti.save(S + 'Torre_Davanti.png')

# ---------- raggi di luna
Yg, Xg = np.mgrid[0:H, 0:W]; mx, my = X0 + (Xg + .5) / U, Y1 - (Yg + .5) / U; rag = np.zeros((H, W))
def fascio(x, alto, a, b, lungo, passo=.6):
    global rag
    giu = np.clip(alto - my, 0, 99); u = mx - x - giu * passo; z = (u > a) & (u < b + .8) & (my < alto)
    rag = np.maximum(rag, z * np.clip(np.minimum(u - a, b + .8 - u) / .45, 0, 1) * np.clip(giu / 1.2, 0, 1) * np.clip(1 - giu / lungo, 0, 1))
stanza = np.zeros((H, W), int)
for n, (x0, x1, p, s, _) in enumerate(STANZE): stanza[py(s):py(p), px(x0):px(x1)] = n + 1
def dentro(x, y, f):
    global rag
    prima = rag.copy(); f(); rag = np.where(stanza == stanza[py(y), px(x)], rag, prima)
for x, p in dati['finestre']:
    for s in ((-1.05, -.2), (.2, 1.05)): dentro(x, p + 5, lambda: fascio(x, p + 7, *s, 9.5))
for x, y in dati['archi']: dentro(x, y + 3, lambda: fascio(x, y + 5, -1.6, 1, 8))
for x, y in dati['rosoni']:
    for s in ((-2.2, -1.2), (-.8, 0), (.6, 1.6)): dentro(x, y, lambda: fascio(x, y + 1.8, *s, 9))
rag = np.round(rag * 6) / 6 * libero; z = np.full((H, W, 4), 255, np.uint8); z[..., 3] = (rag * 255).round(); Image.fromarray(z).save(S + 'Torre_Raggi.png')

# ---------- fuori: monti di notte e la cima lontana, illuminata
def notte(im, *tinte):
    a = np.asarray(im).astype(float); l = (a[..., 0]*.35 + a[..., 1]*.45 + a[..., 2]*.2) / 255; t = A.hexa(*tinte); k = np.clip((l - .25) / .7, 0, 1) * (len(t) - 1)
    o = np.asarray(im).copy(); o[..., :3] = t[np.round(k).astype(int)]; return Image.fromarray(o)
notte(A.apri(S + 'Giardini_Sfondo_Lontano.png'), '0d1430', '121b3e', '18244d', '20305e').save(S + 'Torre_Monti.png')
tl = np.asarray(A.apri('pezzi/torre_lontana.png')).astype(float).copy(); caldo = tl[..., 0] > tl[..., 2] + 20
tl[~caldo, :3] = np.round((tl[~caldo, :3] * (.62, .56, .62) + (9, 10, 22)) / 6) * 6; tl[..., 3] = (tl[..., 3] > 127) * 255
largo = np.zeros((256, 512, 4), np.uint8); largo[:, 200:312] = tl.clip(0, 255); Image.fromarray(largo).save(S + 'Torre_Lontana.png')   # largo un passo di SfondoLontano: non si ripete

# ---------- pezzi che stanno in scena
def a_terra(im, b=None):
    """via il margine vuoto sotto: il bordo basso dell'immagine e' il punto d'appoggio"""
    b = b or im.getbbox(); m = min(b[0], im.width - b[2]); return im.crop((m, b[1], im.width - m, b[3]))
def salva(n, im): im.save(S + f'Torre_{n}.png')
camp = A.apri('pezzi/campana.png'); salva('Campana', camp)
salva('Montacarichi', a_terra(A.apri('pezzi/montacarichi.png'))); salva('PortaRe', a_terra(A.apri('pezzi/porta_re.png'))); salva('Catena', catena(16)); salva('Medaglione', A.apri('pezzi/medaglione.png'))
g = np.asarray(A.apri('pezzi/gabbia.png')).copy()
for x in (16, 30): g[15:51, x:x+5] = 0                                # meno sbarre: il companion si deve vedere
g = Image.fromarray(g); salva('Gabbia', a_terra(g))
b = g.getbbox(); rotta = g.copy(); z = np.asarray(rotta).copy(); rr = np.random.default_rng(3)     # sfondata: sbarre spezzate, sportello a terra
for x in range(b[0] + 5, b[2] - 4):
    su_, giu_ = (17 + (x // 8 * 5) % 9, 50 - (x // 8 * 7) % 8); z[su_:giu_, x] = 0
z[16:54, 42:60] = 0; rotta = Image.fromarray(z); sport = g.crop((41, 18, 60, 54)).rotate(90, expand=True); rotta.alpha_composite(sport.crop((0, 8, 36, 19)), (14, 53)); salva('GabbiaRotta', a_terra(rotta, b))

json.dump({k: [dict(x=float(p[0]), y=float(p[1])) for p in v] for k, v in dati.items()}, open('../../../Assets/Editor/ArrediTorre.json', 'w'), indent=1)
if __name__ == '__main__': print(W, H, {k: len(v) for k, v in dati.items()})
