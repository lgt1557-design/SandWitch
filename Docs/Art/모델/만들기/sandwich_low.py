# Unity에 넣을 바게트 샌드위치 조각들: 원본(baguette.py)을 그대로 만들고, 면을 줄인 사본에 색을 굽는다.
#  - 빵 아래·위, 이음 껍질(접히는 모양 5단계), 재료 한 몫씩(햄, 아메리칸, 양상추, 토마토, 오이, 피클, 피망, 양파, 마요 + fillings.py의 9개)
#  - 참치·에그마요는 두 모양: 떨어지기 전 덩어리(…Scoop)와 쌓인 뒤 펴 바른 모양
#  - 같은 UV에 그림 두 장: 굽기 전(Raw)과 구운 뒤(Toasted). Unity가 두 그림을 섞어 서서히 굽는다.
# 실행: blender -b --factory-startup -P sandwich_low.py -- <Unity 폴더> <저장할 _low.blend> [그림크기]
import bpy, sys, os, math
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index('--')+1:]; DST, LOWBLEND = A[0], A[1]; FINAL = int(A[2]) if len(A) > 2 else 1024
SIZE = FINAL * 2
os.makedirs(DST, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = sys.argv[:sys.argv.index('--')+1] + [DST, 'unused.blend', 'none']   # baguette.py는 만들기만 하고 아무것도 찍지 않는다
exec(compile(open(os.path.join(HERE, 'baguette.py'), encoding='utf-8').read(), 'baguette.py', 'exec'))
exec(compile(open(os.path.join(HERE, 'fillings.py'), encoding='utf-8').read(), 'fillings.py', 'exec'))
import numpy as np

# 1. 원본 조각 만들기 (원본 그대로, 손대지 않음)
holder = bpy.data.objects.new('Src', None); col.objects.link(holder)
bot = bottom_half(holder, False)
top = top_half(holder, False)
vg = layer(holder, 'VegSrc'); veg(vg)
STEPS = 4   # 이음 껍질: 펼침 → 덮임을 4칸으로 나눈 모양
poses = [(WEDGE*k/STEPS, TH + (CLOSED-TH)*k/STEPS) for k in range(STEPS+1)]
hg = hinge(bot, False, poses)
fl = layer(holder, 'FillSrc'); NEW = ['Turkey', 'Bacon', 'Pepperoni', 'Salami', 'Tuna', 'EggMayo', 'Cheddar']   # 새 재료: 한 몫씩, 가운데(x=0)에
for n in NEW: MEATS[n][0](layer(fl, 'Layer_'+n, MEATS[n][1]), 0, 0)
for n, f in (('Tuna', tuna), ('EggMayo', eggmayo)): f(layer(fl, 'Layer_'+n+'Scoop', MEATS[n][1]), 0, 0, False, True)
vgl = next(o for o in vg.children if o.name.startswith('Veg')); bbq(layer(vgl, 'Layer_BBQ', VZ[-1]+.004)); chilli(layer(vgl, 'Layer_SweetChilli', VZ[-1]+.008))
bpy.context.view_layer.update()
kids = lambda o: [o] + list(o.children_recursive)
find = lambda root, n: next(o for o in root.children_recursive if o.name.split('.')[0] == n)

# 이름 → (원본 물체들, 원점, 줄이는 비율)
def center_xy(objs, z):
    ps = [o.matrix_world @ Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    return Vector(((min(p.x for p in ps)+max(p.x for p in ps))/2, (min(p.y for p in ps)+max(p.y for p in ps))/2, z))
def lz(n): return find(holder, 'Layer_'+n).matrix_world.translation.z
PIECES = {
    'BreadBottom': (kids(find(bot, 'BreadBottom')), Vector((0, 0, 0)), .55),
    'BreadTop': (kids(find(top, 'BreadTop')), Vector((0, 0, 0)), .28),
    'Ham': (kids(find(top, 'Ham_1')), find(top, 'Ham_1').matrix_world.translation.copy(), .35),
    'Cheese': (kids(find(top, 'American_1')), None, .35),
    'Lettuce': (kids(find(vg, 'Lettuce_1')), Vector((0, 0, lz('Lettuce'))), .22),
    'Tomato': (kids(find(vg, 'Tomato_1')), find(vg, 'Tomato_1').matrix_world.translation.copy(), .7),
    'Cucumber': (kids(find(vg, 'Cucumber_1')), find(vg, 'Cucumber_1').matrix_world.translation.copy(), .7),
    'Pickle': (kids(find(vg, 'Pickle_1')), find(vg, 'Pickle_1').matrix_world.translation.copy(), .7),
    'GreenPepper': (kids(find(vg, 'GreenPepper_1')), None, .35),
    'Onion': (kids(find(vg, 'Onion_1')), find(vg, 'Onion_1').matrix_world.translation.copy(), .35),
    'Mayo': (kids(find(vg, 'Mayo_1')), Vector((0, 0, lz('Sauce'))), .2),
}
RATIO = {'Turkey': .35, 'Bacon': .35, 'Pepperoni': .5, 'Salami': .5, 'Tuna': .45, 'EggMayo': .45, 'TunaScoop': .5, 'EggMayoScoop': .5, 'Cheddar': .5}
for n in NEW + ['TunaScoop', 'EggMayoScoop']: PIECES[n] = (kids(find(fl, 'Layer_'+n)), Vector((0, 0, lz(n))), RATIO[n])
for n in ('BBQ', 'SweetChilli'): PIECES[n] = (kids(find(vg, n+'_1')), Vector((0, 0, lz(n))), .2)
LAYER = {'Cheese': 'Cheese', 'GreenPepper': 'GreenPepper'}
for n, (objs, o, r) in list(PIECES.items()):
    if o is None: PIECES[n] = (objs, center_xy(objs, lz(LAYER[n])), r)
    else: o.z = lz({'Ham': 'Meat', 'Mayo': 'Sauce'}.get(n, n)) if n not in ('BreadBottom', 'BreadTop') else 0

# 2. 줄인 사본: 원본을 합치고, 원점을 옮기고, 면을 줄인다
dg = bpy.context.evaluated_depsgraph_get()
def only(os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]
low = {}
for n, (objs, origin, ratio) in PIECES.items():
    parts = []
    for o in objs:
        if o.type != 'MESH': continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.transform(o.matrix_world)
        c = bpy.data.objects.new(n, me); sc.collection.objects.link(c); parts.append(c)
    only(parts)
    if len(parts) > 1: bpy.ops.object.join()
    c = bpy.context.view_layer.objects.active; c.name = c.data.name = n + '_Low'
    if ratio < 1:
        d = c.modifiers.new('Less', 'DECIMATE'); d.ratio = ratio
        bpy.ops.object.modifier_apply(modifier='Less')
    c['origin'] = list(origin); low[n] = c   # 굽는 동안은 원본과 같은 자리에 둔다

# 이음 껍질: 두께를 준 모양 5개를 모양 키로 (Unity의 blend shape)
def thick(coords):
    me = hg.data.copy()
    t = bpy.data.objects.new('tmp', me); sc.collection.objects.link(t)
    t.shape_key_clear() if t.data.shape_keys else None
    t.data.vertices.foreach_set('co', coords)
    s = t.modifiers.new('So', 'SOLIDIFY'); s.thickness = .007; s.offset = 0
    bpy.context.view_layer.update(); m = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(t); return m
keys = hg.data.shape_keys.key_blocks
def co(kb): a = np.empty(len(kb.data)*3, np.float32); kb.data.foreach_get('co', a); return a
hm = [thick(co(k)) for k in keys]
h = bpy.data.objects.new('Hinge_Low', hm[0]); sc.collection.objects.link(h); h.matrix_world = hg.matrix_world
h.shape_key_add(name='Basis')
for i, m in enumerate(hm[1:]):
    k = h.shape_key_add(name=f'Fold_{i+1}'); a = np.empty(len(m.vertices)*3, np.float32); m.vertices.foreach_get('co', a); k.data.foreach_set('co', a)
h['origin'] = [0, 0, 0]; low['Hinge'] = h
PIECES['Hinge'] = ([hg], None, 1)
hg.show_only_shape_key = True; hg.active_shape_key_index = 0   # 원본은 hinge()가 이미 두께를 줬다

for o in low.values():
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(50))

# 3. UV 한 장에 모두 펼친다. 화면에서 크게 보이는 빵과 햄·치즈는 그림을 더 넓게 쓴다
lows = list(low.values())
for o in lows:
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap')
only(lows); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0, area_weight=0, scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')
WIDE = {'BreadTop': 1.3, 'BreadBottom': 1.3, 'Ham': 1.5, 'Cheese': 1.5, 'Turkey': 1.5, 'Bacon': 1.2, 'Pepperoni': 1.3, 'Salami': 1.3, 'Tuna': 1.3, 'EggMayo': 1.3, 'Cheddar': 1.3, 'Tomato': 1.4, 'Cucumber': 1.4, 'Pickle': 1.4, 'Onion': 1.4}
for n, o in low.items():
    k = WIDE.get(n, 1.0)
    for l in o.data.uv_layers[0].data: l.uv *= k
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.006)
bpy.ops.object.mode_set(mode='OBJECT')

# 4. 굽기: 원본(고해상도)의 색을 줄인 사본으로 옮긴다
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 4
b = sc.render.bake; b.use_selected_to_active = True; b.cage_extrusion = .01; b.max_ray_distance = .03; b.margin = 0   # 다른 조각의 그림을 덮지 않게: 번짐은 save()가 채운다
def image(n):
    i = bpy.data.images.new(n, SIZE, SIZE, alpha=True); i.pixels.foreach_set(np.zeros(SIZE*SIZE*4, np.float32)); return i
target = bpy.data.materials.new('BakeTarget'); target.use_nodes = True; tn = target.node_tree.nodes.new('ShaderNodeTexImage'); target.node_tree.nodes.active = tn
for o in lows: o.data.materials.clear(); o.data.materials.append(target)
TOAST = {CRUST: CRUST_T, CRUMB: CRUMB_T, HAMM: HAM_T, HAME: HAME_T, AMER: MELT, **FILL_TOAST}
srcs = {n: [o for o in objs if o.type == 'MESH'] for n, (objs, _, _) in PIECES.items()}
def bake_all(img, toasted):
    tn.image = img
    for n, o in low.items():
        for s in srcs[n]:
            for slot in s.material_slots:
                m = slot.material
                if toasted: slot.material = TOAST.get(m, m)
                else: slot.material = next((r for r, t in TOAST.items() if t == m), m)
        if n == 'Hinge':   # 얇은 띠라 옮겨 굽기의 광선이 빗나간다: 껍질 재질을 직접 입혀 굽는다
            crust = CRUST_T if toasted else CRUST; node = crust.node_tree.nodes.new('ShaderNodeTexImage'); node.image = img; crust.node_tree.nodes.active = node
            o.data.materials.clear(); o.data.materials.append(crust); b.use_selected_to_active = False
            only([o]); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, use_clear=False)
            b.use_selected_to_active = True; o.data.materials.clear(); o.data.materials.append(target); crust.node_tree.nodes.remove(node)
            continue
        only(srcs[n] + [o]); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, use_clear=False)
def save(img, name):
    a = np.empty(SIZE*SIZE*4, np.float32); img.pixels.foreach_get(a); h = a.reshape(SIZE, SIZE, 4).copy(); has = h[..., 3] > .5
    for _ in range(32):   # 칠해지지 않은 곳을 이웃 색으로 채운다 (줄인 그림의 가장자리 번짐 방지)
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
            m = np.roll(has, st, ax) & ~has; h[m] = np.roll(h, st, ax)[m]; has |= m
        if has.all(): break
    h[..., 3] = 1; k = SIZE // FINAL; h = h.reshape(FINAL, k, FINAL, k, 4).mean((1, 3))
    img.scale(FINAL, FINAL); img.pixels.foreach_set(h.astype(np.float32).ravel()); img.update()
    img.name = name; img.filepath_raw = os.path.join(DST, name + '.png'); img.file_format = 'PNG'; img.save()
raw, toast = image('raw'), image('toast')
bake_all(raw, False); save(raw, 'Sandwich_Baguette_Raw')
bake_all(toast, True); save(toast, 'Sandwich_Baguette_Toasted')

# 5. 원점을 조각의 자리로 옮기고 FBX로 내보낸다 (Unity가 자리를 정해 쌓는다)
final = bpy.data.materials.new('Sandwich_Baguette'); final.use_nodes = True; fn = final.node_tree.nodes.new('ShaderNodeTexImage'); fn.image = raw
final.node_tree.links.new(fn.outputs[0], final.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
for n, o in low.items():
    o.data.materials.clear(); o.data.materials.append(final)
    org = Vector(o['origin']); w = o.matrix_world.copy(); o.matrix_world = Matrix(); o.data.transform(w)
    if o.data.shape_keys:
        for kb in o.data.shape_keys.key_blocks:
            for v in kb.data: v.co = w @ v.co - org
        o.data.vertices.foreach_set('co', np.array([v.co for v in o.data.shape_keys.key_blocks[0].data]).ravel())
    else: o.data.transform(Matrix.Translation(-org))
    o.location = org; o.name = o.data.name = n
only(lows)
bpy.ops.export_scene.fbx(filepath=os.path.join(DST, 'Sandwich_Baguette.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP', use_mesh_modifiers=False)
for i in (raw, toast): i.pack()
for o in list(sc.objects):
    if o not in lows: bpy.data.objects.remove(o)
bpy.ops.wm.save_as_mainfile(filepath=LOWBLEND)
tri = lambda o: sum(len(p.vertices)-2 for p in o.data.polygons)
print('RESULT', {n: tri(o) for n, o in low.items()})
print('ORIGINS', {n: [round(v, 4) for v in o.location] for n, o in low.items()})
