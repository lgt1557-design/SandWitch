# 백업 냉장고 겸 손질대 (사용자 결정 2026-12-19: 포장대와 같은 꼴).
# 아래: 쇠띠를 두른 두꺼운 나무 얼음 궤짝(사람 쪽 앞에 문 두 짝). 위: 작업대.
# 왼쪽: 조리대처럼 45도로 세운 도구 3×3 격자(기획서 4.5 손질 도구 배치), 오른쪽: 재료가 손질되는 도마.
#   Q 씻기(물 대야)  W 삶기(냄비)      E 굽기(무쇠 팬)
#   A 벗기기(과도)   S 칼(식칼)        D 물기 빼기(체)
#   Z 마요(단지)     X 젓기(나무 주걱) C (빈칸: 뚜껑)
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])          # 빈 파일 + 조리대·화덕과 같은 재질 함수
random.seed(9)
TW,TD,TH=2.2,.90,1.0
root=bpy.data.objects.new('Prep_Station',None); col.objects.link(root)
B=lambda n,s,l,m,b=.014,r=None: wbox(n,s,l,m,b,r,root)
IRON=tex('IronBand',(.10,.09,.085),(.06,.055,.05),(.22,.20,.18),.55,.15,.02,.4,.4,9)
# --- 얼음 궤짝 몸통: 가로 판자, 네 귀퉁이 기둥, 쇠띠 두 줄
CH=TH-.06
for sx in(-1,1):
    for sy in(-1,1): B('ChestPost',(.10,.10,CH),(sx*(TW/2-.05),sy*(TD/2-.05),CH/2),W1,.016)
nr=6; rh=(CH-.06)/nr
for r in range(nr):
    z=.06+rh*(r+.5)
    B('BackBoard',(TW-.10,.04,rh-.006),(0,TD/2-.04,z),random.choice((W1,W2)),.008)
    for sx in(-1,1): B('SideBoard',(.04,TD-.10,rh-.006),(sx*(TW/2-.04),0,z),random.choice((W1,W2)),.008)
B('Plinth',(TW+.02,TD+.02,.06),(0,0,.03),W1,.015)
for z in(.22,CH-.16):
    B('Band',(TW+.012,.012,.05),(0,TD/2+.002,z),IRON,.004); B('Band',(TW+.012,.012,.05),(0,-TD/2-.002,z),IRON,.004)
    for sx in(-1,1): B('Band',(.012,TD+.012,.05),(sx*(TW/2+.002),0,z),IRON,.004)
# 앞(사람 쪽) 문 두 짝: 세로 판자 + 쇠 경첩 + 손잡이. 가운데 기둥
B('MidPost',(.08,.05,CH-.06),(0,-TD/2+.025,.06+(CH-.06)/2),W1,.012)
DW=(TW-.28)/2
for sx in(-1,1):
    cx=sx*(.04+DW/2+.01); k=4; pw=DW/k
    for i in range(k): B('DoorPlank',(pw-.006,.045,CH-.12),(cx-DW/2+pw*(i+.5),-TD/2+.005,.06+(CH-.06)/2),random.choice((W1,W2)),.008)
    B('DoorBrace',(DW-.02,.02,.08),(cx,-TD/2-.025,.06+(CH-.06)*.75),W1,.008)
    B('DoorBrace',(DW-.02,.02,.08),(cx,-TD/2-.025,.06+(CH-.06)*.25),W1,.008)
    for z in(.06+(CH-.06)*.25,.06+(CH-.06)*.75): B('Hinge',(.16,.016,.045),(cx+sx*(DW/2-.08),-TD/2-.032,z),IRON,.005)
    lathe('DoorPull',[(.0,0),(.016,0),(.018,.012),(.012,.03),(.020,.045),(.0,.05)],(cx-sx*(DW/2-.07),-TD/2-.035,.06+(CH-.06)*.5),IRON,root,12,rot=(math.pi/2,0,0))
# --- 작업대 윗면(궤짝보다 조금 넓음)
n=6; pw=(TD+.06)/n
for k in range(n): B('TopPlank',(TW+.06,pw-.006,.06),(0,-(TD+.06)/2+pw*(k+.5),TH-.03),random.choice((W1,W2)),.010)
# --- 왼쪽 도구 격자(포장대와 같음): 45도
KEYS3=[["Q","W","E"],["A","S","D"],["Z","X","C"]]
GD=.10; GDEPTH=.085; gx0=-TW/2+.12; GW=3*PX+.06
HALF=1.5*PV+.03; GDP=2*HALF; ANG=math.radians(45); FY=-.36
slope=bpy.data.objects.new('Prep_Slope',None); col.objects.link(slope); slope.parent=root; slope.location=(gx0+.03,FY,TH); slope.rotation_euler=(ANG,0,0)
grid=bpy.data.objects.new('Prep_Grid',None); col.objects.link(grid); grid.parent=slope; grid.location=(0,HALF,0)
G=lambda n,s,l,m,b=.01: wbox(n,s,l,m,b,None,grid)
G('GridBase',(GW,3*PV+.06,.025),(GW/2-.03,0,.0125),W2,.008)
for sy in(-1,1): G('GridRim',(GW,.03,GD),(GW/2-.03,sy*(1.5*PV+.015),GD/2),W1,.008)
for x in(-.03,GW-.03): G('GridRim',(.03,3*PV+.06,GD),(x,0,GD/2),W1,.008)
BY,BZ=FY+GDP*math.cos(ANG),TH+GDP*math.sin(ANG)
for x in(-.03,GW-.03): prism('SlopeSide',[(FY,TH),(BY,TH),(BY,BZ)],gx0+.03+x,.03,W2,root)
B('SlopeBack',(GW,.03,BZ-TH),(gx0+.03+GW/2-.03,BY+.015,(TH+BZ)/2),W2,.008)
bins={}
for r,row in enumerate(KEYS3):
    y=(1-r)*PV
    for k,key in enumerate(row):
        e=bpy.data.objects.new(f'Bin_prep_{key}',None); col.objects.link(e); e.parent=grid; e.location=((k+.5)*PX,y,GD); e.empty_display_size=.03; bins[key]=e
        w,h,d,t=(PX-.010)/2,(PV-.030)/2,GD-.02,.013; i1,i2=w-t,h-t; fl=-GDEPTH
        q=lambda X_,Y_,z:[(-X_,-Y_,z),(X_,-Y_,z),(X_,Y_,z),(-X_,Y_,z)]
        vs=q(w,h,-d)+q(w,h,0)+q(i1,i2,0)+q(i1*.95,i2*.95,fl); fs=[(3,2,1,0),(12,13,14,15)]
        for c in(0,4,8): fs+=[(c+j,c+(j+1)%4,c+4+(j+1)%4,c+4+j) for j in range(4)]
        meshobj('Tray',vs,fs,WT,e,True,.005,(2*w,2*h,2*d),(.12,1.,1.))
F=-GDEPTH
# --- 도구 (칸 안, 바닥 F 기준)
WATER=mat('Water',(.35,.62,.80),.1); STEEL=tex('Steel',(.55,.56,.58),(.40,.41,.43),(.75,.76,.78),.35,.08,.02,.2,.8,10)
COPPER=tex('Copper',(.72,.36,.18),(.55,.25,.12),(.88,.52,.30),.4,.1,.02,.25,.7,10)
MAYO=food('MayoJar',(.96,.89,.70),(.92,.83,.62),.3); CLAYJ=tex('ClayJar',(.80,.74,.62),(.68,.60,.48),(.90,.86,.76),.7,.12,.01,.25,0,12)
def basin(p):     # Q 씻기: 나무 물 대야
    lathe('Basin',[(.0,0),(.060,0),(.078,.010),(.088,.055),(.082,.058),(.074,.012),(.0,.012)],(0,0,F),W1,p,22,flat=True)
    lathe('BasinWater',[(0,.040),(.080,.040),(.080,.041),(0,.041)],(0,0,F),WATER,p,22)
def pot(p):       # W 삶기: 구리 냄비 + 손잡이
    lathe('Pot',[(.0,0),(.060,0),(.070,.010),(.072,.070),(.076,.074),(.068,.074),(.066,.012),(.0,.012)],(0,0,F),COPPER,p,22,flat=True)
    lathe('PotWater',[(0,.060),(.066,.060),(.066,.061),(0,.061)],(0,0,F),WATER,p,22)
    for s in(-1,1): wbox('PotEar',(.03,.016,.012),(s*.085,0,F+.062),COPPER,.004,None,p)
def pan(p):       # E 굽기: 무쇠 팬, 자루는 칸 밖으로 살짝
    lathe('Pan',[(.0,0),(.062,0),(.072,.006),(.078,.030),(.072,.031),(.066,.008),(.0,.008)],(0,-.01,F),IRON,p,24,flat=True)
    lathe('PanBottom',[(0,.004),(.068,.004),(.068,.010),(0,.010)],(0,-.01,F),IRON,p,24)
    wbox('PanHandle',(.022,.10,.014),(0,.09,F+.03),W1,.005,(-.25,0,0),p)
def paring(p):    # A 벗기기: 작은 과도
    wbox('ParingHandle',(.026,.08,.022),(0,.05,F+.02),W1,.006,None,p); wbox('ParingBlade',(.028,.09,.005),(0,-.03,F+.02),STEEL,.002,None,p)
def knife(p):     # S 칼: 작은 도마 위 식칼
    wbox('MiniBoard',(.15,.17,.02),(0,0,F+.01),WB,.006,None,p)
    wbox('KnifeHandle',(.026,.075,.022),(.02,.055,F+.035),W1,.007,(0,0,.3),p); wbox('KnifeBlade',(.045,.11,.005),(-.005,-.035,F+.03),STEEL,.002,(0,0,.3),p)
def sieve(p):     # D 물기 빼기: 체(쇠 그물 그릇)
    lathe('Sieve',[(.0,.004),(.035,0),(.065,.025),(.078,.050),(.084,.052)],(0,0,F),STEEL,p,22,flat=True)
    lathe('SieveMesh',[(0,.006),(.070,.030),(.070,.031),(0,.007)],(0,0,F),STEEL,p,22)
    wbox('SieveHandle',(.016,.06,.01),(0,.10,F+.05),W1,.004,None,p)
def mayojar(p):   # Z 마요: 흙 단지 + 나무 숟가락
    lathe('Jar',[(.0,0),(.045,0),(.060,.035),(.055,.075),(.045,.085),(.048,.092),(.040,.092),(.0,.092)],(0,0,F),CLAYJ,p,20)
    lathe('JarMayo',[(0,.088),(.040,.088),(.03,.096),(0,.10)],(0,0,F),MAYO,p,20)
    wbox('Spoon',(.012,.012,.12),(.015,0,F+.12),W1,.004,(.3,.2,0),p)
def spatula(p):   # X 젓기: 나무 주걱
    wbox('SpatulaHandle',(.022,.15,.016),(0,.03,F+.015),WB,.006,None,p); wbox('SpatulaHead',(.065,.075,.012),(0,-.075,F+.012),WB,.006,None,p)
TOOLS=dict(Q=basin,W=pot,E=pan,A=paring,S=knife,D=sieve,Z=mayojar,X=spatula)
for key,e in bins.items():
    if key in TOOLS: TOOLS[key](e)
    else:
        w,h=(PX-.010)/2,(PV-.030)/2
        ld=bpy.data.objects.new(f'Lid_prep_{key}',None); col.objects.link(ld); ld.parent=e; ld.empty_display_size=.03
        wbox('Lid',(2*w-.003,2*h-.003,.024),(0,0,.007),WL,.009,None,ld)
        lathe('LidKnob',[(.011,.015),(.010,.024),(.019,.031),(.021,.038),(.017,.045),(.006,.048)],(0,0,0),W1,ld,14)
# --- 오른쪽: 재료가 손질되는 큰 도마(비어 있음)
for i in range(3): B('Board',(.90,.17,.05),(.45,-.17+.175*i,TH+.025),WB,.012)
result={'bins':sorted(bins)}
