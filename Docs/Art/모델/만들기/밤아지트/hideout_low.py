# 밤 아지트를 Unity에 넣을 가벼운 사본으로 만든다 (lowpoly.py와 같은 방법, 벽 쪽마다 따로 굽는다)
# 둥근 모서리 1단 -> 둥근 소품 면 줄이기 -> 벽 쪽(Side_N/E/S/W)·바닥마다 UV 한 장에 질감 굽기 -> 쪽마다 한 덩어리 -> FBX
# 카메라 쪽 벽을 숨길 수 있게 쪽마다 다른 물체로 남긴다. 적·플레이어 자리와 불빛은 JSON으로 적는다(Unity에서 놓을 때 씀)
# 원본 .blend는 읽기만 한다.
# 실행: blender -b --factory-startup -P hideout_low.py -- 원본.blend 결과폴더 [그림크기]
import bpy, sys, re, math, random, os, json
import numpy as np
from mathutils import Matrix
args = sys.argv[sys.argv.index('--')+1:]
src, out = args[:2]
FINAL = int(args[2]) if len(args) > 2 else 2048
SIZE = FINAL * 2
NAME = 'Env_Hideout'
os.makedirs(out, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene; sc.frame_set(1)
base = lambda o: re.sub(r'\.\d+$', '', o.name)

def tree(o):
    r = [o]
    for c in o.children: r += tree(c)
    return r
# 1. 무엇을 어느 쪽에 넣을지: 벽 쪽 넷과 바닥(넘어진 걸상 포함). 천장 들보·천장 판·자리 표시·안내는 뺀다
GROUPS = {k: [o for o in tree(bpy.data.objects[k]) if o.type == 'MESH'] for k in ('Side_N', 'Side_E', 'Side_S', 'Side_W', 'Floor')}
for o in sc.objects:
    if o.parent is None and base(o) == 'StoolFallen': GROUPS['Floor'] += [c for c in tree(o) if c.type == 'MESH']
used = {o for v in GROUPS.values() for o in v}
for o in sc.objects: o.animation_data_clear()

# 자리·불빛 기록 (Blender Z 위 -> Unity Y 위, Blender Y -> Unity Z)
U = lambda v: [round(v.x, 3), round(v.z, 3), round(v.y, 3)]
info = {'spots': {o.name: U(o.matrix_world.translation) for o in sc.objects if 'Spot' in o.name},
        'lights': [{'name': o.name, 'type': o.data.type, 'pos': U(o.matrix_world.translation),
                    'dir': U(o.matrix_world.to_3x3() @ __import__('mathutils').Vector((0, 0, -1))),
                    'color': list(o.data.color), 'watt': o.data.energy,
                    'spot': math.degrees(getattr(o.data, 'spot_size', 0))} for o in sc.objects if o.type == 'LIGHT']}

def tris(os_):
    n = 0; dg = bpy.context.evaluated_depsgraph_get()
    for o in os_:
        e = o.evaluated_get(dg); m = e.to_mesh(); m.calc_loop_triangles(); n += len(m.loop_triangles); e.to_mesh_clear()
    return n
before = tris(used)

# 2. 면 줄이기: 둥근 모서리는 1단, 벽이 아닌 둥근 소품(오크통 테·통널, 천, 소품)은 비율로
for o in used:
    for m in o.modifiers:
        if m.type == 'BEVEL': m.segments = 1
        if m.type == 'SUBSURF': m.levels = m.render_levels = 0
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
for o in used:
    if base(o).startswith('Wall_'): continue
    e = o.evaluated_get(dg); m = e.to_mesh(); m.calc_loop_triangles(); n = len(m.loop_triangles); e.to_mesh_clear()
    if n > 250:
        d = o.modifiers.new('Less', 'DECIMATE'); d.ratio = .6
dg = bpy.context.evaluated_depsgraph_get()
done = [(o, bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)) for o in used]
for o, me in done: o.modifiers.clear(); o.data = me
bpy.context.view_layer.update()
after = tris(used)

def only(os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]

# 3. 굽기 준비 (lowpoly.py와 같음): 물체 좌표·물체별 난수로 만든 무늬를 점 값으로 옮긴다
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'
pr = bpy.context.preferences.addons['cycles'].preferences
for kind in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
    try: pr.compute_device_type = kind; pr.get_devices()
    except TypeError: continue
    gpu = [d for d in pr.devices if d.type == kind]
    if gpu:
        for d in pr.devices: d.use = d.type == kind
        sc.cycles.device = 'GPU'; print('GPU', kind); break
sc.render.bake.use_selected_to_active = False; sc.render.bake.margin_type = 'EXTEND'; sc.render.bake.margin = 6
GLOW = ('Flame', 'HideEmber', 'HideFire1', 'HideFire2', 'NightSky')
mats = {s.material for o in used for s in o.material_slots if s.material}
for m in mats:
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Metallic'].default_value = 0
    nt = m.node_tree
    def attr(n):
        a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_type = 'GEOMETRY'; a.attribute_name = n; return a
    for n in list(nt.nodes):
        if n.type == 'ATTRIBUTE' and n.attribute_type == 'OBJECT': n.attribute_type = 'GEOMETRY'; n.attribute_name = 'b_' + n.attribute_name
        swap = {'TEX_COORD': (('Object', 'b_oc', 'Vector'), ('Generated', 'b_gen', 'Vector')), 'OBJECT_INFO': (('Random', 'b_rnd', 'Fac'),)}.get(n.type, ())
        for so, an, kd in swap:
            links = list(n.outputs[so].links)
            if links:
                t = attr(an)
                for l in links: nt.links.new(t.outputs[kd], l.to_socket)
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
def image(n, data=False):
    i = bpy.data.images.new(n, SIZE, SIZE, alpha=True, float_buffer=False); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'
    i.pixels.foreach_set(np.zeros(SIZE*SIZE*4, np.float32)); return i
def target(img, ms):
    for m in ms:
        n = m.node_tree.nodes.get('BakeTarget') or m.node_tree.nodes.new('ShaderNodeTexImage'); n.name = 'BakeTarget'; n.image = img; m.node_tree.nodes.active = n
def px(i): a = np.empty(SIZE*SIZE*4, np.float32); i.pixels.foreach_get(a); return a.reshape(-1, 4)
def fill(x):
    h = x.reshape(SIZE, SIZE, 4).copy(); has = h[..., 3] > .5
    for _ in range(48):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            m = np.roll(has, st, ax) & ~has; h[m] = np.roll(h, st, ax)[m]; has |= m
        if has.all(): break
    if has.any(): h[~has, :3] = h[has, :3].mean(0)
    h[..., 3] = 1; return h
def save(i, h):
    k = SIZE // FINAL; h = h.reshape(FINAL, k, FINAL, k, 4).mean((1, 3)); i.scale(FINAL, FINAL); i.pixels.foreach_set(h.astype(np.float32).ravel()); i.update()
    i.filepath_raw = os.path.join(out, i.name + '.png'); i.file_format = 'PNG'; i.save()
sc.world.light_settings.distance = .25

# 4. 쪽마다: UV 펼치기 -> 색·틈새 그늘(·빛) 굽기 -> 한 덩어리
finals = []
for key, os_ in GROUPS.items():
    for o in os_:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name='UVMap')
    only(os_); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0, area_weight=0)
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in os_:   # 펼치기는 줄이기 전 크기로 되므로 실제 크기로 맞춘다
        k = abs(o.matrix_world.to_3x3().determinant()) ** (1/3)
        if abs(k - 1) > 1e-3:
            for l in o.data.uv_layers[0].data: l.uv *= k
    only(os_); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0012)
    bpy.ops.object.mode_set(mode='OBJECT')
    ms = {s.material for o in os_ for s in o.material_slots if s.material}
    tag = key.replace('Side_', '')
    col, ao = image(f'T_Hideout_{tag}_Color'), image(f'T_Hideout_{tag}_AO', True)
    j = joined(os_)
    for o in sc.objects:
        if o.type == 'MESH': o.hide_render = o is not j
    def bake(kind, img, samples, **k):
        sc.cycles.samples = samples; target(img, ms); only([j]); bpy.ops.object.bake(type=kind, use_clear=True, **k)
    bake('DIFFUSE', col, 4, pass_filter={'COLOR'})
    bake('AO', ao, 48)
    glow = None
    if any(m.name in GLOW for m in ms):
        glow = image(f'T_Hideout_{tag}_Emission'); bake('EMIT', glow, 4)
    c, a = fill(px(col)), fill(px(ao)); c[..., :3] *= .75 + .25*a[..., :3]; save(col, c)
    if glow: g = px(glow).reshape(SIZE, SIZE, 4); g[..., 3] = 1; save(glow, g)
    bpy.data.objects.remove(j)
    m = bpy.data.materials.new(f'M_Hideout_{tag}'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .8
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = col; nt.links.new(t.outputs[0], b.inputs['Base Color'])
    if glow:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = glow; nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.6
    for o in os_:
        o.data = o.data.copy(); o.data.materials.clear(); o.data.materials.append(m)
        for p in o.data.polygons: p.material_index = 0
        w = o.matrix_world.copy(); o.parent = None; o.matrix_world = w
    only(os_)
    if len(os_) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.data.transform(o.matrix_world); o.matrix_world = Matrix()
    finals.append((key, o, bool(glow)))
    print('BAKED', key, flush=True)

# 5. 내보내기
keep = {o for _, o, _ in finals}
for o in list(sc.objects):
    if o not in keep: bpy.data.objects.remove(o)
for i, (k, o, _) in enumerate(finals): o.name = f'tmp{i}'
for k, o, _ in finals: o.name = k; o.data.name = k
import bmesh
for _, o, _ in finals:   # 꼬인 다각형은 Unity가 버리므로 미리 삼각형으로 나눈다
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='EAR_CLIP')
    bm.to_mesh(o.data); bm.free()
only([o for _, o, _ in finals])
bpy.ops.export_scene.fbx(filepath=os.path.join(out, NAME + '.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
info['tris'] = {'before': before, 'after': after}; info['glow'] = [k for k, _, g in finals if g]
json.dump(info, open(os.path.join(out, NAME + '.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
try: sc.render.engine = 'BLENDER_EEVEE'
except TypeError: sc.render.engine = 'BLENDER_EEVEE_NEXT'
for i in bpy.data.images:
    if i.name.startswith('T_Hideout_') and not i.name.endswith('_AO'): i.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, NAME + '_low.blend'))
print('RESULT', NAME, 'tris', before, '->', after)
