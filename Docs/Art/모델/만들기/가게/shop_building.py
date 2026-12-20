# 매장 건물 1차 (2026-12-20, 사용자 결정: 배치 C 열린 주방 + 뒷방, 벽은 회벽 + 나무 기둥, 바깥은 앞면만)
# shop_layout.py로 만든 Models/매장_배치.blend를 열어 C 안만 남기고, 자리 표시용 벽·바닥을 진짜 건물로 바꾼다.
#  - 벽: 회벽 판 + 나무 뼈대(밑깔도리·윗깔도리·기둥·중간 가로대·빗장). 양면 모두 뼈대가 보여 바깥 앞면도 같은 모양
#    벽마다 따로 묶음(Wall_Front/Back/Left/Right/Mid): 쿼터뷰에서 카메라 쪽 벽은 숨기거나 반투명(기획서 4.1)
#  - 바닥: 홀 = 나무 판자, 주방·뒷방 = 돌 판
#  - 문: 앞문 둘(들어오는 문엔 종), 뒷문, 뒷방 칸막이 문 둘(문짝 없는 문틀). 창: 납 격자 유리 + 덧창
#  - 지붕(박공, 컷신용·게임 쿼터뷰에서는 숨김), 앞면 바깥: 간판 둘(간판조명.blend), 문 옆 랜턴. 안: 천장 촛대·벽 랜턴(켜짐)
#  - 받는 곳(포장대 뒤 창구 선반)
# 자리 표시(주문 자리·기다리는 자리·길·이름표)는 Guide 컬렉션으로 옮겨 숨김
import bpy, math, random, os
from mathutils import Vector
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
M=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"+"\\"
bpy.ops.wm.open_mainfile(filepath=M+"매장_배치.blend")
sc=bpy.context.scene
# --- C 안만 남기기
for k in('Layout_A','Layout_B'):
    c=bpy.data.collections.get(k)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
SHOP=bpy.data.collections['Layout_C']; SHOP.name='Shop'; SHOP.hide_render=False
for o in list(bpy.data.objects):   # 주문서줄 파일에 딸려 온 렌더용 배경판·카메라·조명(배치도 1차 때 섞여 들어옴)
    if o.name.startswith(('Backdrop','AREA')) or (o.type=='CAMERA' and o!=sc.camera): bpy.data.objects.remove(o)
GUIDE=bpy.data.collections.new('Guide'); sc.collection.children.link(GUIDE)
for o in list(SHOP.objects):
    n=o.name.split('.')[0]
    if n.startswith('벽_') or n in('주방바닥','홀바닥','뒷방바닥','받는곳'): bpy.data.objects.remove(o)
    elif o.instance_type!='COLLECTION' or n.startswith('Label'):
        SHOP.objects.unlink(o); GUIDE.objects.link(o)
GUIDE.hide_render=True; bpy.context.view_layer.layer_collection.children['Guide'].hide_viewport=True
# --- 도우미(packing.py 앞부분: tex·mat·food·wbox·lathe·meshobj, 나무 W1·W2)
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')].replace("bpy.ops.wm.read_homefile(use_empty=True)\n",""))
BUILD=bpy.data.collections.new('Building'); sc.collection.children.link(BUILD); col=BUILD
def same(m): return bpy.data.materials.get(m.name.split('.')[0]) or m
W1,W2=same(W1),same(W2)
random.seed(42)
X0,X1,Y1,yb,YB=-8.0,8.0,6.0,-4.3,-9.0; H=3.0; T=.25
PLASTER=tex('Plaster',(.90,.84,.72),(.80,.73,.60),(.95,.91,.82),.95,.10,.004,.35,0,5)
TIMB=tex('Timber',(.24,.13,.06),(.15,.08,.035),(.34,.19,.09),.85,.14,.02,.35,0,15)
FLW=[tex('ShopFloor1',(.48,.30,.15),(.36,.21,.10),(.58,.38,.20),.75,.14,.02,.3,0,17),
     tex('ShopFloor2',(.42,.26,.12),(.31,.18,.08),(.52,.33,.17),.75,.14,.02,.3,0,17),
     tex('ShopFloor3',(.52,.33,.17),(.40,.24,.11),(.62,.42,.22),.75,.14,.02,.3,0,17)]
FLS=[tex('Flag1',(.55,.52,.47),(.45,.42,.38),(.63,.60,.55),.9,.12,.002,.45,0,8),
     tex('Flag2',(.50,.48,.44),(.41,.39,.36),(.58,.56,.51),.9,.12,.002,.45,0,8),
     tex('Flag3',(.59,.55,.49),(.48,.45,.40),(.67,.63,.57),.9,.12,.002,.45,0,8)]
GROUT=mat('FlagGrout',(.22,.20,.18),.95)
GLASS=mat('LeadGlass',(.62,.78,.82),.15,.5,(.75,.88,1))   # 낮 하늘이 비치는 유리(살짝 빛남)
LEAD=mat('Lead',(.12,.12,.13),.5,0,None,.6); IRON=mat('ShopIron',(.10,.10,.11),.45,0,None,.8); BRASS=mat('Brass',(.75,.55,.20),.35,0,None,1)
SHUT=tex('Shutter',(.20,.33,.28),(.14,.24,.20),(.28,.42,.36),.85,.12,.02,.3,0,14)   # 덧창: 바랜 초록 칠
ROOF=tex('RoofTile',(.45,.20,.12),(.33,.13,.08),(.55,.27,.16),.85,.12,.01,.4,0,9)
def grp(n,loc=(0,0,0),p=None,rz=0):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.location=loc; e.rotation_euler=(0,0,rz)
    if p: e.parent=p
    return e

# ================= 벽: 지역 좌표 x = 벽 따라 0..L, -y = 방 쪽, z 위 =================
# holes: (시작, 끝, 'door'|'win'|'arch') — 문 높이 2.2, 창 1.0~2.1
DZ={'door':(0,2.2),'arch':(0,2.25),'win':(1.0,2.1)}
def hwall(n,a,b,holes=(),inside_both=True):
    (x0,y0),(x1,y1)=a,b; L=math.hypot(x1-x0,y1-y0); rz=math.atan2(y1-y0,x1-x0)
    e=grp(n,(x0,y0,0),None,rz)
    hs=sorted(holes)
    # 회벽: 구멍이 없는 칸은 통째로, 구멍 칸은 아래·위만
    s=0
    for h0,h1,k in hs+[(L,L,None)]:
        if h0-s>.01: wbox('Plaster',(h0-s,T-.05,H),((s+h0)/2,0,H/2),PLASTER,0,None,e)
        if k:
            z0,z1=DZ[k]
            if z0>.01: wbox('Plaster',(h1-h0,T-.05,z0),((h0+h1)/2,0,z0/2),PLASTER,0,None,e)
            wbox('Plaster',(h1-h0,T-.05,H-z1),((h0+h1)/2,0,(H+z1)/2),PLASTER,0,None,e)
        s=h1
    # 나무 뼈대: 밑깔도리, 윗깔도리
    TD=T+.05
    wbox('SillBeam',(L,TD,.22),(L/2,0,.11),TIMB,.015,None,e); wbox('TopPlate',(L,TD,.20),(L/2,0,H-.10),TIMB,.015,None,e)
    # 기둥: 양 끝, 구멍 양옆, 그 사이 1.5m 안쪽 간격
    posts={0.09,L-.09}
    for h0,h1,k in hs: posts.add(h0-.09); posts.add(h1+.09)
    ps=sorted(posts); extra=[]
    for p0,p1 in zip(ps,ps[1:]):
        inside=any(h0-.1<=(p0+p1)/2<=h1+.1 for h0,h1,k in hs)
        if inside: continue
        n_=int((p1-p0)/1.5)
        for i in range(1,n_+1): extra.append(p0+(p1-p0)*i/(n_+1))
    ps=sorted(ps+extra)
    for p in ps: wbox('Post',(.18,TD,H-.42),(p,0,H/2),TIMB,.015,None,e)
    # 칸마다: 구멍 위·아래 가로대, 구멍 없는 칸은 중간 가로대(높이 1.0) + 번갈아 빗장
    for i,(p0,p1) in enumerate(zip(ps,ps[1:])):
        mid=(p0+p1)/2; w=p1-p0-.18
        if w<.15: continue
        hole=[(h0,h1,k) for h0,h1,k in hs if h0-.1<=mid<=h1+.1]
        if hole:
            z0,z1=DZ[hole[0][2]]
            wbox('Lintel',(w,TD,.18),(mid,0,z1+.09),TIMB,.015,None,e)
            if z0>.01: wbox('SillRail',(w,TD,.16),(mid,0,z0-.08),TIMB,.015,None,e)
        else:
            wbox('MidRail',(w,TD,.15),(mid,0,1.0),TIMB,.015,None,e)
            if i%2==0 and w>.6:   # 빗장: 중간 가로대 위 칸에 비스듬히
                dz=H-.20-1.075; ang=math.atan2(dz,w); ln=math.hypot(w,dz)
                wbox('Brace',(ln,TD-.01,.14),(mid,0,1.075+dz/2),TIMB,.015,(0,-ang if (i//2)%2 else ang,0),e)
    return e,L,rz
# 벽 방향: 방이 지역 -y 쪽이 되게 잡음
FRONT=[(1.6,3.0,'door'),(4.6,6.2,'win'),(9.8,11.4,'win'),(13.0,14.4,'door')]   # x = X0 + 거리: 나가는 문(왼쪽) · 창 · 창 · 들어오는 문(오른쪽)
WF=hwall('Wall_Front',(X0,Y1),(X1,Y1),FRONT)
WB=hwall('Wall_Back',(X1,YB),(X0,YB))
WL=hwall('Wall_Left',(X0,YB),(X0,Y1),[(.9,2.1,'door'),(10.6,12.0,'win')])
WR=hwall('Wall_Right',(X1,Y1),(X1,YB),[(3.0,4.4,'win')])
WM=hwall('Wall_Mid',(X1,yb),(X0,yb),[(1.2,2.4,'arch'),(10.6,12.0,'arch')])   # 뒷방 칸막이: 문짝 없는 문틀 둘
# 모서리 기둥(두 벽이 만나는 곳)
for x,y in((X0,Y1),(X1,Y1),(X0,YB),(X1,YB),(X0,yb),(X1,yb)): wbox('CornerPost',(.32,.32,H),(x,y,H/2),TIMB,.02,None,None)

# ================= 창: 문틀 + 납 격자 유리(마름모) + 바깥 덧창 =================
def window(wall,d0,d1):
    e,L,rz=wall; z0,z1=DZ['win']; w=d1-d0; h=z1-z0; cx=(d0+d1)/2
    g=grp('Window',(cx,0,0),e)
    wbox('WinGlass',(w,.02,h),(0,0,(z0+z1)/2),GLASS,0,None,g)
    k=6
    for s in(-1,1):   # 마름모 납 줄
        for i in range(-k,k+1):
            ln=h*1.45; wbox('LeadLine',(.012,.03,ln),(i*w/(k*1.3),0,(z0+z1)/2),LEAD,0,(0,s*math.radians(35),0),g)
    # 테두리를 넘는 납 줄을 가리는 창틀
    for s in(-1,1):
        wbox('WinFrame',(.09,T+.07,h+.1),(s*(w/2-.02),0,(z0+z1)/2),TIMB,.012,None,g)
        wbox('WinFrameH',(w+.06,T+.07,.09),(0,0,z0+.03 if s<0 else z1-.03),TIMB,.012,None,g)
    wbox('WinMull',(.07,T+.06,h),(0,0,(z0+z1)/2),TIMB,.01,None,g)
    wbox('WinSillOut',(w+.30,.18,.07),(0,T/2+.07,z0-.02),TIMB,.012,None,g)
    for s in(-1,1):   # 바깥 덧창(열어 둠), 판자 세 장 + 가로대
        sh=grp('Shutter',(s*(w/2+.02),T/2+.03,0),g,s*math.radians(-160))
        for j in range(3): wbox('ShutPlank',(w/2/3-.01,.035,h+.04),(s*(w/2/3*(j+.5)),0,(z0+z1)/2),SHUT,.008,None,sh)
        for zz in(z0+.2,z1-.2): wbox('ShutBar',(w/2-.02,.02,.08),(s*w/4,.025,zz),SHUT,.006,None,sh)
    # 납 줄이 창 밖으로 삐져나오지 않게 잘라냄: 유리 판 크기 상자 안만 남기는 Boolean
    cut=wbox('WinClip',(w-.02,.2,h-.02),(0,0,(z0+z1)/2),LEAD,0,None,g); cut.display_type='BOUNDS'; cut.hide_render=True
    for o in g.children:
        if o.name.startswith('LeadLine'):
            m=o.modifiers.new('Clip','BOOLEAN'); m.operation='INTERSECT'; m.object=cut; m.solver='FAST' if bpy.app.version<(5,0,0) else 'FLOAT'
    return g
for wall,holes in((WF,FRONT),(WL,[(10.6,12.0,'win')]),(WR,[(3.0,4.4,'win')])):
    for d0,d1,k in holes:
        if k=='win': window(wall,d0,d1)

# ================= 문: 세로 판자 + 쇠띠 + 고리. 경첩 쪽을 기준점으로(열기 쉽게) =================
def door(wall,d0,d1,name,open_deg=0,bell=False,frame_only=False):
    e,L,rz=wall; z1=DZ['arch' if frame_only else 'door'][1]; w=d1-d0; cx=(d0+d1)/2
    g=grp(name,(cx,0,0),e)
    for s in(-1,1): wbox('DoorPost',(.16,T+.10,z1+.05),(s*(w/2+.06),0,(z1+.05)/2),TIMB,.015,None,g)
    wbox('DoorHead',(w+.36,T+.10,.18),(0,0,z1+.09),TIMB,.015,None,g)
    if frame_only: return g
    hinge=grp(name+'_Leaf',(-w/2,-T/2+.03,0),g,math.radians(-open_deg))   # 방 쪽으로 열림
    n=5; pw=(w-.02)/n
    for k in range(n): wbox('DoorPlank',(pw-.008,.06,z1-.04),(.01+pw*(k+.5),0,(z1-.04)/2+.01),random.choice((W1,W2)),.01,None,hinge)
    for zz in(.35,1.80): wbox('DoorStrap',(w-.12,.012,.07),(w/2,-.036,zz),IRON,.004,None,hinge)
    for zz in(.35,1.80): wbox('DoorStrapO',(w-.12,.012,.07),(w/2,.036,zz),IRON,.004,None,hinge)
    lathe('DoorKnob',[(0,0),(.03,0),(.035,.04),(0,.06)],(w-.15,-.03,1.05),BRASS,hinge,10,rot=(math.pi/2,0,0))
    if bell:   # 문 위 종: 까치발 + 작은 놋쇠 종
        b=grp('DoorBell',(-w/2+.25,-T/2-.05,z1-.05),g)
        wbox('BellArm',(.03,.18,.03),(0,-.09,0),IRON,.004,None,b)
        lathe('Bell',[(0,0),(.055,0),(.05,.02),(.035,.07),(.015,.09),(0,.095)],(0,-.18,-.12),BRASS,b,14)
    return g
door(WF,1.6,3.0,'Door_Out',75)            # 나가는 문(왼쪽)
door(WF,13.0,14.4,'Door_In',75,bell=True)  # 들어오는 문(오른쪽, 종)
door(WL,.9,2.1,'Door_Back',0)              # 뒷문(뒷방): 직원 퇴근·밤에 나섬
door(WM,1.2,2.4,'Arch_R',frame_only=True); door(WM,10.6,12.0,'Arch_L',frame_only=True)

# ================= 바닥 =================
def planks(n,xa,xb,ya,yb_,mats,pw=.28):
    g=grp(n); y=ya
    while y<yb_-.001:
        x=xa-random.uniform(0,1.2); w_=min(pw,yb_-y)
        while x<xb:
            l=random.uniform(1.6,2.8); a,c=max(x,xa),min(x+l,xb)
            if c-a>.1: wbox('FloorPlank',(c-a-.012,w_-.012,.06),((a+c)/2,y+w_/2,-.03+random.uniform(-.004,.004)),random.choice(mats),.012,None,g)
            x+=l
        y+=w_
    return g
def flags(n,xa,xb,ya,yb_,row=.55):
    g=grp(n); wbox('Grout',(xb-xa,yb_-ya,.02),((xa+xb)/2,(ya+yb_)/2,-.03),GROUT,0,None,g); y=ya
    while y<yb_-.001:
        h=min(row*random.uniform(.8,1.2),yb_-y); x=xa-random.uniform(0,.4)
        while x<xb:
            l=random.uniform(.45,.85); a,c=max(x,xa),min(x+l,xb)
            if c-a>.08: wbox('Flag',(c-a-.025,h-.025,.05),((a+c)/2,y+h/2,-.025+random.uniform(-.006,.006)),random.choice(FLS),.015,(0,0,random.uniform(-.01,.01)),g)
            x+=l
        y+=h
    return g
planks('Floor_Hall',X0,X1,-1.15,Y1,FLW)
flags('Floor_Kitchen',X0,X1,yb,-1.15); flags('Floor_Back',X0,X1,YB,yb)

# ================= 받는 곳: 포장대 뒤(홀 쪽) 창구 선반 =================
PX=-3.0; PY=-1.8+.62
pk=grp('Pickup',(PX,PY+.25,0))
wbox('PickTop',(2.3,.50,.06),(0,0,1.02),W1,.012,None,pk)
for s in(-1,1): wbox('PickLeg',(.08,.42,1.0),(s*1.08,0,.5),W2,.01,None,pk)
wbox('PickFront',(2.2,.03,.75),(0,.22,.55),W2,.01,None,pk)
for i in range(3): wbox('PickBag',(.22,.16,.28),(-.6+i*.55,-.02,1.05+.14),food('PaperBag',(.78,.62,.40),(.68,.52,.32),.9),.01,(0,0,random.uniform(-.2,.2)),pk)

# ================= 지붕: 박공(용마루 x 방향). 컷신용, 게임 쿼터뷰에서는 숨김(Roof) =================
RY=(YB+Y1)/2; RH=H+2.6; OV=.9   # 용마루 y, 높이, 처마 내민 길이
rf=grp('Roof')
def slab(n,ya,za,yb_,zb,m,th=.12,xa=X0-.5,xb=X1+.5,p=rf):
    vs=[(xa,ya,za),(xb,ya,za),(xb,yb_,zb),(xa,yb_,zb),(xa,ya,za+th),(xb,ya,za+th),(xb,yb_,zb+th),(xa,yb_,zb+th)]
    return meshobj(n,vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,p,False)
k=(RH-H)/(Y1-RY)
for (y0,y1) in((Y1+OV,RY),(YB-OV,RY)):   # 앞·뒤 경사면
    z0=H-abs(y0-(Y1 if y0>RY else YB))*k
    slab('RoofSlab',y0,z0,y1,RH,ROOF)
    nrow=14
    for r in range(1,nrow):   # 기와 줄 무늬(가로 턱)
        t=r/nrow; yy=y0+(y1-y0)*t; zz=z0+(RH-z0)*t+.12
        wbox('TileRow',(X1-X0+1.0,.05,.035),(0,yy,zz),ROOF,.005,None,rf)
wbox('Ridge',(X1-X0+1.1,.26,.22),(0,RY,RH+.12),TIMB,.02,None,rf)
for x in [X0-.3+i*(X1-X0+.6)/24 for i in range(25)]:   # 앞 처마 아래 서까래 끝
    wbox('RafterTail',(.10,OV+.3,.12),(x,Y1+OV/2,H-OV*k/2-.08),TIMB,.01,(math.atan(k),0,0),rf)
for xs in(X0,X1):   # 박공 삼각 벽(회벽 + 가운데 기둥)
    vs=[(xs-T/2,YB,H),(xs-T/2,Y1,H),(xs-T/2,RY,RH),(xs+T/2,YB,H),(xs+T/2,Y1,H),(xs+T/2,RY,RH)]
    meshobj('Gable',vs,[(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)],PLASTER,rf,False)
    wbox('GablePost',(T+.05,.18,RH-H),(xs,RY,H+(RH-H)/2),TIMB,.015,None,rf)
    wbox('GableBeam',(T+.05,Y1-YB,.18),(xs,RY,H+.09),TIMB,.015,None,rf)
# 간판·랜턴: 간판조명.blend의 물건을 컬렉션으로 불러와 앞면 바깥에(앞면은 +y, 모형은 -y를 봄 → 180도)
# 기준점: 원래 파일에서 잰 값(장면에 넣고 잼, 2026-12-20). x 가운데·벽 면(y=0)·원래 높이
SIZES={'Sign_Main':(-1.70,0,2.03),'Sign_B':(-0.15,0,1.83),'Lantern_On':(.75,0,1.56),'Chandelier_On':(2.005,-.905,2.72)}
def load_one(key,root):
    with bpy.data.libraries.load(M+"간판조명.blend") as (s,d): d.objects=s.objects
    cc=bpy.data.collections.new('A_'+key); cc.use_fake_user=True; keep=set()
    for o in d.objects:
        if o and o.parent is None and (o.name==root): keep.update([o]+list(o.children_recursive))
    for o in d.objects:
        if not o: continue
        if o in keep: cc.objects.link(o)
        else: bpy.data.objects.remove(o,do_unlink=True)
    cx,cy,z=SIZES[root]; cc.instance_offset=(cx,cy,0)
    return cc,z
def inst(cc,loc,rz,n):
    o=bpy.data.objects.new(n,None); o.instance_type='COLLECTION'; o.instance_collection=cc; o.location=loc; o.rotation_euler=(0,0,rz); col.objects.link(o); return o
SM,z=load_one('sign_main','Sign_Main')
inst(SM,(0,Y1+T/2+.02,2.30-z),math.pi,'Sign_Main')                 # 두 창 사이, 문 높이 위
SB,z=load_one('sign_b','Sign_B')
inst(SB,(6.85,Y1+T/2+.02,2.05-z),math.pi,'Sign_Side')               # 들어오는 문 옆 매단 간판
LN,z=load_one('lantern','Lantern_On')
for x in(-4.2,4.2): inst(LN,(x,Y1+T/2+.02,0),math.pi,'Lantern_Out')   # 앞면 문 옆 랜턴(바깥)
# 안 벽 랜턴: 벽 안쪽 면에(모형은 -y를 봄). 주방은 뒷방 칸막이의 주방 쪽 면에 둘
for (x,y,rz) in((X0+T/2+.02,1.0,math.pi/2),(X1-T/2-.02,-0.2,-math.pi/2),(X0+T/2+.02,-6.6,math.pi/2),(X1-T/2-.02,-6.6,-math.pi/2),(-3.2,Y1-T/2-.02,0),(3.2,Y1-T/2-.02,0),(-6.4,yb+T/2+.02,math.pi),(3.2,yb+T/2+.02,math.pi)):
    inst(LN,(x,y,0),rz,'Lantern_In')
CH,ztop=load_one('chand','Chandelier_On')   # 천장 촛대: 홀 둘, 뒷방 하나(주방 라인 위에는 두지 않음: 쿼터뷰에서 라인을 가림)
for (x,y) in((-1.0,3.4),(3.0,4.2),(1.5,-7.2)): inst(CH,(x,y,H-.02-ztop),0,'Chandelier')
result={'objects':len(bpy.data.objects)}
