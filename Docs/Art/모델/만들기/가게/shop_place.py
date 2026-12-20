# 매장 배치 2차 (2026-12-20). shop_building.py 다음에 exec(장면을 새로 만들지 않고 자리만 고침). 순서: shop_layout → shop_building → shop_place → shop_render
# 1) 사용자가 Blender에서 직접 고친 것을 숫자로 옮겨 둠(같은 결과를 다시 만들 수 있게):
#    - 주문대 3개로 늘려 오른쪽 벽을 따라 세움(메뉴판이 홀 쪽 -x를 봄) → 기획서 4.3 "키오스크 3대"와 맞음
#    - 고기·야채 조리대를 0.188m 뒤(카메라 쪽)로
#    - 메인 간판 1.5배, 높이 조정. 매단 간판 높이 조정
# 2) 탁자 6개(사용자 요청): 홀에 3열 x 2줄. 손님 길(들어오는 문 → 주문대 → 기다리는 자리 → 나가는 문)은 비움
# 3) 천장 촛대: 탁자 두 줄 사이에 셋(탁자 두 개씩 비춤), 뒷방 하나. 주방 라인 위에는 두지 않음(쿼터뷰에서 라인을 가림)
import bpy, math
sc=bpy.context.scene
SHOP=bpy.data.collections['Shop']; BUILD=bpy.data.collections['Building']; GUIDE=bpy.data.collections['Guide']
def obj(prefix):
    return [o for o in bpy.data.objects if o.name.split('.')[0]==prefix and o.instance_type=='COLLECTION']
def to(o,c):
    for u in list(o.users_collection): u.objects.unlink(o)
    c.objects.link(o)
def inst(cname,loc,rz,n,c):
    o=bpy.data.objects.new(n,None); o.instance_type='COLLECTION'; o.instance_collection=bpy.data.collections[cname]
    o.location=loc; o.rotation_euler=(0,0,rz); c.objects.link(o); return o
# --- 1) 사용자 손질
for o in obj('고기'): o.location=(5.9,-1.988,0)
for o in obj('야채'): o.location=(-0.3,-1.988,0)
STANDS=[(7.452,1.516),(7.452,3.225),(7.487,4.916)]   # 오른쪽 벽, 메뉴판이 -x(홀)를 봄
old=[o for o in bpy.data.objects if o.name.startswith('주문대') and o.instance_type=='COLLECTION']
for o in old: bpy.data.objects.remove(o)
for i,(x,y) in enumerate(STANDS): inst('A_stand',(x,y,0),-math.pi/2,'주문대%d'%(i+1),SHOP)
c=bpy.data.collections.get('A_stand.001')   # 사용자가 복사하며 생긴 똑같은 사본 → 하나로 씀
if c and c.users<=1:
    for o in list(c.objects): bpy.data.objects.remove(o)
    bpy.data.collections.remove(c)
for o in obj('Sign_Main'): o.location=(0,6.145,-1.437); o.scale=(1.5,1.5,1.5)
for o in obj('Sign_Side'): o.location=(6.85,6.145,.22)
# --- 2) 탁자 6개
for o in obj('탁자'): bpy.data.objects.remove(o)
TX=(-2.8,.2,3.2); TY=(2.3,4.7)
for y in TY:
    for x in TX: inst('A_table',(x,y,0),0,'탁자',SHOP)
# --- 3) 천장 촛대(촛대 꼭대기가 천장 3.0에 닿게: 원래 높이 맨 위 2.72)
for o in obj('Chandelier'): bpy.data.objects.remove(o)
for (x,y) in [(x,(TY[0]+TY[1])/2) for x in TX]+[(1.5,-7.2)]: inst('A_chand',(x,y,3.0-.02-2.72),0,'Chandelier',BUILD)
# --- 안내 표시(Guide) 다시: 주문 자리(주문대 -x 쪽), 손님 길
for o in list(GUIDE.objects):
    if o.name.split('.')[0] in('OrderSpot','PathDot'): bpy.data.objects.remove(o)
def disc(n,loc,r,m,z=.012):
    me=bpy.data.meshes.new(n); k=20; v=[(0,0,0)]+[(r*math.cos(i*2*math.pi/k),r*math.sin(i*2*math.pi/k),0) for i in range(k)]
    me.from_pydata(v,[],[(0,i+1,(i+1)%k+1) for i in range(k)]); me.materials.append(m)
    o=bpy.data.objects.new(n,me); o.location=(loc[0],loc[1],z); GUIDE.objects.link(o); return o
def path(pts,m,step=.45):
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        L=math.hypot(x1-x0,y1-y0); n=max(1,int(L/step))
        for i in range(n): t=(i+.5)/n; disc('PathDot',(x0+(x1-x0)*t,y0+(y1-y0)*t),.07,m,.02)
MO=bpy.data.materials['L_Order']; MP=bpy.data.materials['L_Path']
for x,y in STANDS: disc('OrderSpot',(x-.85,y),.32,MO)
path([(5.7,6.4),(5.7,5.6),(6.6,5.6),(6.6,1.0)],MP)                    # 들어와서 주문대 앞 줄로
path([(6.6,1.0),(4.6,1.0),(-.8,1.0),(-.8,.6)],MP)                      # 기다리는 자리로(탁자 앞줄 아래)
path([(-5.0,.3),(-5.0,1.2),(-5.7,5.5),(-5.7,6.4)],MP)                  # 받아서 나감
result={'tables':len(obj('탁자')),'chand':len(obj('Chandelier')),'stands':len([o for o in bpy.data.objects if o.name.startswith('주문대')])}
