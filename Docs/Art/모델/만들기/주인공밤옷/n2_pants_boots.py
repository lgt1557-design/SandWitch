# 밤 바지(허리 0.92 ~ 장화 속 0.36)와 긴 장화(무릎 아래 0.46까지, 위를 접어 내린 단)
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공밤옷')
import importlib,nl;importlib.reload(nl);from nl import *

TOP=0.92     # 바지 윗단(웃옷 아랫단 0.72보다 한참 위라 안 보임)
BOT=0.36     # 바지 끝(장화 속)
BOOT=0.46    # 장화 윗단
b=bpy.data.objects['Char_Hero_Body'];T=bvh(b)

# ---------- 바지 ----------
o=cutpiece(b,'Cloth_Night_Pants',[((0,0,TOP),(0,0,1),-1),((0,0,BOT),(0,0,1),1)],keep=lambda p:abs(p.x)<0.32)
P=inflate(o,T,lambda P:np.full(len(P),0.008),iters=6,inner=3)
# 가랑이 앞: 몸 굴곡이 드러나지 않게 매끈하게 펴 줌
_,_,bnd,avg=graph(o)
cr=(P[:,2]>0.52)&(P[:,2]<0.80)&(np.abs(P[:,0])<0.10)&(P[:,1]<0.02)&~bnd
for _ in range(25):
    Q=avg(P);P[cr]+=.7*(Q[cr]-P[cr])
for i in np.where(cr)[0]:
    q,_,_,d=T.find_nearest(Vector(P[i]))
    if q is not None and d<0.006: P[i]=np.array(q)+(P[i]-np.array(q))/max(d,1e-6)*0.006
# 웃옷 속(0.78 위)은 몸에 바짝 붙여 웃옷 밖으로 비치지 않게
for i in np.where(P[:,2]>0.76)[0]:
    q,_,_,d=T.find_nearest(Vector(P[i]))
    lim=0.006-0.003*np.clip((P[i,2]-0.76)/0.04,0,1)
    if q is not None and d>lim: P[i]=np.array(q)+(P[i]-np.array(q))/d*lim
setco(o,P)
CROTCH=0.66
def uvf(f,cs):
    c=f.calc_center_median()
    if c.z>CROTCH: return cyl(cs,(0,0.02,0),(0,0,1),(0,-1,0),0.17)
    sx=1 if c.x>0 else -1;return cyl(cs,(sx*0.133,0.045,0),(0,0,1),(sx,0,0),0.11)
set_uv(o.data,uvf)
o.data.materials.append(mat('M_Night_Pants',COL['pants']))
for p in o.data.polygons: p.use_smooth=True
thick(o,0.002)

# ---------- 장화: 발과 종아리를 감싼 볼록 껍질 두 개를 합쳐 고른 면으로 → 띄우고 매끈하게 → 위를 자름 ----------
fresh('Cloth_Night_Boots')
B=co(b);bm=bmesh.new()
for sx in (1,-1):
    for lo,hi in ((-1,0.16),(0.10,BOOT+0.06)):
        F=B[(B[:,2]<hi)&(B[:,2]>lo)&(B[:,0]*sx>0.02)&(np.abs(B[:,0])<0.30)]
        vs=[bm.verts.new(p) for p in F]
        bmesh.ops.convex_hull(bm,input=vs)
loose=[v for v in bm.verts if not v.link_faces];bmesh.ops.delete(bm,geom=loose,context='VERTS')
me=bpy.data.meshes.new('Cloth_Night_Boots');bm.to_mesh(me);bm.free()
o=bpy.data.objects.new('Cloth_Night_Boots',me);night_coll().objects.link(o)
bpy.context.view_layer.objects.active=o
r=o.modifiers.new('고르게','REMESH');r.mode='VOXEL';r.voxel_size=0.007
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.ops.object.modifier_apply(modifier=r.name)
P,N,bnd,avg=graph(o);n=nrm(o)
for _ in range(10): n=avg(n);n/=np.linalg.norm(n,axis=1)[:,None]
P=P+n*0.006
for _ in range(14):
    Q=avg(P);P+=.5*(Q-P)
P[:,2]=np.where(P[:,2]<0.02,np.maximum(P[:,2]*0.3,0.0),P[:,2])
front=np.clip((-0.05-P[:,1])/0.12,0,1);P[:,2]+=front*np.clip(P[:,2]-0.02,0,None)*0.2
setco(o,P)
# 위를 잘라 연다
bm=bmesh.new();bm.from_mesh(me)
bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,BOOT),plane_no=(0,0,1),clear_outer=True)
bm.to_mesh(me);bm.free()
for p in me.polygons: p.use_smooth=True
o.data.materials.append(mat('M_Night_Boots',COL['boots'],0.55))
o.data.materials.append(mat('M_Night_Sole',COL['sole'],0.8))
from mathutils.geometry import convex_hull_2d
SOLE_H=0.028;SOLE_OUT=0.007
P=co(o);bm=bmesh.new();parts=[]
for sx in (1,-1):
    F=P[(P[:,2]<0.035)&(P[:,0]*sx>0)][:,:2]
    h=np.array([F[i] for i in convex_hull_2d([tuple(f) for f in F])])
    h=smooth_loop(resample(np.c_[h,np.zeros(len(h))],48),2)[:,:2]
    c=h.mean(0);d=h-c;h=h+d/np.linalg.norm(d,axis=1)[:,None]*SOLE_OUT
    rows=[]
    for z,k in ((0.0,0.985),(0.004,1.0),(SOLE_H-0.004,1.0),(SOLE_H,0.985)):
        rows.append([bm.verts.new((c[0]+(x-c[0])*k,c[1]+(y-c[1])*k,z)) for x,y in h])
    M=len(h)
    for r0,r1 in zip(rows,rows[1:]):
        for i in range(M): bm.faces.new((r0[i],r0[(i+1)%M],r1[(i+1)%M],r1[i]))
    bm.faces.new(rows[0][::-1]);bm.faces.new(rows[-1])
m2=bpy.data.meshes.new('sole');bm.to_mesh(m2);bm.free();parts.append((m2,1))
# 접어 내린 장화 단: 윗단 고리를 따라 두툼한 관
for sx in (1,-1):
    L=boundary_loops(o,lambda p,sx=sx:p[2]>BOOT-0.02 and p[0]*sx>0)
    q=smooth_loop(resample(P[L[0]],40),3)
    parts.append((tube('fold',q-np.array([0,0,0.02]),q.mean(0)-np.array([0,0,0.02]),0.0,0.006,0.024,R=12),0))
merge(o,parts)
P=co(o);foot={sx:P[P[:,0]*sx>0].mean(0) for sx in (1,-1)}
def boot_uv(f,cs):
    c=f.calc_center_median();sx=1 if c.x>0 else -1;fc=Vector(foot[sx])
    if abs(f.normal.z)>0.6: return [(x+sx*0.5+(0.3 if f.normal.z<0 else 0),y) for x,y in plane(cs,(1,0,0),(0,1,0))]
    return cyl(cs,(fc.x,fc.y,0),(0,0,1),(0,-1,0),0.06)
set_uv(o.data,boot_uv)
thick(o,0.003)
result={'pants':len(bpy.data.objects['Cloth_Night_Pants'].data.vertices),'boots':len(me.vertices)}
