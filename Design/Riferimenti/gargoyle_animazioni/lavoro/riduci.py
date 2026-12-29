# Rimpicciolisce le strisce del gargoyle (128x128) restando sulla griglia dei pixel e con la stessa palette.
# Uso: uv run --with pillow --with numpy python -B riduci.py LATO CARTELLA   (LATO 64 = meta', 80 = 5/8). Piedi a 1/8 dal fondo.
import sys, os, glob
import numpy as np
from PIL import Image
CONTORNO = np.array([5, 9, 13.])
def ambra(c): return (c[..., 0] > 150) & (c[..., 0] > c[..., 2]*1.5)
def pesi(lato):
    k = 128/lato; w = np.zeros((lato, 128))
    for i in range(lato):
        for j in range(128): w[i, j] = max(0, min((i+1)*k, j+1)-max(i*k, j))
    return w/k
def riduci(im, lato, pal):
    a = np.asarray(im.convert('RGBA')).astype(float); w = pesi(lato); m = (a[..., 3] > 127)*1.
    R = lambda q: w @ q @ w.T
    cop = R(m); op = cop >= .45
    # il contorno scuro pesa meno: altrimenti tutto diventa una macchia nera
    lum = a[..., :3] @ [.3, .59, .11]; p = m*np.where(lum < 26, .45, 1); den = R(p)+1e-9
    c = np.stack([R(p*a[..., i])/den for i in range(3)], -1)
    med = 62; c = np.clip((c-med)*1.18+med, 0, 255)
    occhi = R(m*ambra(a[..., :3]))
    o = np.zeros((lato, lato, 4), np.uint8)
    d = ((c[:, :, None]-pal[None, None])**2 @ [.3, .59, .11]); q = pal[d.argmin(-1)]
    v = np.pad(op, 1); dentro = v[:-2, 1:-1] & v[2:, 1:-1] & v[1:-1, :-2] & v[1:-1, 2:]
    q = np.where((op & ~dentro)[..., None], q*.35+CONTORNO*.65, q)
    if occhi.max() > 0:
        for y, x in np.argwhere((occhi > .2) & op): q[y, x] = (255, 178, 46)
    o[..., :3] = q.round(); o[..., 3] = op*255
    return Image.fromarray(o)
def striscia(im, lato):
    a = np.asarray(im.convert('RGBA')).reshape(-1, 4); pal = np.unique(a[a[:, 3] > 127][:, :3], axis=0).astype(float)
    pal = pal[~ambra(pal)]; n = im.width//128; o = Image.new('RGBA', (n*lato, lato))
    for i in range(n): o.paste(riduci(im.crop((i*128, 0, i*128+128, 128)), lato, pal), (i*lato, 0))
    return o
if __name__ == '__main__':
    lato, dove = int(sys.argv[1]), sys.argv[2]; os.makedirs(dove, exist_ok=True)
    for p in sorted(glob.glob('../Gargoyle_*.png')):
        o = striscia(Image.open(p), lato); o.save(os.path.join(dove, os.path.basename(p)))
        f = [o.crop((i*lato, 0, i*lato+lato, lato)).getbbox() for i in range(o.width//lato)]
        print(os.path.basename(p), 'alti', [b[3]-b[1] for b in f], 'piede', [b[3]-1 for b in f])
