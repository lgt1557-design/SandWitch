# 도마가 이어진 긴 바 테이블 시안. 가운데가 원점, 길이는 x, 손님 쪽 앞면이 +y (Unity의 -z). 칠하기는 가게펜선/ink_atlas
import bpy, bmesh, math, os, sys, random
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '가게펜선'))
import ink_atlas as ink
W, D, H = 9.0, 1.23, 1.13
BOARD, FRAME, DARK, STONE, IRON = 'D2AE72', '98613A', '6E4126', 'A39E8C', '4A4744'
class Bar:
    def __init__(s): s.v, s.f, s.c = [], [], []          # 점, 면, 면마다 색
    def add(s, v, f, c, k=1.0):
        n = len(s.v); s.v += [tuple(p) for p in v]; s.f += [tuple(i + n for i in q) for q in f]; s.c += [tuple(np.clip(ink.hexa(c) * k, 0, 1))] * len(f)
    def box(s, x, y, z, a, b, h, c, k=1.0, e=.012):      # 가운데 x, y와 바닥 z, 크기 a b h, 모서리를 e만큼 깎는다
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        for p in bm.verts: p.co = (x + p.co.x*a, y + p.co.y*b, z + (p.co.z + .5)*h)
        if e: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(e, a*.3, b*.3, h*.3), segments=1, affect='EDGES')
        bm.verts.index_update(); s.add([p.co[:] for p in bm.verts], [[p.index for p in q.verts] for q in bm.faces], c, k); bm.free()
    def turn(s, x, y, prof, c, k=1.0, n=20, a0=0, a1=2*math.pi, axis='z'):   # 돌려 깎은 모양. prof = (반지름, 높이)
        full = a1 - a0 > 6.28; m = n if full else n + 1; v = []
        for r, z in prof:
            for i in range(m):
                t = a0 + (a1 - a0)*i/n; v.append((x + r*math.cos(t), y + r*math.sin(t), z) if axis == 'z' else (z, x + r*math.cos(t), y + r*math.sin(t)))
        f = [(j*m + i, j*m + (i+1) % m, (j+1)*m + (i+1) % m, (j+1)*m + i) for j in range(len(prof)-1) for i in range(m if full else m-1)]
        if full: f += [tuple(range(m))[::-1], tuple((len(prof)-1)*m + i for i in range(m))]
        s.add(v, f, c, k)
    def mesh(s, name):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def top(b, r, rows=5, thick=.11, ov=.0):                 # 긴 판자를 엇갈려 이은 도마 윗판과 양 끝 마구리
    d = (D + ov) / rows
    for i in range(rows):
        cut = [-W/2 + .16] + [(-1.6, 1.5)[k] + (i % 3 - 1)*.75 + r.uniform(-.1, .1) for k in (0, 1)] + [W/2 - .16]
        for a, c in zip(cut, cut[1:]): b.box((a+c)/2, -(D+ov)/2 + d*(i+.5), H - thick, c - a - .006, d - .006, thick, BOARD, r.choice([.93, 1, 1, 1.05]))
    for s in (-1, 1): b.box(s*(W/2 - .08), 0, H - thick - .01, .15, D + ov + .03, thick + .025, BOARD, .88, .02)

def A(b, r):      # 판자 바: 세로 판자 앞면, 기둥, 발 올리는 가로대
    top(b, r); z = H - .11
    b.box(0, .02, 0, W - .3, D - .28, .1, DARK); b.box(0, .02, z - .1, W - .24, D - .2, .1, FRAME, .9)
    n = 40; w = (W - .4)/n
    for i in range(n): b.box(-W/2 + .2 + w*(i+.5), D/2 - .16, .1, w - .008, .05, z - .2, FRAME, r.choice([.9, 1, 1.06]))
    for i in range(6): b.box(-W/2 + .22 + (W - .44)*i/5, D/2 - .12, 0, .17, .12, z, FRAME, .82)
    for s in (-1, 1):
        for j in range(5): b.box(s*(W/2 - .17), -D/2 + .2 + .2*j, .1, .05, .19, z - .2, FRAME, r.choice([.92, 1]))
    b.turn(D/2 + .03, .2, [(.035, -W/2 + .25), (.035, W/2 - .25)], BOARD, .85, 10, axis='x')
    for i in range(6): b.box(-W/2 + .22 + (W - .44)*i/5, D/2 - .02, .15, .06, .13, .06, IRON)
    b.box(0, -.12, .45, W - .5, D - .55, .04, FRAME, .8)

def B(b, r):      # 술통 바: 가장자리가 물결치는 통나무 판을 오크통이 받친다
    r2 = [r.uniform(0, 6.28) for _ in range(4)]; N = 60
    for s, (x0, x1) in enumerate(((-W/2, -.012), (.012, W/2))):
        X = [x0 + (x1 - x0)*i/N for i in range(N+1)]; e = lambda x, k: .045*math.sin(x*1.7 + r2[k]) + .025*math.sin(x*4.3 + r2[k+1])
        P = [(x, D/2 + e(x, 0)) for x in X] + [(x, -D/2 + .06 + e(x, 2)*.5) for x in X[::-1]]; m = len(P)
        for q, zz, c, k in (((0), (H-.13, H), BOARD, (.97, 1.03)[s]), ((.028), (H-.12, H-.022), DARK, 1.1)):
            V = [(x + (0 if abs(x) < .1 else q*(1 if x > 0 else -1)*(abs(x) > W/2 - .01)), y + q*(1 if y > 0 else -1), z) for z in zz for x, y in P]
            b.add(V, [tuple(range(m))[::-1], tuple(range(m, 2*m))] + [(i, (i+1) % m, m + (i+1) % m, m + i) for i in range(m)], c, k)
    for y in (-.3, .28):  # 두 판을 잇는 나비 모양 쐐기
        b.add([(x, y + yy, z) for z in (H-.03, H+.006) for x, yy in ((-.16, -.08), (0, -.03), (.16, -.08), (.16, .08), (0, .03), (-.16, .08))], [(5,4,3,2,1,0), (6,7,8,9,10,11)] + [(i, (i+1) % 6, 6+(i+1) % 6, 6+i) for i in range(6)], DARK)
    R = lambda t: .36 + .085*math.sin(math.pi*t); z1 = H - .12
    for x in (-3.75, -1.25, 1.25, 3.75):
        for i in range(16):
            g = .012; a, c = 2*math.pi*i/16 + g, 2*math.pi*(i+1)/16 - g; b.turn(x, .04, [(R(t), z1*t) for t in (0, .2, .4, .6, .8, 1)], FRAME, r.choice([.92, 1, 1.07]), 2, a, c)
        b.turn(x, .04, [(R(t) - .012, z1*t) for t in (0, .5, 1)], DARK, .8, 16)
        for t in (.1, .28, .72, .9): b.turn(x, .04, [(R(t-.028) + .012, z1*(t-.028)), (R(t+.028) + .012, z1*(t+.028))], IRON, 1.15, 24)
    b.box(0, -.02, .3, W - .8, .34, .05, FRAME, .85)

def C(b, r):      # 돌 바: 막돌을 쌓은 받침에 두꺼운 도마 윗판
    top(b, r, 5, .13, .06); z = H - .13; rows = 3; h = (z - .02)/rows
    b.box(0, 0, 0, W - .44, D - .34, z - .01, STONE, .5, 0)
    for j in range(rows):
        hh = h
        for side in (1, -1):
            x = -W/2 + .12
            while x < W/2 - .13:
                w = min(r.uniform(.34, .62), W/2 - .12 - x)
                if W/2 - .12 - x - w < .2: w = W/2 - .12 - x
                b.box(x + w/2, side*(D/2 - .15), .01 + j*h, w - .022, .12 + r.uniform(0, .035), hh - .02, STONE, r.choice([.88, .96, 1, 1.05, 1.1]), .035); x += w
        for s in (-1, 1):
            for i in range(2): b.box(s*(W/2 - .15), (-.24, .24)[i], .01 + j*h, .12 + r.uniform(0, .03), .46, hh - .02, STONE, r.choice([.9, 1, 1.07]), .035)
    for i in range(4): b.box(-W/2 + .7 + (W - 1.4)*i/3, D/2 - .03, z - .2, .13, .2, .2, FRAME, .9, .03)

def Final(b, r):  # 확정: A를 얇게 (앞뒤 0.72m, 윗판 0.09m). 가운데 3m에는 가게 조리대(ShopCounter)가 같은 원점으로 들어온다. 윗판이 조리대의 도마를 덮는다
    y0, y1, z = .005, .725, 1.045; d = (y1 - y0)/3
    for i in range(3):
        cut = [-W/2 + .13] + [(-1.9, 1.3)[k] + (i - 1)*.8 + r.uniform(-.1, .1) for k in (0, 1)] + [W/2 - .13]
        for a, c in zip(cut, cut[1:]): b.box((a+c)/2, y0 + d*(i+.5), z, c - a - .014, d - .014, .09, BOARD, r.choice([.95, 1, 1.04]))
    b.box(0, (y0+y1)/2, z + .004, W - .16, y1 - y0 - .02, .076, DARK, 1.15, 0)      # 판자 틈 뒤의 어두운 판. 이음새가 멀리서도 끊기지 않게
    for s in (-1, 1): b.box(s*(W/2 - .065), (y0+y1)/2, z - .008, .12, y1 - y0 + .02, .106, BOARD, .88, .015)
    n = 40; w = (W - .3)/n
    for i in range(n): b.box(-W/2 + .15 + w*(i+.5), .628, .1, w - .016, .03, z - .2, FRAME, r.choice([.9, 1, 1.06]))
    b.box(0, .614, .1, W - .3, .016, z - .2, DARK, .6, 0)
    b.box(0, .64, 0, W - .24, .07, .1, DARK); b.box(0, .645, z - .1, W - .2, .07, .1, FRAME, .9)
    P = [-W/2 + .17, -3.0, -1.5, 1.5, 3.0, W/2 - .17]
    for x in P: b.box(x, .65, 0, .13, .08, z, FRAME, .82)
    b.turn(.755, .2, [(.028, -W/2 + .2), (.028, W/2 - .2)], BOARD, .85, 10, axis='x')
    for x in P: b.box(x, .715, .16, .05, .1, .05, IRON)
    for s in (-1, 1):                                    # 양 끝 막이, 조리대 양옆의 선반과 뒷다리
        for j in range(3): b.box(s*(W/2 - .15), .07 + .17*(j+.5), .1, .035, .162, z - .1, FRAME, r.choice([.92, 1]))
        for x in (1.62, W/2 - .17): b.box(s*x, .075, 0, .08, .08, z, FRAME, .85)
        for h in (.12, .58): b.box(s*(1.62 + W/2 - .17)/2, .33, h, W/2 - 1.83, .5, .035, FRAME, .95)

STYLE = dict(long=.22, short=.35, crack=.3, thick=.013, seam=None, tone=lambda c, what, kind, r: c)
def make(kind, size=4096):
    b = Bar(); r = random.Random(4); {'A': A, 'B': B, 'C': C, 'Final': Final}[kind](b, r); o = b.mesh('Prop_Bar_' + kind); me = o.data
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(50), island_margin=.0012); bpy.ops.object.mode_set(mode='OBJECT')
    me.calc_loop_triangles(); col = np.array([b.c[t.polygon_index] for t in me.loop_triangles]); co = np.array([v.co for v in me.vertices]); tri = ink.raster(me, co, 1024)[0]
    flat = np.zeros((1024, 1024, 4), np.float32); flat[..., 3] = 1; flat[tri >= 0, :3] = col[tri[tri >= 0]]; i = bpy.data.images.new('flat', 1024, 1024); i.pixels.foreach_set(flat.ravel()); i.update()
    im = ink.repaint(o, i, STYLE, 'prop', size, seed=5); print('RESULT', kind, '삼각형', len(me.loop_triangles)); return o, im
