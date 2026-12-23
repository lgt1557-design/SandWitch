# 할머니 마녀를 Unity용 FBX로 내보낸다. w3_rig.py 다음에 같은 Blender에서 실행(sit 함수가 있어야 한다).
# 미리보기용 외곽선은 빼고 재질은 몸·얼굴 두 칸만. 지금은 앉은 자세(Sit) 한 장짜리 동작만 들어간다.
import bpy, os, shutil
OUT = r"C:\SandWitch\SandWitch_Unity\Assets\_Project\Art\Characters\Granny"; TEX = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\질감"
os.makedirs(OUT, exist_ok=True)
for f in os.listdir(TEX):
    if f.startswith('T_Granny_'): shutil.copy2(os.path.join(TEX, f), OUT)
arm = bpy.data.objects['Rig_Granny']; lo = bpy.data.objects['Char_Granny_Low']
sit()
old = bpy.data.actions.get('Sit')
if old: bpy.data.actions.remove(old)
arm.animation_data_create(); act = bpy.data.actions.new('Sit'); arm.animation_data.action = act
for p in arm.pose.bones:
    p.rotation_mode = 'QUATERNION'
    for f in (1, 2):
        for ch in ('location', 'rotation_quaternion', 'scale'): p.keyframe_insert(ch, frame=f)
others = [(a, a.name) for a in bpy.data.actions if a is not act]
me = lo.data.copy(); idx = [p.material_index for p in me.polygons]; me.materials.clear()
for n in ('M_Granny_Body', 'M_Granny_Face'): me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
me.polygons.foreach_set('material_index', idx)
ex = bpy.data.objects.new('Char_Granny', me); bpy.context.scene.collection.objects.link(ex)
for g in lo.vertex_groups: ex.vertex_groups.new(name=g.name)      # 영향값은 메시에 들어 있다
ex.parent = arm; ex.modifiers.new('뼈대', 'ARMATURE').object = arm
sc = bpy.context.scene; se = (sc.frame_start, sc.frame_end); sc.frame_start, sc.frame_end = 1, 2
for s in bpy.context.selected_objects: s.select_set(False)
arm.select_set(True); ex.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Char_Granny.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='FACE', add_leaf_bones=False,
    use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    path_mode='STRIP')
sc.frame_start, sc.frame_end = se; bpy.data.objects.remove(ex)
log = {'files': {f: os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT)}, 'mats': sorted(set(idx))}
