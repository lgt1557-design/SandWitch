# 가까이 찍기: -- out prefix mode(tex|cls|clay)
import bpy, sys, math, numpy as np
from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; out,pre,mode=A[:3]; o=bpy.data.objects[A[3] if len(A)>3 else 'Char_Witch_High']
for q in bpy.data.objects: q.hide_render = q is not o
sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; s=sc.display.shading; s.light='FLAT' if mode!='clay' else 'STUDIO'; s.color_type={'tex':'TEXTURE','cls':'VERTEX','clay':'SINGLE'}[mode]; s.show_cavity=mode=='clay'; sc.view_settings.view_transform='Standard'
sc.render.resolution_x=sc.render.resolution_y=700; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'
dz=float(A[4]) if len(A)>4 else 0
for i,(a,u,C,w) in enumerate(((0,5,(0,0,.20),.17),(35,10,(.03,0,.20),.17),(0,3,(.07,-.1,.285),.10),(60,10,(.06,0,.285),.12),(0,25,(0,0,.40),.30),(60,35,(0,0,.40),.30),(180,20,(0,0,.38),.34),(-40,30,(-.06,0,.19),.20))):
    a,u=math.radians(a),math.radians(u); d=Vector((math.sin(a)*math.cos(u),-math.cos(a)*math.cos(u),math.sin(u))); cam.location=Vector(C)+Vector((0,0,dz))+d*3; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); cam.data.ortho_scale=w; sc.render.filepath=f'{out}/{pre}{i}.png'; bpy.ops.render.render(write_still=True)
