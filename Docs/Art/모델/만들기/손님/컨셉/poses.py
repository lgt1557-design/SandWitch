# 같은 동작을 여러 손님에게 입혀 본 표: 줄마다 손님, 칸마다 동작. blender -b --factory-startup -P poses.py -- 결과폴더
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cast import *
OUT=sys.argv[sys.argv.index('--')+1]+'/'
bpy.ops.wm.read_factory_settings(use_empty=True); c,s=setup(2000,1180); s.rotation_euler=(math.radians(50),0,math.radians(-30))
for col,(p,seat) in enumerate(((WALK,None),(SIT,.44),(EAT,.44),(ANGRY,None))):
    for row,f in enumerate((mole,cat,lambda:farmer('small'),lambda:sally('small'))):
        g=f(); x=col*3.6+(row)*.86
        if seat or p is ANGRY: [setattr(o,'hide_render',True) for o in getattr(g,'held',[])]
        g.pose(p,(x,0),20 if col in(0,3) else 12,seat); bpy.context.view_layer.update()
        if seat: shape('b',[(x+i*.33,j*.2+.06,k) for k in(.36,.44) for i,j in((-1,-1),(1,-1),(1,1),(-1,1))],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],hx('A8673C'),.006)
        if p is EAT:
            w=(g.rig.pose.bones['RightHand'].matrix.to_translation()+g.rig.pose.bones['LeftHand'].matrix.to_translation())/2; m=g.rig.matrix_world@w; r=sandwich(); r.location=(m.x,m.y-.07,m.z+.03); r.scale=(1.3,)*3
r=bpy.context.scene.render; r.resolution_x=2800; r.resolution_y=360; look(c,(6.75,0,.62),35,180,14.4); shot(OUT+'동작.png')
