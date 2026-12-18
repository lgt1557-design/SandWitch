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
