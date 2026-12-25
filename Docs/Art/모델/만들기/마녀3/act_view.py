# 미리보기: blender -b q/done.blend -P q/act_view.py -- 나눔 번호 전체 동작이름|test
import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
A=sys.argv[sys.argv.index('--')+1:]; PART,NP,MODE=int(A[0]),int(A[1]),A[2]
src=open('q/toon.py',encoding='utf8').read(); src=src[:src.index("sc.render.engine")]
src=src.replace("A=sys.argv[sys.argv.index('--')+1:]; ","A=['x','"+S+"/q/fx/normal.png']; ").replace("me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); w=bpy.data.objects.new('W',me); sc.collection.objects.link(w)","me=o.data; w=o")
exec(src); from act import *
arm=o.parent; act=Act(arm); fm=me.materials[1]; ti=next(n for n in fm.node_tree.nodes if n.type=='TEX_IMAGE'); IM={}
def setface(n): ti.image=IM.setdefault(n,bpy.data.images.load(f'{S}/q/fx/{n}.png')) if n not in IM else IM[n]
def flat(n,c):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); e=t.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(*[float(x) for x in LIN(hx(c))],1); u=t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0],u.inputs[0]); return m
def box(a,b,c):
    q=bpy.data.meshes.new('b'); x0,y0,z0=a; x1,y1,z1=b; q.from_pydata([(x,y,z) for x in (x0,x1) for y in (y0,y1) for z in (z0,z1)],[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]); q.materials.append(flat('c'+c,c)); ob=bpy.data.objects.new('b',q); sc.collection.objects.link(ob); return ob
tb=box((-1,-.60,.30),(1,-.226,.566),'7D4829'); tb.rotation_euler.z=math.atan2(.149,.977)      # 조리대 (화면에 똑바로 보이게)
from acts import SAND
bun=[]
for z,r,c in ((.010,(.050,.021,.013),'D99A4E'),(.001,(.053,.024,.006),'6FAE3C'),(-.003,(.050,.022,.006),'C8413A'),(-.009,(.050,.021,.010),'E9C07A')):
    m=bpy.data.meshes.new('s'); b_=bmesh.new(); bmesh.ops.create_uvsphere(b_,u_segments=24,v_segments=12,radius=1); b_.to_mesh(m); b_.free(); m.transform(__import__('mathutils').Matrix.Diagonal((*r,1))); m.transform(__import__('mathutils').Matrix.Translation((0,0,z))); m.materials.append(flat('s'+c,c)); m.materials.append(k); q=bpy.data.objects.new('s',m); sc.collection.objects.link(q); d=q.modifiers.new('o','SOLIDIFY'); d.thickness=.0012; d.offset=1; d.use_flip_normals=True; d.use_rim=False; d.material_offset=1; bun.append(q)
def sand(v):
    for q in bun:
        q.hide_render=v is None
        if v: q.location=v[:3]; q.rotation_euler=(0,v[4],0); q.scale=(v[3],)*3
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.36,.50,.25,1)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=.56; sc.render.resolution_x,sc.render.resolution_y=600,620; cam.location=Vector((0,-.03,.785))+cd*5; cam.rotation_euler=(-cd).to_track_quat('-Z','Y').to_euler()
def shoot(f): bpy.context.view_layer.update(); sc.render.filepath=f; bpy.ops.render.render(write_still=True)
if MODE=='test':
    from acts import TEST
    for i,(n,(kw,f)) in enumerate(TEST.items()):
        if i%NP==PART: sand(None); act.set(**kw); setface(f); shoot(f'{S}/q/an/t{i:02d}.png')
else:
    from acts import CLIPS,FPS
    L,fn=CLIPS[MODE]
    STEP=int(A[3]) if len(A)>3 else 1
    for i in range(0,round(L*FPS),STEP):
        if (i//STEP)%NP==PART: kw,f=fn(i/FPS); sand(SAND(i/FPS) if MODE=='eat' else None); act.set(**kw); setface(f); shoot(f'{S}/q/an/{MODE}_{i:04d}.png')
