# 매장(배치 C)을 Unity에 넣을 가벼운 사본으로 만든다 (lowpoly.py·hideout_low.py와 같은 방법)
# - 건물: 벽 면마다·바닥 칸마다 따로 굽는다 (카메라 쪽 벽만 반투명하게, 기획서 4.1). 간판과 등불도 따로 (밤에 불 끄기)
# - 가구: 종류마다 FBX 하나 (Unity에서 Shop 배치대로 여러 번 놓는다). 이미 Unity에 있는 조리대·화덕·주문대는 뺀다
# - 손님·직원 안내 자리와 가구 배치를 Unity 좌표로 JSON에 적는다 (Unity = (-x, z, -y), 돌기 = -z각)
# 원본 .blend는 읽기만 한다.
# 실행: blender -b --factory-startup -P shop_low.py -- 매장.blend 결과폴더
import bpy, bmesh, sys, re, math, random, os, json
import numpy as np
from mathutils import Matrix
args = sys.argv[sys.argv.index('--')+1:]
src, out = args[:2]
ONLY = set(args[2].split(',')) if len(args) > 2 else None   # 예: Prop_BreadShelf  (이 묶음만 다시 만든다)
os.makedirs(out, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene; sc.frame_set(1)
base = lambda o: re.sub(r'\.\d+$', '', o.name)
U = lambda v: [round(-v.x, 3), round(v.z, 3), round(-v.y, 3)]
def tree(o):
    r = [o]
    for c in o.children: r += tree(c)
    return r
def only(os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]

SKIP = {'A_meat', 'A_veg', 'A_oven', 'A_stand', 'A_slip'}   # 이미 Unity에 있음 / 주문서 줄은 따로
PROP_TRIS = {'A_bread': 9000, 'A_pantry': 9000, 'A_pack': 6000, 'A_prep': 6000, 'A_rack': 4000, 'A_chop': 3000, 'A_table': 3000, 'A_tools': 1500}
PROP_NAME = {'A_bread': 'BreadShelf', 'A_pantry': 'Pantry', 'A_pack': 'PackTable', 'A_prep': 'PrepTable', 'A_rack': 'FirewoodRack',
             'A_chop': 'ChopBlock', 'A_table': 'GuestTable', 'A_tools': 'OvenTools'}

# 0. 기록: 가구 배치와 안내 자리
info = {'placements': [], 'guides': {}, 'doors': {}}
for o in bpy.data.collections['Shop'].objects:
    c = o.instance_collection.name if o.instance_collection else None
    info['placements'].append({'name': o.name, 'collection': c, 'prop': PROP_NAME.get(c), 'pos': U(o.matrix_world.translation),
                               'yaw': round(-math.degrees(o.matrix_world.to_euler().z), 2)})
for o in bpy.data.collections['Guide'].objects:
    info['guides'][o.name] = U(o.matrix_world.translation)
for n in ('Door_Out', 'Door_In', 'Door_Back'):
    if n in bpy.data.objects: info['doors'][n] = U(bpy.data.objects[n].matrix_world.translation)
for o in tree(bpy.data.objects['Wall_Mid']):
    if base(o) == 'DoorHead': info['doors'][o.name] = U(o.matrix_world.translation)

# 1. 컬렉션 인스턴스를 실제 물체로 풀어, 묶음 이름을 붙인다
def realize(empty):
    only([empty]); before = set(sc.objects)
    bpy.ops.object.duplicates_make_real(use_base_parent=False, use_hierarchy=True)
    new = [o for o in sc.objects if o not in before]
    bpy.context.view_layer.update()
    worlds = {o: o.matrix_world.copy() for o in new}   # 부모를 풀기 전에 모두 기록 (자식이 부모를 따라 두 번 움직이지 않게)
    for o in new: o.parent = None
    for o in new: o.matrix_world = worlds[o]
    bpy.context.view_layer.update()
    return [o for o in new if o.type == 'MESH']
for c in ('Shop', 'Building'):
    lc = bpy.context.view_layer.layer_collection.children.get(c)
    if lc: lc.exclude = False; lc.hide_viewport = False

GROUPS = {}
for k in ('Floor_Hall', 'Floor_Kitchen', 'Floor_Back', 'Wall_Front', 'Wall_Left', 'Wall_Right', 'Wall_Mid', 'Wall_Back'):
    GROUPS[k] = [o for o in tree(bpy.data.objects[k]) if o.type == 'MESH']
GROUPS['Floor_Kitchen'] += [o for o in tree(bpy.data.objects['Pickup']) if o.type == 'MESH']
GROUPS['Floor_Hall'] += [o for o in sc.objects if base(o) == 'CornerPost' and o.type == 'MESH']
GROUPS['Signs'], GROUPS['Lamps'] = [], []
for e in [o for o in sc.objects if o.instance_type == 'COLLECTION' and o.instance_collection and 'Shop' not in [c.name for c in o.users_collection]]:
    k = 'Signs' if e.instance_collection.name.startswith('A_sign') or base(e) == 'Lantern_Out' else 'Lamps'
    GROUPS[k] += realize(e)
# 가구: 종류마다 첫 배치 하나만 풀어서 인스턴스 자리 기준으로 되돌린다
PROPS = {}
for o in list(bpy.data.collections['Shop'].objects):
    c = o.instance_collection.name if o.instance_collection else None
    if not c or c in SKIP or PROP_NAME[c] in PROPS: continue
    inv = o.matrix_world.inverted(); ms = realize(o)
    for m in ms: m.matrix_world = inv @ m.matrix_world
    PROPS[PROP_NAME[c]] = (c, ms)
for k, (c, ms) in PROPS.items(): GROUPS['Prop_' + k] = ms
if ONLY: GROUPS = {k: v for k, v in GROUPS.items() if k in ONLY}
used = {o for v in GROUPS.values() for o in v}
for o in sc.objects: o.animation_data_clear()

def tris(os_):
    n = 0; dg = bpy.context.evaluated_depsgraph_get()
    for o in os_:
        e = o.evaluated_get(dg); m = e.to_mesh(); m.calc_loop_triangles(); n += len(m.loop_triangles); e.to_mesh_clear()
    return n

# 2. 면 줄이기: 둥근 모서리 1단, 가구·간판·등불은 묶음마다 목표 면 수까지 비율로
for o in used:
    for m in o.modifiers:
        if m.type == 'BEVEL': m.segments = 1
        if m.type == 'SUBSURF': m.levels = m.render_levels = 0
bpy.context.view_layer.update()
TARGET = {'Signs': 9000, 'Lamps': 8000}
for k, (c, _) in PROPS.items(): TARGET['Prop_' + k] = PROP_TRIS[c]
report = {}
for k, os_ in GROUPS.items():
    n = tris(os_); report[k] = [n]
    if k in TARGET and n > TARGET[k]:
        big = [o for o in os_ if tris([o]) > 120]
        nb = tris(big); keep = n - nb
        r = max(.03, (TARGET[k] - keep) / max(nb, 1))
        for o in big: d = o.modifiers.new('Less', 'DECIMATE'); d.ratio = min(1, r)
dg = bpy.context.evaluated_depsgraph_get()
done = [(o, bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)) for o in used]
for o, me in done: o.modifiers.clear(); o.data = me
bpy.context.view_layer.update()
for k in GROUPS: GROUPS[k] = [o for o in GROUPS[k] if len(o.data.polygons)]   # 빈 메시(안내용 등)는 뺀다
used = {o for v in GROUPS.values() for o in v}
for k, os_ in GROUPS.items(): report[k].append(tris(os_))

# 3. 굽기 준비 (lowpoly.py와 같음)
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
mats = {s.material for o in used for s in o.material_slots if s.material}
def glows(m):
    b = m.node_tree.nodes.get('Principled BSDF') if m.use_nodes else None
    return b is not None and b.inputs['Emission Strength'].default_value > 0 and (b.inputs['Emission Strength'].is_linked or any(v > 0 for v in list(b.inputs['Emission Color'].default_value)[:3]))
GLOW = {m for m in mats if glows(m)}
for m in mats:
    if not m.use_nodes: continue
    b = m.node_tree.nodes.get('Principled BSDF')
    if b: b.inputs['Metallic'].default_value = 0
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
def image(n, size, data=False):
    i = bpy.data.images.new(n, size, size, alpha=True, float_buffer=False); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'
    i.pixels.foreach_set(np.zeros(size*size*4, np.float32)); return i
def target(img, ms):
    for m in ms:
        if not m.use_nodes: continue
        n = m.node_tree.nodes.get('BakeTarget') or m.node_tree.nodes.new('ShaderNodeTexImage'); n.name = 'BakeTarget'; n.image = img; m.node_tree.nodes.active = n
def px(i, size): a = np.empty(size*size*4, np.float32); i.pixels.foreach_get(a); return a.reshape(-1, 4)
def fill(x, size):
    h = x.reshape(size, size, 4).copy(); has = h[..., 3] > .5
    for _ in range(48):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            m = np.roll(has, st, ax) & ~has; h[m] = np.roll(h, st, ax)[m]; has |= m
        if has.all(): break
    if has.any(): h[~has, :3] = h[has, :3].mean(0)
    h[..., 3] = 1; return h
def save(i, h, size, final):
    k = size // final; h = h.reshape(final, k, final, k, 4).mean((1, 3)); i.scale(final, final); i.pixels.foreach_set(h.astype(np.float32).ravel()); i.update()
    i.filepath_raw = os.path.join(out, i.name + '.png'); i.file_format = 'PNG'; i.save()
sc.world.light_settings.distance = .25
FINAL = {k: 1024 for k in GROUPS}
for k in ('Floor_Hall', 'Floor_Kitchen', 'Floor_Back', 'Wall_Front', 'Wall_Left', 'Wall_Right', 'Prop_BreadShelf', 'Prop_Pantry', 'Signs'): FINAL[k] = 2048

# 4. 묶음마다: UV -> 색·틈새 그늘(·빛) 굽기 -> 한 덩어리
finals = []
for key, os_ in GROUPS.items():
    if not os_: continue
    final = FINAL[key]; size = final * 2
    for o in os_:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name='UVMap')
    only(os_); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0, area_weight=0)
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in os_:
        k = abs(o.matrix_world.to_3x3().determinant()) ** (1/3)
        if abs(k - 1) > 1e-3:
            for l in o.data.uv_layers[0].data: l.uv *= k
    only(os_); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0015)
    bpy.ops.object.mode_set(mode='OBJECT')
    ms = {s.material for o in os_ for s in o.material_slots if s.material}
    tag = key.replace('Prop_', '')
    col, ao = image(f'T_Shop_{tag}_Color', size), image(f'T_Shop_{tag}_AO', size, True)
    j = joined(os_)
    for o in sc.objects:
        if o.type == 'MESH': o.hide_render = o is not j
    def bake(kind, img, samples, **k):
        sc.cycles.samples = samples; target(img, ms); only([j]); bpy.ops.object.bake(type=kind, use_clear=True, **k)
    bake('DIFFUSE', col, 4, pass_filter={'COLOR'})
    bake('AO', ao, 48)
    glow = None
    if ms & GLOW:
        glow = image(f'T_Shop_{tag}_Emission', size); bake('EMIT', glow, 4)
    c, a = fill(px(col, size), size), fill(px(ao, size), size); c[..., :3] *= .75 + .25*a[..., :3]; save(col, c, size, final)
    if glow: g = px(glow, size).reshape(size, size, 4); g[..., 3] = 1; save(glow, g, size, final)
    bpy.data.objects.remove(j)
    m = bpy.data.materials.new(f'M_Shop_{tag}'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .8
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
    bm = bmesh.new(); bm.from_mesh(o.data)   # 꼬인 다각형은 Unity가 버리므로 삼각형으로
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='EAR_CLIP'); bm.to_mesh(o.data); bm.free()
    finals.append((key, o, bool(glow)))
    print('BAKED', key, report[key], flush=True)

# 5. 내보내기: 건물 하나, 가구는 종류마다 하나
keep = {o for _, o, _ in finals}
for o in list(sc.objects):
    if o not in keep: bpy.data.objects.remove(o)
for i, (k, o, _) in enumerate(finals): o.name = f'tmp{i}'
for k, o, _ in finals: o.name = k; o.data.name = k
def export(objs, path):
    only(objs)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
for k, o, _ in finals:
    if k.startswith('Prop_'): export([o], os.path.join(out, k + '.fbx'))
if ONLY:   # 일부만 다시 만들 때는 건물·기록·blend를 덮어쓰지 않는다
    print('RESULT', json.dumps(report)); sys.exit(0)
export([o for k, o, _ in finals if not k.startswith('Prop_')], os.path.join(out, 'Env_Shop.fbx'))
info['tris'] = report; info['glow'] = [k for k, _, g in finals if g]
json.dump(info, open(os.path.join(out, 'Env_Shop.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
try: sc.render.engine = 'BLENDER_EEVEE'
except TypeError: sc.render.engine = 'BLENDER_EEVEE_NEXT'
for i in bpy.data.images:
    if i.name.startswith('T_Shop_') and not i.name.endswith('_AO'): i.pack()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, 'Env_Shop_low.blend'))
print('RESULT', json.dumps(report))
