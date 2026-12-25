# 게임용: 뼈대 + 앉은 자세(Sit) 동작을 FBX로
import bpy,sys,os
S=os.getcwd().replace('\\','/'); OUT=sys.argv[-1]; o=bpy.data.objects['Char_Witch']; arm=o.parent; me=o.data
import numpy as np
MI=np.empty(len(me.polygons),np.int32); me.polygons.foreach_get('material_index',MI); me.materials.clear()
for n in ('M_Witch_Body','M_Witch_Face'): me.materials.append(bpy.data.materials.new(n))
me.polygons.foreach_set('material_index',MI); print('LOG face',int(MI.sum()))
for a in ('smooth_n','col','part'):
    if a in me.attributes: me.attributes.remove(me.attributes[a])
import bmesh
bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.sort_elements(type='MATERIAL',elements={'FACE'}); bpy.ops.object.mode_set(mode='OBJECT'); print('LOG first',me.polygons[0].material_index,me.polygons[-1].material_index)
o.name='Char_Witch'; arm.animation_data_clear()
for b in arm.pose.bones:
    b.rotation_mode='QUATERNION'
    for f in (1,31):
        for p in ('location','rotation_quaternion','scale'): b.keyframe_insert(p,frame=f)
arm.animation_data.action.name='Sit'; bpy.context.scene.frame_start=1; bpy.context.scene.frame_end=31
for q in bpy.context.selected_objects: q.select_set(False)
o.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active=arm
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,mesh_smooth_type='OFF',axis_forward='-Z',axis_up='Y'); print('LOG export',len(me.polygons),len(me.vertices))
