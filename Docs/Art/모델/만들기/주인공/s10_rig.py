# 주인공 뼈대·무게·동작 (Mixamo → Blender), 주인공_낮옷.blend 에서 실행
# 앞 단계(브라우저):
#   Char_Hero_Body_Low + Char_Hero_Head_Low 를 합친 사본을 OBJ로 내보냄
#     - FBX로 올리면 Mixamo가 "이미 뼈대가 있다"며 거절해서 OBJ를 씀
#     - OBJ는 단위 정보가 없어 Mixamo가 cm로 읽음 → global_scale=100 으로 내보내야 크기가 맞음
#     - 쓸모없는 속성(skin, m1, m2, rest, vis, AO)은 지우고 내보냄
#   mixamo.com 에 올려 관절 표시 → Standard Skeleton → FBX Binary / T-pose 로 받음
#   → Docs/Art/모델/주인공_Mixamo.fbx
#   주인공은 손가락이 붙어 있어서 Mixamo가 검지 하나(Index1~4)만 만들었다(엄지 없음).
# 동작: Docs/Art/모델/동작/주인공/Idle.fbx(Breathing Idle), Walk.fbx(Standard Walk, In Place), 몸 없이 30fps
import bpy, os
from mathutils import Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

FBX = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\주인공_Mixamo.fbx"
ANIM = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\동작\주인공"

# 1) 뼈대 불러오기 → 회전·크기 적용 → 원래 몸 자리로 옮김
coll = bpy.data.collections.get("Rigged") or bpy.data.collections.new("Rigged")
if coll.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(coll)
bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children["Rigged"]
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=FBX, automatic_bone_orientation=False)
new = [o for o in bpy.data.objects if o not in before]
arm = next(o for o in new if o.type == 'ARMATURE')
src = next(o for o in new if o.type == 'MESH')
bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True); src.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
arm.name = arm.data.name = "Rig_Hero"
src.name = "Hero_WeightSource"
if arm.animation_data:
    arm.animation_data.action = None
# 받은 모형이 원래 자리에서 어긋나 있으면 꼭짓점 중심을 맞춰 옮긴다 (2026-12-19에는 어긋나지 않았음)
def center(objs):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    return sum(pts, pts[0] * 0) / len(pts)
off = center([bpy.data.objects["Char_Hero_Body_Low"], bpy.data.objects["Char_Hero_Head_Low"]]) - center([src])
if off.length > 0.001:
    T = Matrix.Translation(off)
    arm.data.transform(T); src.data.transform(T)

# 2) 무게 옮기기: 머리·몸은 가장 가까운 꼭짓점, 옷은 가장 가까운 면에서 섞어서. 한 꼭짓점에 뼈 4개까지
names = [g.name for g in src.vertex_groups]
W = [{names[g.group]: g.weight for g in v.groups if g.weight > 1e-4} for v in src.data.vertices]
verts = [src.matrix_world @ v.co for v in src.data.vertices]
polys = [list(p.vertices) for p in src.data.polygons]
bvh = BVHTree.FromPolygons(verts, polys)
kd = KDTree(len(verts))
for i, p in enumerate(verts):
    kd.insert(p, i)
kd.balance()

def weights_at(p, exact):
    if exact:
        return W[kd.find(p)[1]]
    loc, _, fi, _ = bvh.find_nearest(p)
    acc, tot = {}, 0.0
    for vi in polys[fi]:
        w = 1.0 / max((verts[vi] - loc).length, 1e-5)
        tot += w
        for k, val in W[vi].items():
            acc[k] = acc.get(k, 0) + val * w
    return {k: v / tot for k, v in acc.items()}

PARTS = {"Char_Hero_Body_Low": True, "Char_Hero_Head_Low": True,
         "Cloth_Hero_Shirt_Low": False, "Cloth_Hero_Pants_Low": False,
         "Cloth_Hero_Shoes_Low": False, "Cloth_Hero_Apron_Low": False}
HEAD_ONLY = ["Cloth_Hero_Bandana_Low", "Char_Hero_Hair"]  # 머리뼈 하나에 통째로
for n, exact in PARTS.items():
    o = bpy.data.objects[n]
    o.vertex_groups.clear()
    groups = {}
    for v in o.data.vertices:
        top = sorted(weights_at(o.matrix_world @ v.co, exact).items(), key=lambda kv: -kv[1])[:4]
        s = sum(w for _, w in top) or 1
        for k, w in top:
            g = groups.get(k) or groups.setdefault(k, o.vertex_groups.new(name=k))
            g.add([v.index], w / s, 'REPLACE')
for n in HEAD_ONLY:
    o = bpy.data.objects[n]
    o.vertex_groups.clear()
    o.vertex_groups.new(name="mixamorig:Head").add(range(len(o.data.vertices)), 1.0, 'REPLACE')
for n in list(PARTS) + HEAD_ONLY:
    o = bpy.data.objects[n]
    mw = o.matrix_world.copy()
    o.parent = arm
    o.matrix_world = mw
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']:
        o.modifiers.remove(m)
    o.modifiers.new("Armature", 'ARMATURE').object = arm
src.hide_set(True); src.hide_render = True

# 3) 동작: Hero_<파일이름> 액션. 주인공 동작은 이동값이 cm로 들어와서 0.01배 한다
def fcurves(a):
    if len(getattr(a, "fcurves", [])) > 0:
        return list(a.fcurves)
    return [f for l in a.layers for s in l.strips for cb in s.channelbags for f in cb.fcurves]

for f in sorted(os.listdir(ANIM)):
    if not f.endswith(".fbx"):
        continue
    name = "Hero_" + f[:-4]
    if bpy.data.actions.get(name):
        bpy.data.actions.remove(bpy.data.actions[name])
    bo, ba = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ANIM, f), automatic_bone_orientation=False)
    act = next(a for a in bpy.data.actions if a not in ba)
    act.name = name
    act.use_fake_user = True
    for fc in fcurves(act):
        if fc.data_path.endswith("location"):
            for k in fc.keyframe_points:
                k.co[1] *= 0.01; k.handle_left[1] *= 0.01; k.handle_right[1] *= 0.01
    for o in [o for o in bpy.data.objects if o not in bo]:
        d = o.data
        bpy.data.objects.remove(o)
        if isinstance(d, bpy.types.Armature) and d.users == 0:
            bpy.data.armatures.remove(d)
