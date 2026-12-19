# 손님 탁자·의자 (사용자 결정 2026-12-19: 몇 명은 가게 안에서 먹고 감, 기획서 4.3).
# 시골 선술집풍 나무 가구: A 둥근 탁자 + 걸상 셋, B 긴 탁자(받침 다리) + 긴 의자 둘. 조리대와 같은 나무 재질.
# Blender MCP에서 exec(새 빈 파일에서 시작).
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])
random.seed(41)
IRON=tex('IronBand',(.10,.09,.085),(.06,.055,.05),(.22,.20,.18),.55,.15,.02,.4,.4,9)
def grp(n,loc,rz=0):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.location=loc; e.rotation_euler=(0,0,rz); return e
def disc_planks(n,R,z,t,p,k=5,m=None):   # 원판을 판자 k장으로(판자 끝이 원 둘레를 따라감)
    for i in range(k):
        y0=-R+2*R*i/k+.002; y1=-R+2*R*(i+1)/k-.002; ys=[y0+(y1-y0)*j/6 for j in range(7)]
        xr=[math.sqrt(max(R*R-y*y,0)) for y in ys]; rg=[(x,y) for x,y in zip(xr,ys)]+[(-x,y) for x,y in reversed(list(zip(xr,ys)))]
        q=len(rg); vs=[(x,y,z-t/2) for x,y in rg]+[(x,y,z+t/2) for x,y in rg]
        fs=[tuple(range(q))[::-1],tuple(range(q,2*q))]+[(a,(a+1)%q,q+(a+1)%q,q+a) for a in range(q)]
        meshobj(n,vs,fs,m or random.choice((W1,W2)),p,False,.006,(2*R,y1-y0,t),(.12,1.,1.))
def leg(n,p,x,y,h,w,tilt=(0,0),m=None):
    wbox(n,(w,w,h),(x,y,h/2),m or W1,.010,(tilt[0],tilt[1],0),p)
# --- A: 둥근 탁자(지름 0.9, 높이 0.75) + 다리 넷(살짝 벌어짐) + 가로대
def round_table(loc,rz=0):
    e=grp('Table_Round',loc,rz); R=.45; H=.75
    disc_planks('RoundTop',R,H-.025,.05,e)
    wbox('TopBatten',(.06,2*R*.8,.04),(-.18,0,H-.07),W1,.008,None,e); wbox('TopBatten',(.06,2*R*.8,.04),(.18,0,H-.07),W1,.008,None,e)
    for sx in(-1,1):
        for sy in(-1,1): leg('TableLeg',e,sx*.20,sy*.20,H-.09,.065,(-sy*.06,sx*.06))
    wbox('Stretcher',(.46,.04,.04),(0,0,.22),W2,.006,None,e); wbox('Stretcher',(.04,.46,.04),(0,0,.25),W2,.006,None,e)
    return e
def stool(loc,rz=0):   # 둥근 걸상(지름 0.34, 높이 0.46), 다리 셋
    e=grp('Stool',loc,rz); R=.17; H=.46
    disc_planks('StoolSeat',R,H-.02,.04,e,3)
    for k in range(3):
        a=2*math.pi*k/3; x,y=math.cos(a)*.10,math.sin(a)*.10
        wbox('StoolLeg',(.045,.045,H-.03),(x*1.15,y*1.15,(H-.03)/2),W1,.008,(-math.sin(a)*.12,math.cos(a)*.12,0),e)
    for k in range(3):
        a=2*math.pi*(k+.5)/3; wbox('StoolRung',(.025,.20,.025),(math.cos(a)*.065,math.sin(a)*.065,.16),W2,.004,(0,0,a),e)
    return e
# --- B: 긴 탁자(1.6×0.7, 높이 0.75), 양 끝 받침 다리(기둥 둘·발·윗받침) + 가운데 긴 가로대, 쇠못 머리
def long_table(loc,rz=0):
    e=grp('Table_Long',loc,rz); L,D,H=1.6,.70,.75
    n=4; pw=D/n
    for k in range(n): wbox('LongTop',(L,pw-.006,.05),(0,-D/2+pw*(k+.5),H-.025),random.choice((W1,W2)),.010,None,e)
    for sx in(-1,1):
        x=sx*(L/2-.22)
        for s in(-1,1): wbox('TrestlePost',(.08,.08,H-.11),(x,s*.16,.06+(H-.11)/2),W1,.012,None,e)   # 받침 기둥 둘
        wbox('Cleat',(.08,D-.08,.06),(x,0,H-.08),W1,.01,None,e); wbox('Foot',(.09,D-.12,.06),(x,0,.03),W1,.01,None,e)
        for y in(-.24,-.08,.08,.24): wbox('Nail',(.014,.014,.006),(x,y,H+.001),IRON,.002,None,e)
    for x in(-(L/2-.22),L/2-.22): wbox('TrestleRail',(.08,.40,.08),(x,0,.36),W1,.01,None,e)   # 받침 기둥 둘을 잇는 가로 받침
    wbox('LongStretcher',(L-.44+.16,.06,.07),(0,0,.36),W2,.01,None,e)   # 긴 가로대는 가로 받침을 뚫고 나와 나무못으로 고정
    for x in(-(L/2-.22),L/2-.22): lathe('Peg',[(0,0),(.014,0),(.014,.12),(0,.12)],(x+math.copysign(.065,x),0,.30),W1,e,8)   # 튀어나온 끝에 세로로 박은 나무못
    return e
def bench(loc,rz=0,L=1.5):   # 긴 의자(높이 0.45), 판자 두 장 + 비스듬한 다리
    e=grp('Bench',loc,rz); H=.45; D=.30
    for k in range(2): wbox('BenchTop',(L,D/2-.006,.045),(0,-D/4+D/2*k,H-.022),random.choice((W1,W2)),.008,None,e)
    for sx in(-1,1):
        for sy in(-1,1): wbox('BenchLeg',(.055,.055,H-.02),(sx*(L/2-.16),sy*.09,(H-.04)/2),W1,.008,None,e)   # 곧은 다리(사용자)
        wbox('BenchRail',(.05,D-.04,.04),(sx*(L/2-.16),0,H-.07),W2,.006,None,e)
    return e
# 배치: A 세트, B 세트 (나란히 비교용)
# 확정 B(사용자): 긴 탁자 + 긴 의자 둘 (A 둥근 탁자·걸상 함수는 남겨 둠)
long_table((0,0,0)); bench((0,-.66,0)); bench((0,.66,0))
result={'ok':True}
