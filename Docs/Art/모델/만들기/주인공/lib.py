import bpy,bmesh,numpy as np,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S='C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad/'
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def co(o,name='co'):
    a=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get(name,a);return a.reshape(-1,3).astype(np.float64)
def setco(o,c): o.data.vertices.foreach_set('co',c.astype(np.float32).ravel());o.data.update()
def edges(o):
    e=np.empty(len(o.data.edges)*2,np.int32);o.data.edges.foreach_get('vertices',e);return e.reshape(-1,2)
class Lap:
    def __init__(s,o):
        e=edges(o);s.n=len(o.data.vertices);s.a=np.r_[e[:,0],e[:,1]];s.b=np.r_[e[:,1],e[:,0]];s.d=np.maximum(np.bincount(s.a,minlength=s.n),1)
    def avg(s,f):
        if f.ndim==1:return np.bincount(s.a,f[s.b],s.n)/s.d
        return np.stack([np.bincount(s.a,f[s.b,k],s.n)/s.d for k in range(f.shape[1])],1)
    def smooth(s,f,n,w=None,lam=.6):
        if w is not None:
            f=f.copy();I=np.where(w>1e-3)[0]
            if not len(I): return f
            M=np.full(s.n,-1,np.int64);M[I]=np.arange(len(I));e=M[s.a]>=0;a=M[s.a[e]];b=s.b[e]
            U,bi=np.unique(b,return_inverse=True);ii=np.searchsorted(U,I);has=(ii<len(U));has[has]&=U[ii[has]]==I[has]
            d=s.d[I];W=lam*w[I];one=f.ndim==1;F=f[:,None] if one else f
            for k in range(F.shape[1]):
                g=F[U,k].copy();x=F[I,k].copy()
                for _ in range(n):
                    x+=W*(np.bincount(a,g[bi],len(I))/d-x);g[ii[has]]=x[has]
                F[I,k]=x
            return f
        f=f.copy();w=lam if w is None else (lam*w if f.ndim==1 else lam*w[:,None])
        for _ in range(n): f+=w*(s.avg(f)-f)
        return f
def setattr_(o,name,v):
    v=np.asarray(v,np.float32);t='FLOAT' if v.ndim==1 else 'FLOAT_VECTOR'
    if name in o.data.attributes:o.data.attributes.remove(o.data.attributes[name])
    o.data.attributes.new(name,t,'POINT').data.foreach_set('value' if v.ndim==1 else 'vector',v.ravel())
def getattr_(o,name):
    a=o.data.attributes[name];k=1 if a.data_type=='FLOAT' else 3
    v=np.empty(len(a.data)*k,np.float32);a.data.foreach_get('value' if k==1 else 'vector',v);return v.astype(np.float64) if k==1 else v.reshape(-1,3).astype(np.float64)
def vcol(o):
    """면마다 질감을 여러 점에서 읽어 꼭짓점 색으로 평균낸다(sRGB 값)"""
    im=[i for i in bpy.data.images if i in [n.image for m in o.data.materials for n in m.node_tree.nodes if n.type=='TEX_IMAGE'] and i.colorspace_settings.name=='sRGB'][0]
    W,H=im.size;px=np.empty(W*H*4,np.float32);im.pixels.foreach_get(px);px=px.reshape(H,W,4)
    me=o.data;L=len(me.loops);uv=np.empty(L*2,np.float32);me.uv_layers[0].data.foreach_get('uv',uv);uv=uv.reshape(-1,3,2)
    vi=np.empty(L,np.int32);me.loops.foreach_get('vertex_index',vi);vi=vi.reshape(-1,3)
    acc=np.zeros((len(me.vertices),3));cnt=np.zeros(len(me.vertices))
    for bc in [(.8,.1,.1),(.6,.2,.2),(.6,.35,.05),(.6,.05,.35),(.45,.45,.1)]:
        for r in range(3):
            q=np.roll(bc,r);p=(uv*q[None,:,None]).sum(1)
            c=px[np.clip((p[:,1]*H).astype(int),0,H-1),np.clip((p[:,0]*W).astype(int),0,W-1),:3]
            for k in range(3):
                for j in range(3): acc[:,j]+=np.bincount(vi[:,k],c[:,j]*q[k],len(cnt))
                cnt+=np.bincount(vi[:,k],np.full(len(vi),q[k]),len(cnt))
    return acc/cnt[:,None]
def bvh(o): 
    return BVHTree.FromPolygons([v.co for v in o.data.vertices],[p.vertices for p in o.data.polygons])
def studio(objs_hide=()):
    sc=bpy.context.scene;sc.render.engine='BLENDER_WORKBENCH';sh=sc.display.shading;sh.light='STUDIO';sh.color_type='SINGLE';sh.single_color=(.6,.6,.6);sh.show_cavity=True
    cam=bpy.data.cameras.new('c');k=bpy.data.objects.new('c',cam);sc.collection.objects.link(k);sc.camera=k;cam.type='ORTHO';cam.clip_end=50
    sc.render.resolution_x=sc.render.resolution_y=800
    def shot(n,t,d,s):
        d=Vector(d).normalized();k.location=Vector(t)+d*5;k.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=s;sc.render.filepath=S+n;bpy.ops.render.render(write_still=True)
    return shot
