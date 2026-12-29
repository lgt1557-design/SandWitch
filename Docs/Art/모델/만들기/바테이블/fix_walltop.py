# 벽 위의 보와 회벽의 윗면이 같은 높이(3.0)라 두 색이 겹쳐 깜빡이던 것을 고친다: 회벽 윗면만 보 안쪽(2.9)으로 내린다
# blender -b --factory-startup -P fix_walltop.py -- 원래.fbx 결과.fbx
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ME); sys.dont_write_bytecode = True
import bpy, numpy as np, bar_export, bar
src, out = map(os.path.abspath, sys.argv[sys.argv.index('--')+1:]); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
P = lambda o: np.array([o.matrix_world @ v.co for v in o.data.vertices])
def info(): return {o.name: (len(o.data.polygons), P(o).min(0).round(3).tolist(), P(o).max(0).round(3).tolist()) for o in bpy.data.objects}
def tops(o):   # 윗면이 3.0인 덩어리: (보인가, 점 번호)
    c = P(o); p = bar.ink.parts_of(o.data)
    for q in range(p.max()+1):
        i = np.where(p == q)[0]; z = c[i, 2]
        if z.max() > 2.99: yield z.min() > 2.7, i[z > 2.99]
a = info()
for o in bpy.data.objects:
    if not o.name.startswith('Wall_'): continue
    t = list(tops(o)); print('RESULT', o.name, '보', sum(b for b, _ in t), '회벽', sum(not b for b, _ in t))
    if not any(b for b, _ in t): continue
    m = o.matrix_world.inverted()
    for beam, i in t:
        if beam: continue
        for k in i: w = o.matrix_world @ o.data.vertices[k].co; w.z = 2.9; o.data.vertices[k].co = m @ w
bar_export.export(list(bpy.data.objects), out); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=out); b = info()
print('RESULT 크기와 면 수가 그대로', a == b, [k for k in b if a.get(k) != b[k]])
for o in bpy.data.objects:
    if o.name.startswith('Wall_'): print('RESULT 고친 뒤', o.name, '회벽 남음', sum(not x for x, _ in tops(o)))
