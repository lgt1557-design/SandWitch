# 탁자 천의 모양과 무늬 후보. 모양은 하나이고, 무늬는 천을 납작하게 펼친 그림 한 장이다. 그림만 바꾸면 무늬가 바뀐다
# 탁자는 1.6 x 0.7, 윗면 0.75. 천은 윗면 0.763에 얹고 사방으로 DROP만큼 늘어진다. 접시의 자리(0.77)보다 낮아서 음식의 높이는 고치지 않는다
# 1m가 게임 화면에서 100픽셀쯤이다. 그래서 무늬의 한 조각은 0.07m보다 작게 그리지 않는다
import bpy, bmesh, math
import numpy as np
TOP, DROP, HX, HZ = .763, .19, .81, .36                 # 윗면, 늘어지는 길이, 윗면의 반 (탁자보다 1cm 크다)
UX, UY = HX+DROP, HZ+DROP                               # 펼친 천의 반
SIZE = (1024, 512); INK = '1C130E'
hexa = lambda h: np.array([int(h[k:k+2], 16) for k in (0, 2, 4)])/255
def waves(t, L): n = max(2, round(L/.27)); return math.cos(math.pi*2*n*t)      # 옆면의 주름. t는 옆면을 따라 0~1
def mesh(name='Cloth'):
    bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap'); E = []
    for (ax, ay), (bx, by) in zip(((-HX, -HZ), (HX, -HZ), (HX, HZ), (-HX, HZ)), ((HX, -HZ), (HX, HZ), (-HX, HZ), (-HX, -HZ))):
        L = math.hypot(bx-ax, by-ay); n = 24 if L > 1 else 12; nx, ny = (by-ay)/L, -(bx-ax)/L; row = []
        for i in range(n):
            t = i/n; x, y = ax+(bx-ax)*t, ay+(by-ay)*t; row.append((x, y, nx, ny, t, L))
        E.append((row, (bx, by, nx, ny, 1., L)))
    top, faces = {}, []
    def up(x, y): k = (round(x, 4), round(y, 4)); top[k] = top.get(k) or bm.verts.new((x, y, TOP)); return top[k]
    ring = [up(r[0], r[1]) for row, _ in E for r in row]; f = bm.faces.new(ring); f.smooth = False
    for l in f.loops: l[uv].uv = ((l.vert.co.x/UX+1)/2, (l.vert.co.y/UY+1)/2)
    low = {}
    def down(p, k, corner):      # k: 0 모서리 바로 아래, 1 끝단. 모퉁이는 두 옆면이 함께 쓴다
        x, y, nx, ny, t, L = p; d = (.35, 1)[k]; out = .012+(.03+.018*waves(t, L))*d; z = TOP-DROP*d
        if corner: s = .7*out; q = (math.copysign(HX+s, x), math.copysign(HZ+s, y), z)
        else: q = (x+nx*out, y+ny*out, z)
        key = tuple(round(v, 4) for v in q); low[key] = low.get(key) or bm.verts.new(q); return low[key], ((x+nx*DROP*d)/UX, (y+ny*DROP*d)/UY)
    for row, last in E:
        P = row+[last]; n = len(row)
        for i in range(n):
            a, b = P[i], P[i+1]; A = [(up(a[0], a[1]), (a[0]/UX, a[1]/UY))]+[down(a, k, i == 0) for k in (0, 1)]; B = [(up(b[0], b[1]), (b[0]/UX, b[1]/UY))]+[down(b, k, i == n-1) for k in (0, 1)]
            for k in (0, 1):
                q = [A[k], A[k+1], B[k+1], B[k]]; f = bm.faces.new([v for v, _ in q]); f.smooth = True
                for l, (_, c) in zip(f.loops, q): l[uv].uv = ((c[0]+1)/2, (c[1]+1)/2)
    outer = list(bm.faces); bmesh.ops.recalc_face_normals(bm, faces=outer)
    if outer[0].normal.z < 0: bmesh.ops.reverse_faces(bm, faces=outer)
    # 안쪽 겹. 닫힌 모양이어야 게임의 외곽선이 끝단에도 그려진다
    bm.normal_update(); got = bmesh.ops.duplicate(bm, geom=outer+list({v for f in outer for v in f.verts})+list({e for f in outer for e in f.edges})); twin = got['vert_map']; inner = [f for f in got['geom'] if isinstance(f, bmesh.types.BMFace)]
    rim = [e for f in outer for e in f.edges if len(e.link_faces) == 1]; loose = [(twin[e.verts[0]], twin[e.verts[1]], e) for e in rim]
    for v in {v for f in inner for v in f.verts}: d = math.hypot(v.co.x, v.co.y); v.co.x *= 1-.008/d; v.co.y *= 1-.008/d; v.co.z -= .005 if v.co.z > TOP-.01 else 0
    bmesh.ops.reverse_faces(bm, faces=inner)
    for a, b, e in loose:
        l0 = e.link_loops[0]; c0, c1 = l0[uv].uv.copy(), l0.link_loop_next[uv].uv.copy(); v0, v1 = l0.vert, l0.link_loop_next.vert; f = bm.faces.new((v1, v0, twin[v0], twin[v1])); f.smooth = True
        for l, c in zip(f.loops, (c1, c0, c0, c1)): l[uv].uv = c
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
# ---------- 무늬 ----------
class Paper:      # 미터로 그린다. 두 배로 그려 줄인다
    def __init__(s, base):
        s.w, s.h = SIZE[0]*2, SIZE[1]*2; s.X, s.Y = np.meshgrid(((np.arange(s.w)+.5)/s.w*2-1)*UX, ((np.arange(s.h)+.5)/s.h*2-1)*UY); s.a = np.empty((s.h, s.w, 3)); s.a[:] = hexa(base)
        s.edge = np.minimum(UX-abs(s.X), UY-abs(s.Y))      # 끝단까지의 거리
    def fill(s, m, c): s.a[m] = hexa(c)
    def hem(s, a, b, c): s.fill((s.edge >= a) & (s.edge < b), c)
    def ink(s, m, w=.006):      # m의 둘레에 펜 선
        px = max(1, round(w/(2*UX/s.w))); g = m.copy()
        for _ in range(px): g = g | np.roll(g, 1, 0) | np.roll(g, -1, 0) | np.roll(g, 1, 1) | np.roll(g, -1, 1)
        s.fill(g & ~m, INK)
    def blob(s, x, y, a, b, turn, c, line=True):
        q = math.radians(turn); u, v = (s.X-x)*math.cos(q)+(s.Y-y)*math.sin(q), -(s.X-x)*math.sin(q)+(s.Y-y)*math.cos(q); m = (u/a)**2+(v/b)**2 < 1
        if line: s.ink(m)
        s.fill(m, c)
    def flower(s, x, y, r, c, heart, turn=0, n=5, line=True):
        P = [(x+.56*r*math.cos(q), y+.56*r*math.sin(q)) for q in [math.radians(turn+360*i/n) for i in range(n)]]; m = np.zeros(s.X.shape, bool)
        for px, py in P: m |= (s.X-px)**2+(s.Y-py)**2 < (.46*r)**2
        if line: s.ink(m)
        s.fill(m, c); s.blob(x, y, .3*r, .3*r, 0, heart, False)
    def leaf(s, x, y, r, turn, c, line=True): s.blob(x+r*math.cos(math.radians(turn)), y+r*math.sin(math.radians(turn)), r, r*.42, turn, c, line)
    def image(s, name):
        s.folds(); a = s.a.reshape(SIZE[1], 2, SIZE[0], 2, 3).mean((1, 3)); i = bpy.data.images.new(name, *SIZE, alpha=False); i.pixels.foreach_set(np.dstack([a, np.ones(a.shape[:2])]).astype(np.float32).ravel()); i.update(); return i
    def folds(s):      # 접힌 곳에만 짧은 주름 선 (아트 가이드 1.1절의 천)
        for x, l in ((-.62, .13), (-.21, .09), (.33, .12), (.68, .08)):
            for y in (-1, 1): d = UY-abs(s.Y); m = (s.Y*y > 0) & (d > .02) & (d < .02+l) & (abs(s.X-x*y-.05*d) < .0045*np.sin(np.clip((d-.02)/l, 0, 1)*math.pi)); s.fill(m, INK)
W_, WARM = 'E6DDC8', 'D9CDB2'
def plain_A(name):      # 하늘색 바탕에 흰 띠
    p = Paper('A9C3CE'); p.hem(0, .04, W_); p.hem(.235, .285, W_); return p.image(name)
def plain_B(name):      # 크림색 바탕에 붉은 줄 둘
    p = Paper(WARM); p.hem(.03, .06, 'B5533F'); p.hem(.225, .255, 'B5533F'); p.hem(.28, .295, 'B5533F'); return p.image(name)
def plain_C(name):      # 연두 체크
    p = Paper(W_); s = .1; a, b = (np.floor((p.X+s/2)/s) % 2 == 0), (np.floor((p.Y+s/2)/s) % 2 == 0); p.fill(a ^ b, 'C9D2B0'); p.fill(a & b, 'A9BA86'); return p.image(name)
RED, PINK, GOLD, GRN = 'C75A4C', 'D98F92', 'E0B44E', '7F9C62'
def edge_spots(n, m, d):      # 끝단을 따라 고르게
    x, y = UX-d, UY-d; return [(-x+2*x*i/n, q, 90 if q > 0 else -90) for q in (-y, y) for i in range(n+1)]+[(q, -y+2*y*i/m, 0 if q > 0 else 180) for q in (-x, x) for i in range(1, m)]
def flower_A(name):      # 가장자리에만 꽃. 접시가 놓이는 가운데는 비운다
    p = Paper('E3D6BF'); p.hem(0, .03, RED)
    for i, (x, y, t) in enumerate(edge_spots(9, 4, DROP+.075)): p.leaf(x, y, .055, t+90, GRN); p.leaf(x, y, .055, t-90, GRN); p.flower(x, y, .075 if i % 2 else .062, (RED, PINK)[i % 2], GOLD, 20*i)
    return p.image(name)
def flower_B(name):      # 하늘색 바탕에 흰 꽃을 띄엄띄엄
    p = Paper('A9C3CE'); p.hem(0, .03, W_); g = .21
    for j in range(-3, 4):
        for i in range(-6, 7):
            x, y = (i+(j % 2)*.5)*g, j*g*.86
            if abs(x) < UX-.03 and abs(y) < UY-.03: p.flower(x, y, .06, W_, GOLD, 31*i+17*j)
    return p.image(name)
def flower_C(name):      # 네 모퉁이에 꽃다발
    p = Paper('E3D6BF'); p.hem(.03, .055, GRN)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx*(HX-.13), sy*(HZ-.09)
            for t in (0, 60, 120, 180, 240, 300): p.leaf(x+.05*math.cos(math.radians(t)), y+.05*math.sin(math.radians(t)), .07, t+15, GRN)
            p.flower(x, y, .105, RED, GOLD, 10); p.flower(x-sx*.15, y+sy*.02, .07, PINK, GOLD, 40); p.flower(x+sx*.02, y+sy*.15, .07, PINK, GOLD, 70)
    return p.image(name)
PICK = {'천': {'A': (plain_A, 'A 하늘색에 흰 띠'), 'B': (plain_B, 'B 크림색에 붉은 줄'), 'C': (plain_C, 'C 연두 체크')}, '꽃': {'A': (flower_A, 'A 가장자리에만 꽃'), 'B': (flower_B, 'B 흩어진 흰 꽃'), 'C': (flower_C, 'C 모퉁이 꽃다발')}}
