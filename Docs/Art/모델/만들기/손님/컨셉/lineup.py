# 나란히 세운 비교: blender -b --factory-startup -P lineup.py -- 결과폴더
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cast import *
OUT=sys.argv[sys.argv.index('--')+1]+'/'; ONLY=sys.argv[sys.argv.index('--')+2:]
def real(f,x,tex,hide=()):
    b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=CHAR+f)
    n=[o for o in bpy.data.objects if o not in b]; r=next(o for o in n if o.type=='ARMATURE'); r.animation_data_clear()
    for b in r.data.bones: b.name=b.name.replace('mixamorig:','')
    for p in r.pose.bones: p.matrix_basis.identity()
    for o in n:
        for g in o.vertex_groups: g.name=g.name.replace('mixamorig:','')
        if o.type=='MESH': toon(o,[CHAR+t for t in tex(o)],INK)
    if 'Root' not in r.data.bones:
        bpy.context.view_layer.objects.active=r; bpy.ops.object.mode_set(mode='EDIT'); e=r.data.edit_bones; q=e.new('Root'); q.head=(0,0,.5); q.tail=(0,0,.6); e['Hips'].parent=q; bpy.ops.object.mode_set(mode='OBJECT')
    m=next(o for o in n if o.type=='MESH' and('Body' in o.name or 'Hare' in o.name or 'Turtle' in o.name)); Body(r,m).pose(STAND); r.location.x=x
def refs(x):
    real('/Hero/Char_Hero_Day.fbx',x,lambda o:[f"/Hero/T_Hero_{'Body' if 'Body' in o.name else 'Head' if 'Head' in o.name else 'DayCloth'}_Color.png"])
    real('/Hare/Char_Hare.fbx',x+.85,lambda o:['/Hare/T_Hare_Color.png','/Hare/T_Hare_Face_Normal.png']); real('/Turtle/Char_Turtle.fbx',x+1.5,lambda o:['/Turtle/T_Turtle_Color.png','/Turtle/T_Turtle_Face_Normal.png'])
N=[sally,emma,lucy,merchant]
SETS={'A':[squirrel,mole,bear,cat,sheep]+[lambda f=f:f('small') for f in N],'B':[squirrel,mole]+[lambda f=f:f('small') for f in[farmer,lady,oldman]+N],'C':[squirrel,mole]+[lambda f=f:f('tall') for f in[farmer,lady,oldman]+N]}
if __name__=='__main__':
    for k,L in SETS.items():
        if ONLY and k not in ONLY: continue
        bpy.ops.wm.read_factory_settings(use_empty=True); c,s=setup(2400,560); s.rotation_euler=(math.radians(50),0,math.radians(-30)); refs(0); x=2.5
        for f in L:
            g=f(); g.pose(STAND,(x,0),8 if g.kind=='small' else 0); x+=.85 if g.kind=='small' else .95
        W=x+.2; r=bpy.context.scene.render; r.resolution_x=2400; r.resolution_y=int(2400*2.1/W)
        # 화면 오른쪽이 +x가 되게 앞(-y)에서 본다
        look(c,((x-.5)/2-.15,0,.92),6,180,W); shot(f'{OUT}{k}_앞.png'); r.resolution_y=int(2400*1.75/W); look(c,((x-.5)/2-.15,0,.70),58,180,W); shot(f'{OUT}{k}_위.png')
