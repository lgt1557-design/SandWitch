# 앞치마: 앞에서 본 윤곽(가슴판+치마)을 격자로 만들고, 셔츠·바지 앞면에 비춰 붙인 뒤 매끈하게.
# 가장자리 두툼한 단(tube), 주머니 하나, 목끈과 허리끈.
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷')
import importlib,cl;importlib.reload(cl);from cl import *

BIB_TOP=1.25   # 가슴판 윗단
BIB_W=0.115    # 가슴판 반너비
WAIST=0.96     # 허리끈 높이(가슴판이 넓어지는 곳)
SKIRT_W=0.215  # 치마 반너비
BOTTOM=0.52    # 아랫단(무릎 조금 위)
HANG=0.88      # 이 높이 아래는 엉덩이 앞에서 곧게 떨어짐
GAP=0.012      # 옷에서 떨어진 거리
NX,NZ=36,70

dg=bpy.context.evaluated_depsgraph_get()
def tree(names):
    vs=[];fs=[]
    for n in names:
        o=bpy.data.objects[n].evaluated_get(dg);m=o.to_mesh();k=len(vs)
        vs+=[o.matrix_world@v.co for v in m.vertices];fs+=[[k+i for i in p.vertices] for p in m.polygons];o.to_mesh_clear()
    return BVHTree.FromPolygons(vs,fs)
T=tree(['Cloth_Hero_Shirt','Cloth_Hero_Pants','Char_Hero_Body'])
def front(x,z):
    h=T.ray_cast(Vector((x,-1,z)),Vector((0,1,0)));return h[0].y if h[0] else None

def halfw(z):
    """높이 z에서 앞치마 반너비: 가슴판 → 겨드랑이 쪽 둥근 곡선 → 치마"""
    if z>=BIB_TOP: return -1
    if z>WAIST+0.10: return BIB_W
    if z>WAIST: t=(WAIST+0.10-z)/0.10;return BIB_W+(SKIRT_W-BIB_W)*(1-math.cos(t*math.pi/2))**0.7
    return SKIRT_W
def inside(x,z):
    if z<BOTTOM: return False
    w=halfw(z)
    if abs(x)>w: return False
    # 아래 모서리 둥글게
    r=0.04
    if z<BOTTOM+r and abs(x)>w-r: return (abs(x)-(w-r))**2+(z-(BOTTOM+r))**2<=r*r
    return True

for nm in ['Cloth_Hero_Apron']:
    if nm in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[nm])

xs=np.linspace(-SKIRT_W,SKIRT_W,NX+1);zs=np.linspace(BOTTOM,BIB_TOP,NZ+1)
Y=np.zeros((NZ+1,NX+1));lim=np.zeros_like(Y)
for j,z in enumerate(zs):
    for i,x in enumerate(xs):
        zz=max(z,HANG)
        y=front(x,zz)
        if y is None:  # 몸 옆을 지나면 엉덩이 옆으로 감기게
            y=(front(np.sign(x)*0.17,zz) or -0.08)+(abs(x)-0.17)*1.6
        if z<HANG:
            y2=front(x,z);y=min(y,y2) if y2 is not None else y
            y-=0.035*(HANG-z)  # 아래로 갈수록 살짝 앞으로
        lim[j,i]=y-GAP;Y[j,i]=y-GAP
# 매끈하게: 격자 평균, 옷 안으로는 못 들어감
for _ in range(60):
    Q=Y.copy();Q[1:-1,1:-1]=(Y[:-2,1:-1]+Y[2:,1:-1]+Y[1:-1,:-2]+Y[1:-1,2:])/4
    Q[0,1:-1]=(Y[0,:-2]+Y[0,2:]+Y[1,1:-1])/3;Q[-1,1:-1]=(Y[-1,:-2]+Y[-1,2:]+Y[-2,1:-1])/3
    Y=np.minimum(Q,lim)

bm=bmesh.new();V={}
for j,z in enumerate(zs):
    for i,x in enumerate(xs): V[j,i]=None
for j in range(NZ):
    for i in range(NX):
        cx=(xs[i]+xs[i+1])/2;cz=(zs[j]+zs[j+1])/2
        if not inside(cx,cz): continue
        q=[]
        for jj,ii in ((j,i),(j,i+1),(j+1,i+1),(j+1,i)):
            if V[jj,ii] is None: V[jj,ii]=bm.verts.new((xs[ii],Y[jj,ii],zs[jj]))
            q.append(V[jj,ii])
        bm.faces.new(q)
me=bpy.data.meshes.new('Cloth_Hero_Apron');bm.to_mesh(me);bm.free()
o=bpy.data.objects.new('Cloth_Hero_Apron',me);bpy.data.objects['Char_Hero_Body'].users_collection[0].objects.link(o)

# 윤곽 다듬기: 경계 꼭짓점을 실제 윤곽선 위로 당기기(계단 없애기)
P=co(o)
L=boundary_loops(o)[0]
for k in L:
    x,y,z=P[k]
    if z>BIB_TOP-0.005: continue
    if z<BOTTOM+0.005: continue
    w=halfw(z);r=0.04
    if z<BOTTOM+r and abs(x)>w-r-0.005:
        c=np.array([np.sign(x)*(w-r),BOTTOM+r]);d=np.array([x,z])-c;d=d/max(np.linalg.norm(d),1e-6)*r;P[k,0],P[k,2]=c+d
    elif abs(x)>min(BIB_W,w)-0.02: P[k,0]=np.sign(x)*w
setco(o,P)

def mat(name,rgb,rough=0.85):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*rgb,1);bs.inputs['Roughness'].default_value=rough;return m
o.data.materials.append(mat('M_Hero_Apron',(0.70,0.36,0.03)))
set_uv(me,lambda f,cs:plane(cs,(1,0,0),(0,0,1)))  # UV: 앞에서 본 평면 그대로

parts=[]
# 가장자리 단: 윤곽을 따라 감는 얇은 관
P=co(o);L=boundary_loops(o)[0]
edge=smooth_loop(resample(P[L],220),1)
c0=np.array([0,edge[:,1].mean()+0.3,edge[:,2].mean()])  # 관 단면의 '바깥'은 앞쪽(-Y)
parts.append(tube('hem',edge,c0,-0.0,0.0045,0.006,R=8))
# 주머니: 오른쪽(캐릭터 기준 오른손 쪽 = -X) 아래
PX0,PX1,PZ0,PZ1=-0.12,0.06,0.63,0.79
def ysurf(x,z):
    i=np.clip(np.searchsorted(xs,x)-1,0,NX-1);j=np.clip(np.searchsorted(zs,z)-1,0,NZ-1);return Y[j,i]
bm=bmesh.new();n=8;rows=[]
for a in range(n+1):
    z=PZ0+(PZ1-PZ0)*a/n;row=[]
    for b2 in range(n+1):
        x=PX0+(PX1-PX0)*b2/n;row.append(bm.verts.new((x,ysurf(x,z)-0.006,z)))
    rows.append(row)
for a in range(n):
    for b2 in range(n): bm.faces.new((rows[a][b2],rows[a][b2+1],rows[a+1][b2+1],rows[a+1][b2]))
mp=bpy.data.meshes.new('pocket');bm.to_mesh(mp);bm.free();set_uv(mp,lambda f,cs:plane(cs,(1,0,0),(0,0,1)));parts.append(mp)
# 주머니 둘레 단(아래 모서리 둥글게)
pts=[];r=0.03
for x,z in [(PX0,PZ1),(PX1,PZ1)]: pts.append((x,z))
for k in range(7):
    t=k/6*math.pi/2;pts.append((PX1-r+r*math.cos(t),PZ0+r-r*math.sin(t)))
for k in range(7):
    t=math.pi/2+k/6*math.pi/2;pts.append((PX0+r+r*math.cos(t),PZ0+r-r*math.sin(t)))
pp=np.array([(x,ysurf(x,z)-0.008,z) for x,z in pts]);pp=resample(pp,60)
parts.append(tube('pockethem',pp,np.array([0,0.3,0.71]),0,0.004,0.005,R=8))

# 목끈: 가슴판 위 모서리 → 가슴 → 어깨 위(깃 바깥) → 목 뒤(깃 아래)를 지나는 매끈한 곡선.
# 조절점마다 옷 표면에 비춰 얹고(표면 + 법선×STRAP_GAP), 그 점들을 Catmull-Rom 곡선으로 잇는다
STRAP_GAP=0.009
NECK_C=(0.0,0.06)   # 단면 방향 기준(목 축)
TS=tree(['Cloth_Hero_Shirt','Char_Hero_Body'])
def hit(o,d):
    h=TS.ray_cast(Vector(o),Vector(d).normalized())
    return np.array(h[0]+h[1]*STRAP_GAP) if h[0] else None
NECK_AX=Vector((0,0.03,0))   # 목 축(위에서 본 중심)
TC=tree(['Cloth_Hero_Shirt'])                          # 깃
TN=tree(['Cloth_Hero_Shirt','Char_Hero_Body','Char_Hero_Head'])  # 깃 + 목(목은 머리 오브젝트에 있음)
def collar(ang,z):
    """목 축 둘레 각도 ang(0=앞, 90=옆, 180=뒤)에서 바깥→목 축으로 수평 광선을 쏴, 깃 바깥 면 + STRAP_GAP 자리.
    광선은 목 축에서 멈춘다(반대편 깃에 맞지 않게)"""
    a=math.radians(ang);d=Vector((math.sin(a),-math.cos(a),0))
    h=TC.ray_cast(NECK_AX+d*0.35+Vector((0,0,z)),-d,0.35)
    return np.array(h[0]+d*(STRAP_GAP+0.002))
def ctrl(sx):
    """한쪽(sx) 조절점: 가슴판 모서리부터 목 뒤 가운데 직전까지.
    목 옆은 깃 바깥 면에 얹는다(어깨에서 아래로 쏘면 깃 안쪽에 맞아 끈이 깃 속으로 들어갔음, 2026-12-18 수정)"""
    x0=sx*(BIB_W-0.015)
    P=[np.array((x0,front(x0,BIB_TOP-0.012)-0.006,BIB_TOP-0.012)),
       hit((sx*0.104,-1,1.30),(0,1,0))]             # 가슴 위
    for ang,z in COLLAR_PTS: P.append(collar(ang,z))  # 깃 바깥을 따라 목 뒤로
    return P
# 깃 윗단 바로 아래(각도, 높이). 깃은 앞 옆(약 1.34m)에서 뒤(약 1.40m)로 갈수록 높아진다
COLLAR_PTS=[(60,1.335),(80,1.355),(100,1.375),(125,1.385),(155,1.39)]
R_=ctrl(1);L_=[p*np.array((-1,1,1)) for p in R_]   # 왼쪽은 오른쪽을 좌우로 뒤집어 씀(셔츠 틈으로 빛이 빠지는 곳이 있어 대칭으로 맞춤)
C=L_+[collar(180,1.39)]+R_[::-1]
def catmull(P,n=8):
    P=[P[0]]+list(P)+[P[-1]];out=[]
    for i in range(1,len(P)-2):
        p0,p1,p2,p3=P[i-1],P[i],P[i+1],P[i+2]
        for t in np.linspace(0,1,n,endpoint=False):
            out.append(0.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t**3))
    out.append(P[-2]);return np.array(out)
neckL=catmull(C)
for k in range(len(neckL)):   # 조절점 사이 곡선이 깃 속으로 파고들면 깃 바깥으로 밀어낸다
    p=Vector(neckL[k]);r=(p.xy-NECK_AX.xy).length
    if p.z<1.33 or r>0.2: continue
    d=Vector((p.x-NECK_AX.x,p.y-NECK_AX.y,0)).normalized()
    h=TN.ray_cast(NECK_AX+d*0.35+Vector((0,0,p.z)),-d,0.35)
    if not h[0]: continue
    ro=(h[0].xy-NECK_AX.xy).length+STRAP_GAP
    if r<ro and ro<0.17: neckL[k]=np.array((NECK_AX.x+d.x*ro,NECK_AX.y+d.y*ro,p.z))
for k in range(1,len(neckL)-1):   # 곡선이 옷에 너무 붙은 곳만 띄운다
    q,nv,_,d=TS.find_nearest(Vector(neckL[k]))
    if q is not None and 1e-6<d<STRAP_GAP: neckL[k]=np.array(q+(Vector(neckL[k])-q).normalized()*STRAP_GAP)

cen=np.c_[np.full(len(neckL),NECK_C[0]),np.full(len(neckL),NECK_C[1]),neckL[:,2]]  # 단면 바깥 = 목 축에서 먼 쪽
parts.append(tube('neckstrap',neckL,cen,0,0.005,0.014,R=8,closed=False))
# 허리끈: 허리 둘레를 옷에서 조금 띄워 한 바퀴
ring=[]
for k in range(64):
    a=2*math.pi*k/64;d=Vector((math.sin(a),-math.cos(a),0))
    h=T.ray_cast(Vector((0,0.0,WAIST))+d*0.6,-d)
    p=h[0]+d*(GAP*0.5) if h[0] else Vector((0,0,WAIST))+d*0.2   # 앞쪽은 앞치마 뒤에 숨음
    ring.append(tuple(p))
ring=smooth_loop(np.array(ring),3)
c=ring.mean(0)
parts.append(tube('waist',ring,c,0,0.004,0.013,R=8))

bm=bmesh.new();bm.from_mesh(me)
for m2 in parts: bm.from_mesh(m2);bpy.data.meshes.remove(m2)
bm.to_mesh(me);bm.free()
for p in me.polygons: p.use_smooth=True
sol=o.modifiers.new('두께','SOLIDIFY');sol.thickness=0.004;sol.offset=1
result={'verts':len(me.vertices)}
