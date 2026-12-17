import sys;sys.path.insert(0,'C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad')
from lib import *
import time
t0=time.time()
bpy.ops.wm.open_mainfile(filepath=S+'s5.blend');hi=bpy.data.objects['Hero'];hi.name='High'
for k in list(bpy.data.objects):
    if k!=hi: bpy.data.objects.remove(k)
P=co(hi);ax=abs(P[:,0])
lo=hi.copy();lo.data=hi.data.copy();lo.name='Low';bpy.context.scene.collection.objects.link(lo)
for a in list(lo.data.attributes):
    if a.name in('rest','col','skin','m1','m2','brow','part','neck','vis','ear'): lo.data.attributes.remove(a)
g=lo.vertex_groups.new(name='d');part=getattr_(hi,'part')
w=np.where(part>.5,np.where((P[:,1]<-.06)&(P[:,2]<1.6),.02,.25),np.where(ax>.68,.25,.8))
for v_ in np.unique(w): g.add(np.where(w==v_)[0].tolist(),float(v_),'REPLACE')
m=lo.modifiers.new('d','DECIMATE');m.ratio=80000/len(lo.data.polygons);m.vertex_group='d';m.vertex_group_factor=2.0
bpy.context.view_layer.objects.active=lo
dg=bpy.context.evaluated_depsgraph_get();me=bpy.data.meshes.new_from_object(lo.evaluated_get(dg));lo.modifiers.clear();lo.data=me;lo.vertex_groups.clear()
print('@@low',len(me.polygons),round(time.time()-t0))
n=Vector((0,-.5,1)).normalized()
def uv_overlap(o,G=2048):
    me=o.data;uv=me.uv_layers.active.data;own=np.full((G,G),-1);res=set()
    for f in me.polygons:
        xs=[uv[i].uv.x*G for i in f.loop_indices];ys=[uv[i].uv.y*G for i in f.loop_indices]
        x0,x1=int(max(min(xs),0)),int(min(max(xs),G-1));y0,y1=int(max(min(ys),0)),int(min(max(ys),G-1))
        X,Y=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5);P=list(zip(xs,ys))
        e=[(q[0]-p[0])*(Y-p[1])-(q[1]-p[1])*(X-p[0]) for p,q in ((P[0],P[1]),(P[1],P[2]),(P[2],P[0]))]
        ins=((e[0]>0)&(e[1]>0)&(e[2]>0))|((e[0]<0)&(e[1]<0)&(e[2]<0));sub=own[y0:y1+1,x0:x1+1];h=sub[ins&(sub>=0)]
        if len(h): res.add(f.index);res.update(np.unique(h).tolist())
        sub[ins]=f.index
    return res
out=[]
for nm,keep in(('Char_Hero_Head',1),('Char_Hero_Body',-1)):
    o=bpy.data.objects.new(nm,me.copy());o.data.name=nm;bpy.context.scene.collection.objects.link(o)
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,.04,1.352),plane_no=n,clear_inner=keep>0,clear_outer=keep<0,dist=1e-5)
    seen=set();best=[]
    for v in bm.verts:
        if v in seen: continue
        st=[v];seen.add(v);q=[v]
        while st:
            u=st.pop()
            for e in u.link_edges:
                t=e.other_vert(u)
                if t not in seen: seen.add(t);st.append(t);q.append(t)
        if len(q)>len(best): best=q
    s=set(best);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in s],context='VERTS');bmesh.ops.triangulate(bm,faces=bm.faces)
    bm.to_mesh(o.data);bm.free();o.data.polygons.foreach_set('use_smooth',[True]*len(o.data.polygons))
    T0=bvh(o);cov=set()
    for f in o.data.polygons:
        r=T0.ray_cast(f.center+f.normal*.003,-f.normal,.0035)
        if r[0] is not None and r[2]!=f.index and (r[0]-f.center).dot(f.normal)>2e-5: cov.add(f.index)
    bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i] for i in cov],context='FACES')
    bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=8);bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3]);bm.to_mesh(o.data);bm.free();print('@@겹친 면',len(cov))
    # 밖에서 보이지 않는 면 지우기
    T=bvh(o);rg=np.random.default_rng(1);D=rg.normal(size=(64,3));D/=np.linalg.norm(D,axis=1)[:,None];D=[Vector(d) for d in D];dead=[]
    for f in o.data.polygons:
        p_=f.center+f.normal*2e-4;ok_=False
        for d in D:
            dd=d if d.dot(f.normal)>0 else -d
            if T.ray_cast(p_,dd,1.0)[0] is None: ok_=True;break
        if not ok_: dead.append(f.index)
    bm=bmesh.new();bm.from_mesh(o.data);bm.faces.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.faces[i] for i in dead],context='FACES');bm.to_mesh(o.data);bm.free();print('@@숨은 면',len(dead))
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.mode_set(mode='EDIT');print('@@모드',bpy.context.mode,bpy.context.active_object.name,[x.name for x in bpy.context.selected_objects]);bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.004,area_weight=.3);bpy.ops.object.mode_set(mode='OBJECT')
    print('@@',nm,len(o.data.polygons));out.append(o)
bpy.data.objects.remove(lo)
for o in out:
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    for it in range(4):
        ov=uv_overlap(o);print('@@UV 겹침',o.name,it,len(ov))
        if not ov: break
        me=o.data;sel=np.zeros(len(me.polygons),bool);sel[list(ov)]=True
        vs=set(v for i in ov for v in me.polygons[i].vertices)
        for f in me.polygons:
            if any(v in vs for v in f.vertices): sel[f.index]=True
        me.polygons.foreach_set('select',sel);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.uv.smart_project(angle_limit=math.radians(25),island_margin=.004,area_weight=.3)
        bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.pack_islands(rotate=True,margin=.003);bpy.ops.object.mode_set(mode='OBJECT')
sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=1;sc.render.bake.use_selected_to_active=True;sc.render.bake.cage_extrusion=.003;sc.render.bake.max_ray_distance=.008;sc.render.bake.margin=12;sc.view_settings.view_transform='Raw'
try:
    pr=bpy.context.preferences.addons['cycles'].preferences
    for t in('OPTIX','CUDA','HIP','ONEAPI'):
        try: pr.compute_device_type=t
        except: continue
        pr.get_devices()
        if any(d.type==t for d in pr.devices):
            for d in pr.devices: d.use=d.type==t
            sc.cycles.device='GPU';print('@@gpu',t);break
except Exception as e: print('@@cpu',e)
from mathutils.interpolate import poly_3d_calc
TH=bvh(hi);HC=co(hi);HF=[tuple(p.vertices) for p in hi.data.polygons];HN=[p.normal.copy() for p in hi.data.polygons]
ATT={k:getattr_(hi,k) for k in('skin','m1','m2','rest','vis')}
for o in out:
    me=o.data;me.update();vals={k:np.zeros((len(me.vertices),)+ATT[k].shape[1:]) for k in ATT};bad=0
    for v in me.vertices:
        p,n=v.co,v.normal;q,_,fi,_=TH.find_nearest(p)
        if HN[fi].dot(n)<.2:
            r=TH.ray_cast(p+n*.003,-n,.006)
            if r[0] is not None and r[1].dot(n)>.2: q,fi=r[0],r[2]
            else: bad+=1
        vs=list(HF[fi]);w_=np.array(poly_3d_calc([Vector(HC[i]) for i in vs],q))
        for k in ATT: vals[k][v.index]=w_@ATT[k][vs]
    TL=bvh(o);rg=np.random.default_rng(2);U=rg.random((32,2));ao=np.zeros(len(me.vertices))
    for v in me.vertices:
        n=v.normal;t=n.orthogonal().normalized();b_=n.cross(t);hit=0
        for u1,u2 in U:
            r=math.sqrt(u1);ph=2*math.pi*u2;d=t*(r*math.cos(ph))+b_*(r*math.sin(ph))+n*math.sqrt(1-u1)
            if TL.ray_cast(v.co+n*2e-4+d*.0015,d,.10)[0] is not None: hit+=1
        ao[v.index]=1-hit/32
    LL=Lap(o)
    for _ in range(4): nb=LL.avg(ao);ao=np.where(ao<nb-.12,nb,ao)
    ao=LL.smooth(ao,5);vals['AO']=ao
    print('@@옮김',o.name,'못찾음',bad)
    for k,v_ in vals.items():
        if v_.ndim==1: v_=np.stack([v_]*3,1)
        a_=me.color_attributes.new(k,'FLOAT_COLOR','POINT');a_.data.foreach_set('color',np.c_[v_,np.ones(len(v_))].astype(np.float32).ravel())
em=bpy.data.materials.new('em');em.use_nodes=True;nt=em.node_tree;nt.nodes.clear();at=nt.nodes.new('ShaderNodeAttribute');e_=nt.nodes.new('ShaderNodeEmission');mo=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(at.outputs['Color'],e_.inputs['Color']);nt.links.new(e_.outputs[0],mo.inputs[0])
hm=bpy.data.materials.new('hm');hm.use_nodes=True;n2=hm.node_tree;n2.nodes.clear();at2=n2.nodes.new('ShaderNodeAttribute');e2=n2.nodes.new('ShaderNodeEmission');o2=n2.nodes.new('ShaderNodeOutputMaterial');n2.links.new(at2.outputs['Vector'],e2.inputs['Color']);n2.links.new(e2.outputs[0],o2.inputs[0])
hi.data.materials.clear();hi.data.materials.append(hm);vv=getattr_(hi,'vis');setattr_(hi,'vis3',np.stack([vv]*3,1))
for o in out:
    o.data.materials.clear();o.data.materials.append(em);tn=nt.nodes.new('ShaderNodeTexImage');nt.nodes.active=tn
    for x in out: x.hide_render=x!=o
    for k in('skin','m1','m2','rest','vis','AO','N','skinV','m1V','m2V','restV'):
        k_=k
        if k=='vis' and 'Body' in o.name: continue
        im=bpy.data.images.new(k,4096,4096,float_buffer=True,is_data=True);tn.image=im
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        if k=='N':
            hi.select_set(True);sc.render.bake.use_selected_to_active=True;sc.cycles.samples=4;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT')
        elif k=='AO' or k.endswith('V'): sc.render.bake.use_selected_to_active=False;sc.cycles.samples=1;at.attribute_name=k.rstrip('V');bpy.ops.object.bake(type='EMIT')
        else: hi.select_set(True);sc.render.bake.use_selected_to_active=True;sc.cycles.samples=1;at2.attribute_name='vis3' if k=='vis' else k;bpy.ops.object.bake(type='EMIT')
        a=np.empty(4096*4096*4,np.float32);im.pixels.foreach_get(a);np.save(S+f'bk_{o.name}_{"vis3" if k=="vis" else k}.npy',a.reshape(4096,4096,4)[:,:,:3].astype(np.float32));bpy.data.images.remove(im)
    nt.nodes.remove(tn);print('@@baked',o.name,round(time.time()-t0))
for o in out:o.hide_render=False;o.data.materials.clear()
bpy.data.objects.remove(hi);bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=S+'s6.blend')
