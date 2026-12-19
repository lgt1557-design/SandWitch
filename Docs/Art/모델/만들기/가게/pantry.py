# 식료품 저장실 (사용자 결정 2026-12-19): 기획서의 냉장고·냉동고(창고 80칸)를 중세식 저장실로.
# 들보에 매단 햄·베이컨·소시지, 재료 선반(치즈 바퀴·절임 단지·채소 상자·달걀 바구니·자루), 통, 바닥의 지하 저장고 뚜껑 문.
# 벽(+y)에 붙여 놓는 한 덩어리. Blender MCP에서 exec(새 빈 파일에서 시작).
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])
random.seed(21)
root=bpy.data.objects.new('Pantry',None); col.objects.link(root)
B=lambda n,s,l,m,b=.014,r=None,p=root: wbox(n,s,l,m,b,r,p)
IRON=tex('IronBand',(.10,.09,.085),(.06,.055,.05),(.22,.20,.18),.55,.15,.02,.4,.4,9)
SACK=tex('Sack',(.78,.66,.48),(.62,.50,.34),(.86,.76,.58),.95,.25,.01,.5,0,20)
ROPE=food('Rope',(.70,.58,.38),(.55,.44,.28),.9)
HAM=food('HamCured',(.48,.17,.10),(.32,.10,.06),.6); HAMEND=food('HamFat',(.95,.85,.75),None,.5)
BAC=food('BaconSlab',(.58,.24,.15),(.42,.15,.09),.6); SAL=food('Salami',(.55,.16,.14),(.40,.10,.09),.6)
CHE=food('CheeseRind',(.95,.70,.20),(.85,.55,.12),.5); WAX=food('CheeseWax',(.75,.12,.08),None,.4)
CROCK=tex('Crock',(.72,.55,.38),(.55,.40,.26),(.86,.72,.55),.7,.12,.01,.25,0,12); GLAZE=mat('CrockGlaze',(.30,.22,.14),.3)
EGG=food('Egg',(.95,.86,.72),None,.5); LET=food('Lettuce',(.45,.72,.25),(.32,.55,.15),.6); TOM=food('Tomato',(.85,.15,.08),(.65,.08,.05),.35)
ONI=food('Onion',(.80,.55,.30),(.65,.40,.20),.5); CUC=food('Cucumber',(.20,.42,.15),(.12,.30,.10),.5); POT=food('Potato',(.78,.62,.38),(.62,.48,.28),.8)
def sph(n,r,loc,m,p,s=(1,1,1),seg=12):
    prof=[(math.sin(t*math.pi/6)*r,-math.cos(t*math.pi/6)*r) for t in range(7)]
    o=lathe(n,prof,loc,m,p,seg,flat=True,rot=[random.uniform(0,3) for _ in range(3)]); o.scale=s; return o
def ring(n,R,r,loc,m,p,rot=None,seg=16):
    prof=[(R+math.cos(a*math.pi/4)*r,math.sin(a*math.pi/4)*r) for a in range(9)]
    return lathe(n,prof,loc,m,p,seg,flat=True,rot=rot)
def crate(n,w,d,h,loc,p):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.parent=p; e.location=loc
    for sy in(-1,1): wbox('CrateSide',(w,.015,h),(0,sy*(d/2-.0075),h/2),W2,.004,None,e)
    for sx in(-1,1): wbox('CrateEnd',(.015,d-.03,h),(sx*(w/2-.0075),0,h/2),W1,.004,None,e)
    wbox('CrateFloor',(w-.03,d-.03,.012),(0,0,.006),W2,.003,None,e); return e
def fill(e,w,d,h,fn,k):
    for i in range(k):
        fn(e,(random.uniform(-w/2+.05,w/2-.05),random.uniform(-d/2+.05,d/2-.05),h*.65+random.uniform(0,.04)))
def sack(n,loc,h,r,p,open_=False):
    prof=[(0,0),(r*.85,0),(r,.06),(r*1.02,h*.45),(r*.90,h*.80),(r*.55,h*.92),(r*.30 if not open_ else r*.75,h)]
    o=lathe(n,prof,loc,SACK,p,16,wave=.05,wn=5,rot=(0,0,random.uniform(0,6)))
    if not open_: ring('SackTie',r*.30,.012,(loc[0],loc[1],loc[2]+h*.95),ROPE,p)
    return o
def barrel(n,loc,p,h=.75,r=.27):
    # 오크통(사용자): 틈 없이 조인 세로 통널 16장 + 위·바닥 판자 뚜껑 + 쇠테 4줄
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.parent=p; e.location=loc
    N=16; T=.022; zs=[h*i/8 for i in range(9)]; rad=lambda z: r*(.86+.14*math.sin(math.pi*z/h))
    for k in range(N):
        a0=2*math.pi*k/N; a1=2*math.pi*(k+1)/N; m=random.choice((W1,W2))   # 꽉 조여 틈 없음(사용자)
        vs=[];fs=[]
        for z in zs:
            for rr,a in((rad(z),a0),(rad(z),a1),(rad(z)-T,a1),(rad(z)-T,a0)): vs.append((math.cos(a)*rr,math.sin(a)*rr,z))
        for i in range(len(zs)-1):
            for j in range(4): q=i*4; fs.append((q+j,q+(j+1)%4,q+4+(j+1)%4,q+4+j))
        fs+=[(3,2,1,0),tuple(range(len(vs)-4,len(vs)))]
        meshobj('Stave',vs,fs,m,e,True,.003,(.05,.05,h),(1.,1.,.12))
    # 위·바닥 뚜껑: 원을 판자 5장으로 자름(판자 모양이 원 둘레를 따라감, 빈틈 없음)
    hr=rad(h*.05)-T+.006
    for hz in(.05,.95):
        for i in range(5):
            y0=-hr+hr*2*i/5+.0015; y1=-hr+hr*2*(i+1)/5-.0015; ys=[y0+(y1-y0)*j/6 for j in range(7)]
            xr=[math.sqrt(max(hr*hr-y*y,0)) for y in ys]; ring2=[(x,y) for x,y in zip(xr,ys)]+[(-x,y) for x,y in reversed(list(zip(xr,ys)))]
            n_=len(ring2); vs=[(x,y,h*hz-.0125) for x,y in ring2]+[(x,y,h*hz+.0125) for x,y in ring2]
            fs=[tuple(range(n_))[::-1],tuple(range(n_,2*n_))]+[(k,(k+1)%n_,n_+(k+1)%n_,n_+k) for k in range(n_)]
            meshobj("Head",vs,fs,random.choice((W1,W2)),e,False,.003,(2*hr,y1-y0,.025),(.12,1.,1.))
    for z in(.10,.30,.70,.90): ring('Hoop',rad(h*z)+.004,.011,(0,0,h*z),IRON,e,seg=24)
    return e
# --- 1. 재료 선반: 1.8 x 0.5 x 2.0, 네 단
SX,SY=-.55,.0; W,D,H=1.8,.5,2.0
shelf=bpy.data.objects.new('Pantry_Shelf',None); col.objects.link(shelf); shelf.parent=root; shelf.location=(SX,SY,0)
S=lambda n,s,l,m,b=.012,r=None: wbox(n,s,l,m,b,r,shelf)
for sx in(-1,1):
    for sy in(-1,1): S('ShelfPost',(.07,.07,H),(sx*(W/2-.035),sy*(D/2-.035),H/2),W1)
LV=(.10,.62,1.14,1.66)
for z in LV:
    for k in range(3): S('ShelfBoard',(W-.02,D/3-.006,.035),(0,-D/2+D/3*(k+.5),z),random.choice((W1,W2)),.008)
for k in range(9): S('ShelfBack',(W/9-.006,.02,H-.1),(-W/2+W/9*(k+.5),D/2-.01,H/2),random.choice((W1,W2)),.006)
# 맨 아래: 감자 자루, 양파 자루(열림), 밀가루 자루
z=LV[0]+.0175
sack('SackPotato',(SX-.58,SY-.02,z),.40,.17,root); sack('SackOnion',(SX-.18,SY,z),.34,.16,root,True)
for i in range(6): sph('Onion',.032,(SX-.18+random.uniform(-.07,.07),SY+random.uniform(-.07,.07),z+.33),ONI,root,(1,1,.85))
c=crate('CratePotato',.42,.34,.20,(SX+.45,SY-.02,z),root); fill(c,.42,.34,.20,lambda e,l: sph('Potato',.035,l,POT,e,(1.3,1,.8)),12)
# 둘째 단: 치즈 바퀴, 절임 단지 셋
z=LV[1]+.0175
for i,(x,k) in enumerate(((-.62,3),(-.30,2))):
    for j in range(k):
        lathe('CheeseWheel',[(0,0),(.11,0),(.125,.02),(.125,.06),(.11,.08),(0,.08)],(SX+x,SY,z+j*.082),CHE if i==0 else WAX,root,20,rot=(0,0,random.uniform(0,6)))
for i,x in enumerate((.10,.36,.62)):
    h=random.uniform(.22,.28)
    lathe('Crock',[(0,0),(.07,0),(.09,h*.4),(.085,h*.8),(.06,h*.92),(.065,h),(0,h)],(SX+x,SY,z),CROCK,root,16)
    lathe('CrockLid',[(.0,h),(.066,h),(.06,h+.02),(.02,h+.025),(.015,h+.04),(0,h+.04)],(SX+x,SY,z),GLAZE,root,16)
# 셋째 단: 채소 상자(상추, 토마토, 오이), 달걀 바구니
z=LV[2]+.0175
c=crate('CrateLettuce',.38,.34,.16,(SX-.62,SY,z),root); fill(c,.38,.34,.16,lambda e,l: sph('Lettuce',.075,l,LET,e,(1,1,.8)),4)
c=crate('CrateTomato',.38,.34,.16,(SX-.20,SY,z),root); fill(c,.38,.34,.16,lambda e,l: sph('Tomato',.042,l,TOM,e,(1,1,.85)),9)
c=crate('CrateCucumber',.38,.34,.16,(SX+.22,SY,z),root)
for i in range(6): lathe('Cucumber',[(0,-.09),(.022,-.07),(.026,0),(.022,.07),(0,.09)],(random.uniform(-.1,.1),-.1+.04*i,.10),CUC,c,10,rot=(math.pi/2,0,random.uniform(-.3,.3)))
lathe('EggBasket',[(.0,0),(.10,0),(.13,.08),(.135,.09),(.125,.09),(.09,.012),(0,.012)],(SX+.65,SY,z),ROPE,root,18,flat=True)
for i in range(8): a=i*2.4; rr=.065*math.sqrt((i+.5)/8); sph('Egg',.03,(SX+.65+math.cos(a)*rr,SY+math.sin(a)*rr,z+.05+.01*(i%2)),EGG,root,(1,1,1.3))
# 맨 위: 빈 단지와 말린 허브 다발
z=LV[3]+.0175
for x in(-.6,-.35):
    lathe('Jar',[(0,0),(.05,0),(.06,.08),(.045,.14),(.05,.16),(0,.16)],(SX+x,SY,z),CROCK,root,14)
for x in(.2,.45,.7):
    for j in range(5): B('Herb',(.008,.008,.22),(SX+x+random.uniform(-.02,.02),SY+random.uniform(-.03,.03),z+.11),LET if j%2 else ROPE,.002,(random.uniform(-.15,.15),random.uniform(-.15,.15),0))
# --- 2. 고기 거는 들보: 기둥 둘 + 들보, 햄 둘, 베이컨, 소시지 줄
RX=1.10
for x in(RX-.55,RX+.55):
    B('RackPost',(.09,.09,2.1),(x,0,1.05),W1); B('RackFoot',(.30,.14,.08),(x,0,.04),W1,.02)
B('RackBeam',(1.30,.10,.10),(RX,0,2.0),W1,.016)
def hang(x,length,item):
    B('HangRope',(.012,.012,length),(x,0,2.0-.05-length/2),ROPE,.004); ring('Hook',.02,.004,(x,0,2.0-.06-length),IRON,root,(math.pi/2,0,0),10)
    item(2.0-.06-length)
hang(RX-.35,.15,lambda z: (lathe('Ham',[(0,0),(.06,-.03),(.11,-.14),(.12,-.26),(.09,-.36),(0,-.40)],(RX-.35,0,z),HAM,root,16,sx=1,sy=.8),
                            lathe('HamEnd',[(0,-.39),(.04,-.39),(.04,-.42),(0,-.42)],(RX-.35,0,z),HAMEND,root,12)))
hang(RX-.05,.25,lambda z: lathe('Ham',[(0,0),(.05,-.03),(.10,-.12),(.105,-.22),(.08,-.31),(0,-.34)],(RX-.05,0,z),HAM,root,16,sx=1,sy=.8))
hang(RX+.22,.12,lambda z: B('Bacon',(.22,.05,.34),(RX+.22,0,z-.17),BAC,.02))
for i in range(4):
    x=RX+.42+i*.035; L=random.uniform(.20,.30)
    hang(x,.05+i*.03,lambda z,x=x,L=L: lathe('Salami',[(0,0),(.022,-.02),(.026,-L/2),(.022,-L+.02),(0,-L)],(x,0,z),SAL,root,10))
# --- 3. 통 둘(사과주·물), 자루 하나
barrel('Barrel',(-1.75,-.15,0),root); barrel('Barrel',(-1.70,-.65,0),root,.60,.23)
lathe('BarrelTap',[(0,0),(.015,0),(.015,.06),(0,.06)],(-1.70,-.65-.235,.10),W1,root,8,rot=(math.pi/2,0,0))
# --- 4. 바닥의 지하 저장고 뚜껑 문(1.0 x 0.9): 판자 + 쇠띠 + 손잡이 고리
TX,TY=1.10,-1.05
B('TrapFrame',(1.10,1.0,.03),(TX,TY,.015),W1,.01)
for k in range(5): B('TrapPlank',(.19,.92,.04),(TX-.40+.20*k,TY,.03),random.choice((W1,W2)),.006)
for y in(-.28,.28): B('TrapBand',(1.0,.06,.012),(TX,TY+y,.055),IRON,.004)
ring('TrapRing',.05,.008,(TX,TY-.32,.062),IRON,root,(0,0,0),14)
result={'ok':True}
