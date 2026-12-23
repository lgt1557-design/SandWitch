# 할머니 마녀: VARCO 원본(50만 면)을 삼각형 3만으로 줄이고 색을 구워 옮긴다.
# 조리대 뒤에 앉아 상반신만 보이므로(기획서 3장) 치마·다리에서 많이 줄이고 머리·손에 면을 몰아준다.
# 순서는 불량배(t2, t3)와 같다: 복셀로 겉면을 한 겹으로 → 줄이기 → 새 UV → 굽기.
# 실행: Blender 안에서 exec 하거나 blender -b -P w1_low.py
import bpy, os, time
ROOT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"
TGT = 30000; VOX = .0022; SZ = 2048; SS = 2  # SS: 크게 구워 줄여서 선의 계단 자국을 없앤다
t0 = time.time(); log = {}
sc = bpy.context.scene
def only(*os_):
    for s in bpy.context.selected_objects: s.select_set(False)
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[-1]
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)

hi = bpy.data.objects.get('Char_Granny_High')
if not hi:
    old = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, '할머니마녀_VARCO.glb'))
    hi = next(o for o in bpy.data.objects if o not in old and o.type == 'MESH'); hi.name = 'Char_Granny_High'
    only(hi); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if 'Char_Granny_Low' in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects['Char_Granny_Low'])
me = hi.data.copy(); lo = bpy.data.objects.new('Char_Granny_Low', me); sc.collection.objects.link(lo)
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
only(lo)
r = lo.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = VOX
bpy.ops.object.modifier_apply(modifier='r'); log['voxel'] = tris(lo)
# 복셀의 계단 자국을 편다 (줄이기 전에 해야 외곽선이 매끈하다)
s = lo.modifiers.new('s', 'CORRECTIVE_SMOOTH'); s.iterations = 6; s.factor = .5; s.use_only_smooth = True
bpy.ops.object.modifier_apply(modifier='s')
# 덜 보이는 곳(허리 아래)을 먼저 크게 줄이고, 그다음 전체를 목표까지 줄인다
def split():
    v = lo.data.vertices; lo.data.calc_loop_triangles()
    return sum(v[t.vertices[0]].co.z < .52 for t in lo.data.loop_triangles)
only(lo)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
for p in lo.data.polygons: p.select = p.center.z < .52
low0 = sum(p.select for p in lo.data.polygons) * 2
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.decimate(ratio=min(1, 4000/low0)); bpy.ops.object.mode_set(mode='OBJECT')
# 위쪽: 머리와 손은 천천히, 소매·몸통은 더 많이
def part(fn, target, again=4):
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
    n = 0
    for p in lo.data.polygons:
        p.select = fn(p.center); n += p.select * (len(p.vertices) - 2)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.decimate(ratio=min(1, target/max(n, 1))); bpy.ops.object.mode_set(mode='OBJECT')
    n = sum(len(p.vertices) - 2 for p in lo.data.polygons if fn(p.center))
    if n > target * 1.03 and again: part(fn, target, again - 1)
hand = lambda c: abs(c.x) > .335
head = lambda c: c.z >= .69 and abs(c.x) < .17
part(lambda c: c.z >= .52 and not hand(c) and not head(c), 5000)
part(hand, 4500)
part(head, TGT - 4000 - 5000 - 4500 - 300)
bpy.ops.object.shade_smooth(); log['low'] = tris(lo); log['below'] = split()
# 새 UV
lo.data.uv_layers.new(name='UV')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.003); bpy.ops.object.mode_set(mode='OBJECT')
log['prep_s'] = round(time.time() - t0)
# 색 굽기
if 'T_Granny_Color' in bpy.data.images: bpy.data.images.remove(bpy.data.images['T_Granny_Color'])
img = bpy.data.images.new('T_Granny_Color', SZ*SS, SZ*SS, alpha=False)
m = bpy.data.materials.new('M_Granny'); m.use_nodes = True; nt = m.node_tree
tc = nt.nodes.new('ShaderNodeTexImage'); tc.image = img; nt.nodes.active = tc
nt.links.new(tc.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color'])
lo.data.materials.clear(); lo.data.materials.append(m)
eng = sc.render.engine; sc.render.engine = 'CYCLES'; sc.cycles.samples = 1
b = sc.render.bake; b.use_selected_to_active = True; b.cage_extrusion = .006; b.max_ray_distance = .025; b.margin = 16
b.use_pass_direct = b.use_pass_indirect = False; b.use_pass_color = True
hi.hide_render = lo.hide_render = False
only(hi, lo); bpy.ops.object.bake(type='DIFFUSE'); img.scale(SZ, SZ)
os.makedirs(os.path.join(ROOT, '질감'), exist_ok=True)
img.filepath_raw = os.path.join(ROOT, '질감', 'T_Granny_Color.png'); img.file_format = 'PNG'; img.save()
sc.render.engine = eng; hi.hide_render = True; log['total_s'] = round(time.time() - t0)
