# 미리보기: 게임 화면 자리에서 걸어와 앉고, 기다리고, 먹는 모습. 투명한 그림으로 찍어 게임 화면 위에 얹는다
# blender -b -P preview.py -- 뼈대파일폴더 결과폴더 첫장면 끝장면 [간격]      (장면은 1/30초. 0~TOTAL)
import sys, os, math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy, stage; from stage import *; from poser import Body
src,out,f0,f1=sys.argv[sys.argv.index('--')+1:][:4]; step=int((sys.argv[sys.argv.index('--')+1:]+['1'])[4])
WHO={'토끼':dict(px=322,scale=.42,start=-70,tempo=2.4,food=(.075,.075)),'거북이':dict(px=148,scale=.373,start=-190,tempo=2.2,food=(.085,.06))}     # 자리, 크기, 걸음 빠르기는 임시. food는 두 손 가운데에서 앞, 위로
RUN=.74/30      # 토끼 달리기의 미끄러지지 않는 빠르기 (모형 1배)
ARRIVE,IDLE,EATS=105,75,3; TOTAL=ARRIVE+24+IDLE+36*EATS+50
bpy.ops.wm.read_factory_settings(use_empty=True); cam,sun=setup(520,520); game(cam,0,440,560,760,2); sc=bpy.context.scene
def sample(rig,a):
    rig.animation_data.action=a; r=[]
    for i in range(int(a.frame_range[1])): sc.frame_set(i+1); r.append({b.name:(b.location.copy(),b.rotation_quaternion.copy()) for b in rig.pose.bones})
    rig.animation_data.action=None; return r
A={}
for k,w in WHO.items():
    rig,mesh=bring(k,src); b=Body(rig,mesh); e=bpy.data.objects.new('at',None); sc.collection.objects.link(e); e.scale=(w['scale'],)*3; rig.parent=e; w.update(body=b,at=e,home=spot(w['px'],700)); fd=sandwich(); fd.parent=e; w['fd']=fd
    acts={a.name.split('.')[0]:a for a in bpy.data.actions if a not in A}
    w['s']={n:sample(rig,acts[n]) for n in('Walk','SitDown','SitIdle','SitEat')+(('Run',) if k=='토끼' else ())}; A.update({a:1 for a in acts.values()})
    # 땅에 닿은 발이 뒤로 밀리는 빠르기 = 미끄러지지 않는 걸음 빠르기 (모형 1배, 1/30초마다)
    v=[]; P=None
    for p in w['s']['Walk'][:-1]:
        for bn in rig.pose.bones: bn.location,bn.rotation_quaternion=p[bn.name]
        bpy.context.view_layer.update(); f={n:rig.pose.bones[n+'ToeBase'].head.copy() for n in('Left','Right')}; g=min(f,key=lambda n:f[n].z)
        if P: v.append(f[g].y-P[g].y)
        P=f
    w['stride']=sorted(v)[len(v)//2]; print(k,'걸음 빠르기 (m/초, 모형 1배)',round(w['stride']*30,3))
mixp=lambda a,b,w:{n:(a[n][0].lerp(b[n][0],w),a[n][1].slerp(b[n][1] if a[n][1].dot(b[n][1])>=0 else -b[n][1],w)) for n in a}
for f in range(int(f0),min(int(f1),TOTAL),step):
    for k,w in WHO.items():
        S,b,e=w['s'],w['body'],w['at']; t=f-ARRIVE; q=t-24-IDLE; food=None; e.location=w['home'].copy(); yaw=0
        if t<0:
            # 토끼는 달려와서 마지막 14장면만 걷고, 거북이는 종종걸음으로 온다
            p=S['Walk'][int(t*w['tempo'])%34]; go=w['stride']*w['tempo']; yaw=-90*min(1,-t/10); dist=-t*go
            if 'Run' in S and t<-10: r=min(1,(-t-10)/8); p=mixp(p,S['Run'][t%20],r); dist=10*go+(-t-10)*RUN
            e.location.x+=dist*w['scale']
        elif t<24: p=S['SitDown'][t]
        elif q<0: p=S['SitIdle'][(t-24)%90]
        else:
            i,j=S['SitIdle'][(t-24)%90],S['SitEat'][q%36]; end=36*EATS; x=min(1,q/6) if q<end else max(0,1-(q-end)/6); p=mixp(i,j,x*x*(3-2*x)); food=q if q<end else None
        for bn in b.pb: bn.rotation_mode='QUATERNION'; bn.location,bn.rotation_quaternion=p[bn.name]
        e.rotation_euler=(0,0,math.radians(yaw)); bpy.context.view_layer.update()
        for o in w['fd'].children: o.hide_render=food is None
        if food is not None:
            L,R=b.pb['LeftHand'].head,b.pb['RightHand'].head; d=(L-R); d.z=0; d.normalize(); fw=Vector((d.y,-d.x,0)); w['fd'].location=(L+R)/2+fw*w['food'][0]+Vector((0,0,w['food'][1])); w['fd'].rotation_euler=(math.radians(-15),0,math.atan2(d.y,d.x)); s=1-.75*(food/(36*EATS))**1.5; w['fd'].scale=(s,)*3
    shot(f'{out}/p{f:04d}.png')
