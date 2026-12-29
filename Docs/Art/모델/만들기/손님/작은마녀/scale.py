# 캐릭터와 가구의 비율 비교: blender -b --factory-startup -P scale.py -- 모델폴더 x 결과폴더 이름 캐릭터배율 가구배율 화면폭
import sys,os; A=sys.argv[sys.argv.index('--')+1:]; UP=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); sys.path.insert(0,UP); sys.dont_write_bytecode=True
from view import *
from view import bpy
name,K,F,W=A[3],float(A[4]),float(A[5]),float(A[6]); bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(960,800,False); sun.rotation_euler=(math.radians(50),0,math.radians(-30)); r=bpy.context.scene.render; bpy.context.scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.75,.68,.55,1); ENV=CHAR+'/../Env/Shop/'
def prop(f,x,y,col,tex=None):
    b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=ENV+f+'.fbx')
    for o in [o for o in bpy.data.objects if o not in b]:
        if o.parent is None: o.location=(x,y,0); o.rotation_mode='XYZ'; o.rotation_euler.z+=math.pi if f=='Prop_Bar' else 0; o.scale=[s*F for s in o.scale]
        if o.type=='MESH':
            for i in range(max(1,len(o.data.materials))):
                m=emit(f+str(i),col,tex)
                if o.data.materials: o.data.materials[i]=m
                else: o.data.materials.append(m)
            outline(o,.008/max(o.scale[0],1e-6)*F)
def man(who,x,y,act,f,turn=0,face='Normal',sit=False):
    rig,m=guest(who,0,0,0,face=face)
    with bpy.data.libraries.load(f'{src}/Farmer.blend') as (a,b): b.actions=[act]
    d=rig.animation_data_create(); d.action=b.actions[0]; d.action_slot=b.actions[0].slots[0]; bpy.context.scene.frame_set(f); P={p.name:p.matrix_basis.copy() for p in rig.pose.bones}; rig.animation_data_clear()
    for p in rig.pose.bones: p.matrix_basis=P[p.name]
    rig.scale=(K,)*3; rig.rotation_euler=(0,0,math.radians(turn)); rig.location=(x,y,(.42*F-.42*K) if sit else 0)
for y0,y1,col in((-9,-.75,(.60,.36,.17)),(-.75,9,(.50,.46,.38))):
    me=bpy.data.meshes.new('f'); me.from_pydata([(-9,y0,-.01),(9,y0,-.01),(9,y1,-.01),(-9,y1,-.01)],[],[(0,1,2,3)]); me.materials.append(emit('f'+str(y0),col)); o=bpy.data.objects.new('f',me); bpy.context.scene.collection.objects.link(o)
prop('Prop_Bar',0,0,(.75,.46,.20)); ty=-.45*F-1.25*max(F,K*.62)-.35; prop('Prop_GuestTable',-.75*F,ty,(.42,.15,.05))
man('Witch',.1,.45*F+.32*K,'Idle',1); man('Lady',-.75*F-.02,ty+.66*F-.26*K,'SitIdle',1,sit=True); man('Farmer',.95*max(F,K*.8),ty-.1,'Walk',4,-25)
bpy.context.view_layer.update(); r.resolution_x,r.resolution_y=960,800; look(c,(.05,ty*.30,.45*max(F,K*.6)),58,180,W); shot(os.path.abspath(f'{A[2]}/비율_{name}_게임.png'))
r.resolution_y=420; look(c,(0,ty*.36,.85*max(F,K*.7)),6,270,W); shot(os.path.abspath(f'{A[2]}/비율_{name}_옆.png'))
