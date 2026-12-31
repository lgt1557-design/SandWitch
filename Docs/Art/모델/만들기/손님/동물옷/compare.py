# 옷 후보를 지금 손님과 나란히 찍는다. 원본 .blend는 읽기만 한다
# blender -b --factory-startup -P compare.py -- 모델폴더 배경.jpg 결과.png front|turn|seat|shop [Squirrel|Mole]
import sys,os; UP=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); sys.path.insert(0,UP); sys.dont_write_bytecode=True
A=sys.argv[sys.argv.index('--')+1:]; MODE=A[3]; WHOM=A[4] if len(A)>4 else ''
SHAPES=dict(Squirrel=['Vest','Apron','Knit'],Mole=['Miner','Garden','Coat'])
if MODE=='shop':
    __file__=UP+'/shop.py'; exec(compile(open(__file__,encoding='utf-8').read().split('farmer,lady,old,lady2')[0],'가게','exec'))
else:
    from view import *
    from view import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(2000,900,False); sun.rotation_euler=(math.radians(50),0,math.radians(-30)); bpy.context.scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.75,.68,.55,1)
R=bpy.context.scene.render
def snap(w,h,at,pitch,W): R.resolution_x=w; R.resolution_y=int(w*h/W); look(c,at,pitch,180,W); shot(os.path.abspath(A[2]))
if MODE=='front':    # 지금 모습, 색만 바꾼 둘, 모양까지 바꾼 셋
    L=[(WHOM,1),(f'{WHOM}_Now',2),(f'{WHOM}_Now',3)]+[(f'{WHOM}_{s}',1) for s in SHAPES[WHOM]]
    for i,(n,k) in enumerate(L): guest(n,i*1.0,0,18,color=k,act='Idle')
    snap(2400,1.62,(2.5,0,.64),14,6.0)
if MODE=='turn':     # 모양까지 바꾼 셋의 앞, 비스듬히, 옆, 뒤
    for j,s in enumerate(SHAPES[WHOM]):
        for i,t in enumerate((0,38,90,180)): guest(f'{WHOM}_{s}',j*4.1+i,0,t,act='Idle')
    snap(3000,1.62,(5.6,0,.66),8,12.4)
if MODE=='seat':     # 앉기, 먹기, 화내기에서 옷이 몸을 뚫지 않는지 본다
    k=0
    for s in SHAPES[WHOM]:
        for t,act,f in((25,'SitIdle',1),(90,'SitEat',18),(25,'Walk',4),(-25,'Angry',7)):
            guest(f'{WHOM}_{s}',k*1.05,0,t,face='Eat' if act=='SitEat' else 'Normal',act=act,frame=f)
            if act[:3]=='Sit': d=Matrix.Rotation(math.radians(t),3,'Z')@Vector((0,.26,0)); box(k*1.05+d.x,d.y)
            k+=1
    snap(3200,1.7,((k-1)*1.05/2,0,.64),22,k*1.05+.2)
if MODE=='shop':     # 게임 카메라와 게임의 배율(1.5배). 앉은 후보는 기본 손님 옆에, 아래 줄은 앞의 front와 같은 차례
    K=1.5; Z=Vector((0,0,.455-.42)); BACK=.24
    def put(n,col,act,f,pos,t,face='Normal',food=False):
        g=G(n,col); g.rig.scale=(K,)*3; g.sh.scale=(K,)*3; g.mesh.modifiers['선'].thickness=.011/K; g.set(act,f,pos,t,face,food)
    S=SHAPES[WHOM]
    for i,s in enumerate(S):
        q=lambda dx: tabs[i]+Vector((dx,BY-BACK,0))+Z
        put(f'{WHOM}_{s}',1,'SitEat' if i==1 else 'SitIdle',30 if i==1 else 1,q(-.35),0,'Eat' if i==1 else 'Normal',i==1); put(('Farmer','Lady','OldMan')[i],1,'SitIdle',9,q(.35),0)
    for i,(n,k) in enumerate([(WHOM,1),(f'{WHOM}_Now',2),(f'{WHOM}_Now',3)]+[(f'{WHOM}_{s}',1) for s in S]): put(n,k,'Walk' if i%2 else 'Idle',4,at(400+i*205,455),12)
    R.use_border=R.use_crop_to_border=True; R.border_min_x,R.border_max_x,R.border_min_y,R.border_max_y=.1,.9,.42,1; shot(out)
