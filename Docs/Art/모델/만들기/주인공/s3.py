import sys;sys.path.insert(0,'C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad')
from lib import *
bpy.ops.wm.open_mainfile(filepath=S+'s2.blend')
h=bpy.data.objects['Head'];b=bpy.data.objects['Char_HeroBody_A']
# ---- 머리
c=co(h);c[:,0]-=.0012;setco(h,c)
setattr_(h,'rest',c)
col=vcol(h);setattr_(h,'col',col);L=Lap(h)
x,y,z=c.T;ax=abs(x);lum=col@[.3,.59,.11]
# 눈썹 높이 낮추기
box=(ax>.012)&(ax<.108)&(z>1.538)&(z<1.585)&(y<-.07)
brow=(box&(lum<.36)).astype(float)
eye=(abs(ax-.054)<.030)&(abs(z-1.541)<.0135)&(z<1.5515-.0*ax)
brow[(z<1.5505)&(ax>.030)&(ax<.082)&((col.max(1)>.45)|(z<1.5505-(ax-.030)*-.0))&(z<1.5440+ (ax-.02)*.22)]=0
brow=L.smooth(brow,3);brow=(brow>.45).astype(float)
setattr_(h,'brow',L.smooth(brow,2))
grow=brow.copy()
for _ in range(5): grow=np.maximum(grow,(L.avg(grow)>0)*1.)
m=grow>0
base=c.copy()
for _ in range(3000): 
    a=L.avg(base);base[m]=a[m]
k=.62
soft=L.smooth(grow,6)
c2=c.copy();rel=(c-base);c2[m]=(base+rel*k)[m]
c2=L.smooth(c2,6,w=m*1.)
# 흉터 자리는 눈썹이 더 낮다
# 관자놀이·머리선·목덜미 자국 펴기
w=ss(1.455,1.475,z)*np.maximum(ss(-.115,-.095,y)*ss(.085,.098,ax)*1.0,ss(1.600,1.612,z))
w=np.maximum(w,ss(1.45,1.47,z)*ss(.07,.085,y))
w=np.maximum(w,ss(1.585,1.597,z)*ss(.0,.02,ax+1))
ear=(ss(.098,.104,ax)*ss(-.034,-.028,y)*(1-ss(.088,.098,y))*ss(1.43,1.435,z)*(1-ss(1.562,1.572,z)))
w*=1-ear;w[brow>0]=0
w=L.smooth(w,15);w[ear>.5]=0

# 입꼬리 올리기
front=ss(-.10,-.14,y)
for sx in(-1,1):
    d=np.hypot((x-sx*.041)/.020,(z-1.433)/.017);c2[:,2]+=.0075*np.exp(-d*d)*front
d=np.hypot(x/.016,(z-1.442)/.010);c2[:,2]+=.0030*np.exp(-d*d)*front
# ---- 몸: 손끝 둥글게
bc=co(b);setattr_(b,'rest',bc);setattr_(b,'col',vcol(b));LB=Lap(b)
wb=ss(.80,.83,abs(bc[:,0]))
bc2=LB.smooth(bc,4,w=wb);setco(b,bc2)

# 목을 몸의 목 표면에 맞춘다(턱 제외)
T=bvh(b);f_=((c2-np.array([0,.04,1.352]))@np.array([0,-.5,1]))/1.118
jaw=ss(-.045,-.075,c2[:,1])*ss(1.325,1.34,c2[:,2])
idx=np.where((f_<.085)&(f_>-.06)&(jaw<.99)&(abs(c2[:,0])<.19))[0];d_=np.zeros_like(c2)
for i in idx:
    p_=Vector(c2[i]);ctr=Vector((0,.035,c2[i,2]));r_=(p_-ctr);r_.z=0;r_.normalize()
    q=T.ray_cast(ctr+r_*.5,-r_,.5)[0]
    if q is None or (q-p_).length>.05: continue
    d_[i]=(np.array(q)-c2[i])*(1-ss(.0,.085,f_[i]))*(1-jaw[i])
d_=L.smooth(d_,40);c2+=d_
setco(h,c2)
n=Vector((0,-.5,1)).normalized()
def cut(o,off,keep):
    bm=bmesh.new();bm.from_mesh(o.data);p0=Vector((0,.04,1.352+off))
    bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=p0,plane_no=n,clear_inner=keep>0,clear_outer=keep<0,dist=1e-6)
    seen=set();best=[]
    for v in bm.verts:
        if v in seen: continue
        st=[v];seen.add(v);g=[v]
        while st:
            u=st.pop()
            for e in u.link_edges:
                t=e.other_vert(u)
                if t not in seen: seen.add(t);st.append(t);g.append(t)
        if len(g)>len(best): best=g
    s=set(best);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in s],context='VERTS')
    bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0);bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3])
    print('@@',o.name,len(bm.verts),'열린곳',sum(e.is_boundary for e in bm.edges));bm.to_mesh(o.data);bm.free()
cut(h,-.012,1);cut(b,.004,-1)
bpy.ops.wm.save_as_mainfile(filepath=S+'s3a.blend')
# ---- 한 덩어리로 다시 짜기
VOX=.0013
src=[h,b]
# 얇은 벽 뒤의 빈 공간 찾기
T=bvh(h);rg=np.random.default_rng(1);D=rg.normal(size=(40,3));D/=np.linalg.norm(D,axis=1)[:,None];D=[Vector(d) for d in D]
def opened(p,lim):
    k_=0
    for d in D:
        if T.ray_cast(p,d,1.0)[0] is None:
            k_+=1
            if k_>lim:break
    return k_
grid={}
for v in h.data.vertices:
    if v.co.z<1.40: continue
    r=T.ray_cast(v.co-v.normal*2e-5,-v.normal,.0042)
    if r[0] is None or r[1].dot(v.normal)>-.3: continue
    if opened(r[0]-v.normal*.0004,3)>3: continue
    if opened(v.co+v.normal*.0004,5)<=5: continue
    c_=r[0]-v.normal*.0016;grid[tuple((np.array(c_)/.0012).round().astype(int))]=c_
thin=[(c_,.0026) for c_ in grid.values()];print('@@얇은 벽',len(thin))
# 메우기: 귀 뒤 구멍, 입꼬리 안쪽 빈틈
T=bvh(h);plugs=thin
for sx in(-1,1):
    for p_,r_ in(((.015,-.152,1.481),.0065),((.017,-.159,1.476),.005),((.012,-.145,1.486),.006),((.019,-.150,1.484),.005)):
        plugs.append((Vector((sx*p_[0]-.0012,p_[1],p_[2])),r_))
ring=[]
hole=None
for yy in np.arange(.085,.125,.002):
    for zz in np.arange(1.50,1.54,.002):
        q,nn,_,_=T.ray_cast(Vector((.3,yy,zz)),Vector((-1,0,0)))
        if q: ring.append((q.x,yy,zz,nn[:]))
R_=np.array([r[:3] for r in ring]);A=np.c_[np.ones(len(R_)),R_[:,1:],R_[:,1]**2,R_[:,2]**2,R_[:,1]*R_[:,2]]
w_=np.ones(len(R_))
for _ in range(15):
    k_=np.linalg.lstsq(A*w_[:,None],R_[:,0]*w_,rcond=None)[0];e_=R_[:,0]-A@k_;w_=1/(1+(e_/.0008)**2)
bad=R_[e_<-.002];print('@@hole',len(bad),bad.mean(0) if len(bad) else None)
if len(bad):
    for r in bad:
        a_=np.array([1,r[1],r[2],r[1]**2,r[2]**2,r[1]*r[2]])@k_;plugs.append((Vector((a_-.0045,r[1],r[2])),.0042))
for xx in np.arange(-.043,.0431,.0015):
    best=None
    for zz in np.arange(1.428,1.456,.0007):
        q=T.ray_cast(Vector((xx,-.6,zz)),Vector((0,1,0)))[0]
        if q and (best is None or q.y>best[0]): best=(q.y,zz)
    ys=[T.ray_cast(Vector((xx,-.6,best[1]+d)),Vector((0,1,0)))[0] for d in(-.005,.005)]
    yy=np.mean([q.y for q in ys if q]);plugs.append((Vector((xx,yy+.0058,best[1])),.0040))
J=bpy.data.meshes.new('j');o=bpy.data.objects.new('Hero',J);bpy.context.scene.collection.objects.link(o)
bm=bmesh.new()
for s_ in src: bm.from_mesh(s_.data)
for l in list(bm.verts.layers.float.values()): pass
for c_,r in plugs: bmesh.ops.create_icosphere(bm,subdivisions=1 if r<.003 else 2,radius=r,matrix=__import__('mathutils').Matrix.Translation(c_))
bm.to_mesh(J);bm.free()
bpy.context.view_layer.objects.active=o
m=o.modifiers.new('r','REMESH');m.mode='VOXEL';m.voxel_size=VOX;m.adaptivity=0
dg=bpy.context.evaluated_depsgraph_get();J2=bpy.data.meshes.new_from_object(o.evaluated_get(dg));o.modifiers.clear();o.data=J2
bm=bmesh.new();bm.from_mesh(J2);bmesh.ops.triangulate(bm,faces=bm.faces);bm.to_mesh(J2);bm.free()
P=co(o);print('@@remesh',len(P))
# 속성 옮기기: 가까운 면의 세 꼭짓점에서 섞어 온다
from mathutils.kdtree import KDTree
import time;t0=time.time()
from mathutils.interpolate import poly_3d_calc
n_=np.array(n);f=(P-np.array([0,.04,1.352]))@n_
out={k:np.zeros((len(P),3)) for k in('rest','col')};brow_=np.zeros(len(P));part=(f>-.004).astype(float)
for s_,sel in((h,part>0),(b,part==0)):
    T=bvh(s_);C=co(s_);R=getattr_(s_,'rest');K=getattr_(s_,'col');Bv=getattr_(s_,'brow') if s_==h else None
    F=[tuple(p.vertices) for p in s_.data.polygons]
    for i in np.where(sel)[0]:
        q,_,fi,_=T.find_nearest(Vector(P[i]));vs=F[fi];w_=np.array(poly_3d_calc([Vector(C[v]) for v in vs],q));vs=list(vs)
        out['rest'][i]=w_@R[vs];out['col'][i]=w_@K[vs]
        if Bv is not None: brow_[i]=w_@Bv[vs]
print('@@transfer',round(time.time()-t0))
for k,v in out.items(): setattr_(o,k,v)
setattr_(o,'brow',brow_);setattr_(o,'part',part);setattr_(o,'neck',f)
for s_ in src: bpy.data.objects.remove(s_)
J2.materials.clear()
bpy.ops.wm.save_as_mainfile(filepath=S+'s3.blend')
