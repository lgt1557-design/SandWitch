# 고치기 전의 낡은 가게: 모델과 UV는 그대로 두고 색 그림만 낡게 다시 칠한다. 좁은 가게(1번)의 벽, 안쪽 벽, 바닥, 앞 테두리, 깔개
# 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 A|B|C      → 결과폴더에 게임의 그림과 같은 이름으로 다섯 장
# 점마다 가게 안의 자리(m)를 알고 있어서 금, 떨어진 회벽, 덧댄 판자를 벽의 자리로 그린다. 선은 가이드 1.1절: 끝이 가는 펜 선 + 한쪽에 그늘 한 단
import sys, os, math; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, '../가게펜선')]; sys.dont_write_bytecode = True
import bpy, numpy as np, split as sp, small_walls as sw, ink_atlas as ink
from ink_atlas import INK, hexa
A_ = sys.argv[sys.argv.index('--')+1:]; OUT, K = os.path.abspath(A_[0]), A_[1]; os.makedirs(OUT, exist_ok=True); SHOP = os.path.abspath(os.path.join(HERE, '../../../../../Assets/_Project/Art/Env/Shop')); CACHE = os.environ.get('INK_CACHE')
# wood/floor: 바랜 나무와 마루의 색과 섞는 양. plaster: 회벽. hole/crack/board: 벽 한 칸에 생길 확률. lid: 덮개 판 1m에 갈라진 금. splice: 덮개 판을 새 나무로 이은 자리
# planks: 마루 판자의 (바램, 짙음, 새 판자, 갈라짐, 부러진 끝) 비율
if K == '모으기':      # 깨끗한 모습(0)과 A, B, C의 그림을 둘씩 두 줄로 붙이고, 고를 때 볼 그림을 jpg로 옮긴다: -- 그림폴더 모으기 jpg를_둘_폴더
    s = bpy.context.scene; s.view_settings.view_transform = 'Standard'; s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 90; J = os.path.abspath(A_[2]); os.makedirs(J, exist_ok=True); NAME = {'0': '깨끗한모습', 'A': 'A', 'B': 'B', 'C': 'C'}
    for w in ('낮', '밤', '문', '이음', '뒤'):
        L = []
        for k in NAME: i = bpy.data.images.load(f'{OUT}/{k}/작은벽_{w}_1.png'); i.save_render(f'{J}/{NAME[k]}_{w}.jpg', scene=s); W_, H_ = i.size; a = np.empty(W_*H_*4, np.float32); i.pixels.foreach_get(a); L.append(a.reshape(H_, W_, 4))
        if w in '낮밤':
            v, h = np.ones((H_, 16, 4), np.float32), np.ones((16, W_*2+16, 4), np.float32); a = np.concatenate([np.concatenate([L[2], v, L[3]], 1), h, np.concatenate([L[0], v, L[1]], 1)], 0); i = bpy.data.images.new(w, a.shape[1], a.shape[0]); i.pixels.foreach_set(a.ravel()); i.save_render(f'{J}/나란히_{w}.jpg', scene=s)
    sys.exit()
STYLE = {'A': dict(name='바랜 집', wood=('8C7B66', .45), floor=('A3957F', .5), plaster='BAAC8E', hole=.28, crack=.75, board=0, lid=.5, splice=0, planks=(.16, .08, 0, .12, 0), rug='A'),
         'B': dict(name='덧댄 집', wood=('86705A', .35), floor=('A08A6B', .4), plaster='BFAF8D', hole=.12, crack=.5, board=.62, lid=.3, splice=.16, planks=(.1, .06, .09, .1, 0), rug='B'),
         'C': dict(name='버려진 집', wood=('85807A', .72), floor=('98938A', .72), plaster='A9A48F', hole=.7, crack=1, board=.12, lid=.9, splice=0, planks=(.2, .12, 0, .24, .03), rug='C')}[K]
LATH, GAP, NEW = hexa('8E6B4A'), hexa('4B3524'), hexa('B39168')
R = np.random.default_rng({'A': 11, 'B': 23, 'C': 37}[K]); u = lambda a, b: a+(b-a)*R.random(); mix = lambda a, b, t: a*(1-t)+b*t

# ---------- 그리는 도구. a, b는 면 위의 자리(m), rgb는 그 점들의 색 ----------
def lay(rgb, cov, col): rgb[:] = rgb*(1-cov[:, None])+col*cov[:, None]
def sdf(a, b, poly):      # 다각형까지의 거리. 안쪽이 -
    d = np.full(len(a), 9.); inside = np.zeros(len(a), bool); n = len(poly)
    for i in range(n):
        (x0, y0), (x1, y1) = poly[i], poly[(i+1) % n]; ex, ey = x1-x0, y1-y0; t = np.clip(((a-x0)*ex+(b-y0)*ey)/(ex*ex+ey*ey+1e-12), 0, 1)
        d = np.minimum(d, np.hypot(a-x0-t*ex, b-y0-t*ey)); c = (y0 > b) != (y1 > b); inside ^= c & (a < x0+(b-y0)*ex/(ey if abs(ey) > 1e-9 else 1e-9))
    return np.where(inside, -d, d)
def line(rgb, a, b, pts, w, px, col=INK, off=(0, 0), wide=1., taper=True):      # 꺾인 선. 가운데가 굵고 끝이 가늘다
    P = np.array(pts)+off; L = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]; best = np.full(len(a), -9.)
    for i in range(len(P)-1):
        e = P[i+1]-P[i]; t = np.clip(((a-P[i, 0])*e[0]+(b-P[i, 1])*e[1])/(e@e+1e-12), 0, 1); q = (L[i]+t*(L[i+1]-L[i]))/L[-1]
        hw = w*wide/2*(np.clip(np.sin(np.pi*np.clip(q*.86+.07, 0, 1)), 0, 1)**.7 if taper else 1); best = np.maximum(best, hw-np.hypot(a-P[i, 0]-t*e[0], b-P[i, 1]-t*e[1]))
    lay(rgb, np.clip(best/px+.5, 0, 1), col)
def crack(rgb, a, b, p, ang, ln, px, w=.024):      # 벽의 금: 꺾이며 가다가 한 번 갈라진다
    pts = [p]; n = 6
    for i in range(n): t = ang+(.55 if i % 2 else -.55)*u(.5, 1.2); pts.append((pts[-1][0]+math.cos(t)*ln/n, pts[-1][1]+math.sin(t)*ln/n))
    dark = np.median(rgb, 0)*np.array([.77, .74, .72]); t = ang+R.choice([-1, 1])*.8; m = pts[3]; br = [m, (m[0]+math.cos(t)*ln*.16, m[1]+math.sin(t)*ln*.16), (m[0]+math.cos(t+.5)*ln*.3, m[1]+math.sin(t+.5)*ln*.3)]
    line(rgb, a, b, pts, w, px, dark, (.012, -.012), 2.4); line(rgb, a, b, pts, w, px); line(rgb, a, b, br, w*.7, px)
def fallen(rgb, a, b, c, rx, ry, px):      # 떨어진 회벽: 가장자리가 각지고, 속에 가로 졸대가 보인다
    n = 11; poly = [(c[0]+rx*math.cos(t)*k, c[1]+ry*math.sin(t)*k) for i in range(n) for t in [2*math.pi*(i+u(-.25, .25))/n] for k in [u(.72, 1.12)]]
    d = sdf(a, b, poly); inn = np.clip(.5-d/px, 0, 1); row = np.floor(b/.085); f = b/.085-row; tone = np.array([.92, 1.05, .98, 1.1, 1.])[(row.astype(int)*3) % 5]
    fill = LATH*tone[:, None]; fill[f < .17] = GAP; sh = sdf(a, b+.035, poly) > 0; fill[sh] *= .66; lay(rgb, inn, fill)      # 위쪽 가장자리의 두께만큼 그늘
    rim = np.clip((.011+.007*np.sin(a*31+b*17)-np.abs(d))/px+.5, 0, 1); lay(rgb, rim, INK)
def plank(rgb, a, b, c, ln, h, ang, px, col=NEW):      # 못 박은 판자
    ca, sa = math.cos(ang), math.sin(ang); q = lambda s, t: (c[0]+s*ca-t*sa, c[1]+s*sa+t*ca); j = [u(-.03, .03) for _ in range(4)]
    poly = [q(-ln/2+j[0], -h/2), q(ln/2+j[1], -h/2), q(ln/2+j[2], h/2), q(-ln/2+j[3], h/2)]; lay(rgb, np.clip(.5-sdf(a, b+.03, poly)/px, 0, 1)*.36, INK)
    d = sdf(a, b, poly); lay(rgb, np.clip(.5-d/px, 0, 1), col*R.choice([.94, 1, 1.05])); inside = d < 0
    if inside.sum() > 20:
        z = rgb[inside]; ai, bi = a[inside], b[inside]
        for _ in range(3): s, t, l = u(-.42, .1)*ln, u(-.3, .3)*h, u(.2, .4)*ln; line(z, ai, bi, [q(s, t), q(s+l/2, t+.006), q(s+l, t)], .013, px)
        for s in (-1, 1):
            for t in (-.24, .24): x, y = q(s*(ln/2-.075), t*h); lay(z, np.clip((.017-np.hypot(ai-x, bi-y))/px+.5, 0, 1), INK)
        rgb[inside] = z
    lay(rgb, np.clip((.0085-np.abs(d))/px+.5, 0, 1), INK)

# ---------- 그림 하나를 읽어 점마다의 자리와 함께 준다 ----------
class Tex:
    def __init__(s, objs, name):
        img = bpy.data.images.load(f'{SHOP}/{name}'); s.name = name; s.W = W = img.size[0]; s.H = img.size[1]; a = np.empty(W*s.H*4, np.float32); img.pixels.foreach_get(a); s.im = a.reshape(s.H, W, 4)[..., :3].astype(np.float64)
        bpy.ops.object.select_all(action='DESELECT'); o = objs[0]; me = o.data; co = np.array([o.matrix_world @ v.co for v in me.vertices]); c = CACHE and f'{CACHE}/{name}.npz'
        if c and os.path.exists(c): z = np.load(c); tri, pos, V, N = (z[k] for k in 'abcd'); s.area = float(z['e'])
        else:
            tri, pos, V, N, ar = ink.raster(me, co, W); s.area = float(ar.sum())
            if c: np.savez(c, a=tri, b=pos, c=V, d=N, e=s.area)
        s.yx = np.nonzero(tri >= 0); t = tri[s.yx]; P = pos[s.yx]; s.x, s.y, s.z = -P[:, 0], P[:, 2], -P[:, 1]; s.n = N[t][:, [0, 2, 1]]*np.array([-1, 1, -1]); s.part = ink.parts_of(me)[V[t, 0]]; s.rgb = s.im[s.yx]; s.px = math.sqrt(s.area/len(t)); s.tri = tri >= 0
        od = np.argsort(s.part, kind='stable'); cut = np.searchsorted(s.part[od], np.arange(s.part.max()+2)); s.parts = [od[i:j] for i, j in zip(cut, cut[1:]) if j > i]; s.base = np.zeros_like(s.rgb)
        for q in s.parts: s.base[q] = np.median(s.rgb[q], 0)
        s.white = (s.base.max(1)-s.base.min(1))/s.base.max(1) < .25      # 회벽인가
    def recolor(s, q, col): s.rgb[q] = np.clip(s.rgb[q]/np.maximum(s.base[q], .01), 0, 1.1)*col; s.base[q] = col      # 펜 선은 남기고 바탕색만 바꾼다
    def fade(s, to, t, spread=(.95, 1, 1.05)):
        for q in s.parts:
            if not s.white[q[0]]: s.recolor(q, mix(s.base[q[0]], hexa(to), t)*R.choice(spread))
    def draw(s, q, f):
        if len(q) > 30: z = s.rgb[q]; f(z, q); s.rgb[q] = z
    def save(s):
        out = s.im.copy(); out[s.yx] = np.clip(s.rgb, 0, 1); has = s.tri.copy()
        for _ in range(4):
            for m in ((0, 1), (0, -1), (1, 0), (-1, 0)): h = np.roll(has, m, (0, 1)); k = h & ~has; out[k] = np.roll(out, m, (0, 1))[k]; has |= k
        i = bpy.data.images.new(s.name[:-4]+'_old', s.W, s.H); i.pixels.foreach_set(np.dstack([out, np.ones((s.H, s.W))]).astype(np.float32).ravel()); i.filepath_raw = f'{OUT}/{s.name}'; i.file_format = 'PNG'; i.save(); print('RESULT', K, s.name, s.W, 'px', round(s.px*1000, 1), 'mm', flush=True)

def wall(t, runs, posts):      # 벽 한 줄씩, 안팎 두 면. 칸마다 무엇이 생길지 고른다
    top, bot = sp.HEIGHT-sp.CAP-sp.LID, sp.BASE
    for r in runs:
        s, at, a0, c0 = r[:4]; al, ac, na = (t.x, t.z, t.n[:, 2]) if s else (t.z, t.x, t.n[:, 0]); near = np.abs(ac-at) < .2; Q = posts(a0, c0)
        for side in (-1, 1):
            face = near & (na*side > .8) & (t.y > bot-.01) & (t.y < top+.01)
            for i, (p, q) in enumerate(zip(Q, Q[1:])):
                braced = min(i, len(Q)-2-i) % 2 == 0; k = np.nonzero(face & (al > p-.2) & (al < q+.2))[0]; w = k[t.white[k]]; m = (p+q)/2; L = q-p
                if not braced and R.random() < STYLE['board']:
                    n = R.integers(2, 4) if L < 1.8 else 3; f0 = u(-.05, .05)
                    if R.random() < .9: t.draw(w, lambda z, g: fallen(z, al[g], t.y[g], (m+u(-.1, .1), (bot+top)/2), L*.36, .4, t.px))
                    for j in range(n): h = u(.17, .21); t.draw(k, lambda z, g: plank(z, al[g], t.y[g], (m+u(-.04, .04), bot+.17+(top-bot-.32)*j/(n-1)), L+u(-.06, .06), h, f0+u(-.09, .09), t.px))
                elif R.random() < STYLE['hole']*(.55 if braced else 1):
                    rx, ry = (L*u(.2, .3), u(.22, .32)) if not braced else (L*.17, .17); up = (p < (a0+c0)/2-.01) if braced else R.random() < .5
                    c = (m+(-1 if up else 1)*L*.2, top-ry*.75) if braced else (m+u(-.15, .15), top-ry*.7 if up else bot+ry*.7)
                    e = R.choice([-1, 1]); t.draw(w, lambda z, g: crack(z, al[g], t.y[g], (c[0]+e*rx*.6, c[1]), u(-.5, .5)+(math.pi if e < 0 else 0), u(.35, .6), t.px)); t.draw(w, lambda z, g: fallen(z, al[g], t.y[g], c, rx, ry, t.px))
                elif R.random() < STYLE['crack']: t.draw(w, lambda z, g: crack(z, al[g], t.y[g], (u(p+.2, q-.2), top if R.random() < .6 else bot), u(-2.2, -.9) if R.random() < .6 else u(.9, 2.2), u(.5, .85), t.px))
        lid(t, near, al, ac-at, r[5], r[6])
def lid(t, near, al, ac, l0, l1):      # 덮개 판: 결을 따라 갈라진 긴 금, 새 나무로 이은 자리
    all_ = near & (t.y > sp.HEIGHT-sp.LID-.005) & ~t.white & (al > l0-.02) & (al < l1+.02); up = all_ & (t.n[:, 1] > .8); ln = l1-l0
    for _ in range(R.poisson(STYLE['splice']*ln)):
        c, h = u(l0+.6, l1-.6), u(.35, .6); k = np.nonzero(all_ & (np.abs(al-c) < h))[0]; t.recolor(k, NEW*.82); k = np.nonzero(up & (np.abs(al-c) < h+.05))[0]
        def f(z, g):
            for s in (-1, 1):
                line(z, al[g], ac[g], [(c+s*h, -.2), (c+s*h, .2)], .02, t.px, taper=False)
                for y in (-.09, .09): lay(z, np.clip((.02-np.hypot(al[g]-c-s*(h-.09), ac[g]-y))/t.px+.5, 0, 1), INK)
        t.draw(k, f)
    for _ in range(R.poisson(STYLE['lid']*ln)):
        c, y, h = u(l0+.2, l1-.9), u(-.11, .11), u(.6, 1.3); k = np.nonzero(up & (al > c-.05) & (al < c+h+.05))[0]; P = [(c+h*i/5, y+u(-.014, .014)) for i in range(6)]
        t.draw(k, lambda z, g: (line(z, al[g], ac[g], P, .024, t.px, STYLE_DARK(t, g), (0, .014), 2.4), line(z, al[g], ac[g], P, .024, t.px)))
STYLE_DARK = lambda t, g: t.base[g[0]]*np.array([.77, .74, .72])

def load(f):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{SHOP}/{f}.fbx'); return {o.name.split('.')[0]: o for o in bpy.data.objects if o not in old}
bpy.ops.wm.read_factory_settings(use_empty=True); W1 = load('Prop_ShopWalls_1'); SPL = load('Prop_BackSplit'); BIG = load('Prop_ShopWalls')
for o, f, runs, posts in ((W1['Prop_ShopWalls_1'], 'T_Shop_ShopWalls_1_Color.png', sw.runs(1), sw.posts), (SPL['Prop_BackSplit'], 'T_Shop_BackSplit_Color.png', sp.INNER, sp.posts)):
    t = Tex([o], f); t.fade(*STYLE['wood']); k = np.nonzero(t.white)[0]; t.recolor(k, hexa(STYLE['plaster'])); wall(t, runs, posts); t.save()
t = Tex([W1['Entry_Border_1']], 'T_Shop_Wall_Front_Color.png'); t.fade(*STYLE['wood'], spread=(1,)); front = sw.SIZES[1][2]
m_ = ~t.tri; z_ = t.im[m_]; w_ = z_[:, 0] > z_[:, 2]*1.3; z_[w_] = mix(z_[w_], hexa(STYLE['wood'][0])*(z_[w_].mean(1)/.36)[:, None].clip(0, 1.1), STYLE['wood'][1]); t.im[m_] = z_      # 자른 끝은 그림의 한 점만 쓰므로 나머지 나무도 바랜다
for _ in range(R.poisson(STYLE['lid']*12)):
    c, y, h = u(-20, -9), front+u(-.09, .09), u(.6, 1.2); k = np.nonzero((t.n[:, 1] > .8) & (np.abs(t.z-front) < .16) & (t.x > c-.05) & (t.x < c+h+.05))[0]; P = [(c+h*i/5, y+u(-.012, .012)) for i in range(6)]; t.draw(k, lambda z, g: line(z, t.x[g], t.z[g], P, .024, t.px))
t.save()

# ---------- 마루: 판자 하나하나. 조리대 뒤와 뒤쪽 방의 바닥도 같은 그림을 나눠 쓰므로 판자를 넘는 그림은 그리지 않는다 ----------
t = Tex([BIG['Floor_Hall_Low']], 'T_Shop_Floor_Hall_Color.png'); g_, amt = STYLE['floor']; p0 = np.cumsum(STYLE['planks'])
for q in t.parts:
    b = t.base[q[0]]; top = q[t.n[q, 1] > .8]; x0, x1 = t.x[q].min(), t.x[q].max(); z0, z1 = t.z[q].min(), t.z[q].max(); L, w = x1-x0, z1-z0; d = R.random(); col = mix(b, hexa(g_), amt); kind = int(np.searchsorted(p0, d))
    if L < .5 or w > .5: t.recolor(q, col); continue
    col = {0: mix(col, hexa('C9BFAE'), .35), 1: col*.86, 2: NEW*1.02}.get(kind, col); t.recolor(q, col); m = (z0+z1)/2
    if kind == 2:      # 갈아 끼운 새 판자: 못 네 개
        def f(z, g):
            for x in (x0+.08, x1-.08):
                for y in (-.06, .06): lay(z, np.clip((.017-np.hypot(t.x[g]-x, t.z[g]-m-y))/t.px+.5, 0, 1), INK)
        t.draw(top, f)
    if kind == 3:      # 결을 따라 갈라진 판자
        h = min(L*.7, u(.6, 1.1)); s = x0 if R.random() < .5 else x1-h; y = m+u(-.05, .05); P = [(s+h*i/5, y+u(-.016, .016)) for i in range(6)]
        t.draw(top, lambda z, g: (line(z, t.x[g], t.z[g], P, .026, t.px, col*np.array([.77, .74, .72]), (0, -.013), 2.4), line(z, t.x[g], t.z[g], P, .026, t.px)))
    if kind == 4:      # 끝이 부러져 틈이 벌어진 판자
        s = R.choice([-1, 1]); e = x0 if s > 0 else x1; h = u(.2, .3); poly = [(e-s*.05, z0-.05), (e+s*h, z0-.05), (e+s*h*.45, m-.05), (e+s*h*1.25, m+.02), (e+s*h*.5, m+.08), (e+s*h*.8, z1+.05), (e-s*.05, z1+.05)]
        def f(z, g): D = sdf(t.x[g], t.z[g], poly); lay(z, np.clip(.5-D/t.px, 0, 1), GAP); lay(z, np.clip((.011-np.abs(D))/t.px+.5, 0, 1), INK)
        t.draw(top, f)
t.save()

# ---------- 깔개: 가게문/entry.py의 그림과 같은 자리에 다시 그린다 ----------
W, H, RW, RL = 512, 1024, 1.24, 3.54; ys, xs = np.mgrid[0:H, 0:W]; X, Y = ((xs+.5)/W*RW).ravel(), ((ys+.5)/H*RL).ravel(); px = RL/H
i = bpy.data.images.load(f'{SHOP}/T_Shop_Rug_Color.png'); a = np.empty(W*H*4, np.float32); i.pixels.foreach_get(a); rgb = a.reshape(-1, 4)[:, :3].astype(np.float64)
fade, amt = {'A': ('A08A72', .38), 'B': ('9A7F66', .22), 'C': ('8F877C', .58)}[K]; dark = rgb.max(1) < .2; rgb[~dark] = mix(rgb[~dark], hexa(fade), amt); under = mix(hexa('AB8A62'), hexa(STYLE['floor'][0]), STYLE['floor'][1])
def worn(c, rx, ry):      # 털이 닳아 바탕 실이 드러난 자리
    n = 26; poly = [(c[0]+rx*math.cos(q)*k, c[1]+ry*math.sin(q)*k) for j in range(n) for q in [2*math.pi*j/n] for k in [(u(.9, 1.08), u(.68, .84))[j % 2]]]; d = sdf(X, Y, poly); col = np.tile(mix(mix(hexa('A34A3F'), hexa('B9A083'), .5), hexa(fade), amt), (len(X), 1)); col[(Y/.05) % 1 < .2] *= .8; lay(rgb, np.clip(.5-d/px, 0, 1), col)
def notch(x, y, w, d):      # 뜯긴 가장자리: 밑의 마루색
    s = 1 if x == 0 else -1; poly = [(x-s*.1, y-w), (x, y-w), (x+s*d*.7, y-w*.45), (x+s*d*.5, y-w*.1), (x+s*d, y+w*.3), (x, y+w), (x-s*.1, y+w)]; D = sdf(X, Y, poly); lay(rgb, np.clip(.5-D/px, 0, 1), under); lay(rgb, np.clip((.009-np.abs(D))/px+.5, 0, 1), INK)
def patch(c, w, h, ang, col):      # 꿰맨 천 조각
    ca, sa = math.cos(ang), math.sin(ang); q = lambda s, t: (c[0]+s*ca-t*sa, c[1]+s*sa+t*ca); D = sdf(X, Y, [q(-w, -h), q(w, -h), q(w, h), q(-w, h)]); lay(rgb, np.clip(.5-D/px, 0, 1), hexa(col)); lay(rgb, np.clip((.007-np.abs(D))/px+.5, 0, 1), INK)
    for s0, t0, s1, t1, n in ((-w, -h, w, -h, w), (-w, h, w, h, w), (-w, -h, -w, h, h), (w, -h, w, h, h)):
        k = max(3, int(n/.05))
        for j in range(k): s, t = s0+(s1-s0)*(j+.5)/k, t0+(t1-t0)*(j+.5)/k; v = (.035, 0) if s0 == s1 else (0, .035); line(rgb, X, Y, [q(s-v[0], t-v[1]), q(s+v[0], t+v[1])], .013, px, taper=False)
if K == 'A': worn((.62, 1.75), .3, .5); worn((.6, .75), .2, .24); notch(0, 2.6, .12, .07)
if K == 'B': patch((.42, 1.15), .22, .2, .12, '6F7F86'); patch((.84, 2.4), .2, .25, -.1, 'B79A5E'); notch(RW, .6, .1, .06)
if K == 'C': worn((.6, 1.6), .36, .7); notch(0, .7, .16, .12); notch(RW, 2.3, .2, .16); notch(0, 2.95, .12, .1)
i = bpy.data.images.new('rug_old', W, H); i.pixels.foreach_set(np.c_[np.clip(rgb, 0, 1), np.ones(W*H)].astype(np.float32).ravel()); i.filepath_raw = f'{OUT}/T_Shop_Rug_Color.png'; i.file_format = 'PNG'; i.save(); print('RESULT', K, '깔개')
