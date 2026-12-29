# 1.5배로 키운 캐릭터가 진짜 탁자에 앉는 모습과 통로 폭을 확인한다
# blender -b --factory-startup -P seat.py -- 모델폴더 동작.blend 결과폴더 앉기|통로
import sys,os; A=sys.argv[sys.argv.index('--')+1:]; HEREW=os.path.dirname(os.path.abspath(__file__)); UP=os.path.abspath(HEREW+'/..'); sys.path.insert(0,UP); sys.dont_write_bytecode=True
from view import *
from view import bpy
K,STEP,SEAT_Y=1.5,.24,.62     # 배율, 발 디딘 자리에서 의자 가운데까지, 탁자 가운데에서 의자 가운데까지(m)
bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(960,800,False); sun.rotation_euler=(math.radians(50),0,math.radians(-30)); r=bpy.context.scene.render; bpy.context.scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.75,.68,.55,1)
def table(x,y):
    b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=CHAR+'/../Env/Shop/Prop_GuestTable.fbx')
    for o in [o for o in bpy.data.objects if o not in b]:
        o.location=(x,y,0); o.data.materials[0]=emit('t',(.42,.15,.05)); outline(o,.008/max(o.scale[0],1e-6))
def man(who,x,y,act,f,turn=0,face='Normal'):
    rig,m=guest(who,0,0,0,face=face)
    with bpy.data.libraries.load(os.path.abspath(A[1])) as (a,b): b.actions=[act]
    d=rig.animation_data_create(); d.action=b.actions[0]; d.action_slot=b.actions[0].slots[0]; bpy.context.scene.frame_set(f); P={p.name:p.matrix_basis.copy() for p in rig.pose.bones}; rig.animation_data_clear()
    for p in rig.pose.bones: p.matrix_basis=P[p.name]
    rig.scale=(K,)*3; rig.rotation_euler=(0,0,math.radians(turn)); rig.location=(x,y,0); bpy.context.view_layer.update()
    e=m.evaluated_get(bpy.context.evaluated_depsgraph_get()); V=[e.matrix_world@v.co for v in e.data.vertices]; print('RESULT',who,act,f,'가장 낮은 곳',round(min(v.z for v in V),3),'폭',round(max(v.x for v in V)-min(v.x for v in V),2),'위',round(max(v.z for v in V),2))
me=bpy.data.meshes.new('f'); me.from_pydata([(-20,-20,-.01),(20,-20,-.01),(20,20,-.01),(-20,20,-.01)],[],[(0,1,2,3)]); me.materials.append(emit('f',(.60,.36,.17))); bpy.context.scene.collection.objects.link(bpy.data.objects.new('f',me))
if A[3]=='앉기':
    L=[('Farmer','SitDown',1,'Normal'),('Farmer','SitDown',12,'Normal'),('Lady','SitDown',20,'Normal'),('Squirrel','SitIdle',1,'Happy'),('Lady','SitEat',18,'Eat'),('Mole','StandUp',12,'Normal')]
    for i,(w,a,f,e) in enumerate(L): table(0,i*4); man(w,0,i*4+SEAT_Y-STEP,a,f,0,e)
    # 옆에서 한 줄로: 탁자를 멀리 떨어뜨려 놓고 따로 찍는다
    for i in range(len(L)): r.resolution_x,r.resolution_y=480,480; look(c,(0,i*4+.35,1.0),6,270,2.3); shot(os.path.abspath(f'{A[2]}/앉기_{i}.png'))
else:
    for x in(0,3): table(x,0); table(x,3.4)
    man('Farmer',0,SEAT_Y-STEP,'SitIdle',1); man('Lady',3,SEAT_Y-STEP,'SitEat',18,face='Eat'); man('Squirrel',3,3.4+SEAT_Y-STEP,'SitIdle',1)
    man('Witch',1.5,.1,'Walk',4); man('OldMan',1.5,3.2,'Walk',10); r.resolution_x,r.resolution_y=1280,960; look(c,(1.5,1.6,.4),58,180,6.6); shot(os.path.abspath(f'{A[2]}/통로.png'))
