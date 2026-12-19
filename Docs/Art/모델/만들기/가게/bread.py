# 빵 선반 (사용자 결정 2026-12-19: 기울인 바구니 선반 → 아래 칸 없는 3단 계단 선반).
# 앞이 막힌 계단식 나무 선반 3단, 단마다 사람 쪽으로 15도 기울인 긴 고리버들 바구니.
# 아래 단 White, 가운데 Wheat, 위 단 White·Wheat 섞음.
# 바게트(사용자 결정): 게임 샌드위치에 쓰는 바게트를 통째로(흰 빵, 귀리 붙은 통밀). VARCO 대신 일관성을 위해.
# Blender MCP에서 exec(새 빈 파일에서 시작).
import bpy, math, random, os
from mathutils import Vector, Matrix
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])
random.seed(33)
root=bpy.data.objects.new('Bread_Shelf',None); col.objects.link(root)
B=lambda n,s,l,m,b=.012,r=None,p=root: wbox(n,s,l,m,b,r,p)
WICK=tex('Wicker',(.80,.62,.36),(.60,.42,.22),(.92,.78,.50),.9,.35,.01,.6,0,40)
CLOTH=food('Cloth',(.93,.90,.82),(.85,.80,.70),.9)
# 겉껍질: 위쪽(진한 굽은 색)과 아래쪽(옅은 색)을 다른 재질로, 칼집 속은 밝은 속살 색
# 게임 바게트(Unity에 들어간 샌드위치 빵, baguette.py)를 그대로: 위·아래 반쪽을 맞붙인 통 바게트. 흰 빵 / 귀리 붙은 통밀
_b=open(HERE+r"\baguette.py",encoding="utf-8").read(); _b=_b[_b.index("L,HW,TH,BH="):_b.index("HAM_T=roast")]
blob=lambda n,s,loc,m,p,sub=2: wbox(n,(2*s[0],2*s[1],2*s[2]),loc,m,.001,None,p)   # 귀리 조각(빈 파일에서 bpy.ops를 피함)
exec(_b)
W=1.46; DEP=.40                     # 단 하나 깊이
TIERS=[(-DEP,.42),(0,.72),(DEP,1.02)]   # (앞뒤 가운데, 높이)
D=3*DEP+.04
# --- 선반 몸통: 옆판 계단 모양, 앞은 단마다 판자로 막음(아래 칸 없음)
prof=[(-D/2,0),(D/2,0),(D/2,1.02),(DEP/2,1.02),(DEP/2,.72),(-DEP/2,.72),(-DEP/2,.42),(-D/2,.42)]
for sx in(-1,1): prism('BreadSide',prof,sx*(W/2-.02),.04,W2,root)
def panel(n,y,z0,z1):   # 가로 판자로 채운 앞판
    k=max(1,round((z1-z0)/.10)); hh=(z1-z0)/k
    for i in range(k): B(n,(W-.04,.03,hh-.005),(0,y,z0+hh*(i+.5)),random.choice((W1,W2)),.006)
panel('FrontPanel',-D/2+.015,0,.42-.03); panel('Riser1',-DEP/2+.015,.42,.72-.03); panel('Riser2',DEP/2+.015,.72,1.02-.03)
B('Back',(W-.04,.03,1.0),(0,D/2-.015,.50),W1,.008)
B('Kick',(W+.02,.05,.07),(0,-D/2+.02,.035),W1,.01)
for y,z in TIERS: B('Step',(W-.02,DEP+.03,.03),(0,y,z-.015),W1,.008)
# --- 기울인 바구니: 앞이 낮게 15도
def basket(n,y,z,w=W-.12,d=DEP-.03,h=.09):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.parent=root; e.location=(0,y,z+.02); e.rotation_euler=(math.radians(15),0,0)
    wbox('BasketFloor',(w,d,.02),(0,0,.01),WICK,.006,None,e)
    for sy,hh in((-1,h*.6),(1,h*1.3)): wbox('BasketWall',(w,.025,hh),(0,sy*(d/2-.0125),hh/2),WICK,.008,None,e)
    for sx in(-1,1): wbox('BasketEnd',(.025,d,h*1.3),(sx*(w/2-.0125),0,h*.65),WICK,.008,None,e)
    wbox('BasketRim',(w+.01,.035,.02),(0,-d/2+.0125,h*.6),WICK,.008,None,e)
    for k in range(11): wbox('Weave',(.012,d+.004,h*.55),(-w/2+w*(k+.5)/11,0,h*.3),WICK,.004,None,e)
    wbox('Liner',(w-.06,d*.9,.01),(0,0,.025),CLOTH,.004,None,e)
    return e
# --- 통 바게트 (길이 0.62, 폭 0.18, 높이 0.134: 게임 샌드위치 빵과 같은 크기)
def loaf(n,p,x,y,z,kind,rot=0):
    use_bread(kind.lower()); e=bpy.data.objects.new(n,None); col.objects.link(e); e.parent=p; e.location=(x,y,z+BH); e.rotation_euler=(0,0,rot)
    t_=half('LoafTop',True,e,[CRUST,CRUMB]); b_=half('LoafBottom',False,e,[CRUST,CRUMB])
    if kind=='Wheat': oats(t_)
    return e
seed=1
for (y,z),kinds in zip(TIERS,(('White',),('Wheat',),('White','Wheat'))):
    bk=basket('Basket_'+'_'.join(kinds),y,z)
    for lay,spots in enumerate((((-.30,-.085),(.30,-.085),(-.30,.085),(.30,.085)),((0,0),))):
        for (x,yy) in spots:
            seed+=1; loaf('Baguette',bk,x+random.uniform(-.02,.02),yy,.03+lay*.10,kinds[seed%len(kinds)],rot=random.uniform(-.05,.05)+(math.pi if seed%2 else 0))
# 단마다 작은 나무 이름표
for (y,z),tag in zip(TIERS,('White','Wheat','Mix')):
    B('Tag_'+tag,(.16,.012,.06),(.48,y-DEP/2-.008,z-.06),WB,.004)
result={'ok':True}
