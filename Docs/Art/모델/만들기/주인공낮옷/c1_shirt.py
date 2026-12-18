# 셔츠: 기본 몸의 몸통+팔꿈치 위를 떠내 부풀리고, 걷은 소매 단과 깃을 붙인다
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷')
import importlib,cl;importlib.reload(cl);from cl import *

WAIST=0.84   # 허리 자르는 높이(셔츠 아랫단, 바지 속으로 들어감)
NECK=1.325   # 목둘레
SLEEVE=0.44  # 소매 끝(팔꿈치 조금 아래), |x|
GAP=0.016    # 몸에서 떨어진 거리

b=bpy.data.objects['Char_Hero_Body']
for n in ['Cloth_Hero_Shirt']:
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
me=b.data.copy();o=bpy.data.objects.new('Cloth_Hero_Shirt',me);b.users_collection[0].objects.link(o)
o.data.materials.clear()
P=co(o);x,y,z=P.T;ax=abs(x)
keep=((z>=WAIST)&(z<=NECK)&(ax<=0.30))|((ax>0.18)&(ax<=SLEEVE)&(z>1.0))
bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table()
dead=[f for f in bm.faces if not all(keep[v.index] for v in f.verts)]
bmesh.ops.delete(bm,geom=dead,context='FACES')
loose=[v for v in bm.verts if not v.link_faces];bmesh.ops.delete(bm,geom=loose,context='VERTS')
# 가장 큰 덩어리만 남김
bm.verts.ensure_lookup_table();seen=set();parts=[]
for v in bm.verts:
    if v in seen: continue
    st=[v];comp=[]
    while st:
        a=st.pop()
        if a in seen: continue
        seen.add(a);comp.append(a)
        for e in a.link_edges: st.append(e.other_vert(a))
    parts.append(comp)
parts.sort(key=len)
for c in parts[:-1]: bmesh.ops.delete(bm,geom=c,context='VERTS')
bm.to_mesh(me);bm.free()

T=bvh(b)
P=co(o);n=nrm(o)
E=np.array([e.vertices[:] for e in me.edges]);N=len(P)
bnd=np.zeros(N,bool)
ec=np.zeros(len(me.edges),int)
for p in me.polygons:
    for k in p.edge_keys: pass
import collections
cnt=collections.Counter()
for p in me.polygons:
    for k in p.edge_keys: cnt[k]+=1
for k,c in cnt.items():
    if c==1: bnd[list(k)]=True
a=np.r_[E[:,0],E[:,1]];bb=np.r_[E[:,1],E[:,0]];deg=np.maximum(np.bincount(a,minlength=N),1)
def avg(f): return np.stack([np.bincount(a,f[bb,k],N) for k in range(3)],1)/deg[:,None]
# 매끈한 법선
for _ in range(25): n=avg(n);n/=np.linalg.norm(n,axis=1)[:,None]
P=P+n*GAP
# 근육·몸 굴곡을 지움(경계는 고정), 그 뒤 몸 밖으로 다시 밀어냄
for it in range(6):
    for _ in range(8):
        Q=avg(P);P[~bnd]+=.6*(Q[~bnd]-P[~bnd])
    for i in range(N):
        q,_,_,d=T.find_nearest(Vector(P[i]))
        if q is None: continue
        if d<GAP*0.8:
            dirv=np.array(P[i])-np.array(q);l=np.linalg.norm(dirv)
            dirv=dirv/l if l>1e-6 else n[i]
            P[i]=np.array(q)+dirv*GAP*0.8
setco(o,P)

# 소매 단: 경계 고리를 따라 두꺼운 고리를 만든다
def ring(mask_fn,name,minor,dirx):
    idx=np.where(bnd&mask_fn(P))[0];Q=P[idx];c=Q.mean(0)
    ry=(Q[:,1].max()-Q[:,1].min())/2+minor*.6;rz=(Q[:,2].max()-Q[:,2].min())/2+minor*.6
    bm=bmesh.new();M=32;R=12;vs=[]
    for i in range(M):
        t=2*math.pi*i/M;row=[]
        for j in range(R):
            s=2*math.pi*j/R
            rad=1+ (minor*math.cos(s))/max(ry,rz)
            px=c[0]+dirx*minor*0.9*math.sin(s)
            py=c[1]+ (ry+minor*math.cos(s))*math.cos(t)
            pz=c[2]+ (rz+minor*math.cos(s))*math.sin(t)
            row.append(bm.verts.new((px,py,pz)))
        vs.append(row)
    for i in range(M):
        for j in range(R):
            bm.faces.new((vs[i][j],vs[(i+1)%M][j],vs[(i+1)%M][(j+1)%R],vs[i][(j+1)%R]))
    m2=bpy.data.meshes.new(name);bm.to_mesh(m2);bm.free()
    return m2
parts=[]
for sx in (1,-1):
    m2=ring(lambda P:(P[:,0]*sx>SLEEVE-0.02),'cuff',0.022,sx)
    parts.append(m2)
# 깃: 목 경계 고리 위로 세운 띠
idx=np.where(bnd&(P[:,2]>NECK-0.06)&(abs(P[:,0])<0.16))[0]
Q=P[idx];c=Q.mean(0)
bmc=bmesh.new();M=40;H=0.035
ang=np.arctan2(Q[:,1]-c[1],Q[:,0]-c[0])
rows=[]
for i in range(M):
    t=-math.pi+2*math.pi*i/M
    d=np.abs(((ang-t)+math.pi)%(2*math.pi)-math.pi);k=idx[np.argmin(d)]
    base=P[k];out=(base-c);out[2]=0;out/=max(np.linalg.norm(out),1e-6)
    rows.append([bmc.verts.new(base-out*0.004),bmc.verts.new(base+out*0.006+Vector((0,0,H))*1)])
# 앞쪽(-y) 가운데는 열린 V
openi=[i for i in range(M) if abs(((-math.pi/2)-(-math.pi+2*math.pi*i/M)+math.pi)%(2*math.pi)-math.pi)<0.22]
for i in range(M):
    j=(i+1)%M
    if i in openi or j in openi: continue
    bmc.faces.new((rows[i][0],rows[j][0],rows[j][1],rows[i][1]))
mc=bpy.data.meshes.new('collar');bmc.to_mesh(mc);bmc.free();parts.append(mc)

# 하나로 합치기
bm=bmesh.new();bm.from_mesh(o.data)
for m2 in parts:
    bm.from_mesh(m2);bpy.data.meshes.remove(m2)
bm.to_mesh(o.data);bm.free()
for p in o.data.polygons: p.use_smooth=True
sol=o.modifiers.new('두께','SOLIDIFY');sol.thickness=0.005;sol.offset=1
mat=bpy.data.materials.get('M_Hero_Shirt') or bpy.data.materials.new('M_Hero_Shirt')
mat.diffuse_color=(0.86,0.78,0.60,1);mat.use_nodes=True
bsdf=mat.node_tree.nodes.get('Principled BSDF');bsdf.inputs['Base Color'].default_value=(0.86,0.78,0.60,1);bsdf.inputs['Roughness'].default_value=0.85
o.data.materials.append(mat)
result={'verts':len(o.data.vertices)}
