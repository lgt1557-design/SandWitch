# 가게 화면(쿼터뷰 시안의 배경)에 손님을 넣어 본다. 카메라는 게임과 같음(아래로 58도, 15m, 시야각 35도)
# blender -b --factory-startup -P shop.py -- 모델폴더 배경.jpg 결과.png 장면번호   또는   그림폴더 0/3 (세 토막 중 첫째)
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from view import *
from view import bpy
A=sys.argv[sys.argv.index('--')+1:]; bg,out=os.path.abspath(A[1]),os.path.abspath(A[2])
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; c,sun=setup(1920,1080,False); sun.rotation_euler=(math.radians(50),0,math.radians(-30))
a=math.radians(58); F=Vector((0,math.cos(a),-math.sin(a))); c.location=-F*15; c.rotation_euler=F.to_track_quat('-Z','Y').to_euler(); c.data.sensor_fit='VERTICAL'; c.data.angle=math.radians(35); T=math.tan(math.radians(17.5))/540
def at(px,py,z=0):
    d=F+Vector((1,0,0))*(px-960)*T+Vector((0,math.sin(a),math.cos(a)))*(540-py)*T; p=c.location+d*((z-c.location.z)/d.z); return Vector((p.x,p.y,0))
def screen(name,k):   # 화면 그 자리의 배경 그림을 k만큼 어둡게 보여 주는 재질: 바닥, 식탁, 그림자
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; w=N('ShaderNodeTexCoord'); i=N('ShaderNodeTexImage'); i.image=bpy.data.images.load(bg,check_existing=True); e=N('ShaderNodeEmission'); e.inputs[1].default_value=k; o=N('ShaderNodeOutputMaterial'); t.links.new(w.outputs['Window'],i.inputs[0]); t.links.new(i.outputs[0],e.inputs[0]); t.links.new(e.outputs[0],o.inputs[0]); return m
back,dark=screen('bg',1),screen('dark',.5)
def flat(v,m,z=0):
    me=bpy.data.meshes.new('f'); me.from_pydata([(x,y,z) for x,y in v],[],[tuple(range(len(v)))]); me.materials.append(m); o=bpy.data.objects.new('f',me); sc.collection.objects.link(o); return o
flat([(-60,-40),(60,-40),(60,60),(-60,60)],back)
b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=CHAR+'/../Env/Shop/Prop_GuestTable.fbx'); t0=next(o for o in bpy.data.objects if o not in b); t0.data.materials[0]=back; tabs=[]
V=[t0.matrix_world@v.co for v in t0.data.vertices]; bench=[v for v in V if abs(v.y)>.42 and v.z>.3]; top=max(v.z for v in bench); BY=(min(abs(v.y) for v in bench)+max(abs(v.y) for v in bench))/2; print('RESULT 의자 높이',round(top,3),'의자 가운데',round(BY,3),'식탁 끝',round(max(abs(v.y) for v in V if v.z>.6),3))
for i,p in enumerate(((811,188),(1130,188),(1443,188))): o=t0 if i==0 else t0.copy(); (i and sc.collection.objects.link(o)); o.location=at(*p,.764); tabs.append(o.location.copy())
class G:
    def __init__(s,who,color=1):
        s.rig,s.mesh=guest(who,color=color,w=.011); s.who=who; s.img={f:bpy.data.images.load(f'{src}/질감/T_Guest_{who}_Face_{f}.png') for f in('Normal','Happy','Angry','Eat')}
        s.node=next(n for n in s.mesh.data.materials[1].node_tree.nodes if n.type=='TEX_IMAGE'); s.sh=flat([(.27*math.cos(k*math.pi/16),.19*math.sin(k*math.pi/16)) for k in range(32)],dark,.004); s.food=sandwich(); s.food.scale=(1.3,)*3
    def set(s,act,f,pos,turn,face,food=False,lift=0):
        P=CLIP[act]; p=P[int(f)%(len(P)-1)] if act in LOOP else P[min(int(f),len(P)-1)]
        for b in s.rig.pose.bones: b.rotation_mode='QUATERNION'; b.location,b.rotation_quaternion=p[b.name]
        s.rig.location=pos; s.rig.rotation_euler=(0,0,math.radians(turn)); s.node.image=s.img[face]; bpy.context.view_layer.update(); hip=s.rig.matrix_world@s.rig.pose.bones['Hips'].head; s.sh.location=(hip.x-.16,hip.y+.03,0)
        for o in s.food.children: o.hide_render=not food
        if food: m=s.rig.matrix_world@((s.rig.pose.bones['LeftHand'].tail+s.rig.pose.bones['RightHand'].tail)/2); s.food.location=m+s.rig.matrix_world.to_3x3()@Vector((0,-.03,.02)); s.food.rotation_euler=(0,0,math.radians(turn))
CLIP={}; LOOP={'Idle','Walk','SitIdle','SitEat','Angry'}; NAMES=['Idle','Walk','SitDown','SitIdle','SitEat','StandUp','Angry']
with bpy.data.libraries.load(f'{src}/Farmer.blend') as (x,y): y.objects=['Rig_Guest']; y.actions=list(NAMES)
r=y.objects[0]; sc.collection.objects.link(r); r.animation_data_create()
for n,act in zip(NAMES,y.actions):
    r.animation_data.action=act; r.animation_data.action_slot=act.slots[0]; CLIP[n]=[]
    for i in range(int(act.frame_range[1])): sc.frame_set(i+1); CLIP[n].append({b.name:(b.location.copy(),b.rotation_quaternion.copy()) for b in r.pose.bones})
bpy.data.objects.remove(r)
SEAT=lambda i,dx: tabs[i]+Vector((dx,BY-.26,0))
farmer,lady,old,lady2,farmer2=G('Farmer'),G('Lady'),G('OldMan'),G('Lady',2),G('Farmer',3)
goal=SEAT(0,-.35); door=at(330,300); side=Vector((goal.x-.75,goal.y,0)); v1,v2=side-door,goal-side; WALK=1.33; SPEED=WALK/30; n1,n2=int(v1.length/SPEED),int(v2.length/SPEED); RATE=1     # acts.py가 알려 준 걷는 빠르기
W=n1+n2; DOWN,WAIT,EAT=26,36,84; TOTAL=W+DOWN+WAIT+EAT+24+20
face_to=lambda v: math.degrees(math.atan2(v.x,-v.y))
def state(f):
    k=f*RATE
    if f<n1: farmer.set('Walk',k,door+v1*(f/n1),face_to(v1),'Normal')
    elif f<W: farmer.set('Walk',k,side+v2*((f-n1)/n2),face_to(v2),'Normal')
    else:
        q=f-W
        if q<DOWN: farmer.set('SitDown',q,goal,90*max(0,1-q/7),'Normal')
        elif q<DOWN+WAIT: farmer.set('SitIdle',q-DOWN,goal,0,'Normal')
        elif q<DOWN+WAIT+EAT: farmer.set('SitEat',q-DOWN-WAIT,goal,0,'Eat',True)
        else: z=q-DOWN-WAIT-EAT; farmer.set('StandUp',z,goal,0,'Happy') if z<22 else farmer.set('Idle',z,goal,0,'Happy')
    lady.set('SitEat',f+11,SEAT(1,.3),0,'Eat',True); lady2.set('SitIdle',f,SEAT(2,-.3),0,'Normal'); old.set('Angry',f,at(1500,455),-12,'Angry'); farmer2.set('Idle',f,at(520,470),20,'Normal')
if out.endswith('.png'): state(int(A[3])); shot(out)
else:   # 영상: 결과가 폴더면 장면을 "몇번째/몇토막"만큼 나눠 그림으로 뽑는다(여러 개를 동시에 돌리려고). movie.py로 이어 붙인다
    i,n=map(int,A[3].split('/')); R=sc.render; R.resolution_percentage=67; sc.eevee.taa_render_samples=8; R.image_settings.file_format='JPEG'; R.image_settings.quality=93; print('RESULT 장면',TOTAL)
    for f in range(TOTAL*i//n,TOTAL*(i+1)//n): state(f); R.filepath=f'{out}/{f:04d}.jpg'; bpy.ops.render.render(write_still=True)
