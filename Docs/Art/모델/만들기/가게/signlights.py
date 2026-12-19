# 간판·조명 (사용자 선택 2026-12-19). 가게 이름은 Sandwich(가문 이름, 사용자 결정): 메인 간판은 글자, 사이드 간판은 샌드위치 그림.
# 간판 A: 쇠 까치발에 매단 나무 판 + 부조 바게트, 간판 B: 바게트 모양으로 오린 판.
# 조명: 벽 랜턴(쇠틀 + 유리 + 초), 천장 촛대(나무 바퀴 + 쇠사슬 + 초 6개). 켜짐·꺼짐 두 상태(밤 진입 "매장 불을 끔").
# Blender MCP에서 exec(새 빈 파일에서 시작).
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])
_b=open(HERE+r"\baguette.py",encoding="utf-8").read(); _b=_b[_b.index("L,HW,TH,BH="):_b.index("HAM_T=roast")]
blob=lambda n,s,loc,m,p,sub=2: wbox(n,(2*s[0],2*s[1],2*s[2]),loc,m,.001,None,p)
exec(_b)
random.seed(51)
IRON=tex('IronBand',(.10,.09,.085),(.06,.055,.05),(.22,.20,.18),.55,.15,.02,.4,.4,9)
PAINT=food('SignRed',(.62,.12,.08),(.48,.08,.05),.7); CREAM=food('SignCream',(.93,.85,.66),(.85,.76,.56),.7)
WAX=food('Wax',(.96,.92,.80),(.90,.84,.70),.5); WICK=mat('Wick',(.05,.04,.03),.9)
FLAME=mat('Flame',(1,.70,.25),.5,30,(1,.62,.18)); GLASS=mat('LanternGlass',(.30,.28,.22),.15)   # 꺼진 유리는 어둡게
GLASS_ON=mat('LanternGlassOn',(1,.75,.40),.1,.9,(1,.58,.22))
def grp(n,loc,p=None,rot=(0,0,0)):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.location=loc; e.rotation_euler=rot
    if p: e.parent=p
    return e
def ring(n,R,r,loc,m,p,rot=None,seg=16):
    prof=[(R+math.cos(a*math.pi/4)*r,math.sin(a*math.pi/4)*r) for a in range(9)]
    return lathe(n,prof,loc,m,p,seg,flat=True,rot=rot)
def bracket(p):   # 벽에 박는 쇠 까치발: 가로 막대 + 비스듬한 버팀 + 끝 소용돌이
    wbox('WallPlate',(.06,.02,.30),(0,0,0),IRON,.004,None,p)
    wbox('Arm',(.022,.80,.022),(0,-.40,.10),IRON,.004,None,p)
    wbox('Brace',(.018,.42,.018),(0,-.20,-.04),IRON,.004,(math.radians(-38),0,0),p)
    ring('Scroll',.05,.009,(0,-.82,.06),IRON,p,(0,math.pi/2,0))
    for y in(-.20,-.68): ring('Hook',.018,.005,(0,y,.075),IRON,p,(0,math.pi/2,0),10)
def chain(p,x0,y,z0,z1):
    n=max(2,int((z0-z1)/.028))   # 세로로 긴 고리가 서로 걸리게(번갈아 90도)
    for i in range(n):
        o=ring('ChainLink',.010,.0032,(x0,y,z0-i*(z0-z1)/n),IRON,p,(math.pi/2,0,(math.pi/2 if i%2 else 0)),8); o.scale=(1,1.7,1)
# --- 간판 A: 매달린 판(0.70×0.45) + 붉은 테두리 + 크림 바탕 + 부조 통 바게트
def sign_a(loc):
    e=grp('Sign_A',loc); bracket(e)   # 판은 벽에 수직(길에서 옆으로 보임)
    for y in(-.20,-.68): chain(e,0,y,.07,-.10)
    b=grp('SignBoard',(0,-.44,-.36),e)
    wbox('Board',(.045,.70,.45),(0,0,0),W2,.02,None,b)
    for s in(-1,1):
        wbox('Frame',(.05,.72,.035),(0,0,s*.21),PAINT,.008,None,b); wbox('Frame',(.05,.035,.45),(0,s*.34,0),PAINT,.008,None,b)
    for s in(-1,1): wbox('Field',(.004,.64,.38),(s*.024,0,0),CREAM,.002,None,b)
    for s in(-1,1):   # 양면에 작은 통 바게트(게임 빵 그대로, 0.75배)
        g=grp('SignLoaf',(s*.03,0,-.01),b,(s*math.pi/2,0,math.pi/2)); g.scale=(.75,.75,.75); use_bread('white')   # 빵 길이는 판 가로, 껍질은 바깥
        half('LoafTop',True,g,[CRUST,CRUMB]); hb=half('LoafBottom',False,g,[CRUST,CRUMB])
    return e
# --- 사이드 간판(사용자 결정, 시안 B 모양): 바게트 모양으로 오린 판에 샌드위치 그림
BUN=food('SignBun',(.86,.52,.18),(.72,.38,.10),.6); LETP=food('SignLettuce',(.36,.68,.12),(.24,.52,.08),.6); TOMP=food('SignTomato',(.86,.18,.10),None,.5)
CHEP=food('SignCheese',(1,.70,.12),None,.5); HAMP=food('SignHam',(.95,.50,.52),None,.5)
def sign_b(loc):
    e=grp('Sign_B',loc); bracket(e)
    for y in(-.20,-.68): chain(e,0,y,.07,-.14)
    b=grp('SignBoard',(0,-.44,-.30),e,(math.pi/2,0,math.pi/2))
    L_,R_=.80,.17; pts=[]
    for k in range(24):
        u=-1+2*k/23; r=R_*max(.15,1-abs(u)**3)**.5; pts.append((u*L_/2,r))
    out=pts+[(x,-y) for x,y in reversed(pts)]; q=len(out)
    for m,th,z in((W2,.05,0),):
        vs=[(x,y,z-th/2) for x,y in out]+[(x,y,z+th/2) for x,y in out]
        fs=[tuple(range(q))[::-1],tuple(range(q,2*q))]+[(a,(a+1)%q,q+(a+1)%q,q+a) for a in range(q)]
        meshobj('BaguetteBoard',vs,fs,m,b,True,.01,(L_,2*R_,th),(.12,1.,1.))
    # 양면에 샌드위치 옆모습(사용자): 아래 빵 → 양상추 → 토마토 → 치즈 → 햄 → 위 빵, 층은 빵 둘레를 따라 휨
    LAY=[(-.93,-.30,BUN,0),(-.30,-.10,LETP,1),(-.10,.03,TOMP,0),(.03,.15,CHEP,0),(.15,.30,HAMP,0),(.30,.93,BUN,0)]
    for s in(-1,1):
        for f0,f1,m,wave in LAY:
            us=[-.96+1.92*k/40 for k in range(41)]
            def rr(u): return R_*max(.15,1-abs(u)**3)**.5
            top=[(u*L_/2*.95,(f1+(.05*math.sin(u*40) if wave else 0))*rr(u)*.92) for u in us]
            bot=[(u*L_/2*.95,f0*rr(u)*.92) for u in reversed(us)]
            poly=top+bot; q2=len(poly); z=s*(.026+.0015*(LAY.index((f0,f1,m,wave))%2))
            vs=[(x,y,z) for x,y in poly]; meshobj('SandwichPaint',vs,[tuple(range(q2)) if s>0 else tuple(range(q2))[::-1]],m,b,False)
        for k in range(3): wbox('PaintCut',(.11,.014,.003),(-.20+.20*k,R_*.62,s*.029),CREAM,.002,(0,0,.5),b)
    return e
# --- 메인 간판(사용자 결정): 가게 이름 "Sandwich"(가문 이름). 벽에 붙인 긴 나무판 + 붉은 테 + 크림색 돋을 글자(게임 UI 글꼴 Jua)
def main_sign(loc):
    e=grp('Sign_Main',loc); W_,H_=2.2,.55
    n=5; ph=H_/n
    for k in range(n): wbox('MainBoard',(W_,.04,ph-.006),(0,-.02,-H_/2+ph*(k+.5)),random.choice((W1,W2)),.008,None,e)
    for s in(-1,1):
        wbox('MainFrame',(W_+.08,.06,.06),(0,-.04,s*(H_/2+.01)),PAINT,.012,None,e); wbox('MainFrame',(.06,.06,H_+.08),(s*(W_/2+.01),-.04,0),PAINT,.012,None,e)
        lathe('Rivet',[(0,0),(.018,0),(.014,.012),(0,.016)],(s*(W_/2+.01),-.07,0),IRON,e,10,rot=(math.pi/2,0,0))
    cu=bpy.data.curves.new('SignText','FONT'); cu.body='Sandwich'; cu.font=bpy.data.fonts.load(r"C:\SandWitch\SandWitch_Unity\Assets\_Project\Art\Fonts\Jua-Regular.ttf")
    cu.size=.40; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.extrude=.012; cu.bevel_depth=.004; cu.bevel_resolution=2
    to=bpy.data.objects.new('SignText',cu); col.objects.link(to); bpy.context.view_layer.update()
    me=bpy.data.meshes.new_from_object(to.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(to)
    o=bpy.data.objects.new('SignText',me); col.objects.link(o); o.data.materials.append(CREAM); o.parent=e; o.location=(0,-.055,-.01); o.rotation_euler=(math.pi/2,0,0)
    for s in(-1,1):   # 글자 양옆 작은 샌드위치 그림 대신 밀 이삭 두 줄
        for k in range(5): wbox('WheatGrain',(.035,.012,.018),(s*.88,-.05,-.10+k*.05),CREAM,.004,(0,s*.5,0),e)
        wbox('WheatStem',(.008,.01,.30),(s*.88,-.048,-.05),CREAM,.002,None,e)
    return e
# --- 벽 랜턴: 벽 쇠판 + 팔 + 사각 랜턴(쇠틀·유리·초)
def lantern(loc,on):
    e=grp('Lantern_'+('On' if on else 'Off'),loc)
    wbox('WallPlate',(.10,.02,.16),(0,0,0),IRON,.004,None,e); wbox('Arm',(.018,.20,.018),(0,-.10,.04),IRON,.004,None,e)
    ring('Hook',.015,.004,(0,-.20,.03),IRON,e,(0,math.pi/2,0),10)
    h=grp('LanternBody',(0,-.20,-.13),e); w,H=.13,.20
    for sx in(-1,1):
        for sy in(-1,1): wbox('Post',(.012,.012,H),(sx*w/2,sy*w/2,0),IRON,.003,None,h)
    wbox('Base',(w+.03,w+.03,.02),(0,0,-H/2),IRON,.004,None,h); wbox('Top',(w+.02,w+.02,.02),(0,0,H/2),IRON,.004,None,h)
    lathe('Roof',[(0,H/2+.08),(.025,H/2+.07),(w*.75,H/2+.01),(0,H/2+.01)],(0,0,0),IRON,h,4,rot=(0,0,math.pi/4))
    ring('TopRing',.02,.005,(0,0,H/2+.10),IRON,h,(math.pi/2,0,0),10)
    for k in range(4):
        a=k*math.pi/2; wbox('Pane',(w-.01,.003,H-.02),(math.sin(a)*w/2,-math.cos(a)*w/2,0),GLASS_ON if on else GLASS,.001,(0,0,a),h)
    candle(h,0,0,-H/2+.01,.10,on)
    if on: light_pt(h,(0,0,.0),25)
    return e
def candle(p,x,y,z,hh,on):
    lathe('Candle',[(0,0),(.018,0),(.018,hh*.9),(.016,hh),(0,hh)],(x,y,z),WAX,p,10)
    lathe('Drip',[(0,0),(.021,0),(.020,.01),(.0,.012)],(x,y,z+hh-.004),WAX,p,10)
    wbox('Wick',(.003,.003,.014),(x,y,z+hh+.007),WICK,.001,None,p)
    if on: lathe('Flame',[(0,0),(.012,.010),(.011,.032),(0,.055)],(x,y,z+hh+.008),FLAME,p,10)
def light_pt(p,loc,e):
    l=bpy.data.lights.new('CandleLight','POINT'); l.energy=e; l.color=(1,.66,.32); l.shadow_soft_size=.05
    o=bpy.data.objects.new('CandleLight',l); col.objects.link(o); o.parent=p; o.location=loc
# --- 천장 촛대: 나무 바퀴(지름 0.8) + 살 4개 + 초 6개 + 쇠사슬 셋
def chandelier(loc,on):
    e=grp('Chandelier_'+('On' if on else 'Off'),loc); R=.40
    ring('Wheel',R,.035,(0,0,0),W1,e,None,32); lathe('Hub',[(0,-.05),(.06,-.05),(.07,0),(.06,.05),(0,.05)],(0,0,0),W1,e,12)
    for k in range(4): wbox('Spoke',(2*R,.035,.035),(0,0,0),W1,.008,(0,0,k*math.pi/4),e)
    for k in range(6):
        a=k*math.pi/3; x,y=math.cos(a)*R,math.sin(a)*R
        lathe('Cup',[(0,0),(.03,0),(.035,.025),(.03,.025),(0,.012)],(x,y,.03),IRON,e,10,flat=True); candle(e,x,y,.035,.12,on)
    for k in range(3):
        a=k*2*math.pi/3+.3; chain(e,math.cos(a)*R*.95,math.sin(a)*R*.95,.75,.04)
    ring('TopRing',.04,.008,(0,0,.78),IRON,e,(math.pi/2,0,0),12); chain(e,0,0,1.10,.80)
    if on: light_pt(e,(0,0,.25),40)
    return e
# 배치(비교용): 간판 A·B, 벽 랜턴·천장 촛대 켜짐/꺼짐. 뒤에 벽판을 세워 벽에 붙은 모습
box('BackWall',(6.4,.10,3.0),(0,.06,1.5),mat('Plaster',(.86,.80,.70),.95),0)
main_sign((-1.7,0,2.35)); sign_b((-.15,0,2.3))   # 간판 A(네모 판)는 쓰지 않음(함수만 남김)
lantern((.75,0,1.8),True); lantern((1.30,0,1.8),False)
chandelier((2.0,-.9,1.6),True); chandelier((2.0,-2.6,1.6),False)
result={'ok':True}
