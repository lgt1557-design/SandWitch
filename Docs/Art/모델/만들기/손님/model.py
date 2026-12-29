# 가게의 기본 손님 3명: 토끼의 몸과 뼈대를 함께 쓰고 머리·옷만 다르다. 크기는 실제 크기(1 = 1m)
# blender -b --factory-startup -P model.py -- Farmer|Lady|OldMan 결과.blend 표정시트.png 질감폴더
# 색은 8칸짜리 작은 그림(팔레트) 하나로 정한다: 팔레트 그림만 바꾸면 옷 색이 다른 손님이 된다
import bpy, bmesh, sys, os, math, numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
HERE=os.path.dirname(os.path.abspath(__file__)); CHAR=os.path.abspath(HERE+'/../../../../../Assets/_Project/Art/Characters')
who,out,sheet,tex=sys.argv[sys.argv.index('--')+1:][:4]; SCALE=1.25
SKIN,HAIR,TOP,BOTTOM,SHOE,HAT,BAND,EXTRA,FACE=range(9)
PAL=dict(   # 피부, 머리, 윗옷, 아래옷, 신발, 모자, 띠, 덧댄 것
 Farmer=[('E9B187','6B4226','5E8F6A','6A5746','5A3A25','E8C66A','B5452F','D9A45B'),('E9B187','6B4226','C2573F','4F5B6B','4A3022','D9B46A','3F6F8E','E7D3A8'),('E9B187','3B2A20','D8A23A','5A4A3C','5A3A25','EAD9A8','4E7D4E','8A5A38')],
 Lady=[('F7CFAE','A8622E','B5574C','B5574C','5A3A25','F2E3C2','D98A6A','F6EBD3'),('F7CFAE','5E3A24','5C7FA8','5C7FA8','4A3022','F0C45E','C98F2E','F6EBD3'),('F7CFAE','C98F45','7A9A55','7A9A55','5A3A25','E9A6A0','C46E68','FBF3E0')],
 OldMan=[('F7CFAE','F1EDE6','4E6E9C','57493F','3B2A20','6E5B4C','4A3C32','E8D8B5'),('F7CFAE','F1EDE6','7E5A78','4B4A57','3B2A20','4F5D52','39443C','E8D8B5'),('F7CFAE','F1EDE6','8E6B3E','46505C','3B2A20','8A4438','66302A','E8D8B5')])
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=CHAR+'/Hare/Char_Hare.fbx'); sc=bpy.context.scene
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE'); src=next(o for o in bpy.data.objects if o.type=='MESH'); rig.data.pose_position='REST'
for a in list(bpy.data.actions): bpy.data.actions.remove(a)     # 동작은 acts.py에서 새로 만든다
NAMES=[g.name for g in src.vertex_groups]; parts=[]
def finish(bm,cell,bone=None,weights=None,name='p'):
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.verts.index_update(); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); sc.collection.objects.link(o)
    for p in me.polygons: p.use_smooth=True
    a=me.attributes.new('cell','INT','FACE'); a.data.foreach_set('value',[cell]*len(me.polygons))
    if bone or weights:
        for n in NAMES: o.vertex_groups.new(name=n)
        for i,v in enumerate(me.vertices):
            for b,k in ({bone:1} if bone else weights[i] if isinstance(weights,list) else weights(v.co)).items():
                if k>1e-4: o.vertex_groups[b].add([i],k,'REPLACE')
    parts.append(o); return o
# ---- 몸에서 뜬 옷: 먼저 부풀리고 매끈하게 한 뒤 반듯하게 자르고, 끝단을 안으로 접는다 ----
def from_body(cell,off,z0=-9,z1=9,x0=0,x1=9,soft=0,inside=False,flare=0):
    bm=bmesh.new(); bm.from_mesh(src.data); bm.normal_update()
    if off:
        n=[v.normal.copy() for v in bm.verts]
        for v,k in zip(bm.verts,n): v.co+=k*off
    for _ in range(soft): bmesh.ops.smooth_vert(bm,verts=bm.verts,factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    G=lambda: bm.verts[:]+bm.edges[:]+bm.faces[:]
    if z0>-8: bmesh.ops.bisect_plane(bm,geom=G(),plane_co=(0,0,z0),plane_no=(0,0,-1),clear_outer=True)
    if .4<z1<8:
        for v in bm.verts:
            if abs(v.co.x)>.095: v.co.z=min(v.co.z,z1-.002)     # 목둘레만 자르고 어깨 위는 자르지 않는다
    if z1<8: bmesh.ops.bisect_plane(bm,geom=G(),plane_co=(0,0,z1),plane_no=(0,0,1),clear_outer=True)
    for k in(1,-1):
        if x1<8: bmesh.ops.bisect_plane(bm,geom=G(),plane_co=(k*x1,0,0),plane_no=(k,0,0),clear_outer=True)
        if x0: bmesh.ops.bisect_plane(bm,geom=G(),plane_co=(k*x0,0,0),plane_no=(1,0,0))
    if x0: bmesh.ops.delete(bm,geom=[f for f in bm.faces if abs(f.calc_center_median().x)<x0],context='FACES')
    if flare:
        for v in bm.verts:
            t=max(0,1-(v.co.z-z0)/.10); v.co.x*=1+flare*t*t; v.co.y=-.05+(v.co.y+.05)*(1+flare*t*t)
    if off:
        bm.normal_update(); e=bmesh.ops.extrude_edge_only(bm,edges=[e for e in bm.edges if e.is_boundary]); 
        for v in [g for g in e['geom'] if isinstance(g,bmesh.types.BMVert)]: c=Vector((math.copysign(.093,v.co.x),-.045,v.co.z)) if v.co.z<.10 else Vector((0,-.05,v.co.z)) if abs(v.co.x)<.12 else Vector((v.co.x,-.058,.42)); v.co+=(c-v.co).normalized()*min(off*1.3,(c-v.co).length)
    o=finish(bm,cell)
    for n in NAMES: o.vertex_groups.new(name=n)
    return o
src.data.materials.clear()
# 토끼 꼬리와 귀를 없앤다: 꼬리는 등과 엉덩이의 둥근 면까지 눌러 넣고, 귀와 머리는 잘라 낸다
bm=bmesh.new(); bm.from_mesh(src.data); bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,.476),plane_no=(0,0,1),clear_outer=True)
ring=[v.co.copy() for v in bm.verts if .10<abs(v.co.x)<.125 and v.co.y>-.045]; tail=[]
for v in bm.verts:
    if abs(v.co.x)<.11 and v.co.y>0 and .10<v.co.z<.36:
        near=[p.y for p in ring if abs(p.z-v.co.z)<.02]; lim=(max(near) if near else .01)+.014*math.sqrt(max(0,1-(v.co.x/.115)**2)); 
        if v.co.y>lim: v.co.y=lim; tail.append(v)
area=[v for v in bm.verts if v.co.y>.004 and abs(v.co.x)<.105 and .11<v.co.z<.36]
for _ in range(300): bmesh.ops.smooth_vert(bm,verts=area,factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
print('꼬리',len(tail)); bm.to_mesh(src.data); bm.free()
P=[v.co.copy() for v in src.data.vertices]; dom=[max(v.groups,key=lambda g:g.weight).group for v in src.data.vertices]
# ---- 머리 ----
H=(0,-.055,.648,.205,.175,.185)
def hp(p): return Vector((H[0]+p[0]*H[3],H[1]+p[1]*H[4],H[2]+p[2]*H[5]))
def grid(rows,cell,bone='Head',weights=None,cap0=False,cap1=False,loop=True):
    bm=bmesh.new(); R=[[bm.verts.new(p) for p in r] for r in rows]; n=len(rows[0])
    for a,b in zip(R,R[1:]):
        for i in range(n if loop else n-1): bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i]))
    if cap0: bm.faces.new(R[0][::-1])
    if cap1: bm.faces.new(R[-1])
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); return finish(bm,cell,None if weights else bone,weights)
def ell(c,r,cell,bone='Head',head=True,rot=(0,0,0),seg=20,ring=12):
    if head: c=hp(c); r=[r[i]*H[3+i] for i in range(3)]
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=seg,v_segments=ring,radius=1); E=[Matrix.Rotation(math.radians(a),4,x) for a,x in zip(rot,'XYZ')]; bm.transform(Matrix.Translation(c)@E[2]@E[1]@E[0]@Matrix.Diagonal((*r,1))); return finish(bm,cell,bone)
def lathe(prof,cell,at=(0,0,0),rot=0,N=32,squash=1):
    '''머리 좌표의 (반지름, 높이)를 돌린 모자. rot는 뒤로 젖힌 각도'''
    M=Matrix.Rotation(math.radians(-rot),3,'X'); c=hp(at); return grid([[c+M@Vector((max(r,1e-5)*H[3]*math.cos(2*math.pi*i/N),max(r,1e-5)*H[3]*squash*math.sin(2*math.pi*i/N),z*H[5])) for i in range(N)] for r,z in prof],cell)
def cap(limit,cell,thick=1.09,N=44,M=12,tuck=.96):
    '''머리통을 덮는 머리카락이나 두건. limit(방향)은 끝나는 높이(머리 좌표). 앞은 방향 -90도'''
    rows=[]
    for j in range(M+1):
        r=[]
        for i in range(N):
            a=2*math.pi*i/N; e=math.asin(max(-.98,min(.98,limit(math.degrees(a))))); p=math.pi/2+(e-math.pi/2)*j/M; r.append(hp((thick*math.cos(p)*math.cos(a),thick*math.cos(p)*math.sin(a),thick*math.sin(p))))
        rows.append(r)
    rows.append([Vector(H[:3])+(p-Vector(H[:3]))*tuck/thick*.99 for p in rows[-1]]); return grid(rows,cell)
def front(a): return max(0,min(1,(-math.sin(math.radians(a))+.10)/.55))     # 앞이면 1, 옆과 뒤면 0
bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=40,v_segments=26,radius=1); L=[f for f in bm.faces if f.calc_center_median().y<-.42 and f.calc_center_median().z<.72]
ids=[f.index for f in L]; bm.faces.index_update(); ids=[f.index for f in L]; bm.transform(Matrix.Translation(H[:3])@Matrix.Diagonal((*H[3:],1))); hd=finish(bm,SKIN,'Head')
for i in ids: hd.data.attributes['cell'].data[i].value=FACE
# ---- 덧댄 것: 이미 만든 옷 위에 바깥에서 쏘아 붙인다 ----
def tree(objs):
    V,F,W=[],[],[]
    for o in objs:
        k=len(V); V+=[v.co.copy() for v in o.data.vertices]; F+=[[i+k for i in p.vertices] for p in o.data.polygons]; W+=[{o.vertex_groups[g.group].name:g.weight for g in v.groups} for v in o.data.vertices]
    return BVHTree.FromPolygons(V,F),V,F,W
def patch(T,rows,cell,lift=.010,thick=.012,loop=False):
    '''rows: (방향각도, 높이)의 격자. 앞이 0도, +가 손님의 왼쪽'''
    B,V,F,W=T; ws=[]; R=[]
    for r in rows:
        q=[]
        for a,z in r:
            d=Vector((math.sin(math.radians(a)),-math.cos(math.radians(a)),0)); c=Vector((0,-.05,z)); h,n,f,_=B.ray_cast(c+d*.6,-d)
            if h is None: h,n,f,_=B.find_nearest(c+d*.12)
            q.append(h+d*lift); m=[1/max(1e-4,(V[i]-h).length) for i in F[f]]; s=sum(m); w={}
            for i,k in zip(F[f],m):
                for b,x in W[i].items(): w[b]=w.get(b,0)+x*k/s
            ws.append(w)
        R.append(q)
    n=len(R[0]); m=len(R); flat=[p for r in R for p in r]; bm=bmesh.new(); A=[bm.verts.new(p) for p in flat]; I=[bm.verts.new(p+(Vector((0,-.05,p.z))-p).normalized()*thick) for p in flat]; k=lambda i,j:i*n+j
    for i in range(m-1):
        for j in range(n-1): q=(k(i,j),k(i,j+1),k(i+1,j+1),k(i+1,j)); bm.faces.new([A[x] for x in q]); bm.faces.new([I[x] for x in q[::-1]])
    edge=[k(0,j) for j in range(n)]+[k(i,n-1) for i in range(1,m)]+[k(m-1,j) for j in range(n-2,-1,-1)]+[k(i,0) for i in range(m-2,0,-1)]
    for a,b in zip(edge,edge[1:]+edge[:1]): bm.faces.new((A[b],A[a],I[a],I[b]))
    return finish(bm,cell,None,ws+ws)
def rect(a0,a1,z0,z1,n=9,m=9): return [[(a0+(a1-a0)*j/(n-1),z1+(z0-z1)*i/(m-1)) for j in range(n)] for i in range(m)]
def dot(T,a,z,r,cell):
    d=Vector((math.sin(math.radians(a)),-math.cos(math.radians(a)),0)); h,n,f,_=T[0].ray_cast(Vector((0,-.05,z))+d*.6,-d); w=T[3][T[2][f][0]]; bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=8,v_segments=6,radius=r); bm.transform(Matrix.Translation(h+d*r*.3)); return finish(bm,cell,None,lambda c:w)
def drop(o,f):
    '''덮여서 안 보이는 면을 지운다(움직일 때 뚫고 나오지 않게). f(각도, 높이)'''
    bm=bmesh.new(); bm.from_mesh(o.data); c=lambda q:(math.degrees(math.atan2(q.x,-(q.y+.05))),q.z); bmesh.ops.delete(bm,geom=[x for x in bm.faces if f(*c(x.calc_center_median()))],context="FACES"); bm.to_mesh(o.data); bm.free()
sleeve,hem=dict(Farmer=(.195,.185),Lady=(.165,.225),OldMan=(.212,.130))[who]
skin=from_body(SKIN,0,x0=sleeve-.012); drop(skin,lambda a,z:z<.10); shoes=from_body(SHOE,.013,z1=.070,soft=6)
top=from_body(TOP,.013,z0=hem,z1=.468,x1=sleeve,soft=2,flare=.10 if who!='Lady' else 0)
if who!='Lady': low=from_body(BOTTOM,.009,z0=.052,z1=.250,soft=3)
else:   # 치마: 앉으면 무릎을 따라 접히게 허벅지 뼈에 절반만 붙인다(다 붙이면 앞자락이 배 위로 말려 올라간다)
    def w(v):
        t=.5*max(0,min(1,(.250-v.z)/.13)); l=max(0,min(1,.5+v.x/.20)); return {'Hips':1-t,'LeftUpLeg':t*l,'RightUpLeg':t*(1-l)}
    N=36; prof=[(.150,.262),(.166,.235),(.180,.20),(.192,.16),(.203,.12),(.210,.085),(.196,.080),(.15,.10),(.02,.12)]
    low=grid([[Vector((r*math.cos(2*math.pi*i/N),-.045+r*.86*math.sin(2*math.pi*i/N),z)) for i in range(N)] for r,z in prof],BOTTOM,weights=w)
neck=grid([[Vector((r*math.cos(2*math.pi*i/20),-.058+r*math.sin(2*math.pi*i/20),z)) for i in range(20)] for r,z in((.085,.44),(.085,.50))],SKIN,'Neck')
T=tree([top,low])
for d in(1,-1):
    if who!='Lady': ell((d*1.0,.02,-.10),(.13,.17,.20),SKIN,rot=(0,0,d*-14),seg=12,ring=8)
if who=='Farmer':
    cap(lambda a:-.42+(.50+.42)*front(a),HAIR)
    lathe([(1.0,.40),(1.36,.33),(1.42,.38),(1.36,.42),(1.12,.50)],HAT,(0,.10,0),16); lathe([(1.12,.44),(1.13,.50),(1.09,.68),(1.03,.70)],BAND,(0,.10,0),16); lathe([(1.03,.62),(1.045,.69),(.99,.92),(.86,1.03),(.55,1.07),(0,1.08)],HAT,(0,.10,0),16)
    for s in(1,-1): patch(T,[[(s*(26-9*t+k),.432-.222*t) for k in(-5,0,5)] for t in[i/9 for i in range(10)]],EXTRA,.008); patch(T,[[(180+s*(22-10*t+k),.432-.222*t) for k in(-5,0,5)] for t in[i/9 for i in range(10)]],EXTRA,.008)
if who=='Lady':
    cap(lambda a:-.30+(.44+.30)*front(a),HAIR,1.06); cap(lambda a:-.62+(.56+.62)*front(a),HAT,1.15)
    ell((0,.93,-.56),(.20,.18,.17),HAT); [ell((d*.22,.93,-.78),(.17,.10,.26),HAT,rot=(14,d*-24,0),seg=14,ring=10) for d in(1,-1)]
    patch(T,rect(-34,34,.255,.395,7,6),EXTRA,.010); patch(T,rect(-52,52,.105,.262,21,11),EXTRA,.016); patch(T,rect(-179,179,.248,.272,41,3),EXTRA,.013)
    drop(low,lambda a,z:abs(a)<45 and .118<z); drop(top,lambda a,z:abs(a)<45 and z<.25)
    back=T[0].ray_cast(Vector((0,.6,.262)),Vector((0,-1,0)))[0].y; ell((0,back+.018,.262),(.036,.022,.03),EXTRA,'Hips',False); [ell((d*.036,back+.018,.235),(.026,.016,.045),EXTRA,'Hips',False,(0,d*-24,0),12,8) for d in(1,-1)]
if who=='OldMan':
    cap(lambda a:-.45+(.62+.45)*front(a),HAIR,1.07)
    for d in(1,-1): ell((d*.17,-.955,-.36),(.23,.13,.105),HAIR,rot=(0,d*16,d*10),seg=16,ring=10); ell((d*.36,-.90,-.40),(.12,.09,.07),HAIR,rot=(0,d*-14,d*16),seg=12,ring=8)
    lathe([(1.0,.42),(1.10,.40),(1.13,.46),(1.12,.52)],BAND,(0,.05,0),10); lathe([(1.08,.48),(1.17,.56),(1.19,.68),(1.07,.88),(.74,1.05),(.25,1.13),(.06,1.16),(0,1.165)],HAT,(0,.06,0),10,squash=.96); ell((0,-.95,.50),(.56,.38,.07),HAT,rot=(4,0,0),seg=24)
    for z in(.40,.335,.27,.205): dot(T,0,z,.013,EXTRA)
    patch(T,[[(-13-14*t,.462-.05*t),(-3,.452-.075*t)] for t in(0,.5,1)],EXTRA,.006); patch(T,[[(3,.452-.075*t),(13+14*t,.462-.05*t)] for t in(0,.5,1)],EXTRA,.006)
bpy.data.objects.remove(src)
# ---- 한 덩어리로 합치고, 색 칸을 UV로 바꾼다 ----
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); o=parts[0]; o.name=o.data.name=f'Char_Guest_{who}'; me=o.data
me.materials.clear(); cell=np.empty(len(me.polygons),'i'); me.attributes['cell'].data.foreach_get('value',cell); [me.uv_layers.remove(l) for l in list(me.uv_layers)]; uv=me.uv_layers.new(name='UV').data
co=np.array([v.co for v in me.vertices])
for p in me.polygons:
    for l in p.loop_indices:
        if cell[p.index]==FACE: q=co[me.loops[l].vertex_index]; uv[l].uv=(.5+(q[0]-H[0])/H[3]/2,.5+(q[2]-H[2])/H[5]/2)
        else: uv[l].uv=((cell[p.index]+.5)/8,.5)
    p.material_index=int(cell[p.index]==FACE)
me.attributes.remove(me.attributes['cell'])
os.makedirs(tex,exist_ok=True)
def save(name,px,w,h):
    im=bpy.data.images.new(name,w,h,alpha=False); im.pixels.foreach_set(px.astype('f').ravel()); im.filepath_raw=f'{tex}/{name}.png'; im.file_format='PNG'; im.save(); return im
for i,pal in enumerate(PAL[who]):
    px=np.ones((8,64,4)); 
    for c,h in enumerate(pal): px[:,c*8:c*8+8,:3]=[int(h[k:k+2],16)/255 for k in(0,2,4)]
    save(f'T_Guest_{who}_Color_{i+1}',px,64,8)
im=bpy.data.images.load(sheet); W=im.size[0]; S=np.empty(W*im.size[1]*4,'f'); im.pixels.foreach_get(S); S=S.reshape(im.size[1],W,4)[::-1]; r=['Farmer','Lady','OldMan'].index(who)
for k,n in enumerate(('Normal','Happy','Angry','Eat')): save(f'T_Guest_{who}_Face_{n}',S[r*512:r*512+512,k*512:k*512+512][::-1],512,512)
for n,f in(('Body',f'Color_1'),('Face','Face_Normal')):
    m=bpy.data.materials.new(f'M_Guest_{who}_{n}'); m.use_nodes=True; t=m.node_tree; i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f'{tex}/T_Guest_{who}_{f}.png'); t.links.new(i.outputs[0],t.nodes['Principled BSDF'].inputs['Base Color']); me.materials.append(m)
o.parent=rig; md=o.modifiers.new('Armature','ARMATURE'); md.object=rig; bpy.ops.object.vertex_group_normalize_all(lock_active=False); bpy.ops.object.vertex_group_limit_total(limit=4)
rig.animation_data_clear(); rig.name='Rig_Guest'; rig.scale=(SCALE,)*3; bpy.context.view_layer.update()
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active=rig; rig.data.pose_position='POSE'; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
me.calc_loop_triangles(); print('RESULT',who,'삼각형',len(me.loop_triangles),'크기',[round(x,3) for x in o.dimensions],'무게없는점',sum(not v.groups for v in me.vertices),rig.scale[:],o.scale[:])
bpy.context.preferences.filepaths.save_version=0; bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out))
