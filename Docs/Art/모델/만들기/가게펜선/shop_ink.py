# 가게 펜 선 시안: 지금 Lunch 씬과 같은 배치·카메라·빛으로 그린다. 게임의 모델을 그대로 읽는다
# blender -b --factory-startup -P shop_ink.py -- 결과.png 지금|A|B|C [가로 픽셀] [wide|table|wall]
import sys, os; ME=os.path.dirname(os.path.abspath(__file__)); UP=os.path.join(ME,'..','손님'); sys.path[:0]=[UP,ME]; sys.dont_write_bytecode=True
A=sys.argv[sys.argv.index('--')+1:]; OUT,LOOK=os.path.abspath(A[0]),A[1]; RES=int(A[2]) if len(A)>2 else 1920; SHOT=A[3] if len(A)>3 else 'wide'
sys.argv=['x','--',os.path.join(ME,'..','..','손님'),OUT,'none']
from view import *
from view import bpy
from mathutils import Quaternion
import numpy as np, ink_atlas as ink
from styles import S
R=os.path.abspath(ART+'/../../Assets/_Project/Art'); bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; c,sun=setup(RES,RES*9//16,False)
U=lambda x,y,z: Vector((-x,-z,y))      # Unity 자리 -> Blender 자리
q=Quaternion((.22957532,.11950935,.85678667,-.44601488)); d=q@Vector((0,0,1)); sun.rotation_euler=U(*d).to_track_quat('-Z','Y').to_euler(); sun.data.use_shadow=True; sun.data.angle=0; sun.data.energy=math.pi; sc.eevee.taa_render_samples=32
try: sc.eevee.use_shadow_jitter_viewport=False; sun.data.shadow_maximum_resolution=.002
except Exception: pass
a=math.radians(58); F=Vector((0,math.cos(a),-math.sin(a))); c.rotation_euler=F.to_track_quat('-Z','Y').to_euler(); c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(35); c.location=U(-12.6,12.720721,-11.301211)
if SHOT=='table': c.location=U(-15.6,0.4,-20.4)-F*5
if SHOT=='wall': c.location=U(-21,0.9,-18)-F*7
def toonmat(name,img,line,edge=.15):
    m=emit(name,(1,1,1),None,shade=(.62,.62,.66),edge=edge); t=m.node_tree; i=t.nodes.new('ShaderNodeTexImage'); i.image=img
    ys=[n for n in t.nodes if n.type=='MIX']; col=next(n for n in ys if tuple(round(x,2) for x in n.inputs[7].default_value)[:3]==(1,1,1) and not n.inputs[7].is_linked); t.links.new(i.outputs[0],col.inputs[6])
    ramp=next(n for n in t.nodes if n.type=='VALTORGB'); ramp.color_ramp.elements[0].color=(.62*.93,.62*.93,.66*.95,1); ramp.color_ramp.elements[1].color=(1,1,1,1)
    gain=t.nodes.new('ShaderNodeMix'); gain.data_type='RGBA'; gain.blend_type='MULTIPLY'; gain.inputs[0].default_value=1; gain.inputs[7].default_value=(1.4,1.28,1.1,1)
    lit=t.nodes.new('ShaderNodeMix'); lit.data_type='RGBA'; e=next(n for n in t.nodes if n.type=='EMISSION'); old=e.inputs[0].links[0].from_socket
    ramp.color_ramp.elements[0].color=(.62,.62,.66,1); ramp.color_ramp.elements[1].color=(1.4,1.28,1.1,1); return m
def litmat(name,img):                     # 지금 게임: Unity 기본 재질(부드러운 명암)
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=1; b.inputs['Specular IOR Level'].default_value=0; i=m.node_tree.nodes.new('ShaderNodeTexImage'); i.image=img; m.node_tree.links.new(i.outputs[0],b.inputs[0]); return m
KIND={'Food_veg':'keep','Floor_Hall':'floor_wood','Floor_Kitchen':'floor_stone','Signs':'keep','Lamps':'keep','Prop_BreadShelf':'food','Prop_Pantry':'food'}
CACHE=os.environ.get('INK_CACHE'); LINE=.0105 if SHOT=='wide' else .006
def bring_in(path,keep=lambda n:True):
    before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=R+'/'+path); L=[o for o in bpy.data.objects if o not in before]
    for o in L:
        if o.type=='MESH' and not keep(o.name): bpy.data.objects.remove(o)
    return [o for o in bpy.data.objects if o not in before]
def dress(o,tex):
    n=o.name.split('.')[0]; n='Food_veg' if n.startswith('Food_veg') else n; img=bpy.data.images.load(R+'/'+tex,check_existing=True); kind=KIND.get(n,'wall' if n.startswith('Wall') else 'prop')
    if LOOK=='지금': o.data.materials[0]=litmat(n,img); return
    if kind!='keep': img=ink.repaint(o,img,S[LOOK],kind,4096 if n.startswith('Floor') else None,seed=sum(map(ord,n)),cache=os.path.join(CACHE,n+'.npz') if CACHE else None)
    o.data.materials[0]=toonmat(n,img,0)
    if not n.startswith('Floor'): outline(o,LINE)
HOME=U(-14,0,-18.3)
for o in bring_in('Env/Shop/Env_Shop.fbx',lambda n:n not in('Wall_Back','Wall_Mid','Floor_Back','Lamps','Pickup')):
    if o.type!='MESH': continue
    dress(o,f'Env/Shop/T_Shop_{o.name}_Color.png'); o.location+=HOME
PLACE={'PackTable':[(3,1.8,0)],'OvenTools':[(.4,8.7,180)],'ChopBlock':[(6.6,5.5,0)],'BreadShelf':[(-7.37,3.3,90)],'FirewoodRack':[(5.6,8.6,180)],'PrepTable':[(2,7.11,0)],'Pantry':[(-3.4,4.68,0)],'GuestTable':[(x,z,0) for z in(-1.6,-5) for x in(2.8,-.2,-3.2)]}
for n,L in PLACE.items():
    if SHOT!='wide' and n not in('GuestTable','PackTable'): continue
    o=next(x for x in bring_in(f'Env/Shop/Prop_{n}.fbx') if x.type=='MESH'); dress(o,f'Env/Shop/T_Shop_{n}_Color.png'); M=o.matrix_world.copy()
    for i,(x,z,t) in enumerate(L):
        p=o if i==0 else o.copy(); (i and sc.collection.objects.link(p)); p.matrix_world=Matrix.Translation(HOME+U(x,0,z))@Matrix.Rotation(math.radians(-t),4,'Z')@M
# 조리대: 음식은 그대로 두고 나무만
C=[o for o in bring_in('Props/Counter_Vegetable/Prop_Counter_Vegetable.fbx') if o.type=='MESH']; food=[o for o in C if o.name.startswith('Food')]; wood=[o for o in C if o not in food]
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in wood]; bpy.context.view_layer.objects.active=next(o for o in wood if o.name=='Body'); bpy.ops.object.join(); body=bpy.context.view_layer.objects.active
tex='Props/Counter_Vegetable/'+next(f for f in os.listdir(R+'/Props/Counter_Vegetable') if f.endswith('.png') and 'Color' in f); dress(body,tex)
for o in food: o.data=o.data.copy() if o.data.users>1 else o.data; dress(o,tex)
for o in [body]+food: o.location+=U(-13.7,0,-16.31)
# 손님. 자리는 게임의 Seat_1~6: 앞쪽 의자에 앉는다
SIT={(who,i):(x,z) for i,(who,x,z) in enumerate((('Farmer',-11.2,-19.9),('Lady',-14.2,-19.9),('Squirrel',-17.2,-19.9),('OldMan',-14.2,-23.3),('Mole',-11.2,-23.3)))}
w=.011 if SHOT=='wide' else .0065
for (who,i),(x,z) in SIT.items(): r,m=guest(who,act='SitEat' if i%2 else 'SitIdle',face='Eat' if i%2 else 'Happy',frame=12,w=w); r.location=U(x,.05,z-.62); r.rotation_euler=(0,0,math.radians(180 if False else 0))
for who,x,z,t in(('Lady',-19.3,-21,100),):
    r,m=guest(who,act='Walk',frame=4,w=w,color=2 if who=='Lady' else 1); r.location=U(x,0,z); r.rotation_euler=(0,0,math.radians(t))
if LOOK=='지금': w=sc.world.node_tree.nodes['Background']; w.inputs[0].default_value=(.30,.36,.46,1); w.inputs[1].default_value=1.1; sun.data.energy=math.pi*1.35
b=shape('밖',[(-60,-40,-.4),(90,-40,-.4),(90,90,-.4),(-60,90,-.4)],[(0,1,2,3)],(0,0,0)); b.modifiers.clear(); b.data.materials[0]=emit('밖',(.107,.055,.025),shade=None); b.data.materials[0].use_backface_culling=False
shot(OUT)
print('RESULT',LOOK,'done')
