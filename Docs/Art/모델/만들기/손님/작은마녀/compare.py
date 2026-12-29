# 작은 마녀 후보를 그린다: blender -b --factory-startup -P compare.py -- 모델폴더 배경.jpg 결과.png shop|turn|front|acts|faces
import sys,os; UP=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); sys.path.insert(0,UP); sys.dont_write_bytecode=True
A=sys.argv[sys.argv.index('--')+1:]; MODE=A[3]; __file__=UP+'/shop.py'; text=open(__file__,encoding='utf-8').read()
if MODE in('shop','wearshop'): exec(compile(text.split('farmer,lady,old,lady2')[0].replace('-F*15','-F*20.5'),'가게','exec'))
else:
    from view import *
    from view import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(2000,900); sun.rotation_euler=(math.radians(50),0,math.radians(-30))
r=bpy.context.scene.render; plain=guest
def guest(who,x=0,y=0,turn=0,color=1,face='Normal',act='Idle',frame=1,w=.0065):
    '''동작은 농부 파일에만 있어서 거기서 가져온다'''
    rig,m=plain(who,x,y,turn,color,face,None,1,w)
    with bpy.data.libraries.load(f'{src}/Farmer.blend') as (a,b): b.actions=[act]
    d=rig.animation_data_create(); d.action=b.actions[0]; d.action_slot=b.actions[0].slots[0]; bpy.context.scene.frame_set(frame); B={p.name:p.matrix_basis.copy() for p in rig.pose.bones}; rig.animation_data_clear()
    for p in rig.pose.bones: p.matrix_basis=B[p.name]
    return rig,m
def snap(w,h,at,pitch,W): r.resolution_x=w; r.resolution_y=int(w*h/W); look(c,at,pitch,180,W); shot(os.path.abspath(A[2]))
def bench(x,y,t):
    q=Matrix.Rotation(math.radians(t),3,'Z'); V=[tuple(q@Vector((a*.32,.26+b*.15,z))+Vector((x,y,0))) for z in(.40,.45) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]; shape('b',V,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],(.38,.14,.05),.006)
if MODE=='turn':
    for j,v in enumerate('ABC'):
        for i,t in enumerate((0,40,90,180)): guest('Witch_'+v,j*4.5+i*1.05,0,t,act='Idle')
    snap(3000,1.75,(6.05,0,.74),8,13.3)
if MODE=='front':
    for i,n in enumerate(['Farmer','Lady','Witch_A','Witch_B','Witch_C','Squirrel']): guest(n,i*1.08,0,16,act='Idle')
    snap(2200,1.75,(2.7,0,.74),14,6.9)
if MODE=='acts':
    k=0
    for v in 'ABC':
        for n,f,i in(('Walk','Normal',4),('SitIdle','Happy',1),('SitEat','Eat',18),('Angry','Angry',7)):
            guest('Witch_'+v,k,0,24,face=f,act=n,frame=i); n.startswith('Sit') and bench(k,0,24); k+=1.1
        k+=.2
    snap(3000,2.25,(k/2-.65,0,.92),25,k+.1)
if MODE=='shop':     # 지금 가게 사진 위에 세 후보를 세운다. 왼쪽부터 A, B, C
    for i,v in enumerate('ABC'):
        p=at(840+i*270,800); G('Witch_'+v).set('Idle',1,p,8,'Normal'); G('Witch_'+v).set('Walk',4,at(1440+i*85,650-i*85),-50,'Normal')
    G('Farmer').set('Idle',1,at(400,800),8,'Normal'); shot(os.path.abspath(A[2]))
# ---- 주인공 옷 후보 (Witch_1~3) ----
if MODE=='wear':
    for j,n in enumerate(['Witch_A','Witch_1','Witch_2','Witch_3']):
        for i,a in enumerate((14,90,180)): guest(n,j*3.2+i*1.0,0,a,act='Idle')
    snap(3000,1.75,(5.8,0,.74),12,12.9)
if MODE=='wearacts':
    k=0
    for v in '123':
        for n,f,i in(('Walk','Normal',4),('Walk','Normal',12),('Idle','Happy',1),('Idle','Eat',9)): guest('Witch_'+v,k,0,24,face=f,act=n,frame=i); k+=1.1
        k+=.2
    snap(3000,1.9,(k/2-.65,0,.74),30,k+.1)
if MODE=='wearshop':     # 바 테이블 뒤에 서고, 매장을 앞과 뒤로 걷는다
    for i,v in enumerate('123'):
        G('Witch_'+v).set('Idle',1,at(1120+i*115,268),0,'Normal'); G('Witch_'+v).set('Walk',4,at(860+i*160,775),25,'Normal'); G('Witch_'+v).set('Walk',10,at(1420+i*105,640),180,'Normal')
    shot(os.path.abspath(A[2]))
