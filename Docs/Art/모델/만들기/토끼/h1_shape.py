# 토끼 하이폴리 다듬기: 꼬리 하나, 손등 혹 없애기, 배 매끈하게, 몸 통통하게
# blender -b --factory-startup -P h1_shape.py -- 하이폴리.glb 결과.blend
import bpy, bmesh, sys, os, numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from warp import warp, step
src, out = sys.argv[sys.argv.index('--')+1:][:2]
VOXEL = .0025
TAIL_R, TAIL_Z = .055, .215
THUMBS = [(.2846,-.0124,.428,.0235), (-.2852,-.0157,.4305,.0243)]
def co(me): a=np.empty(len(me.vertices)*3,'f'); me.vertices.foreach_get('co',a); return a.reshape(-1,3).astype('d')
def put(me,P): me.vertices.foreach_set('co',P.astype('f').ravel()); me.update()
def remesh(o):
    m=o.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=VOXEL; m.use_smooth_shade=True
    bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='r')
def relax(me,free,n):
    P=co(me); E=np.empty(len(me.edges)*2,'i'); me.edges.foreach_get('vertices',E); E=E.reshape(-1,2)
    E=E[free[E].any(1)]; ids=np.unique(E); m=np.full(len(P),-1); m[ids]=np.arange(len(ids)); e=m[E]; Q=P[ids]; f=free[ids]
    deg=np.bincount(e.ravel(),minlength=len(ids))[:,None]
    for _ in range(n):
        A=np.stack([np.bincount(e[:,0],Q[e[:,1],k],len(ids))+np.bincount(e[:,1],Q[e[:,0],k],len(ids)) for k in range(3)],1)/deg
        Q[f]=A[f]
    P[ids]=Q; put(me,P)

bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
o=[x for x in bpy.data.objects if x.type=='MESH'][0]; bpy.context.view_layer.objects.active=o; o.select_set(True)
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(); o.data.materials.clear(); o.name='Hare'
P=co(o.data); P[:,2]-=P[:,2].min(); put(o.data,P)

# 1. 꼬리와 손등 혹을 떼고 구멍을 메움
def tail(P): return ((P[:,1]>.008)|((P[:,0]>.128)&(P[:,1]>-.045)))&(P[:,2]>.135)&(P[:,2]<.31)
def thumb(P,g): return np.any([(np.linalg.norm(P-np.array(t[:3]),axis=1)<t[3]*g)&(P[:,1]>-.04) for t in THUMBS],0)
bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-6); bm.verts.ensure_lookup_table()
P=np.array([v.co for v in bm.verts]); cut=tail(P)|thumb(P,1.35)
bmesh.ops.delete(bm,geom=[bm.verts[i] for i in np.flatnonzero(cut)],context='VERTS')
loose=[v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm,geom=loose,context='VERTS')
# 가장 큰 덩어리만 남김
bm.verts.ensure_lookup_table(); seen=set(); best=[]
for v in bm.verts:
    if v in seen: continue
    st=[v]; seen.add(v); g=[]
    while st:
        x=st.pop(); g.append(x)
        for e in x.link_edges:
            y=e.other_vert(x)
            if y not in seen: seen.add(y); st.append(y)
    if len(g)>len(best): best=g
keep=set(best); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in keep],context='VERTS')
while True:   # 구멍 가장자리가 한 점에서 만나는 곳을 정리
    bad=[v for v in bm.verts if sum(e.is_boundary for e in v.link_edges)>2 or not v.link_faces]
    if not bad: break
    bmesh.ops.delete(bm,geom=bad,context='VERTS')
holes=0; todo={e for e in bm.edges if e.is_boundary}
while todo:   # 구멍마다 가운데 점을 두고 부채꼴로 메움
    e0=todo.pop(); ring=[e0]; v=e0.verts[1]
    while True:
        n=next((e for e in v.link_edges if e in todo),None)
        if n is None: break
        todo.remove(n); ring.append(n); v=n.other_vert(v)
    c=bm.verts.new(sum((e.verts[0].co+e.verts[1].co for e in ring),ring[0].verts[0].co*0)/(2*len(ring))); holes+=1
    print('hole',len(ring),tuple(round(k,3) for k in c.co))
    for e in ring:
        l=e.link_loops[0]; bm.faces.new((l.link_loop_next.vert,l.vert,c))
bm.normal_update()
print('holes',holes,'open',sum(e.is_boundary for e in bm.edges)); bm.to_mesh(o.data); bm.free(); remesh(o)
print('after',len(o.data.vertices),co(o.data).min(0),co(o.data).max(0))

# 2. 메운 자리와 배를 매끈하게
P=co(o.data)
back=(P[:,1]>-.012)&(P[:,2]>.12)&(P[:,2]<.33)&(abs(P[:,0])<.2)|(P[:,0]>.115)&(P[:,1]>-.07)&(P[:,2]>.12)&(P[:,2]<.33)
belly=((P[:,0]/.108)**2+((P[:,2]-.27)/.13)**2<1)&(P[:,1]<-.07)
relax(o.data,back,3000); relax(o.data,thumb(P,1.7),1500); relax(o.data,belly,3000)

# 3. 비율
put(o.data,warp(co(o.data)))

# 몸통의 각진 자국을 없애고, 줄어든 만큼 배와 엉덩이를 다시 부풀림
P=co(o.data); a=abs(P[:,0]); torso=(P[:,2]>.075)&(P[:,2]<.47)&(a<np.where(P[:,2]>.35,.135,.3)); relax(o.data,torso,350)
from mathutils.bvhtree import BVHTree
from mathutils import Vector
P=co(o.data); T=BVHTree.FromPolygons((P*[-1,1,1]).tolist(),[tuple(f.vertices) for f in o.data.polygons])   # 움푹한 오른쪽을 왼쪽과 똑같게
ids=np.flatnonzero((P[:,0]>.02)&(P[:,2]>.1)&(P[:,2]<.37)); w=step(.02,.06,P[ids,0])*step(.1,.13,P[ids,2])*(1-step(.33,.37,P[ids,2]))
Q=np.array([T.find_nearest(Vector(P[i]))[0] for i in ids]); P[ids]+=(Q-P[ids])*w[:,None]; put(o.data,P)
P=co(o.data); w=np.exp(-((P[:,2]-.235)/.09)**2)*step(.06,.12,P[:,2])*(abs(P[:,0])<.3); c=np.stack([P[:,0],(P[:,1]+.05)],1); n=c/np.maximum(np.linalg.norm(c,axis=1),1e-6)[:,None]
P[:,:2]+=n*(w*.016*np.clip(np.linalg.norm(c,axis=1)/.08,0,1))[:,None]
for s in(1,-1):   # 손등을 볼록하게
    d=np.linalg.norm((P-np.array([s*.258,.0,.43]))/[.05,.05,.045],axis=1); P[:,1]+=.022*np.exp(-d**2*1.2)*step(-.05,-.01,P[:,1])*(abs(P[:,2]-.42)<.08)
put(o.data,P); a=abs(P[:,0])
relax(o.data,(a>.085)&(a<.21)&(P[:,2]>.33)&(P[:,2]<.475),90); relax(o.data,(P[:,2]>.055)&(P[:,2]<.12),50); relax(o.data,torso,40)
relax(o.data,(abs(P[:,0])>.19)&(P[:,1]>-.03)&(P[:,2]>.33)&(P[:,2]<.49),40)

# 4. 꼬리 하나
P=co(o.data); m=(abs(P[:,0])<.02)&(abs(P[:,2]-TAIL_Z)<.02); yb=P[m&(P[:,1]>-.05),1].max()
bpy.ops.mesh.primitive_uv_sphere_add(segments=96,ring_count=48,radius=TAIL_R,location=(0,yb+TAIL_R*.62,TAIL_Z)); t=bpy.context.object
o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.join(); remesh(o)
P=co(o.data); c=np.array([0,yb+TAIL_R*.62,TAIL_Z]); relax(o.data,(abs(np.linalg.norm(P-c,axis=1)-TAIL_R)<.012)&(P[:,1]<yb+.014)&(P[:,1]>yb-.02),12)
relax(o.data,np.ones(len(P),bool),2)
P=co(o.data); P[:,2]-=P[:,2].min(); put(o.data,P); print('verts',len(P),'size',np.ptp(P,axis=0))
o.data.shade_smooth(); bpy.ops.wm.save_as_mainfile(filepath=out)
