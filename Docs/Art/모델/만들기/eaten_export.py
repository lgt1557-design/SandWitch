# 먹히는 장면의 모형을 시안(Docs/Art/시안/패배장면/6차, 토끼먹힘/2차)에서 뽑는다. blender -b -P eaten_export.py
#  Eaten_Wrap.fbx  빵 두 쪽, 재료 12개, 소스 두 줄과 그 움직임(60fps, 0초 = 패배 장면의 시작). 원점이 카메라, 앞이 +Y
#  Eaten_Mouth.fbx 벌린 입. 원점이 윗입술 가운데. 가로와 세로를 따로 늘려 벌린다
#  Eaten_Hare.fbx  겁먹은 토끼. 모양 키 Hands가 1이면 두 손을 입가에 모은다
#  T_Eaten_Palette.png 소스와 입의 색
import bpy,math,random
from mathutils import Vector,Euler,Matrix
A='C:/SandWitch/SandWitch_Unity/Assets/_Project/Art/';OUT=A+'Eaten/';FPS=60;END=6.2
PAL=['FFF6DC','FFFFFF','EC4A14','FFC29A','8E1A10','FFD27A','B3240F','1a120e','8E2430','4A0C18','12040A','EE8C90']   # 마요 밝 칠리 밝 씨3 | 선 빨강 중간 어둠 혀
def cl(x): return max(0,min(1,x))
def eo(x): x=cl(x);return 1-(1-x)**3
def ei(x): return cl(x)**3
def back(x): x=cl(x);c=1.7;return 1+(c+1)*(x-1)**3+c*(x-1)**2
def new():
    bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.render.fps=FPS;return sc,sc.collection
def paint(me,i):   # 색판에서 i번째 색
    uv=me.uv_layers.active or me.uv_layers.new()
    for l in uv.data: l.uv=((i+.5)/16,.5)
def export(name,anim=False):
    bpy.ops.export_scene.fbx(filepath=OUT+name,use_selection=False,object_types={'EMPTY','MESH'},bake_anim=anim,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,bake_anim_step=1,mesh_smooth_type='OFF',add_leaf_bones=False,use_mesh_modifiers=False)
# ---------- 색판 ----------
sc,col=new()
im=bpy.data.images.new('p',16,4);px=[]
for y in range(4):
    for x in range(16):
        h=PAL[x] if x<len(PAL) else 'FF00FF';px+=[int(h[k:k+2],16)/255 for k in(0,2,4)]+[1]
im.pixels=px;im.filepath_raw=OUT+'T_Eaten_Palette.png';im.file_format='PNG';im.save()
# ---------- 감싸는 샌드위치 ----------
bpy.ops.import_scene.fbx(filepath=A+'Food/Food_Basic/Food_Basic.fbx');SRC={o.name:o for o in bpy.data.objects if o.type=='MESH'}
sc.render.fps=FPS   # 가져오면 25로 바뀐다
FOOD=bpy.data.materials.new('Food');BREAD=bpy.data.materials.new('Bread');SAUCE=bpy.data.materials.new('Sauce');root=bpy.data.objects.new('Eaten_Wrap',None);col.objects.link(root);MADE=[]
def add(n,me,m):
    me.materials.clear();me.materials.append(m)
    for p in me.polygons:
        p.material_index=0
        if m is SAUCE: p.use_smooth=True   # 음식은 원래 모형의 면 방향을 그대로 쓴다
    o=bpy.data.objects.new(n,me);col.objects.link(o);o.parent=root;o.rotation_mode='QUATERNION';MADE.append(o);return o
def inst(n,name,m=None):
    s=SRC[n];me=s.data.copy();me.transform(Matrix.Rotation(math.pi,4,'X')@s.matrix_world.to_3x3().to_4x4());return add(name,me,m or FOOD)
ING=[('Lettuce',200,.105,.30,1.0),('Lettuce',-20,.105,.31,1.0),('Cheddar',95,.085,.30,.75),('Ham',150,.092,.28,.8),('Tomato',30,.09,.27,.9),('Salami',262,.112,.28,.85),('American',230,.10,.26,.6),('Lettuce',75,.10,.25,.95),('Bacon',320,.095,.25,.8),('Tomato',165,.10,.24,.8),('Cucumber',2,.10,.24,.75),('Lettuce',285,.10,.23,.95)]
L=inst('BreadTop_White','Bread_L',BREAD);RR=inst('BreadTop_White','Bread_R',BREAD);random.seed(4);ings=[]
for i,(n,a,d,y,s) in enumerate(ING): ings.append((inst('One_'+n,f'Item_{i:02d}'),math.radians(a),d,y,s,random.uniform(-.5,.5),random.uniform(-.35,.35)))
SY=.19
def zig(pts,amp,wl):
    P=[Vector(p) for p in pts];out=[];s=0
    for a,b in zip(P,P[1:]):
        L_=(b-a).length;n=max(2,int(L_/.0011));d=(b-a)/L_;nrm=Vector((-d.y,d.x))
        for i in range(n): out.append(a+d*L_*i/n+nrm*amp*math.sin((s+L_*i/n)/wl*2*math.pi))
        s+=L_
    for _ in range(6): out=[out[0]]+[(a+b*2+c)/4 for a,b,c in zip(out,out[1:],out[2:])]+[out[-1]]
    return out
def tube(name,pts,r,y,c,sides=10):   # 앞에서부터 차례로 면을 쌓는다: 게임이 앞쪽 면만 그려 뿌려지는 모습을 만든다
    v=[];f=[]
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized();n=Vector((-d.y,d.x))
        w=r*(.05,.6,.85,.96)[i] if i<4 else r   # 시작하는 끝을 둥글게 막는다
        for k in range(sides): a=2*math.pi*k/sides;v.append((p.x+n.x*w*math.cos(a),y+w*math.sin(a),p.y+n.y*w*math.cos(a)))
        if i:
            for k in range(sides): q=(i-1)*sides;f.append((q+k,q+(k+1)%sides,q+sides+(k+1)%sides,q+sides+k))
    me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);flip(me);paint(me,c);return add(name,me,SAUCE)
def flip(me):   # 면이 모두 바깥을 보게. 순서는 그대로 둔다
    p=me.polygons[0];vs=[me.vertices[i].co for i in range(10)];m=sum(vs,Vector())/10
    if (p.center-m).dot(p.normal)<0: me.flip_normals()
def ball(name,c,top=False):
    import bmesh
    bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=14,v_segments=9,radius=1)
    if top:
        for q in bm.verts: q.co.z-=1
    me=bpy.data.meshes.new(name);bm.to_mesh(me);bm.free();paint(me,c);return add(name,me,SAUCE)
HIDE=(1e-4,)*3
class Sauce:
    def __init__(s,name,pts,c,t0,t1,r,seeds):
        s.p=zig(pts,.0085,.0165);s.t0,s.t1,s.r=t0,t1,r
        tube(name+'_Line',s.p,r,SY,c);tube(name+'_Shine',[q+Vector((-r*.3,r*.38)) for q in s.p],r*.17,SY-r*1.02,c+1,6)
        s.tip=ball(name+'_Tip',c);s.st=ball(name+'_Stream',c);s.d=[];s.sd=[];rnd=random.Random(len(pts)*7+int(t0*10));N=len(s.p)
        for k in range(9):
            i=int(N*(k+.6)/9.4);w=r*rnd.uniform(.5,.75);s.d.append((i/N,s.p[i],ball(f'{name}_Drip{k}',c,True),w,rnd.uniform(.006,.017)))
        for k in range(seeds):
            i=rnd.randrange(N);q=s.p[i]+Vector((rnd.uniform(-.5,.5)*r,rnd.uniform(-.5,.3)*r));b=ball(f'{name}_Seed{k}',rnd.choice((4,5,6)));b.location=(q.x,SY-r,q.y);b.rotation_quaternion=Euler((0,rnd.uniform(0,3),0)).to_quaternion();s.sd.append((i/N,b))
    def set(s,t):
        u=cl((t-s.t0)/(s.t1-s.t0));r=s.r;q=s.p[min(len(s.p)-1,int(u*len(s.p)))];on=u>0
        s.tip.location=(q.x,SY,q.y);s.tip.scale=(r*1.35,r*1.2,r*1.35) if on else HIDE
        dv=Vector((0,1)) if q.y>0 or abs(q.x)>.075 else Vector((.35,-1)).normalized()
        s.st.scale=(r*.62,r*.62,.15) if 0<u<1 else HIDE;s.st.location=(q.x+dv.x*.15,SY-.004,q.y+dv.y*.15);s.st.rotation_quaternion=Euler((0,math.atan2(dv.x,dv.y),0)).to_quaternion()
        for i,q,o,w,L_ in s.d:
            v=(t-(s.t0+(s.t1-s.t0)*i)-.12);o.location=(q.x,SY,q.y+r*.2);o.scale=(w,r*.6,max(.0005,(L_*eo(v)+r)*.5)) if v>0 else HIDE
        for i,b in s.sd: b.scale=(r*.17,r*.1,r*.24) if on and u>=i else HIDE
mayo=Sauce('Mayo',[(.062,.050),(-.074,.050),(-.084,.036),(-.084,-.050)],0,3.35,4.15,.0036,0)
chili=Sauce('Chili',[(.086,.046),(.086,-.036),(.070,-.049),(-.066,-.049)],2,3.70,4.50,.0036,70)
def pose(t):
    c=ei((t-1.75)/.45);g=.62+(.122-.62)*c
    if t>2.2: g=.122+.018*math.exp(-(t-2.2)*8)*math.cos((t-2.2)*30)
    for o,rot,sd in((L,-1,-1),(RR,1,1)):
        o.location=(sd*g,.33,0);o.rotation_quaternion=(Matrix.Rotation(sd*(.75-.35*c),4,'Z')@Matrix.Rotation(rot*math.pi/2,4,'Y')).to_quaternion();o.scale=(1,)*3 if t>1.75 else HIDE
    for i,(o,a,d,y,s,r1,r2) in enumerate(ings):
        u=(t-2.35-i*.075)/.22;e=back(u);r=d+(1-e)*.4;o.location=(math.cos(a)*r*1.16,y-.04*(1-cl(u)),math.sin(a)*r*.86)
        o.rotation_quaternion=Euler((-math.pi/2-.25*math.sin(a),r1+(1-cl(u))*3,a*.2+r2),'XYZ').to_quaternion();o.scale=(s*.58,)*3 if u>0 else HIDE
    mayo.set(t);chili.set(t)
for o in SRC.values(): bpy.data.objects.remove(o)
for o in list(bpy.data.objects):
    if o is not root and o not in MADE: bpy.data.objects.remove(o)
N=int(END*FPS);sc.frame_start=0;sc.frame_end=N;last={}
for f in range(N+1):
    pose(f/FPS)
    for o in MADE:
        if o.scale.x<=HIDE[0]*1.01: o.location=(0,-10,0)   # 숨긴 것은 카메라 뒤로. 작게만 하면 외곽선이 까만 점으로 남는다
        if o.name in last and o.rotation_quaternion.dot(last[o.name])<0: o.rotation_quaternion.negate()
        last[o.name]=o.rotation_quaternion.copy()
        for k in('location','rotation_quaternion','scale'): o.keyframe_insert(k,frame=f)
print('WRAP',len(MADE),sum(len(o.data.polygons) for o in MADE));export('Eaten_Wrap.fbx',True)
# ---------- 입 ----------
sc,col=new();MW,MH=.0195,.0245;m=bpy.data.materials.new('Mouth');v,f,cs=[],[],[]
def bez(a,b,c,d,n): return [a*(1-s)**3+b*3*s*(1-s)**2+c*3*s*s*(1-s)+d*s**3 for s in [i/n for i in range(n)]]
def lips(w,h,g):
    V_=Vector;a=w*.90
    R=bez(V_((a,.012*h)),V_((w*1.03,-.01*h)),V_((w*1.03,-.10*h)),V_((w*.95,-.22*h)),6)+bez(V_((w*.95,-.22*h)),V_((w*.80,-.66*h)),V_((w*.46,-h)),V_((0,-h)),18)
    out=bez(V_((-a,.012*h)),V_((-w*.40,-.045*h)),V_((w*.40,-.045*h)),V_((a,.012*h)),14)+R+[V_((0,-h))]+[V_((-p.x,p.y)) for p in reversed(R[1:])]
    k=V_((0,-h*.42));return [p+(p-k).normalized()*g for p in out]
def layer(pts,c,y): q=len(v);v.extend((p[0],y,p[1]) for p in pts);f.append(list(range(q,q+len(pts))));cs.append(c)
w,h=MW,MH;I=lips(w,h,0);ell=lambda rx,rz:[(rx*w*math.cos(q*math.pi/24),-h*.36+rz*h*math.sin(q*math.pi/24)) for q in range(48)]
layer(lips(w,h,.00105),7,0);layer(I,8,-.0005);layer(ell(.70,.27),9,-.0007);layer(ell(.54,.20),10,-.0009)
lo=[p for p in I if p.y<-h*.70];x0=max(p.x for p in lo);layer([(x0*math.cos(q*math.pi/16),-h*.70+h*.13*math.sin(q*math.pi/16)) for q in range(17)][::-1]+[(p.x,p.y) for p in lo],11,-.0011)
me=bpy.data.meshes.new('Eaten_Mouth');me.from_pydata(v,[],f);me.materials.append(m);uv=me.uv_layers.new();me.update()
for p in me.polygons:
    if p.normal.y>0: p.flip()
    for li in p.loop_indices: uv.data[li].uv=((cs[p.index]+.5)/16,.5)
col.objects.link(bpy.data.objects.new('Eaten_Mouth',me));export('Eaten_Mouth.fbx')
# ---------- 마녀 얼굴의 자리 (EatenScene의 수치) ----------
sc,col=new();bpy.ops.import_scene.fbx(filepath=A+'Characters/Witch/Char_Witch.fbx');wit=bpy.data.objects['Char_Witch'];rig=bpy.data.objects['Rig_Witch']
act=bpy.data.actions['Rig_Witch|Rig_Witch|Sit'];rig.animation_data_create();rig.animation_data.action=act
if act.slots: rig.animation_data.action_slot=act.slots[0]
sc.frame_set(1);bpy.context.view_layer.update();ev=wit.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();uvl=me.uv_layers.active.data;best=None
for p in me.polygons:
    if p.material_index!=1: continue
    for li in p.loop_indices:
        u=uvl[li].uv;q=(u[0]-.5)**2+(u[1]-(1-1710/2142))**2
        if best is None or q<best[0]: best=(q,wit.matrix_world@me.vertices[me.loops[li].vertex_index].co)
hx=[(wit.matrix_world@q.co).x for q in me.vertices if (wit.matrix_world@q.co).z>.86];print('WITCH mouth',tuple(round(x,4) for x in best[1]),'hat',round(max(hx)-min(hx),4),'action',act.frame_range[:])
# ---------- 겁먹은 토끼 ----------
sc,col=new();bpy.ops.import_scene.fbx(filepath=A+'Characters/Hare/Char_Hare.fbx');ha=bpy.data.objects['Char_Hare'];rig=bpy.data.objects['Rig_Hare']
act=bpy.data.actions['Rig_Hare|Rig_Hare|Walk'];rig.animation_data_create();rig.animation_data.action=act
if act.slots: rig.animation_data.action_slot=act.slots[0]
IK=[]
for side,s in(('Left',1),('Right',-1)):
    e=bpy.data.objects.new('ik',None);col.objects.link(e);e.location=(s*.075,-.215,.475);c=rig.pose.bones[side+'ForeArm'].constraints.new('IK');c.target=e;c.chain_count=2;IK.append(c)
sc.frame_set(9);baked=[]
for k in(0,1):
    for c in IK: c.influence=k
    bpy.context.view_layer.update();ev=ha.evaluated_get(bpy.context.evaluated_depsgraph_get());me=bpy.data.meshes.new_from_object(ev);me.transform(ha.matrix_world);baked.append(me)
print('HARE head',tuple(round(x,4) for x in (rig.matrix_world@rig.pose.bones['Head'].head)))
base,up=baked;o=bpy.data.objects.new('Eaten_Hare',base);col.objects.link(o)
while len(base.materials)>2: base.materials.pop()
o.shape_key_add(name='Basis');k=o.shape_key_add(name='Hands')
for i,q in enumerate(up.vertices): k.data[i].co=q.co
for x in list(bpy.data.objects):
    if x is not o: bpy.data.objects.remove(x)
export('Eaten_Hare.fbx');print('DONE',[m.name for m in base.materials],len(base.vertices)==len(up.vertices))
