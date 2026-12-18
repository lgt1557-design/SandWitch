# 불량배 면 수 줄이기: Char_Thug_Body(약 50만)는 그대로 두고 Low 컬렉션에 Char_Thug_Body_Low를 만든다.
# 예산: 캐릭터 한 명 삼각형 3만(사용자 결정 2026-12-18). 몸+옷이 한 덩어리라 2.5만, 남는 5천은 역할 소품 몫.
# VARCO 모형은 겉면이 겹겹이고 꼭짓점이 갈라져 있어 바로 줄이면 면이 조각난다(시도해 봄).
# 그래서 1) 복셀로 겉면을 한 겹으로 다시 짜고 2) 고르게 줄인다. 질감은 t3에서 원본으로부터 구워 옮긴다.
# 실행: blender -b 불량배.blend -P t2_low.py -- [목표삼각형] [복셀 크기 m]
import bpy, sys
A = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
TGT = int(A[0]) if A else 25000; VOX = float(A[1]) if len(A) > 1 else .003
src = bpy.data.objects['Char_Thug_Body']; ln = 'Char_Thug_Body_Low'
col = bpy.data.collections.get('Low') or bpy.data.collections.new('Low')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
if ln in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[ln])
me = src.data.copy(); me.name = ln; o = bpy.data.objects.new(ln, me); col.objects.link(o); o.matrix_world = src.matrix_world
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
bpy.context.view_layer.objects.active = o
for s in bpy.context.selected_objects: s.select_set(False)
o.select_set(True)
r = o.modifiers.new('다시짜기', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = VOX; r.adaptivity = 0
bpy.ops.object.modifier_apply(modifier=r.name)
me = o.data; me.calc_loop_triangles(); n0 = len(me.loop_triangles); print('VOXEL', n0)
d = o.modifiers.new('줄이기', 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.ratio = TGT/n0; d.use_symmetry = True; d.symmetry_axis = 'X'
bpy.ops.object.modifier_apply(modifier=d.name)
bpy.ops.object.shade_smooth()
o.data.calc_loop_triangles(); print('LOW', n0, '->', len(o.data.loop_triangles))
src.hide_set(True); src.hide_render = True
bpy.ops.wm.save_mainfile()
