# 이웃 후보를 손님, 작은 마녀와 나란히 그린다: blender -b --factory-startup -P compare.py -- 모델폴더 결과.png 이웃이름|모두|마을
import sys,os; HEREN=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(HEREN,'..','손님')); sys.dont_write_bytecode=True
from view import *
from view import bpy
bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(2000,900); sun.rotation_euler=(math.radians(50),0,math.radians(-30)); r=bpy.context.scene.render; plain=guest
def guest(who,x=0,y=0,turn=0,face='Normal',act='Idle',frame=1):
    '''동작은 농부 파일에만 있어서 거기서 가져온다'''
    rig,m=plain(who,x,y,turn,1,face)
    with bpy.data.libraries.load(f'{src}/{who}.blend') as (a,b): b.objects=[n for n in a.objects if n.startswith('Prop_')]
    for q in b.objects: bpy.context.scene.collection.objects.link(q); q.parent=rig; q.modifiers[0].object=rig; q.data.materials[0]=m.data.materials[0]; outline(q,.0065)
    with bpy.data.libraries.load(next(p for p in (f'{src}/Farmer.blend',f'{src}/../손님/Farmer.blend') if os.path.exists(p))) as (a,b): b.actions=[act]
    d=rig.animation_data_create(); d.action=b.actions[0]; d.action_slot=b.actions[0].slots[0]; bpy.context.scene.frame_set(frame); B={p.name:p.matrix_basis.copy() for p in rig.pose.bones}; rig.animation_data_clear()
    for p in rig.pose.bones: p.matrix_basis=B[p.name]
def snap(w,h,at,pitch,W): r.resolution_x=w; r.resolution_y=int(w*h/W); look(c,at,pitch,180,W); shot(os.path.abspath(out))
N4=['Bruno','Lily','Pip','Marta']
if kind in N4:     # 위 줄: 손님, 마녀, 후보 셋. 아래 줄: 후보마다 옆, 뒤, 걷기
    L=['Lady' if kind!='Lily' else 'Farmer','Witch']+[f'{kind}_{v}' for v in 'ABC']
    for i,n in enumerate(L): guest(n,i*1.12,0,14 if n!='Witch' else 10)
    snap(2200,1.62,(2.24,0,.70),12,5.8)
if kind.endswith('돌려'):
    k=kind[:-2]
    for j,v in enumerate('ABC'):
        for i,(t,a,f,e) in enumerate(((-90,'Idle',1,'Normal'),(180,'Idle',1,'Normal'),(30,'Walk',4,'Happy'))): guest(f'{k}_{v}',j*3.45+i*1.10,0,t,e,a,f)
    snap(3000,1.70,(4.55,0,.72),12,10.6)
if kind=='마을':     # 마을 카메라처럼 58도 위에서. 한 줄에 한 후보씩: 브루노, 릴리, 피프, 마르타 다음에 마녀와 농부
    for j,v in enumerate('ABC'):
        for i,n in enumerate(N4): guest(f'{n}_{v}',i*1.3+j*5.6,0,8 if i%2 else -8,act='Walk' if n=='Pip' else 'Idle',frame=4)
    guest('Witch',16.9,0,0); guest('Farmer',18.2,0,-8); snap(4000,2.0,(9.1,0,.55),58,20)
if kind=='확정':     # 위: 앞, 옆, 뒤, 걷기 둘. 두 사람씩 한 줄
    for i,n in enumerate(N4):
        for j,(a,act,k,e) in enumerate(((14,'Idle',1,'Normal'),(-90,'Idle',30,'Normal'),(180,'Idle',1,'Normal'),(30,'Walk',4,'Happy'),(-40,'Walk',10,'Normal'))): guest(n,(i%2)*5.9+j*1.1,0,a,e,act,k) if i//2==int(sys.argv[-1]) else None
    snap(3000,1.62,(5.05,0,.70),12,11.6)
if kind=='초상':     # 대화창의 초상화: 가슴 위, 배경은 투명. 결과 이름의 {}에 이웃_표정이 들어간다. 마지막 인자는 이웃 이름
    n=sys.argv[-1]; r.resolution_x=r.resolution_y=1024
    for f in ('Normal','Happy'):
        guest(n,0,0,18,f); look(c,(0,0,.735),5,180,1.13); shot(os.path.abspath(out.replace('{}',f'{n}_{f}')))
        for o in [o for o in bpy.data.objects if o.type in('MESH','ARMATURE')]: bpy.data.objects.remove(o)
