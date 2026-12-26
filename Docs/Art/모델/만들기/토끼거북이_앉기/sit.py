# 토끼와 거북이의 앉기 동작. SitDown: 서 있다가 털썩 앉기(한 번), SitIdle: 마녀를 보며 기다리기(반복), SitEat: 두 손으로 들고 먹기(반복). 토끼는 거북이의 걸음을 옮긴 Walk(반복)도
# blender -b 토끼_뼈대.blend -P sit.py -- 토끼 결과.blend 결과.fbx      (거북이도 같은 방법. 다시 돌리면 네 동작만 새로 만든다)
import bpy, sys, os, math
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE)
from mathutils import Matrix, Vector
from poser import Body; from poses import K, add, between
kind,out,fbx=sys.argv[sys.argv.index('--')+1:][:3]; hare=kind=='토끼'; n='Hare' if hare else 'Turtle'; side=1 if hare else -1; k=K[kind]
DOWN,IDLE,EAT=24,90,36       # 길이 (1/30초 단위): 0.8초, 3초, 1.2초
UP,READY=21,24 if hare else 48     # 일어서기 0.7초, 서서 들썩이기: 토끼 0.8초, 거북이 1.6초
rig,mesh=bpy.data.objects[f'Rig_{n}'],bpy.data.objects[f'Char_{n}']; body=Body(rig,mesh); pb=rig.pose.bones; sc=bpy.context.scene; sc.render.fps=30; up=bpy.context.view_layer.update
for a in('SitDown','SitIdle','SitEat','StandUp','StandIdle','Shock')+(('Walk',) if hare else ()):
    if a in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[a])
ease=lambda t:(lambda t:t*t*(3-2*t))(min(1,max(0,t))); wave=lambda t,c=1,p=0: math.sin(2*math.pi*(t*c+p))
def record(name,count,f):
    a=bpy.data.actions.new(name); a.use_fake_user=True; rig.animation_data.action=a; last={}
    for i in range(count+1):
        f(i/count)
        for b in pb:
            q=b.rotation_quaternion.copy()
            if b.name in last and q.dot(last[b.name])<0: b.rotation_quaternion=q=-q     # 같은 회전의 부호가 뒤집혀 한 칸 튀지 않게
            last[b.name]=q
            for c in('location','rotation_quaternion','scale'): b.keyframe_insert(c,frame=i+1)
    rig.animation_data.action=None; print('act',name,count)
# --- 토끼 걷기: 거북이가 걸을 때 뼈마다 얼마나 돌았는지를 그대로 옮긴다
if hare:
    with bpy.data.libraries.load(os.path.join(HERE,'../../거북이_뼈대.blend')) as (a,b): b.objects=['Rig_Turtle','Char_Turtle']; b.actions=['Walk']
    t,tm=b.objects; [sc.collection.objects.link(o) for o in b.objects]; w=b.actions[0]; w.name='거북이걷기'; t.animation_data.action=w; N=int(w.frame_range[1]-1); order=[x.name for x in rig.data.bones if x.name!='Root']; src=[]
    hip=t.data.bones['Hips'].head_local; ratio=rig.data.bones['LeftUpLeg'].head_local.z/t.data.bones['LeftUpLeg'].head_local.z
    for i in range(N): sc.frame_set(i+1); src.append(({x:t.pose.bones[x].matrix.to_quaternion()@t.data.bones[x].matrix_local.to_quaternion().inverted() for x in order},(t.pose.bones['Hips'].head-hip)*ratio))
    for o in(t,tm): bpy.data.objects.remove(o)
    bpy.data.actions.remove(w); rig.animation_data.action=None
    def walk(i,dz):
        for b in pb: b.rotation_mode='QUATERNION'; b.matrix_basis.identity()
        up(); q,h=src[i%N]
        for x in order:
            b=pb[x]; at=b.bone.head_local+h+Vector((0,0,dz)) if x=='Hips' else b.matrix.to_translation(); b.matrix=Matrix.Translation(at)@(q[x]@b.bone.matrix_local.to_quaternion()).to_matrix().to_4x4(); up()
    low=[]
    for i in range(N): walk(i,0); low.append(float(body.points()[:,2].min()))
    record('Walk',N,lambda t: walk(round(t*N),-low[round(t*N)%N]))
# --- 앉기: 걷던 자세에서 이어져 살짝 굽혔다가 털썩, 발이 들렸다 내려온다
rig.animation_data.action=bpy.data.actions['Walk']; sc.frame_set(1); start={b.name:(b.location.copy(),b.rotation_quaternion.copy()) for b in pb}; rig.animation_data.action=None
KEYS=[(0,'stand'),(.18,'stand'),(.42,'bend'),(.60,'drop'),(.76,'kick'),(1,'sit')]
def down(t):
    for (a,x),(b,y) in zip(KEYS,KEYS[1:]):
        if t<=b: break
    body.pose(between(k[x],k[y],ease((t-a)/(b-a)))); w=ease(t/.25)
    if w<1:
        for b in pb: l,q=start[b.name]; b.location=l.lerp(b.location,w); b.rotation_quaternion=q.slerp(b.rotation_quaternion,w)
        up(); r=pb['Root']; L=r.bone.matrix_local; r.matrix_basis=L.inverted()@Matrix.Translation((0,0,-float(body.points()[:,2].min())))@L@r.matrix_basis; up()
record('SitDown',DOWN,down)
# --- 기다리기: 숨 쉬고, 발을 까딱이고, 마녀를 올려다보며 고개를 갸웃. 앉은 자리는 움직이지 않는다
floor=body.pose(k['sit']); efloor=body.pose(k['eat'])
def idle(t):
    s=wave(t,2 if hare else 1); c=ease(math.sin(math.pi*min(1,max(0,(t-.35)/.4)))) if .35<t<.75 else 0; q=add(k['sit'],spine=1.5*s,head=(1.5*s-5*c,0,side*9*c),arm=(1.5*s,2*s))
    toe=max(0,wave(t,4))*(1-c)*10
    if hare: q['foot']=k['sit']['foot']-toe
    else: q['head']=(q['head'][0]+3*wave(t,1,.25),)+q['head'][1:]
    body.pose(q,floor)
record('SitIdle',IDLE,idle)
# --- 먹기: 한 번 크게 베어 물고, 마녀를 올려다보며 오물거린다. 토끼는 빠르게, 거북이는 느긋하게
def eat(t):
    b=ease(t/.16)*(1-ease((t-.22)/.18)); c=ease((t-.36)/.08)*(1-ease((t-.92)/.08)); n=6 if hare else 3
    q=between(k['eat'],k['bite'],b); chew=wave(t,n)*c; body.pose(add(q,head=((3 if hare else 4)*chew,0,0),spine=1*chew,arm=(1.5*chew,0)),efloor)
record('SitEat',EAT,eat)
# --- 일어서기와 서서 기다리기 (3라운드 뒤의 대화): 앉은 자리에서 벌떡 일어나 마녀를 올려다보며 들썩인다
tall=dict(k['stand'],spine=-4,head=(-20,36*side*.6,0),yaw=26*side,arm=(38,26),fore=(96,-14))
hop=dict(tall,hips=10,spine=8,head=(-26,36*side*.6,0),thigh=(26,8),shin=(-20,5),arm=(28,30))
RISE=[(0,'sit'),(.22,'drop'),(.5,'bend'),(.72,'tall'),(.86,'hop'),(1,'tall')]; k['tall'],k['hop']=tall,hop
def rise(t):
    (a,x),(b,y)=next((p,q) for p,q in zip(RISE,RISE[1:]) if t<=q[0]); body.pose(between(k[x],k[y],ease((t-a)/(b-a))))
record('StandUp',UP,rise)
def ready(t): w=.5-.5*math.cos(2*math.pi*t); body.pose(add(between(k['tall'],k['hop'],w*(.75 if hare else .45)),head=(0,0,(3 if hare else 7)*wave(t))))
record('StandIdle',READY,ready)
# --- 충격 (0.4초 되풀이): 몸을 곧추세우고 두 손을 볼에 댄 채 바들바들 떤다. 정면을 본다
fright=dict(k['stand'],hips=-6,spine=-6,head=(6,0,0),arm=(58,46),fore=(146,-34),thigh=(6,16),shin=(-2,10))
def shock(t): body.pose(add(fright,head=(0,2.5*wave(t,3),1.5*wave(t,3,.25)),arm=(2*wave(t,3),0),spine=.8*wave(t,3,.5)))
record('Shock',12,shock)
rig.animation_data.action=bpy.data.actions['Run' if hare else 'Walk']; sc.frame_start=1; sc.frame_end=int(rig.animation_data.action.frame_range[1]); sc.frame_set(1); bpy.ops.outliner.orphans_purge(do_recursive=True)
print('actions',[(a.name,int(a.frame_range[1])) for a in bpy.data.actions]); bpy.ops.wm.save_as_mainfile(filepath=out)
for o in bpy.context.selected_objects: o.select_set(False)
rig.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=fbx,use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
