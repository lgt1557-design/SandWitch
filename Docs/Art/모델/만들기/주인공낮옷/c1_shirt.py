# 셔츠: 기본 몸의 몸통+팔꿈치 위를 떠내 부풀리고, 걷은 소매 단과 깃을 붙인다
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷')
import importlib,cl;importlib.reload(cl);from cl import *
import collections

WAIST=0.84   # 셔츠 아랫단 높이(바지 속으로 들어감)
SLEEVE=0.44  # 소매 끝(팔꿈치 조금 아래), |x|
GAP=0.020    # 몸에서 떨어진 거리
COLLAR=0.032 # 깃 높이
CUFF=0.026   # 걷은 소매 두께

b=bpy.data.objects['Char_Hero_Body']
if 'Cloth_Hero_Shirt' in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects['Cloth_Hero_Shirt'])
me=b.data.copy();o=bpy.data.objects.new('Cloth_Hero_Shirt',me);b.users_collection[0].objects.link(o);o.data.materials.clear()

def comps(bm):
    seen=set();parts=[]
    for v in bm.verts:
        if v in seen: continue
        st=[v];c=[]
        while st:
            a=st.pop()
            if a in seen: continue
            seen.add(a);c.append(a);st+=[e.other_vert(a) for e in a.link_edges]
        parts.append(c)
    return parts
bm=bmesh.new();bm.from_mesh(me)
def cut(co_,no,keep_side):
    g=bm.verts[:]+bm.edges[:]+bm.faces[:]
    bmesh.ops.bisect_plane(bm,geom=g,plane_co=co_,plane_no=no,clear_inner=keep_side>0,clear_outer=keep_side<0)
cut((0,0,WAIST),(0,0,1),1)
cut((SLEEVE,0,0),(1,0,0),-1)
cut((-SLEEVE,0,0),(1,0,0),1)
P=[c for c in comps(bm)];P.sort(key=len)
for c in P[:-1]: bmesh.ops.delete(bm,geom=c,context='VERTS')
bm.to_mesh(me);bm.free()

def info():
    P=co(o);N=len(P);E=np.array([e.vertices[:] for e in me.edges])
    cnt=collections.Counter()
    for p in me.polygons:
        for k in p.edge_keys: cnt[k]+=1
    bnd=np.zeros(N,bool)
    for k,c in cnt.items():
        if c==1: bnd[list(k)]=True
    return P,N,E,bnd
P,N,E,bnd=info()
a=np.r_[E[:,0],E[:,1]];bb=np.r_[E[:,1],E[:,0]];deg=np.maximum(np.bincount(a,minlength=N),1)
def avg(f): return np.stack([np.bincount(a,f[bb,k],N) for k in range(3)],1)/deg[:,None]
n=nrm(o)
for _ in range(30): n=avg(n);n/=np.linalg.norm(n,axis=1)[:,None]
# 팔 끝으로 갈수록 소매가 넉넉해짐
ax=np.abs(P[:,0]);g=GAP+0.012*np.clip((ax-0.25)/0.19,0,1)
P=P+n*g[:,None]
T=bvh(b)
for it in range(8):
    for _ in range(10):
        Q=avg(P);P[~bnd]+=.6*(Q[~bnd]-P[~bnd])
    for i in range(N):
        q,_,_,d=T.find_nearest(Vector(P[i]))
        if q is not None and d<g[i]*0.75:
            v=P[i]-np.array(q);l=np.linalg.norm(v);v=v/l if l>1e-6 else n[i];P[i]=np.array(q)+v*g[i]*0.75
# 바지 속에 들어가는 아랫부분(바지 윗단 0.90 + 여유)은 몸에 붙여서 바지 밖으로 비치지 않게
for i in np.where(P[:,2]<0.93)[0]:
    q,_,_,d=T.find_nearest(Vector(P[i]))
    lim=0.010+0.012*np.clip((P[i,2]-0.90)/0.03,0,1)
    if q is not None and d>lim: P[i]=np.array(q)+(P[i]-np.array(q))/d*lim
setco(o,P)
# UV: 몸통은 세로 원통(이음은 등 가운데), 팔은 가로 원통(이음은 팔 아래)
ARM=0.25
arm={sx:P[(P[:,0]*sx>0.30)].mean(0) for sx in (1,-1)}
def shirt_uv(f,cs):
    c=f.calc_center_median()
    if abs(c.x)>ARM:
        sx=1 if c.x>0 else -1;u=cyl(cs,arm[sx],(sx,0,0),(0,0,1),0.07);return [(a+sx*3,h) for a,h in u]
    return cyl(cs,(0,0.0,0),(0,0,1),(0,-1,0),0.17)
set_uv(me,shirt_uv)

# 깃과 걷은 소매: 경계 고리를 따라 감는 두툼한 천
parts=[]
L=boundary_loops(o,lambda p:p[2]>1.15 and abs(p[0])<0.24)
P=co(o);neck=smooth_loop(resample(P[L[0]],64),4);cn=neck.mean(0)
parts.append(tube('collar',neck,cn,0.006,0.011,0.016,R=12))
for sx in (1,-1):
    L=boundary_loops(o,lambda p,sx=sx:p[0]*sx>SLEEVE-0.02)
    q=smooth_loop(resample(P[L[0]],40),3);cc=q.mean(0)
    parts.append(tube('cuff',q-np.array([sx*0.012,0,0]),cc-np.array([sx*0.012,0,0]),CUFF*0.15,CUFF*0.85,CUFF*1.55,R=14))
# 앞섶 단추 한 개
bmB=bmesh.new();uvlayer(bmB);bmesh.ops.create_uvsphere(bmB,u_segments=12,v_segments=8,radius=0.009,calc_uvs=True)
front=neck[np.argmin(neck[:,1])]
T2=bvh(o);hit=T2.ray_cast(Vector((front[0],-0.5,front[2]-0.05)),Vector((0,1,0)))
pos=hit[0] if hit[0] else Vector((0,front[1],front[2]-0.05))
for v in bmB.verts: v.co.y*=0.45;v.co+=pos+Vector((0,-0.004,0))
mB=bpy.data.meshes.new('button');bmB.to_mesh(mB);bmB.free();parts.append(mB)
bm=bmesh.new();bm.from_mesh(me)
for m2 in parts: bm.from_mesh(m2);bpy.data.meshes.remove(m2)
bm.to_mesh(me);bm.free()
for p in me.polygons: p.use_smooth=True
sol=o.modifiers.new('두께','SOLIDIFY');sol.thickness=0.004;sol.offset=1
mat=bpy.data.materials.get('M_Hero_Shirt') or bpy.data.materials.new('M_Hero_Shirt')
mat.diffuse_color=(0.85,0.73,0.48,1);mat.use_nodes=True
bs=mat.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(0.85,0.73,0.48,1);bs.inputs['Roughness'].default_value=0.85
me.materials.append(mat)
result={'verts':len(me.vertices)}
