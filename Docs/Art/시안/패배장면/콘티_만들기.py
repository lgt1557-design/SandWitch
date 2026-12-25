# 패배 장면 콘티: 게임 모형으로 만든 움직이는 그림. blender -b -P die.py -- <a|b> <처음> <끝> <건너뛰기>
import bpy,sys,math,random
from mathutils import Vector,Euler,Matrix
V,F0,F1,ST=sys.argv[-4],int(sys.argv[-3]),int(sys.argv[-2]),int(sys.argv[-1])
R='C:/SandWitch/SandWitch_Unity/';A=R+'Assets/_Project/Art/'
OUT='C:/Users/user/AppData/Local/Temp/claude/s/318543286315/scratchpad/die/v3/'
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
bg=poly('bg',[(-1,-.5625),(1,-.5625),(1,.5625),(-1,.5625)],mat('bg',R+'Docs/Art/시안/숲배경/A1_단정한빈터.png'));uv=bg.data.uv_layers.new();
for l,c in zip(uv.data,((0,0),(1,0),(1,1),(0,1))): l.uv=c
bg.scale=(2.6,)*3;bg.location=(0,3,.95)
cam=bpy.data.cameras.new('c');cam.sensor_width=36;cam.lens=34;cam.clip_start=.004;co=bpy.data.objects.new('c',cam);col.objects.link(co);sc.camera=co;co.rotation_euler=(math.pi/2,0,0)
hold=bpy.data.objects.new('hold',None);col.objects.link(hold)   # 나를 감싼 샌드위치. 카메라와 함께 움직인다
# 빵: 길이를 세로로, 속살이 가운데를 본다
L=inst('BreadTop_White',hold);RR=inst('BreadTop_White',hold)
ROT_L=Matrix.Rotation(-math.pi/2,4,'Y');ROT_R=Matrix.Rotation(math.pi/2,4,'Y')
print('BREAD',[tuple(round(v[i],3) for i in range(3)) for v in (Vector(L.bound_box[0]),Vector(L.bound_box[6]),Vector(RR.bound_box[0]),Vector(RR.bound_box[6]))])
# 재료: 화면 가장자리를 둘러싸고 가운데만 남긴다 (이름, 화면에서의 각도, 거리, 앞뒤, 크기)
ING=[('Lettuce',200,.105,.30,1.0),('Lettuce',-20,.105,.31,1.0),('Cheddar',95,.085,.30,.75),('Ham',150,.092,.28,.8),('Tomato',30,.09,.27,.9),('Salami',270,.082,.28,.85),('American',230,.10,.26,.6),('Lettuce',75,.10,.25,.95),('Bacon',320,.095,.25,.8),('Tomato',165,.10,.24,.8),('Pepperoni',5,.10,.24,.75),('Lettuce',285,.10,.23,.95)]
random.seed(4);ings=[]
for i,(n,a,d,y,s) in enumerate(ING):
    o=inst('One_'+n,hold);ings.append((o,math.radians(a),d,y,s,random.uniform(-.5,.5),random.uniform(-.35,.35)))
# 마녀의 입
MK=mat('ink',c=lin('1a120e'));RED=mat('red',c=lin('7d1626'));DK=mat('dk',c=lin('2c070d'));TG=mat('tg',c=lin('e8788a'));WH=mat('wh',c=lin('fffaf0'));BK=mat('bk',c=(0,0,0))
mouth=bpy.data.objects.new('mouth',None);col.objects.link(mouth);mparts=[]
def ell(w,h,n=48,z=0,x=0): return [(x+w*math.cos(t*2*math.pi/n),z+h*math.sin(t*2*math.pi/n)) for t in range(n)]
def drawmouth(w,h):
    for o in mparts: bpy.data.objects.remove(o)
    mparts.clear()
    if h<=0: return
    def add(pts,m,y):
        o=poly('m',pts,m,mouth);o.location.y=y;mparts.append(o)
    k=max(.0022,.05*h);add(ell(w+k,h+k),MK,0);add(ell(w,h),RED,-.0006);add(ell(w*.5,h*.45,z=h*.1),DK,-.0012)
    add([(x,z) for x,z in ell(w*.62,h*.36,z=-h*.55)],TG,-.0018)
    e=ell(w*.985,h*.985,96);up=[p for p in e if p[1]>h*.62]
    if len(up)>2: add(up,WH,-.0024)
    lo=[p for p in e if p[1]<-h*.80]
    if len(lo)>2: add(lo,WH,-.0024)
# 화면 가득한 이. 위아래에서 다물린다
teeth=[bpy.data.objects.new('t%d'%s,None) for s in(0,1)]
for s,e in enumerate(teeth):
    col.objects.link(e);e.parent=co;sg=1 if s==0 else -1
    o=poly('gum',[(-.06,sg*.012),(.06,sg*.012),(.06,sg*.09),(-.06,sg*.09)],RED,e);o.location=(0,0,0)
    for i in range(-3,4):
        c=i*.0085+(0 if s==0 else .00425);w=.0041;p=[(c-w,sg*.014),(c+w,sg*.014)]+[(c+w*math.cos(t),-sg*0+sg*(.0028-.0028*math.sin(t))) for t in [j*math.pi/8 for j in range(9)]]
        for m,g,y in((MK,1.12,-.0002),(WH,1,-.0004)):
            q=poly('tooth',[(c+(x-c)*g,z-(sg*.0005 if g>1 else 0)) for x,z in p],m,e);q.location.y=y
black=poly('black',[(-1,-1),(1,-1),(1,1),(-1,1)],BK);black.hide_render=True
# 밖에서 볼 때의 샌드위치
sw=bpy.data.objects.new('sw',None);col.objects.link(sw);SW=[]
for n,z in(('BreadBottom_White',0),('One_Lettuce',.05),('One_Ham',.058),('One_Cheddar',.07),('One_Tomato',.075),('One_Lettuce',.085),('BreadTop_White',.10)):
    for x in((0,) if 'Bread' in n else(-.19,0,.19)):
        o=inst(n,sw);o.location=(x,0,z);SW.append(o)
def cl(x): return max(0,min(1,x))
def eo(x): x=cl(x);return 1-(1-x)**3
def ei(x): return cl(x)**3
def back(x): x=cl(x);c=1.7;return 1+(c+1)*(x-1)**3+c*(x-1)**2
def ss(x): x=cl(x);return x*x*(3-2*x)
FPS=24;MZ=.765
def state(t):
    rng=random.Random(int(t*FPS));outside=V=='b' and t>=2.45
    # 카메라: 살짝 밀려났다가 마녀에게 끌려간다
    y=-1.25+.05*ss(t/1.2);zc=.80
    pull=0
    if not outside:
        pull=ei((t-1.95)/1.25) if V=='a' else ei((t-1.95)/1.6)*.5
        y+=(1.25-.05-.128)*pull;zc+=(MZ-.80)*ss((t-1.7)/.9)
    if outside: y=-.86;zc=.77
    k=0
    for h,am in((.80,.012),(1.95,.006)):
        if t>=h: k+=am*math.exp(-(t-h)*9)
    if 2.0<t<3.2 and not outside: k+=.0015
    co.location=(rng.uniform(-k,k),y,zc+rng.uniform(-k,k));hold.location=(0,y,zc)
    vis=not outside
    L.hide_render=RR.hide_render=not vis
    # 양옆에서 빵이 닫힌다
    c=ei((t-.35)/.45);gap=.62+(.112-.62)*c
    if t>.80: gap=.112+.018*math.exp(-(t-.8)*8)*math.cos((t-.8)*30)
    gap-=(.022 if V=='a' else .112)*ss((t-1.95)/.3)
    for o,rot,sd in((L,ROT_L,-1),(RR,ROT_R,1)):
        o.matrix_local=Matrix.Translation((gap if sd>0 else -gap,.33,0))@Matrix.Rotation(sd*(.75-.35*c),4,'Z')@rot
    # 재료가 하나씩 달라붙는다
    for i,(o,a,d,fy,s,r1,r2) in enumerate(ings):
        u=(t-1.0-i*.075)/.22;o.hide_render=not vis or u<=0
        if o.hide_render: continue
        e=back(u);sq=1-ss((t-1.95)/.3)*(.75 if V=='b' else .12)
        dist=d*sq+(1-e)*.4
        o.location=(math.cos(a)*dist*1.12,fy-.04*(1-cl(u)),math.sin(a)*dist*.95)
        o.rotation_euler=Euler((-math.pi/2-.25*math.sin(a),r1+(1-cl(u))*3,a*.2+r2),'XYZ');o.scale=(s*(.56 if V=='a' else .56+.35*ss((t-1.95)/.3)),)*3
    # 표정과 입
    setface('Hungry');op=0
    if V=='a': op=back((t-1.75)/.45)
    if outside:
        T=t-2.45
        op=back((T-.35)/.25) if T<1.02 else 0
        if T>=1.02: setface('Happy')
        sw.hide_render=False
        for o in SW: o.hide_render=T>=1.02
        q=ei((T-.62)/.42);p=Vector((.0,-.52,.712-.12*(1-back(T/.3)))).lerp(Vector((0,-.13,MZ-.03)),q);p.z+=.10*math.sin(math.pi*q)
        s=.33+(.15-.33)*q;sw.matrix_world=Matrix.Translation(p)@Matrix.Rotation(-.25*(1-q)+.03*math.sin(t*22)*(1-q),4,'Y')@Matrix.Rotation(.35+(math.pi/2-.35)*q,4,'Z')@Matrix.Translation((0,0,-.08))@Matrix.Scale(s,4)
        ch=math.sin(max(0,T-1.02)*20)*math.exp(-max(0,T-1.02)*1.2) if T>=1.02 else 0
        wit.scale=rig.scale=(1,1,1);rig.scale=(1+.012*ch,1,1-.018*ch)
    else:
        for o in SW: o.hide_render=True
    wmax,hmax=(.046,.040) if V=='a' else(.038,.036)
    mouth.location=(0,-.112,MZ-.006);drawmouth(.012+(wmax-.012)*op,hmax*op if op>.02 else 0)
    # 입 속으로 들어간 뒤 이가 다물린다
    bite=ei((t-3.1)/.26) if V=='a' else 0
    for s_,e in enumerate(teeth):
        sg=1 if s_==0 else -1;e.location=(0,sg*(.0145*(1-bite))*.4,-.0136);e.scale=(.4,)*3
        e.rotation_euler=(-math.pi/2,0,0);on=V=='a' and t>3.0
        for ch_ in e.children: ch_.hide_render=not on
    black.hide_render=not((V=='a' and t>3.5)or(V=='b' and 2.27<t<2.45));black.location=(0,co.location.y+.006,zc)
sh=sc.display.shading;sc.render.engine='BLENDER_WORKBENCH';sh.light='FLAT';sh.color_type='TEXTURE';sh.show_object_outline=True;sh.object_outline_color=(.08,.05,.03);sh.show_backface_culling=False
sc.display.render_aa='8';sc.view_settings.view_transform='Standard';sc.render.resolution_x,sc.render.resolution_y=1280,720;sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=92
sc.frame_set(1)
for f in range(F0,F1,ST):
    state(f/FPS);bpy.context.view_layer.update();sc.render.filepath=f'{OUT}{V}/{f:03d}.jpg';bpy.ops.render.render(write_still=True)
print('DONE')
