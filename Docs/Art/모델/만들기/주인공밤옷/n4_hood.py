# 두건 복면(머리 전체를 덮고 눈만 드러냄)과 어깨 망토(목~어깨, 높은 목깃).
# 복면은 사용자 결정(2026-12-19): 코·입을 가려 신분을 숨김, 눈과 눈썹 흉터는 보임. 머리카락은 숨김.
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공밤옷')
import importlib,nl;importlib.reload(nl);from nl import *

C=Vector((0,-0.005,1.52))   # 머리 중심(비추는 기준)
EYE_LO=1.527;EYE_HI=1.614   # 눈 트임 높이(코끝 1.489 위 ~ 눈썹 위)
EYE_W=0.122                 # 눈 트임 반너비
NECK=1.24                   # 복면 아랫단(윗옷 목깃 위를 덮음)
H=bpy.data.objects['Char_Hero_Head'];TH=bvh(H)
b=bpy.data.objects['Char_Hero_Body'];TB=bvh(b)

# ---------- 두건 복면 ----------
fresh('Cloth_Night_Hood')
def gap(d):
    front=np.clip((-d.y-0.25)/0.5,0,1)          # 얼굴 앞쪽은 얇게(복면이 코·입에 붙음)
    side=np.clip((abs(d.x)-0.45)/0.3,0,1)      # 귀 쪽은 조금 띄워 귀가 뚫고 나오지 않게
    return (0.011+0.012*side)*(1-front)+0.008*front     # 몸에 붙는 복면(사용자 2026-12-19)
bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=96,v_segments=64,radius=0.3)
for v in bm.verts: v.co+=C
G=[]
for v in bm.verts:
    d=(v.co-C).normalized();g=gap(d)
    hs=[h for h in (TH.ray_cast(C+d*0.4,-d),TB.ray_cast(C+d*0.4,-d)) if h[0]]  # 머리나 목·어깨 중 바깥쪽에 먼저 닿는 곳
    h=min(hs,key=lambda h:h[3]) if hs else None
    v.co=(h[0]+d*g) if h else C+d*0.16;G.append(g)
me=bpy.data.meshes.new('Cloth_Night_Hood');bm.to_mesh(me);bm.free()
o=bpy.data.objects.new('Cloth_Night_Hood',me);night_coll().objects.link(o)
P=co(o);E=np.array([e.vertices[:] for e in me.edges]);N=len(P);G=np.array(G)
a=np.r_[E[:,0],E[:,1]];b2=np.r_[E[:,1],E[:,0]];deg=np.maximum(np.bincount(a,minlength=N),1)
for it in range(10):
    for _ in range(6):
        Q=np.stack([np.bincount(a,P[b2,k],N) for k in range(3)],1)/deg[:,None];P+=.5*(Q-P)
    for i in range(N):
        for T in (TH,TB):
            q,_,_,d=T.find_nearest(Vector(P[i]))
            if q is not None and d<G[i]:
                v=P[i]-np.array(q);P[i]=np.array(q)+v/max(np.linalg.norm(v),1e-6)*G[i]
# 목: 턱 아래부터는 목에 바짝 감김(안으로도 당김). 어깨까지 퍼지지 않게
for i in np.where(P[:,2]<1.42)[0]:
    if P[i,1]<-0.10 and P[i,2]>1.33: continue   # 턱 앞 드리운 천은 그대로
    best=None
    for T in (TH,TB):
        q,_,_,d=T.find_nearest(Vector(P[i]))
        if q is not None and (best is None or d<best[1]): best=(q,d)
    if best and best[1]>1e-6:
        q=np.array(best[0]);v=(P[i]-q)/best[1];P[i]=q+v*G[i]
# 코 아래는 천이 코끝에서 턱으로 곧게 드리움(얼굴 굴곡을 따라 들어가지 않게, 코가 뚫고 나오지 않게)
zs=[1.30,1.36,1.489,1.527,1.56];ys=[-0.150,-0.186,-0.208,-0.192,-0.175]
front=(P[:,1]<-0.05)&(P[:,2]<EYE_LO+0.005)
lim=np.interp(P[:,2],zs,ys)+25.0*P[:,0]**2
P[:,1]=np.where(front,np.minimum(P[:,1],lim),P[:,1])
setco(o,P)
bm=bmesh.new();bm.from_mesh(me)
bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,1.33),plane_no=(0,0,1),clear_inner=True)  # 머리 부분은 1.33까지, 그 아래는 목 감싸개
# 눈 트임
bm.faces.ensure_lookup_table()
eye=[f for f in bm.faces if (lambda c:EYE_LO<c.z<EYE_HI and c.y<-0.06 and abs(c.x)<EYE_W*(1-0.25*((c.z-(EYE_LO+EYE_HI)/2)/((EYE_HI-EYE_LO)/2))**2))(f.calc_center_median())]
bmesh.ops.delete(bm,geom=eye,context='FACES')
bm.to_mesh(me);bm.free()
set_uv(me,lambda f,cs:dome(cs,C,0.17))
parts=[]
P=co(o)
for L in boundary_loops(o)[:2]:
    q=smooth_loop(resample(P[L],80 if len(L)>40 else 60),3);cen=q.mean(0)
    parts.append(tube('rim',q,cen,0.0,0.003,0.004,R=8))
bm=bmesh.new();bm.from_mesh(me)
for m2 in parts: bm.from_mesh(m2);bpy.data.meshes.remove(m2)
bm.to_mesh(me);bm.free()
# 목 감싸개: 목을 둘러싼 원통을 안쪽(목 축)으로 비춰 머리·몸 표면에 붙인다(각도마다 한 점이라 펄럭이는 조각이 안 생김). 복면 아래와 윗옷 목깃 사이를 메움
NA,NZ=48,12;Z0,Z1=1.26,1.40;AX=Vector((0,0.02,0))
bmn=bmesh.new();uvn=uvlayer(bmn);rows=[]
for j in range(NZ+1):
    z=Z0+(Z1-Z0)*j/NZ;row=[]
    for i in range(NA):
        a=2*math.pi*i/NA;d=Vector((math.sin(a),-math.cos(a),0));c=Vector((AX.x,AX.y,z))
        p0=c+d*0.065   # 목 굵기 근처의 점에서 가장 가까운 겉면(멀리 어깨까지 가지 않게)
        qs=[T.find_nearest(p0) for T in (TH,TB)];q=min([x for x in qs if x[0]],key=lambda x:x[3])
        row.append(bmn.verts.new(Vector((q[0].x,q[0].y,z))+d*0.010))
    rows.append(row)
for j in range(NZ):
    for i in range(NA):
        f=bmn.faces.new((rows[j][i],rows[j][(i+1)%NA],rows[j+1][(i+1)%NA],rows[j+1][i]))
        for l,(ii,jj) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1))): l[uvn].uv=(2.0+ii/NA*0.45,jj/NZ*0.18)
mn=bpy.data.meshes.new('neck');bmn.to_mesh(mn);bmn.free()
bm=bmesh.new();bm.from_mesh(me);bm.from_mesh(mn);bm.to_mesh(me);bm.free();bpy.data.meshes.remove(mn)
for p in me.polygons: p.use_smooth=True
me.materials.append(mat('M_Night_Hood',COL['hood']))
thick(o)

# ---------- 어깨 망토 ----------
CAPE=1.10;SH=0.40   # 망토 아랫단: 앞 1.10, 뒤로 갈수록 내려가 등 쪽 0.98
c=cutpiece(b,'Cloth_Night_Cape',[((0,-0.15,CAPE),Vector((0,0.4,1)).normalized(),1),((0,0,1.40),(0,0,1),-1),((SH,0,0),(1,0,0),-1),((-SH,0,0),(1,0,0),1)])
P=inflate(c,TB,lambda P:0.036+0.020*np.clip((1.30-P[:,2])/0.2,0,1),iters=6,inner=14)
# 아랫단으로 갈수록 몸에서 떠서 퍼짐(망토처럼)
fl=np.clip((1.28-P[:,2])/0.25,0,1)**1.5
d=P[:,:2]-np.array([0,0.02]);r=np.linalg.norm(d,axis=1)
torso=np.abs(P[:,0])<0.24
P[torso,:2]+=(d/np.maximum(r,1e-6)[:,None]*(0.05*fl)[:,None])[torso]
P[~torso,2]-=0.03*np.clip((np.abs(P[~torso,0])-0.24)/0.16,0,1)
# 목깃: 목 위쪽은 복면 바깥으로 둥글게
_,_,bnd,avg=graph(c)
setco(c,P)
set_uv(c.data,lambda f,cs:cyl(cs,(0,0.0,0),(0,0,1),(0,1,0),0.2))
parts=[]
P=co(c)
for L in boundary_loops(c)[:3]:
    q=smooth_loop(resample(P[L],len(L) if len(L)<90 else 90),3)
    parts.append((tube('rim',q,q.mean(0),0.0,0.006,0.009,R=8),0))
merge(c,parts)
c.data.materials.append(mat('M_Night_Hood',COL['hood']))
thick(c)
hair=bpy.data.objects.get('Char_Hero_Hair')
if hair: hair.hide_render=True;hair.hide_viewport=True
result={'hood':len(me.vertices),'cape':len(c.data.vertices)}
