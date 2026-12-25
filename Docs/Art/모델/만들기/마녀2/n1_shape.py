# 새 마녀(다시) 1: VARCO 원본의 모양은 그대로 두고, 얼굴 둘레만 부드럽게 좁힌 뒤 색 구역을 모서리(골)를 따라 나눈다.
# 실행: blender -b -P n1_shape.py -- <임시 폴더>  →  <임시 폴더>/n1.blend (원본 Char_Witch_High, 점마다 구역 'cls')
import bpy, bmesh, sys, time, heapq, numpy as np
from mathutils import Vector
OUT = sys.argv[-1]; ROOT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"; t0 = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=ROOT + r"\마녀_VARCO.glb")
hi = next(o for o in bpy.data.objects if o.type == 'MESH'); hi.name = 'Char_Witch_High'; bpy.context.view_layer.objects.active = hi; hi.select_set(True)
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bm = bmesh.new(); bm.from_mesh(hi.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
left = set(bm.verts); cs = []
while left:
    st = [left.pop()]; c = []
    while st:
        v = st.pop(); c.append(v)
        for e in v.link_edges:
            w = e.other_vert(v)
            if w in left: left.discard(w); st.append(w)
    cs.append(c)
cs.sort(key=len, reverse=True); print('LOG parts', [len(c) for c in cs[:8]])
for c in cs[1:]: bmesh.ops.delete(bm, geom=c, context='VERTS')
bm.normal_update(); bm.verts.index_update(); bm.verts.ensure_lookup_table(); n = len(bm.verts)
img = bpy.data.images[0]; Wd, Hd = img.size; px = np.empty(Wd*Hd*4, np.float32); img.pixels.foreach_get(px); px = px.reshape(Hd, Wd, 4)[..., :3]; uv = bm.loops.layers.uv.active
P = np.array([v.co[:] for v in bm.verts]); N = np.array([v.normal[:] for v in bm.verts])
U = np.array([sum((l[uv].uv for l in v.link_loops[:1]), Vector((0, 0)))[:] for v in bm.verts]); c = px[(U[:, 1]*Hd).astype(int) % Hd, (U[:, 0]*Wd).astype(int) % Wd]
E = np.array([(e.verts[0].index, e.verts[1].index) for e in bm.edges]); ang = np.array([e.calc_face_angle_signed(0) for e in bm.edges]); ln = np.array([e.calc_length() for e in bm.edges])
x, y, z = P.T; r, g, b = c.T; mx, mn = c.max(1), c.min(1); sat = (mx - mn)/np.maximum(mx, .02); hue = (g - b)/np.maximum(mx - mn, .02)
BLACK, HAIR, SKIN, RED, CREAM, GOLD = range(6)
K = np.full(n, SKIN); K[(sat > .30) & (hue > .60)] = HAIR; K[(sat < .30) & (hue > .60)] = CREAM; K[(sat > .55) & (hue < .35)] = RED; K[mx < .36] = BLACK; K[(mx < .62) & (sat < .3)] = BLACK
np.savez(OUT + '/n1.npz', P=P, N=N, c=c, E=E, ang=ang, ln=ln, K=K); print('LOG', n, 'edge', np.median(ln), 'ang pct', np.percentile(ang, [1, 5, 50, 95, 99]).round(2), np.bincount(K), round(time.time() - t0))
bm.to_mesh(hi.data); bm.free(); hi.data.update()
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/n1_raw.blend')
