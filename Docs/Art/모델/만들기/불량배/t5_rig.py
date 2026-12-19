# 불량배 뼈대 넣기 (Mixamo 자동 뼈대 → Blender)
# 앞 단계: t2_low.py 로 만든 Char_Thug_Body_Low 를 FBX로 내보내(소품 빼고, 질감 포함)
#          mixamo.com 에 올려 자동 뼈대(Standard Skeleton 65, 손가락 포함)를 넣고
#          FBX Binary / T-pose 로 받아 Docs/Art/모델/불량배_Mixamo.fbx 로 둠.
# 이 스크립트: 불량배.blend 를 연 상태에서 실행.
#   1) 받은 FBX를 Rigged 컬렉션으로 불러옴
#   2) Y-up 회전을 적용해 뼈대·몸 모두 회전 0으로 정리, 이름 정리
#   3) 재질을 원래 M_Thug 로 되돌림
#   4) Mixamo가 넣은 T자세 동작(Layer0)을 떼어 냄 (안 떼면 자세를 바꿔도 덮어씀)
#   5) 역할 소품을 뼈에 붙임 (지금 놓인 자리 그대로)
import bpy

FBX = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\불량배_Mixamo.fbx"

coll = bpy.data.collections.get("Rigged") or bpy.data.collections.new("Rigged")
if coll.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(coll)
bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children["Rigged"]

before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=FBX, automatic_bone_orientation=False)
new = [o for o in bpy.data.objects if o not in before]
arm = next(o for o in new if o.type == 'ARMATURE')
body = next(o for o in new if o.type == 'MESH')

bpy.ops.object.select_all(action='DESELECT')
arm.select_set(True); body.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

arm.name = arm.data.name = "Rig_Thug"
body.name = body.data.name = "Char_Thug_Body_Rigged"
old = body.data.materials[0]
body.data.materials[0] = bpy.data.materials["M_Thug"]
if old.users == 0:
    bpy.data.materials.remove(old)

if arm.animation_data:
    arm.animation_data.action = None

# 소품 → 뼈 (손에 쥐는 무기는 오른손, 활은 왼손, 방패·손목 가죽은 아래팔, 모자·깃털은 머리, 화살통은 등)
BONE = {
    "Prop_Thug_Club": "RightHand", "Prop_Thug_SpikedClub": "RightHand", "Prop_Thug_Dagger": "RightHand",
    "Prop_Thug_Bow": "LeftHand", "Prop_Thug_Shield": "LeftForeArm",
    "Prop_Thug_Wrap_L": "LeftForeArm", "Prop_Thug_Wrap_R": "RightForeArm",
    "Prop_Thug_Helmet": "Head", "Prop_Thug_Feather": "Head", "Prop_Thug_Quiver": "Spine2",
}
for name, bone in BONE.items():
    o = bpy.data.objects[name]
    mw = o.matrix_world.copy()
    o.parent = arm
    o.parent_type = 'BONE'
    o.parent_bone = "mixamorig:" + bone
    o.matrix_world = mw
