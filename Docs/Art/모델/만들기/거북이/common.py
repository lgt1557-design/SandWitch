import bpy, numpy as np
def co(me): a=np.empty(len(me.vertices)*3,'f'); me.vertices.foreach_get('co',a); return a.reshape(-1,3).astype('d')
def put(me,P): me.vertices.foreach_set('co',P.astype('f').ravel()); me.update()
def remesh(o,size):
    m=o.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=size; m.use_smooth_shade=True
    bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='r')
def relax(me,free,n):
    P=co(me); E=np.empty(len(me.edges)*2,'i'); me.edges.foreach_get('vertices',E); E=E.reshape(-1,2); E=E[free[E].any(1)]
    ids=np.unique(E); m=np.full(len(P),-1); m[ids]=np.arange(len(ids)); e=m[E]; Q=P[ids]; f=free[ids]; deg=np.bincount(e.ravel(),minlength=len(ids))[:,None]
    for _ in range(n): Q[f]=(np.stack([np.bincount(e[:,0],Q[e[:,1],k],len(ids))+np.bincount(e[:,1],Q[e[:,0],k],len(ids)) for k in range(3)],1)/deg)[f]
    P[ids]=Q; put(me,P)
# 등딱지: 가운데, 옆·위아래 반지름, 볼록함, 테두리 굵기
SHELL=dict(y=.055,z=.408,rx=.232,rz=.250,depth=.170,rim=.026)
# 머리: 가운데와 옆·앞뒤·위아래 반지름
HEAD=dict(y=-.050,z=.832,rx=.203,ry=.178,rz=.198)
