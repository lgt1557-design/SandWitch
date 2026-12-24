# 토끼: 새겨진 얼굴 선을 펴고, 면을 줄이고, 몸(슬롯 0)과 얼굴(슬롯 1)에 색을 칠해 FBX로 내보낸다
# blender -b 토끼_다듬음.blend -P h2_paint.py -- 결과폴더(FBX, 질감) 결과.blend
import bpy, sys, os, numpy as np
out, blend = sys.argv[sys.argv.index('--')+1:][:2]; os.makedirs(out,exist_ok=True)
TRIS=14000; FX0,FZ0,FS=-.2,.47,.4      # 얼굴 그림이 덮는 자리 (정면에서 본 x, z)
def co(me): a=np.empty(len(me.vertices)*3,'f'); me.vertices.foreach_get('co',a); return a.reshape(-1,3).astype('d')
def put(me,P): me.vertices.foreach_set('co',P.astype('f').ravel()); me.update()
def relax(me,free,n):
    P=co(me); E=np.empty(len(me.edges)*2,'i'); me.edges.foreach_get('vertices',E); E=E.reshape(-1,2); E=E[free[E].any(1)]
    ids=np.unique(E); m=np.full(len(P),-1); m[ids]=np.arange(len(ids)); e=m[E]; Q=P[ids]; f=free[ids]; deg=np.bincount(e.ravel(),minlength=len(ids))[:,None]
    for _ in range(n): Q[f]=(np.stack([np.bincount(e[:,0],Q[e[:,1],k],len(ids))+np.bincount(e[:,1],Q[e[:,0],k],len(ids)) for k in range(3)],1)/deg)[f]
    P[ids]=Q; put(me,P)
o=bpy.data.objects['Hare']; o.name='Char_Hare'; me=o.data; bpy.context.view_layer.objects.active=o; o.select_set(True)
P=co(me); x,y,z=P.T; front=(y<-.09)&(z>.50)&(z<.80)
relax(me,front&(abs(x)<.185)&(z>.565)&(z<.745),160); relax(me,front&(abs(x)<.06)&(z>.52)&(z<.60),30)
m=o.modifiers.new('d','DECIMATE'); m.ratio=TRIS/(2*len(me.polygons)); m.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier='d')
me=o.data; P=co(me); print('tris',len(me.polygons))
# --- UV: 얼굴은 정면에서 비춘 그대로, 나머지는 펼치기
for u in list(me.uv_layers): me.uv_layers.remove(u)
me.uv_layers.new(name='UV')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
F=np.array([p.vertices[:] for p in me.polygons]); N=np.array([p.normal for p in me.polygons]); C=P[F].mean(1)
face=(N[:,1]<-.35)&(C[:,2]>.50)&(C[:,2]<.775)&(abs(C[:,0])<.19)&(C[:,1]<-.06)
me.materials.clear()
for n in('M_Hare_Body','M_Hare_Face'): me.materials.append(bpy.data.materials.new(n))
me.polygons.foreach_set('material_index',face.astype('i')); uv=np.empty(len(me.loops)*2,'f'); me.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,3,2)
uv[face,:,0]=(P[F[face],0]-FX0)/FS; uv[face,:,1]=(P[F[face],2]-FZ0)/FS; me.uv_layers[0].data.foreach_set('uv',uv.ravel())
# --- 색. 재질의 밝은 면 색(마녀와 같은 값)이 곱해진 뒤 시안의 색이 되게 나눠 둔다
lin=lambda c: np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); srgb=lambda c: np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
hx=lambda r,g,b: srgb(np.clip(lin(np.array([r,g,b])/255)/lin(np.array([1.13,1.09,1.03])),0,1))
BODY,PINK,PINK2,NOSE=hx(243,227,207),hx(234,190,167),hx(205,158,133),hx(222,160,138)
INK,WHITE,IRIS,PUPIL,SHINE=hx(24,18,14),hx(250,243,233),hx(82,56,38),hx(34,22,16),np.ones(3)
def spline(p,n=14):
    p=np.array(p,float); q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]); r=[]
    for i in range(1,len(q)-2):
        t=np.linspace(0,1,n,endpoint=False)[:,None]; A,B,D,E=q[i-1:i+3]; r.append(.5*(2*B+(D-A)*t+(2*A-5*B+4*D-E)*t*t+(3*B-A-3*D+E)*t**3))
    return np.vstack(r+[p[-1:]])
def mix(img,idx,a,col): img[idx]=img[idx]*(1-a[:,None])+col*a[:,None]
def stroke(img,X,Z,p,w,col,on=None,ends=(0,0)):   # 가운데가 굵고 끝이 가는 선. ends=1이면 그 끝은 굵게 둔다
    c=spline(p); box=(X>c[:,0].min()-w)&(X<c[:,0].max()+w)&(Z>c[:,1].min()-w)&(Z<c[:,1].max()+w)
    if on is not None: box&=on
    idx=np.nonzero(box); q=np.stack([X[idx],Z[idx]],1); L=np.r_[0,np.cumsum(np.hypot(*np.diff(c,axis=0).T))]; best=np.full(len(q),9.); 
    for i in range(len(c)-1):
        d=c[i+1]-c[i]; t=np.clip(((q-c[i])@d)/(d@d),0,1); s=(L[i]+t*(L[i+1]-L[i]))/L[-1]
        r=w/2*np.clip(np.where(s<.5,np.maximum(np.sin(np.pi*s),ends[0]),np.maximum(np.sin(np.pi*s),ends[1])),.12,1)**.6
        best=np.minimum(best,np.linalg.norm(q-c[i]-d*t[:,None],axis=1)-r)
    mix(img,idx,np.clip(.5-best/AA,0,1),col)
def inside(X,Z,p):
    m=np.zeros(X.shape,bool); a=p[-1]
    for b in p:
        if a[1]!=b[1]: m^=((b[1]>Z)!=(a[1]>Z))&(X<(a[0]-b[0])*(Z-b[1])/(a[1]-b[1])+b[0])
        a=b
    return m
def save(a,n):
    h,w=a.shape[:2]; i=bpy.data.images.new(n,w,h,alpha=False); i.pixels=np.dstack([a,np.ones((h,w))]).astype('f').ravel(); i.filepath_raw=os.path.join(out,n+'.png'); i.file_format='PNG'; i.save(); return i
# 얼굴 (행 0이 아래). 자리는 다듬은 모형을 정면에서 0.0005 간격으로 잰 값
R=2048; AA=FS/R*2; g=(np.arange(R)+.5)/R*FS; X,Z=np.meshgrid(g+FX0,g+FZ0); f=np.empty((R,R,3)); f[:]=BODY
W=lambda pts:[((a-400)*.0005,.66+(400-b)*.0005) for a,b in pts]
def eye(bowl,iris,shine,rx,ry):
    b=inside(X,Z,spline(W(bowl+bowl[:1]))); (ix,iz),(sx,sz)=W([iris,shine]); f[b]=WHITE
    e=((X-ix)/(rx*.0005))**2+((Z-iz)/(ry*.0005))**2; f[b&(e<1)]=IRIS; f[b&(((X-ix)/(rx*.0005*.62))**2+((Z-iz-.004)/(ry*.0005*.66))**2<1)]=PUPIL
    f[b&(((X-sx)/.0085)**2+((Z-sz)/.0105)**2<1)]=SHINE
eye([(104,436),(200,442),(303,448),(302,490),(280,540),(205,564),(140,532),(110,480)],(236,494),(262,472),58,64)
eye([(482,452),(590,443),(700,435),(690,485),(655,538),(588,562),(520,545),(488,492)],(606,492),(634,470),60,64)
for p,w,e in [([(86,432),(200,440),(312,450)],.0105,(.5,.6)),([(470,453),(590,443),(716,433)],.0105,(.6,.5)),   # 눈꺼풀
    ([(118,346),(200,360),(300,384)],.0085,(0,.5)),([(462,338),(530,298),(600,274),(676,296)],.0095,(.5,0)),            # 눈썹
    ([(110,470),(135,532),(205,565),(275,545),(300,490)],.003,(0,0)),([(490,490),(522,547),(588,563),(655,540),(690,480)],.003,(0,0)),
    ([(490,418),(510,398),(560,390)],.003,(0,0)),([(262,400),(292,412),(304,428)],.003,(0,0)),
    ([(318,630),(338,652),(364,650),(383,630)],.0055,(0,.5)),([(383,630),(405,654),(435,654),(464,622)],.0055,(.5,0))]: stroke(f,X,Z,W(p),w,INK,ends=e)
nose=W([(360,572),(383,568),(406,572),(396,594),(383,602),(370,594)]); f[inside(X,Z,spline(nose+nose[:1]))]=NOSE; stroke(f,X,Z,nose+nose[:1],.003,INK,ends=(1,1))
f=f.reshape(1024,2,1024,2,3).mean((1,3)); fi=save(f,'T_Hare_Face_Normal')
# 몸: 질감 칸마다 모형의 어디인지 구해서 칠한다 (이음매가 어긋나지 않는다)
T=2048; pos=np.full((T,T,3),np.nan); nrm=np.zeros((T,T,3)); VN=np.array([v.normal for v in me.vertices])
for k in np.flatnonzero(~face):
    t=uv[k].astype('d')*T-.5; a,b,c=t; x0,y0=np.maximum(np.floor(t.min(0)-1.5),0).astype(int); x1,y1=np.minimum(np.ceil(t.max(0)+1.5),T-1).astype(int)
    D=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
    if abs(D)<1e-9: continue
    gx,gy=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); u=((gx-a[0])*(c[1]-a[1])-(c[0]-a[0])*(gy-a[1]))/D; v=((b[0]-a[0])*(gy-a[1])-(gx-a[0])*(b[1]-a[1]))/D
    tol=1.2/np.sqrt(abs(D)); m=(u>-tol)&(v>-tol)&(u+v<1+tol); core=(u>=0)&(v>=0)&(u+v<=1); m&=core|np.isnan(pos[y0:y1+1,x0:x1+1,0])
    w=np.stack([1-u-v,u,v],-1)[m]; pos[gy[m],gx[m]]=w@P[F[k]]; nrm[gy[m],gx[m]]=w@VN[F[k]]
b=np.empty((T,T,3)); b[:]=BODY; ok=~np.isnan(pos[...,0]); X,Y,Z=[np.where(ok,pos[...,i],9) for i in range(3)]; fr=ok&(nrm[...,1]<.15); AA=.0014
for side,pts,edge in [(-1,[(262,108),(310,135),(360,185),(400,245),(440,320),(470,400),(490,490),(505,590),(518,700),(524,800),(455,800),(400,715),(340,620),(290,510),(250,380),(232,260),(235,160)],10),
                 (1,[(1345,105),(1295,135),(1245,200),(1205,280),(1165,370),(1135,470),(1115,560),(1098,660),(1085,800),(1135,800),(1200,690),(1260,590),(1315,470),(1355,350),(1375,240),(1378,160)],9)]:
    c=400 if side<0 else 1200; w=[(side*.15+(a-c)*.000375,.94+(400-d)*.000375) for a,d in pts]; ear=fr&(Z>.785)&(X*side>0); s=spline(w+w[:1]); inn=ear&inside(X,Z,s); b[inn]=PINK
    e=w[2:edge]; stroke(b,X,Z,e,.030,PINK2,on=inn,ends=(0,.9)); stroke(b,X,Z,w[1:edge],.0038,INK,on=ear,ends=(0,.6))
for a in(-.141,-.0925,.0925,.142):   # 발가락
    stroke(b,X,Z,[(a*1.0,.050),(a*1.01,.028),(a*1.0,.006)],.0055,INK,on=fr&(Z<.07),ends=(0,.7))
for s in(-1,1):                       # 손가락
    for zz in(.399,.431): stroke(b,X,Z,[(s*.293,zz),(s*.312,zz-.001),(s*.332,zz)],.005,INK,on=ok&(Y<-.055)&(abs(X)>.27),ends=(0,.7))
bi=save(b,'T_Hare_Color')
for mt,i in zip(me.materials,(bi,fi)):
    mt.use_nodes=True; nt=mt.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=i; nt.nodes.active=t; nt.links.new(t.outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color'])
me.shade_smooth(); print('face tris',int(face.sum()))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'Char_Hare.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=blend)
