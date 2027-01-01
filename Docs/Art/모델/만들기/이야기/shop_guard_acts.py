# 가게 컷신용 경비대의 동작(Idle, Walk, Point)과 게임용 fbx: blender -b --factory-startup 누구.blend -P shop_guard_acts.py -- 결과.fbx [동작없이]
#   상태 이름은 손님(AC_Guest)과 같아서 GuestFigure가 그대로 부른다. 동작은 대장의 fbx에만 넣고 병사도 그것을 쓴다
import bpy, sys, os, math, numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','토끼거북이_앉기')); sys.dont_write_bytecode=True
from mathutils import Matrix, Vector
from poser import Body, BASE
A=sys.argv[sys.argv.index('--')+1:]; still=len(A)>1; rig=bpy.data.objects['Rig_Guest']; mesh=next(o for o in bpy.data.objects if o.type=='MESH'); pb=rig.pose.bones; sc=bpy.context.scene; sc.render.fps=30
name=mesh.name.replace('Char_Guest_','Char_ShopGuard_'); mesh.name=mesh.data.name=name; rig.name='Rig_ShopGuard'
for m in mesh.data.materials: m.name=m.name.replace('M_Guest_','M_ShopGuard_')
class Man(Body):
    def points(s): a=super().points(); a=a.copy(); a[s.part==s.names.index('Spear'),2]=9; return a      # 바닥에 닿는 것은 몸만 잰다
body=Man(rig,mesh); ease=lambda t:(lambda t:t*t*(3-2*t))(min(1,max(0,t))); wave=lambda t,c=1,p=0: math.sin(2*math.pi*(t*c+p)); REST=rig.data.bones['Spear'].matrix_local; PALM=.055     # 손목에서 손바닥까지
def put(p,z,ang=0,out=4,lift=None,grip=.42*1.25):
    '''ang 창을 앞으로 눕힌 각도, out 바깥으로 기운 각도, lift 창끝이 바닥에서 뜬 높이(None이면 쥔 곳이 창의 grip 높이)'''
    body.pose(p,z); q={**BASE,**p}; g=lambda n:q.get(n+'R',q[n]); a,w=map(math.radians,g('fore')); d=Vector((-math.sin(w),-math.sin(a)*math.cos(w),-math.cos(a)*math.cos(w)))
    h=pb['RightHand'].head+d*PALM; R=Matrix.Rotation(math.radians(-out),4,'Y')@Matrix.Rotation(math.radians(ang),4,'X'); k=grip if lift is None else (h.z-lift)/R[2][2]
    pb['Spear'].matrix=Matrix.Translation(h)@R@Matrix.Translation((0,0,.42*1.25-k))@Matrix.Translation(-REST.translation)@REST; bpy.context.view_layer.update()
def add(p,**d):
    q=dict(p)
    for k,v in d.items(): a=q.get(k) or BASE.get(k) or q.get(k[:-1],BASE.get(k[:-1],0)); q[k]=tuple(x+y for x,y in zip(a,v)) if isinstance(v,tuple) else a+v
    return q
HOLD=dict(armR=(6,62),foreR=(40,40)); STAND=dict(head=(-12,0,0),thigh=(0,8),shin=(0,5),armL=(2,26),foreL=(14,10),**HOLD)
def record(n,N,f,loop):
    a=bpy.data.actions.new(n); a.use_fake_user=True; rig.animation_data.action=a; last={}
    for i in range(N+1):
        f((i%N if loop else i)/N)
        for b in pb:
            q=b.rotation_quaternion.copy()
            if b.name in last and q.dot(last[b.name])<0: b.rotation_quaternion=q=-q
            last[b.name]=q
            for c in('location','rotation_quaternion','scale'): b.keyframe_insert(c,frame=i+1)
    rig.animation_data.action=None
if not still:
    rig.animation_data_create(); foot=[]
    def idle(t): s=wave(t); q=add(STAND,spine=1.3*s,head=(1.3*s,9*wave(t,1,.1),0),armL=(1.5*s,2*s)); put(q,body.pose(q),lift=.004)
    record('Idle',72,idle,True)
    def walk(t):      # 손님의 종종걸음에서 오른팔만 창을 쥐고 가만히 둔다
        s=wave(t); q=dict(hips=5,spine=2,head=(-15,0,-2*s),sway=3*s,armL=(-34*s,28),foreL=(-34*s+26,14),armR=(8+4*s,60),foreR=(46+4*s,38))
        for k,n in((1,'L'),(-1,'R')): a=k*s; u=max(0,k*wave(t,1,.25)); q['thigh'+n]=(40*a+14*u,6); q['shin'+n]=(40*a-46*u,4); q['foot'+n]=-16*a+18*u
        put(q,body.pose(q)+.022*abs(wave(t,1,.25)),ang=5,out=4+1.5*s,lift=.030); foot.append({n:pb[n+'ToeBase'].head.copy() for n in('Left','Right')})
    record('Walk',12,walk,True); v=[]
    for a,b in zip(foot,foot[1:]): g=min(a,key=lambda n:a[n].z+b[n].z); v.append(b[g].y-a[g].y)
    v=sorted(x for x in v if x>0); print('RESULT 걷는 빠르기 m/s (1배)',round(v[len(v)//2]*30,3))
    BACK=add(STAND,spine=-7,head=(4,0,0),armR=(10,6),foreR=(26,-4)); AIM=dict(hips=6,spine=7,head=(-20,0,0),thighL=(26,9),shinL=(4,6),thighR=(-20,9),shinR=(-22,6),armL=(-22,34),foreL=(10,18),armR=(38,34),foreR=(80,18))
    def mix(a,b,u): a,b=[{k+e:q.get(k+e,q[k]) for q in({**BASE,**x},) for k in BASE for e in(('L','R') if k in('thigh','shin','foot','arm','fore','fold') else ('',))} for x in(a,b)]; return {k:tuple(x+(y-x)*u for x,y in zip(a[k],b[k])) if isinstance(a[k],tuple) else a[k]+(b[k]-a[k])*u for k in a}
    def point(t):     # 창을 들었다가 앞으로 눕혀 가리키고, 그대로 멈춘다
        f=t*36; u,w=ease(f/8),ease((f-8)/8); over=6*math.sin(math.pi*min(1,max(0,(f-15)/7))); q=mix(mix(STAND,BACK,u),AIM,w); z=body.pose(q); g=.42*1.25; rest=(pb['RightHand'].head.z)
        ang=-9*u*(1-w)+(82+over)*w; put(q,z,ang=ang,out=4*(1-w)-3*w,grip=(rest-.004-.03)*(1-u)+.34*1.25*u if f<8 else .34*1.25+(.50-.34)*1.25*w)
    record('Point',36,point,False); rig.animation_data.action=bpy.data.actions['Idle']; sc.frame_set(1)
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active=rig; os.makedirs(os.path.dirname(os.path.abspath(A[0])),exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.abspath(A[0]),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=not still,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
print('RESULT 끝',name,[(a.name,tuple(a.frame_range)) for a in bpy.data.actions])
