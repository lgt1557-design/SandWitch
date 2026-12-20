# 컷신 거리 배치도(2026-12-20). 스토리 5.2: 성문 → 엠마(빵 하나) → 불탄 집 → 가게, 그리고 3주차 밤길 카메라 컷
# 사용자 결정: 이어진 거리 하나(카메라만 옮겨 컷을 만듦, 밤은 조명만 바꿈), 불탄 집은 주인공과 아버지가 몰락한 뒤 살던 따로 사는 작은 집(가게 근처, 이웃집 사이)
# 회색 덩어리 + 이름표 + 카메라 자리(삼각형)만. 고른 안으로 모형을 만듦
# 좌표: 1 = 1m. 가게는 매장.blend 그대로 앞면이 +y(거리 쪽), 가게 x -8..8, 앞벽 y 6
import bpy, math
from mathutils import Vector
bpy.ops.wm.read_homefile(use_empty=True)
sc=bpy.context.scene
OUT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\시안\거리"+"\\"
FONT=r"C:\SandWitch\SandWitch_Unity\Assets\_Project\Art\Fonts\Jua-Regular.ttf"
FNT=bpy.data.fonts.load(FONT)
def mat(n,c):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.9; return m
M={k:mat(k,c) for k,c in dict(
    road=(.55,.52,.48), ground=(.42,.5,.33), house=(.78,.74,.68), roof=(.6,.38,.3), shop=(.95,.75,.35),
    wall=(.62,.62,.6), ruin=(.25,.23,.22), grass=(.35,.45,.25), emma=(.3,.55,.35), cam=(.85,.2,.2),
    txt=(.08,.08,.08), well=(.45,.6,.75), path=(.9,.85,.2)).items()}
COL=None
def link(o): COL.objects.link(o); return o
def box(n,x0,y0,x1,y1,h,m,z=0):
    me=bpy.data.meshes.new(n); o=bpy.data.objects.new(n,me); link(o)
    import bmesh; bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bm.to_mesh(me); bm.free()
    o.scale=(abs(x1-x0),abs(y1-y0),h); o.location=((x0+x1)/2,(y0+y1)/2,z+h/2); me.materials.append(M[m]); return o
def disc(n,x,y,r,m,z=.05):
    me=bpy.data.meshes.new(n); k=24
    v=[(0,0,0)]+[(r*math.cos(i*2*math.pi/k),r*math.sin(i*2*math.pi/k),0) for i in range(k)]
    me.from_pydata(v,[],[(0,i+1,(i+1)%k+1) for i in range(k)]); me.materials.append(M[m])
    o=bpy.data.objects.new(n,me); o.location=(x,y,z); link(o); return o
def label(t,x,y,size=2.0,z=9):
    cu=bpy.data.curves.new('lbl','FONT'); cu.body=t; cu.font=FNT; cu.size=size; cu.align_x='CENTER'; cu.align_y='CENTER'; cu.materials.append(M['txt'])
    o=bpy.data.objects.new('Label',cu); o.location=(x,y,z); o.visible_shadow=False; link(o); return o
def cam(no,x,y,tx,ty,text):   # 카메라 자리: 빨간 삼각형이 보는 쪽을 가리킴 + 번호
    a=math.atan2(ty-y,tx-x); me=bpy.data.meshes.new('cam')
    p=[(2.2*math.cos(a),2.2*math.sin(a),0),(1.3*math.cos(a+2.4),1.3*math.sin(a+2.4),0),(1.3*math.cos(a-2.4),1.3*math.sin(a-2.4),0)]
    me.from_pydata(p,[],[(0,1,2)]); me.materials.append(M['cam']); o=bpy.data.objects.new('Cam%d'%no,me); o.location=(x,y,8.5); o.visible_shadow=False; link(o)
    label(str(no),x-1.6*math.cos(a),y-1.6*math.sin(a),1.6,8.6)
    CAMS.append((no,text))
def path(pts,step=1.6):
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        L=math.hypot(x1-x0,y1-y0); n=max(1,int(L/step))
        for i in range(n): t=(i+.5)/n; disc('PathDot',x0+(x1-x0)*t,y0+(y1-y0)*t,.35,'path',.12)
def houses(xs,y0,y1,h=6):   # 집 줄: xs=[(x0,x1)], 깊이 y0..y1, 지붕은 색만
    for (a,b) in xs: box('House',a,y0,b,y1,h,'house'); box('Roof',a+.3,y0+.3,b-.3,y1-.3,.3,'roof',h)
def shop(dx=0):
    box('Shop',-8+dx,-9,8+dx,6,5.5,'shop'); label('가게',dx,-1.5,2.4)
def gate(x,y0,y1,yc):   # 성벽(남북) + 성문 + 탑 둘
    box('CityWall',x-1.5,y0,x+1.5,yc-3.5,9,'wall'); box('CityWall',x-1.5,yc+3.5,x+1.5,y1,9,'wall')
    box('GateArch',x-2,yc-3.5,x+2,yc+3.5,3,'wall',7)
    for s in(-1,1): box('Tower',x-3,yc+s*5-2.5,x+3,yc+s*5+2.5,13,'wall')
    label('성문',x-7,yc+9,2.4)
def ruin(x0,x1,y0,y1):   # 불탄 작은 집(주인공과 아버지가 살던 집): 길 쪽이 y0. 검은 바닥, 높이가 들쭉날쭉한 벽 토막, 탄 기둥, 돌 굴뚝만 온전
    box('Ash',x0,y0,x1,y1,.1,'ruin')
    box('RuinWall',x0,y0,x0+.4,y1,2.2,'ruin'); box('RuinWall',x1-.4,y0+2,x1,y1,1.0,'ruin'); box('RuinWall',x0,y1-.4,x1-2,y1,1.6,'ruin')
    box('RuinWall',x0,y0,(x0+x1)/2-.8,y0+.4,1.3,'ruin')   # 앞벽 반쪽(문 자리 비어 있음)
    for (px,py,h) in((x1-.3,y0+.3,3.2),((x0+x1)/2+.8,y0+.3,2.0),(x1-.3,y1-.3,2.6)): box('BurntPost',px-.15,py-.15,px+.15,py+.15,h,'ruin')
    box('Chimney',x0+.4,y1-1.6,x0+1.4,y1-.4,5.5,'wall')
    label('불탄 집',(x0+x1)/2,(y0+y1)/2,1.6)
CAMS=[]
# ================= A 곧은 길 =================
def plan_A(dx):
    global COL; COL=bpy.data.collections.new('Plan_A'); sc.collection.children.link(COL)
    Y0,Y1=6.5,13.5   # 길 폭 7m
    box('Ground',-75+dx,-16,30+dx,45,.05,'ground',-.06); box('Road',-62+dx,Y0,30+dx,Y1,.04,'road',-.02)
    gate(-62+dx,-16,45,10)
    houses([(a+dx,b+dx) for a,b in[(-58,-49),(-47,-39),(-37,-28),(-26,-17),(-15,-10),(11,19),(21,29)]],-3,6)
    houses([(a+dx,b+dx) for a,b in[(-58,-50),(-48,-41),(-39,-31),(-29,-22),(-12,-3),(-1,8),(10,18),(20,29)]],14,22)
    ruin(-20+dx,-14+dx,14,21); shop(dx)   # 가게에서 15m쯤, 이웃집 사이
    disc('Emma',-53+dx,13.8,.8,'emma'); label('엠마',-53+dx,16.5,1.8)
    path([(-68+dx,10),(-53+dx,11),(-17+dx,12.5),(-17+dx,15),(-17+dx,12),(0+dx,10),(0+dx,7)])
    cam(1,-72+dx,10,-60+dx,10,'성문을 지나 들어옴'); cam(2,-47+dx,8,-53+dx,13,'엠마와 빵')
    cam(3,-17+dx,8,-17+dx,18,'불탄 집 앞'); cam(4,12+dx,12,0+dx,6,'가게 앞면(밤길도 같은 길)')
    label('A 곧은 길',-22+dx,50,4)
# ================= B 광장 + 굽은 길 =================
def plan_B(dx):
    global COL; COL=bpy.data.collections.new('Plan_B'); sc.collection.children.link(COL)
    box('Ground',-75+dx,-16,30+dx,45,.05,'ground',-.06)
    box('Road',-62+dx,6.5,-34+dx,13.5,.04,'road',-.02)          # 성문 길
    box('Square',-34+dx,-2,-12+dx,22,.04,'road',-.02)            # 광장(우물)
    box('Road',-12+dx,6.5,30+dx,13.5,.04,'road',-.02)            # 가게 길
    gate(-62+dx,-16,45,10)
    houses([(a+dx,b+dx) for a,b in[(-58,-50),(-48,-37)]],-3,6); houses([(a+dx,b+dx) for a,b in[(-58,-49),(-47,-37)]],14,22)
    houses([(a+dx,b+dx) for a,b in[(-33,-25),(-22,-13)]],-12,-2)          # 광장 남쪽
    houses([(a+dx,b+dx) for a,b in[(11,19),(21,29)]],-3,6); houses([(a+dx,b+dx) for a,b in[(-10,-1),(1,10),(12,20),(22,29)]],14,22)
    houses([(a+dx,b+dx) for a,b in[(-34,-27),(-19,-12)]],22,30); ruin(-26+dx,-20+dx,22,29); shop(dx)   # 광장 북쪽, 이웃집 사이
    disc('Well',-23+dx,10,1.6,'well'); label('우물',-23+dx,6.5,1.6)
    disc('Emma',-21+dx,12.2,.8,'emma'); label('엠마',-18.5+dx,14.5,1.8)
    path([(-68+dx,10),(-25+dx,10.5),(-23+dx,20),(-23+dx,23),(-23+dx,18),(-14+dx,10),(0+dx,10),(0+dx,7)])
    cam(1,-72+dx,10,-60+dx,10,'성문을 지나 들어옴'); cam(2,-30+dx,4,-22+dx,12,'우물가 엠마, 뒤로 불탄 집이 보임')
    cam(3,-23+dx,15,-23+dx,25,'불탄 집 앞'); cam(4,12+dx,12,0+dx,6,'가게 앞면(밤길도 같은 길)')
    label('B 광장 + 우물',-22+dx,50,4)
plan_A(0); plan_B(120)
# 조명·카메라
ld=bpy.data.lights.new('Sun','SUN'); ld.energy=3; lo=bpy.data.objects.new('Sun',ld); lo.rotation_euler=(math.radians(35),0,math.radians(30)); sc.collection.objects.link(lo)
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,1,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=1300; sc.render.resolution_y=1000; sc.view_settings.view_transform='Standard'
cd=bpy.data.cameras.new('C'); cd.type='ORTHO'; cd.ortho_scale=112; c=bpy.data.objects.new('Cam',cd); sc.collection.objects.link(c); sc.camera=c
import os; os.makedirs(OUT,exist_ok=True)
for name,dx in(('A',0),('B',120)):
    for cc in sc.collection.children: cc.hide_render=(cc.name!='Plan_'+name)
    c.location=(-22+dx,15,80); c.rotation_euler=(0,0,0); sc.render.filepath=OUT+'거리배치_%s_위.png'%name; bpy.ops.render.render(write_still=True)
    # 쿼터뷰: 남쪽 위에서
    cd.type='PERSP'; cd.lens=28; c.location=(-22+dx,-55,55); c.rotation_euler=(Vector((-22+dx,12,0))-c.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=OUT+'거리배치_%s_쿼터뷰.png'%name; bpy.ops.render.render(write_still=True); cd.type='ORTHO'
for cc in sc.collection.children: cc.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\거리_배치.blend")
result={'cams':CAMS}
