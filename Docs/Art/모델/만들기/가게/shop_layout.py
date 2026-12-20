# 매장 배치도 시안 (2026-12-20, 사용자 결정: 지금 기획서 v0.33 기준, 이전 그레이박스는 무시, 배치도 먼저)
# 이미 만든 가게 물건 .blend를 컬렉션으로 불러와 실제 크기로 놓고, 위에서 본 그림 + 쿼터뷰 그림을 안마다 뽑는다.
# 고정 조건(기획서):
#  - 카메라는 주방 쪽에서 입구 쪽을 바라봄(4.1) → 주방은 -y(카메라 쪽), 입구 벽은 +y. 일하는 사람은 조리대 -y 쪽에 서서 +y를 봄(모형의 사람 쪽 = -y)
#  - 제조 순서는 오른쪽 → 왼쪽(4.2 "Enter → 왼쪽 다음 칸", 주문서 줄 "앞줄은 오른쪽 주문대에서 왼쪽으로"): 고기 → 화덕 → 야채 → 포장
#  - 손님: 한 앞문으로 들어와 주문대 → 받는 곳(포장대 앞) 앞 기다리는 자리 10곳 → 다른 앞문으로 나감(4.3). 탁자 2~3개(4.3)
#  - 손질대 = 백업 얼음 궤짝(4.5), 식료품 저장실, 빵 선반, 장작·도끼(화덕 둘레), 뒷문(직원 퇴근·밤에 나섬, 3.0)
# 실행: Blender에서 exec. 결과 그림은 Docs/Art/시안/매장/배치_*.png
import bpy, math, os
from mathutils import Vector
M=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"+"\\"
OUT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\시안\매장"+"\\"
FONT=r"C:\SandWitch\SandWitch_Unity\Assets\_Project\Art\Fonts\Jua-Regular.ttf"
os.makedirs(OUT,exist_ok=True)
bpy.ops.wm.read_homefile(use_empty=True)
sc=bpy.context.scene

# ---------- 물건 불러오기: 파일마다 남길 루트 이름(그 아래 자식 포함) ----------
def subtree(o): return [o]+list(o.children_recursive)
def load(key,file,keep=None,drop=()):
    with bpy.data.libraries.load(M+file+".blend") as (s,d): d.objects=s.objects
    col=bpy.data.collections.new('A_'+key); col.use_fake_user=True; objs=[o for o in d.objects if o]   # 장면 밖 컬렉션이라 정리 때 지워지지 않게
    roots=[o for o in objs if o.parent is None]
    want=set()
    for r in roots:
        n=r.name
        if n.startswith(('Ground','BackWall','SandwichProp','Backdrop','Cam','AREA')) or r.type in('CAMERA','LIGHT'): continue   # 원래 파일의 렌더용 배경판·카메라·조명은 빼고
        if keep and not any(n==k or n.startswith(k+'.') or n==k for k in keep): continue
        if any(n==k for k in drop): continue
        want.update(subtree(r))
    for o in objs:
        if o in want: col.objects.link(o)
        else: bpy.data.objects.remove(o,do_unlink=True)
    return col
def load_sub(key,file,root):   # 한 파일 안 묶음 하나만
    return load(key,file,keep=[root])
A={}
A['meat']=load('meat','조리대_고기',['Counter_meat'])
A['veg']=load('veg','조리대_야채',['Counter_veg'])
A['oven']=load('oven','화덕_둘레',drop=('Firewood_Rack','Chop_Block','Oven_Tools'))
A['rack']=load_sub('rack','화덕_둘레','Firewood_Rack')
A['chop']=load_sub('chop','화덕_둘레','Chop_Block')
A['tools']=load_sub('tools','화덕_둘레','Oven_Tools')
A['slip']=load('slip','주문서줄')
A['pack']=load('pack','포장대',['Packing_Table'])
A['prep']=load('prep','손질대',['Prep_Station'])
A['pantry']=load('pantry','저장실',['Pantry'])
A['bread']=load('bread','빵선반',['Bread_Shelf'])
A['table']=load('table','손님탁자',['Table_Long','Bench'])
A['stand']=load('stand','주문대',['OrderStand'])
bpy.ops.outliner.orphans_purge(do_recursive=True)
# 장작 선반·도끼·도구의 기준점을 묶음 자리로(파일 안에서는 화덕 옆 자리에 있음)
for k in('rack','chop','tools'):
    r=[o for o in A[k].objects if o.parent is None][0]; A[k].instance_offset=r.location.copy()

# ---------- 재질과 간단한 도형 ----------
def mat(n,c,r=.8):
    m=bpy.data.materials.get(n)
    if m: return m
    m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; m.diffuse_color=(*c,1); return m
PLASTER=mat('L_Plaster',(.86,.80,.68)); TIMBER=mat('L_Timber',(.30,.18,.10)); STONEF=mat('L_StoneFloor',(.42,.40,.37)); WOODF=mat('L_WoodFloor',(.50,.33,.19))
BACKF=mat('L_BackFloor',(.34,.30,.26)); M_ORDER=mat('L_Order',(.95,.70,.10),.5); M_WAIT=mat('L_Wait',(.20,.55,.95),.5); M_PATH=mat('L_Path',(.95,.95,.95),.5)
M_TXT=mat('L_Text',(.08,.06,.05)); M_TXTW=mat('L_TextW',(1,1,1)); M_PICK=mat('L_Pickup',(.55,.35,.18))
LAY=None
def link(o): LAY.objects.link(o); return o
def box(n,size,loc,m,rz=0):
    me=bpy.data.meshes.new(n); sx,sy,sz=[s/2 for s in size]
    v=[(x,y,z) for x in(-sx,sx) for y in(-sy,sy) for z in(0,2*sz)]
    me.from_pydata(v,[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]); me.materials.append(m)
    o=bpy.data.objects.new(n,me); o.location=loc; o.rotation_euler=(0,0,rz); return link(o)
def disc(n,loc,r,m,z=.012):
    me=bpy.data.meshes.new(n); k=20; v=[(0,0,0)]+[(r*math.cos(i*2*math.pi/k),r*math.sin(i*2*math.pi/k),0) for i in range(k)]
    me.from_pydata(v,[],[(0,i+1,(i+1)%k+1) for i in range(k)]); me.materials.append(m)
    o=bpy.data.objects.new(n,me); o.location=(loc[0],loc[1],z); return link(o)
FNT=bpy.data.fonts.load(FONT,check_existing=True)
def label(t,loc,size=.42,m=M_TXT,z=3.4,rz=0):
    cu=bpy.data.curves.new('lbl','FONT'); cu.body=t; cu.font=FNT; cu.size=size; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.materials.append(m)
    o=bpy.data.objects.new('Label',cu); o.location=(loc[0],loc[1],z); o.rotation_euler=(0,0,rz); o.visible_shadow=False; link(o); o['label']=1; return o
def put(key,x,y,rz=0,name=None):
    o=bpy.data.objects.new(name or key,None); o.instance_type='COLLECTION'; o.instance_collection=A[key]
    o.location=(x,y,0); o.rotation_euler=(0,0,rz); return link(o)
def path(pts,m=M_PATH,step=.45):   # 손님 길: 점선
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        L=math.hypot(x1-x0,y1-y0); n=max(1,int(L/step))
        for i in range(n): t=(i+.5)/n; disc('PathDot',(x0+(x1-x0)*t,y0+(y1-y0)*t),.07,m,.02)

# ---------- 벽: 면마다 따로(카메라 쪽 벽은 반투명/숨김, 4.1). 문·창은 빈 구멍 + 나무 틀 ----------
WT,WH=.25,3.0
def wall(n,x0,y0,x1,y1,holes=()):   # holes: [(시작, 끝, 종류)] 벽 따라 거리
    L=math.hypot(x1-x0,y1-y0); ux,uy=(x1-x0)/L,(y1-y0)/L; rz=math.atan2(uy,ux)
    cuts=sorted(holes); s=0; segs=[]
    for a,b,kind in cuts: segs.append((s,a)); s=b
    segs.append((s,L))
    for a,b in segs:
        if b-a>.01: box(n,(b-a,WT,WH),(x0+ux*(a+b)/2,y0+uy*(a+b)/2,0),PLASTER,rz)
    for a,b,kind in cuts:
        h=2.2 if kind=='door' else 0
        if kind=='win': box(n+'Sill',(b-a,WT,1.0),(x0+ux*(a+b)/2,y0+uy*(a+b)/2,0),PLASTER,rz); box(n+'Head',(b-a,WT,.7),(x0+ux*(a+b)/2,y0+uy*(a+b)/2,2.3),PLASTER,rz)
        else: box(n+'Head',(b-a,WT,WH-h),(x0+ux*(a+b)/2,y0+uy*(a+b)/2,h),PLASTER,rz)
        for e in(a,b): box(n+'Post',(.16,WT+.06,WH),(x0+ux*e,y0+uy*e,0),TIMBER,rz)
    for e in(0,L): box(n+'Post',(.22,WT+.08,WH),(x0+ux*e,y0+uy*e,0),TIMBER,rz)
def floor(n,x0,y0,x1,y1,m): return box(n,(x1-x0,y1-y0,.02),((x0+x1)/2,(y0+y1)/2,-.02),m)

# ---------- 제조 라인 놓기(오른쪽 고기 → 왼쪽 포장). 각 물건의 x 범위(모형 기준) ----------
MEAT=(-1.5,1.51); OVEN=(-1.67,1.52); VEG=(-1.5,1.51); PACK=(-1.1,1.1)
def line(xm,y,slip_y=None):
    xo=xm+MEAT[0]-OVEN[1]; xv=xo+OVEN[0]-VEG[1]; xp=xv+VEG[0]-.10-PACK[1]
    put('meat',xm,y,name='고기'); put('oven',xo,y,name='화덕'); put('veg',xv,y,name='야채'); put('pack',xp,y,name='포장')
    sx=((xm+MEAT[1])+(xv+VEG[0]))/2; put('slip',sx,y+(slip_y if slip_y is not None else .95),name='주문서줄')
    return dict(meat=xm,oven=xo,veg=xv,pack=xp,left=xp+PACK[0],right=xm+MEAT[1])

def customers(L,stands,door_in,door_out,tables,y_pick):
    # 받는 곳: 포장대 뒤(홀 쪽) 창구 선반. 주문대는 메뉴판이 주방(카메라) 쪽을 봄 → 손님은 주문대 -y 쪽에 서서 주방을 보며 주문
    box('받는곳',(2.0,.45,1.0),(L['pack'],y_pick,0),M_PICK)
    for i,(x,y) in enumerate(stands): put('stand',x,y,0,name='주문대%d'%(i+1)); disc('OrderSpot',(x,y-.8),.32,M_ORDER)
    W=[(L['pack']-1.6+c*.8,y_pick+.75+r*.75) for r in range(2) for c in range(5)]
    for p in W: disc('WaitSpot',p,.24,M_WAIT)
    for (x,y,rz) in tables: put('table',x,y,rz,name='탁자')
    sx,sy=stands[0]; ex,ey=stands[-1]
    path([door_in,(door_in[0],sy+1.0),(sx+1.1,sy+1.0),(sx+1.1,sy-.8),(sx+.4,sy-.8)])          # 들어와서 주문대 앞으로
    path([(ex-.4,ey-.8),(W[4][0]+.5,ey-.8),(W[4][0]+.5,W[9][1]+.6)])                         # 기다리는 자리로
    path([(W[0][0]-.5,W[5][1]),(door_out[0],W[5][1]+.6),door_out])                           # 받아서 나감
def kitchen_row(X0,Y0,yl,pantry_wall=True):
    # 일하는 자리는 모두 사람이 -y(카메라 쪽)에 서서 +y를 봄(기획서 4.1: 구역에 같은 방향으로 다가감)
    # 손질대(얼음 궤짝)는 카메라 쪽 벽과의 사이에 통로를 두고 같은 방향으로. 저장실은 앞이 -y라 왼쪽 벽에 옆으로 붙임
    put('prep',-1.2,Y0+1.35+.54,0,name='손질대')
    if pantry_wall: put('pantry',X0+.25,Y0+2.15,math.pi/2,name='저장실')
    put('rack',2.3,Y0+.40,math.pi,name='장작선반'); put('tools',.9,Y0+.30,math.pi,name='화덕도구')
# ---------- 세 가지 안 ----------
# 공통: 건물 폭 16m(제조 라인 11.5m + 저장실), 일하는 자리는 모두 같은 방향, 주문대 2개(스타일 가이드 수량), 기다리는 자리 10, 탁자 2개
FRONT=[(1.6,3.0,'door'),(4.6,6.2,'win'),(9.8,11.4,'win'),(13.0,14.4,'door')]   # 앞벽(오른쪽 끝부터 거리): 들어오는 문 · 창 · 창 · 나가는 문
def plan_A():   # 열린 주방: 조리대 등판이 곧 주방-홀 경계, 손님이 일하는 모습을 봄
    X0,X1,Y0,Y1=-8,8,-6.8,6; yl=-1.8
    floor('주방바닥',X0,Y0,X1,yl+.65,STONEF); floor('홀바닥',X0,yl+.65,X1,Y1,WOODF)
    L=line(5.9,yl); kitchen_row(X0,Y0,yl)
    put('bread',5.6,Y0+1.35+.63,0,name='빵선반'); put('chop',7.2,Y0+.45,0,name='장작패는곳')
    wall('벽_뒤',X0,Y0,X1,Y0); wall('벽_왼',X0,Y1,X0,Y0,[(3.0,4.4,'win')]); wall('벽_오',X1,Y0,X1,Y1,[(1.0,2.2,'door'),(7.6,9.0,'win')])
    wall('벽_앞',X1,Y1,X0,Y1,FRONT)
    customers(L,[(4.6,2.3),(2.8,2.3)],(5.7,6.4),(-5.7,6.4),[(-1.2,4.4,0),(1.4,4.4,0)],yl+1.0)
    return dict(L=L,box=(X0,X1,Y0,Y1),yl=yl,name='A 열린 주방',size='16 x 12.8m',back=(X1+.9,Y0+1.2))
def plan_B():   # 막힌 주방: 주방과 홀 사이 회벽, 포장대 앞 창구 + 주인공이 드나드는 문
    X0,X1,Y0,Y1=-8,8,-6.8,6; yl=-1.8; yw=yl+1.0
    floor('주방바닥',X0,Y0,X1,yw,STONEF); floor('홀바닥',X0,yw,X1,Y1,WOODF)
    L=line(5.9,yl,.55); kitchen_row(X0,Y0,yl)
    put('bread',5.6,Y0+1.35+.63,0,name='빵선반'); put('chop',7.2,Y0+.45,0,name='장작패는곳')
    pw=(L['pack']-X0); wall('벽_가운데',X0,yw,X1,yw,[(pw-1.1,pw+1.1,'win'),(14.4,15.5,'door')])
    wall('벽_뒤',X0,Y0,X1,Y0); wall('벽_왼',X0,Y1,X0,Y0,[(3.0,4.4,'win')]); wall('벽_오',X1,Y0,X1,Y1,[(1.0,2.2,'door'),(7.6,9.0,'win')])
    wall('벽_앞',X1,Y1,X0,Y1,FRONT)
    customers(L,[(4.6,2.5),(2.8,2.5)],(5.7,6.4),(-5.7,6.4),[(-1.2,4.5,0),(1.4,4.5,0)],yw+.35)
    return dict(L=L,box=(X0,X1,Y0,Y1),yl=yl,name='B 막힌 주방',size='16 x 12.8m',back=(X1+.9,Y0+1.2))
def plan_C():   # 열린 주방 + 뒷방: 저장실·손질대·장작·뒷문을 주방 뒤(카메라 쪽) 작업방으로
    X0,X1,Y0,Y1=-8,8,-6,6; yl=-1.8; yb=-4.3; YB=-9.0
    floor('뒷방바닥',X0,YB,X1,yb,BACKF); floor('주방바닥',X0,yb,X1,yl+.65,STONEF); floor('홀바닥',X0,yl+.65,X1,Y1,WOODF)
    L=line(5.9,yl)
    put('bread',X1-.63,-3.3,-math.pi/2,name='빵선반')
    put('pantry',3.4,yb-.25-.13,0,name='저장실')                        # 뒷방 칸막이(+y 벽)에 붙임: 앞이 카메라 쪽
    put('prep',-2.0,YB+1.35+.54,0,name='손질대')
    put('rack',-5.6,YB+.40,math.pi,name='장작선반'); put('tools',-.4,YB+.30,math.pi,name='화덕도구'); put('chop',-6.6,yb-1.2,0,name='장작패는곳')
    wall('벽_뒷방',X0,yb,X1,yb,[(4.0,5.4,'door'),(13.6,14.8,'door')]); wall('벽_뒤',X0,YB,X1,YB)
    wall('벽_왼',X0,Y1,X0,YB,[(3.0,4.4,'win'),(12.9,14.1,'door')]); wall('벽_오',X1,YB,X1,Y1,[(10.6,12.0,'win')])
    wall('벽_앞',X1,Y1,X0,Y1,FRONT)
    customers(L,[(4.6,2.3),(2.8,2.3)],(5.7,6.4),(-5.7,6.4),[(-1.2,4.4,0),(1.4,4.4,0)],yl+1.0)
    return dict(L=L,box=(X0,X1,YB,Y1),yl=yl,name='C 열린 주방 + 뒷방',size='16 x 15m',back=(X0-.9,-7.5))

# ---------- 이름표(위에서 본 그림에만) ----------
NAMES={'빵선반':'빵 선반','저장실':'식료품 저장실','손질대':'손질대','장작선반':'장작','장작패는곳':'도끼','탁자':'탁자','화덕도구':''}
def tags(P):
    L=P['L']; yl=P['yl']; X0,X1,Y0,Y1=P['box']
    for k,t in(('meat','고기'),('oven','화덕'),('veg','야채'),('pack','포장')): label(t,(L[k],yl-.05),.45,M_TXTW)
    for o in list(LAY.objects):
        n=o.name.split('.')[0]
        if o.instance_type=='COLLECTION' and NAMES.get(n): label(NAMES[n],(o.location.x,o.location.y),.36,M_TXTW)
        if n.startswith('주문대') and o.instance_type=='COLLECTION': label('주문대',(o.location.x,o.location.y),.32,M_TXTW)
    label('받는 곳',(L['pack'],yl+1.0),.28,M_TXTW); label('기다리는 자리 10',(L['pack'],yl+3.35),.30)
    label('들어오는 문',(5.7,Y1+.75),.38); label('나가는 문',(-5.7,Y1+.75),.38); label('뒷문',P['back'],.36)
    label(P['name']+'  ('+P['size']+')',((X0+X1)/2,Y0-1.6),.6)

# ---------- 렌더 ----------
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=1400; sc.render.resolution_y=1400; sc.eevee.taa_render_samples=24
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.78,.82,1); w.node_tree.nodes['Background'].inputs[1].default_value=.9
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN')); sun.data.energy=3.2; sun.rotation_euler=(math.radians(35),math.radians(10),math.radians(30)); sc.collection.objects.link(sun)
cam=bpy.data.objects.new('Cam',bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam); sc.camera=cam
def look(o,t): o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def render(fn):
    sc.render.filepath=OUT+fn; bpy.ops.render.render(write_still=True)
res={}
for key,fn in(('A',plan_A),('B',plan_B),('C',plan_C)):
    LAY=bpy.data.collections.new('Layout_'+key); sc.collection.children.link(LAY)
    P=fn(); tags(P); X0,X1,Y0,Y1=P['box']
    for k,c in list(bpy.data.collections.items()):
        if k.startswith('Layout_'): c.hide_render=(k!='Layout_'+key)
    # 1) 위에서 본 그림(천장 없음, 정사영)
    for o in LAY.objects:
        if o.get('label'): o.hide_render=False
    cam.data.type='ORTHO'; cam.data.ortho_scale=max(X1-X0,Y1-Y0)+4.5; cam.location=((X0+X1)/2,(Y0+Y1)/2-.6,40); cam.rotation_euler=(0,0,0)
    render('배치_%s_위.png'%key)
    # 2) 쿼터뷰(주방 쪽 위에서 입구 쪽을 봄, 기획서 4.1). 카메라 쪽(-y) 벽은 숨김
    for o in LAY.objects:
        if o.get('label'): o.hide_render=True
        if o.name.startswith('벽_뒤') or (key=='C' and o.name.startswith('벽_뒤')): o.hide_render=True
    cam.data.type='PERSP'; cam.data.lens=24; cam.location=(0,Y0-7.5,13.5); look(cam,(0,(Y0+Y1)/2+.8,0)); cam.data.clip_end=200
    render('배치_%s_쿼터뷰.png'%key)
    res[key]=P['L']
bpy.ops.wm.save_as_mainfile(filepath=M+"매장_배치.blend")
result=res
