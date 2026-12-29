# 가게 앞면과 광장 바닥 후보를 찍는다. blender -b --factory-startup -P front_view.py -- 결과폴더 앞면(ABC) 바닥(A|B|C) [광장,앞면,바닥,나란히]
import sys,os; HERE_=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE_); sys.dont_write_bytecode=True
A_=sys.argv[sys.argv.index('--')+1:]; FR,FL,DO=A_[1],A_[2],A_[3].split(','); sys.argv=['x','--',A_[0],'B','A','광장']; __file__=os.path.join(HERE_,'village_view.py')
T_=open(__file__,encoding='utf-8').read(); i,j,k=T_.index("flat('풀밭'"),T_.index('def stall('),T_.index("if SIDE and"); exec(compile(T_[:i]+T_[j:k],'마을','exec'))
import front as fr, bmesh
ph=math.radians(58)
def ground(name,q,h,tint,s=5):      # 숲의 흙 그림을 색만 바꿔 깐다 (게임의 숲 바닥과 같은 방법)
    o=shape(name,[tuple(U(x,h,z)) for x,z in q],[tuple(range(len(q)))],(0,0,0)); o.modifiers.clear(); o.data.materials.clear(); src=tex('Env/Forest/T_Forest_Dirt.png'); i=bpy.data.images.new(name,*src.size); a=np.empty(len(src.pixels),np.float32); src.pixels.foreach_get(a); a=a.reshape(-1,4); a[:,:3]*=tint; i.pixels.foreach_set(a.ravel()); i.update()
    uv=o.data.uv_layers.new(name='UVMap'); [setattr(uv.data[l.index],'uv',(-o.data.vertices[l.vertex_index].co.x/s,-o.data.vertices[l.vertex_index].co.y/s)) for l in o.data.loops]; m=toonmat(name,i,0); m.use_backface_culling=False; o.data.materials.append(m); return o
blob=lambda rx,rz,w,s: [(rx*q*math.cos(t),-.7+rz*q*math.sin(t)) for n in range(72) for t in [n/72*6.2832] for q in [1+w*math.sin(5*t+s)+w*.8*math.sin(11*t+2*s)]]
def band(z0,z1,s): X=np.linspace(-45,45,140); return [(x,z0+.12*math.sin(x*1.3+s)+.07*math.sin(x*3.1)) for x in X]+[(x,z1+.12*math.sin(x*1.1+s)+.07*math.sin(x*2.7+1)) for x in X[::-1]]
DIRT=(.74,.74,.74); ground('풀밭',[(-45,-30),(45,-30),(45,45),(-45,45)],-.05,(.50,.84,.56)); ground('흙길',band(-2.6,.8,1),-.04,DIRT); ground('광장 흙',blob(12.75,6.85,.012,2),-.03,DIRT)
def floor(k,x=0,z=0): b=vg.V(); fr.FLOOR[k](b,random.Random(8)); return put(b,"바닥"+k,x,z,4096,fr.SHOP["A"],"floor_stone",0,y=-.03)
if FL!='C': shape_=[(12.35*math.cos(n/72*6.2832),-.7+6.42*math.sin(n/72*6.2832)) for n in range(72)]; flat('돌 밑',shape_,-.02,'695D51')
floor(FL)
# 게임에 있는 간판과 벽 등불을 그대로 떼어 쓴다
SG=next(o for o in bring_in('Env/Shop/Env_Shop.fbx') if o.name=='Signs'); SHOPO={o.name:o for o in bpy.data.objects if o.name in('Wall_Front','Floor_Kitchen','Lamps')}
for o in list(bpy.data.objects):
    if o.type=='MESH' and o.name in('Wall_Left','Wall_Right','Wall_Back','Wall_Mid','Floor_Back','Floor_Hall','Pickup','Lamps'): bpy.data.objects.remove(o)
SM=toonmat('Signs',tex('Env/Shop/T_Shop_Signs_Color.png'),0)
def piece(name,x0,x1):
    b=bmesh.new(); b.from_mesh(SG.data); b.transform(SG.matrix_world); bmesh.ops.delete(b,geom=[f for f in b.faces if not x0<-f.calc_center_median().x<x1],context='FACES'); me=bpy.data.meshes.new(name); b.to_mesh(me); v=np.array([q.co for q in me.vertices]); me.transform(Matrix.Translation(-Vector(((v[:,0].min()+v[:,0].max())/2,v[:,1].min(),(v[:,2].min()+v[:,2].max())/2)))); me.materials.clear(); me.materials.append(SM); return me
PART={'간판':piece('간판',-1.8,1.8),'등불':piece('등불',3.6,4.8)}
def hang(n,x,z,p,tilt=0): o=bpy.data.objects.new(n,PART[n]); sc.collection.objects.link(o); outline(o,.01); o.location=U(x,0,z)+Vector(p); o.rotation_euler.x=math.radians(tilt); return o
def shop(k,x,z):
    b,c2=vg.V(),vg.V(); P=fr.FRONT[k](b,c2,random.Random(1)); L=[put(b,'앞벽'+k,x,z,2048,fr.WALL,'wall'),put(c2,'지붕'+k,x,z,2048,vg.WOOD)]; X,Y,Z,t=P['sign']
    return L+[hang('간판',x,z,(X,Y,Z),t)]+[hang('등불',x,z,(a,.1,h)) for a,h in P['lamps']]
def house(n,x,z,w,roof,pl,cur,door,wins): b,c2=vg.V(),vg.V(); fr.wall(b,w,door,wins,pl,cur); fr.roof_side(b,c2,random.Random(3),w,roof,pl); fr.chimney(c2,w*.25,-1.4,3.4,5.0); put(b,n+'벽',x,z,1024,fr.WALL,'wall'); put(c2,n+'지붕',x,z,1024,vg.WOOD)
if '나란히' in DO:      # 왼쪽이 지금 게임의 가게 앞벽
    for n in ('Wall_Front','Floor_Kitchen'): o=SHOPO[n]; o.data.materials[0]=toonmat(n,tex(f'Env/Shop/T_Shop_{n}_Color.png'),0); n=='Wall_Front' and outline(o,LINE)
    SG.data.materials[0]=SM; outline(SG,.01); SHOPO['Wall_Front'].location+=U(-9.4,0,11); SG.location+=U(-9.4,0,11); SHOPO['Floor_Kitchen'].location+=U(0,.02,-11.5)
    cam((0,10,-15.6),50,0,38); shot(f'{A_[0]}/나란히_바닥_{FL}.png')      # 아래쪽이 지금 게임의 가게 주방 돌바닥
    SHOPO['Floor_Kitchen'].hide_render=True; S3={k:shop(k,4.6,5) for k in FR}; hero(.2,2.6); folk('Farmer',2.2,2.5); shopprop('GuestTable',-1.2,3)
    for k in FR:
        for q,L in S3.items():
            for o in L: o.hide_render=q!=k
        cam((-1.2,10.5,-13.5),30,0,36); shot(f'{A_[0]}/나란히_앞면_{k}.png')
else:
    for o in SHOPO.values():
        try: o.hide_render=True
        except ReferenceError: pass
    SG.hide_render=True
    well('B',.4,-.6); stall('A',5.6,4.2); S3={k:shop(k,-4.2,5) for k in FR}
    house('집1',-12.8,6,5.6,vg.SLATE,'BFB396','8A4B3A',-.9,(1.35,)); house('집2',14,6,6,'8F4A38','A9B0AA','C09A4A',.9,(-1.35,))
    prop(vg.bench,'벤치',-8.2,.6); L=prop(vg.lamp,'등불기둥',-10.4,3.6); again(L,9.6,3.4); prop(vg.barrel,'통',2.0,4.7); prop(vg.crate,'궤짝',9.0,4.7); f=prop(vg.fence,'울타리',-6.2,-7.5); again(f,6,-7.5)
    for a in ((-14,2.6,1.1),(14.2,2.4,1.15),(2.6,8.4,1.1),(7.6,8.8,1.3)): tree(*a)
    for a in ((-12.8,-5.6,1.2),(-10.9,-6.5,1),(12.4,-5.9,1.3),(-3,-7.7,.8),(2.7,-7.7,.8)): bush(*a)
    forest('Env_Rock_A',13.2,.15,-3.8,1.0,90); [forest('Env_Flower',x+dx,0,z+dz,2.2) for x,z in ((10.8,-6.3),(-13.7,-4.2)) for dx,dz in ((0,0),(.4,.2),(.2,-.3))]
    [forest('Env_Grass',x,0,z,2.4,rnd.uniform(0,360)) for x,z in ((-11,-4.9),(-7,-7),(9.5,-6.8),(12.4,-3),(-13.4,1.4),(13,1.3),(1,7),(4,-7.4),(-15,-3.4))]
    hero(3.6,2.3); folk('Lady',-8.2,-.3); folk('OldMan',-1.6,-1.6,-20); folk('Farmer',8,-3.6,30); folk('Squirrel',-9.6,-3.3,-30)
    for k in FR:
        for q,L in S3.items():
            for o in L: o.hide_render=q!=k
        if '광장' in DO: cam((0,27*math.sin(ph),1.3-27*math.cos(ph)),58,0); shot(f'{A_[0]}/마을_{k}{FL}.png')
        if '앞면' in DO: cam((-4.2,7.6,-6.4),30,0,38); shot(f'{A_[0]}/앞면_{k}.png')
    if '바닥' in DO: cam((-3.6,8.6,-8.4),52,14,36); shot(f'{A_[0]}/바닥_{FL}.png')
print('RESULT 끝',FR,FL)
