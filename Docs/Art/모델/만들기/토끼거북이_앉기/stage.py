# 미리보기용 무대: 게임과 같은 카메라(높이 2.75m, 18.9도 아래, 시야 35도), 14도 기운 조리대, 게임과 같은 두 단 명암과 외곽선
import bpy, math, os, sys
from mathutils import Matrix, Vector
HERE=os.path.dirname(os.path.abspath(__file__)); ART=os.path.abspath(HERE+'/../../..'); CHAR=os.path.abspath(ART+'/../../Assets/_Project/Art/Characters')
def bring(kind,folder=ART+'/모델'):
    '''뼈대 파일에서 토끼나 거북이를 불러온다'''
    n={'토끼':'Hare','거북이':'Turtle'}[kind]
    with bpy.data.libraries.load(f'{folder}/{kind}_뼈대.blend') as (a,b): b.objects=[f'Rig_{n}',f'Char_{n}']; b.actions=list(a.actions)
    for o in b.objects: bpy.context.scene.collection.objects.link(o)
    rig,mesh=b.objects; rig.animation_data.action=None
    toon(mesh,[f'{CHAR}/{n}/T_{n}_Color.png',f'{CHAR}/{n}/T_{n}_Face_Normal.png']); return rig,mesh
def emit(name,color,tex=None,shade=(.66,.67,.77),edge=.2):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; L=t.links.new
    e=N('ShaderNodeEmission'); u=N('ShaderNodeOutputMaterial'); L(e.outputs[0],u.inputs[0])
    if shade is None: e.inputs[0].default_value=(*color,1); m.use_backface_culling=True; return m
    d=N('ShaderNodeBsdfDiffuse'); s=N('ShaderNodeShaderToRGB'); r=N('ShaderNodeValToRGB'); r.color_ramp.interpolation='CONSTANT'; r.color_ramp.elements[0].color=(*shade,1); r.color_ramp.elements[1].position=edge; r.color_ramp.elements[1].color=(1,1,1,1)
    x=N('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; L(d.outputs[0],s.inputs[0]); L(s.outputs[0],r.inputs[0]); L(r.outputs[0],x.inputs[7])
    y=N('ShaderNodeMix'); y.data_type='RGBA'; y.blend_type='MULTIPLY'; y.inputs[0].default_value=1; y.inputs[7].default_value=(*color,1); y.inputs[6].default_value=(1,1,1,1)
    if tex: i=N('ShaderNodeTexImage'); i.image=bpy.data.images.load(tex,check_existing=True); L(i.outputs[0],y.inputs[6])
    L(y.outputs[2],x.inputs[6]); L(x.outputs[2],e.inputs[0]); return m
def outline(o,w):
    o.data.materials.append(bpy.data.materials.get('ink') or emit('ink',(.011,.007,.004),shade=None)); n=len(o.data.materials)-1
    m=o.modifiers.new('선','SOLIDIFY'); m.thickness=w; m.offset=1; m.use_flip_normals=True; m.use_rim=False; m.material_offset=n; return m
def toon(o,tex,w=.0062):
    for i,t in enumerate(tex): o.data.materials[i]=emit(os.path.basename(t),(1.13,1.09,1.03),t)
    outline(o,w)
def shape(name,verts,faces,color,w=.006,bevel=0):
    me=bpy.data.meshes.new(name); me.from_pydata(verts,[],faces); me.materials.append(emit(name,color)); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    if bevel: b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=3
    outline(o,w); return o
def sandwich():
    '''미리보기용 임시 샌드위치 (게임에서는 게임의 샌드위치를 쓴다). 가로 0.17m쯤의 네모난 것'''
    root=bpy.data.objects.new('Food',None); bpy.context.scene.collection.objects.link(root)
    for n,z,h,s,c in(('빵1',-.034,.028,1,(.78,.45,.14)),('고기',-.012,.014,1.05,(.75,.16,.13)),('치즈',.001,.010,1.09,(1,.62,.05)),('야채',.012,.012,1.14,(.24,.60,.08)),('빵2',.034,.030,1,(.78,.45,.14))):
        x,y,z0,z1=.085*s,.05*s,z-h/2,z+h/2; v=[(a*x,b*y,k) for k in(z0,z1) for a,b in((-1,-1),(1,-1),(1,1),(-1,1))]
        o=shape(n,v,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c,.004,.007); o.parent=root
    return root
def setup(w,h,transparent=True):
    sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=transparent; sc.render.image_settings.color_mode='RGBA'; sc.render.resolution_x,sc.render.resolution_y=w,h; sc.render.fps=30; sc.eevee.taa_render_samples=16
    s=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); s.data.energy=3; s.data.use_shadow=False; s.rotation_euler=(math.radians(50),0,math.radians(150)); sc.collection.objects.link(s)
    wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(0,0,0,1)
    c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera=c; c.data.clip_start=.05; return c,s
def look(cam,at,pitch,yaw,scale):
    '''at을 yaw 방향(0이면 등 뒤)에서 pitch도 내려다본다. 원근 없이'''
    a,p=math.radians(yaw),math.radians(pitch); d=Vector((math.sin(a)*math.cos(p),math.cos(a)*math.cos(p),math.sin(p))); cam.data.type='ORTHO'; cam.data.ortho_scale=scale; cam.location=Vector(at)+d*8; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
def game(cam,x0,y0,x1,y1,zoom=1):
    '''게임 화면(1920x1080)과 똑같은 카메라로 x0,y0(왼쪽 위)부터 x1,y1까지만 찍는다. 화면 오른쪽이 -x'''
    r=bpy.context.scene.render; r.resolution_x,r.resolution_y=1920,1080; r.resolution_percentage=100*zoom; r.use_border=r.use_crop_to_border=True
    r.border_min_x,r.border_max_x,r.border_min_y,r.border_max_y=x0/1920,x1/1920,1-y1/1080,1-y0/1080
    cam.data.type='PERSP'; cam.data.sensor_fit='VERTICAL'; cam.data.angle=math.radians(35); cam.location=(0,0,2.75); cam.rotation_euler=Vector((0,-math.cos(math.radians(18.9)),-math.sin(math.radians(18.9)))).to_track_quat('-Z','Y').to_euler()
def spot(px,py,far=3.7):
    '''화면의 점(왼쪽 위가 0,0)에 보이는, 카메라에서 앞으로 far만큼 떨어진 자리'''
    k=math.tan(math.radians(17.5))/540; a=math.radians(18.9); f=Vector((0,-math.cos(a),-math.sin(a))); u=Vector((0,-math.sin(a),math.cos(a))); return Vector((0,0,2.75))+far*(f+Vector((-1,0,0))*(px-960)*k+u*(540-py)*k)
def shot(f): bpy.context.scene.render.filepath=f; bpy.ops.render.render(write_still=True)
