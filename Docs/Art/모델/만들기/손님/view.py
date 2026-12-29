# 미리보기 그림: blender -b --factory-startup -P view.py -- 모델폴더 결과.png 종류(turn|acts|colors)
import sys,os; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,os.path.join(HERE,'..','토끼거북이_앉기')); sys.dont_write_bytecode=True
from stage import *
src,out,kind=sys.argv[sys.argv.index('--')+1:][:3]; src=os.path.abspath(src); WHO=['Farmer','Lady','OldMan']
def guest(who,x=0,y=0,turn=0,color=1,face='Normal',act=None,frame=1,w=.0065):
    '''손님 하나를 불러와 act 동작의 frame 순간으로 굳힌다'''
    sc=bpy.context.scene
    with bpy.data.libraries.load(f'{src}/{who}.blend') as (a,b): b.objects=['Rig_Guest',f'Char_Guest_{who}']; b.actions=[act] if act else []
    rig,m=b.objects; sc.collection.objects.link(rig); sc.collection.objects.link(m)
    for i,t in enumerate((f'T_Guest_{who}_Color_{color}',f'T_Guest_{who}_Face_{face}')): m.data.materials[i]=emit(t,(1,1,1),f'{src}/질감/{t}.png')
    outline(m,w); rig.location=(x,y,0); rig.rotation_mode='XYZ'; rig.rotation_euler=(0,0,math.radians(turn)); rig.animation_data_clear()
    if act:
        d=rig.animation_data_create(); d.action=b.actions[0]; d.action_slot=b.actions[0].slots[0]; sc.frame_set(frame); B={b.name:b.matrix_basis.copy() for b in rig.pose.bones}; rig.animation_data_clear()
        for b in rig.pose.bones: b.matrix_basis=B[b.name]
    return rig,m
def box(x,y):
    v=[(x+i*.30,y+j*.15,k) for k in(.40,.45) for i,j in((-1,-1),(1,-1),(1,1),(-1,1))]; shape('b',v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],(.38,.14,.05),.006)
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); c,s=setup(2000,900); s.rotation_euler=(math.radians(50),0,math.radians(-30)); r=bpy.context.scene.render
    def snap(w,h,at,pitch,W): r.resolution_x=w; r.resolution_y=int(w*h/W); look(c,at,pitch,180,W); shot(os.path.abspath(out))
    if kind=='turn':
        for i,w in enumerate(WHO):
            for j,t in enumerate((0,35,90,180)): guest(w,(i*4+j)*.95,0,t,act='Idle')
        snap(2600,1.55,(5.2,0,.66),8,11.5)
    if kind=='colors':
        for i,w in enumerate(WHO):
            for j in range(3): guest(w,(i*3+j)*.95,0,12,color=j+1,act='Idle')
        snap(2200,1.6,(3.8,0,.6),30,8.7)
    if kind=='acts':   # 동작마다 네 순간
        L=[('Walk','Normal',(1,5,9,13)),('SitDown','Happy',(1,9,16,27)),('SitIdle','Normal',(1,7,19,40)),('SitEat','Eat',(1,8,18,30)),('Angry','Angry',(1,6,14,20))]; x=0
        for a,(n,f,F) in enumerate(L):
            for k in F:
                guest(WHO[a%3],x,0,28,face=f,act=n,frame=k)
                if n.startswith('Sit'): d=Matrix.Rotation(math.radians(28),3,'Z')@Vector((0,.26,0)); box(x+d.x,d.y)
                x+=.92
            x+=.25
        snap(3200,1.75,(x/2-.55,0,.62),25,x+.1)
