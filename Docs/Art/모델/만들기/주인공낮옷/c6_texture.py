# 낮 옷 질감: 줄인 옷 5개(_Low)의 UV를 2K 한 장에 펴고(사용자 결정 2026-12-18),
# 고해상도 옷에서 색·법선을 굽고, 그늘(AO)을 곱해 색 그림을 만든다.
# 단계별로 실행: ns['uv']() → ns['fabric']() → ns['bake'](종류) → ns['finish']()
import bpy,math,numpy as np

LOWS=['Cloth_Hero_Shirt_Low','Cloth_Hero_Pants_Low','Cloth_Hero_Apron_Low','Cloth_Hero_Shoes_Low','Cloth_Hero_Bandana_Low']
SIZE=2048
COLOR='T_Hero_DayCloth_Color';NORMAL='T_Hero_DayCloth_Normal';AO='T_Hero_DayCloth_AO'

def select(objs,active):
    if bpy.context.object and bpy.context.object.mode!='OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for o in bpy.context.view_layer.objects: o.select_set(False)
    for o in objs: o.hide_set(False);o.select_set(True)
    bpy.context.view_layer.objects.active=active

def uv():
    """만들 때 계산한 UV(c1~c4)를 5개 함께 편집해 섬 크기를 고르게 맞추고 한 장에 배치. 겹친 칸 수를 돌려준다"""
    objs=[bpy.data.objects[n] for n in LOWS];select(objs,objs[0])
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(rotate=True,margin=0.004)
    bpy.ops.object.mode_set(mode='OBJECT')
    return {'overlap_px':overlap(objs),'fill':fill(objs)}

def _tris(objs):
    T=[]
    for o in objs:
        me=o.data;me.calc_loop_triangles();uvl=me.uv_layers.active.data
        T+=[[tuple(uvl[l].uv) for l in t.loops] for t in me.loop_triangles]
    return np.array(T)
def _raster(objs,R=512):
    """UV 삼각형을 R×R 격자에 칠해 칸마다 몇 번 칠했는지"""
    T=_tris(objs)*R;cnt=np.zeros((R,R),np.int32)
    for a,b,c in T:
        x0,y0=np.floor(np.minimum(np.minimum(a,b),c)).astype(int);x1,y1=np.ceil(np.maximum(np.maximum(a,b),c)).astype(int)
        xs,ys=np.meshgrid(np.arange(max(x0,0),min(x1,R))+.5,np.arange(max(y0,0),min(y1,R))+.5)
        if xs.size==0: continue
        d=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(d)<1e-12: continue
        l1=((b[1]-c[1])*(xs-c[0])+(c[0]-b[0])*(ys-c[1]))/d;l2=((c[1]-a[1])*(xs-c[0])+(a[0]-c[0])*(ys-c[1]))/d;l3=1-l1-l2
        m=(l1>1e-3)&(l2>1e-3)&(l3>1e-3)
        cnt[ys[m].astype(int),xs[m].astype(int)]+=1
    return cnt
def overlap(objs): return int((_raster(objs)>1).sum())
def fill(objs): return round(float((_raster(objs)>0).mean()),3)

HIGH_MATS=['M_Hero_Shirt','M_Hero_Pants','M_Hero_Belt','M_Hero_Shoes','M_Hero_Sole','M_Hero_Apron','M_Hero_Bandana']
def fabric():
    """고해상도 옷 재질에 천 무늬(굵은 얼룩 + 고운 결)를 넣는다. 굽기 때 색 그림에 들어감"""
    for n in HIGH_MATS:
        m=bpy.data.materials[n];nt=m.node_tree;bs=nt.nodes['Principled BSDF']
        for x in [x for x in nt.nodes if x.name.startswith('fab_')]: nt.nodes.remove(x)
        base=tuple(m.diffuse_color)
        rgb=nt.nodes.new('ShaderNodeRGB');rgb.name='fab_rgb';rgb.outputs[0].default_value=base
        tc=nt.nodes.new('ShaderNodeTexCoord');tc.name='fab_tc'
        mul=rgb.outputs[0]
        for k,(sc,lo,hi) in enumerate(((18,0.86,1.08),(700,0.93,1.04))):
            nz=nt.nodes.new('ShaderNodeTexNoise');nz.name=f'fab_n{k}';nz.inputs['Scale'].default_value=sc;nz.inputs['Detail'].default_value=3
            nt.links.new(tc.outputs['Object'],nz.inputs['Vector'])
            mr=nt.nodes.new('ShaderNodeMapRange');mr.name=f'fab_m{k}';mr.inputs['From Min'].default_value=0.3;mr.inputs['From Max'].default_value=0.7
            mr.inputs['To Min'].default_value=lo;mr.inputs['To Max'].default_value=hi;nt.links.new(nz.outputs['Fac'],mr.inputs['Value'])
            mx=nt.nodes.new('ShaderNodeMix');mx.name=f'fab_x{k}';mx.data_type='RGBA';mx.blend_type='MULTIPLY';mx.inputs['Factor'].default_value=1
            nt.links.new(mul,mx.inputs[6]);nt.links.new(mr.outputs['Result'],mx.inputs[7]);mul=mx.outputs[2]  # 6·7·2 = 색(RGBA) A·B·결과
        nt.links.new(mul,bs.inputs['Base Color'])

def _img(name,noncolor=False):
    im=bpy.data.images.get(name)
    if im and tuple(im.size)!=(SIZE,SIZE): bpy.data.images.remove(im);im=None
    if not im: im=bpy.data.images.new(name,SIZE,SIZE,alpha=False,float_buffer=False)
    if noncolor: im.colorspace_settings.name='Non-Color'
    return im
def low_material():
    """줄인 옷 5개가 함께 쓰는 재질 하나(색·법선 그림)"""
    m=bpy.data.materials.get('M_Hero_DayCloth') or bpy.data.materials.new('M_Hero_DayCloth');m.use_nodes=True;nt=m.node_tree
    for x in list(nt.nodes):
        if x.type!='OUTPUT_MATERIAL': nt.nodes.remove(x)
    bs=nt.nodes.new('ShaderNodeBsdfPrincipled');bs.inputs['Roughness'].default_value=0.85
    nt.links.new(bs.outputs[0],nt.nodes['Material Output'].inputs['Surface'])
    tc=nt.nodes.new('ShaderNodeTexImage');tc.name='color';tc.image=_img(COLOR);nt.links.new(tc.outputs['Color'],bs.inputs['Base Color'])
    tn=nt.nodes.new('ShaderNodeTexImage');tn.name='normal';tn.image=_img(NORMAL,True)
    nm=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(tn.outputs['Color'],nm.inputs['Color']);nt.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
    ta=nt.nodes.new('ShaderNodeTexImage');ta.name='ao';ta.image=_img(AO,True)
    for n in LOWS:
        me=bpy.data.objects[n].data;me.materials.clear();me.materials.append(m)
        for p in me.polygons: p.material_index=0
    return m

def bake(kind):
    """kind: 'DIFFUSE'(색) / 'NORMAL'(법선) — 고해상도에서 줄인 옷으로. 'AO'(그늘) — 줄인 판들끼리"""
    sc=bpy.context.scene;sc.render.engine='CYCLES';sc.cycles.device='CPU'
    m=bpy.data.materials['M_Hero_DayCloth'];nt=m.node_tree
    nt.nodes.active=nt.nodes[{'DIFFUSE':'color','NORMAL':'normal','AO':'ao'}[kind]]
    bk=sc.render.bake;bk.margin=8;bk.use_clear=False
    img=nt.nodes.active.image;img.generated_color=(0.5,0.5,1,1) if kind=='NORMAL' else (1,1,1,1);img.source='GENERATED'
    if kind=='AO':
        sc.cycles.samples=48;sc.world.light_settings.distance=0.10  # 그늘을 찾는 거리 10cm: 가까운 틈만 어둡게
        low=[o for o in bpy.data.objects if o.name.endswith('_Low')]
        keep={o.name:o.hide_render for o in bpy.data.objects}
        for o in bpy.data.objects:
            if o.type=='MESH': o.hide_render=o not in low
        objs=[bpy.data.objects[n] for n in LOWS];select(objs,objs[0])
        bs=nt.nodes['Principled BSDF'];lk=[l for l in nt.links if l.to_socket==bs.inputs['Normal']]
        for l in lk: nt.links.remove(l)  # 그늘은 법선 그림 없이 모양만으로 굽는다(줄무늬 방지)
        bpy.ops.object.bake(type='AO',use_selected_to_active=False,margin=8,use_clear=True)
        nt.links.new(nt.nodes['Normal Map'].outputs['Normal'],bs.inputs['Normal'])
        for n,h in keep.items(): bpy.data.objects[n].hide_render=h
        return {'AO':'ok'}
    sc.cycles.samples=1 if kind=='DIFFUSE' else 4
    if kind=='DIFFUSE': bk.use_pass_direct=False;bk.use_pass_indirect=False;bk.use_pass_color=True
    first=True
    for n in LOWS:
        lo=bpy.data.objects[n];hi=bpy.data.objects[n[:-4]];hi.hide_render=False
        select([hi,lo],lo)
        bpy.ops.object.bake(type=kind,use_selected_to_active=True,cage_extrusion=0.015,max_ray_distance=0.05,margin=8,use_clear=first,
                            pass_filter={'COLOR'} if kind=='DIFFUSE' else set())
        first=False
    return {kind:'ok'}

OUT='C:/SandWitch/SandWitch_Unity/Docs/Art/모델/질감/주인공_낮옷/'
def finish():
    """색 × 그늘 → 색 그림 완성. 그림 파일로 저장하고 .blend 안에도 넣는다"""
    import os;os.makedirs(OUT,exist_ok=True)
    c=bpy.data.images[COLOR];a=bpy.data.images[AO]
    C=np.empty(SIZE*SIZE*4,np.float32);c.pixels.foreach_get(C);A=np.empty_like(C);a.pixels.foreach_get(A)
    C=C.reshape(-1,4);A=A.reshape(-1,4)[:,:1]
    C[:,:3]*=0.55+0.45*A
    c.pixels.foreach_set(C.ravel())
    for im in (c,bpy.data.images[NORMAL]):
        im.filepath_raw=OUT+im.name+'.png';im.file_format='PNG';im.save();im.source='FILE';im.reload();im.pack()
    bpy.data.images.remove(a)
    nt=bpy.data.materials['M_Hero_DayCloth'].node_tree;nt.nodes.remove(nt.nodes['ao'])
    return {'saved':[OUT+COLOR+'.png',OUT+NORMAL+'.png']}
