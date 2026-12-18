# Char_Thug_Body_Low에 새 UV를 펴고, 원본(Char_Thug_Body, 50만 면)의 색·법선을 구워 옮긴다.
# 이유: 면을 줄이면 VARCO의 잘게 나뉜 UV가 섞여 질감이 찢어져 보인다(t2 결과).
# 실행: blender -b 불량배.blend -P t3_bake.py -- <질감 폴더> [그림 크기]
import bpy, sys, os
A = sys.argv[sys.argv.index('--')+1:]; TEX = A[0]; SZ = int(A[1]) if len(A) > 1 else 2048
sc = bpy.context.scene; hi = bpy.data.objects['Char_Thug_Body']; lo = bpy.data.objects['Char_Thug_Body_Low']
for o in (hi, lo): o.hide_set(False); o.hide_render = False
# 1) 새 UV
bpy.context.view_layer.objects.active = lo
for s in bpy.context.selected_objects: s.select_set(False)
lo.select_set(True)
while lo.data.uv_layers: lo.data.uv_layers.remove(lo.data.uv_layers[0])
lo.data.uv_layers.new(name='UV')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.004, area_weight=0, scale_to_bounds=False)
bpy.ops.uv.pack_islands(margin=.004, rotate=True)
bpy.ops.object.mode_set(mode='OBJECT')
# 2) 새 재질 + 구울 그림
def img(n, col):
    i = bpy.data.images.get(n) or bpy.data.images.new(n, SZ, SZ, alpha=False, float_buffer=False)
    i.colorspace_settings.name = 'sRGB' if col else 'Non-Color'; return i
C = img('T_Thug_Color', True); N = img('T_Thug_Normal', False)
m = bpy.data.materials.new('M_Thug'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
b.inputs['Roughness'].default_value = .8
tc = nt.nodes.new('ShaderNodeTexImage'); tc.image = C; nt.links.new(tc.outputs[0], b.inputs['Base Color'])
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = N; nm = nt.nodes.new('ShaderNodeNormalMap')
nt.links.new(tn.outputs[0], nm.inputs['Color'])  # 굽는 동안은 법선을 잇지 않는다(자기 자신을 읽는 순환 방지)
lo.data.materials.clear(); lo.data.materials.append(m)
# 3) 굽기 (원본 → 줄인 판)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 1
bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = .012; bk.max_ray_distance = .03; bk.margin = 8
hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
for node, img_, typ in ((tc, C, 'DIFFUSE'), (tn, N, 'NORMAL')):
    nt.nodes.active = node
    if typ == 'DIFFUSE': bk.use_pass_direct = bk.use_pass_indirect = False; bk.use_pass_color = True
    bpy.ops.object.bake(type=typ)
    img_.filepath_raw = os.path.join(TEX, img_.name+'.png'); img_.file_format = 'PNG'; img_.save(); print('BAKED', typ)
nt.links.new(nm.outputs[0], b.inputs['Normal'])
hi.hide_set(True); hi.hide_render = True
for i in (C, N): i.filepath = os.path.join(TEX, i.name+'.png')
bpy.ops.wm.save_mainfile(); print('DONE')
