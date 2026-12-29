# 후보를 우물 광장(마을_시안 1번 배치) 안에, 게임에 있는 가게 가구·숲 나무·손님·주인공과 함께 찍는다
# blender -b --factory-startup -P village_view.py -- 결과폴더 우물(A|B|C) 진열대(A|B|C, 여러 개면 ABC) [우물,진열대,광장 또는 나란히_우물|나란히_진열대]
import sys,os; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); sys.dont_write_bytecode=True
OUT_,W_,S_,WHAT=sys.argv[sys.argv.index('--')+1:]; OUT_=os.path.abspath(OUT_); WHAT=WHAT.split(','); __file__=os.path.join(HERE_,'..','가게펜선','shop_ink.py'); sys.argv=['x','--',OUT_,'A','1920','wide']
exec(compile(open(__file__,encoding='utf-8').read().split('KIND={')[0],'가게','exec'))
import random, village as vg
LINE=.013; rnd=random.Random(5)
def cam(p,pitch,yaw,fov=35): c.location=U(*p); c.data.angle=math.radians(fov); t,y=math.radians(pitch),math.radians(yaw); c.rotation_euler=U(math.sin(y)*math.cos(t),-math.sin(t),math.cos(y)*math.cos(t)).to_track_quat('-Z','Y').to_euler()
# 빛은 지금 가게 씬과 같다: (65, 20, 0), 그림자 끔
t,y=math.radians(65),math.radians(20); sun.rotation_euler=U(math.sin(y)*math.cos(t),-math.sin(t),math.cos(y)*math.cos(t)).to_track_quat('-Z','Y').to_euler(); sun.data.use_shadow=False
def bring_in(p): b=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=R+'/'+p); return [o for o in bpy.data.objects if o not in b]
def tex(p): return bpy.data.images.load(R+'/'+p,check_existing=True)
def put(b,name,x,z,size=1024,style=vg.WOOD,kind='prop',line=LINE,y=0,turn=0):
    o,im=vg.bake(b,name,size,style,kind); o.data.materials.append(toonmat(name,im,0)); line and outline(o,line); o.location=U(x,y,z); o.rotation_euler.z=math.radians(turn); return o
def again(o,x,z): p=o.copy(); sc.collection.objects.link(p); p.location=U(x,0,z); return p
def prop(f,name,x,z,**k): b=vg.V(); f(b,random.Random(3)); return put(b,name,x,z,**k)
SIDE='나란히' in WHAT[0]
# 바닥
def flat(name,q,h,col): o=shape(name,[tuple(U(x,h,z)) for x,z in q],[tuple(range(len(q)))],(0,0,0)); o.modifiers.clear(); o.data.materials.clear(); i=bpy.data.images.new(name,4,4); i.pixels=[*vg.ink.hexa(col),1]*16; o.data.materials.append(toonmat(name,i,0)); o.data.materials[0].use_backface_culling=False; return o
flat('풀밭',[(-45,-30),(45,-30),(45,45),(-45,45)],-.05,'6E9440'); flat('흙길',[(-45,-2.6),(45,-2.6),(45,.8),(-45,.8)],-.04,'C09C64'); flat('광장 밑',[(11.7*math.cos(i/40*6.2832),-.7+5.9*math.sin(i/40*6.2832)) for i in range(40)],-.03,'857B6B')
b=vg.V(); vg.cobbles(b,rnd); put(b,'광장',0,0,4096,{**vg.WOOD,'crack':.07},'floor_stone',0)
def stall(k,x,z):
    b,c2=vg.V(),vg.V(); vg.STALL[k](b,c2,random.Random(6)); L=[put(b,'진열대'+k,x,z,4096)]
    if c2.v: L.append(put(c2,'천막'+k,x,z,1024,vg.CLOTH))
    return L
def well(k,x,z): b=vg.V(); vg.WELL[k](b,random.Random(4)); put(b,'우물'+k,x,z,2048)
def shopprop(n,x,z,turn=0): o=next(q for q in bring_in(f'Env/Shop/Prop_{n}.fbx') if q.type=='MESH'); o.data.materials[0]=toonmat(n,tex(f'Env/Shop/T_Shop_{n}_Color.png'),0); outline(o,LINE); o.matrix_world=Matrix.Translation(U(x,0,z))@Matrix.Rotation(math.radians(-turn),4,'Z')@o.matrix_world
# 숲의 나무, 덤불, 돌 (게임에 있는 것)
F={o.name:o for o in bring_in('Env/Forest/Env_Forest.fbx')}
leaf=toonmat('숲잎',tex('Env/Forest/T_Forest_Palette.png'),0); bark=toonmat('숲껍질',tex('Env/Forest/T_Forest_Bark.png'),0); rock=toonmat('숲돌',tex('Env/Forest/T_Forest_Stone.png'),0)
for n,o in F.items(): o.data.materials[0]=bark if 'Trunk' in n else rock if 'Rock' in n else leaf; M0=o.matrix_world.copy(); o['m']=[v for q in M0 for v in q]; o.hide_render=True
def forest(n,x,y,z,s=1.0,turn=0,line=LINE):
    o=F[n].copy(); sc.collection.objects.link(o); o.hide_render=False; m=Matrix([F[n]['m'][i*4:i*4+4] for i in range(4)]); sx=s if isinstance(s,tuple) else (s,)*3; k=max(sx)
    o.matrix_world=Matrix.Translation(U(x,y,z))@Matrix.Rotation(math.radians(turn),4,'Z')@Matrix.Diagonal((sx[0],sx[2],sx[1],1))@m; outline(o,line/k)
def tree(x,z,s=1.0):
    forest('Env_Trunk_C',x,0,z,(1.5*s,.75*s,1.5*s),rnd.uniform(0,360))
    for i,(dx,y,dz,k) in enumerate(((-.85,2.3,.1,2.1),(.85,2.45,.05,2.1),(0,2.2,-.7,2.0),(0,3.2,.2,2.4))): forest('Env_Leaves_'+'AB'[i%2],x+dx*s,y*s,z+dz*s,k*s,rnd.uniform(0,360))
def bush(x,z,s=1.0): forest('Env_Bush_A',x-.4*s,.35*s,z,1.3*s,40); forest('Env_Bush_B',x+.45*s,.3*s,z-.05,1.15*s,200)
def folk(who,x,z,turn=0,color=1): r,m=guest(who,act='Idle',frame=1,color=color,face='Happy',w=.0115); r.location=U(x,.02,z); r.rotation_euler=(0,0,math.radians(turn+180))
def hero(x,z,turn=180):
    H=bring_in('Characters/Hero/Char_Hero_Day.fbx'); rig=next(q for q in H if q.type=='ARMATURE'); rig.animation_data_clear()
    for q in H:
        if q.type!='MESH': continue
        for i,mm in enumerate(q.data.materials): k=mm.name if mm else q.name; T='Head' if 'Head' in k or 'Hair' in k else 'Body' if 'Body' in k else 'DayCloth'; q.data.materials[i]=emit(k+'t',(1.13,1.09,1.03),R+f'/Characters/Hero/T_Hero_{T}_Color.png')
        outline(q,.0115)
    root=rig.parent or rig; root.matrix_world=Matrix.Translation(U(x,0,z))@Matrix.Rotation(math.radians(turn),4,'Z')@root.matrix_world
if SIDE and '진열대' in WHAT[0]:
    for k,x in (('A',-6.6),('B',.2),('C',7)): stall(k,x,2.6)
    shopprop('GuestTable',-6.6,-1.6); shopprop('BreadShelf',-3,-1); shopprop('ChopBlock',.4,-1); shopprop('Pantry',4.4,-1); hero(-1.3,-1.3); folk('Farmer',2.2,-1.4); folk('Lady',7.4,-1.4)
    cam((.2,14.2,-13.6),44,0,30); shot(OUT_+'/나란히_진열대.png')
elif SIDE:      # 게임에 있는 것(왼쪽)과 후보를 한 줄로
    shopprop('GuestTable',-8.6,1.4); shopprop('BreadShelf',-5.7,2.2); tree(-9.6,4.6,1.0); forest('Env_Rock_A',-6.4,.2,-1.2,1.1); [well(k,x,.4) for k,x in (('A',-2.6),('B',1.6),('C',5.6))]; folk('Farmer',-.5,-1.6); folk('Lady',-4.8,-1.4); hero(3.6,-1.5)
    cam((-1.2,13.6,-14.4),43,0,30); shot(OUT_+'/나란히_우물.png')
else:
    P=bpy.data
    well(W_,.4,-.6); ST={k:stall(k,5.6,4.2) for k in S_}
    B=vg.V(); vg.house(B,random.Random(1),8.8,wins=(.16,.84),roof='B9603F',sign=True); put(B,'가게앞',-4.2,5,2048,vg.FAR); T=P.objects.new('글',P.curves.new('글','FONT')); sc.collection.objects.link(T); T.data.body='Sandwich'; T.data.font=P.fonts.load(R+'/Fonts/Jua-Regular.ttf'); T.data.size=.85; T.data.align_x='CENTER'; T.data.extrude=.01; T.rotation_euler=(math.radians(90),0,math.radians(180)); T.location=U(-4.2,3.22,4.4); T.data.materials.append(emit('글자',(.9,.8,.6),shade=None))
    B=vg.V(); vg.house(B,random.Random(2),5.6,roof=vg.SLATE,wall='CDBB92'); put(B,'집1',-12.8,6,2048,vg.FAR); B=vg.V(); vg.house(B,random.Random(3),6,roof='A54C3A',wall='C5CAC4',wins=(.25,.75)); put(B,'집2',14,6,2048,vg.FAR)
    prop(vg.bench,'벤치',-8.2,.6); L=prop(vg.lamp,'등불',-10.4,3.6); again(L,9.6,3.4); BA=prop(vg.barrel,'통',2.0,4.7); CR=prop(vg.crate,'궤짝',9.0,4.7); f=prop(vg.fence,'울타리',-6.2,-7.5); again(f,6,-7.5)
    for a in ((-14,2.6,1.1),(14.2,2.4,1.15),(2.6,8.4,1.1),(7.6,8.8,1.3)): tree(*a)
    for a in ((-12.8,-5.6,1.2),(-10.9,-6.5,1),(12.4,-5.9,1.3),(-3,-7.7,.8),(2.7,-7.7,.8)): bush(*a)
    forest('Env_Rock_A',13.2,.15,-3.8,1.0); [forest('Env_Flower',x+dx,0,z+dz,2.2) for x,z in ((10.8,-6.3),(-13.7,-4.2)) for dx,dz in ((0,0),(.4,.2),(.2,-.3))]
    [forest('Env_Grass',x,0,z,2.4,rnd.uniform(0,360)) for x,z in ((-11,-4.6),(-7,-7),(9.5,-6.8),(11.8,-2.9),(-13.4,1.4),(12.6,1.3),(1,7),(4,-7.2),(-15,-3.4))]
    hero(3.6,2.3,180); folk('Lady',-8.2,-.3); folk('OldMan',-1.6,-1.6,-20); folk('Farmer',8,-3.6,30); folk('Squirrel',-9.6,-3.3,-30)
    ph=math.radians(58)
    for k in S_:
        for q,L in ST.items():
            for o in L: o.hide_render=q!=k
        BA.location=U(1.4 if k=='B' else 2.0,0,4.7); CR.location=U(9.6 if k=='B' else 9.0,0,4.7)
        if '광장' in WHAT: cam((0,27*math.sin(ph),1.3-27*math.cos(ph)),58,0); shot(f'{OUT_}/광장_{W_}{k}.png')      # 마을 시안의 카메라
        if '진열대' in WHAT: cam((5.4,6.6,-5.6),32,0,38); shot(f'{OUT_}/진열대_{k}.png')
    if '우물' in WHAT: cam((-4.6,5.9,-7.6),34,36,33); shot(f'{OUT_}/우물_{W_}.png')
print('RESULT 끝',W_,S_)
