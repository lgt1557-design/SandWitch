# 새 마녀 1: VARCO 원본(50만 면)의 모양을 고치고(버클, 손끝, 머리 크기) 삼각형 3만 안쪽으로 줄인다.
# 부위별로 줄이기 → 새 UV. 색은 m2에서 굽고 정리한다.
# 실행: blender -b -P m1_low.py  →  Docs/Art/모델/마녀.blend
import bpy, bmesh, time, math
from mathutils import Vector
ROOT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"
BIG = 1.17                       # BIG: 얼굴이 작아 보이지 않게 머리를 키우는 배수(사용자 확정 그림의 비율)
N_BELOW, N_BODY, N_HAND, N_HEAD = 3000, 7000, 4000, 17500
t0 = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=ROOT + r"\마녀_VARCO.glb")
hi = next(o for o in bpy.data.objects if o.type == 'MESH'); hi.name = 'Char_Witch_High'
def only(*os_):
    for s in bpy.context.selected_objects: s.select_set(False)
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[-1]
only(hi); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
bm = bmesh.new(); bm.from_mesh(hi.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
def parts(vs):                                # 이어진 조각으로 나누기
    left = set(vs); out = []
    while left:
        st = [left.pop()]; c = []
        while st:
            v = st.pop(); c.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w in left: left.discard(w); st.append(w)
        out.append(c)
    return sorted(out, key=len, reverse=True)
for c in parts(bm.verts)[1:]: bmesh.ops.delete(bm, geom=c, context='VERTS')
ss = lambda t: (lambda t: t*t*(3-2*t))(min(max(t, 0), 1))
# 1) 버클: 띠에서 떠 있는 금색 고리를 지우고(질감이 금색인 점), 같은 자리에 깨끗한 고리를 새로 만들어 붙인다
import numpy as np
img = bpy.data.images[0]; W, H = img.size; px = np.empty(W*H*4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4); uv = bm.loops.layers.uv.active
def rgb(v): u = v.link_loops[0][uv].uv; return px[int(u.y*H) % H, int(u.x*W) % W, :3]
near = [v for v in bm.verts if abs(v.co.x + .002) < .032 and .372 < v.co.z < .432 and v.co.y < -.075]
gold = {v for v in near if (lambda c: c[0] > .3 and c[1] > .45*c[0] and c[2] < .5*c[1])(rgb(v))}
gu = max(gold, key=lambda v: rgb(v)[1]).link_loops[0][uv].uv.copy()       # 새 고리가 쓸 금색 자리
for _ in range(6): gold |= {w for v in gold for e in v.link_edges for w in (e.other_vert(v),)}
flat = [v.co.y for v in near if v not in gold and .393 < v.co.z < .41 and abs(v.co.x + .002) < .008]
band = float(np.median(flat)); print('LOG gold', len(gold), 'band', round(band, 4))
bmesh.ops.delete(bm, geom=list(gold), context='VERTS')
while True:                                   # 구멍 테두리가 한 줄로 이어지게 뾰족하게 남은 점을 치운다
    for c in parts(bm.verts)[1:]: bmesh.ops.delete(bm, geom=c, context='VERTS')
    bad = [v for v in bm.verts if sum(e.is_boundary for e in v.link_edges) > 2 or (v.is_boundary and len(v.link_faces) == 1) or not v.link_faces]
    if not bad: break
    bmesh.ops.delete(bm, geom=bad, context='VERTS')
r = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0); r = bmesh.ops.triangulate(bm, faces=r['faces']); print('LOG filled', len(r['faces']))
for c in parts(bm.verts)[1:]: bmesh.ops.delete(bm, geom=c, context='VERTS')
from mathutils import Matrix
def ring(b, n1, n2, M, luv=None):             # 고리(토러스)
    vs = [[b.verts.new(M @ Vector(((.0165 + .0046*math.cos(q))*math.cos(p), .0046*math.sin(q), (.0165 + .0046*math.cos(q))*math.sin(p)))) for q in (2*math.pi*j/n2 for j in range(n2))] for p in (2*math.pi*i/n1 for i in range(n1))]
    for i in range(n1):
        for j in range(n2):
            f = b.faces.new((vs[i][j], vs[i][(j+1) % n2], vs[(i+1) % n1][(j+1) % n2], vs[(i+1) % n1][j])); f.smooth = True
            if luv:
                for l in f.loops: l[luv].uv = gu
    b.normal_update()
RING = Matrix.Translation((-.0015, band - .0015, .4015)) @ Matrix.Rotation(math.radians(-13), 4, 'X')
# 2) 손끝: 뾰족한 끝을 겉면 방향으로 부풀려 둥글게
bm.normal_update()
for sx in (-1, 1):
    thumb = [c for c in parts([v for v in bm.verts if v.co.x * sx > .385]) if max(v.co.x * sx for v in c) < .415]
    fing = [c for c in thumb + parts([v for v in bm.verts if v.co.x * sx > .421]) if len(c) > 40]   # 네 손가락은 갈라진 곳보다 바깥에서 자른다
    print('LOG fingers', sx, [(len(c), round(max(v.co.x * sx for v in c), 3)) for c in fing])
    for c in fing:
        tip = max(v.co.x * sx for v in c); mv = [(v, v.normal * .0021 * ss(1 - (tip - v.co.x * sx) / .020)) for v in c]
        for v, d in mv: v.co += d; v.co.x -= sx * .0035 * ss(1 - (tip - v.co.x * sx) / .010)
# 3) 머리 키우기: 턱 아래를 중심으로, 어깨 쪽은 그대로
P = Vector((0, 0, .225)); ring(bm, 64, 16, RING, uv)
for v in bm.verts:
    c = v.co; t = ss((c.z - .195) / .05)
    if abs(c.x) > .2 and c.z < .24: t = 0
    v.co = c.lerp(P + (c - P) * BIG, t); v.co.z += .497     # 발바닥을 0으로
bm.to_mesh(hi.data); bm.free(); hi.data.update()
me = hi.data.copy(); lo = bpy.data.objects.new('Char_Witch', me); bpy.context.scene.collection.objects.link(lo)
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
only(lo)
# 할머니와 달리 원본이 한 겹으로 깨끗해서 복셀로 다시 감싸지 않는다 (감싸면 손가락 틈이 메워진다)
bm = bmesh.new(); bm.from_mesh(me)
for c in parts(bm.verts)[1:]: bmesh.ops.delete(bm, geom=c, context='VERTS')      # 고리는 줄이지 않고 따로 낮은 면으로 넣는다
bm.to_mesh(me); print('LOG open edges', sum(e.is_boundary for e in bm.edges), 'nonmanifold', sum(not e.is_manifold for e in bm.edges), 'parts', len(parts(bm.verts))); bm.free()
def count(fn): return sum(len(p.vertices) - 2 for p in lo.data.polygons if fn(p.center))
def part(fn, target, again=5):
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
    n = count(fn); 
    for p in lo.data.polygons: p.select = fn(p.center)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.decimate(ratio=min(1, target / max(n, 1))); bpy.ops.object.mode_set(mode='OBJECT')
    if count(fn) > target * 1.03 and again: part(fn, target, again - 1)
below = lambda c: c.z < .52
hand = lambda c: abs(c.x) > .33 and c.z > .52
head = lambda c: c.z >= .70 and not hand(c) and abs(c.x) < .22
body = lambda c: c.z >= .52 and not hand(c) and not head(c)
for f, n in ((below, N_BELOW), (body, N_BODY), (hand, N_HAND), (head, N_HEAD)): part(f, n)
bpy.ops.object.shade_smooth(); print('LOG low', tris(lo), {k: count(f) for k, f in (('below', below), ('body', body), ('hand', hand), ('head', head))})
bm = bmesh.new(); bm.from_mesh(lo.data); ring(bm, 24, 8, Matrix.Translation(P + Vector((0, 0, .497))) @ Matrix.Scale(BIG, 4) @ Matrix.Translation(-P) @ RING); bm.to_mesh(lo.data); bm.free()
# 명암 경계가 원본처럼 매끈하도록 겉면 방향(노멀)을 원본에서 가져온다
d = lo.modifiers.new('n', 'DATA_TRANSFER'); d.object = hi; d.use_loop_data = True; d.data_types_loops = {'CUSTOM_NORMAL'}; d.loop_mapping = 'POLYINTERP_NEAREST'; bpy.ops.object.modifier_apply(modifier='n')
lo.data.uv_layers.new(name='UV')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.002); bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=r"C:\Users\user\AppData\Local\Temp\claude\s\292480830081\scratchpad\witch_m1.blend", compress=True)
print('LOG sec', round(time.time() - t0))
