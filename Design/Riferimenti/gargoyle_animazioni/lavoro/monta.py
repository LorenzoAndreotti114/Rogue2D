# Monta le animazioni del gargoyle: strisce da 128x128 in .., anteprima.gif e anteprima.html. Piedi sulla riga 111.
# Uso: uv run --with pillow python -B monta.py
import base64, io, json, random
from PIL import Image, ImageDraw
L = lambda c: .3*c[0]+.59*c[1]+.11*c[2]
def carica(p): return Image.open(p).convert('RGBA')
def g(n, *k): return [carica(f'grezzi/{n}/{i:02}.png') for i in k]
def opaco(im):                    # niente mezze trasparenze
    p = im.load()
    for y in range(128):
        for x in range(128):
            r, v, b, a = p[x, y]; p[x, y] = (r, v, b, 255) if a > 127 else (0, 0, 0, 0)
    return im
def senza_bianchi(im, fino=56):   # riflessi bianchi sparsi su orecchio e ali (i denti stanno più in basso)
    p = im.load()
    for y in range(fino):
        for x in range(128):
            if p[x, y][3] and min(p[x, y][:3]) > 165: p[x, y] = (127, 160, 166, 255)
    return im
def senza_sospesi(im, minimo=60):  # toglie i pezzetti staccati che restano a mezz'aria
    p, visti = im.load(), set()
    for y in range(128):
        for x in range(128):
            if p[x, y][3] and (x, y) not in visti:
                pila, c = [(x, y)], []; visti.add((x, y))
                while pila:
                    a, b = pila.pop(); c.append((a, b))
                    for i in (-1, 0, 1):
                        for j in (-1, 0, 1):
                            q = (a+i, b+j)
                            if 0 <= q[0] < 128 and 0 <= q[1] < 128 and q not in visti and p[q][3]: visti.add(q); pila.append(q)
                if len(c) < minimo and max(b for a, b in c) < 106:
                    for q in c: p[q] = (0, 0, 0, 0)
    return im
def scossa(im, dx): o = Image.new('RGBA', im.size); o.paste(im, (dx, 0)); return o
def schegge(fotogrammi, da, seme=4):  # sassolini che saltano e ricadono a terra
    r = random.Random(seme); S = [(r.uniform(40, 88), r.uniform(74, 98), r.uniform(-3.4, 3.4), r.uniform(-7, -3), r.choice([2, 2, 3, 3, 4]), r.choice(['#698790', '#4e666b', '#334854', '#849f9b'])) for _ in range(11)]
    for n, im in enumerate(fotogrammi):
        t = n-da
        if t < 0: continue
        d = ImageDraw.Draw(im)
        for x, y, vx, vy, k, c in S:
            yy = y+vy*t+1.5*t*t; 
            if yy+k > 112: continue          # arrivata a terra si confonde con le macerie
            xx, yy = int(x+vx*t), int(yy)
            if not 2 < xx < 122: continue
            d.rectangle((xx-1, yy, xx+k, yy+k-1), fill='#05090d'); d.rectangle((xx, yy-1, xx+k-1, yy+k), fill='#05090d')
            d.rectangle((xx, yy, xx+k-1, yy+k-1), fill=c)
            if k > 2: d.line((xx, yy+k-1, xx+k-1, yy+k-1), fill='#233644')
    return fotogrammi
P = lambda l: [opaco(i) for i in l]; V = lambda l: [senza_bianchi(i) for i in P(l)]
m = P(g('morte2', 0, 2, 9, 10, 11, 12)); m = [senza_sospesi(i) for i in m]
morte = [opaco(g('caduta', 7)[0]), m[0], scossa(m[0], 1), scossa(m[0], -1), m[1], m[2], m[3], m[4]]+[m[5].copy() for _ in range(4)]
A = {  # nome: (fotogrammi, millisecondi, ciclo)
 'Statua': ([opaco(carica('statua.png'))], [1000], 0),
 'Risveglio': (P(g('risveglio', *range(1, 9))), [60, 60, 60, 70, 90, 70, 60, 60], 0),
 'Decollo': (P(g('decollo2', *range(1, 12))), [50, 50, 50, 50, 60, 45, 45, 45, 50, 50, 50], 0),
 'Volo': (P(g('volo2', *range(12))), [65, 50, 45, 45, 50, 60, 60, 60, 60, 60, 60, 65], 1),
 'Mira': (P(g('mira2', *range(1, 8))), [80, 80, 80, 80, 70, 60, 60], 0),
 'Picchiata': (P(g('picchiata', *range(4))), [50]*4, 1),
 'Schianto': (P(g('schianto', *range(2, 8))), [45, 45, 50, 50, 60, 60], 0),
 'ATerra': (P(g('schianto', 8, 9, 10, 9)), [140]*4, 1),
 'Rialzata': (P(g('schianto', *range(11, 16))), [70]*5, 0),
 'Danno': (P(g('danno5', 2, 3, 6, 7, 1)), [50, 100, 70, 70, 70], 0),
 'Caduta': (P(g('caduta', 2, 3, 4)), [60]*3, 1),
 'Morte': (schegge(morte, 4), [60, 70, 50, 50, 70, 80, 80, 80, 80, 80, 80, 300], 0)}
if __name__ == '__main__':
    for n, (f, ms, c) in A.items():
        s = Image.new('RGBA', (128*len(f), 128)); [s.paste(i, (128*k, 0)) for k, i in enumerate(f)]
        s.save(f'../Gargoyle_{n}.png'); print(n, len(f), sum(ms), 'ms, piede', [i.getbbox()[3]-1 for i in f])
