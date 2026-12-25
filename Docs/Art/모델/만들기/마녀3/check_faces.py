import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
o=bpy.data.objects['Char_Witch']; me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); R0=np.array([v.co[:] for v in o.data.vertices]); V=[v.co for v in me.vertices]; F=[tuple(p.vertices) for p in me.polygons]; bv=BVHTree.FromPolygons(V,F); N=list(o['parts']); cd=Vector((.149,-.977,.151)).normalized(); q=(-cd).to_track_quat('-Z','Y'); rt=q@Vector((1,0,0)); up=q@Vector((0,1,0)); L=Vector((.148,-.554,.819)).normalized(); pp=me.attributes['part'].data; cn=me.corner_normals
for px,py in ((450,770),(450,800),(450,830),(450,870),(540,760),(540,740),(640,650),(655,640),(660,620),(600,720)):
    c=Vector((0,-.05,.80))+cd*5+rt*((px-458)*.00021)-up*((py-500)*.00021); h=bv.ray_cast(c,-cd); f=h[2]; print('LOG',px,py,N[pp[f].value],'rest',R0[list(F[f])].mean(0).round(4),'lit',round(sum(((cn[k].vector) for k in me.polygons[f].loop_indices),Vector()).normalized().dot(L),2),'face',round(h[1].dot(cd),2))
import collections
A=collections.Counter(); K=collections.Counter()
for px in range(-900,1900,14):
    for py in range(-1100,2100,14):
        c=Vector((0,-.05,.80))+cd*5+rt*((px-458)*.00021)-up*((py-500)*.00021); h=bv.ray_cast(c,-cd)
        if h[0]: k=N[pp[h[2]].value]; A[k]+=1; K[k]+=h[1].dot(cd)<0
print('LOG 뒤집힌 면',{k:(K[k],A[k]) for k in A if K[k]})
