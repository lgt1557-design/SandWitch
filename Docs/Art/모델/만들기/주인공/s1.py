import bpy,bmesh,numpy as np,math
from mathutils import Vector
S='C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad/'
M='C:/SandWitch/SandWitch_Unity/Docs/Art/모델/'
bpy.ops.wm.open_mainfile(filepath=S+'hero.blend')
body=bpy.data.objects['Char_HeroBody_A']
bpy.ops.import_scene.gltf(filepath=M+'주인공_머리_VARCO.glb')
h=[o for o in bpy.context.selected_objects if o.type=='MESH'][0]
w=h.matrix_world.copy();h.parent=None;h.data.transform(w);h.matrix_world.identity();h.name=h.data.name='Head'
for o in list(bpy.data.objects):
    if o not in(h,body): bpy.data.objects.remove(o)
def co(o):
    a=np.empty(len(o.data.vertices)*3,np.float32);o.data.vertices.foreach_get('co',a);return a.reshape(-1,3)
c=co(h);b=co(body);s=.565
# 목 중심 맞추기
def nc(p,z,t): 
    q=p[(abs(p[:,2]-z)<t)]; return (q[:,:2].min(0)+q[:,:2].max(0))/2,np.ptp(q[:,:2],axis=0)
for z in(-.05,-.1,-.15,-.18,-.21,-.24,-.28): print('@@h',z,[x.round(3) for x in nc(c,z,.004)])
for z in(1.40,1.37,1.35,1.33,1.31,1.30,1.28,1.26,1.24): print('@@b',z,[x.round(3) for x in nc(b[abs(b[:,0])<.2],z,.004)])
c=c*s;c[:,2]+=1.351+.137*s
h.data.vertices.foreach_set('co',c.ravel());h.data.update()
bpy.ops.wm.save_as_mainfile(filepath=S+'s1.blend')
sc=bpy.context.scene;sc.render.engine='BLENDER_WORKBENCH';sc.display.shading.light='STUDIO';sc.display.shading.color_type='OBJECT'
h.color=(1,.3,.2,1);body.color=(.2,.4,1,1);sc.display.shading.show_xray=True;sc.display.shading.xray_alpha=.5
cam=bpy.data.cameras.new('c');k=bpy.data.objects.new('c',cam);sc.collection.objects.link(k);sc.camera=k;cam.type='ORTHO';cam.ortho_scale=.7
sc.render.resolution_x=sc.render.resolution_y=900
for i,d in enumerate([(0,-1,0),(1,0,0)]):
    d=Vector(d);k.location=Vector((0,0,1.45))+d*5;k.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();sc.render.filepath=S+f'a{i}.png';bpy.ops.render.render(write_still=True)
