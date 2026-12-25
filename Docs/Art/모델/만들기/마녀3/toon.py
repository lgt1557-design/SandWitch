# 앉힌 자세를 두 단 명암 + 외곽선으로 그린다 (게임 카메라 방향)
import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
A=sys.argv[sys.argv.index('--')+1:]; o=bpy.data.objects['Char_Witch']; bpy.context.view_layer.update(); sc=bpy.context.scene
me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); w=bpy.data.objects.new('W',me); sc.collection.objects.link(w)
for q in sc.objects: q.hide_render=q is not w
CN=list(o['cols']); C=np.empty(len(me.polygons),np.int32); me.attributes['col'].data.foreach_get('value',C)
LIN=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
SH=dict(black='1B1A20',hair='D9AE6C',skin='F2BFA4',red='8E2530',cream='DCC4AE',gold='B27F28',ear='EBAE90',ink='1C130E',liner='A32B2F',hairin='D6AC68')
L=Vector((.148,-.554,.819)).normalized(); cd=Vector((.149,-.977,.151)).normalized()
at=me.attributes.new('cA','FLOAT_COLOR','CORNER'); bt=me.attributes.new('cB','FLOAT_COLOR','CORNER'); K=np.repeat(C,3); a=lambda D:np.c_[np.array([LIN(hx(D[n])) for n in CN])[K],np.ones(len(K))].astype(np.float32).ravel()
at.data.foreach_set('color',a(COL)); bt.data.foreach_set('color',a(SH))
def mat(tex=None):
    m=bpy.data.materials.new('t'); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; J=t.links.new
    g=N('ShaderNodeNewGeometry'); d=N('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; d.inputs[1].default_value=L; J(g.outputs['Normal'],d.inputs[0]); h=N('ShaderNodeMath'); h.operation='GREATER_THAN'; J(d.outputs['Value'],h.inputs[0]); h.inputs[1].default_value=.05 if tex else .12
    x=N('ShaderNodeAttribute'); x.attribute_name='cA'; y=N('ShaderNodeAttribute'); y.attribute_name='cB'; mx=N('ShaderNodeMix'); mx.data_type='RGBA'; J(h.outputs[0],mx.inputs[0]); J(y.outputs[0],mx.inputs[6]); J(x.outputs[0],mx.inputs[7]); out=mx.outputs[2]
    if tex:
        ti=N('ShaderNodeTexImage'); ti.image=bpy.data.images.load(tex); s2=N('ShaderNodeMix'); s2.data_type='RGBA'; s2.blend_type='MIX'; J(ti.outputs[1],s2.inputs[0]); J(out,s2.inputs[6]); J(ti.outputs[0],s2.inputs[7]); out=s2.outputs[2]
        uv=N('ShaderNodeUVMap'); uv.uv_map='UV'; J(uv.outputs[0],ti.inputs[0])
    e=N('ShaderNodeEmission'); u=N('ShaderNodeOutputMaterial'); J(out,e.inputs[0]); J(e.outputs[0],u.inputs[0]); return m

def tmat():
    m=mat(); t=m.node_tree; N=t.nodes.new; mx=next(n for n in t.nodes if n.type=='MIX')
    for f,s in (('Color',7),('Shade',6)): ti=N('ShaderNodeTexImage'); ti.image=bpy.data.images.load(S+'/q/T_'+f+'.png'); uv=N('ShaderNodeUVMap'); uv.uv_map='UV'; t.links.new(uv.outputs[0],ti.inputs[0]); t.links.new(ti.outputs[0],mx.inputs[s])
    return m
me.materials.clear(); me.materials.append(tmat()); face=A[1] if len(A)>1 else None; me.materials.append(mat(face) if face else me.materials[0])
k=bpy.data.materials.new('ink'); k.use_nodes=True; q=k.node_tree; q.nodes.clear(); e2=q.nodes.new('ShaderNodeEmission'); e2.inputs[0].default_value=(.011,.007,.004,1); u2=q.nodes.new('ShaderNodeOutputMaterial'); q.links.new(e2.outputs[0],u2.inputs[0]); k.use_backface_culling=True; me.materials.append(k); me.materials.append(k)
P=np.empty(len(me.polygons),np.int32); me.attributes['part'].data.foreach_get('value',P); me.polygons.foreach_set('material_index',(P==0).astype(np.int32) if face else np.zeros(len(P),np.int32))
md=w.modifiers.new('ol','SOLIDIFY'); md.thickness=.0010; md.offset=1; md.use_flip_normals=True; md.use_rim=False; md.material_offset=2
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.36,.36,.36,1)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'
for nm,ct,sz,d,(rx,ry) in (('a',(0,-.03,.79),.50,cd,(1100,1200)),('b',(0,-.05,.80),.21,cd,(1100,1200)),('c',(-.03,-.05,.84),.10,cd,(1100,1200))):
    cam.data.ortho_scale=sz; sc.render.resolution_x,sc.render.resolution_y=rx,ry; cam.location=Vector(ct)+d*5; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f'{S}/q/{A[0]}_{nm}.png'; bpy.ops.render.render(write_still=True)
import subprocess; subprocess.run(['ffmpeg','-v','error','-y',*sum([['-i',f'{S}/q/{A[0]}_{n}.png'] for n in 'abc'],[]),'-filter_complex','hstack=3,scale=2000:-1','-frames:v','1',f'{S}/q/{A[0]}.png'])
