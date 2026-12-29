# 손님 동작 (모두가 함께 씀): Idle 서 있기, Walk 종종걸음, SitDown 의자에 폴짝 앉기, SitIdle 발 대롱거리기, SitEat 먹기, StandUp 폴짝 내려오기, Angry 발 구르며 화내기
# blender -b 손님.blend -P acts.py -- 결과.blend 결과.fbx [동작없이]      동작은 농부 파일에만 넣고 나머지는 그것을 쓴다
import bpy, sys, os, math
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(HERE,'..','토끼거북이_앉기')); sys.dont_write_bytecode=True
from mathutils import Matrix, Vector
from poser import Body, BASE
A=sys.argv[sys.argv.index('--')+1:]; out,fbx=A[:2]; still=len(A)>2
SIZE=1.5                 # 게임에서 캐릭터를 키우는 배율(2026-12-30 사용자가 정함: 가구는 옛 주인공 1.7m에 맞아서 캐릭터를 키운다)
BENCH,BACK=.42/SIZE,.16  # 모델에서 잰 의자의 앉는 높이(키우면 0.42m), 발 디딘 자리에서 의자 가운데까지(키우면 0.24m. 더 앞에 서면 몸이 탁자에 파묻힌다)
bpy.context.preferences.filepaths.save_version=0
rig=bpy.data.objects['Rig_Guest']; mesh=next(o for o in bpy.data.objects if o.type=='MESH'); body=Body(rig,mesh); pb=rig.pose.bones; sc=bpy.context.scene; sc.render.fps=30; up=bpy.context.view_layer.update; rig.animation_data_create()
if still:
    with bpy.data.libraries.load(os.path.join(os.path.dirname(os.path.abspath(out)),'Farmer.blend')) as (a,b): b.actions=list(a.actions)
    for x in b.actions: x.use_fake_user=True
else:
    for x in list(bpy.data.actions): bpy.data.actions.remove(x)     # 이미 동작이 있는 파일에서 다시 만들 때 이름이 겹치지 않게
ease=lambda t:(lambda t:t*t*(3-2*t))(min(1,max(0,t))); wave=lambda t,c=1,p=0: math.sin(2*math.pi*(t*c+p))
def add(p,**d):
    q=dict(p)
    for k,v in d.items(): a=q.get(k,BASE[k]); q[k]=tuple(x+y for x,y in zip(a,v)) if isinstance(v,tuple) else a+v
    return q
def between(a,b,w):
    a,b={**BASE,**a},{**BASE,**b}; return {k:tuple(x+(y-x)*w for x,y in zip(a[k],b[k])) if isinstance(a[k],tuple) else a[k]+(b[k]-a[k])*w for k in a}
def record(name,n,f,loop):
    a=bpy.data.actions.new(name); a.use_fake_user=True; rig.animation_data.action=a; last={}
    for i in range(n+1):
        f((i%n if loop else i)/n)
        for b in pb:
            q=b.rotation_quaternion.copy()
            if b.name in last and q.dot(last[b.name])<0: b.rotation_quaternion=q=-q     # 같은 회전의 부호가 뒤집혀 튀지 않게
            last[b.name]=q
            for c in('location','rotation_quaternion','scale'): b.keyframe_insert(c,frame=i+1)
    rig.animation_data.action=None
if not still:
    STAND=dict(head=(-14,0,0),arm=(4,26),fore=(18,12),thigh=(0,6),shin=(0,4))
    BEND=dict(hips=22,spine=14,head=(-22,0,0),thigh=(58,12),shin=(-34,6),arm=(-34,34),fore=(-8,20))
    AIR=dict(hips=6,spine=6,head=(-14,0,0),thigh=(70,16),shin=(10,12),foot=-10,arm=(44,62),fore=(60,40))
    SIT=dict(hips=-2,spine=3,head=(-14,0,0),thigh=(86,13),shin=(4,8),foot=8,arm=(34,20),fore=(72,-10))
    EAT=dict(hips=0,spine=3,head=(-12,0,0),thigh=(86,13),shin=(4,8),foot=8,arm=(74,22),fore=(116,-28))
    BITE=add(EAT,spine=5,head=(12,0,0),arm=(6,0),fore=(8,0))
    MAD=dict(hips=2,spine=6,head=(-12,0,0),thigh=(0,11),shin=(0,8),arm=(-4,66),fore=(16,-22))
    P=[i for i,g in enumerate(body.part) if body.names[g] in('Hips','LeftUpLeg','RightUpLeg')]
    body.pose(SIT,0); seat=BENCH-float(body.points()[P,2].min())      # 엉덩이가 의자에 닿는 높이
    ground=body.pose                                                 # 가장 낮은 곳이 바닥에 닿는 높이를 돌려준다
    def put(p,z,y=0): body.pose(dict(p,y=y),z)
    def swing(q,k): return dict(q,shinL=(SIT['shin'][0]+k,8),shinR=(SIT['shin'][0]-k,8))     # 발 대롱대롱
    # 걷기: 다리가 짧아 토끼의 걷기로는 초속 0.22m밖에 안 나온다. 보폭이 크고 통통 튀는 종종걸음을 새로 만든다
    foot=[]; N=12
    def walk(t):
        s=wave(t); q=dict(hips=5,spine=3,head=(-19,0,-3*s),sway=3.5*s,armL=(-34*s,28),foreL=(-34*s+26,14),armR=(34*s,28),foreR=(34*s+26,14))
        for k,n in((1,'L'),(-1,'R')):
            a=k*s; lift=max(0,k*wave(t,1,.25)); q['thigh'+n]=(40*a+14*lift,5); q['shin'+n]=(40*a-46*lift,3); q['foot'+n]=-16*a+18*lift
        put(q,ground(q)+.022*abs(wave(t,1,.25))); foot.append({n:pb[n+'ToeBase'].head.copy() for n in('Left','Right')})
    record('Walk',N,walk,True); v=[]
    for a,b in zip(foot,foot[1:]): g=min(a,key=lambda n:a[n].z+b[n].z); v.append(b[g].y-a[g].y)
    v=sorted(x for x in v if x>0); speed=v[len(v)//2]*30
    def idle(t): s=wave(t); q=add(STAND,spine=1.5*s,head=(1.5*s,14*ease(math.sin(math.pi*max(0,min(1,(t-.3)/.45)))),0),arm=(1.5*s,2*s)); put(q,ground(q))
    record('Idle',72,idle,True)
    gs,gb=ground(STAND),ground(BEND)
    def path(K):
        def f(t):
            (a,p,z,y),(b,q,x,u)=next((i,j) for i,j in zip(K,K[1:]) if t<=j[0]+1e-6); k=ease((t-a)/(b-a)); put(between(p,q,k),z+(x-z)*k,y+(u-y)*k)
        return f
    record('SitDown',26,path([(0,STAND,gs,0),(.30,BEND,gb,0),(.58,AIR,seat+.13,BACK*.55),(.80,SIT,seat,BACK),(.88,add(SIT,spine=7,head=(5,0,0),shin=(14,0)),seat,BACK),(1,SIT,seat,BACK)]),False)
    def sit(t): s=wave(t); put(swing(add(SIT,spine=1.5*s,head=(1.5*s,16*s,3*s)),22*wave(t,3)),seat,BACK)
    record('SitIdle',72,sit,True)
    def eat(t):   # 한 입 베어 물고 오물오물
        b=ease(t/.16)*(1-ease((t-.22)/.16)); c=ease((t-.36)/.08)*(1-ease((t-.90)/.10)); put(swing(add(between(EAT,BITE,b),head=(3.5*wave(t,5)*c,0,0),spine=1*wave(t,5)*c),8*wave(t,2)),seat,BACK)
    record('SitEat',42,eat,True)
    record('StandUp',22,path([(0,SIT,seat,BACK),(.25,add(SIT,spine=12,arm=(-40,10)),seat,BACK),(.55,AIR,seat+.10,BACK*.45),(.78,BEND,gb,0),(1,STAND,gs,0)]),False)
    def mad(t):   # 허리에 손을 얹고 오른발을 두 번 구르며 고개를 젓는다
        k=abs(wave(t)); q=add(MAD,head=(0,13*wave(t),0),spine=2*wave(t,2)); z=ground(q); put(dict(q,thighR=(48*k,11),shinR=(-14*k,8)),z)
    record('Angry',26,mad,True)
rig.animation_data.action=bpy.data.actions['Idle']; sc.frame_set(1)
print('RESULT',mesh.name,'동작',[(a.name,int(a.frame_range[1])) for a in bpy.data.actions],'걷는 빠르기 m/s',None if still else round(speed,2))
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out))
if still:
    rig.animation_data.action=None
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for b in pb: b.matrix_basis.identity()
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=os.path.abspath(fbx),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=not still,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
