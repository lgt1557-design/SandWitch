# 겁에 질린 토끼 장면. blender -b -P hare.py -- <폴더> <처음> <끝> <건너뛰기>
import bpy,sys,math,random
from mathutils import Vector
OUT,F0,F1,ST=sys.argv[-4],int(sys.argv[-3]),int(sys.argv[-2]),int(sys.argv[-1])
D='C:/Users/user/AppData/Local/Temp/claude/s/318543286315/scratchpad/die/';A='C:/SandWitch/SandWitch_Unity/Assets/_Project/Art/Characters/Hare/'
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;col=sc.collection
def mat(n,img=None,c=(1,1,1)):
    m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True
    if img: t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(img,check_existing=True);m.node_tree.nodes.active=t
    return m
bpy.ops.import_scene.fbx(filepath=A+'Char_Hare.fbx')
h=bpy.data.objects['Char_Hare'];rig=bpy.data.objects['Rig_Hare']
h.data.materials[0]=mat('b',A+'T_Hare_Color.png');fm=mat('f',A+'T_Hare_Face_Normal.png');h.data.materials[1]=fm
FACE={'n':bpy.data.images.load(A+'T_Hare_Face_Normal.png'),'s':bpy.data.images.load(D+'h/shock.png'),'t':bpy.data.images.load(D+'h/terror.png')}
if not rig.animation_data: rig.animation_data_create()
def act(n):
    a=bpy.data.actions['Rig_Hare|Rig_Hare|'+n];rig.animation_data.action=a
    if a.slots: rig.animation_data.action_slot=a.slots[0]
me=bpy.data.meshes.new('bg');me.from_pydata([(-1,0,-.5625),(1,0,-.5625),(1,0,.5625),(-1,0,.5625)],[],[(0,1,2,3)]);me.materials.append(mat('bg',D+'f/bgblur.png'));uv=me.uv_layers.new()
for l,c in zip(uv.data,((0,0),(1,0),(1,1),(0,1))): l.uv=c
bg=bpy.data.objects.new('bg',me);col.objects.link(bg)
cam=bpy.data.cameras.new('c');cam.sensor_width=36;cam.lens=50;cam.clip_start=.01;co=bpy.data.objects.new('c',cam);col.objects.link(co);sc.camera=co;co.rotation_euler=(math.pi/2,0,0)
sh=sc.display.shading;sc.render.engine='BLENDER_WORKBENCH';sh.light='FLAT';sh.color_type='TEXTURE';sh.show_object_outline=True;sh.object_outline_color=(.08,.05,.03)
sc.display.render_aa='8';sc.view_settings.view_transform='Standard';sc.render.resolution_x,sc.render.resolution_y=1280,720;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=92
piv=bpy.data.objects.new('piv',None);col.objects.link(piv);rig.parent=piv
IK=[]
for side,s in(('Left',1),('Right',-1)):   # 두 손을 입가로
    e=bpy.data.objects.new('ik'+side,None);col.objects.link(e);e.parent=piv;e.location=(s*.075,-.215,.475);c=rig.pose.bones[side+'ForeArm'].constraints.new('IK');c.target=e;c.chain_count=2;IK.append(c)
cl=lambda x:max(0,min(1,x));ss=lambda x:cl(x)**2*(3-2*cl(x))
for f in range(F0,F1,ST):
    t=f/24;r=random.Random(f)
    if t<.55: act('Run');sc.frame_set(1+int(f*1.15)%20)          # 의기양양하게 달리다가
    else: act('Walk');sc.frame_set(9)                          # 두 손을 모으고 얼어붙는다
    fm.node_tree.nodes.active.image=FACE['n' if t<.55 else 's' if t<1.0 else 't']
    hop=.10*math.sin(math.pi*cl((t-.55)/.22));k=0 if t<1.0 else .005+.004*cl((t-1.4)/.6)
    piv.location=(r.uniform(-k,k),0,hop+r.uniform(-k,k)*.4);
    for c in IK: c.influence=0 if t<.55 else ss((t-.62)/.2)
    bpy.context.view_layer.update();head=rig.matrix_world@rig.pose.bones['Head'].head
    z=ss((t-.95)/.22)*.55+.45*cl((t-1.17)/.9)*.35;d=2.3-1.35*z
    co.location=(0,-d,(head.z-hop)*1+.13+.02*(1-z));bg.location=(0,2,co.location.z);bg.scale=(1.9,)*3
    bpy.context.view_layer.update();sc.render.filepath=f'{D}h/{OUT}/{f:03d}.jpg';bpy.ops.render.render(write_still=True)
print('DONE')
