# 아이콘의 마녀를 배경 없이 찍는다. 저장소 맨 위 폴더에서: blender -b --factory-startup -P 이파일 -- 결과.png
import sys,os
H=r'Docs/Art/모델/만들기/토끼거북이_앉기'; sys.path.insert(0,os.path.abspath(H)); sys.dont_write_bytecode=True
from stage import *
bpy.ops.wm.read_factory_settings(use_empty=True); c,s=setup(1024,1024); s.rotation_euler=(math.radians(50),0,math.radians(8))
C=os.getcwd()+r'/Assets/_Project/Art/Characters/Witch/'
bpy.ops.import_scene.fbx(filepath=C+'Char_Witch.fbx')
ms=[o for o in bpy.data.objects if o.type=='MESH']; arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
for a in bpy.data.actions: print('ACT',a.name,a.frame_range[:])
act=next((a for a in bpy.data.actions if 'idle' in a.name.lower()),None)
if act: arm.animation_data_create().action=act; arm.animation_data.action_slot=act.slots[0]; bpy.context.scene.frame_set(int(act.frame_range[0]))
bpy.context.view_layer.update()
for o in ms:
    print('MESH',o.name,[m.name for m in o.data.materials],o.dimensions[:])
    for i,m in enumerate(o.data.materials):
        t='T_Witch_Face_Happy' if 'face' in m.name.lower() else 'T_Witch_Color'
        o.data.materials[i]=emit(m.name+'x',(1,1,1),C+t+'.png')
dg=bpy.context.evaluated_depsgraph_get(); P=[]
for o in ms: e=o.evaluated_get(dg); P+=[e.matrix_world@v.co for v in e.data.vertices]
hi=[max(p[i] for p in P) for i in range(3)]; lo=[min(p[i] for p in P) for i in range(3)]; print('BOX',lo,hi)
h=hi[2]-lo[2]
for o in ms: outline(o,h*.0028/ max(o.matrix_world.to_scale()))
look(c,(.042,lo[1],.830),-9,180-10,.258); shot(os.path.abspath(sys.argv[sys.argv.index('--')+1]))
