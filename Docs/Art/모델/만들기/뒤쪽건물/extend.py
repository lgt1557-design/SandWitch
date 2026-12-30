# 가게 건물을 뒤로 5.3m 늘리고 돌바닥을 나무 바닥으로 바꾼다 (2026-12-30). Env_Shop.fbx를 읽어 같은 이름, 원점, 재질로 다시 저장한다
# 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 원래_Env_Shop.fbx 결과.fbx   (원래 파일은 git 37515b8에 있다)
# 새 그림은 없다. 바닥은 Floor_Hall의 판자 줄을, 옆벽은 창문이 없는 토막을 복사해 이어 붙인다. Unity = (-x, z, -y)
import bpy, bmesh, os, sys, random
from mathutils import Matrix
sys.dont_write_bytecode = True; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '바테이블')); from bar_export import export
src, out = map(os.path.abspath, sys.argv[sys.argv.index('--')+1:])
OLD, ADD, ROW, FIRST = 9., 5.3, .28, 1.15      # 옛 뒷벽의 가운데, 늘리는 길이, 판자 줄의 너비, 나무 바닥이 끝나던 곳 (모두 가게 안의 z)
MID = 11                                       # 조리대 뒤 바닥(Floor_Kitchen)의 줄 수. 나머지는 Floor_Back
CUT = {'Wall_Left': -1.42, 'Wall_Right': -1.42}      # 복사할 옆벽 토막이 시작하는 곳(기둥 바로 뒤)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src); O = {o.name: o for o in bpy.data.objects}
assert max(-(O['Wall_Back'].matrix_world @ v.co).y for v in O['Wall_Back'].data.vertices) < OLD+.2, '이미 늘린 파일'
def bm_of(o): b = bmesh.new(); b.from_mesh(o.data); b.transform(o.matrix_world); return b
def put(o, b): b.transform(o.matrix_world.inverted()); b.to_mesh(o.data); b.free(); o.data.update()
def islands(b):
    seen = set()
    for v0 in b.verts:
        if v0 in seen: continue
        seen.add(v0); st, L = [v0], []
        while st:
            v = st.pop(); L.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in seen: seen.add(w); st.append(w)
        yield L
z = lambda v: -v.co.y
hall = bm_of(O['Floor_Hall']); rows = {}
for L in islands(hall):
    if max(v.co.z for v in L) > 1:             # 모서리 기둥: 뒤쪽 둘만 새 뒷벽으로
        if min(map(z, L)) > OLD-.5: [setattr(v.co, 'y', v.co.y-ADD) for v in L]
    else: rows.setdefault(round((FIRST-(min(map(z, L))+max(map(z, L)))/2)/ROW-.5), []).append(L)
assert len(rows[0]) > 5 and set(range(25)) <= set(rows), sorted(rows)
rnd = random.Random(8); uv = hall.loops.layers.uv.active; last = [(0, False)]*3
def floor(name, a, n):
    b = bmesh.new(); u = b.loops.layers.uv.new('UVMap')
    for i in range(a, a+n):
        while True:                            # 가까운 줄끼리 같은 판자가 되지 않게
            k = rnd.randrange(25), rnd.random() < .5
            if all(k[0] != q[0] for q in last) and not (i < 6 and k[0] < 6): break
        last.pop(0); last.append(k); s = -1 if k[1] else 1; dy = -(ROW*(i+k[0]+1))
        for L in rows[k[0]]:
            m = {v: b.verts.new((v.co.x*s, v.co.y+dy, v.co.z)) for v in L}
            for f in {f for v in L for f in v.link_faces}:
                g = b.faces.new([m[l.vert] for l in (f.loops if s > 0 else reversed(f.loops[:]))]); g.smooth = f.smooth
                by = {m[l.vert]: l[uv].uv for l in f.loops}
                for l in g.loops: l[u].uv = by[l.vert]
    o = O[name]; o.data.materials.clear(); o.data.materials.append(O['Floor_Hall'].data.materials[0])
    for l in list(o.data.uv_layers): o.data.uv_layers.remove(l)
    put(o, b)
total = round((OLD+ADD-FIRST)/ROW); floor('Floor_Kitchen', 0, MID); floor('Floor_Back', MID, total-MID); put(O['Floor_Hall'], hall)
for n, a in CUT.items():
    w = bm_of(O[n]); c = w.copy()
    for p, no in ((a, 1), (a+ADD, -1)):        # z가 a보다 작은 쪽과 a+ADD보다 큰 쪽을 버린다
        bmesh.ops.bisect_plane(c, geom=c.verts[:]+c.edges[:]+c.faces[:], plane_co=(0, -p, 0), plane_no=(0, no, 0), clear_outer=True)
    c.transform(Matrix.Translation((0, -(OLD-a), 0))); me = bpy.data.meshes.new('t'); c.to_mesh(me); w.from_mesh(me); put(O[n], w)
b = bm_of(O['Wall_Back']); b.transform(Matrix.Translation((0, -ADD, 0))); put(O['Wall_Back'], b)
export(list(O.values()), out)
# 확인: 다시 읽어 옛 파일과 견준다
import numpy as np
def info(p):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=p); R = {}
    for o in bpy.data.objects:
        P = np.array([o.matrix_world @ v.co for v in o.data.vertices]); uvs = np.array([l.uv[:] for l in o.data.uv_layers[0].data])
        R[o.name] = (len(o.data.polygons), [m.name for m in o.data.materials], [round(float(q), 3) for q in (-P[:, 0].max(), -P[:, 0].min(), P[:, 2].min(), P[:, 2].max(), -P[:, 1].max(), -P[:, 1].min())], np.round(P, 3), np.round(uvs, 4), tuple(o.location))
    return R
x, y = info(src), info(out); assert set(x) == set(y)
for n in y: same = x[n][0] == y[n][0] and len(x[n][3]) == len(y[n][3]) and np.abs(x[n][3]-y[n][3]).max() < .002 and np.abs(x[n][4]-y[n][4]).max() < .001; print('RESULT', n, '그대로' if same else '바뀜', x[n][0], '->', y[n][0], y[n][1], 'x y z', y[n][2], y[n][5])
