# blender -b [뼈대.blend] -P ex.py -- <scratch> <이름> <low|raw>  : 눈·입을 굽고 앉힌 자세로 굳혀 FBX와 그림으로 낸다
import bpy, sys, math, json, numpy as np
from mathutils import Matrix, Vector
S, NAME, KIND = sys.argv[sys.argv.index('--')+1:][:3]
RT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"; BIG=1.08; PIV=Vector((0,0,.722)); HN='mixamorig:Head'
if KIND == 'raw':
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=RT+r'\마녀_VARCO_뼈대.glb')
    arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); o=next(o for o in bpy.data.objects if o.type=='MESH' and o.vertex_groups); arm.animation_data_clear()
    src=open(RT+r'\만들기\마녀2\n5_rig.py',encoding='utf-8').read()
    exec(src[src.index("F = ['Thumb'"):src.index("ss = lambda")])
    exec(src[src.index("B = lambda n"):src.index("# 원본의 망토는 끝단이")])
    img=next(i for i in bpy.data.images if i.size[0]>0)
    J=json.load(open(S+'/cmp/face.json')); P=PIV+(Vector(J['p'])-PIV)/BIG; U=J['u']/BIG; R=Matrix(J['r'])
else:
    arm=bpy.data.objects['Rig_Witch']; o=bpy.data.objects['Char_Witch']; img=bpy.data.images['T_Witch_Color']; bpy.context.view_layer.update()
    M=arm.pose.bones[HN].matrix @ arm.data.bones[HN].matrix_local.inverted(); e=math.radians(5); d=Vector((0,-math.cos(e),math.sin(e))); up=Vector((0,math.sin(e),math.cos(e)))
    C=Vector((0,-.03,.76))+up*(500-430)*.00062; Mi=M.inverted(); P=Mi@C; Q=Mi.to_3x3(); R=Matrix((Q@Vector((1,0,0)),Q@up,Q@d)); U=.70*.00062
    json.dump({'p':P[:],'u':U,'r':[r[:] for r in R]},open(S+'/cmp/face.json','w')) if NAME=='low' else None
if NAME=='mix':      # 정리한 색 위에 원본 색 그림의 밝고 어두운 결만 되살린다
    ld=lambda n: np.load(f'{S}/hi/b_{n}.npy')[::-1]
    c=ld('col'); a1=ld('a1'); a2=ld('a2'); Z=np.concatenate([a1,(1-a1.sum(-1)-a2.sum(-1))[...,None],a2],-1).argmax(-1); on=ld('ins').any(-1)      # BLACK HAIR SKIN RED CREAM GOLD EAR
    px=np.empty(4096*4096*4,np.float32); img.pixels.foreach_get(px); px=px.reshape(4096,4096,4); lum=c.mean(-1); hue=c/np.maximum(lum,.02)[...,None]
    for k,(lo_,hi_,g) in {0:(.72,1.55,.9),1:(.74,1.10,1.0),2:(.90,1.04,.5),3:(.75,1.12,.7),4:(.80,1.06,.8),5:(.6,1.2,.8),6:(.80,1.08,.8)}.items():
        m=on&(Z==k)
        if m.sum()<100: continue
        md=np.median(lum[m]); hm=np.median(hue[m][::7],0); r=np.clip((lum[m]/md)**g,lo_,hi_); d=np.abs(hue[m]-hm).max(-1); w=np.clip((.40-d)/.20,0,1) if k else np.clip((.25-lum[m])/.08,0,1)
        # 붉은 띠의 분홍 번짐처럼 다른 색이 섞인 자리는 정리한 색 그대로 둔다
        px[m,:3]=np.clip(px[m,:3]*(1+(r-1)*w)[:,None],0,1); print('LOG zone',k,round(float(md),3),np.percentile(r,[5,50,95]).round(2),round(float(w.mean()),2))
    img.pixels.foreach_set(px.ravel()); img.update()
print('LOG face',[round(v,4) for v in P],U)
sc=bpy.context.scene; bpy.context.view_layer.objects.active=o
for q in bpy.context.selected_objects: q.select_set(False)
o.hide_render=False; o.hide_set(False); o.select_set(True); arm.data.pose_position='REST'; bpy.context.view_layer.update()
m=bpy.data.materials.new('w'); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; L=t.links.new
base=N('ShaderNodeTexImage'); base.image=img; geo=N('ShaderNodeNewGeometry'); dec=N('ShaderNodeTexImage'); dec.image=bpy.data.images.load(S+'/cmp/decal.png'); dec.extension='CLIP'; dec.image.alpha_mode='CHANNEL_PACKED'
sub=N('ShaderNodeVectorMath'); sub.operation='SUBTRACT'; sub.inputs[1].default_value=P; L(geo.outputs['Position'],sub.inputs[0])
def dot(v,a): n=N('ShaderNodeVectorMath'); n.operation='DOT_PRODUCT'; n.inputs[1].default_value=a; L(v,n.inputs[0]); return n.outputs['Value']
def mth(op,a,b): n=N('ShaderNodeMath'); n.operation=op; L(a,n.inputs[0]); (L(b,n.inputs[1]) if hasattr(b,'links') else setattr(n.inputs[1],'default_value',b)); return n.outputs[0]
cx=N('ShaderNodeCombineXYZ'); L(mth('ADD',mth('DIVIDE',dot(sub.outputs[0],R[0]),U*1536),460/1536),cx.inputs[0]); L(mth('ADD',mth('DIVIDE',dot(sub.outputs[0],R[1]),U*1152),1-440/1152),cx.inputs[1]); L(cx.outputs[0],dec.inputs[0])
# 앞을 보는 얼굴 면에만. 앞머리(살보다 노란 색)에는 그리지 않는다
sep=N('ShaderNodeSeparateColor'); L(base.outputs[0],sep.inputs[0]); skin=mth('GREATER_THAN',sep.outputs['Blue'],.47)
fa=mth('MULTIPLY',mth('MULTIPLY',dec.outputs[1],mth('GREATER_THAN',dot(geo.outputs['Normal'],R[2]),.25)),skin)
mx=N('ShaderNodeMix'); mx.data_type='RGBA'; L(fa,mx.inputs[0]); L(base.outputs[0],mx.inputs[6]); L(dec.outputs[0],mx.inputs[7])
em=N('ShaderNodeEmission'); out=N('ShaderNodeOutputMaterial'); L(mx.outputs[2],em.inputs[0]); L(em.outputs[0],out.inputs[0])
im=bpy.data.images.new('T',4096,4096); b0=np.empty(4096*4096*4,np.float32); img.pixels.foreach_get(b0); im.pixels.foreach_set(b0); sc.render.bake.use_clear=False; tn=N('ShaderNodeTexImage'); tn.image=im; t.nodes.active=tn; o.data.materials.clear(); o.data.materials.append(m)
sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.render.bake.margin=4; sc.render.bake.use_selected_to_active=False; bpy.ops.object.bake(type='EMIT')
im.filepath_raw=f'{S}/cmp/T_{NAME}.png'; im.file_format='PNG'; im.save()
def out_(nm):
    bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(o.matrix_world); n=bpy.data.objects.new(nm,me); sc.collection.objects.link(n)
    for q in bpy.context.selected_objects: q.select_set(False)
    n.select_set(True); bpy.context.view_layer.objects.active=n; print('LOG',nm,len(me.vertices),sum(len(p.vertices)-2 for p in me.polygons),[round(max(v.co[i] for v in me.vertices),3) for i in range(3)])
    bpy.ops.export_scene.fbx(filepath=f'{S}/cmp/W_{nm}.fbx',use_selection=True,object_types={'MESH'},bake_anim=False,mesh_smooth_type='FACE',axis_forward='-Z',axis_up='Y',use_triangles=False)
if KIND=='raw': out_('rawT')
arm.data.pose_position='POSE'; out_(NAME)
