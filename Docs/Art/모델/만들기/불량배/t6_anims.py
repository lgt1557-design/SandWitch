# 불량배 동작 불러오기 (Mixamo → Blender)
# 동작 파일: Docs/Art/모델/동작/불량배/*.fbx  (Mixamo에서 불량배 몸에 맞춰 받은 것, 몸 없이 동작만, 30fps)
#   공용: Idle(대기), Hit(맞기), Death(쓰러지기), StepLeft/StepRight(옆걸음)
#   역할: Shield_Attack(몽둥이 휘두르기), Shield_Block(방패 들기, 반복),
#         MeleeA_Attack(못 몽둥이 내려치기), MeleeB_Attack(단검 찌르기),
#         Bow_Draw(화살 당기기) → Bow_Release(쏘기)
#   출처 묶음: Pro Melee Axe Pack, Sword and Shield Pack, Pro Longbow Pack, Stabbing(단품)
# 불량배.blend 를 연 상태에서 실행하면 각 파일의 동작을 Thug_<파일이름> 액션으로 넣는다.
# 뼈 이름(mixamorig:*)이 Rig_Thug 와 같아서 그대로 걸면 된다.
import bpy, os

D = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\동작\불량배"

for f in sorted(os.listdir(D)):
    if not f.endswith(".fbx"):
        continue
    name = "Thug_" + f[:-4]
    old = bpy.data.actions.get(name)
    if old:
        bpy.data.actions.remove(old)
    before_objs, before_acts = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=os.path.join(D, f), automatic_bone_orientation=False)
    act = next(a for a in bpy.data.actions if a not in before_acts)
    act.name = name
    act.use_fake_user = True
    for o in [o for o in bpy.data.objects if o not in before_objs]:
        data = o.data
        bpy.data.objects.remove(o)
        if isinstance(data, bpy.types.Armature) and data.users == 0:
            bpy.data.armatures.remove(data)
