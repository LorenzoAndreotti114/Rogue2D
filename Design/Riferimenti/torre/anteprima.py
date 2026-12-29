# Anteprima della torre con luci, nemici e animazioni, senza Unity. Prima si lancia sfondo.py.
# Uso: uv run --with pillow --with numpy --with imageio-ffmpeg python -B anteprima.py [quadri|video]
import sys
from sfondo import *
A_ = A; A = A_
rag = np.asarray(A.apri(S + 'Torre_Raggi.png'))[..., 3] / 255
parete, dav = A.apri(S + 'Torre_Parete.png'), A.apri(S + 'Torre_Davanti.png')
cielo, monti, lont = A.apri(S + 'Castello_Notte.png'), A.apri(S + 'Torre_Monti.png'), A.apri(S + 'Torre_Lontana.png')
def pav():
    o = Image.new('RGBA', (W, H)); p = lambda x, y: int(pieni[x+100, y+100])
    for x in range(X0, X1 + 1):
        for y in range(Y0, Y1 + 1):
            t = A.TESSERE[p(x-1, y) | p(x, y)*2 | p(x-1, y-1)*4 | p(x, y-1)*8]
            if t >= 0: o.paste(A.foglio.crop((t%4*U, t//4*U, t%4*U+U, t//4*U+U)), (px(x)-8, py(y)-8))
    return o
ter = pav(); ter.alpha_composite(dav)
def striscia(n, w):
    im = A.apri(S + n + '.png'); return [im.crop((i*w, 0, i*w+w, im.height)) for i in range(im.width // w)]
sp = {k: striscia(n, w) for k, n, w in (('torcia', 'Prova_Torcia', 16), ('braciere', 'Braciere', 48), ('guardia', 'Guardia_Idle', 96), ('scudo', 'GuardiaScudo_Idle', 96),
    ('balestra', 'Balestriere_Idle', 96), ('armatura', 'Armatura_Decorazione', 128), ('cav', 'Cavaliere_Idle_Destra', 64), ('corsa', 'Cavaliere_Corsetta_Destra', 64), ('comp', 'Companion_Idle', 96),
    ('lamp', 'Castello_Lampadario', 64), ('gar', 'Prova_Gargoyle_Statua', 64))}
w_re = A.apri(S + 'Castello_StendardoRe.png').width // 16; sp['re'] = striscia('Castello_StendardoRe', w_re)
pezzi = {n: A.apri(S + f'Torre_{n}.png') for n in ('Campana', 'Montacarichi', 'PortaRe', 'Medaglione', 'Gabbia', 'GabbiaRotta')}
leva = A.apri(S + 'Giardini_LevaBase.png'), A.apri(S + 'Giardini_LevaManico.png').rotate(35, expand=True)
NEMICI = [('gar', 15.5, 5, 1), ('guardia', 26, 0, 1), ('balestra', 46.5, 4, 0), ('armatura', 55, 11, 0), ('gar', 19.5, 29, 0), ('gar', 34.5, 29, 1), ('gar', 45.5, 41, 0), ('scudo', 50, 45, 0), ('balestra', 66, 45, 1), ('gar', 66.5, 53, 1)]
rr = np.random.default_rng(2); POLV = [(rr.integers(0, W), rr.random() * 9, rr.random() * .5 + .2, rr.random() * 6) for _ in range(900)]
FOGLIE = [(rr.random() * 70, rr.random() * 13, rr.random() * 2 + 2.5, rr.random() * 6) for _ in range(26)]
CALDO, LUNA = (1, .7, .4), (.5, .66, 1)

def scena(x0, y0, vw, vh, t, cav=None, intero=False):
    """riquadro di vw x vh pixel con l'angolo in alto a sinistra al pixel (x0, y0) della mappa"""
    cx, cy = X0 + (x0 + vw / 2) / U, Y1 - (y0 + vh / 2) / U
    o = Image.new('RGBA', (vw, vh), (17, 26, 58, 255)); emette = np.ones((vh, vw), bool)
    dx, dy = round((cx - 7) * U * .04), round((cy - 3.5) * U * .06)
    if intero: dx = dy = 0
    for i in range(-1, vw // 512 + 2):
        X = i * 512 - dx % 512 + 40; o.paste(cielo.crop((max(0, -X), 0, 512, 384)), (max(0, X), -max(0, min(140, 16 + dy)))) if X > -512 else None
    if intero:                                              # la mappa intera e' piu' alta del cielo: il resto e' notte piena
        fondo = cielo.crop((0, 380, 1, 381)).resize((vw, vh)); z = Image.new('RGBA', (vw, vh), (17, 26, 58, 255))
        for j in range(0, vh, 300):
            for i in range(0, vw, 512): z.paste(cielo.crop((0, 100 if j else 0, 512, 384 if j == 0 else 384)), (i, j)) if j == 0 else None
        r = np.random.default_rng(1); zz = np.asarray(z).copy(); g = np.linspace(0, 1, vh)[:, None]; zz[..., :3] = (np.array((14, 21, 48)) * (1 - g[..., None]) + np.array((44, 66, 118)) * g[..., None])
        for _ in range(1500): zz[int(r.integers(0, vh - 220)), int(r.integers(0, vw)), :3] = (170, 180, 215)
        o = Image.fromarray(zz)
    # strati lontani: salendo scendono, cosi' si sente l'altezza
    lx, ly = (px(9) - x0, py(-2) - y0) if intero else (round(vw / 2 + (10 - cx) * U * .15 + 30), round(vh / 2 + 124 + (cy - 3.5) * U * .5))
    q = (lx - lont.width // 2, ly - 216 + (0))
    def incolla(im, q):
        a, b = max(0, -q[0]), max(0, -q[1])
        if a < im.width and b < im.height and q[0] < vw and q[1] < vh: o.alpha_composite(im, (q[0] + a, q[1] + b), (a, b))
    my = (py(8) - y0) if intero else round(vh / 2 - 118 + (cy - 3.5) * U * .5)
    ox = 0 if intero else round(cx * U * .08)
    for i in range(-1, vw // 512 + 3): incolla(monti, (i * 512 - ox % 512, my))
    incolla(lont, q)
    p = parete.crop((x0, y0, x0 + vw, y0 + vh)); o.alpha_composite(p); emette &= np.asarray(p)[..., 3] == 0
    fermo = emette.copy()
    def vista(x, y, m=70): return x0 - m * U < px(x) < x0 + vw + m * U and y0 - m * U < py(y) < y0 + vh + m * U
    def disegna(im, x, y, modo='c', sp_=False, luce=None):
        if not vista(x, y): return
        if sp_: im = im.transpose(0)
        q = (px(x) - im.width // 2 - x0, py(y) - y0 - (im.height // 2 if modo == 'c' else im.getbbox()[3] if modo == 'b' else 0)); incolla(im, q)
        z = Image.new('L', (vw, vh)); a_ = np.asarray(im).astype(int); z.paste(255, q, Image.fromarray(((a_[..., 3] > 0) * 255).astype(np.uint8))); z = np.asarray(z) > 0; emette[z] = False
        if luce:
            z = Image.new('L', (vw, vh)); z.paste(255, q, Image.fromarray((((a_[..., 3] > 0) & (a_[..., 0] > 180)) * 255).astype(np.uint8))); emette[np.asarray(z) > 0] = True
    def D(k): return [(p['x'], p['y']) if isinstance(p, dict) else p for p in dati[k]]
    for x, y in D('neri'): disegna(sp['re'][int(t / .23 * (1.6 if x < 40 and y < 20 else 1) + x * 3) % 16], x, y, 't')
    for x, y in D('campane'): disegna(pezzi['Campana'], x, y, 't')
    for x, y in D('lampadari'): disegna(sp['lamp'][int(t / .15) % 4], x, y, 't', luce=1)
    for x, y in D('torce'): disegna(sp['torcia'][int((t + x*1.7 + y) / .12) % 4], x, y, luce=1)
    for x, y in ((3, 0), (48, 58)):
        if vista(x, y):
            c = catena(66 * 16 if y == 0 else 18); disegna(c, x + .06, y + 4.7, 'b'); disegna(pezzi['Montacarichi'], x, y, 'b'); disegna(leva[1], x + 2.9, y + .9); disegna(leva[0], x + 2.5, y, 'b')
    disegna(pezzi['PortaRe'], 66, 58, 'b'); disegna(pezzi['Medaglione'], 26.5, 25.25 + .1 * math.sin(t * 2))
    disegna(sp['braciere'][9 + int(t / .1) % 8], -3, 0, 'b')
    disegna(sp['comp'][int(t / .11) % 12], 35, 0, 'b', True); disegna(pezzi['Gabbia'], 35, 0, 'b')
    for n, x, y, s in NEMICI: disegna(sp[n][int(t / .15 + x) % len(sp[n])], x, y, 'b', s)
    if cav: disegna(sp['corsa' if cav[3] else 'cav'][int(t / (.06 if cav[3] else .15)) % 11], cav[0], cav[1], 'b', cav[2])
    p = ter.crop((x0, y0, x0 + vw, y0 + vh)); o.alpha_composite(p); emette &= np.asarray(p)[..., 3] == 0
    # luce, come le Light2D di Unity
    YY, XX = np.mgrid[0:vh, 0:vw]; MX = X0 + (x0 + XX + .5) / U; MY = Y1 - (y0 + YY + .5) / U
    L = np.ones((vh, vw, 3)) * .60 * np.array((.72, .82, 1.0)); est = np.clip((41 - MX) / 6, 0, 1) * np.clip((21 - MY) / 4, 0, 1); L *= (1 + .32 * est)[..., None]
    def punto(x, y, col, f, r):
        nonlocal L
        if vista(x, y, r + 1): d = np.clip((np.hypot(MX - x, MY - y) - .5) / (r - .5), 0, 1); L += (f * (1 - d) ** 2 * (1 + d))[..., None] * np.array(col)
    for x, y in D('torce'): punto(x, y + .5, CALDO, (1.35 if x < 40 and y < 9 else 1.5) * A.tremolio(x, y, t), 6.5)
    for x, y in D('finestre'): punto(x, y + 6, LUNA, 1.0, 5.5); punto(x + 3, y + 1, LUNA, .7, 4.5)
    for x, y in D('archi'): punto(x, y + 3, LUNA, .9, 5)
    for x, y in D('feritoie'): punto(x, y, LUNA, .9, 3.5)
    for x, y in D('rosoni'): punto(x, y, LUNA, 1.6, 7); punto(x + 3, y - 5, LUNA, .7, 6)
    for x, y in D('lampadari'): punto(x, y - 1.2, (1, .74, .45), 1.4, 7)
    punto(-3, 3.2, (.45, .75, 1), .8, 5); punto(26.5, 25.25, (.6, .8, 1), .8, 3.5); punto(8, 12, LUNA, .5, 20)
    R = rag[y0:y0+vh, x0:x0+vw]; L += R[..., None] * np.array(LUNA) * .55
    a = np.asarray(o)[..., :3].astype(float); r = np.where(emette[..., None], a, a * L); r += (R * ~emette)[..., None] * np.array((120, 165, 255)) * .12
    for x, f, vel, fa in POLV:                             # polvere nei raggi
        X = x - x0 + round(6 * math.sin(t * .5 + fa))
        if 0 <= X < vw:
            for k in range(0, H, 9 * U):
                Y = round(k + (f + t * vel) % 9 * U) - y0
                if 0 <= Y < vh and R[Y, X] > .15: r[Y, X] += (70, 95, 140)
    for x, y, vel, fa in FOGLIE:                           # foglie nel vento, solo fuori
        x_ = -20 + (x + t * vel) % 58; y_ = y + .8 * math.sin(t * 1.3 + fa) - ((t * .3) % 1) * 0; X, Y = px(x_) - x0, py(y_) - y0
        if 0 <= X < vw - 2 and 0 <= Y < vh - 1: r[Y, X:X+2] = (96, 112, 104); r[Y + (int(t * 5 + fa) % 2), X] = (70, 84, 88)
    return Image.fromarray(np.clip(r, 0, 255).astype(np.uint8))

VW, VH = 427, 240
def cam(x, y):                                             # come TelecameraSegue
    cx = min(max(x, X0 + VW / U / 2), X1 - VW / U / 2); cy = min(max(y + 3.5, -6 + 7.5), 70 - 7.5); return round((cx - X0) * U - VW / 2), round((Y1 - cy) * U - VH / 2)
if __name__ == '__main__':
    modo = sys.argv[1] if len(sys.argv) > 1 else 'quadri'
    if modo == 'quadri':
        scena(0, 0, W, H - 2 * U, 1, intero=True).save('torre_intera.png')
        posti = [(-6, 0), (18, 0), (33, 0), (55, 0), (57, 11), (57, 22), (27, 22), (57, 34.5), (57, 45), (57, 58)]
        o = Image.new('RGB', (VW * 2 * 2 + 8, (VH * 2 + 8) * 5), (0, 0, 0))
        for n, (x, y) in enumerate(posti):
            f = scena(*cam(x, y), VW, VH, 1.3 + n, (x - 1.5 if y != 34.5 else 63, y if y != 34.5 else 33, False, False)); o.paste(f.resize((VW * 2, VH * 2), 0), (n % 2 * (VW * 2 + 8), n // 2 * (VH * 2 + 8)))
        o.save('stanze.png')
    else:
        import imageio_ffmpeg
        # percorso del cavaliere (x, y, secondi per arrivarci); la salita e' un movimento di telecamera
        giro = [(-9, 0, 0), (12, 0, 4.2), (30, 0, 3.8), (33, 0, .8), (55, 0, 3.5), (57, 0, .8), (57, 11, 2.6), (54, 11, 1.6), (57, 22, 2.8), (54, 22, 1.2), (27, 22, 5), (27, 22, 1.4), (50, 22, 3.6), (57, 33, 2.8), (57, 45, 4), (57, 58, 4), (56, 58, 2)]
        fps, F = 20, []
        for (a, b, _), (c, d, s) in zip(giro, giro[1:]):
            n = round(s * fps)
            for i in range(n): k = i / n; k = k*k*(3 - 2*k); F.append((a + (c - a) * k, b + (d - b) * k, c < a, b == d and a != c, b != d))
        w = imageio_ffmpeg.write_frames('giro_torre.mp4', (VW * 2 + 2, VH * 2), fps=fps, codec='libx264', quality=None, output_params=['-crf', '19', '-preset', 'slow'], macro_block_size=2); w.send(None)
        for n, (x, y, s, corre, sale) in enumerate(F):
            f = scena(*cam(x, y), VW, VH, n / fps, None if sale else (x, y, s, corre)).resize((VW * 2, VH * 2), 0); g = Image.new('RGB', (VW * 2 + 2, VH * 2)); g.paste(f, (0, 0)); w.send(g.tobytes())
        w.close(); print(len(F) / fps, 's', os.path.getsize('giro_torre.mp4') / 1e6, 'MB')
