import bpy,bmesh,numpy as np
from mathutils import Vector
S='C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad/'
bpy.ops.wm.open_mainfile(filepath=S+'s1.blend')
h=bpy.data.objects['Head'];b=bpy.data.objects['Char_HeroBody_A']
h.data.transform(__import__('mathutils').Matrix.Translation((-.0237,.028,0)))
for o in(h,b):
    bm=bmesh.new();bm.from_mesh(o.data);n=len(bm.verts);bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-5)
    print('@@',o.name,n,len(bm.verts),'경계',sum(e.is_boundary for e in bm.edges),'비정상',sum(not e.is_manifold for e in bm.edges));bm.to_mesh(o.data);bm.free()
    o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=S+'s2.blend')
b.hide_render=True
sc=bpy.context.scene;sc.render.engine='BLENDER_WORKBENCH';sh=sc.display.shading;sc.view_settings.view_transform='Standard'
cam=bpy.data.cameras.new('c');k=bpy.data.objects.new('c',cam);sc.collection.objects.link(k);sc.camera=k;cam.type='ORTHO'
sc.render.resolution_x=sc.render.resolution_y=1000
# 눈금
import math
g=bpy.data.materials.new('g');g.diffuse_color=(0,1,1,1)
def line(p,q):
    m=bpy.data.meshes.new('l');o=bpy.data.objects.new('l',m);w=.00012;d=Vector((w,0,0)) if p[0]==q[0] else Vector((0,0,w))
    p,q=Vector(p),Vector(q);m.from_pydata([p-d,p+d,q+d,q-d],[],[(0,1,2,3)]);m.materials.append(g);sc.collection.objects.link(o);return o
L=[]
for i in range(-12,13): L.append(line((i*.01,-.6,1.3),(i*.01,-.6,1.7)))
for i in range(30,71): L.append(line((-.15,-.6,1+i*.01),(.15,-.6,1+i*.01)))
def shot(n,x,z,s):
    k.location=(x,-2,z);k.rotation_euler=(math.pi/2,0,0);cam.ortho_scale=s;sc.render.filepath=S+n;bpy.ops.render.render(write_still=True)
sh.light='FLAT';sh.color_type='TEXTURE'
shot('e0.png',-.05,1.545,.1);shot('e1.png',.05,1.545,.1);shot('e2.png',0,1.43,.12)
