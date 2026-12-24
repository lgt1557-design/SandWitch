import bpy, sys, math
from mathutils import Vector
out=sys.argv[-1]; sc=bpy.context.scene; o=bpy.data.objects['Char_Witch']; img=bpy.data.images['T_Witch_Color']
m=bpy.data.materials.new('toon'); m.use_nodes=True; n=m.node_tree; n.nodes.clear(); L=n.links.new; N=n.nodes.new
tx=N('ShaderNodeTexImage'); tx.image=img; d=N('ShaderNodeBsdfDiffuse'); s2=N('ShaderNodeShaderToRGB'); r=N('ShaderNodeValToRGB'); r.color_ramp.interpolation='CONSTANT'
r.color_ramp.elements[0].color=(.56,.52,.60,1); r.color_ramp.elements[1].position=.10; r.color_ramp.elements[1].color=(1.0,1.0,1.0,1)
mx=N('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
g=N('ShaderNodeBrightContrast'); hs=N('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value=1; hs.inputs['Value'].default_value=1
e=N('ShaderNodeEmission'); u=N('ShaderNodeOutputMaterial')
L(d.outputs[0],s2.inputs[0]); L(s2.outputs[0],r.inputs[0]); L(tx.outputs[0],hs.inputs['Color']); L(hs.outputs[0],mx.inputs[6]); L(r.outputs[0],mx.inputs[7]); L(mx.outputs[2],e.inputs[0]); L(e.outputs[0],u.inputs[0])
k=bpy.data.materials.new('ink'); k.use_nodes=True; q=k.node_tree; q.nodes.clear(); e2=q.nodes.new('ShaderNodeEmission'); e2.inputs[0].default_value=(.011,.007,.004,1); u2=q.nodes.new('ShaderNodeOutputMaterial'); q.links.new(e2.outputs[0],u2.inputs[0]); k.use_backface_culling=True
o.data.materials.clear(); o.data.materials.append(m); o.data.materials.append(k)
for p in o.data.polygons: p.use_smooth=True
md=o.modifiers.new('ol','SOLIDIFY'); md.thickness=.0017; md.offset=1; md.use_flip_normals=True; md.use_rim=False; md.material_offset=1
su=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); su.data.energy=3; su.rotation_euler=(math.radians(68),0,math.radians(-14)); su.data.use_shadow=False; sc.collection.objects.link(su)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0,0,0,1)
ids=[i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=.56; sc.render.resolution_x=sc.render.resolution_y=1000
for nm,a,u,C,z in (('k1',0,5,(0,-.05,.775),.20),('k2',35,5,(0.02,-.05,.775),.20),('k3',80,5,(0,-.05,.775),.20)):
    a,u=math.radians(a),math.radians(u); dd=Vector((math.sin(a)*math.cos(u),-math.cos(a)*math.cos(u),math.sin(u))); cam.data.ortho_scale=z; cam.location=Vector(C)+dd*5; cam.rotation_euler=(-dd).to_track_quat('-Z','Y').to_euler(); su.rotation_euler=(math.radians(68),0,a+math.radians(-14)); sc.render.filepath=f'{out}/{nm}.png'; bpy.ops.render.render(write_still=True)

import numpy as np
W_=img.size[0]; px=np.empty(W_*W_*4,np.float32); img.pixels.foreach_get(px); px=px.reshape(W_,W_,4); me=o.data; uv=me.uv_layers.active.data
sk=np.array([253,224,207])/255; s2_=np.array([.97,.80,.70]); keep=[]
import bmesh
bm=bmesh.new(); bm.from_mesh(me); ul=bm.loops.layers.uv.active; kill=[]
for f in bm.faces:
    q=sum((l[ul].uv for l in f.loops),f.loops[0][ul].uv*0)/len(f.loops); c=px[int(q.y*W_)%W_,int(q.x*W_)%W_,:3]
    if not(abs(c-sk).max()<.12 or c[0]<.25): kill.append(f)
    elif c[0]<.25 and f.calc_center_median().z>.83: kill.append(f)
bmesh.ops.delete(bm,geom=kill,context='FACES'); bm.to_mesh(me); bm.free()
for nm,a,u,C,z in (('g1',0,5,(0,-.05,.775),.20),('g2',35,5,(0.02,-.05,.775),.20),('g3',80,5,(0,-.05,.775),.20)):
    a,u=math.radians(a),math.radians(u); dd=Vector((math.sin(a)*math.cos(u),-math.cos(a)*math.cos(u),math.sin(u))); cam.data.ortho_scale=z; cam.location=Vector(C)+dd*5; cam.rotation_euler=(-dd).to_track_quat('-Z','Y').to_euler(); su.rotation_euler=(math.radians(68),0,a+math.radians(-14)); sc.render.filepath=f'{out}/{nm}.png'; bpy.ops.render.render(write_still=True)
