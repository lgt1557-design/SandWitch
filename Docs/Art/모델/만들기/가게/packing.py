# 포장대 (사용자 결정 2026-12-19): 일반 나무 탁자(사람이 서는 앞만 열고 뒤·양옆은 판자로 막음). 왼쪽에 키 칸 수에 맞는 나무 격자(조리대 칸과 같은 크기·키보드 엇갈림),
# 오른쪽은 포장이 실시간으로 바뀌는 모습을 보여 줄 빈 공간. 사이드 5개: Q 감자튀김, W 사과 사이다, E 쿠키, A 칩, S 수프.
# 남는 칸(D Z X C)은 조리대처럼 뚜껑으로 덮는다. Blender MCP에서 exec로 실행(새 빈 파일에서 시작).
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
bpy.ops.wm.read_homefile(use_empty=True)
sc=bpy.context.scene; col=sc.collection; random.seed(5)
# 조리대·화덕과 같은 재질 함수(oven.py의 tex + counter.py의 나뭇결)
o_src=open(HERE+'/oven.py',encoding='utf-8').read(); o_src=o_src[o_src.index('def mat('):o_src.index('# --- sizes')]
o_src=o_src.replace("    def noise(sc,det):\n        o=nd('ShaderNodeTexNoise'); o.inputs['Scale']","    P=add.outputs[0]\n    if n.startswith('Wood'):\n        ga=nd('ShaderNodeAttribute',attribute_type='OBJECT',attribute_name='gs'); gm=nd('ShaderNodeVectorMath',operation='MULTIPLY'); L.new(P,gm.inputs[0]); L.new(ga.outputs['Vector'],gm.inputs[1]); P=gm.outputs[0]\n    def noise(sc,det):\n        o=nd('ShaderNodeTexNoise'); o.inputs['Distortion'].default_value=.6 if n.startswith('Wood') else 0; o.inputs['Scale']",1).replace("L.new(add.outputs[0],o.inputs['Vector']); return o.outputs[0]","L.new(P,o.inputs['Vector']); return o.outputs[0]",1)
exec(o_src)
c_src=open(HERE+'/counter.py',encoding='utf-8').read(); exec(c_src[c_src.index('W1=tex('):c_src.index('# --- ingredients')])
INSIDE=mat("Inside",(.06,.025,.012),.95)
PX,PV=.2225,.232   # 조리대 칸 크기(counter.py와 같음)
# --- 탁자: 너비 2.2, 깊이 0.9, 윗면 높이 1.0
TW,TD,TH=2.2,.90,1.0
root=bpy.data.objects.new('Packing_Table',None); col.objects.link(root)
B=lambda n,s,l,m,b=.014,r=None: wbox(n,s,l,m,b,r,root)
n=6; pw=TD/n
for k in range(n): B('TopPlank',(TW,pw-.006,.055),(0,-TD/2+pw*(k+.5),TH-.0275),random.choice((W1,W2)),.010)
for sx in(-1,1):
    for sy in(-1,1): B('Leg',(.09,.09,TH-.055),(sx*(TW/2-.10),sy*(TD/2-.10),(TH-.055)/2),W1,.014)
    B('Apron',(.05,TD-.22,.11),(sx*(TW/2-.10),0,TH-.11),W2,.01)
    B('Stretcher',(.05,TD-.22,.06),(sx*(TW/2-.10),0,.16),W2,.01)
for sy in(-1,1): B('Apron',(TW-.22,.05,.11),(0,sy*(TD/2-.10),TH-.11),W2,.01)
B('Shelf',(TW-.26,TD-.26,.03),(0,0,.17),W1,.01)
# 사람이 서는 앞(-y)만 열고 뒤·양옆은 세로 판자로 막음(조리대 뒤판과 같은 방식)
PH=TH-.055-.04; PZ=.04+PH/2
nb=10; bw=(TW-.20)/nb
for k in range(nb): B('BackPlank',(bw-.006,.03,PH),(-TW/2+.10+bw*(k+.5),TD/2-.10+.03,PZ),random.choice((W1,W2)),.008)
for sx in(-1,1):
    ns=4; sw=(TD-.20)/ns
    for k in range(ns): B('SidePlank',(.03,sw-.006,PH),(sx*(TW/2-.10+.03),-TD/2+.10+sw*(k+.5),PZ),random.choice((W1,W2)),.008)
# --- 왼쪽 격자: 조리대 칸 크기(PX×PV), 3×3 (QWE/ASD/ZXC), 조리대처럼 45도로 기울임(사용자)
KEYS3=[["Q","W","E"],["A","S","D"],["Z","X","C"]]; OFF3=(0,0,0)   # 반듯한 3×3(엇갈림의 메움 조각이 빈 칸처럼 보여서 뺌)
GD=.10; GDEPTH=.085            # 격자 높이, 칸 깊이
gx0=-TW/2+.12; GW=3*PX+.06
grid=bpy.data.objects.new('Packing_Grid',None); col.objects.link(grid); grid.parent=root
G=lambda n,s,l,m,b=.01: wbox(n,s,l,m,b,None,grid)
gy0=-1.5*PV
G('GridBase',(GW,3*PV+.06,.025),(GW/2-.03,0,.0125),W2,.008)
for sy in(-1,1): G('GridRim',(GW,.03,GD),(GW/2-.03,sy*(1.5*PV+.015),GD/2),W1,.008)
for x in(-.03,GW-.03): G('GridRim',(.03,3*PV+.06,GD),(x,0,GD/2),W1,.008)
bins={}
SIDES={}
for r,row in enumerate(KEYS3):
    y=(1-r)*PV; a=OFF3[r]*PX
    if a>0: G('GridFill',(a-.004,PV-.02,GD-.02),(a/2-.012,y,(GD-.02)/2),W2,.006)
    rest=0
    if rest>.01: G('GridFill',(rest-.004,PV-.02,GD-.02),(a+3*PX+rest/2-.012,y,(GD-.02)/2),W2,.006)
    for k,key in enumerate(row):
        e=bpy.data.objects.new(f'Bin_pack_{key}',None); col.objects.link(e); e.parent=grid; e.location=(a+(k+.5)*PX-.03+.03,y,GD); e.empty_display_size=.03; bins[key]=e
        w,h,d,t=(PX-.010)/2,(PV-.030)/2,GD-.02,.013; i1,i2=w-t,h-t; fl=-GDEPTH
        q=lambda X_,Y_,z:[(-X_,-Y_,z),(X_,-Y_,z),(X_,Y_,z),(-X_,Y_,z)]
        vs=q(w,h,-d)+q(w,h,0)+q(i1,i2,0)+q(i1*.95,i2*.95,fl); fs=[(3,2,1,0),(12,13,14,15)]
        for c in(0,4,8): fs+=[(c+j,c+(j+1)%4,c+4+(j+1)%4,c+4+j) for j in range(4)]
        meshobj('Tray',vs,fs,WT,e,True,.005,(2*w,2*h,2*d),(.12,1.,1.))
# 조리대처럼 45도로 세움: 앞(-y, 사람 쪽) 아래 모서리를 축으로 뒤를 들어 올림. 아래에 삼각 받침과 뒤판
HALF=1.5*PV+.03; GDP=2*HALF; ANG=math.radians(45); FY=-.36
slope=bpy.data.objects.new('Packing_Slope',None); col.objects.link(slope); slope.parent=root
slope.location=(gx0+.03,FY,TH); slope.rotation_euler=(ANG,0,0)
grid.parent=slope; grid.location=(0,HALF,0)
BY,BZ=FY+GDP*math.cos(ANG),TH+GDP*math.sin(ANG)
for x in(-.03,GW-.03):
    prism('SlopeSide',[(FY,TH),(BY,TH),(BY,BZ)],gx0+.03+x,.03,W2,root)
B('SlopeBack',(GW,.03,BZ-TH),(gx0+.03+GW/2-.03,BY+.015,(TH+BZ)/2),W2,.008)
F=-GDEPTH
# --- 사이드 (칸 안, 바닥 F 기준)
PAPER=food('Paper',(.93,.86,.70),(.86,.77,.58),.8); FRY=food('Fry',(.98,.74,.25),(.90,.60,.15),.5)
GLASS=mat('CiderGlass',(.30,.48,.16),.18); CIDER=mat('CiderInside',(.85,.55,.10),.2); CORK=food('Cork',(.70,.50,.30),(.58,.40,.22),.9)
COOK=food('Cookie',(.80,.52,.22),(.68,.40,.15),.7); CHOC=food('Choc',(.20,.09,.04),(.14,.06,.03),.5)
CHIP=food('Chip',(.99,.80,.36),(.93,.68,.24),.5)
CLAY=tex('Clay',(.55,.30,.15),(.42,.21,.10),(.68,.42,.22),.8,.15,.01,.3,0,12); SOUP=food('Soup',(.92,.45,.12),(.82,.35,.08),.3)
def fries(p):
    lathe('FryCone',[(.020,0),(.024,.004),(.062,.150),(.066,.158)],(0,0,F),PAPER,p,16,flat=True)
    for i in range(16):
        a=random.uniform(0,6.28); rr=random.uniform(0,.04)
        wbox('FryStick',(.011,.011,random.uniform(.09,.13)),(math.cos(a)*rr,math.sin(a)*rr,F+.12),FRY,.003,(random.uniform(-.25,.25),random.uniform(-.25,.25),random.uniform(0,3)),p)
def cider(p):
    for i,(x,y) in enumerate(((-.045,.035),(.045,.035),(0,-.045))):
        prof=[(.0,0),(.030,0),(.032,.008),(.032,.095),(.026,.118),(.013,.135),(.012,.160),(.014,.165)]
        lathe('CiderBottle',prof,(x,y,F),GLASS,p,16)
        lathe('CiderCork',[(.010,.160),(.012,.162),(.012,.185),(.008,.188)],(x,y,F),CORK,p,10)
def cookies(p):
    for sx,k in((-.045,5),(.045,4)):
        for i in range(k):
            o=lathe('Cookie',[(0,0),(.040,0),(.044,.006),(.042,.013),(.03,.016),(0,.016)],(sx+random.uniform(-.004,.004),random.uniform(-.01,.01),F+i*.0155),COOK,p,18,rot=(random.uniform(-.06,.06),0,random.uniform(0,6)))
            if i==k-1:
                for j in range(6):
                    a=random.uniform(0,6.28); rr=random.uniform(0,.03)
                    wbox('ChocBit',(.008,.008,.006),(sx+math.cos(a)*rr,math.sin(a)*rr,F+i*.0155+.016),CHOC,.002,None,p)
def chips(p):
    lathe('ChipTray',[(.0,0),(.080,0),(.085,.004),(.088,.030),(.084,.032)],(0,0,F),PAPER,p,20)
    for i in range(30):
        a=random.uniform(0,6.28); rr=.065*math.sqrt(random.random()); z=F+.02+.035*(1-(rr/.065)**2)*random.uniform(.6,1)
        lathe('Chip',[(0,.004),(.020,0),(.023,.002),(0,.006)],(math.cos(a)*rr,math.sin(a)*rr,z),CHIP,p,10,sx=1,sy=.8,rot=(random.uniform(-.8,.8),random.uniform(-.8,.8),random.uniform(0,6)))
def soup(p):
    lathe('SoupPot',[(.0,.0),(.055,0),(.075,.020),(.082,.060),(.076,.100),(.080,.106),(.070,.110),(.068,.098)],(0,0,F),CLAY,p,22,flat=True)   # 위가 열려 국물이 보임
    lathe('SoupTop',[(0,.093),(.070,.093),(.070,.094),(0,.094)],(0,0,F),SOUP,p,22)
    wbox('Ladle',(.014,.014,.20),(.03,.02,F+.16),W1,.004,(.35,-.25,0),p)
FILLS=dict(Q=fries,W=cider,E=cookies,A=chips,S=soup)
for key,e in bins.items():
    if key in FILLS: FILLS[key](e)
    else:   # 아직 안 쓰는 칸: 조리대와 같은 나무 뚜껑
        w,h=(PX-.010)/2,(PV-.030)/2
        ld=bpy.data.objects.new(f'Lid_pack_{key}',None); col.objects.link(ld); ld.parent=e; ld.empty_display_size=.03
        wbox('Lid',(2*w-.003,2*h-.003,.024),(0,0,.007),WL,.009,None,ld)
        lathe('LidKnob',[(.011,.015),(.010,.024),(.019,.031),(.021,.038),(.017,.045),(.006,.048)],(0,0,0),W1,ld,14)
result={'bins':sorted(bins)}
