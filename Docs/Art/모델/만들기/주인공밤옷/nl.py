# 밤 옷 공용 도구 (낮 옷 도구 cl.py 위에 덧붙임)
import sys;sys.path.insert(0,'C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷')
import importlib,cl;importlib.reload(cl);from cl import *
import collections

def night_coll():
    c=bpy.data.collections.get('밤옷')
    if not c:
        c=bpy.data.collections.new('밤옷');bpy.context.scene.collection.children.link(c)
    return c
def fresh(name):
    if name in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[name])
def cutpiece(src,name,cuts,keep=lambda p:True,largest=True):
    """src 메시를 복사해 평면들로 자르고(cuts: (점,법선,+1이면 법선 쪽 남김)), keep(좌표)이 거짓인 꼭짓점을 지운다"""
    fresh(name);me=src.data.copy();o=bpy.data.objects.new(name,me);night_coll().objects.link(o);me.materials.clear()
    bm=bmesh.new();bm.from_mesh(me)
    for c,nv,side in cuts:
        g=bm.verts[:]+bm.edges[:]+bm.faces[:]
        bmesh.ops.bisect_plane(bm,geom=g,plane_co=c,plane_no=nv,clear_inner=side>0,clear_outer=side<0)
    bad=[v for v in bm.verts if not keep(v.co)]
    bmesh.ops.delete(bm,geom=bad,context='VERTS')
    if largest:
        seen=set();parts=[]
        for v in bm.verts:
            if v in seen: continue
            st=[v];cc=[]
            while st:
                a=st.pop()
                if a in seen: continue
                seen.add(a);cc.append(a);st+=[e.other_vert(a) for e in a.link_edges]
            parts.append(cc)
        parts.sort(key=len)
        for cc in parts[:-largest if isinstance(largest,int) and largest>1 else -1]: bmesh.ops.delete(bm,geom=cc,context='VERTS')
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
def inflate(o,T,gap,iters=6,inner=10,P=None):
    """법선 방향으로 gap(P)만큼 띄우고, 매끈하게 하면서 T(몸) 안으로 들어가지 않게"""
    P0,N,bnd,avg=graph(o);n=nrm(o)
    P=P0 if P is None else P
    for _ in range(30): n=avg(n);n/=np.linalg.norm(n,axis=1)[:,None]
    g=gap(P);P=P+n*g[:,None]
    for it in range(iters):
        for _ in range(inner):
            Q=avg(P);P[~bnd]+=.6*(Q[~bnd]-P[~bnd])
        for i in range(N):
            q,_,_,d=T.find_nearest(Vector(P[i]))
            if q is not None and d<g[i]*0.8:
                v=P[i]-np.array(q);l=np.linalg.norm(v);v=v/l if l>1e-6 else n[i];P[i]=np.array(q)+v*g[i]*0.8
    return P
def mat(name,rgb,rough=0.85):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    m.roughness=1.0;m.metallic=0.0;m.specular_intensity=0.0  # 화면 미리보기도 번들거리지 않게(천)
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*rgb,1);bs.inputs['Roughness'].default_value=max(rough,0.9);bs.inputs['Specular IOR Level'].default_value=0.15;return m
def merge(o,meshes):
    bm=bmesh.new();bm.from_mesh(o.data)
    for m2,mi in meshes:
        k=len(bm.faces);bm.from_mesh(m2);bm.faces.ensure_lookup_table()
        for f in bm.faces[k:]: f.material_index=mi
        bpy.data.meshes.remove(m2)
    bm.to_mesh(o.data);bm.free()
    for p in o.data.polygons: p.use_smooth=True
def thick(o,t=0.004):
    s=o.modifiers.new('두께','SOLIDIFY');s.thickness=t;s.offset=1
# 밤 차림 색: 모두 검정 계열(사용자 결정 2026-12-19). 부위끼리 아주 조금만 다르게 해 구분
COL={'jacket':(0.030,0.034,0.048),'pants':(0.026,0.026,0.030),'boots':(0.018,0.017,0.017),
     'sole':(0.010,0.010,0.010),'gloves':(0.020,0.020,0.022),'bracer':(0.024,0.024,0.026),'hood':(0.028,0.030,0.040)}
