# 가게의 나가는 곳: 문 자리에서 끊긴 낮은 앞 테두리, 밖으로 나온 바닥, 붉은 깔개. (2026-12-30 사용자 확정, 시안/가게문)
# 저장소 맨 위에서: blender -b --factory-startup -P 이파일   →  Prop_ShopEntry.fbx, T_Shop_Rug_Color.png
# 좌표는 Env_Shop과 같다 (Unity = (-x, z, -y)). 테두리와 바닥은 Env_Shop의 앞벽 아랫보와 홀 바닥을 잘라 쓰므로 재질과 그림도 그대로 쓴다.
import bpy, bmesh, os
import numpy as np
from mathutils import Vector, Matrix
S = os.path.abspath('Assets/_Project/Art/Env/Shop') + '/'
DOORS, HALF = (-5.7, 5.7), .75       # 문 가운데, 문 너비의 반
WALL, STEP_END = 6.15, 7.0           # 앞 테두리의 바깥 면, 밖으로 나온 바닥의 끝
HEIGHT, END_HEIGHT = .35, .14        # 앞 테두리와 끝 테두리의 높이
RUG_HALF, RUG_FROM, RUG_TO, RUG_TOP = .62, 3.4, 6.94, .032   # 깔개. 발밑 자국(0.05)보다 낮아야 한다

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=S + 'Env_Shop.fbx')
src = {o.name: o for o in bpy.data.objects}

def world_bm(name):
    bm = bmesh.new(); bm.from_mesh(src[name].data); bm.transform(src[name].matrix_world); return bm

def islands(bm):
    seen = set()
    for f0 in bm.faces:
        if f0 in seen: continue
        seen.add(f0); st, isl = [f0], []
        while st:
            f = st.pop(); isl.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen: seen.add(g); st.append(g)
        yield isl

def cut(bm, co, no, cap):
    uv = bm.loops.layers.uv.active
    r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no, clear_outer=True)
    if not cap: return
    edges = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
    for f in bmesh.ops.holes_fill(bm, edges=edges)['faces']:       # 자른 끝을 막고, 옆면의 나무색 한 점으로 칠한다
        at = next(l[uv].uv.copy() for e in f.edges for g in e.link_faces if g is not f for l in g.loops)
        f.smooth = False
        for l in f.loops: l[uv].uv = at

def sill(x0, x1, height, depth=1.):    # 앞벽의 맨 아래 보에서 한 토막
    bm = world_bm('Wall_Front')
    keep = [i for i in islands(bm) if max(v.co.z for f in i for v in f.verts) < .3 and max(v.co.x for f in i for v in f.verts) > 7.9 and min(v.co.x for f in i for v in f.verts) < -7.9]
    assert len(keep) == 1, len(keep)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in set(keep[0])], context='FACES')
    if x0 > -8: cut(bm, (x0, 0, 0), (-1, 0, 0), True)
    if x1 < 8: cut(bm, (x1, 0, 0), (1, 0, 0), True)
    top = max(v.co.z for v in bm.verts)
    for v in bm.verts: v.co.z *= height / top; v.co.y = 6 + (v.co.y - 6) * depth
    return bm

def add(bm, dst, m=Matrix()):
    bm.transform(m); me = bpy.data.meshes.new('t'); bm.to_mesh(me); bm.free(); dst.from_mesh(me)

def finish(name, bm, mat):
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    me.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat)); return o

border, floor, rug = bmesh.new(), bmesh.new(), bmesh.new()
for b in (border, floor, rug): b.loops.layers.uv.new('UVMap')
for me in [o.data for o in src.values()]: me.uv_layers[0].name = 'UVMap'
x = -8.
for d in (*DOORS, None):
    add(sill(x, 8. if d is None else d - HALF, HEIGHT), border)
    if d is None: break
    x = d + HALF
    for side in (-1, 1):               # 밖으로 나온 바닥의 옆 테두리: 보를 돌려 세운다
        long = STEP_END - WALL
        add(sill(-long / 2, long / 2, HEIGHT), border, Matrix.Translation((d + side * (HALF + .15), WALL + long / 2, 0)) @ Matrix.Rotation(np.pi / 2, 4, 'Z') @ Matrix.Translation((0, -6, 0)))
    add(sill(-HALF - .3, HALF + .3, END_HEIGHT, .4), border, Matrix.Translation((d, STEP_END + .06 - 6, 0)))
    f = world_bm('Floor_Hall')         # 홀 바닥의 문 앞 조각을 밖으로 옮긴다
    for co, no in (((d - HALF, 0, 0), (-1, 0, 0)), ((d + HALF, 0, 0), (1, 0, 0)), ((0, 4.96, 0), (0, -1, 0)), ((0, 6., 0), (0, 1, 0))): cut(f, co, no, False)
    add(f, floor, Matrix.Translation((0, 1., -.002)))
    uv = rug.loops.layers.uv.active
    b = bmesh.new(); u2 = b.loops.layers.uv.new('UVMap')
    v = [b.verts.new((d + a * RUG_HALF, y, z)) for z in (.0, RUG_TOP) for y in (RUG_FROM, RUG_TO) for a in (-1, 1)]
    for q in ((4, 5, 7, 6), (0, 1, 5, 4), (3, 2, 6, 7), (2, 0, 4, 6), (1, 3, 7, 5)):
        g = b.faces.new([v[i] for i in q])
        for l in g.loops: l[u2].uv = ((l.vert.co.x - d) / RUG_HALF / 2 + .5, (l.vert.co.y - RUG_FROM) / (RUG_TO - RUG_FROM)) if q[0] == 4 else (.004, .5)
    b.normal_update(); add(b, rug)

# 깔개 그림: 붉은 바탕, 짙은 테, 크림색 줄, 펜으로 그은 짧은 결 (1.1절 그림체)
W, H, L = 512, 1024, RUG_TO - RUG_FROM
ys, xs = np.mgrid[0:H, 0:W]; mx = (xs + .5) / W * RUG_HALF * 2; my = (ys + .5) / H * L
edge = np.minimum(np.minimum(mx, RUG_HALF * 2 - mx), np.minimum(my, L - my)) + .004 * np.sin(my * 9 + mx * 7)
hexc = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
img = np.empty((H, W, 3)); img[:] = hexc('a34a3f')
img[edge < .17] = hexc('7d332d'); img[(edge > .115) & (edge < .15)] = hexc('e2c08c')
ink = hexc('1d1410'); rnd = np.random.default_rng(7)
for at, w in ((0, .016), (.115, .004), (.15, .004), (.17, .006)): img[np.abs(edge - at) < w] = ink
for _ in range(70):                     # 굵기가 변하는 짧은 펜 선
    cx, cy, ln = rnd.uniform(.24, RUG_HALF * 2 - .24), rnd.uniform(.24, L - .24), rnd.uniform(.05, .16)
    t = np.clip((mx - cx) / ln, -1, 1); on = (np.abs(mx - cx) < ln) & (np.abs(my - cy - .004 * np.sin(t * 3)) < .0045 * (1 - t * t))
    img[on] = img[on] * .35 + ink * .65 if rnd.random() < .35 else hexc('8c3c34')
im = bpy.data.images.new('T_Shop_Rug_Color', W, H, alpha=False)
im.pixels.foreach_set(np.concatenate([img, np.ones((H, W, 1))], 2).astype(np.float32).ravel()); im.filepath_raw = S + 'T_Shop_Rug_Color.png'; im.file_format = 'PNG'; im.save()

out = [finish('Entry_Border', border, 'M_Shop_Wall_Front'), finish('Entry_Floor', floor, 'M_Shop_Floor_Hall'), finish('Entry_Rug', rug, 'M_Shop_Rug')]
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in out]; bpy.context.view_layer.objects.active = out[0]
bpy.ops.export_scene.fbx(filepath=S + 'Prop_ShopEntry.fbx', use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
print('RESULT', [(o.name, len(o.data.polygons), [m.name for m in o.data.materials]) for o in out])
