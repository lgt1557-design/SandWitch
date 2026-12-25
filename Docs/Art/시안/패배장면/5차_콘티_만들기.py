# 패배 장면 콘티: 게임 모형으로 만든 움직이는 그림. blender -b -P die.py -- <a|b> <처음> <끝> <건너뛰기>
import bpy,sys,math,random
from mathutils import Vector,Euler,Matrix
V,F0,F1,ST=sys.argv[-4],int(sys.argv[-3]),int(sys.argv[-2]),int(sys.argv[-1])
R='C:/SandWitch/SandWitch_Unity/';A=R+'Assets/_Project/Art/'
OUT0='C:/Users/user/AppData/Local/Temp/claude/s/318543286315/scratchpad/die/';OUT=OUT0+sys.argv[-5]+'/'
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;col=sc.collection
def mat(n,img=None,c=(1,1,1)):
    m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True
    if img:
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(img,check_existing=True);m.node_tree.nodes.active=t
    return m
def lin(h): return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))
bpy.ops.import_scene.fbx(filepath=A+'Characters/Witch/Char_Witch.fbx')
wit=bpy.data.objects['Char_Witch'];rig=bpy.data.objects['Rig_Witch'];bpy.data.objects['Bubble'].hide_render=True
body=mat('wb',A+'Characters/Witch/T_Witch_Color.png');face=mat('wf',A+'Characters/Witch/T_Witch_Face_Hungry.png')
wit.data.materials[0]=body;wit.data.materials[1]=face
if not rig.animation_data: rig.animation_data_create()
act=bpy.data.actions['Rig_Witch|Rig_Witch|Sit'];rig.animation_data.action=act
if hasattr(rig.animation_data,'action_slot') and act.slots: rig.animation_data.action_slot=act.slots[0]
FACE={k:bpy.data.images.load(A+f'Characters/Witch/T_Witch_Face_{k}.png') for k in('Hungry','Happy','Normal')}
def setface(k): face.node_tree.nodes.active.image=FACE[k]
before=set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=A+'Food/Food_Basic/Food_Basic.fbx')
food=mat('food',A+'Food/Food_Basic/Food_Basic.png');SRC={}
for o in set(bpy.data.objects)-before:
    o.hide_render=True
    if o.type=='MESH': SRC[o.name]=o
def inst(n,par):
    s=SRC[n];me=s.data.copy();me.transform(Matrix.Rotation(math.pi,4,'X')@s.matrix_world.to_3x3().to_4x4());me.materials.clear();me.materials.append(food)   # 길이 X, 위 Z
    for p in me.polygons: p.material_index=0
    o=bpy.data.objects.new('i_'+n,me);col.objects.link(o);o.parent=par;return o
def poly(n,pts,m,par=None):
    me=bpy.data.meshes.new(n);me.from_pydata([(x,0,z) for x,z in pts],[],[list(range(len(pts)))]);me.materials.append(m)
    o=bpy.data.objects.new(n,me);col.objects.link(o);o.parent=par;return o
# 배경
bg=poly('bg',[(-1,-.5625),(1,-.5625),(1,.5625),(-1,.5625)],mat('bg',(OUT0+'f/shot_wide.png' if V=='g' else OUT0+'f/bgblur.png')));uv=bg.data.uv_layers.new();
for l,c in zip(uv.data,((0,0),(1,0),(1,1),(0,1))): l.uv=c
bg.scale=(2.6,)*3;bg.location=(0,3,.95)
cam=bpy.data.cameras.new('c');cam.sensor_width=36;cam.lens=34;cam.clip_start=.004;co=bpy.data.objects.new('c',cam);col.objects.link(co);sc.camera=co;co.rotation_euler=(math.pi/2,0,0)
hold=bpy.data.objects.new('hold',None);col.objects.link(hold)   # 나를 감싼 샌드위치. 카메라와 함께 움직인다
# 빵: 길이를 세로로, 속살이 가운데를 본다
L=inst('BreadTop_White',hold);RR=inst('BreadTop_White',hold)
ROT_L=Matrix.Rotation(-math.pi/2,4,'Y');ROT_R=Matrix.Rotation(math.pi/2,4,'Y')
print('BREAD',[tuple(round(v[i],3) for i in range(3)) for v in (Vector(L.bound_box[0]),Vector(L.bound_box[6]),Vector(RR.bound_box[0]),Vector(RR.bound_box[6]))])
# 재료: 화면 가장자리를 둘러싸고 가운데만 남긴다 (이름, 화면에서의 각도, 거리, 앞뒤, 크기)
ING=[('Lettuce',200,.105,.30,1.0),('Lettuce',-20,.105,.31,1.0),('Cheddar',95,.085,.30,.75),('Ham',150,.092,.28,.8),('Tomato',30,.09,.27,.9),('Salami',262,.112,.28,.85),('American',230,.10,.26,.6),('Lettuce',75,.10,.25,.95),('Bacon',320,.095,.25,.8),('Tomato',165,.10,.24,.8),('Cucumber',2,.10,.24,.75),('Lettuce',285,.10,.23,.95)]
random.seed(4);ings=[]
for i,(n,a,d,y,s) in enumerate(ING):
    o=inst('One_'+n,hold);ings.append((o,math.radians(a),d,y,s,random.uniform(-.5,.5),random.uniform(-.35,.35)))
cam.clip_start=.001
FACE['Evil']=bpy.data.images.load(OUT0+'f/smug.png')
FACE['Eat']=bpy.data.images.load(OUT0+'f/noface.png')
BK=mat('bk',c=(0,0,0));black=poly('black',[(-1,-1),(1,-1),(1,1),(-1,1)],BK)
FPS=24;HOLD=.12;hold.scale=(HOLD,)*3
def cl(x): return max(0,min(1,x))
def eo(x): x=cl(x);return 1-(1-x)**3
def ei(x): return cl(x)**3
def back(x): x=cl(x);c=1.7;return 1+(c+1)*(x-1)**3+c*(x-1)**2
def ss(x): x=cl(x);return x*x*(3-2*x)
# 얼굴 그림에서 세모 입의 가운데가 있는 자리
bpy.context.view_layer.update();ev=wit.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();uvl=me.uv_layers.active.data
best=None
for p in me.polygons:
    if p.material_index!=1: continue
    for li in p.loop_indices:
        u=uvl[li].uv;q=(u[0]-.5)**2+(u[1]-(1-(1500+210)/2142))**2
        if best is None or q<best[0]: best=(q,wit.matrix_world@me.vertices[me.loops[li].vertex_index].co)
MP=best[1].copy();print('MOUTH',best)
hx=[(wit.matrix_world@v.co).x for v in me.vertices if (wit.matrix_world@v.co).z>.86];print('HAT',min(hx),max(hx));HATW=max(hx)-min(hx)
FZ=.80
# 소스: 화면 바로 앞에서 지그재그로 뿌려진다
SY=.19
def zig(pts,amp,wl):
    P=[Vector(p) for p in pts];out=[];s=0
    for a,b in zip(P,P[1:]):
        L_=(b-a).length;n=max(2,int(L_/.0011));d=(b-a)/L_;nrm=Vector((-d.y,d.x))
        for i in range(n):
            x=a+d*L_*i/n;out.append((x+nrm*amp*math.sin((s+L_*i/n)/wl*2*math.pi)));
        s+=L_
    # 모서리를 둥글린다
    for _ in range(6): out=[out[0]]+[(a+b*2+c)/4 for a,b,c in zip(out,out[1:],out[2:])]+[out[-1]]
    return out
def tube(pts,r,m,y):
    cu=bpy.data.curves.new('s','CURVE');cu.dimensions='3D';cu.bevel_depth=r;cu.bevel_resolution=3;cu.use_fill_caps=True;cu.bevel_factor_mapping_end='SPLINE';cu.materials.append(m)
    sp=cu.splines.new('POLY');sp.points.add(len(pts)-1)
    for q,p in zip(sp.points,pts): q.co=(p.x,y,p.y,1)
    o=bpy.data.objects.new('s',cu);col.objects.link(o);return o
def ball(m,par,rx,ry,rz,top=False):
    import bmesh
    bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=16,v_segments=10,radius=1)
    if top:
        for v in bm.verts: v.co.z-=1
    me=bpy.data.meshes.new('b');bm.to_mesh(me);bm.free();me.materials.append(m);o=bpy.data.objects.new('b',me);col.objects.link(o);o.parent=par;o.scale=(rx,ry,rz);return o
class Sauce:
    def __init__(s,pts,amp,wl,c,hi,t0,t1,r,seeds):
        s.root=bpy.data.objects.new('sr',None);col.objects.link(s.root);s.root.parent=hold
        s.p=zig(pts,amp,wl);s.t0,s.t1=t0,t1;m=mat('sc',c=lin(c));h=mat('sh',c=lin(hi));s.r=r
        s.a=tube(s.p,r,m,SY);s.h=tube([q+Vector((-r*.3,r*.38)) for q in s.p],r*.17,h,SY-r*1.02)
        s.tip=ball(m,s.root,r*1.35,r*1.2,r*1.35);s.st=ball(m,s.root,r*.62,r*.62,1)
        for o in(s.a,s.h): o.parent=s.root
        s.d=[];rnd=random.Random(len(pts)*7+int(t0*10));N=len(s.p)
        for k in range(9):
            i=int(N*(k+.6)/9.4);s.d.append((i/N,s.p[i],ball(m,s.root,r*rnd.uniform(.5,.75),r*.6,.001,True),rnd.uniform(.006,.017)))
        s.sd=[]
        for k in range(seeds):
            i=rnd.randrange(N);q=s.p[i]+Vector((rnd.uniform(-.5,.5)*r,rnd.uniform(-.5,.3)*r));b=ball(mat('sd',c=lin(rnd.choice(('8E1A10','FFD27A','B3240F')))),s.root,r*.17,r*.1,r*.24);b.location=(q.x,SY-r*1.0,q.y);b.rotation_euler=(0,rnd.uniform(0,3),0);s.sd.append((i/N,b))
    def set(s,t,k):
        u=cl((t-s.t0)/(s.t1-s.t0));on=u>0 and k>0
        for o in s.root.children: o.hide_render=not on
        if not on: return
        s.root.scale=(k,1,k);s.root.rotation_euler=(0,-1.5*(1-k),0)
        for o in(s.a,s.h): o.data.bevel_factor_end=max(.002,u)
        q=s.p[min(len(s.p)-1,int(u*len(s.p)))];s.tip.location=(q.x,SY,q.y)
        s.st.hide_render=u>=1;s.st.scale=(s.r*.62,s.r*.62,.15);dv=Vector((0,1)) if q.y>.0 or abs(q.x)>.075 else Vector((.35,-1)).normalized();s.st.location=(q.x+dv.x*.15,SY-.004,q.y+dv.y*.15);s.st.rotation_euler=(0,math.atan2(dv.x,dv.y),0)
        for i,q,o,L_ in s.d:
            v=(t-(s.t0+(s.t1-s.t0)*i)-.12)/1.0;o.hide_render=v<=0;o.location=(q.x,SY,q.y+s.r*.2);o.scale.z=max(.0005,(L_*eo(v)+s.r)*.5)
        for i,b in s.sd: b.hide_render=u<i
mayo=Sauce([(.062,.050),(-.074,.050),(-.084,.036),(-.084,-.050)],.0085,.0165,'FFF6DC','FFFFFF',3.35,4.15,.0036,0)
chili=Sauce([(.086,.046),(.086,-.036),(.070,-.049),(-.066,-.049)],.0085,.0165,'EC4A14','FFC29A',3.70,4.50,.0036,70)
# 세모 입: 얼굴 앞에 따로 띄워 턱보다 크게 벌어진다
RED=mat('red',c=lin('8E2430'));DK=mat('dk',c=lin('12040A'));MID=mat('mid',c=lin('4A0C18'));TG=mat('tg',c=lin('EE8C90'));INK=mat('ink',c=lin('1a120e'))
MY=MP.y-.020;MT=MP.z+.017;MH=.0245;MW=.0195;MZ=MT-MH*.34
mouth=bpy.data.objects.new('mouth',None);col.objects.link(mouth);mparts=[]
def bez(a,b,c,d,n): return [a*(1-s)**3+b*3*s*(1-s)**2+c*3*s*s*(1-s)+d*s**3 for s in [i/n for i in range(n)]]
def lips(w,h,g):   # 위는 살짝 휜 선, 아래로 갈수록 좁아지는 둥근 입
    V_=Vector;a=w*.90
    R=bez(V_((a,.012*h)),V_((w*1.03,-.01*h)),V_((w*1.03,-.10*h)),V_((w*.95,-.22*h)),6)+bez(V_((w*.95,-.22*h)),V_((w*.80,-.66*h)),V_((w*.46,-h)),V_((0,-h)),18)
    out=bez(V_((-a,.012*h)),V_((-w*.40,-.045*h)),V_((w*.40,-.045*h)),V_((a,.012*h)),14)+R+[V_((0,-h))]+[V_((-p.x,p.y)) for p in reversed(R[1:])]
    m=V_((0,-h*.42));return [p+(p-m).normalized()*g for p in out]
def drawmouth(k,wob):
    for o in mparts: bpy.data.objects.remove(o)
    mparts.clear()
    if k<=.05: return
    w,h=MW*(.55+.45*k),MH*k*wob;mouth.location=(0,MY,MT)
    def add(pts,m,y): o=poly('m',[(p[0],p[1]) for p in pts],m,mouth);o.location.y=y;mparts.append(o)
    I=lips(w,h,0);add(lips(w,h,.00105),INK,0);add(I,RED,-.0005)
    def ell(rx,rz): return [(rx*w*math.cos(q*math.pi/24),-h*.36+rz*h*math.sin(q*math.pi/24)) for q in range(48)]
    add(ell(.70,.27),MID,-.0007);add(ell(.54,.20),DK,-.0009)
    lo=[p for p in I if p.y<-h*.70];x0=max(p.x for p in lo)   # 혀: 입 아래쪽을 채운다
    n=max(range(len(lo)),key=lambda i:lo[i].x);add([(x0*math.cos(q*math.pi/16),-h*.70+h*.13*math.sin(q*math.pi/16)) for q in range(17)][::-1]+[(p.x,p.y) for p in lo],TG,-.0011)
def state(t):
    rng=random.Random(int(t*FPS));p=ss((t-.2)/.85);Z=.203*(.66/.203)**p+.05*ss((t-1.0)/4)
    if t>1.05: Z=.66+.05*ss((t-1.05)/3.5)
    fx,fy=(205/1920-.5)*(1-p),(.5-345/1080)*(1-p)*.5625    # 얼굴이 화면에서 있는 자리 (가로 크기 기준)
    if V=='g':
        s=Z/.203;bg.hide_render=False;co.location=(0,0,0);w=36/34   # 거리 1에서의 화면 너비
        bg.scale=(w/2*s*4/3,1,w/2*s);bg.location=(fx*w-(205/1920-.5)*w*s-w*s/6,1,fy*w-(.5-345/1080)*.5625*w*s)
        for o in col.objects:
            if o not in(bg,) and o.type!='EMPTY': o.hide_render=True
        return
    dist=HATW/Z*34/36;suck=ei((t-5.15)/.85);y0=-.02-dist
    D0=MY-y0;y=MY-D0*(.006/D0)**(cl((t-5.15)/.97)**1.5);z=FZ+(MZ-FZ)*ss((t-4.6)/1.1)
    cam.shift_x,cam.shift_y=-fx,-fy
    k=0
    for h,am in((2.2,.010),):
        if t>=h: k+=am*math.exp(-(t-h)*9)
    if 5.0<t<6.0: k+=.0012*(1-suck)
    jx,jz=rng.uniform(-k,k),rng.uniform(-k,k);co.location=(jx,y,z+jz);co.rotation_euler=(math.pi/2,0,0);hold.location=(jx*.5,y,z+jz*.5)
    # 빵, 재료, 소스가 한 덩어리로: 살짝 부풀었다가 함께 오므라들며 들어간다
    q=cl((t-5.1)/.95);g=1+.05*math.sin(math.pi*cl((t-4.98)/.26))-.42*q**2.2;H=min(HOLD,(MY-y)*2.0);hold.scale=(H*g,H,H*g);hold.rotation_euler=(0,-.30*q**2.2,0)
    bg.location=(0,y+3,z);bg.scale=(2.7,)*3
    # 표정: 웃는 얼굴 → 사악한 얼굴 → 눈 감고 세모 입
    setface('Normal' if t<.92 else 'Evil' if t<4.65 else 'Eat')
    drawmouth(back((t-4.65)/.28) if t>=4.65 else 0,1+.03*math.sin(t*26)*cl((t-4.95)*5))
    # 빵
    c=ei((t-1.75)/.45);gap=.62+(.122-.62)*c;on=t>1.75
    if t>2.2: gap=.122+.018*math.exp(-(t-2.2)*8)*math.cos((t-2.2)*30)
    vb=0;L.hide_render=RR.hide_render=not on or vb>=1
    for o,rot,sd in((L,ROT_L,-1),(RR,ROT_R,1)):
        g=gap*(1-vb);o.matrix_local=Matrix.Translation((sd*g,.33,0))@Matrix.Rotation(sd*(.75-.35*c),4,'Z')@rot@Matrix.Diagonal((1-vb,1-vb*.9,1-vb,1))
    # 재료: 하나씩 붙고, 끝에 입으로 돌며 빨려 들어간다
    for i,(o,a,d,fy_,s,r1,r2) in enumerate(ings):
        u=(t-2.35-i*.075)/.22;v=0;o.hide_render=u<=0 or v>=1
        if o.hide_render: continue
        e=back(u);r=(d+(1-e)*.4)*(1-v);A_=a+1.8*v
        o.location=(math.cos(A_)*r*1.16,fy_-.04*(1-cl(u)),math.sin(A_)*r*.86)
        o.rotation_euler=Euler((-math.pi/2-.25*math.sin(a),r1+(1-cl(u))*3+v*3,a*.2+r2),'XYZ');o.scale=(s*.58*(1-v),)*3
    ks=1;mayo.set(t,ks);chili.set(t,ks)
    black.hide_render=t<6.14;black.location=(0,co.location.y+.002,z)
sh=sc.display.shading;sc.render.engine='BLENDER_WORKBENCH';sh.light='FLAT';sh.color_type='TEXTURE';sh.show_object_outline=V!='g';sh.object_outline_color=(.08,.05,.03);sh.show_backface_culling=False
sc.display.render_aa='8';sc.view_settings.view_transform='Standard';sc.render.resolution_x,sc.render.resolution_y=1280,720;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=92
sc.frame_set(1)
for f in range(F0,F1,ST):
    state(f/FPS);bpy.context.view_layer.update();sc.render.filepath=f'{OUT}{V}/{f:03d}.jpg';bpy.ops.render.render(write_still=True)
print('DONE')
