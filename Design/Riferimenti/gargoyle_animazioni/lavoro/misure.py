# Le due misure piccole a confronto, in movimento: ../piccolo/confronto.gif. Uso: uv run --with pillow python -B misure.py [foglio.png]
import sys
from PIL import Image, ImageDraw
from monta import A
W, H, TERRA = 230, 170, 150
cav = Image.open('../../cavaliere_A2.png').convert('RGBA'); piede = cav.getchannel('A').point(lambda a: 255*(a > 127)).getbbox()[3]
T = {n: sum(ms) for n, (f, ms, c) in A.items()}
FOGLI = {}
def disegno(dove, lato, n, t):
    f, ms, c = A[n]; t = t % T[n] if c else min(t, T[n]-1); i = 0
    while t >= ms[i]: t -= ms[i]; i += 1
    if (dove, n) not in FOGLI: FOGLI[dove, n] = Image.open(f'../piccolo/{dove}/Gargoyle_{n}.png').convert('RGBA')
    return FOGLI[dove, n].crop((i*lato, 0, i*lato+lato, lato))
M, V, Z = (45, 80), (80, 92), (140, TERRA)
passi = [('Statua', 700, M, M), ('Risveglio', T['Risveglio'], M, M), ('Decollo', T['Decollo'], M, (50, 72)), ('Volo', 1360, (50, 72), V), ('Mira', T['Mira'], V, V), ('Picchiata', 250, V, Z),
    ('Schianto', T['Schianto'], Z, Z), ('ATerra', 560, Z, Z), ('Rialzata', T['Rialzata'], Z, Z), ('Decollo', T['Decollo'], Z, (140, 138)), ('Volo', 1360, (140, 138), V),
    ('Danno', T['Danno'], V, (72, 89)), ('Volo', 680, (72, 89), V), ('Caduta', 250, V, (82, TERRA)), ('Morte', T['Morte']+800, (82, TERRA), (82, TERRA))]
Q = []; DT = 50
for n, dur, a, b in passi:
    for t in range(0, dur, DT):
        k = t/dur; k = k*k if n == 'Caduta' else max(0, (k-.62)/.38) if n == 'Decollo' else k
        x, y = a[0]+(b[0]-a[0])*k, a[1]+(b[1]-a[1])*k; o = Image.new('RGB', (W*2+4, H), '#101218')
        for j, (dove, lato, nome) in enumerate((('A_come_cavaliere', 80, 'A: alto come il cavaliere'), ('B_meta', 64, "B: meta' di adesso"))):
            im = Image.new('RGB', (W, H), '#2c3150'); d = ImageDraw.Draw(im)
            d.rectangle((0, TERRA, W, H), fill='#23262f'); d.line((0, TERRA, W, TERRA), fill='#7a7f8c')
            d.rectangle((26, 80, 64, 86), fill='#565b6a'); d.line((26, 80, 64, 80), fill='#9a9fae'); d.rectangle((36, 87, 54, TERRA-1), fill='#363a48')
            im.paste(cav, (165, TERRA-piede), cav); s = disegno(dove, lato, n, t); im.paste(s, (round(x)-lato//2, round(y)-lato*7//8), s)
            d.text((6, 4), nome, fill='#ffd866'); o.paste(im, (j*(W+4), 0))
        Q.append(o.resize((o.width*3, H*3), 0))
Q[0].save('../piccolo/confronto.gif', save_all=True, append_images=Q[1:], duration=DT, loop=0, optimize=True); print(len(Q))
if len(sys.argv) > 1:
    c = Q[::8]; o = Image.new('RGB', (4*464, -(-len(c)//4)*170))
    for i, q in enumerate(c): o.paste(q.resize((464, 170), 0), (i % 4*464, i//4*170))
    o.save(sys.argv[1])
