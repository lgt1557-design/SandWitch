import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
A=sys.argv[sys.argv.index('--')+1:]; PART,NP=int(A[0]),int(A[1]); STILL=[float(x) for x in A[2].split(',')] if len(A)>2 else None
src=open('q/toon.py',encoding='utf8').read(); a=src.index("sc.render.engine"); src=src[:a]
src=src.replace("A=sys.argv[sys.argv.index('--')+1:]; ","A=['x','"+S+"/q/fx/happy.png']; ").replace("me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); w=bpy.data.objects.new('W',me); sc.collection.objects.link(w)","me=o.data; w=o")
exec(src); from sleep import *
arm=o.parent; rig=Rig(arm); head=arm.pose.bones[P+'Head']; H0=(arm.matrix_world@head.matrix).copy()
# 콧물 방울: 물방울 모양 (끝이 코에 닿는다)
def flat(n,c,cull=False):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); e=t.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(*[float(x) for x in LIN(hx(c))],1); u=t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0],u.inputs[0]); m.use_backface_culling=cull; return m
M=[flat('bb','BFE3F2'),flat('bl','4A9CCB',True),flat('wh','FFFFFF'),flat('sh','9CCDE4')]
def drop(nm,R,L,mats):                              # x축으로 L만큼 뻗은 물방울
    V=[(0,0,0)];n=28;k=22
    for i in range(1,k):
        t=i/k; c=L-R; x,r=((t/.55)*(c-R*.25),R*math.sin(math.pi/2*min(1,(t/.55)))**1.7*.98) if t<.55 else (c-R*.25+(R*1.25)*math.sin(math.pi/2*(t-.55)/.45),R*.98*math.cos(math.pi/2*(t-.55)/.45)**.8)
        V+=[(x,r*math.cos(2*math.pi*j/n),r*math.sin(2*math.pi*j/n)) for j in range(n)]
    V.append((L,0,0)); F=[(0,1+(j+1)%n,1+j) for j in range(n)]+[(1+(i)*n+j,1+i*n+(j+1)%n,1+(i+1)*n+(j+1)%n,1+(i+1)*n+j) for i in range(k-2) for j in range(n)]+[(len(V)-1,1+(k-2)*n+j,1+(k-2)*n+(j+1)%n) for j in range(n)]
    m=bpy.data.meshes.new(nm); m.from_pydata(V,[],F); b=bmesh.new(); b.from_mesh(m); bmesh.ops.recalc_face_normals(b,faces=b.faces); b.to_mesh(m); b.free(); q=bpy.data.objects.new(nm,m); sc.collection.objects.link(q); [m.materials.append(x) for x in mats]; m.polygons.foreach_set('use_smooth',[True]*len(m.polygons)); return q
def line(q,t): d=q.modifiers.new('o','SOLIDIFY'); d.thickness=t; d.offset=1; d.use_flip_normals=True; d.use_rim=False; d.material_offset=1
bub=drop('bub',.0205,.0540,[M[0],M[1]]); line(bub,.0011)
hl=bpy.data.objects.new('hl',bpy.data.meshes.new('hl')); b_=bmesh.new(); bmesh.ops.create_uvsphere(b_,u_segments=20,v_segments=12,radius=.0043); b_.to_mesh(hl.data); b_.free(); hl.data.materials.append(M[2]); sc.collection.objects.link(hl)
drops=[drop('d%d'%i,.0036,.0105,[M[0],M[1]]) for i in range(7)]; [line(d,.0008) for d in drops]
ND=Vector((.95,-.24,.06)).normalized(); fr=ND.to_track_quat('X','Z').to_matrix().to_4x4(); up=cd.cross(Vector((1,0,0))).normalized()
dg=bpy.context.evaluated_depsgraph_get(); hit=o.ray_cast(Vector((.0012,-.5,.7800)),Vector((0,1,0)),depsgraph=dg); NOSE=hit[1]+Vector((.0015,.001,0)); print('LOG nose',hit[0],NOSE[:])
imgs={n:bpy.data.images.load(f'{S}/q/fx/{n}.png') for n in ('happy','sleep','wake','normal')}; fm=me.materials[1]; ti=next(n for n in fm.node_tree.nodes if n.type=='TEX_IMAGE')
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.16,.27,.13,1)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=.50; sc.render.resolution_x,sc.render.resolution_y=640,660; cam.location=Vector((0,-.03,.795))+cd*5; cam.rotation_euler=(-cd).to_track_quat('-Z','Y').to_euler()
FPS=20; T0=.6; T1=T0+IN; T2=T1+LOOP+1.9; T3=T2+WAKE+.7
def at(t):
    if t<T0: return (0,)*5,'happy',None
    if t<T1: return pose_in(t-T0),'happy' if t-T0<.14 else 'sleep',None
    if t<T2: return pose_loop(t-T1),'sleep',None
    u=t-T2; return pose_wake(u),('sleep' if u<POP else 'wake' if u<.80 else 'normal'),u-POP
ts=[i/FPS for i in range(int(T3*FPS))] if STILL is None else STILL
for i,t in enumerate(ts):
    if i%NP!=PART: continue
    v,f,pop=at(t); rig.set(v); ti.image=imgs[f]; bpy.context.view_layer.update(); D=arm.matrix_world@head.matrix@H0.inverted()
    s=v[4]*1.08; X=D@Matrix.Translation(NOSE)@fr; bub.matrix_world=X@Matrix.Scale(max(s,1e-4),4); bub.hide_render=s<.02; c=X@Vector((.0335*s,0,0)); hl.matrix_world=Matrix.Translation(c+cd*.0215*s+Vector((.0065,0,.0085))*s)@Matrix.Scale(max(s,1e-4),4); hl.hide_render=s<.02
    c1=X@Vector((.0335,0,0))
    for k,d in enumerate(drops):
        on=pop is not None and 0<=pop<.42; d.hide_render=not on
        if on:
            a=2*math.pi*(k+.3)/7; w_=Vector((math.cos(a),0,math.sin(a))); q=1-(1-pop/.42)**2; d.matrix_world=Matrix.Translation(c1+w_*(.016+.036*q)+Vector((0,-.02,-.03*(pop/.42)**2)))@(-w_).to_track_quat('X','Z').to_matrix().to_4x4()@Matrix.Scale(1.15*(1-(pop/.42)**3),4)
    sc.render.filepath=f"{S}/q/sl/{'s' if STILL else 'f'}{i:04d}.png"; bpy.ops.render.render(write_still=True)
