# 맛있는 샌드위치 시안의 그림 조각을 뽑는다. 재료의 모양은 Docs/Art/모델/만들기/basicfoods.py 그대로이고 놓는 자리와 크기만 다르다.
# 실행: blender -b --factory-startup -P 맛있는샌드위치_그림.py -- <출력 폴더>
import bpy, sys, os, math, json, random
OUT = os.path.abspath(sys.argv[sys.argv.index('--')+1]); HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, '..', '..', 'Art', '모델', '만들기')
sys.argv = sys.argv[:sys.argv.index('--')+1] + [OUT, 'none']
src = open(os.path.join(ART, 'basicfoods.py'), encoding='utf-8').read(); __file__ = os.path.join(ART, 'basicfoods.py')
exec(compile(src[:src.index("ONLY = None\nif MODE in")], 'basicfoods.py', 'exec'))
ex = open(os.path.join(ART, 'basicfoods_export.py'), encoding='utf-8').read(); exec(ex[ex.index('T_ = .10\ndef one_meat'):ex.index('def groups()')])
import numpy as np
W, H = 900, 640
sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.resolution_percentage = 100
sun(Vector((-.45, -.30, 1))); look((0, -1.62, 1.62), (0, .055, .075), 62)
info = {}
def new(n): r = bpy.data.objects.new(n, None); col.objects.link(r); return r
def meshes(e): return [o for o in e.children_recursive if o.type == 'MESH']
def snap(name, e):   # e에 든 것만 찍어 빈 곳을 잘라 낸다
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = True
    for o in meshes(e): o.hide_render = False
    p = os.path.join(OUT, name+'.png'); sc.render.filepath = p; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(p); a = np.empty(W*H*4, np.float32); im.pixels.foreach_get(a); a = a.reshape(H, W, 4); ys, xs = np.where(a[..., 3] > .01); x0, x1, y0, y1 = xs.min(), xs.max()+1, ys.min(), ys.max()+1
    c = bpy.data.images.new(name, int(x1-x0), int(y1-y0), alpha=True); c.pixels.foreach_set(a[y0:y1, x0:x1].ravel()); c.filepath_raw = p; c.file_format = 'PNG'; c.save(); bpy.data.images.remove(im); bpy.data.images.remove(c)
    info[name] = [int(x0), int(H-y1), int(x1-x0), int(y1-y0)]
# 놓는 자리: 빵(길이 .62, 폭 .18)에 맞춘 크기. 한 키 = 빵 한 줄. 둘째 줄은 그 사이사이를 덮는다
LE = lambda e, i, x, y, z, s: leaf_c(e, (x, y, z), (.10, 0, math.pi+.25*math.sin(i*2)), s, i, LEAF2 if i % 2 else None)
def row(kind, r):   # (조각 만드는 함수) 목록
    z = {'Lettuce': .012, 'Tomato': .030, 'Cucumber': .042, 'Onion': .054}.get(kind, 0)+.010*r; odd = r % 2
    if kind == 'Lettuce': return [lambda e, i=i: LE(e, i+r, -.232+.116*i+.050*odd, -.020-.020*(i % 2), z+.004*(i % 2), 1.22) for i in range(5-odd)]
    if kind == 'Tomato': return [lambda e, i=i: tomato_c(e, (-.216+.108*i+.054*odd, -.012, z+.003*(i % 2)), (.10, .06, i*.8+r), .063, i) for i in range(5-odd)]
    if kind == 'Cucumber': return [lambda e, i=i: cucumber_c(e, (-.215+.086*i+.043*odd, -.030+.036*(i % 2), z+.004*(i % 2)), (.10, -.10, i), i, .049) for i in range(6-odd)]
    if kind == 'Onion': return [lambda e, i=i: onion_c(e, (-.180+.120*i, -.016+.014*(i % 2), z), (.10, .06, i), i, .056) for i in range(4)]
    if kind == 'Bacon': return [lambda e, i=i: bacon_c(e, (.010*(i-1), -.046+.050*i, .034+.003*i), (0, 0, math.pi/2+(.04, -.03, .03)[i]), i, .53, .048) for i in range(3)]
    if kind == 'American': return [lambda e, i=i: triangle_c(e, (-.195+.130*i, .004, .052+.003*(i % 2)), (0, 0, (math.pi if i % 2 else 0)+.05), AMS, AMF, .112) for i in range(4)]
def bread(tag, shut=False): r = new('B'+tag); return (r, *baguette_c(r, 'white', False, shut))
root, b, t = bread('open'); snap('bread', root)
bot = layer(b, 'FillV', BH); top = layer(t, 'FillM', .002)
def single(name, parent, fn): e = layer(parent, name); fn(e); bpy.context.view_layer.update(); snap(name, e)
# 바르기: 한 번이면 얇게, 두 번이면 도톰하게
single('egg1', top, lambda e: egg_spread(e, X=.272, Y=.083, H=.013, k1=50, k2=26))
single('egg2', top, lambda e: egg_spread(e, X=.276, Y=.088, H=.030, k1=62, k2=44))
single('mayo1', bot, lambda e: (setattr(e, 'location', (0, 0, .078)), drizzle(e, MAY2, .0, -.255, .255, -.014, .046, 11, .0062)))
for kind in ('Bacon', 'American'):
    for i, f in enumerate(row(kind, 0)): single(f'{kind}_{i}', top, f)
for kind, rs in (('Lettuce', 2), ('Tomato', 2), ('Cucumber', 1), ('Onion', 1)):
    for r in range(rs):
        for i, f in enumerate(row(kind, r)): single(f'{kind}{r or ""}_{i}', bot, f)
# 지금 게임: 키 한 번의 한 몫이 떠 있는 모습. 높이와 간격은 SandwichLook.asset과 SandwichModel의 값
NOW = [('EggMayo', .178, 2, 0), ('Bacon', .165, 1, 1), ('American', .21, 1, 2), ('Lettuce', .185, 2, 0), ('Tomato', .19, 2, 1), ('Cucumber', .18, 1, 2), ('Onion', .18, 1, 3)]
def now_at(parent, n, gap, k, i, z):
    e = layer(parent, 'Now'); e.location = (((k-1)*.5-i)*-gap, .004*(1 if i % 2 else -1), z); (one_meat if n in ('EggMayo', 'Bacon', 'American') else one_veg)(n, e); return e
for n, gap, k, tier in NOW:
    meat = n in ('EggMayo', 'Bacon', 'American')
    for i in range(k): e = now_at(top if meat else bot, n, gap, k, i, .024+.060+.035*tier if meat else (.131-.054)*0+.060+.035*tier); bpy.context.view_layer.update(); snap(f'now_{n}_{i}', e)
# 덮은 모습: 지금 / 새로
def closed(tag, fill):
    r, b, t = bread(tag, True); v = layer(b, 'V', BH); v.scale = (1, 1, .72); m = layer(t, 'M', .002); fill(v, m); bpy.context.view_layer.update(); snap('shut_'+tag, r)
def fill_now(v, m):
    for n, gap, k, tier in NOW:
        for i in range(k): now_at(m if n in ('EggMayo', 'Bacon', 'American') else v, n, gap, k, i, {'EggMayo': 0, 'Bacon': .004, 'American': .022}.get(n, 0))
    drizzle(v, MAY2, .080, -.235, .235, -.022, .030)
def fill_new(v, m):
    egg_spread(m, X=.276, Y=.092, H=.026, k1=62, k2=44)
    for k in ('Bacon', 'American'): [f(m) for f in row(k, 0)]
    for k, rs in (('Lettuce', 2), ('Tomato', 2), ('Cucumber', 1), ('Onion', 1)): [f(v) for r in range(rs) for f in row(k, r)]
    drizzle(v, MAY2, .078, -.255, .255, -.034, .046, 11, .0062)
closed('now', fill_now); closed('new', fill_new)
json.dump(info, open(os.path.join(OUT, 'info.json'), 'w')); print('DONE', len(info))
