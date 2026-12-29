# Env_Shop.fbx의 주방 바닥(Floor_Kitchen)에 합쳐져 있던 작은 탁자를 Pickup이라는 물체로 나눈다. 모양, UV, 재질은 그대로다
# blender -b --factory-startup -P split_pickup.py -- 원래.fbx 결과.fbx
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ME); sys.dont_write_bytecode = True
import bpy, numpy as np, bar_export, bar
src, out = map(os.path.abspath, sys.argv[sys.argv.index('--')+1:]); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
info = lambda: {o.name: (len(o.data.polygons), [tuple(round(f([(o.matrix_world @ v.co)[i] for v in o.data.vertices]), 3) for i in range(3)) for f in (min, max)]) for o in bpy.data.objects}
a = info(); assert 'Pickup' not in a, '이미 나뉘어 있음'
o = bpy.data.objects['Floor_Kitchen']; me = o.data; p = bar.ink.parts_of(me); z = np.array([(o.matrix_world @ v.co).z for v in me.vertices])
up = [q for q in range(p.max()+1) if z[p == q].max() > .1]; assert len(up) == 7, up
hit = np.isin(p, up); me.polygons.foreach_set('select', np.array([bool(hit[f.vertices[0]]) for f in me.polygons]))
me.vertices.foreach_set('select', hit); me.edges.foreach_set('select', np.array([bool(hit[e.vertices[0]]) for e in me.edges]))
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.separate(type='SELECTED'); bpy.ops.object.mode_set(mode='OBJECT')
n = next(x for x in bpy.data.objects if x.name not in a); n.name = n.data.name = 'Pickup'
bar_export.export(list(bpy.data.objects), out); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=out); b = info()
for k in b: print('RESULT', k, b[k], '같음' if a.get(k) == b[k] else '다름 ' + str(a.get(k)))
