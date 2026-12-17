# Unity에 넣을 가벼운 사본을 만든다: 면 줄이기 -> 안 보이는 면 지우기 -> 질감을 그림으로 굽기 -> 부품끼리 합치기 -> FBX
# 원본 .blend는 읽기만 한다.
# 실행: blender -b --factory-startup -P lowpoly.py -- 원본.blend 이름 결과폴더 [그림크기]
import bpy, sys, re, math, random, os, json
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
src, name, out = sys.argv[sys.argv.index('--')+1:][:3]
FINAL = int(sys.argv[sys.argv.index('--')+4]) if len(sys.argv) > sys.argv.index('--')+4 else 2048
SIZE = 4096   # 얇은 면도 칠해지도록 늘 크게 굽고, 저장할 때 FINAL로 줄인다
os.makedirs(out, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene; sc.frame_set(1)
base = lambda o: re.sub(r'\.\d+$', '', o.name)
STAGE = ('Ground',)
def tris(os_):
    n = 0; dg = bpy.context.evaluated_depsgraph_get()
    for o in os_:
        m = o.evaluated_get(dg).to_mesh(); m.calc_loop_triangles(); n += len(m.loop_triangles)
    return n

# 1. 모형이 아닌 것(화덕·조리대 위의 네모 샌드위치)을 지우고 동작을 떼어 낸다
for o in list(sc.objects):
    if base(o) in ('SandwichProp', 'Sandwich', 'BreadSlice', 'HamSlice', 'CheeseSlice'): bpy.data.objects.remove(o)
for o in sc.objects: o.animation_data_clear()
for o in sc.objects:
    if base(o) == 'Flame': o.scale = (1, 1, 1)
bpy.context.view_layer.update()
meshes = [o for o in sc.objects if o.type == 'MESH' and base(o) not in STAGE]
before = tris(meshes)

# 2. 면 줄이기. 둥근 모서리는 한 단계만 남기고, 음식과 손잡이는 비율로 줄인다
RATIO = {'LidKnob': .35, 'InkPot': .45, 'QuillVane': .5, 'QuillShaft': .4, 'QuillNib': .5, 'InkLiquid': .4, 'Drum': .5, 'LogFace': .6,
         'Mayo': .55, 'BBQ': .55, 'SweetChilli': .55, 'Lettuce': .7, 'Pepper': .6}
for k in ('Ham', 'Turkey', 'Pepperoni', 'Salami', 'Tomato', 'Cucumber', 'Pickle'): RATIO[k] = .75; RATIO[k+'Rim'] = .75
for o in meshes:
    for m in o.modifiers:
        if m.type == 'BEVEL': m.segments = 1
        if m.type == 'SUBSURF': m.levels = m.render_levels = 0
    if base(o) in RATIO:
        d = o.modifiers.new('Less', 'DECIMATE'); d.ratio = RATIO[base(o)]
dg = bpy.context.evaluated_depsgraph_get()
done = []
for o in meshes:
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); done.append((o, me))
for o, me in done: o.modifiers.clear(); o.data = me
bpy.context.view_layer.update()

# 3. 밖에서 절대 안 보이는 면을 지운다. 움직이는 부품(뚜껑, 철판, 불꽃)은 남을 가리지 않는 것으로 친다
def group(o):
    p = o
    while p:
        m = re.match(r'(Bin|Lid)_', p.name)
        if m: return p.name
        p = p.parent
    b = base(o)
    return b if b in ('Slat', 'Flame', 'MenuBoard') else 'Body'
moving = {o: group(o) for o in meshes}
def soup(os_):
    vs, fs = [], []
    for o in os_:
        k = len(vs); vs += [o.matrix_world @ v.co for v in o.data.vertices]; fs += [[k+i for i in p.vertices] for p in o.data.polygons]
    return BVHTree.FromPolygons(vs, fs)
solid = soup([o for o in meshes if not moving[o].startswith('Lid') and moving[o] not in ('Slat', 'Flame')])
random.seed(1); DIRS = []
while len(DIRS) < 120:
    v = Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized()
    if v.z > -.05: DIRS.append(v)
import bmesh
for o in meshes:
    if moving[o] in ('Slat', 'MenuBoard', 'Flame'): continue
    mw = o.matrix_world; nm = mw.to_3x3().inverted().transposed(); kill = []
    for p in o.data.polygons:
        n = (nm @ p.normal).normalized(); c = mw @ p.center
        pts = [c] + [c.lerp(mw @ o.data.vertices[i].co, .9) for i in p.vertices]
        if moving[o].startswith('Lid'): keep = n.z > -.5
        else: keep = any(d.dot(n) > .02 and solid.ray_cast(q + n*.0008, d, 30)[0] is None for d in DIRS for q in pts)
        if not keep: kill.append(p.index)
    if kill:
        if len(kill) == len(o.data.polygons): continue
        # 법선(부드러운 모서리)을 지키려고 면을 지우기 전의 값을 옮겨 놓는다
        cn = [tuple(l.vector) for l in o.data.corner_normals]; a = o.data.attributes.new('cn', 'FLOAT_VECTOR', 'CORNER')
        for i, v in enumerate(cn): a.data[i].vector = v
        bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.faces[i] for i in kill], context='FACES'); bm.to_mesh(o.data); bm.free()
        a = o.data.attributes['cn']; o.data.normals_split_custom_set([tuple(d.vector) for d in a.data]); o.data.attributes.remove(o.data.attributes['cn'])
after = tris(meshes)

# 4. 새 UV 한 장에 모두 펼친다 (메뉴판 그림은 원래 그림을 그대로 쓴다)
baked = [o for o in meshes if moving[o] != 'MenuBoard']; boards = [o for o in meshes if moving[o] == 'MenuBoard']
def only(os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]
for o in baked:
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap')
only(baked); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0, area_weight=0)
bpy.ops.object.mode_set(mode='OBJECT')
for o in baked:   # 화면에서 크게 보이는 재료와 통은 그림을 더 넓게 쓴다
    k = 2.2 if moving[o].startswith('Bin') and base(o) != 'Tray' else 1.4 if moving[o].startswith(('Bin', 'Lid')) else 1.0
    k *= abs(o.matrix_world.to_3x3().determinant()) ** (1/3)   # 펼치기는 줄이기 전 크기로 되므로, 씨앗처럼 줄여 쓴 부품을 실제 크기로 맞춘다
    if k != 1:
        for l in o.data.uv_layers[0].data: l.uv *= k
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0012)
bpy.ops.object.mode_set(mode='OBJECT')

# 5. 굽기
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'
pr = bpy.context.preferences.addons['cycles'].preferences
for kind in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):   # 그래픽카드가 있으면 쓴다
    try: pr.compute_device_type = kind; pr.get_devices()
    except TypeError: continue
    gpu = [d for d in pr.devices if d.type == kind]
    if gpu:
        for d in pr.devices: d.use = d.type == kind
        sc.cycles.device = 'GPU'; print('GPU', kind); break
sc.render.bake.use_selected_to_active = False; sc.render.bake.margin_type = 'EXTEND'; sc.render.bake.margin = 6
mats = {s.material for o in baked for s in o.material_slots if s.material}
def target(img):
    for m in mats:
        n = m.node_tree.nodes.get('BakeTarget') or m.node_tree.nodes.new('ShaderNodeTexImage'); n.name = 'BakeTarget'; n.image = img; m.node_tree.nodes.active = n
def image(n, data=False):
    i = bpy.data.images.new(f'{name}_{n}', SIZE, SIZE, alpha=True, float_buffer=False); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; i.pixels.foreach_set(np.zeros(SIZE*SIZE*4, np.float32)); return i
for m in mats:
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Metallic'].default_value = 0
    if m.name.startswith(('Fire', 'Ember')): b.inputs['Emission Strength'].default_value = 1
    if m.name == 'Ember': b.inputs['Emission Color'].default_value = (.9, .48, .04, 1)
# 부품마다 다른 무늬는 물체 좌표와 물체별 난수로 만들어져 있다. 그 값을 점에 적어 두고, 합친 사본으로 한 번에 굽는다(부품마다 구우면 수십 분)
import numpy as np
for m in mats:
    nt = m.node_tree
    def attr(n):
        a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_type = 'GEOMETRY'; a.attribute_name = n; return a
    for n in list(nt.nodes):
        if n.type == 'ATTRIBUTE' and n.attribute_type == 'OBJECT': n.attribute_type = 'GEOMETRY'; n.attribute_name = 'b_' + n.attribute_name
        swap = {'TEX_COORD': (('Object', 'b_oc', 'Vector'), ('Generated', 'b_gen', 'Vector')), 'OBJECT_INFO': (('Random', 'b_rnd', 'Fac'),)}.get(n.type, ())
        for so, an, kind in swap:
            links = list(n.outputs[so].links)
            if links:
                t = attr(an)
                for l in links: nt.links.new(t.outputs[kind], l.to_socket)
def joined(os_):
    cp = []
    for o in os_:
        c = o.copy(); c.data = o.data.copy(); sc.collection.objects.link(c); c.parent = None; c.matrix_world = o.matrix_world; me = c.data; n = len(me.vertices)
        co = np.empty(n*3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
        lo, hi = co.min(0), co.max(0)
        for an, v in (('b_oc', co), ('b_gen', (co-lo)/np.maximum(hi-lo, 1e-6)), ('b_sz', np.tile(np.array(list(o.get('sz', (0, 0, 0))), np.float32), (n, 1))), ('b_gs', np.tile(np.array(list(o.get('gs', (1, 1, 1))), np.float32), (n, 1)))):
            me.attributes.new(an, 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', v.astype(np.float32).ravel())
        me.attributes.new('b_rnd', 'FLOAT', 'POINT').data.foreach_set('value', np.full(n, random.random(), np.float32)); cp.append(c)
    only(cp)
    if len(cp) > 1: bpy.ops.object.join()
    return bpy.context.view_layer.objects.active
lid_parts = [o for o in baked if moving[o].startswith('Lid')]
rest = joined([o for o in baked if o not in lid_parts]); lids = joined(lid_parts) if lid_parts else None
for o in baked: o.hide_render = True
col, ao = image('BaseColor'), image('AO', True)
def bake(kind, img, samples, **k):
    sc.cycles.samples = samples; target(img)
    for o in filter(None, (rest, lids)):
        if lids: lids.hide_render = o is rest   # 통 안쪽이 뚜껑 때문에 까맣게 구워지지 않게
        only([o]); bpy.ops.object.bake(type=kind, use_clear=o is rest, **k)
bake('DIFFUSE', col, 4, pass_filter={'COLOR'})
sc.world.light_settings.distance = .25
bake('AO', ao, 64)
glow = None
if any(m.name.startswith(('Fire', 'Ember')) for m in mats):
    glow = image('Emission'); bake('EMIT', glow, 4)
for o in filter(None, (rest, lids)): bpy.data.objects.remove(o)
for o in baked: o.hide_render = False
# 틈새 그늘을 색에 옅게 섞는다 (그림체의 부드러운 그늘)
def px(i): a = np.empty(SIZE*SIZE*4, np.float32); i.pixels.foreach_get(a); return a.reshape(-1, 4)
def fill(x):   # 칠해지지 않은 점을 이웃 색으로 채운다
    h = x.reshape(SIZE, SIZE, 4).copy(); has = h[..., 3] > .5
    for _ in range(48):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            m = np.roll(has, st, ax) & ~has; h[m] = np.roll(h, st, ax)[m]; has |= m
        if has.all(): break
    h[~has, :3] = h[has, :3].mean(0); h[..., 3] = 1; return h
def save(i, h):
    k = SIZE // FINAL; h = h.reshape(FINAL, k, FINAL, k, 4).mean((1, 3)); i.scale(FINAL, FINAL); i.pixels.foreach_set(h.astype(np.float32).ravel()); i.update()
    i.filepath_raw = os.path.join(out, i.name + '.png'); i.file_format = 'PNG'; i.save()
c, a = fill(px(col)), fill(px(ao)); c[..., :3] *= .75 + .25*a[..., :3]; save(col, c)
if glow: g = px(glow).reshape(SIZE, SIZE, 4); g[..., 3] = 1; save(glow, g)

# 6. 구운 그림을 쓰는 재질 하나로 바꾸고, 같이 움직이는 부품끼리 합친다
def final(n):
    m = bpy.data.materials.new(n); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .72
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = col; nt.links.new(t.outputs[0], b.inputs['Base Color'])
    if glow: t = nt.nodes.new('ShaderNodeTexImage'); t.image = glow; nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.6
    return m
M = final(name)
origin = {o.name: o.matrix_world.copy() for o in sc.objects}
FOOD = lambda o: moving[o].startswith('Bin') and base(o) != 'Tray'
sets = {}
for o in baked:
    g = moving[o]; b = base(o)
    key = o.name if b in ('Slat', 'Flame') else g.replace('Bin_', 'Food_') if FOOD(o) else g
    if b in ('Slat', 'Flame'): key = f"{b}_{int((re.findall(r'[.](\d+)$', o.name) or ['0'])[0]):02d}"
    elif g == 'Body' and any(p in o.name for p in ('Paper_',)): key = 'Papers'
    elif g == 'Body' and base(o).startswith('Quill'): key = 'Quill'
    sets.setdefault(key, []).append(o)
final_objs = []
for key, os_ in sets.items():
    ref = key.replace('Food_', 'Bin_'); piv = origin.get(ref) if ref.startswith(('Bin_', 'Lid_')) else os_[0].matrix_world.copy() if key[:4] in ('Slat', 'Flam') else origin.get('Quill') if key == 'Quill' else None
    for o in os_: o.data = o.data.copy(); o.data.materials.clear(); o.data.materials.append(M); w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w
    for o in os_:
        for p in o.data.polygons: p.material_index = 0
    only(os_)
    if len(os_) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    piv = piv or Matrix(); t = piv.inverted() @ o.matrix_world; o.data.transform(t); o.matrix_world = piv; final_objs.append((key, o))
for o in boards:
        w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w; only([o]); bpy.ops.object.transform_apply(); final_objs.append(('MenuBoard', o))
for o in list(sc.objects):
    if o.type == 'EMPTY': bpy.data.objects.remove(o)
for i, (k, o) in enumerate(final_objs): o.name = f'tmp{i}'
for k, o in final_objs: o.name = k; o.data.name = k
only([o for _, o in final_objs])
bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
try: sc.render.engine = 'BLENDER_EEVEE'
except TypeError: sc.render.engine = 'BLENDER_EEVEE_NEXT'
for i in (col,) + ((glow,) if glow else ()): i.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, name + '_low.blend'))
print('RESULT', name, 'tris', before, '->', after, 'parts', len(final_objs), [k for k, _ in final_objs][:8])
