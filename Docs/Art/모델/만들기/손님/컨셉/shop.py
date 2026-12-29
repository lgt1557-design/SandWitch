# 가게 화면(쿼터뷰시안의 배경, 1920x1080) 위에 얹을 손님: blender -b --factory-startup -P shop.py -- 결과폴더 A|B|C
# 카메라는 게임과 같음: 아래로 58도, 15m, 세로 시야각 35도. 식탁은 가리개로만 쓴다
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lineup import *
k=ONLY[0]; bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(1920,1080); sun.rotation_euler=(math.radians(50),0,math.radians(-30))
a=math.radians(58); f=Vector((0,math.cos(a),-math.sin(a))); c.location=-f*15; c.rotation_euler=f.to_track_quat('-Z','Y').to_euler(); c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(35); T=math.tan(math.radians(17.5))/540
def at(px,py,z=0):
    d=f+Vector((1,0,0))*(px-960)*T+Vector((0,math.sin(a),math.cos(a)))*(540-py)*T; o=c.location; q=(z-o.z)/d.z; p=o+d*q; return p.x,p.y
import kit; kit.INK=.011
hold=bpy.data.materials.new('hold'); hold.use_nodes=True; t=hold.node_tree; t.nodes.clear(); u=t.nodes.new('ShaderNodeOutputMaterial'); h=t.nodes.new('ShaderNodeHoldout'); t.links.new(h.outputs[0],u.inputs[0])
tabs=[]; b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=CHAR+'/../Env/Shop/Prop_GuestTable.fbx'); o0=[o for o in bpy.data.objects if o not in b][0]; o0.data.materials[0]=hold
for i,p in enumerate(((811,188),(1130,188),(1443,188),(821,22),(1118,22),(1412,22))):
    o=o0 if i==0 else link(o0.copy()); o.location=(*at(*p,.764),0); tabs.append(o)
G=[(fn()) for fn in SETS[k]]
def food(x,y,z):
    r=sandwich(); r.location=(x,y,z); r.scale=(1.3,1.3,1.3)
t=[o.location for o in tabs]; BZ=.44
g=dict(zip(range(9),G)); FAR=.62
hide=lambda q:[setattr(o,'hide_render',True) for o in getattr(q,'held',[])]
g[0].pose(WALK,at(400,470),25)                      # 다람쥐: 걸어 들어옴
g[1].pose(STAND,at(590,400),20)                     # 두더지: 줄
def seat(q,i,dx,p,far=True,turn=0): hide(q); q.pose(p,(t[i].x+dx,t[i].y+((FAR if q.kind=='small' else .74) if far else -FAR)),turn if far else 180+turn,BZ if q.kind=='small' else BZ+.03)
seat(g[2],0,-.38,EAT); seat(g[3],0,.38,SIT); seat(g[4],1,-.1,EAT)
seat(g[5],2,.35,EAT); seat(g[6],2,-.38,SIT); g[7].pose(ANGRY,at(1590,470),-10); seat(g[8],1,-.3,SIT,far=False)
for q,z in((g[2],0),(g[4],0),(g[5],0)):
    w=q.rig.pose.bones['RightHand'].matrix.to_translation()+q.rig.pose.bones['LeftHand'].matrix.to_translation(); bpy.context.view_layer.update(); m=q.rig.matrix_world@(w/2); food(m.x,m.y-.06,m.z+.03)
shot(f'{OUT}{k}_가게손님.png')
# 그림자: 바닥에 눕힌 몸
sc=bpy.context.scene; dg=bpy.context.evaluated_depsgraph_get(); blk=emit('blk',(0,0,0),shade=None); blk.use_backface_culling=False; new=[]
for q in G:
    for o in q.all():
        if o.hide_render: continue
        for m in o.modifiers:
            if m.type=='SOLIDIFY': m.show_viewport=False
bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get()
for q in G:
    for o in q.all():
        if o.hide_render: continue
        me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); M=o.matrix_world
        for v in me.vertices: w=M@v.co; v.co=(w.x-w.z*.55,w.y+w.z*.18,.004)
        me.materials.clear(); me.materials.append(blk)
        for p in me.polygons: p.material_index=0
        new.append(link(bpy.data.objects.new('s',me)))
        
for o in sc.objects:
    if o.type=='MESH' and o not in new and o not in tabs: o.hide_render=True
shot(f'{OUT}{k}_가게그림자.png')
