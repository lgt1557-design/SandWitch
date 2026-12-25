# 모양과 색 그림은 그대로 두고 법선과 그늘 색만 바꾼 시험
import bpy, math, numpy as np
from mathutils import Vector
S=r'C:/Users/user/AppData/Local/Temp/claude/s/292480830081/scratchpad'
o=bpy.data.objects['Char_Witch']; bpy.context.view_layer.update()
flat=bpy.data.images['T_Witch_Color']; H=flat.size[0]; px=np.empty(H*H*4,np.float32); flat.pixels.foreach_get(px); px=px.reshape(H,H,4)[...,:3]
me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); n=len(me.vertices); w=bpy.data.objects.new('W',me); sc=bpy.context.scene; sc.collection.objects.link(w)
for q in sc.objects: q.hide_render = q is not w
P=np.array([v.co[:] for v in me.vertices]); N0=np.array([l.vector[:] for l in me.corner_normals]); LV=np.array([l.vertex_index for l in me.loops]); E=np.array([e.vertices[:] for e in me.edges])
uv=np.empty(len(LV)*2,np.float32); me.uv_layers.active.data.foreach_get('uv',uv); uv=uv.reshape(-1,2); mid=np.repeat(uv.reshape(-1,3,2).mean(1),3,0)*.4+uv*.6; c=px[(mid[:,1]*H).astype(int)%H,(mid[:,0]*H).astype(int)%H]
C=np.array([[int(h[i:i+2],16)/255 for i in (0,2,4)] for h in ('2C2B2D','F8DA9E','FDE0CF','CB3E3C','FCECD8','E8B53C','F9CFB6')]); Z=np.abs(c[:,None]-C[None]).sum(-1).argmin(1)
vz=np.zeros((n,7)); np.add.at(vz,(LV,Z),1); vz=vz.argmax(1); VN=np.zeros((n,3)); np.add.at(VN,LV,N0); nz=lambda a:a/np.maximum(np.linalg.norm(a,axis=1),1e-9)[:,None]; VN=nz(VN)
same=E[vz[E[:,0]]==vz[E[:,1]]]
def avg(a,it):
    for _ in range(it): b=a.copy(); np.add.at(b,same[:,0],a[same[:,1]]); np.add.at(b,same[:,1],a[same[:,0]]); a=nz(b)
    return a
SM=avg(VN,40)
face=(vz==2)&(P[:,2]>.72)&(P[:,1]<-.02)&(abs(P[:,0])<.075); lo,hi=np.percentile(P[face],[2,98],axis=0); ctr=np.array([0,hi[1]+.03,(lo[2]+hi[2])/2+.0]); rad=np.array([.085,.10,.17]); FN=nz((P-ctr)/rad**2)      # 얼굴: 큰 달걀 모양의 방향을 빌려 온다
SM[face]=FN[face]; ear=vz==6; SM[ear]=nz(SM[ear]*.3+np.array([0,-1,.5]))
print('LOG',face.sum(),lo.round(3),hi.round(3),np.bincount(vz))
L=Vector((.148,-.554,.819)).normalized(); cd=Vector((.149,-.977,.151)).normalized()
def lay(nm,a): at=me.attributes.new(nm,'FLOAT_VECTOR','CORNER'); at.data.foreach_set('vector',a.astype(np.float32).ravel())
lay('nA',N0); lay('nB',SM[LV])
warm=np.array([(.62,.62,.72),(.86,.70,.55),(.95,.77,.72),(.66,.50,.55),(.86,.78,.76),(.80,.62,.50),(.92,.72,.66)])[vz][LV]; lay('sB',warm); lay('sA',np.tile([.66,.67,.77],(len(LV),1)))
edge=np.where(face[LV],-.05,.0); fe=np.stack([np.where((vz==2)[LV],.05,.2),edge+.0,edge*0],1); lay('ed',fe)
im=bpy.data.images.load(S+'/cmp/T_mix.png')
def mat(nk,sk,ei):
    m=bpy.data.materials.new(nk+sk); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); K=t.nodes.new; J=t.links.new
    A=lambda k:(lambda a:(setattr(a,'attribute_name',k),a)[1])(K('ShaderNodeAttribute'))
    d=K('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; d.inputs[1].default_value=L; J(A(nk).outputs['Vector'],d.inputs[0]); sp=K('ShaderNodeSeparateXYZ'); J(A('ed').outputs['Vector'],sp.inputs[0])
    g=K('ShaderNodeMath'); g.operation='GREATER_THAN'; J(d.outputs['Value'],g.inputs[0]); J(sp.outputs[ei],g.inputs[1])
    tx=K('ShaderNodeTexImage'); tx.image=im; mu=K('ShaderNodeVectorMath'); mu.operation='MULTIPLY'; sr=K('ShaderNodeVectorMath'); sr.operation='MULTIPLY'; J(tx.outputs[0],sr.inputs[0]); J(A(sk).outputs['Vector'],sr.inputs[1])
    mx=K('ShaderNodeMix'); mx.data_type='RGBA'; J(g.outputs[0],mx.inputs[0]); J(sr.outputs[0],mx.inputs[6]); J(tx.outputs[0],mx.inputs[7]); e=K('ShaderNodeEmission'); u=K('ShaderNodeOutputMaterial'); J(mx.outputs[2],e.inputs[0]); J(e.outputs[0],u.inputs[0]); return m
k=bpy.data.materials.new('ink'); k.use_nodes=True; q=k.node_tree; q.nodes.clear(); e2=q.nodes.new('ShaderNodeEmission'); e2.inputs[0].default_value=(.011,.007,.004,1); u2=q.nodes.new('ShaderNodeOutputMaterial'); q.links.new(e2.outputs[0],u2.inputs[0]); k.use_backface_culling=True
md=w.modifiers.new('ol','SOLIDIFY'); md.thickness=.0017; md.offset=1; md.use_flip_normals=True; md.use_rim=False; md.material_offset=1
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=False; wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.36,.36,.36,1)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=.46; sc.render.resolution_x=1000; sc.render.resolution_y=1200; cam.location=Vector((0,-.03,.79))+cd*5; cam.rotation_euler=(-cd).to_track_quat('-Z','Y').to_euler()
for nm,a in (('1',('nA','sA',0)),('2',('nB','sA',1)),('3',('nB','sB',1))):
    me.materials.clear(); me.materials.append(mat(*a)); me.materials.append(k); sc.render.filepath=f'{S}/cmp/poc{nm}.png'; bpy.ops.render.render(write_still=True)
