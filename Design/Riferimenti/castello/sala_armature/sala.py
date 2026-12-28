# Grafica e anteprima della sala delle armature (segreto del castello). Non tocca Unity.
# Uso: uv run --with pillow --with numpy python -B sala.py
# Misure di CostruttoreSalaArmature.cs; 1 unita' = 16 pixel. Colori e pezzi sono quelli del castello approvato.
import os, sys, math
import numpy as np
from PIL import Image
QUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, QUI + '/../atrio')
import anteprima as A
os.chdir(QUI)
R = '../../../../Assets/Sprites/'; ARR = '../arredi/'; U = 16
X0, X1, Y0, Y1 = 19, 49, 9, 20
W, H = (X1 - X0) * U, (Y1 - Y0) * U
Q = 13                                                   # pavimento della sala
def px(x): return round((x - X0) * U)
def py(y): return round((Y1 - y) * U)
PORTE = (22, 42); STATUE = (25.5, 38.5); NICCHIE = (25.85, 38.15); COLONNE = (28.6, 35.4); CENTRO = 32
TORCE = [(28.6, 16.3), (35.4, 16.3), (46.5, 14.5)]

# ---------- vuoto e terreno
pieni = np.ones((60, 40), bool)
for a, b, c, d in ((20, 44, 13, 19), (44, 48, 13, 17), (45, 48, 9, 13)): pieni[a:b, c:d] = False
libero = np.zeros((H, W), bool)
for x in range(X0, X1):
    for y in range(Y0, Y1):
        if not pieni[x, y]: libero[py(y+1):py(y), px(x):px(x+1)] = True
ter = Image.new('RGBA', (W + 16, H + 16))
for x in range(X0, X1 + 1):
    for y in range(Y0, Y1 + 1):
        p = lambda i, j: int(pieni[i, j]); t = A.TESSERE[p(x-1, y) | p(x, y)*2 | p(x-1, y-1)*4 | p(x, y-1)*8]
        if t >= 0: ter.paste(A.foglio.crop((t%4*U, t//4*U, t%4*U+U, t//4*U+U)), (px(x), py(y)))
ter = ter.crop((8, 8, W + 8, H + 8))

# ---------- pezzi nuovi
def ogiva(w, h, spalla):
    """maschera di un'apertura ad arco a punta larga w, alta h, che si stringe negli ultimi 'spalla' pixel"""
    Y, X = np.mgrid[0:h, 0:w]; d = np.abs(X - (w - 1) / 2); k = np.clip((spalla - Y) / spalla, 0, 1)
    return d <= w * (np.sqrt(1 - .75 * k * k) - .5) + .01
def cornice(w, h, spalla, b, chiave=None):
    """archi di conci attorno all'apertura; restituisce disegno e buco"""
    ew, eh = w + 2*b, h + b; o = np.zeros((eh, ew, 4), np.uint8); e = ogiva(ew, eh, spalla + b)
    v = np.zeros((eh, ew), bool); v[b:, b:b+w] = ogiva(w, h, spalla); m = e & ~v
    Y, X = np.mgrid[0:eh, 0:ew]; c = (ew - 1) / 2; sin = X < c
    q = np.where(sin, 3, 2)
    ang = np.arctan2(spalla + b - Y, X - c); arco = Y < spalla + b
    fuga = np.where(arco, np.abs((ang / math.pi * 11) % 1 - .5) > .45, (Y - spalla - b) % 11 == 0)
    def spostato(z, dy, dx): return np.roll(np.roll(z, dy, 0), dx, 1)
    orlo = m & (~spostato(e, 1, 0) | ~spostato(e, 0, 1) | ~spostato(e, 0, -1))
    orlo[:, [0, -1]] |= m[:, [0, -1]]; orlo[0] |= m[0]
    luce = m & (spostato(orlo, 1, 0) | spostato(orlo, 0, 1)) & ~orlo
    interno = m & (spostato(v, -1, 0) | spostato(v, 0, 1) | spostato(v, 0, -1))
    q = np.where(fuga, 1, q); q = np.where(luce & ~fuga, 5, q); q = np.where(interno | orlo, 0, q)
    pal = A.hexa('1b1a23', '34333d', '4c4a54', '5e5b62', '6c686c', '85807e'); o[..., :3] = pal[q]; o[..., 3] = m * 255
    if chiave is not None:                               # chiave di volta con la corona del re
        k = Image.fromarray(o); k.alpha_composite(chiave, (ew//2 - chiave.width//2, 0)); o = np.asarray(k).copy()
    return Image.fromarray(o), v
def disegno(righe, pal):
    a = np.zeros((len(righe), len(righe[0]), 4), np.uint8)
    for y, r in enumerate(righe):
        for x, c in enumerate(r):
            if c in pal: a[y, x] = (*[int(pal[c][i:i+2], 16) for i in (0, 2, 4)], 255)
    return Image.fromarray(a)
ORO = dict(k='2a1712', d='7a4a1e', o='b9782a', g='e3ae45', w='ffe08a')
CHIAVE = disegno(['kkkkkkkkkkk', 'k455555554k', 'k4g44g44g3k', 'k4gg4g4gg3k', 'k4gggggGg3k'.replace('G', 'g'), 'k4ooooooo3k', 'k4ddddddd3k', 'k433333332k', 'kk2222222kk', '.kkkkkkkkk.'],
    {**ORO, 'k': '1b1a23', '2': '3d3b46', '3': '55525b', '4': '6c686c', '5': '85807e'})
CORNICE, BUCO = cornice(40, 48, 24, 8, CHIAVE)
def ferro(w, h, passo, larga, spine):
    """saracinesca: barre tonde, traverse con rivetti, punte in basso"""
    F = A.hexa('14141c', '2b2d38', '474b5a', '6b7082', '9ba1b0'); q = np.full((h, w), -1); corpo = h - spine
    for y in range(6, corpo - 2, 14):
        q[y:y+4, :] = np.array([3, 2, 2, 0])[:, None]
    n = max(1, round((w - larga) / passo)) + 1; c = np.linspace(larga / 2, w - larga / 2, n)
    for x in c:
        x = int(round(x - larga / 2)); prof = {4: (1, 4, 2, 0), 5: (1, 4, 3, 2, 0)}[larga]
        q[:corpo, x:x+larga] = prof
        for k in range(spine):
            t = k * larga / 2 / spine; a, b = x + math.floor(t), x + larga - math.floor(t); q[corpo+k, a:b] = prof[math.floor(t):larga - math.floor(t)]
        for y in range(6, corpo - 2, 14):
            q[y-1:y+5, x-1 if x else 0:x+larga+1] = 2; q[y-1, x:x+larga] = 3; q[y+4, x:x+larga] = 0; q[y+1, x+1:x+3] = 4; q[y+2, x+1:x+3] = 1
    o = np.zeros((h, w, 4), np.uint8); v = q >= 0; o[v, :3] = F[q[v]]; o[v, 3] = 255
    r = np.random.default_rng(h)                          # un po' di ruggine
    for _ in range(w * h // 60):
        x, y = int(r.integers(0, w)), int(r.integers(0, h))
        if v[y, x] and q[y, x] in (1, 2): o[y, x, :3] = (92, 58, 44)
    return Image.fromarray(o)
GRATA, USCITA = ferro(40, 48, 9, 4, 5), ferro(16, 64, 6, 4, 6)
def androne(w, h):
    """dentro la porta: gradini che salgono nel buio"""
    a = np.zeros((h, w, 4), np.uint8); a[..., 3] = 255; a[..., :3] = (9, 9, 14)
    for n in range(4):
        y = h - 5 * (n + 1); m = 3 * n; c = [(38, 38, 49), (28, 28, 38), (20, 20, 28), (14, 14, 20)][n]
        a[y:y+5, m:w-m, :3] = [k * .6 for k in c]; a[y, m:w-m, :3] = c
    return Image.fromarray(a)
def nicchia(w, h, spalla):
    c, v = cornice(w, h, spalla, 5); o = Image.new('RGBA', c.size); r = A.PIETRA[np.clip(A.conci(c.width, c.height, 12, 14, 24, 11) - 1, 0, 5)] * .72
    Y, X = np.mgrid[0:c.height, 0:c.width]; r = r * np.where(X < 5 + w * .22, .62, 1)[..., None] * np.where(Y < 5 + spalla * .8, .7, 1)[..., None]
    z = np.zeros((c.height, c.width, 4), np.uint8); z[..., :3] = r; z[..., 3] = v * 255; o.paste(Image.fromarray(z)); o.alpha_composite(c); return o
NICCHIA = nicchia(48, 66, 30)
def altare():
    """blocco di pietra con un drappo rosso orlato d'oro e tre candele per lato"""
    w, h = 50, 26; P = A.hexa('1b1a23', '34333d', '4c4a54', '5e5b62', '6c686c', '85807e'); a = np.zeros((h, w, 4), np.uint8)
    def r(x0, x1, y0, y1, c): a[y0:y1, x0:x1] = (*[int(k) for k in c], 255)
    r(0, w, 8, 14, P[0]); r(1, w-1, 9, 13, P[3]); r(1, w-1, 9, 10, P[5]); r(1, w-1, 12, 13, P[1])
    r(3, w-3, 14, h, P[0]); r(4, w-4, 14, h-4, P[2]); r(4, w-4, 14, 15, P[1]); r(4, 5, 14, h-4, P[4])
    r(1, w-1, h-4, h, P[0]); r(2, w-2, h-3, h-1, P[3]); r(2, w-2, h-3, h-2, P[4])
    for x in (8, w-13): r(x, x+5, 16, 21, P[1]); r(x+1, x+5, 17, 21, P[3])
    for x in range(16, 34):
        f = (x - 16) % 6; c = [(120, 24, 32), (150, 34, 38), (134, 28, 34), (104, 20, 30), (84, 16, 27), (104, 20, 30)][f]; giu = 22 - abs(x - 24.5) // 5
        r(x, x+1, 8, int(giu), c); r(x, x+1, 8, 9, (182, 52, 48)); r(x, x+1, int(giu)-1, int(giu)+1, (214, 158, 62) if x % 3 else (140, 92, 34))
    r(16, 17, 8, 21, (190, 134, 52)); r(33, 34, 8, 21, (150, 100, 40))
    for x, al in ((5, 5), (9, 3), (13, 6), (36, 6), (40, 3), (44, 5)):
        r(x, x+2, 9-al, 9, (214, 200, 168)); r(x+1, x+2, 9-al, 9, (150, 134, 116))
    return Image.fromarray(a)
ALTARE = altare(); CANDELE = [(5, 4), (9, 6), (13, 3), (36, 3), (40, 6), (44, 4)]
# lo stesso cuore dei giardini, incoronato
cu = A.apri(R + 'Giardini_Cuore.png')
CORONA = disegno(['.....w.....', 'g....g....g', 'go..gwo..go', 'ggo.ggo.goo', 'ggogrrogggo', 'dddddddddod'.replace('od', 'dd')], {**ORO, 'r': 'e0364a'})
CUORE = Image.new('RGBA', (15, 19)); CUORE.alpha_composite(cu, (1, 6)); CUORE.alpha_composite(CORONA, (2, 1))

# ---------- parete, coi pezzi approvati
v = A.conci(W, H, 16, 20, 36, 31); a, b, t, g = px(20), px(44), py(19), py(Q)
v[g-26:g, a:px(48)] = A.conci(px(48) - a, 26, 26, 38, 52, 17)
for k, q in enumerate((0, 5, 4, 3, 1, 0)): v[g-31+k, a:px(48)] = q
for c0, c1, y in ((a, b, t), (b, px(48), py(17))):
    for k, q in enumerate((3, 3, 2, 1, 0, 4, 3, 2, 1, 0)): v[y+k, c0:c1] = q
    for x in range(c0 + 3, c1 - 5, 12): v[y+10:y+14, x:x+6] = [[4], [3], [2], [0]]
z = A.PIETRA[np.clip(v, 0, 5)].copy(); r = np.random.default_rng(12)
for x0, x1, y in ((20, 44, 19), (44, 48, 17)):                          # umidita' e ragnatele: qui non entra nessuno da anni
    for _ in range(int((x1 - x0) * .4)):
        x, l, h = int(r.integers(px(x0), px(x1) - 8)), int(r.integers(3, 8)), int(r.integers(20, 60))
        for i in range(h):
            if (i + x) % 2 or i < h * .6: z[py(y)+14+i, x:x+max(1, round(l*(1-i/h)))] *= .86
def ragnatela(z, x, y, lato, n):
    for k in range(n):
        for i in range(n - k):
            if (i + k in (n-1, n-5, n-9) or i == k or i == 2*k or k == 2*i) and r.random() < .88: z[y+k, x+lato*i] = z[y+k, x+lato*i] * .5 + np.array((126, 130, 140)) * .5
for x, y, l in ((20, 19, 1), (44, 19, -1), (48, 17, -1)): ragnatela(z, px(x) - (l < 0), py(y) + 14, l, 17)
par = Image.fromarray(z.astype(np.uint8)).convert('RGBA')
def metti(im, x, y, d=(2, 3)):
    q = (px(x) - im.width // 2, py(y) - im.height); m = Image.fromarray(((np.asarray(im)[..., 3] > 0) * 90).astype(np.uint8))
    par.paste(Image.new('RGBA', im.size, (12, 12, 20, 255)), (q[0]+d[0], q[1]+d[1]), m); par.alpha_composite(im, q); return q
def pezzo(n, m): i = A.apri(ARR + n + '.png'); return A.tinta(i.crop(i.getbbox()), (m, m, m * 1.06), 8)
def colonna(h, n): c = A.COL[n]; su = h // 2; o = Image.new('RGBA', (c.width, h)); o.paste(c.crop((0, 0, c.width, su)), (0, 0)); o.paste(c.crop((0, c.height - h + su, c.width, c.height)), (0, su)); return o
for x in NICCHIE: metti(NICCHIA, x, Q, (2, 0))
for n, x in enumerate(COLONNE): metti(colonna(96, n + 1), x, Q, (4, 0))
metti(pezzo('trofeo', .85), CENTRO, Q + 2.35); qa = metti(ALTARE, CENTRO, Q, (2, 0))
QP = []                                                                 # porte: cornice sopra, buco sotto
for x in PORTE: QP.append(metti(CORNICE, x, Q, (2, 0)))
buco = np.zeros((H, W), bool)
for q in QP: buco[q[1]:q[1]+CORNICE.height, q[0]:q[0]+CORNICE.width] |= BUCO
AND = Image.new('RGBA', (W, H))
for q in QP: AND.paste(androne(40, 48), (q[0]+8, q[1]+8))
par.paste(AND, (0, 0), Image.fromarray((buco * 255).astype(np.uint8)))

# ---------- scena in movimento
def foglio(n, w): im = A.apri(R + n + '.png'); return [im.crop((i*w, 0, i*w+w, im.height)) for i in range(im.width // w)]
F = dict(cav=foglio('Cavaliere_Idle_Destra', 64), cor=foglio('Cavaliere_Corsetta_Destra', 64), bi=foglio('Balestriere_Idle', 96), bc=foglio('Balestriere_Camminata', 96),
    bm=foglio('Balestriere_Mira', 96), dec=foglio('Armatura_Decorazione', 128), ris=foglio('Armatura_Risveglio', 128), arm=foglio('Armatura_Idle', 128), torcia=foglio('Prova_Torcia', 16))
FONDO = {128: 120, 96: 87, 64: max(i.getbbox()[3] for i in F['cav'])}
MX, MY = X0 + (np.mgrid[0:H, 0:W][1] + .5) / U, Y1 - (np.mgrid[0:H, 0:W][0] + .5) / U
def punto(x, y, col, forza, raggio): d = np.clip((np.hypot(MX - x, MY - y) - .5) / (raggio - .5), 0, 1); return (forza * (1 - d) ** 2 * (1 + d))[..., None] * np.array(col)
bordo = np.zeros((H, W), bool)                                          # il buio attorno, come nel gioco: si vede 1 unita' di pietra
for x0, x1, y0, y1 in ((19, 49, 12, 20), (44, 49, 9, 12)): bordo[py(y1):py(y0), px(x0):px(x1)] = True
def su(o, im, x, y, specchia=False): im = im.transpose(Image.FLIP_LEFT_RIGHT) if specchia else im; o.alpha_composite(im, (px(x) - im.width // 2, py(y) - FONDO[im.width]))
def tra(t, a, b): return min(max((t - a) / (b - a), 0), 1)
DURATA = 11.
def scena(t):
    o = par.copy(); emette = np.zeros((H, W), bool); m = Image.fromarray((buco * 255).astype(np.uint8))
    trema = lambda a, b: (1 if int(t * 24) % 2 else -1) if a < t < b else 0
    alza = math.sin(tra(t, 3, 4.1) * math.pi) * 2.5 if t < 5 else 0
    gr = Image.new('RGBA', (W, H))
    for x in PORTE: gr.alpha_composite(GRATA, (px(x) - 20 + trema(2, 3), max(0, py(Q + 3 + alza))))
    o.paste(gr, (0, 0), Image.fromarray(np.minimum(np.asarray(m), np.asarray(gr)[..., 3])))
    q = (qa[0], qa[1])
    for n, (x, y) in enumerate(CANDELE):                                # fiammelle
        f = 1 + (int(t * 8 + n * 2.3) % 3 > 0)
        o.paste((255, 226, 130, 255), (q[0]+x, q[1]+y-1-f, q[0]+x+1, q[1]+y-1)); o.putpixel((q[0]+x, q[1]+y-1), (240, 130, 50, 255)); emette[q[1]+y-1-f:q[1]+y, q[0]+x] = True
    for x, y in TORCE:
        i = F['torcia'][int((t + x*1.7 + y) / .12) % 4]; z = (px(x) - 8, py(y) - 16); o.alpha_composite(i, z); k = np.asarray(i).astype(int); emette[z[1]:z[1]+32, z[0]:z[0]+16] |= (k[..., 3] > 0) & (k[..., 0] > 180)
    if t < 10.9:
        for n, x in enumerate(STATUE):
            i = F['dec'][0] if t < 7 else F['ris'][min(7, int((t - 7) / .1))] if t < 7.8 else F['arm'][int(t / .15) % 8]
            if t < 8.6: su(o, i, x + trema(6, 7) / U, Q, n == 1)
    for s, x in ((1, PORTE[0]), (-1, PORTE[1])):                       # balestrieri
        if 3.3 < t < 5.7:
            k = tra(t, 3.4, 4.6); i = F['bc'][int(t / .1) % 9] if k < 1 else F['bm'][min(5, int((t - 4.6) / .083))]; su(o, i, x + s * 1.3 * k, Q, s < 0)
    giu = tra(t, .9, 1.25) ** 2                                         # la saracinesca cade dietro il soffitto
    if t >= .9: o.alpha_composite(USCITA, (px(44), py(17) - round(64 * (1 - giu))))
    kx = 41 - 6.2 * tra(t, 0, 1.3); su(o, (F['cor'][int(t / .06) % 11] if t < 1.3 else F['cav'][int(t / .15) % 11]), kx, Q, True)
    if t > 9.0:
        c = tra(t, 9, 9.3); i = CUORE.resize((max(1, round(15*c)), max(1, round(19*c))), 0); o.alpha_composite(i, (px(CENTRO) - i.width//2, py(Q + 1.95 + .15 * math.sin(t * math.pi)) - i.height//2))
    o.alpha_composite(ter)
    L = np.ones((H, W, 3)) * .52 * np.array((.78, .84, 1)); tr = lambda x, y: A.tremolio(x, y, t)
    for x, y in TORCE: L += punto(x, y + .5, (1, .7, .4), 1.6 * tr(x, y), 6.5)
    L += punto(CENTRO, Q + 1.8, (1, .72, .4), .75 * tr(3, 1), 3.2)
    for x in NICCHIE: L += punto(x, Q + 2.4, (1, .72, .45), .35, 3)
    if t > 9: L += punto(CENTRO, Q + 1.9, (1, .4, .35), .7 * tra(t, 9, 9.5), 4)
    a = np.asarray(o)[..., :3].astype(float); f = np.where(emette[..., None], a, a * L); f[~bordo] = 0
    return Image.fromarray(np.clip(f, 0, 255).astype(np.uint8))

if __name__ == '__main__':
    scena(float(os.environ.get('T', 1.6))).resize((W*3, H*3), 0).save('sala.png')
    p = Image.new('RGBA', (150, 84), (70, 72, 84, 255)); x = 6
    for i in (CORNICE, GRATA, USCITA, CUORE): p.alpha_composite(i, (x, 78 - i.height)); x += i.width + 6
    p.resize((900, 504), 0).convert('RGB').save('pezzi.png')
    fps = 12; ff = [scena(n / fps) for n in range(int(DURATA * fps))]
    m = Image.new('RGB', (W, H * 4)); [m.paste(ff[int(s * fps)], (0, H * n)) for n, s in enumerate((1.6, 4.3, 7.9, 10))]
    pal = m.quantize(256, method=Image.Quantize.MEDIANCUT); gg = [f.quantize(palette=pal, dither=Image.Dither.NONE).resize((W*2, H*2), 0) for f in ff]
    gg[0].save('anteprima.gif', save_all=True, append_images=gg[1:], duration=1000 // fps, loop=0)
    s = Image.new('RGB', (W * 2, H * 3 * 2)); [s.paste(ff[int(k * fps)].resize((W*2, H*2), 0), (0, H*2*n)) for n, k in enumerate((3.8, 7.9, 10))]; s.save(os.environ.get('CONTROLLO', 'momenti.png'))
    print(os.path.getsize('anteprima.gif') / 1e6, 'MB')
