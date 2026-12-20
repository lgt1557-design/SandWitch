# 밤 전투 배경: 불량배 아지트 (사용자 결정 2026-12-20). 중세 보통 집의 실내를 강도들이 아지트로 씀. 분위기 그림 A 거실(벽난로) 확정.
# 회색 돌 벽돌 벽 + 나무 가구. 안쪽 9x9m(사용자 선택), 벽 높이 3.2m. 원점 = 방 가운데 바닥.
# 적 자리 4개는 가운데에서 2.5m(마름모, 임시값·사용자 동의). 플레이어 자리는 그 바깥 3.7m로 가정(임시) → 네 벽 가운데 2.4m 바닥은 비워 둔다.
# 카메라가 등 뒤 3인칭으로 마름모 둘레를 돌므로 벽 네 면(Wall_N/E/S/W)과 그 벽에 붙은 물건을 벽마다 묶어(Side_N/E/S/W) 카메라 쪽 벽을 숨길 수 있게 한다.
# 천장(Ceiling)은 빛을 가두려고만 두고 카메라에는 안 보인다.
# Blender MCP에서 exec(새 빈 파일에서 시작). packing.py 앞부분의 도우미(wbox·lathe·meshobj·tex·mat·food)와 나무 W1·W2를 쓴다.
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])
def part(path,a,b,extra=None):   # 다른 스크립트의 함수 묶음을 따로 된 이름공간에서 실행(grp 같은 같은 이름이 서로 덮지 않게)
    s=open(HERE+path,encoding='utf-8').read(); ns=dict(globals()); ns.update(extra or {}); exec(s[s.index(a):s.index(b)],ns); return ns
T=part(r"\가게\tables.py","IRON=tex","# 배치")                       # long_table, stool, bench
P=part(r"\가게\pantry.py","IRON=tex","# --- 1.",{'root':None})       # barrel, crate, sack, CROCK, GLAZE
S=part(r"\가게\signlights.py","IRON=tex","# 배치(비교용)")              # candle, light_pt, ring, chain, WAX, FLAME
F=part(r"\가게\firewood.py","BARK=tex","def box(")                    # logpiece, place, stack
random.seed(77)
IRON=T['IRON']; ROOM=4.5; WH=3.2
# --- 재질: 회색 돌(세 가지), 줄눈, 밝은 돌(아치·창 테), 바닥 나무, 들보, 천, 카드
STONE=[tex('Stone1',(.30,.30,.32),(.22,.22,.24),(.40,.40,.41),.9,.14,.001,.55,0,7),
       tex('Stone2',(.26,.26,.28),(.19,.19,.21),(.36,.36,.37),.9,.14,.001,.55,0,7),
       tex('Stone3',(.34,.33,.33),(.25,.24,.24),(.44,.43,.42),.9,.14,.001,.55,0,7)]
MORTAR=mat('StoneMortar',(.075,.072,.075),.95)
PALE=tex('StonePale',(.40,.38,.35),(.30,.28,.26),(.50,.48,.44),.85,.12,.001,.5,0,6)
SOOT=mat('FireSoot',(.008,.006,.005),1.0)
FL=[tex('WoodFloor1',(.25,.115,.045),(.16,.068,.025),(.36,.18,.075),.75,.14,.02,.3,0,17),
    tex('WoodFloor2',(.21,.095,.038),(.13,.056,.020),(.31,.15,.062),.75,.14,.02,.3,0,17),
    tex('WoodFloor3',(.28,.13,.05),(.18,.08,.03),(.40,.20,.085),.75,.14,.02,.3,0,17)]
BEAM=tex('WoodBeam',(.17,.075,.03),(.10,.042,.016),(.27,.13,.05),.8,.14,.02,.35,0,17)
RED=food('GangCloth',(.42,.06,.05),(.30,.035,.03),.95,14,.12)
CARD=food('Card',(.92,.86,.70),None,.6); CARDR=food('CardMark',(.70,.10,.08),None,.6)
GLASSG=mat('BottleGreen',(.10,.28,.12),.2); GLASSB=mat('BottleBrown',(.30,.14,.05),.2)
HF1=flame('HideFire1',(1,.22,.005),(.7,.03,.002),1.6); HF2=flame('HideFire2',(1,.45,.04),(1,.20,.005),2.0)
EMBER=mat('HideEmber',(.3,.05,.01),.6,2.2,(1,.22,.02))   # 벽난로 불꽃: 빛에 묻히지 않게 강하게 빛남
NIGHT=mat('NightSky',(.02,.04,.12),1,1.2,(.10,.18,.55))
# 벽 하나 = 돌 벽돌 한 덩어리(메쉬 하나, 면마다 재질 셋 중 하나) + 줄눈 판. 지역 좌표: x 벽 따라, z 위, 벽돌은 -y(방 쪽)로 튀어나옴.
def brick_wall(name,L,H,holes=(),row=.26,gap=.022,d=(.035,.075),side=None,loc=(0,0,0),rz=0,slab=.25):
    vs=[];fs=[];mi=[]
    def add(x0,x1,y0,y1,z0,z1,m,jit=0):
        b=len(vs)
        for x in(x0,x1):
            for y in(y0,y1):
                for z in(z0,z1): vs.append((x+random.uniform(-jit,jit),y,z+random.uniform(-jit,jit)))
        for f in((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)): fs.append(tuple(b+i for i in f)); mi.append(m)
    z=0; r=0
    while z<H-.01:
        h=min(row,H-z); x=-L/2-(random.uniform(.12,.28) if r%2 else 0)
        while x<L/2:
            l=random.uniform(.38,.62); segs=[(max(x,-L/2),min(x+l,L/2))]
            for hx0,hx1,hz0,hz1 in holes:   # 구멍(문·창)과 겹치는 줄이면 구멍 부분을 잘라 냄
                if z<hz1 and z+h>hz0:
                    ns=[]
                    for a,c in segs:
                        if c<=hx0 or a>=hx1: ns.append((a,c))
                        else:
                            if a<hx0: ns.append((a,hx0))
                            if c>hx1: ns.append((hx1,c))
                    segs=ns
            for a,c in segs:
                if c-a>.06: add(a+gap/2,c-gap/2,-random.uniform(*d),.01,z+gap/2,z+h-gap/2,random.randrange(3),.006)
            x+=l
        z+=h; r+=1
    # 줄눈 판(구멍 둘레만 비움)
    if holes:
        hx0,hx1,hz0,hz1=holes[0]
        for a,c,z0,z1 in((-L/2,hx0,0,H),(hx1,L/2,0,H),(hx0,hx1,0,hz0),(hx0,hx1,hz1,H)):
            if c-a>.001 and z1-z0>.001: add(a,c,0,slab,z0,z1,3)
    else: add(-L/2,L/2,0,slab,0,H,3)
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs)
    for q,m in zip(me.polygons,mi): q.material_index=m
    for m in STONE+[MORTAR]: me.materials.append(m)
    o=bpy.data.objects.new(name,me); col.objects.link(o); o['sz']=[100.,100.,100.]; o['gs']=[1.,1.,1.]
    bv=o.modifiers.new('Bevel','BEVEL'); bv.width=.014; bv.segments=1; bv.limit_method='ANGLE'; bv.angle_limit=math.radians(30)
    o.location=loc; o.rotation_euler=(0,0,rz)
    if side: o.parent=side
    return o
def grp(n,loc=(0,0,0),p=None,rz=0):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.location=loc; e.rotation_euler=(0,0,rz)
    if p: e.parent=p
    return e
def adopt(o,p):   # 세상 위치를 그대로 두고 부모에 붙임
    mw=o.matrix_world.copy(); o.parent=p; o.matrix_parent_inverse=p.matrix_world.inverted(); return o
# --- 벽 네 면: 각 벽은 Side_* 묶음(빈 물체, 세상 원점)에 들어간다. 문은 서쪽, 창은 북쪽·동쪽
SIDES={k:grp('Side_'+k) for k in 'NESW'}
DOOR=(-2.55,-1.45,0,2.15)     # 서쪽 벽, 세상 y(-2.55~-1.45)
WIN_N=(1.9,2.7,1.45,2.30)     # 북쪽 벽, 세상 x
WIN_E=(-2.0,-1.2,1.45,2.30)   # 동쪽 벽(지역 x = -세상 y) → 세상 y 1.2~2.0
brick_wall('Wall_N',9.5,WH,[WIN_N],side=SIDES['N'],loc=(0,ROOM,0),rz=0)
brick_wall('Wall_S',9.5,WH,[],side=SIDES['S'],loc=(0,-ROOM,0),rz=math.pi)
brick_wall('Wall_E',9.0,WH,[WIN_E],side=SIDES['E'],loc=(ROOM,0,0),rz=-math.pi/2)
brick_wall('Wall_W',9.0,WH,[DOOR],side=SIDES['W'],loc=(-ROOM,0,0),rz=math.pi/2)
# --- 바닥: 가로(x) 판자, 줄마다 이음매가 어긋남
fl=grp('Floor'); y=-ROOM; pw=.30
while y<ROOM-.001:
    x=-ROOM-random.uniform(0,1.2)
    while x<ROOM:
        l=random.uniform(1.4,2.6); a,c=max(x,-ROOM),min(x+l,ROOM)
        if c-a>.1: wbox('FloorPlank',(c-a-.012,pw-.012,.06),((a+c)/2,y+pw/2,-.03+random.uniform(-.004,.004)),random.choice(FL),.012,(0,0,random.uniform(-.004,.004)),fl)
        x+=l
    y+=pw
# --- 천장 들보(가로 x) + 벽 위 깔도리 + 천장 판(카메라엔 안 보임)
BEAMS=grp('CeilingBeams')   # 전투 카메라는 천장보다 높아 들보가 화면을 가림 → 전투 시점에서는 숨기고 컷신용으로 남김
for yb in(-3.0,-1.0,1.0,3.0): wbox('CeilingBeam',(9.4,.24,.28),(0,yb,WH-.10),BEAM,.02,None,BEAMS)
for k,(loc,sz) in {'N':((0,ROOM-.10,WH-.12),(9.4,.22,.22)),'S':((0,-ROOM+.10,WH-.12),(9.4,.22,.22)),'E':((ROOM-.10,0,WH-.12),(.22,9.0,.22)),'W':((-ROOM+.10,0,WH-.12),(.22,9.0,.22))}.items():
    wbox('WallPlate',sz,loc,BEAM,.02,None,SIDES[k])
ceil=wbox('Ceiling',(9.6,9.6,.08),(0,0,WH+.04),BEAM,.0,None,None); ceil.visible_camera=False
# --- 창: 나무 틀 + 쇠창살 + 바깥 밤하늘 판 + 밝은 돌 테두리
def window(side,cx,z0,z1,w=.8):
    e=grp('Window',p=side); h=z1-z0
    for s in(-1,1):
        wbox('WinFrame',(.10,.30,h+.10),(cx+s*(w/2-.03),.06,(z0+z1)/2),W2,.012,None,e)
        wbox('WinFrameH',(w+.04,.30,.10),(cx,.06,z0+.02 if s<0 else z1-.02),W2,.012,None,e)
        wbox('WinSill' if s<0 else 'WinLintel',(w+.36,.16,.14),(cx,-.08,z0-.07 if s<0 else z1+.07),PALE,.02,None,e)
    for k in range(4): lathe('WinBar',[(0,0),(.013,0),(.013,h),(0,h)],(cx-w/2+w*(k+1)/5,.05,z0),IRON,e,8)
    lathe('WinBarH',[(0,0),(.012,0),(.012,w),(0,w)],(cx-w/2,.05,z0+h*.55),IRON,e,8,rot=(0,math.pi/2,0))
    ns=box('NightSky',(w+.4,.02,h+.4),(cx,.40,(z0+z1)/2),NIGHT,0); ns.parent=e; ns.visible_shadow=False   # 달빛이 통과하게
    return e
# window()는 벽의 지역 좌표(벽 바깥 +y)로 만들므로, 창마다 벽의 위치·방향을 준다
def place_win(side,loc,rz,cx,z0,z1):
    e=window(side,cx,z0,z1); e.location=loc; e.rotation_euler=(0,0,rz); return e
place_win(SIDES['N'],(0,ROOM,0),0,sum(WIN_N[:2])/2,WIN_N[2],WIN_N[3])
place_win(SIDES['E'],(ROOM,0,0),-math.pi/2,sum(WIN_E[:2])/2,WIN_E[2],WIN_E[3])
# --- 문(서쪽 벽): 세로 판자 + 쇠띠 + 고리 손잡이, 나무 문틀
def door(side):
    e=grp('Door',(-ROOM,0,0),side,math.pi/2); cx=sum(DOOR[:2])/2; w=DOOR[1]-DOOR[0]; h=DOOR[3]
    for s in(-1,1): wbox('DoorPost',(.14,.32,h+.12),(cx+s*(w/2+.02),.04,(h+.12)/2),BEAM,.015,None,e)
    wbox('DoorLintel',(w+.40,.32,.16),(cx,.04,h+.10),BEAM,.015,None,e)
    n=6; pw_=(w-.04)/n
    for k in range(n): wbox('DoorPlank',(pw_-.008,.06,h-.04),(cx-w/2+.02+pw_*(k+.5),.08,(h-.04)/2+.01),random.choice((W1,W2)),.01,None,e)
    for zz in(.35,1.75): wbox('DoorStrap',(w-.10,.012,.07),(cx,.045,zz),IRON,.004,None,e)
    S['ring']('DoorRing',.06,.010,(cx-w*.30,.035,1.05),IRON,e,(math.pi/2,0,0))
    return e
door(SIDES['W'])
# --- 벽난로(북쪽 벽, 가운데에서 왼쪽으로 비켜 놓음: 플레이어가 북쪽 자리에 설 때 벽난로 앞을 막지 않게)
FX=-2.1
def fireplace(side):
    e=grp('Fireplace',(FX,ROOM-.05,0),side); W_,D_=1.9,.62; OW,OH,AR=1.0,.62,.5
    wbox('Hearth',(2.3,D_+.42,.14),(0,-(D_+.42)/2,.07),PALE,.03,None,e)
    fw=brick_wall('FireFront',W_,1.30,[(-OW/2,OW/2,0,OH+AR+.05)],row=.24,d=(.03,.06),loc=(0,-D_,.14)); fw.parent=e
    for s in(-1,1):
        sw=brick_wall('FireSide',D_,1.30,[],row=.24,d=(.03,.06),loc=(s*W_/2,-D_/2,.14),rz=s*math.pi/2); sw.parent=e
    # 아치: 밝은 돌 쐐기 9개(안 반지름 0.5, 밖 0.75)
    for k in range(9):
        a0=math.pi*k/9+.012; a1=math.pi*(k+1)/9-.012; poly=[]
        for a,r_ in((a0,AR),(a1,AR),(a1,AR+.25),(a0,AR+.25)): poly.append((math.cos(a)*r_,.14+OH+math.sin(a)*r_))
        vs=[(x,-D_-.07,z) for x,z in poly]+[(x,-D_+.02,z) for x,z in poly]
        meshobj('ArchStone',vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],PALE,e,False,.012,(9,9,9))
    for s in(-1,1): wbox('Jamb',(.25,.10,OH),(s*(OW/2+.125),-D_-.02,.14+OH/2),PALE,.02,None,e)
    # 불 속: 그을린 안쪽 상자, 장작, 불꽃, 숯
    wbox('FireBack',(OW+.1,.05,OH+AR),(0,-.08,.14+(OH+AR)/2),SOOT,.0,None,e)
    for s in(-1,1): wbox('FireInSide',(.05,D_-.05,OH+AR),(s*(OW/2+.02),-D_/2-.03,.14+(OH+AR)/2),SOOT,.0,None,e)
    wbox('FireRoof',(OW+.1,D_-.05,.05),(0,-D_/2-.03,.14+OH+AR),SOOT,.0,None,e)
    wbox('Embers',(.70,.34,.04),(0,-D_*.50,.16),EMBER,.02,None,e)
    for k,(x,a) in enumerate(((-.16,.35),(.14,-.30),(0,0))):
        o=F['logpiece'](.06,.55,0); F['place'](o,Vector((0,0,0)),'x',0); o.parent=e; o.location=(x,-D_*.5,.22+(.08 if k==2 else 0)); o.rotation_euler=(0,math.pi/2,a)
    for x,hh,m,s in((-.18,.34,HF1,1),(.05,.48,HF2,1),(.20,.30,HF1,1),(-.02,.30,HF2,.7),(.12,.22,HF2,.6)):
        lathe('Flame',[(0,0),(.09*s,.03),(.10*s,hh*.35),(.05*s,hh*.75),(0,hh)],(x,-D_*.5,.20),m,e,12,wave=.15,wn=3)
    l=bpy.data.lights.new('FireLight','POINT'); l.energy=150; l.color=(1,.42,.12); l.shadow_soft_size=.3
    lo=bpy.data.objects.new('FireLight',l); col.objects.link(lo); lo.parent=e; lo.location=(0,-D_-.85,.45)
    # 선반(맨틀) + 위 굴뚝 가슴벽
    wbox('Mantel',(2.25,.42,.15),(0,-D_+.10-.03,1.52),BEAM,.02,None,e)
    for s in(-1,1): wbox('Corbel',(.14,.30,.20),(s*.95,-D_+.05,1.36),PALE,.02,None,e)
    cb=brick_wall('Chimney',1.55,WH-1.59,[],row=.24,d=(.03,.06),loc=(0,-.42,1.59)); cb.parent=e
    for s in(-1,1):
        cs=brick_wall('ChimneySide',.42,WH-1.59,[],row=.24,d=(.03,.06),loc=(s*.775,-.21,1.59),rz=s*math.pi/2); cs.parent=e
    # 선반 위: 초 하나(켜짐), 병, 단지
    S['candle'](e,-.70,-D_+.08,1.595,.12,True); S['light_pt'](e,(-.70,-D_+.08,1.80),18)
    for x,m,h in((-.35,GLASSG,.24),(.10,GLASSB,.20),(.42,GLASSG,.26)):
        lathe('Bottle',[(0,0),(.045,0),(.05,h*.55),(.02,h*.75),(.016,h),(0,h)],(x,-D_+.08,1.595),m,e,12)
    lathe('Jug',[(0,0),(.07,0),(.09,.09),(.07,.17),(.04,.21),(.045,.23),(0,.23)],(.75,-D_+.08,1.595),P['CROCK'],e,14)
    return e
fireplace(SIDES['N'])
# 벽난로 왼쪽: 장작 더미
fw_=F['stack'](-4.35,-3.35,0,.60,ROOM-.32,.42,'y') if 'stack' in F else None
for o in bpy.data.objects:
    if o.name.startswith('Firewood') and o.parent is None: adopt(o,SIDES['N'])
# --- 작은 소품
def mug(loc,p,rz=0):
    e=grp('Mug',loc,p,rz)
    lathe('MugBody',[(0,0),(.045,0),(.047,.11),(.040,.11),(.038,.012),(0,.012)],(0,0,0),random.choice((W1,W2)),e,14)
    for z in(.025,.085): S['ring']('MugHoop',.048,.005,(0,0,z),IRON,e,None,14)
    wbox('MugHandle',(.016,.02,.075),(.063,0,.055),W1,.004,None,e); return e
def cards(loc,p,k=6):
    for i in range(k):
        x,y=loc[0]+random.uniform(-.22,.22),loc[1]+random.uniform(-.14,.14)
        c=wbox('Card',(.06,.09,.003),(x,y,loc[2]+.0015+.001*i),CARD,.001,(0,0,random.uniform(0,3.14)),p)
        wbox('CardMark',(.024,.024,.001),(0,0,.002),CARDR,.0,None,c)
def wall_shelf(loc,p,rz=0,L=1.2):
    e=grp('WallShelf',loc,p,rz)
    wbox('ShelfBoard',(L,.26,.045),(0,-.13,0),W1,.01,None,e)
    for s in(-1,1): wbox('ShelfBracket',(.03,.20,.20),(s*(L/2-.12),-.10,-.11),IRON,.004,None,e)
    return e
def sconce(loc,p,rz=0):   # 벽 촛대: 쇠판 + 받침 + 초(켜짐) + 빛
    e=grp('Sconce',loc,p,rz)
    wbox('SconcePlate',(.10,.02,.18),(0,0,0),IRON,.004,None,e); wbox('SconceArm',(.02,.14,.02),(0,-.07,-.04),IRON,.004,None,e)
    lathe('SconceCup',[(0,0),(.05,0),(.055,.03),(.048,.03),(0,.012)],(0,-.14,-.05),IRON,e,12,flat=True)
    S['candle'](e,0,-.14,-.035,.11,True); S['light_pt'](e,(0,-.14,.16),9); return e
def banner(loc,p,rz=0,w=.95,h=1.25):   # 가문 색 빨간 천: 막대에 걸고 아래가 찢어진 모양
    e=grp('Banner',loc,p,rz); nx,nz=12,10; vs=[];fs=[]
    rag=[random.uniform(.0,.22) for _ in range(nx+1)]
    for j in range(nz+1):
        for i in range(nx+1):
            u=i/nx; v=j/nz; zz=-v*(h-rag[i]*v)
            vs.append(((u-.5)*w,-.03-.025*math.sin(u*math.pi*3+v)*v,zz))
    for j in range(nz):
        for i in range(nx): a=j*(nx+1)+i; fs.append((a,a+1,a+nx+2,a+nx+1))
    o=meshobj('BannerCloth',vs,fs,RED,e,True); o.modifiers.new('Solid','SOLIDIFY').thickness=.008
    lathe('BannerRod',[(0,0),(.018,0),(.018,w+.16),(0,w+.16)],(-(w+.16)/2,-.04,.02),BEAM,e,10,rot=(0,math.pi/2,0))
    return e
def lid_crate(loc,p,rz=0,w=.70,d=.55,h=.50,cloth=False):
    e=grp('Crate',loc,p,rz); P['crate']('CrateBox',w,d,h,(0,0,0),e)
    for k in range(3): wbox('CrateLid',(w,d/3-.008,.025),(0,-d/2+d/3*(k+.5),h+.012),random.choice((W1,W2)),.006,None,e)
    for s in(-1,1): wbox('CrateBand',(w+.004,.03,.03),(0,s*(d/2-.06),h*.5),W1,.004,None,e)
    if cloth:   # 상자 위에 걸친 빨간 천
        nx,ny=10,8; vs=[];fs=[]
        for j in range(ny+1):
            for i in range(nx+1):
                u=(i/nx-.5)*(w+.30); v=(j/ny-.5)*(d+.10); zz=h+.04
                if abs(u)>w/2: zz=h+.04-(abs(u)-w/2)*1.6
                vs.append((u,v,zz+.015*math.sin(i*1.7+j)))
        for j in range(ny):
            for i in range(nx): a=j*(nx+1)+i; fs.append((a,a+1,a+nx+2,a+nx+1))
        o=meshobj('CrateCloth',vs,fs,RED,e,True); o.modifiers.new('Solid','SOLIDIFY').thickness=.008; o.location.z=.055   # 천이 뚜껑에 묻혀 올림(사용자 2026-12-20)
    return e
def fallen_stool(loc,p,rz):
    s=T['stool']((0,0,0)); g=grp('StoolFallen',loc,p,rz); s.parent=g; s.location=(0,0,.17); s.rotation_euler=(math.pi/2*.97,0,0); return g
def barrel(loc,p,rz=0,h=.80,r=.30):
    b=P['barrel']('Barrel',(0,0,0),None,h,r); b.location=loc; b.rotation_euler=(0,0,rz); b.parent=p; return b
# --- 북쪽 벽: 벽난로(왼쪽), 창(오른쪽) 아래 오크통·걸상·상자
barrel((2.85,ROOM-.45,0),SIDES['N']); T['stool']((2.05,ROOM-.55,0)).parent=SIDES['N']
lid_crate((3.85,ROOM-.48,0),SIDES['N'],.1,cloth=True)
sconce((1.25,ROOM-.07,1.85),SIDES['N'])
# --- 서쪽 벽: 문(남쪽 가까이), 긴 탁자 + 걸상 + 카드·잔, 빨간 천, 벽 선반
tb=T['long_table']((-3.85,2.35,0),math.pi/2); tb.parent=SIDES['W']
for y_ in(1.85,2.85): T['stool']((-3.10,y_,0)).parent=SIDES['W']
cards((-3.85,2.25,.755),SIDES['W']); mug((-3.70,2.85,.75),SIDES['W']); mug((-3.95,1.75,.75),SIDES['W'],1.2)
o=mug((-3.75,1.685,.79),SIDES['W']); o.rotation_euler=(math.pi/2,0,.4)   # 넘어진 잔(위치는 사용자가 고침 2026-12-20)
lathe('Bottle',[(0,0),(.045,0),(.05,.13),(.02,.18),(.016,.24),(0,.24)],(-3.95,2.6,.75),GLASSG,SIDES['W'],12)
banner((-ROOM+.06,2.35,2.55),SIDES['W'],math.pi/2)
ws=wall_shelf((-ROOM+.05,.9,1.75),SIDES['W'],math.pi/2,1.0)
for k,(dx,h) in enumerate(((-.3,.22),(-.05,.26),(.25,.18))): lathe('Jug',[(0,0),(.06,0),(.08,h*.4),(.06,h*.8),(.035,h),(0,h)],(dx,-.13,.022),P['CROCK'],ws,14)
sconce((-ROOM+.07,-.5,1.85),SIDES['W'],math.pi/2)
# --- 동쪽 벽: 창, 상자 둘(하나는 빨간 천), 오크통, 걸상
lid_crate((ROOM-.42,-2.2,0),SIDES['E'],math.pi/2+.08); lid_crate((ROOM-.42,-2.2,.55),SIDES['E'],math.pi/2-.12,.6,.48,.42)
barrel((ROOM-.42,-3.2,0),SIDES['E'])
sconce((ROOM-.07,.6,1.85),SIDES['E'],-math.pi/2)
lid_crate((ROOM-.45,3.0,0),SIDES['E'],math.pi/2,cloth=True)
# --- 남쪽 벽(처음 카메라 쪽): 모서리마다 오크통, 벽 선반(병), 벽 촛대
for x_,y_ in((3.95,-3.95),(3.30,-4.05),(3.95,-3.30)): barrel((x_,y_,0),SIDES['S'],random.uniform(0,3))
for x_,y_ in((-3.95,-3.95),(-3.30,-4.05)): barrel((x_,y_,0),SIDES['S'],random.uniform(0,3))
random.uniform(0,6); random.uniform(0,6)   # 자루 둘은 사용자가 지움(2026-12-20). 뒤 물건의 무작위 값이 그대로 나오게 자리만 남김
ss=wall_shelf((-2.3,-ROOM+.05,1.7),SIDES['S'],math.pi,1.2)
for dx,m,h in((-.40,GLASSG,.26),(-.15,GLASSB,.22),(.12,GLASSG,.24),(.38,GLASSB,.20)):
    lathe('Bottle',[(0,0),(.045,0),(.05,h*.55),(.02,h*.75),(.016,h),(0,h)],(dx,-.13,.022),m,ss,12)
sconce((2.2,-ROOM+.07,1.85),SIDES['S'],math.pi)
# --- 넘어진 걸상(싸움 흔적): 마름모 자리와 벽 가운데를 피해 모서리 쪽
fallen_stool((2.75,2.55,0),None,.7); fallen_stool((-2.55,-2.75,0),None,2.2); fallen_stool((2.9,-2.3,0),None,-.4)
# --- 안내 표시(Guide): 적 자리 4개(빨강), 플레이어 자리 4개(파랑). 최종 그림에서는 숨김
gd=bpy.data.collections.new('Guide'); sc.collection.children.link(gd)
GE=mat('GuideEnemy',(.9,.15,.1),.5,2,(.9,.15,.1)); GP=mat('GuidePlayer',(.15,.4,.95),.5,2,(.15,.4,.95))
for k,(x_,y_) in enumerate(((0,-2.5),(-2.5,0),(0,2.5),(2.5,0))):
    o=lathe('EnemySpot%d'%(k+1),[(0,0),(.35,0),(.35,.01),(0,.01)],(x_,y_,.0),GE,None,24); col.objects.unlink(o); gd.objects.link(o)
for k,(x_,y_) in enumerate(((0,-3.7),(-3.7,0),(0,3.7),(3.7,0))):
    o=lathe('PlayerSpot%d'%(k+1),[(0,0),(.30,0),(.30,.01),(0,.01)],(x_,y_,.0),GP,None,24); col.objects.unlink(o); gd.objects.link(o)
# --- 밤 빛: 어두운 남색 하늘빛 + 창마다 달빛(파랑) + 위에서 약한 파란 채움빛
w=bpy.data.worlds.new('NightWorld'); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes['Background']; bg.inputs[0].default_value=(.006,.009,.022,1); bg.inputs[1].default_value=1
def spot(n,loc,rot,e,c,size=40,blend=.6):
    l=bpy.data.lights.new(n,'SPOT'); l.energy=e; l.color=c; l.spot_size=math.radians(size); l.spot_blend=blend; l.shadow_soft_size=.15
    o=bpy.data.objects.new(n,l); col.objects.link(o); o.location=loc; o.rotation_euler=rot; return o
spot('MoonN',(2.3,ROOM+1.6,3.6),(math.radians(52),0,math.pi),1600,(.45,.58,1.0),38)
spot('MoonE',(ROOM+1.6,1.6,3.6),(math.radians(52),0,math.pi/2),1300,(.45,.58,1.0),38)
fa=bpy.data.lights.new('BlueFill','AREA'); fa.energy=45; fa.color=(.30,.42,1.0); fa.size=6
fo=bpy.data.objects.new('BlueFill',fa); col.objects.link(fo); fo.location=(0,0,WH-.3)
result={'ok':True,'objects':len(bpy.data.objects)}
