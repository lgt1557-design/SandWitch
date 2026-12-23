# 할머니 마녀 뼈대: VARCO Rig(0포인트, 손가락 포함)를 원본에 넣어 받은 파일에서 뼈대와 뼈 영향값을 줄인 모델로 옮긴다.
# 뼈 이름은 Mixamo식(mixamorig:*)으로 바꿔 불량배와 같은 동작을 쓸 수 있게 한다. w2_faces.py 다음에 실행.
import bpy
from mathutils import Matrix, Vector
SRC = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\할머니마녀_VARCO_뼈대.glb"
lo = bpy.data.objects['Char_Granny_Low']
old = bpy.data.objects.get('Rig_Granny')
if old: bpy.data.objects.remove(old)
before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=SRC)
new = [o for o in bpy.data.objects if o not in before]
arm = next(o for o in new if o.type == 'ARMATURE'); src = next(o for o in new if o.type == 'MESH' and o.vertex_groups)
arm.name = arm.data.name = 'Rig_Granny'
if arm.animation_data: arm.animation_data_clear()
F = ['Thumb', 'Index', 'Middle', 'Ring', 'Pinky']
def nm(n):
    if n.startswith('HandLoRA'):
        s, f = n.split('_')[2:4]; f = f[6:]
        n = ('Left' if s == 'L' else 'Right') + 'Hand' + F[int(f[0])] + str(int(f[1:] or 0) + 1)
    return n if n == 'Root' else 'mixamorig:' + n
for b in arm.data.bones: b.name = nm(b.name)            # 뼈 이름을 바꾸면 연결된 몸의 영향 그룹도 따라 바뀐다
arm.data.pose_position = 'REST'; bpy.context.view_layer.update()
lo.vertex_groups.clear()
for m in [m for m in lo.modifiers if m.type == 'ARMATURE']: lo.modifiers.remove(m)
for s in bpy.context.selected_objects: s.select_set(False)
for o in (src, lo): o.hide_set(False)
lo.select_set(True); src.select_set(True); bpy.context.view_layer.objects.active = src
bpy.ops.object.data_transfer(data_type='VGROUP_WEIGHTS', vert_mapping='POLYINTERP_NEAREST', layers_select_src='ALL', layers_select_dst='NAME', use_create=True)
src.select_set(False); bpy.context.view_layer.objects.active = lo
bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
lo.parent = arm; a = lo.modifiers.new('뼈대', 'ARMATURE'); a.object = arm; lo.modifiers.move(len(lo.modifiers) - 1, 0)
arm.data.pose_position = 'POSE'
for o in new:
    if o is not arm: bpy.data.objects.remove(o)
B = lambda n: arm.pose.bones['mixamorig:' + n]
def aim(n, d, roll=0):
    """뼈를 d 방향(모델 기준, 앞은 -Y)으로 돌린다. roll은 뼈 축 회전(도)."""
    import math
    p = B(n); bpy.context.view_layer.update(); m = p.matrix.copy(); h = m.to_translation(); d = Vector(d).normalized()
    cur = m.to_3x3() @ Vector((0, 1, 0))
    r = Matrix.Rotation(math.radians(roll), 3, d) @ cur.rotation_difference(d).to_matrix() @ m.to_3x3()
    p.matrix = Matrix.Translation(h) @ r.to_4x4(); bpy.context.view_layer.update()
def palm(s, k, d, out):
    """손을 d 방향으로 뻗고, 새끼손가락 쪽이 out을 향하게 손목을 돌린다(반은 아래팔이 나눠 돈다)."""
    import math
    d = Vector(d).normalized(); aim(s + 'Hand', d)
    w = B(s + 'HandPinky1').head - B(s + 'HandIndex1').head; w = (w - d * w.dot(d)).normalized()
    o = Vector(out); o = (o - d * o.dot(d)).normalized(); r = math.degrees(math.atan2(w.cross(o).dot(d), w.dot(o)))
    f = B(s + 'ForeArm'); fd = f.tail - f.head; aim(s + 'ForeArm', fd, r * .5); aim(s + 'Hand', d)
    w = B(s + 'HandPinky1').head - B(s + 'HandIndex1').head; w = (w - d * w.dot(d)).normalized()
    aim(s + 'Hand', d, math.degrees(math.atan2(w.cross(o).dot(d), w.dot(o)))); return round(r)
def sit():
    """조리대 건너편에 앉아 두 손을 조리대에 올린 기본 자세"""
    for p in arm.pose.bones: p.matrix_basis.identity()
    aim('Spine1', (0, -.10, 1)); aim('Neck', (0, -.18, 1)); aim('Head', (0, -.05, 1))
    for s, k in (('Left', 1), ('Right', -1)):
        aim(s + 'UpLeg', (.12*k, -1, -.03)); aim(s + 'Leg', (0, -.05, -1)); aim(s + 'Foot', (.05*k, -1, -.3))
        aim(s + 'Arm', (.42*k, -.30, -1)); aim(s + 'ForeArm', (-.35*k, -1, .12)); palm(s, k, (-.30*k, -1, -.05), (k, 0, 0))
no = [v.index for v in lo.data.vertices if not v.groups]
log = {'bones': len(arm.data.bones), 'groups': len(lo.vertex_groups), 'no_weight': len(no)}
