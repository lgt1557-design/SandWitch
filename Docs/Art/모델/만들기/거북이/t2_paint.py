# 거북이: 면을 줄이고, 몸(슬롯 0)과 얼굴(슬롯 1)에 색을 칠해 FBX로 내보낸다. 방법은 토끼 h2_paint.py와 같다
# blender -b 거북이_다듬음.blend -P t2_paint.py -- 결과폴더(FBX, 질감) 결과.blend
import bpy, sys, os, math, numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from common import *
out, blend = sys.argv[sys.argv.index('--')+1:][:2]; os.makedirs(out,exist_ok=True)
TRIS=14000; FX0,FZ0,FS=-.2,.63,.4      # 얼굴 그림이 덮는 자리 (정면에서 본 x, z)
o=bpy.data.objects['Turtle']; o.name='Char_Turtle'; me=o.data; bpy.context.view_layer.objects.active=o; o.select_set(True)
m=o.modifiers.new('d','DECIMATE'); m.ratio=TRIS/(2*len(me.polygons)); m.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier='d')
me=o.data; P=co(me); print('tris',len(me.polygons))
for u in list(me.uv_layers): me.uv_layers.remove(u)
me.uv_layers.new(name='UV')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
F=np.array([p.vertices[:] for p in me.polygons]); N=np.array([p.normal for p in me.polygons]); C=P[F].mean(1)
face=(N[:,1]<-.35)&(C[:,2]>.665)&(C[:,2]<.965)&(abs(C[:,0])<.185)&(C[:,1]<-.06)
me.materials.clear()
for n in('M_Turtle_Body','M_Turtle_Face'): me.materials.append(bpy.data.materials.new(n))
me.polygons.foreach_set('material_index',face.astype('i')); uv=np.empty(len(me.loops)*2,'f'); me.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,3,2)
uv[face,:,0]=(P[F[face],0]-FX0)/FS; uv[face,:,1]=(P[F[face],2]-FZ0)/FS; me.uv_layers[0].data.foreach_set('uv',uv.ravel())
# --- 색. 재질의 밝은 면 색이 곱해진 뒤 아래 색이 되게 나눠 둔다
lin=lambda c: np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); srgb=lambda c: np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
hx=lambda r,g,b: srgb(np.clip(lin(np.array([r,g,b])/255)/lin(np.array([1.13,1.09,1.03])),0,1))
SKIN,BELLY,BELLYLINE=hx(152,180,104),hx(216,205,150),hx(140,134,88)
PLATE,PLATE2,RIM,NAIL=hx(74,116,78),hx(56,92,64),hx(60,98,68),hx(222,214,176)
INK,WHITE,LID,IRIS,PUPIL,SHINE=hx(24,18,14),hx(250,243,233),hx(214,200,184),hx(74,48,32),hx(30,20,15),np.ones(3)
def spline(p,n=14):
    p=np.array(p,float); q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]); r=[]
    for i in range(1,len(q)-2):
        t=np.linspace(0,1,n,endpoint=False)[:,None]; A,B,D,E=q[i-1:i+3]; r.append(.5*(2*B+(D-A)*t+(2*A-5*B+4*D-E)*t*t+(3*B-A-3*D+E)*t**3))
    return np.vstack(r+[p[-1:]])
def stroke(img,X,Z,p,w,col,on=None,ends=(0,0),curve=True):   # 가운데가 굵고 끝이 가는 선. ends=1이면 그 끝은 굵게 둔다
    c=spline(p) if curve else np.array(p,float); box=(X>c[:,0].min()-w)&(X<c[:,0].max()+w)&(Z>c[:,1].min()-w)&(Z<c[:,1].max()+w)
    if on is not None: box&=on
    idx=np.nonzero(box); q=np.stack([X[idx],Z[idx]],1); L=np.r_[0,np.cumsum(np.hypot(*np.diff(c,axis=0).T))]; best=np.full(len(q),9.)
    for i in range(len(c)-1):
        d=c[i+1]-c[i]; t=np.clip(((q-c[i])@d)/(d@d),0,1); s=(L[i]+t*(L[i+1]-L[i]))/L[-1]
        r=w/2*np.clip(np.where(s<.5,np.maximum(np.sin(np.pi*s),ends[0]),np.maximum(np.sin(np.pi*s),ends[1])),.12,1)**.6
        best=np.minimum(best,np.linalg.norm(q-c[i]-d*t[:,None],axis=1)-r)
    a=np.clip(.5-best/AA,0,1)[:,None]; img[idx]=img[idx]*(1-a)+col*a
def inside(X,Z,p):
    m=np.zeros(X.shape,bool); a=p[-1]
    for b in p:
        if a[1]!=b[1]: m^=((b[1]>Z)!=(a[1]>Z))&(X<(a[0]-b[0])*(Z-b[1])/(a[1]-b[1])+b[0])
        a=b
    return m
def save(a,n):
    h,w=a.shape[:2]; i=bpy.data.images.new(n,w,h,alpha=False); i.pixels=np.dstack([a,np.ones((h,w))]).astype('f').ravel(); i.filepath_raw=os.path.join(out,n+'.png'); i.file_format='PNG'; i.save(); return i
# 얼굴 (행 0이 아래). 치수는 2번 그림에서 잰 값
R=2048; AA=FS/R*2; g=(np.arange(R)+.5)/R*FS; X,Z=np.meshgrid(g+FX0,g+FZ0); f=np.empty((R,R,3)); f[:]=SKIN
el=lambda x,z,a,b: ((X-x)/a)**2+((Z-z)/b)**2
for s in(-1,1):
    ex,ez=s*.101,.808; b=el(ex,ez,.048,.059)<1; f[b]=WHITE; f[b&(el(ex,ez-.013,.050,.063)>1)]=LID     # 눈꺼풀 그늘
    ix=ex-s*.006; f[b&(el(ix,ez-.001,.0335,.0475)<1)]=INK; f[b&(el(ix,ez-.001,.0310,.0450)<1)]=PUPIL
    f[b&(el(ix,ez-.001,.0310,.0450)<1)&(el(ix,ez+.012,.036,.045)>1)]=IRIS; f[b&(el(ix+.008,ez+.0165,.0100,.0122)<1)]=SHINE
    t=np.radians(np.linspace(196,-14,15)); stroke(f,X,Z,[(ex-s*math.cos(a)*-.049,ez+math.sin(a)*.060) for a in t],.0115,INK,ends=(0,0))      # 속눈썹
    stroke(f,X,Z,[(s*.052,.884),(s*.082,.898),(s*.116,.911)],.0105,INK,ends=(.55,0))                                                  # 화난 눈썹
    stroke(f,X,Z,[(s*.060,.862),(s*.068,.872),(s*.080,.879)],.003,INK); stroke(f,X,Z,[(s*.0085,.745),(s*.0140,.7515)],.0042,INK,ends=(.6,.4),curve=False)
stroke(f,X,Z,[(-.027,.694),(-.012,.705),(.002,.7065),(.015,.703),(.027,.693)],.0055,INK)
f=f.reshape(1024,2,1024,2,3).mean((1,3)); fi=save(f,'T_Turtle_Face_Normal')
# 몸: 질감 칸마다 모형의 어디인지 구해서 칠한다 (이음매가 어긋나지 않는다)
T=2048; pos=np.full((T,T,3),np.nan); nrm=np.zeros((T,T,3)); VN=np.array([v.normal for v in me.vertices])
for k in np.flatnonzero(~face):
    t=uv[k].astype('d')*T-.5; a,b,c=t; x0,y0=np.maximum(np.floor(t.min(0)-1.5),0).astype(int); x1,y1=np.minimum(np.ceil(t.max(0)+1.5),T-1).astype(int)
    D=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
    if abs(D)<1e-9: continue
    gx,gy=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); u=((gx-a[0])*(c[1]-a[1])-(c[0]-a[0])*(gy-a[1]))/D; v=((b[0]-a[0])*(gy-a[1])-(gx-a[0])*(b[1]-a[1]))/D
    tol=1.2/np.sqrt(abs(D)); m=(u>-tol)&(v>-tol)&(u+v<1+tol); core=(u>=0)&(v>=0)&(u+v<=1); m&=core|np.isnan(pos[y0:y1+1,x0:x1+1,0])
    w=np.stack([1-u-v,u,v],-1)[m]; pos[gy[m],gx[m]]=w@P[F[k]]; nrm[gy[m],gx[m]]=w@VN[F[k]]
b=np.empty((T,T,3)); b[:]=SKIN; ok=~np.isnan(pos[...,0]); X,Y,Z=[np.where(ok,pos[...,i],9) for i in range(3)]; AA=.0014
# 배판
half=[(0,.580),(.050,.592),(.090,.594),(.116,.570),(.130,.500),(.141,.420),(.139,.340),(.117,.270),(.072,.224),(0,.206)]
s=spline(half+[(-x,z) for x,z in half[-2:0:-1]]+half[:1]); fr=ok&(Y<-.05); be=fr&inside(X,Z,s); b[be]=BELLY
for p in([(0,.578),(0,.40),(0,.208)],[(-.138,.462),(0,.448),(.138,.462)],[(-.139,.336),(0,.318),(.139,.336)]): stroke(b,X,Z,p,.0045,BELLYLINE,on=be,ends=(.5,.5))
stroke(b,X,Z,s,.0045,INK,on=fr,ends=(1,1),curve=False)
# 등딱지: 테두리와 판 무늬
h,q=HEAD,SHELL; r=np.hypot(X/q['rx'],(Z-q['z'])/q['rz']); hd=(abs(X/h['rx'])**2.25+abs((Y-h['y'])/h['ry'])**2.25+abs((Z-h['z'])/h['rz'])**2.25)<1.06
sh=ok&(r<1.2)&~hd&(Y>q['y']-.035*np.sqrt(np.clip(1-r*r,0,1))-.006-.022*np.clip(1-abs(r-1)/.12,0,1)**.5)&(Z<.70); b[sh]=RIM
top=sh&(Y>q['y']); dome=top&(r<.925); b[dome]=PLATE; at=lambda u,v:(u*q['rx'],q['z']+v*q['rz'])
L=[]
for k in(-1,1):
    L.append([(k*.22,.82),(k*.44,.55),(k*.22,.27),(k*.44,0),(k*.22,-.27),(k*.44,-.55),(k*.22,-.82)]); L+=[[(k*.44,.55),(k*.70,.64)],[(k*.44,0),(k*.95,0)],[(k*.44,-.55),(k*.70,-.64)],[(k*.22,.82),(k*.27,.92)],[(k*.22,-.82),(k*.27,-.92)]]
L+=[[(-.22,v),(.22,v)] for v in(.82,.27,-.27,-.82)]
for w,col,dx,dz in((.024,PLATE2,.005,-.007),(.0075,INK,0,0)):
    for p in L: stroke(b,X,Z,[(x+dx,z+dz) for x,z in map(lambda c:at(*c),p)],w,col,on=dome,ends=(1,1),curve=False)
ring=[at(.925*math.cos(t),.925*math.sin(t)) for t in np.linspace(0,2*math.pi,90)]; stroke(b,X,Z,ring,.0075,INK,on=top,ends=(1,1),curve=False)
for t in np.radians(np.arange(15,375,30)): stroke(b,X,Z,[at(.93*math.cos(t),.93*math.sin(t)),at(1.13*math.cos(t),1.13*math.sin(t))],.006,INK,on=sh&(r>.9),ends=(.9,.6),curve=False)
# 발톱과 손가락
ft=ok&(Y<-.05)&(Z<.07)&(nrm[...,2]>-.6)
for c in(-.178,-.133,-.088,.088,.133,.178):
    p=[(c-.0165,-.004),(c-.0145,.018),(c,.031),(c+.0145,.018),(c+.0165,-.004)]; e=spline(p); b[ft&inside(X,Z,e)]=NAIL; stroke(b,X,Z,p,.0050,INK,on=ft,ends=(1,1))
for k in(-1,1):
    for zz in(.562,.597): stroke(b,X,Z,[(k*.375,zz),(k*.400,zz-.001),(k*.425,zz)],.005,INK,on=ok&(Y<-.075)&(abs(X)>.35),ends=(0,.7))
bi=save(b,'T_Turtle_Color')
for mt,i in zip(me.materials,(bi,fi)):
    mt.use_nodes=True; nt=mt.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=i; nt.nodes.active=t; nt.links.new(t.outputs[0],nt.nodes['Principled BSDF'].inputs['Base Color'])
me.shade_smooth(); print('face tris',int(face.sum()))
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'Char_Turtle.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=blend)
