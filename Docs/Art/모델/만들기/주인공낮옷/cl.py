# 옷 만들기 공용 도구
import bpy,bmesh,numpy as np,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S='C:/Users/503-18/AppData/Local/Temp/claude/s/139993534929/scratchpad/'
def co(o):
    a=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('co',a);return a.reshape(-1,3).astype(np.float64)
def setco(o,c): o.data.vertices.foreach_set('co',c.astype(np.float32).ravel());o.data.update()
def nrm(o):
    a=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('normal',a);return a.reshape(-1,3).astype(np.float64)
def bvh(o):
    return BVHTree.FromPolygons([v.co for v in o.data.vertices],[p.vertices for p in o.data.polygons])
def cam(name='ShotCam'):
    sc=bpy.context.scene
    k=bpy.data.objects.get(name)
    if not k:
        c=bpy.data.cameras.new(name);k=bpy.data.objects.new(name,c);sc.collection.objects.link(k)
    k.data.type='ORTHO';k.data.clip_end=50;sc.camera=k;return k
def shot(n,t,d,s,mode='MATERIAL',res=(700,800)):
    sc=bpy.context.scene;k=cam()
    sc.render.engine='BLENDER_WORKBENCH';sh=sc.display.shading;sh.light='STUDIO';sh.color_type=mode;sh.show_cavity=False;sh.show_shadows=False
    sc.render.resolution_x,sc.render.resolution_y=res
    d=Vector(d).normalized();k.location=Vector(t)+d*6;k.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();k.data.ortho_scale=s
    sc.render.filepath=S+n;bpy.ops.render.render(write_still=True)
import collections
def boundary_loops(o,filt=lambda p:True):
    """경계 모서리를 이어 순서 있는 고리 목록으로 돌려준다(꼭짓점 번호)"""
    me=o.data;cnt=collections.Counter()
    for p in me.polygons:
        for k in p.edge_keys: cnt[k]+=1
    P=co(o);adj=collections.defaultdict(list)
    for (a,b),c in cnt.items():
        if c==1 and filt(P[a]) and filt(P[b]): adj[a].append(b);adj[b].append(a)
    seen=set();loops=[]
    for s in list(adj):
        if s in seen: continue
        L=[s];seen.add(s);cur=s;prev=None
        while True:
            nx=[x for x in adj[cur] if x!=prev and x not in seen]
            if not nx: break
            prev,cur=cur,nx[0];L.append(cur);seen.add(cur)
        loops.append(L)
    loops.sort(key=len,reverse=True);return loops
def tube(name,pts,center,off,rw,ra,R=12,closed=True,axis_hint=None):
    """pts 고리를 따라 감기는 관. 단면은 바깥쪽 rw, 고리 축 방향 ra 반지름의 타원"""
    pts=[Vector(p) for p in pts];M=len(pts);bm=bmesh.new();rows=[]
    c=Vector(center)
    for i in range(M):
        t=(pts[(i+1)%M]-pts[i-1]) if closed else (pts[min(i+1,M-1)]-pts[max(i-1,0)]);t.normalize()
        out=pts[i]-c;out-=t*out.dot(t);out.normalize();ax=t.cross(out).normalized()
        row=[]
        for j in range(R):
            s=2*math.pi*j/R
            row.append(bm.verts.new(pts[i]+out*(off+rw*math.cos(s))+ax*(ra*math.sin(s))))
        rows.append(row)
    for i in range(M if closed else M-1):
        for j in range(R): bm.faces.new((rows[i][j],rows[(i+1)%M][j],rows[(i+1)%M][(j+1)%R],rows[i][(j+1)%R]))
    m=bpy.data.meshes.new(name);bm.to_mesh(m);bm.free();return m
def resample(pts,n):
    P=np.array([tuple(p) for p in pts]+[tuple(pts[0])]);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]
    t=np.linspace(0,d[-1],n,endpoint=False);return np.stack([np.interp(t,d,P[:,k]) for k in range(3)],1)
def smooth_loop(P,n=3):
    P=np.array(P)
    for _ in range(n): P=(np.roll(P,1,0)+np.roll(P,-1,0)+2*P)/4
    return P
