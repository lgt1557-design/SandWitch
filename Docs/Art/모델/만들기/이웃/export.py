# 확정한 이웃을 게임용 FBX로 저장한다(본체와 소품, 같은 뼈대. 동작은 AC_Guest를 함께 쓴다): blender -b 이웃.blend -P export.py -- 결과.fbx
import bpy,sys,os
rig=bpy.data.objects['Rig_Guest']; bpy.ops.object.select_all(action='DESELECT')
for o in [rig,*rig.children]: o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=os.path.abspath(sys.argv[-1]),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
print('RESULT',[o.name for o in rig.children])
