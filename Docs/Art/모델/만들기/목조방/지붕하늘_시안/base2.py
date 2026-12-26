# 지금 게임의 방·숲·마녀를 Blender로 그대로 옮긴다 (읽기만). 좌표: x=화면 오른쪽, y=카메라 앞, z=높이
import bpy, re, math, struct
import numpy as np
from mathutils import Vector, Matrix, Quaternion
P='C:/SandWitch/SandWitch_Unity/'; ART=P+'Assets/_Project/Art/'
SUN=Vector((0.2868,-0.4967,0.8192)).normalized()
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
lin=lambda c: tuple(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in c)
U2R=lambda p: np.stack([-19.9-p[:,0], -12.75-p[:,2], p[:,1]],1)
B2U=lambda v: np.stack([-v[:,0], v[:,2], -v[:,1]],1)
IMGS={}
def image(path):
    if path not in IMGS: IMGS[path]=bpy.data.images.load(path)
    return IMGS[path]
def toon(name, tex=None, base=(1,1,1), litc=(1,1,1), shade=(.8322835,.78577685,.78577685), edge=.15, shadow=.8, shadetex=None, backcull=False):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N,L=t.nodes.new,t.links.new
    m.use_backface_culling=backcull
    def mth(op,a,b):
        q=N('ShaderNodeMath'); q.operation=op
        for i,x in enumerate((a,b)):
            if isinstance(x,(int,float)): q.inputs[i].default_value=x
            else: L(x,q.inputs[i])
        return q.outputs[0]
    def mix(kind,f,a,b):
        q=N('ShaderNodeMix'); q.data_type,q.blend_type='RGBA',kind
        for i,x in ((0,f),(6,a),(7,b)):
            if hasattr(x,'is_output'): L(x,q.inputs[i])
            else: q.inputs[i].default_value=x
        return q.outputs[2]
    if tex:
        n=N('ShaderNodeTexImage'); n.image=image(tex); col=n.outputs[0]
        col=mix('MULTIPLY',1.0,col,(*lin(base),1))
    else: col=(*lin(base),1)
    geo,dot=N('ShaderNodeNewGeometry'),N('ShaderNodeVectorMath'); dot.operation='DOT_PRODUCT'; dot.inputs[1].default_value=SUN; L(geo.outputs['Normal'],dot.inputs[0])
    f=mth('GREATER_THAN',dot.outputs['Value'],edge)
    if shadow>0:
        d,r=N('ShaderNodeBsdfDiffuse'),N('ShaderNodeShaderToRGB'); d.inputs[0].default_value=(1,1,1,1); L(d.outputs[0],r.inputs[0])
        f=mth('MULTIPLY',f,mth('ADD',mth('MULTIPLY',mth('GREATER_THAN',r.outputs[0],.06),shadow),1-shadow))
    dark=mix('MULTIPLY',1.0,col,(*lin(shade),1))
    if shadetex:
        n=N('ShaderNodeTexImage'); n.image=image(shadetex); dark=n.outputs[0]
    c=mix('MIX',f,dark,mix('MULTIPLY',1.0,col,(*litc,1)))
    e,o=N('ShaderNodeEmission'),N('ShaderNodeOutputMaterial'); L(c,e.inputs[0]); L(e.outputs[0],o.inputs[0]); return m
def flat(name,c,cull=False,linear=False):
    m=bpy.data.materials.new(name); m.use_nodes=True; m.use_backface_culling=cull; t=m.node_tree; t.nodes.clear()
    e,o=t.nodes.new('ShaderNodeEmission'),t.nodes.new('ShaderNodeOutputMaterial'); e.inputs[0].default_value=(*(c if linear else lin(c)),1); t.links.new(e.outputs[0],o.inputs[0]); return m
HULLS=[]   # (이름, 자리, 법선, 굵기, 색)
def soup(name,v,n,uv,mat,shadow=True,outline=0,ocol=(.11,.075,.055)):
    """삼각형마다 꼭짓점을 따로 가진 덩어리 하나"""
    me=bpy.data.meshes.new(name); k=len(v)
    me.vertices.add(k); me.vertices.foreach_set('co',np.asarray(v,np.float32).ravel())
    me.loops.add(k); me.loops.foreach_set('vertex_index',np.arange(k,dtype=np.int32))
    me.polygons.add(k//3); me.polygons.foreach_set('loop_start',np.arange(0,k,3,dtype=np.int32))
    if uv is not None: me.uv_layers.new(name='UVMap').data.foreach_set('uv',np.asarray(uv,np.float32).ravel())
    me.update(); me.polygons.foreach_set('use_smooth',[True]*(k//3)); me.normals_split_custom_set(np.asarray(n,np.float32))
    me.materials.append(mat); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob); ob.visible_shadow=shadow
    if outline: HULLS.append((name,np.asarray(v,float),np.asarray(n,float),outline,ocol))
    return ob
def hulls(cam,fov,tag):
    out=[]; right,up=cam.matrix_world.to_3x3().col[0],cam.matrix_world.to_3x3().col[1]; fw=-cam.matrix_world.to_3x3().col[2]
    right,up,fw,o=(np.array(q) for q in (right,up,fw,cam.matrix_world.translation))
    for name,v,n,w,c in HULLS:
        if not bpy.data.objects[name].hide_render:
            depth=np.maximum((v-o)@fw,.05); a,b=n@right,n@up; l=np.maximum(np.hypot(a,b),1e-5)
            push=(a/l)[:,None]*right+(b/l)[:,None]*up
            q=v+push*(w*2/1080*math.tan(math.radians(fov)/2)*depth)[:,None]+fw*0.004
            q=q.reshape(-1,3,3)[:,::-1].reshape(-1,3); nn=-n.reshape(-1,3,3)[:,::-1].reshape(-1,3)
            H=len(HULLS); HULLS_len=H
            ob=soup('hull_'+name,q,nn,None,flat('ink_'+name,c,True),False); out.append(ob)
    return out
def fbx(path):
    before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path); return [o for o in bpy.data.objects if o not in before]
def tris(ob):
    me=ob.data; me.calc_loop_triangles(); k=len(me.loop_triangles)
    lp=np.zeros(k*3,np.int32); me.loop_triangles.foreach_get('loops',lp)
    vi=np.zeros(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',vi)
    co=np.zeros(len(me.vertices)*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    nn=np.zeros(len(me.loops)*3,np.float32); me.corner_normals.foreach_get('vector',nn); nn=nn.reshape(-1,3)
    uv=np.zeros(len(me.loops)*2,np.float32)
    if me.uv_layers: me.uv_layers[0].data.foreach_get('uv',uv)
    uv=uv.reshape(-1,2)
    M=np.array(ob.matrix_world); R=np.linalg.inv(M[:3,:3]).T
    n=nn[lp]@R.T; n/=np.linalg.norm(n,axis=1)[:,None]
    return co[vi[lp]]@M[:3,:3].T+M[:3,3], n, uv[lp], np.repeat([p.material_index for p in me.loop_triangles],3)
# ---- 숲 ----
txt=open(P+'Assets/_Project/Scenes/PlaytestMaking.unity',encoding='utf8').read()
docs={}
for d in txt.split('--- !u!')[1:]:
    h,b=d.split('\n',1); k,i=h.split()[:2]; docs[i[1:]]=(k,b)
import glob,os
matname={re.search(r'guid: (\w+)',open(f).read()).group(1):os.path.basename(f)[:-9] for f in glob.glob(ART+'Env/Forest/Materials/*.mat.meta')}
F=lambda b,k: tuple(float(x) for x in re.findall(r': (-?[\d.e+-]+)',re.search(k+r': \{(.*?)\}',b).group(1)))
objs=fbx(ART+'Env/Forest/Env_Forest.fbx'); src={o.name:tris(o) for o in objs if o.type=='MESH'}
for o in objs: bpy.data.objects.remove(o)
forest=[i for i,(k,b) in docs.items() if k=='1' and 'm_Name: Forest\n' in b][0]
ft=re.search(r'component: \{fileID: (\d+)',docs[forest][1]).group(1)
bag={}; TRUNKS=[]
def qrot(q,v):
    x,y,z,w=q; u=np.array([x,y,z]); return v+2*np.cross(u,np.cross(u,v)+w*v)
for i,(k,b) in docs.items():
    if k!='4' or 'm_Father: {fileID: %s}'%ft not in b: continue
    go=re.search(r'm_GameObject: \{fileID: (\d+)',b).group(1); gb=docs[go][1]; name=re.search('m_Name: (.*)',gb).group(1)
    comps=re.findall(r'component: \{fileID: (\d+)',gb); mr=next(docs[c][1] for c in comps if docs[c][0]=='23'); mf=next(docs[c][1] for c in comps if docs[c][0]=='33')
    mat=matname[re.search(r'm_Materials:\n  - \{fileID: \d+, guid: (\w+)',mr).group(1)]
    if name in src:
        v,n,uv,_=src[name]; v,n=B2U(v),B2U(n)
    else:
        mb=docs[re.search(r'm_Mesh: \{fileID: (\d+)',mf).group(1)][1]
        ix=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',mb).group(1)),np.uint16).reshape(-1,3)[:,::-1].ravel()
        cnt=int(re.search(r'm_VertexCount: (\d+)',mb).group(1)); raw=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',mb).group(1)),np.float32).reshape(cnt,-1)
        v,n,uv=raw[ix,:3],raw[ix,3:6],raw[ix,6:8]
    q,p,s=F(b,'m_LocalRotation'),np.array(F(b,'m_LocalPosition')),np.array(F(b,'m_LocalScale'))
    n=qrot(q,n/s); n/=np.maximum(np.linalg.norm(n,axis=1),1e-6)[:,None]
    shadow='m_CastShadows: 1' in mr
    if 'Trunk' in name: r_=U2R(qrot(q,v*s)+p); TRUNKS.append((int(mat[-1]),*r_[r_[:,2]>r_[:,2].max()-.15][:,:2].mean(0),r_[:,2].max()))
    bag.setdefault((mat,shadow),[]).append((U2R(qrot(q,v*s)+p),np.stack([-n[:,0],-n[:,2],n[:,1]],1),uv))
FOREST=[]
for (mat,shadow),L in bag.items():
    mt=open(ART+f'Env/Forest/Materials/{mat}.mat').read(); c=lambda k:tuple(F(mt,k)[:3]); f=lambda k:float(re.search(k+r': ([\d.-]+)',mt).group(1))
    tx=next((ART+f'Env/Forest/T_Forest_{t}.png' for k,t in (('Bark','Bark'),('Leaf','Palette'),('Rock','Stone'),('Dirt','Dirt'),('Bank','Dirt'),('Floor','Dirt')) if k in mat and mat not in('M_Forest_FloorFar','M_Forest_LeafFalling')),None)
    m=toon(mat,tx,c('_BaseColor'),c('_LitColor') if 'Water' not in mat else (1,1,1),c('_ShadeColor') if 'Water' not in mat else (1,1,1),f('_ShadeEdge'),f('_ShadowStrength') if 'Water' not in mat else 0)
    ob=soup(mat+('' if shadow else '_ns'),*(np.concatenate([x[j] for x in L]) for j in range(3)),m,shadow,f('_OutlineWidth') if 'Water' not in mat else 0,c('_OutlineColor')); FOREST.append(ob.name)
# ---- 방 ----
ROOM=[]
WALL=toon('RoomWall',ART+'Env/Room/T_Room_Wood.png'); 
def place(v): return v*.93+np.array([0,0,.1925])
def add_room(obs,tag=''):
    for o in obs:
        if o.type!='MESH': continue
        v,n,uv,_=tris(o); trim=not any(k in o.name for k in('Wall','Floor','Roof','Rear','Gable')) or any(k in o.name for k in ('Post','Beam','Rafter'))
        r=soup('R_'+tag+o.name,place(v),n,uv,WALL,trim and 'SideBeam' not in o.name and 'Roof' not in o.name and 'Rear' not in o.name and 'Gable' not in o.name,1.3 if trim else 0); ROOM.append(r.name)
ob_=fbx(P+'Docs/Art/모델/목조방/Env_Room.fbx'); add_room(ob_)
for o in ob_: bpy.data.objects.remove(o)
# ---- 마녀 (앉은 모습) ----
W=ART+'Characters/Witch/'; ob_=fbx(W+'Char_Witch.fbx'); WITCH=[]
acts=[a.name for a in bpy.data.actions]; print('ACTS',acts)
arm=next(o for o in ob_ if o.type=='ARMATURE')
sit=next((a for a in bpy.data.actions if re.search(r'\|Sit(\||$)|^Sit',a.name)),None) or next((a for a in bpy.data.actions if 'Idle' in a.name),None)
print('SIT',sit and sit.name)
if sit:
    arm.animation_data_create(); arm.animation_data.action=sit
    if sit.slots: arm.animation_data.action_slot=sit.slots[0]
    sc.frame_set(int(sit.frame_range[0]))
bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get()
mb=toon('WBody',W+'T_Witch_Color.png',edge=.12,shadow=0,shadetex=W+'T_Witch_Shade.png'); mf_=toon('WFace',W+'T_Witch_Face_Normal.png',shade=(.95,.77,.72),edge=.05,shadow=0)
for o in ob_:
    if o.type!='MESH': continue
    e=o.evaluated_get(dg); me=bpy.data.meshes.new_from_object(e); q=bpy.data.objects.new('tmp',me); q.matrix_world=e.matrix_world
    v,n,uv,mi=tris(q); v=v@np.eye(3)*2.75+np.array([-1.97,4.5,-.39675]); print('WITCH',o.name,v.min(0),v.max(0),[m.name if m else None for m in me.materials])
    for k,m in enumerate((mb,mf_)):
        s=mi==k
        if s.any(): WITCH.append(soup(f'W_{o.name}_{k}',v[s],n[s],uv[s],m,True,2).name)
    bpy.data.objects.remove(q)
for o in ob_: bpy.data.objects.remove(o)
# ---- 빛과 카메라 ----
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN')); sun.data.energy,sun.data.angle=math.pi,0; sun.rotation_euler=SUN.to_track_quat('Z','Y').to_euler(); sc.collection.objects.link(sun)
wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(*lin((.05,.16,.15)),1)
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.resolution_x,sc.render.resolution_y=1920,1080
# 배경색이 물건을 비추지 않게: 그림자 판정은 ShaderToRGB > .06 이라 배경빛은 빼야 한다
nt=wd.node_tree; lp=nt.nodes.new('ShaderNodeLightPath'); nt.links.new(lp.outputs['Is Camera Ray'],nt.nodes['Background'].inputs[1])
cam=bpy.data.objects.new('Cam',bpy.data.cameras.new('Cam')); cam.data.sensor_fit='VERTICAL'; cam.data.clip_start=.1; sc.collection.objects.link(cam); sc.camera=cam
GAME=((0,0,2.75),(0,.9461,-.3239),35,0); CLOSE=((-1.97,2.25,1.503),(0,1,0),30,0)
WAKE=((-1.97,3.3,1.853),(0,1,0),30,10)
def between(t):
    a,b=(Vector(x[1]).to_track_quat('-Z','Y') for x in (GAME,CLOSE)); return (Vector(GAME[0]).lerp(Vector(CLOSE[0]),t),a.slerp(b,t),35-5*t,0)
def shoot(path,view,room=True,witch=True,size=(1920,1080)):
    pos,d,fov,roll=view; cam.location=pos; q=d if isinstance(d,Quaternion) else Vector(d).to_track_quat('-Z','Y'); q=q@Quaternion((0,0,1),math.radians(roll))
    cam.rotation_mode='QUATERNION'; cam.rotation_quaternion=q; cam.data.angle=math.radians(fov); sc.render.resolution_x,sc.render.resolution_y=size
    cam.data.sensor_fit='VERTICAL'
    for n in ROOM: bpy.data.objects[n].hide_render=not room
    for n in WITCH: bpy.data.objects[n].hide_render=not witch
    bpy.context.view_layer.update(); hs=hulls(cam,fov,''); sc.render.filepath=path; bpy.ops.render.render(write_still=True)
    for h in hs: me=h.data; bpy.data.objects.remove(h); bpy.data.meshes.remove(me)
