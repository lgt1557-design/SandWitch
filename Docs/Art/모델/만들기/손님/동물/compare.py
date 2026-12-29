# 동물 손님 후보를 기본 손님과 나란히 그린다. 손에 드는 붓과 잠자리채는 본체와 따로 만든 소품
# blender -b --factory-startup -P compare.py -- 모델폴더 배경.jpg 결과.png shop|turn|acts Squirrel|Mole
import sys,os; UP=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..')); sys.path.insert(0,UP); sys.dont_write_bytecode=True
A=sys.argv[sys.argv.index('--')+1:]; MODE,WHOM=A[3],A[4]
__file__=UP+'/shop.py'; text=open(__file__,encoding='utf-8').read()
if MODE in('shop','final'): exec(compile(text.split('farmer,lady,old,lady2')[0],'가게','exec'))
else:
    from view import *
    from view import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); c,sun=setup(2000,900); sun.rotation_euler=(math.radians(50),0,math.radians(-30))
sc=bpy.context.scene
def rod(a,b,r0,r1,color,w,N=12):
    a,b=Vector(a),Vector(b); d=(b-a).normalized(); x=d.orthogonal().normalized(); y=d.cross(x); v=[p+(x*math.cos(2*math.pi*i/N)+y*math.sin(2*math.pi*i/N))*r for p,r in((a,r0),(b,r1)) for i in range(N)]
    return shape('rod',v,[(i,(i+1)%N,N+(i+1)%N,N+i) for i in range(N)]+[tuple(range(N))[::-1],tuple(range(N,2*N))],color,w)
def rgb(h): return tuple((lambda c:c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4)(int(h[k:k+2],16)/255) for k in(0,2,4))
def group(L,k=1):
    e=bpy.data.objects.new('prop',None); sc.collection.objects.link(e)
    for o in L: o.parent=e
    e.scale=(k,)*3; return e
def brush(w):   # 원점은 쥐는 곳, 위가 붓털
    return group([rod((0,0,-.10),(0,0,.09),.008,.013,rgb('5A3A25'),w),rod((0,0,.09),(0,0,.125),.015,.015,rgb('D9D5CC'),w),rod((0,0,.125),(0,0,.155),.015,.025,rgb('3F97D6'),w),rod((0,0,.155),(0,0,.215),.025,.002,rgb('3F97D6'),w)],1.45)
def net(w):     # 원점은 쥐는 곳. 자루 0.85m
    L=[rod((0,0,-.42),(0,0,.42),.014,.014,rgb('805A3C'),w)]; c=Vector((0,0,.56)); r=.14; M,K=28,8; T=lambda i:2*math.pi*i/M
    v=[(0+.016*math.sin(2*math.pi*k/K),(r+.016*math.cos(2*math.pi*k/K))*math.cos(T(i)),.56+(r+.016*math.cos(2*math.pi*k/K))*math.sin(T(i))) for k in range(K) for i in range(M)]
    L.append(shape('hoop',v,[(k*M+i,k*M+(i+1)%M,((k+1)%K)*M+(i+1)%M,((k+1)%K)*M+i) for k in range(K) for i in range(M)],rgb('805A3C'),w))
    R=[(1,0,0),(.98,-.06,.01),(.88,-.13,.05),(.68,-.19,.10),(.38,-.22,.15),(.03,-.225,.17)]; v=[(x,r*m*math.cos(T(i)),.56+r*m*math.sin(T(i))-g) for m,x,g in R for i in range(M)]
    L.append(shape('bag',v,[(k*M+(i+1)%M,k*M+i,(k+1)*M+i,(k+1)*M+(i+1)%M) for k in range(len(R)-1) for i in range(M)],rgb('F1EEE8'),w)); return group(L)
def hold(rig,ver,turn,w,free=True):
    '''A만 손에 든다. 오른손에 쥐여 준다'''
    if not free or ver!='A' and not(WHOM=='Squirrel' and ver=='C'): return
    bpy.context.view_layer.update(); b=rig.pose.bones['RightHand']; p=rig.matrix_world@((b.head+b.tail)/2); q=Matrix.Rotation(math.radians(turn),3,'Z'); o=brush(w) if WHOM=='Squirrel' else net(w)
    o.location=p+q@Vector((-.01,-.045,0)); o.rotation_euler=(math.radians(12 if WHOM=='Squirrel' else 4),math.radians(-8),math.radians(turn))
    if WHOM=='Mole': o.location.z=max(o.location.z,.43)
if MODE=='turn':     # 줄마다 후보 하나: 앞, 비스듬히, 옆, 뒤. 맨 왼쪽은 기본 손님
    for j,v in enumerate('ABC'):
        x=j*4.25
        for i,t in enumerate((0,38,90,180)): r,m=guest(f'{WHOM}_{v}',x+i*1.0,0,t,act='Idle'); hold(r,v,t,.0065)
    r=sc.render; r.resolution_x=3000; r.resolution_y=int(3000*1.62/12.7); look(c,(5.75,0,.68),8,180,12.7); shot(os.path.abspath(A[2]))
if MODE=='front':    # 기본 손님 셋과 후보 셋을 나란히
    for i,n in enumerate(['Farmer','Lady','OldMan']+[f'{WHOM}_{v}' for v in 'ABC']):
        x=i*1.02+(.2 if i>2 else 0); r,m=guest(n,x,0,18,act='Idle'); hold(r,n[-1],18,.0065) if i>2 else None
    r=sc.render; r.resolution_x=2200; r.resolution_y=int(2200*1.62/6.6); look(c,(2.6,0,.68),14,180,6.6); shot(os.path.abspath(A[2]))
if MODE=='seat':     # 의자에 앉은 옆모습과 뒷모습, 그리고 꼬리가 의자를 뚫는지 잰다
    k=0
    for v in 'ABC':
        for t,act,f in((90,'SitIdle',1),(150,'SitIdle',20),(90,'SitEat',18)):
            r,m=guest(f'{WHOM}_{v}',k*1.15,0,t,face='Eat' if act=='SitEat' else 'Normal',act=act,frame=f); q=Matrix.Rotation(math.radians(t),3,'Z'); d=q@Vector((0,.26,0)); V=[(d.x+k*1.15+(q@Vector((i*.40,j*.15,0))).x,d.y+(q@Vector((i*.40,j*.15,0))).y,z) for z in(.40,.45) for i,j in((-1,-1),(1,-1),(1,1),(-1,1))]; shape('b',V,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],(.38,.14,.05),.006); k+=1
            if t==90 and act=='SitIdle':
                e=m.evaluated_get(bpy.context.evaluated_depsgraph_get()); P=[q.inverted()@(e.matrix_world@x.co-r.location) for x in e.data.vertices]; B=[p for p in P if p.y>.36]; print('RESULT',WHOM,v,'몸 뒤로 가장 멀리',round(max(p.y for p in P)-.41,3),'m(의자 뒤끝에서), 의자 뒤쪽에서 가장 낮은 곳',round(min(p.z for p in B),3) if B else '-','옆으로',round(min(p.x for p in P),3),round(max(p.x for p in P),3))
    r=sc.render; r.resolution_x=3000; r.resolution_y=int(3000*1.65/(k*1.15+.2)); look(c,((k-1)*1.15/2,0,.98),12,180,k*1.15+.2); shot(os.path.abspath(A[2]))
if MODE=='acts':     # 확정한 모델의 동작 일곱 가지(위 두 줄)와 표정
    L=[('Idle','Normal',(1,)),('Walk','Normal',(1,4,7,10)),('SitDown','Normal',(9,16,27)),('SitIdle','Happy',(1,20)),('SitEat','Eat',(1,8,18)),('StandUp','Happy',(6,13)),('Angry','Angry',(1,7,14))]; k=0
    for T,Y in((28,0),(150,3)):
        k=0
        for n,f,F in L:
            for i in F:
                guest(WHOM,k*1.05,Y,T,face=f,act=n,frame=i); q=Matrix.Rotation(math.radians(T),3,'Z')
                if n.startswith('Sit') or n=='StandUp': V=[tuple(q@Vector((a*.30,.26+b*.15,z))+Vector((k*1.05,Y,0))) for z in(.40,.45) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]; shape('b',V,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],(.38,.14,.05),.006)
                k+=1
    W=k*1.05+.3; r=sc.render; r.resolution_x=3400; r.resolution_y=int(3400*3.35/W); look(c,((k-1)*1.05/2,1.5,.62),25,180,W); shot(os.path.abspath(A[2]))
if MODE=='final':    # 확정한 둘이 기본 손님과 함께 가게에 있는 모습. 걷고, 앉고, 먹고, 화낸다
    for n,act,f,pos,t,face,food in(('Squirrel','SitEat',30,SEAT(0,-.35),0,'Eat',True),('Farmer','SitIdle',1,SEAT(0,.35),0,'Normal',False),('Mole','SitEat',18,SEAT(1,-.35),0,'Eat',True),('Lady','SitIdle',9,SEAT(1,.35),0,'Normal',False),('OldMan','SitEat',5,SEAT(2,-.35),0,'Eat',True),('Squirrel','SitIdle',1,SEAT(2,.35),0,'Happy',False),('Squirrel','Walk',4,at(430,420),50,'Normal',False),('Mole','Walk',9,at(620,400),50,'Normal',False),('Farmer','Walk',1,at(810,400),50,'Normal',False),('Mole','Angry',7,at(1400,440),-15,'Angry',False),('Squirrel','Angry',7,at(1580,440),-15,'Angry',False)): G(n).set(act,f,pos,t,face,food)
    shot(out)
if MODE=='shop':     # 게임 카메라. 식탁마다 후보와 기본 손님이 나란히 앉고, 아래에 서거나 걷는 후보
    old=['Farmer','Lady','OldMan']
    for i,v in enumerate('ABC'):
        g=G(f'{WHOM}_{v}'); g.set('SitEat' if i==1 else 'SitIdle',30 if i==1 else 1,SEAT(i,-.35),0,'Eat' if i==1 else 'Normal',i==1)
        h=G(old[i]); h.set('SitIdle',1,SEAT(i,.35),0,'Normal')
        s=G(f'{WHOM}_{v}'); at_=(( 400,430),(620,420),(840,400))[i]; t=(12,12,12)[i]; s.set('Idle',1,at(*at_),t,'Normal'); hold(s.rig,v,t,.011)
        n=G(f'{WHOM}_{v}'); at_=((1370,440),(1560,440),(1750,440))[i]; n.set('Walk',4,at(*at_),-60,'Normal'); hold(n.rig,v,-60,.011)
    shot(out)
