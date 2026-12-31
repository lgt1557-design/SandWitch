# 사용자가 고른 만드는 동작(B 섞고 톡톡, 2026-12-31)을 Cook으로, 쉴 때의 자세를 CookRest로 뼈대에 더하고 FBX를 뽑는다. 다른 동작은 건드리지 않는다. 다시 돌리면 이 둘만 새로 만든다
#   blender -b Docs/Art/모델/거북이_뼈대.blend -P Docs/Art/모델/만들기/거북이/cook_bake.py -- 결과.blend 결과.fbx
import bpy, sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import cook as ck
out, fbx = map(os.path.abspath, sys.argv[sys.argv.index('--')+1:][:2]); rig, mesh = bpy.data.objects['Rig_Turtle'], bpy.data.objects['Char_Turtle']; ad = rig.animation_data; was = ad.action, bpy.context.scene.frame_current; ad.action = None; body = ck.Body(rig, mesh)
for name, count, f in (('Cook', *ck.COOK['B'][1:]), ('CookRest', 48, ck.rest)):
    if name in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[name])
    a = bpy.data.actions.new(name); a.use_fake_user = True; ad.action = a; last = {}
    for i in range(count+1):
        body.pose(f(i/count))
        for b in rig.pose.bones:
            q = b.rotation_quaternion.copy()
            if b.name in last and q.dot(last[b.name]) < 0: b.rotation_quaternion = q = -q      # 같은 회전의 부호가 뒤집혀 한 칸 튀지 않게
            last[b.name] = q; [b.keyframe_insert(c, frame=i+1) for c in ('location', 'rotation_quaternion', 'scale')]
    ad.action = None
ad.action = was[0]; bpy.context.scene.frame_set(was[1]); bpy.ops.wm.save_as_mainfile(filepath=out)
for o in bpy.context.selected_objects: o.select_set(False)
rig.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0, path_mode='STRIP')
print('RESULT', [(a.name, a.frame_range[:]) for a in bpy.data.actions])
