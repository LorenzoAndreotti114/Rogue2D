# Scena d'anteprima (gif) e pagina html. Uso: uv run --with pillow python -B scena.py
import base64, json
from PIL import Image, ImageDraw
from monta import A
TERRA, W, H = 200, 300, 224
cav = Image.open('../../cavaliere_A2.png').convert('RGBA'); piede = cav.getchannel('A').point(lambda a: 255*(a > 127)).getbbox()[3]
def fot(n, t):
    f, ms, c = A[n]; t = t % sum(ms) if c else min(t, sum(ms)-1)
    for i, m in zip(f, ms):
        if t < m: return i
        t -= m
T = lambda n: sum(A[n][1])
# (animazione, durata, da x,y, a x,y): x e y sono il punto dei piedi; mensola a 80 pixel da terra
M, Z = (70, 120), (190, TERRA)
def atto(finale):
    v = (100, 128); s = [('Statua', 900, M, M), ('Risveglio', T('Risveglio'), M, M), ('Decollo', T('Decollo'), M, (74, 108)), ('Volo', 1440, (74, 108), v), ('Mira', T('Mira'), v, v), ('Picchiata', 300, v, Z), ('Schianto', T('Schianto'), Z, Z), ('ATerra', 560, Z, Z)]
    if not finale: return s+[('Rialzata', T('Rialzata'), Z, Z), ('Decollo', T('Decollo'), Z, (190, 184)), ('Volo', 1440, (190, 184), v)]
    return [('Volo', 1440, v, v), ('Danno', T('Danno'), v, (88, 124)), ('Volo', 1440, (88, 124), v), ('Caduta', 260, v, (92, TERRA)), ('Morte', T('Morte')+900, (92, TERRA), (92, TERRA))]
NOMI = {'ATerra': 'a terra, scoperto', 'Mira': 'preavviso'}
passi = atto(False)+atto(True); Q = []; DT = 50
for n, dur, a, b in passi:
    for t in range(0, dur, DT):
        k = t/dur; k = k*k if n == 'Caduta' else max(0, (k-.62)/.38) if n == 'Decollo' else k   # il decollo si alza solo a piedi staccati
        x, y = a[0]+(b[0]-a[0])*k, a[1]+(b[1]-a[1])*k
        im = Image.new('RGB', (W, H), '#2c3150'); d = ImageDraw.Draw(im)
        d.rectangle((0, TERRA, W, H), fill='#23262f'); d.line((0, TERRA, W, TERRA), fill='#7a7f8c')
        d.rectangle((44, 120, 98, 127), fill='#565b6a'); d.line((44, 120, 98, 120), fill='#9a9fae'); d.rectangle((58, 128, 84, TERRA-1), fill='#363a48')
        im.paste(cav, (246, TERRA-piede), cav)
        s = fot(n, t); im.paste(s, (round(x)-64, round(y)-112), s)
        d.text((6, 4), NOMI.get(n, n.lower()), fill='#ffd866')
        Q.append(im.resize((W*3, H*3), 0))
Q[0].save('../anteprima.gif', save_all=True, append_images=Q[1:], duration=DT, loop=0, optimize=True)
D = {n: ['data:image/png;base64,'+base64.b64encode(open(f'../Gargoyle_{n}.png', 'rb').read()).decode(), ms, c] for n, (f, ms, c) in A.items()}
open('../anteprima.html', 'w', encoding='utf-8').write('''<!DOCTYPE html><html lang="it"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Gargoyle: animazioni</title>
<style>body{margin:0;padding:20px;background:#24222c;color:#eee;font:15px system-ui}canvas{image-rendering:pixelated;background:#3f4260;width:320px;display:block}.r{display:flex;gap:16px;flex-wrap:wrap}h3{font-size:14px;margin:8px 0 4px}img{max-width:100%;image-rendering:pixelated}</style>
<h2>Come si muove</h2><img src="anteprima.gif" alt="Scena di prova del gargoyle"><h2>Una per una</h2><label>Velocità <input id="v" type="range" min="0.1" max="1" step="0.1" value="1"></label><div class="r" id="u"></div>
<script>const D='''+json.dumps(D)+''';let t=0,p=0;const L=[];for(const n in D){const[s,m,c]=D[n],q=m.reduce((a,b)=>a+b),e=document.createElement('div');e.innerHTML='<h3>'+n+': '+m.length+' fotogrammi, '+(q/1000).toFixed(2)+' s</h3><canvas width=128 height=128></canvas>';u.append(e);const i=new Image;i.src=s;L.push([e.lastChild.getContext('2d'),i,m,q,c])}
function g(a){t+=(a-p)*v.value;p=a;for(const[x,i,m,q,c]of L){let k=t%(c?q:q+600),f=0;while(f<m.length-1&&k>=m[f])k-=m[f++];x.clearRect(0,0,128,128);x.fillStyle='#777b8c';x.fillRect(0,112,128,1);x.drawImage(i,f*128,0,128,128,0,0,128,128)}requestAnimationFrame(g)}requestAnimationFrame(g)</script></html>''')
print(len(Q), 'fotogrammi'); import sys
scelti = list(range(0, len(Q), 5)); o = Image.new('RGB', (6*300, -(-len(scelti)//6)*224))
for k, i in enumerate(scelti): o.paste(Q[i].resize((300, 224), 0), (k % 6*300, k//6*224))
if len(sys.argv) > 1: o.save(sys.argv[1])
