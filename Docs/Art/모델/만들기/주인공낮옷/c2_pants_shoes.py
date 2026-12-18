# 바지(허리~발목, 접어 올린 단, 허리띠)와 신발(발목 아래, 두툼한 장화 모양)
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷')
import importlib,cl;importlib.reload(cl);from cl import *

TOP=0.90     # 바지 윗단(셔츠 아랫단 0.84보다 위: 셔츠를 넣어 입음)
HEM=0.17     # 바지 끝(접은 단)
SHOE=0.16    # 신발 윗단
b=bpy.data.objects['Char_Hero_Body'];T=bvh(b)

def piece(name,cuts):
    if name in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[name])
    me=b.data.copy();o=bpy.data.objects.new(name,me);b.users_collection[0].objects.link(o);o.data.materials.clear()
    bm=bmesh.new();bm.from_mesh(me)
    for c,nv,side in cuts:
        g=bm.verts[:]+bm.edges[:]+bm.faces[:]
        bmesh.ops.bisect_plane(bm,geom=g,plane_co=c,plane_no=nv,clear_inner=side>0,clear_outer=side<0)
    # 손·팔 조각 지우기: 몸 가운데에서 먼 덩어리
    bad=[v for v in bm.verts if abs(v.co.x)>0.30]
    bmesh.ops.delete(bm,geom=bad,context='VERTS')
    bm.to_mesh(me);bm.free();return o
def graph(o):
    P=co(o);N=len(P);E=np.array([e.vertices[:] for e in o.data.edges]);bnd=np.zeros(N,bool)
    cnt=collections.Counter()
    for p in o.data.polygons:
        for k in p.edge_keys: cnt[k]+=1
    for k,c in cnt.items():
        if c==1: bnd[list(k)]=True
    a=np.r_[E[:,0],E[:,1]];bb=np.r_[E[:,1],E[:,0]];deg=np.maximum(np.bincount(a,minlength=N),1)
    avg=lambda f: np.stack([np.bincount(a,f[bb,k],N) for k in range(3)],1)/deg[:,None]
    return P,N,bnd,avg
def inflate(o,gap,iters,inner):
    P,N,bnd,avg=graph(o);n=nrm(o)
    for _ in range(30): n=avg(n);n/=np.linalg.norm(n,axis=1)[:,None]
    g=gap(P);P=P+n*g[:,None]
    for it in range(iters):
        for _ in range(inner):
            Q=avg(P);P[~bnd]+=.6*(Q[~bnd]-P[~bnd])
        for i in range(N):
            q,_,_,d=T.find_nearest(Vector(P[i]))
            if q is not None and d<g[i]*0.75:
                v=P[i]-np.array(q);l=np.linalg.norm(v);v=v/l if l>1e-6 else n[i];P[i]=np.array(q)+v*g[i]*0.75
    return P,bnd
def mat(name,rgb,rough=0.85):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*rgb,1);bs.inputs['Roughness'].default_value=rough;return m
def merge(o,meshes):
    bm=bmesh.new();bm.from_mesh(o.data);n0=len(o.data.materials)
    for m2,mi in meshes:
        k=len(bm.faces);bm.from_mesh(m2);bm.faces.ensure_lookup_table()
        for f in bm.faces[k:]: f.material_index=mi
        bpy.data.meshes.remove(m2)
    bm.to_mesh(o.data);bm.free()
    for p in o.data.polygons: p.use_smooth=True

# ---------- 바지 ----------
o=piece('Cloth_Hero_Pants',[((0,0,TOP),(0,0,1),-1),((0,0,HEM),(0,0,1),1)])
P,bnd=inflate(o,lambda P:0.026+0.006*np.clip((P[:,2]-0.70)/0.2,0,1),6,10)
# 곧은 바지통: 다리 축에서 일정 반지름 이상으로
leg=P[:,2]<0.62
for sx in (1,-1):
    m=leg&(P[:,0]*sx>0)
    cx=sx*0.133;cy=0.045
    d=P[m][:,[0,1]]-np.array([cx,cy]);r=np.linalg.norm(d,axis=1)
    tgt=np.interp(P[m][:,2],[HEM,0.62],[0.098,0.112])
    w=np.clip((0.62-P[m][:,2])/0.12,0,1)
    nr=np.maximum(r,tgt*w+r*(1-w))
    P[np.where(m)[0],0]=cx+d[:,0]/np.maximum(r,1e-6)*nr
    P[np.where(m)[0],1]=cy+d[:,1]/np.maximum(r,1e-6)*nr
_,_,bnd,avg=graph(o)
for _ in range(6):
    Q=avg(P);P[~bnd]+=.5*(Q[~bnd]-P[~bnd])
setco(o,P)
# UV: 골반은 세로 원통(이음은 등 가운데), 다리는 다리마다 세로 원통(이음은 다리 안쪽)
CROTCH=0.66
def pants_uv(f,cs):
    c=f.calc_center_median()
    if c.z>CROTCH: return cyl(cs,(0,0.02,0),(0,0,1),(0,-1,0),0.17)
    sx=1 if c.x>0 else -1;return cyl(cs,(sx*0.133,0.045,0),(0,0,1),(sx,0,0),0.11)
set_uv(o.data,pants_uv)
o.data.materials.append(mat('M_Hero_Pants',(0.07,0.035,0.02)))
o.data.materials.append(mat('M_Hero_Belt',(0.035,0.018,0.01),0.6))
parts=[]
L=boundary_loops(o,lambda p:p[2]>TOP-0.03);P=co(o)
w=smooth_loop(resample(P[L[0]],64),3)
parts.append((tube('belt',w-np.array([0,0,0.018]),w.mean(0),0.004,0.007,0.024,R=10),1))
for sx in (1,-1):
    L=boundary_loops(o,lambda p,sx=sx:p[2]<HEM+0.03 and p[0]*sx>0)
    q=smooth_loop(resample(P[L[0]],40),3)
    parts.append((tube('roll',q+np.array([0,0,0.022]),q.mean(0)+np.array([0,0,0.022]),0.008,0.016,0.03,R=14),0))
merge(o,parts)
sol=o.modifiers.new('두께','SOLIDIFY');sol.thickness=0.004;sol.offset=1

# ---------- 신발: 발을 감싸는 볼록 껍질 → 고른 면 → 매끈하게 ----------
if 'Cloth_Hero_Shoes' in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects['Cloth_Hero_Shoes'])
B=co(b);bm=bmesh.new()
for sx in (1,-1):
    F=B[(B[:,2]<SHOE)&(B[:,0]*sx>0.02)&(np.abs(B[:,0])<0.30)]
    vs=[bm.verts.new(p) for p in F]
    bmesh.ops.convex_hull(bm,input=vs)
loose=[v for v in bm.verts if not v.link_faces];bmesh.ops.delete(bm,geom=loose,context='VERTS')
me=bpy.data.meshes.new('Cloth_Hero_Shoes');bm.to_mesh(me);bm.free()
o=bpy.data.objects.new('Cloth_Hero_Shoes',me);b.users_collection[0].objects.link(o)
bpy.context.view_layer.objects.active=o
r=o.modifiers.new('고르게','REMESH');r.mode='VOXEL';r.voxel_size=0.007
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.ops.object.modifier_apply(modifier=r.name)
P,N,bnd,avg=graph(o);n=nrm(o)
for _ in range(10): n=avg(n);n/=np.linalg.norm(n,axis=1)[:,None]
P=P+n*0.016
for _ in range(12):
    Q=avg(P);P+=.5*(Q-P)
# 바닥을 평평하게, 앞코를 조금 높고 둥글게
P[:,2]=np.where(P[:,2]<0.02,np.maximum(P[:,2]*0.3,0.0),P[:,2])
front=np.clip((-0.05-P[:,1])/0.12,0,1);P[:,2]+=front*np.clip(P[:,2]-0.02,0,None)*0.25
setco(o,P)
for p in me.polygons: p.use_smooth=True
o.data.materials.append(mat('M_Hero_Shoes',(0.26,0.075,0.022),0.6))
o.data.materials.append(mat('M_Hero_Sole',(0.06,0.028,0.012),0.8))
# 밑창: 발바닥 윤곽(볼록 껍질)을 조금 넓혀 두께 SOLE_H로 세운 판. 신발 바닥의 거친 부분을 덮는다
from mathutils.geometry import convex_hull_2d
SOLE_H=0.026;SOLE_OUT=0.007
P=co(o);bm=bmesh.new()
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
m2=bpy.data.meshes.new('sole');bm.to_mesh(m2);bm.free()
merge(o,[(m2,1)])
# UV: 발마다 옆면은 세로 원통(이음은 뒤꿈치), 윗면·바닥은 위에서 내려다본 평면
P=co(o);foot={sx:P[P[:,0]*sx>0].mean(0) for sx in (1,-1)}
def shoe_uv(f,cs):
    c=f.calc_center_median();sx=1 if c.x>0 else -1;fc=Vector(foot[sx])
    if abs(f.normal.z)>0.6: return [(x+sx*0.5+(0.3 if f.normal.z<0 else 0),y) for x,y in plane(cs,(1,0,0),(0,1,0))]
    return cyl(cs,(fc.x,fc.y,0),(0,0,1),(0,-1,0),0.06)
set_uv(o.data,shoe_uv)
result={'pants':len(bpy.data.objects['Cloth_Hero_Pants'].data.vertices),'shoes':len(me.vertices)}
