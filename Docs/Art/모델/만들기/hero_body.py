# 주인공 기본 몸: VARCO 원본(glb)의 머리를 키워 4.5등신으로 맞추고, 키 1.75m(임시), 발바닥 가운데를 기준점으로 저장한다
# 실행: blender -b --factory-startup -P hero_body.py -- 원본.glb 결과.blend [머리배율]
import bpy, sys
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]
src, dst = a[:2]; K = float(a[2]) if len(a) > 2 else 1.22
HEIGHT = 1.75  # TODO(임시): 그레이박스 플레이어 키에 맞춰 다시 정한다
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
bpy.ops.import_scene.gltf(filepath=src)
o = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
w = o.matrix_world.copy(); o.parent = None
o.data.transform(w); o.matrix_world.identity()
v = o.data.vertices
lo = min(p.co.z for p in v); H = max(p.co.z for p in v) - lo
neck = [p.co for p in v if .835 < (p.co.z-lo)/H < .85]
cx = sum(p.x for p in neck)/len(neck); cy = sum(p.y for p in neck)/len(neck)
piv = Vector((cx, cy, lo + .81*H))
for p in v:
    # 턱은 앞으로 나와 있어 앞쪽일수록 낮은 곳부터 머리로 본다
    t = (p.co.z-lo)/H - .6*(p.co.y-cy)/H
    s = min(1, max(0, (t-.79)/.045)); s = s*s*(3-2*s)
    if abs(p.co.x-cx) > .16*H: s = 0
    p.co = p.co.lerp(piv + (p.co-piv)*K, s)
lo = min(p.co.z for p in v); H = max(p.co.z for p in v) - lo
for p in v: p.co = Vector((p.co.x-cx, p.co.y-cy, p.co.z-lo)) * (HEIGHT/H)
o.data.update(); o.data.polygons.foreach_set('use_smooth', [True]*len(o.data.polygons))
o.name = o.data.name = 'Char_HeroBody_A'
for x in list(bpy.data.objects):
    if x != o: bpy.data.objects.remove(x)
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=dst, compress=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.gltf(filepath=dst.replace('.blend', '_tmp.glb'))
