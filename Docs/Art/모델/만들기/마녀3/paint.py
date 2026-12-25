# 머리카락 그림: 원본의 골을 펜 선으로, 챙 밑 그늘과 하이라이트. 나머지 부위는 색 칸 하나씩 → q/T_Color.png, q/T_Shade.png, q/done.blend
import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
SH=dict(black='1B1A20',hair='DDB26E',skin='F2BFA4',red='8E2530',cream='DCC4AE',gold='B27F28',ear='EBAE90',ink='1C130E',liner='7E2027',hairin='DDB26E')
Z=4096; o=bpy.data.objects['Char_Witch']; me=o.data; N=list(o['parts']); CN=list(o['cols']); F=np.array([p.vertices[:] for p in me.polygons]); pid=np.empty(len(F),np.int32); me.attributes['part'].data.foreach_get('value',pid); col=np.empty(len(F),np.int32); me.attributes['col'].data.foreach_get('value',col)
P=np.array([v.co[:] for v in me.vertices]); h=pid==N.index('Hair')
col[(pid==N.index('CapeIn'))&(P[F].mean(1)[:,2]>.655)]=CN.index('black')   # 어깨 위로 비치는 안감은 검게
t=bpy.data.meshes.new('t'); hv=np.unique(F[h]); mp=np.full(len(P),-1); mp[hv]=np.arange(len(hv)); t.from_pydata(P[hv].tolist(),[],mp[F[h]].tolist()); T=bpy.data.objects.new('T',t); sc=bpy.context.scene; sc.collection.objects.link(T)
for q in bpy.context.selected_objects: q.select_set(False)
bpy.context.view_layer.objects.active=T; T.select_set(True); t.uv_layers.new(name='UV'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.003); bpy.ops.object.mode_set(mode='OBJECT'); t.polygons.foreach_set('use_smooth',[True]*len(t.polygons))
uv=np.empty(len(t.loops)*2,np.float32); t.uv_layers['UV'].data.foreach_get('uv',uv); uv=uv.reshape(-1,2); uv=(uv-uv.min(0))/(uv.max(0)-uv.min(0)).max(); uv=uv*[.95,.95]+.004; t.uv_layers['UV'].data.foreach_set('uv',uv.astype(np.float32).ravel())
# 원본 머리카락의 오목함
d=np.load('q/parts/HairHigh.npz'); hi=add('HH',d['V'],d['F'],'hair'); Hm=hi.data; V=d['V']; E=np.array([e.vertices[:] for e in Hm.edges]); dg=np.maximum(np.bincount(E.ravel(),minlength=len(V)),1); nn=np.array([v.normal[:] for v in Hm.vertices])
av=lambda a:(np.stack([np.bincount(E[:,0],a[E[:,1],i],len(V))+np.bincount(E[:,1],a[E[:,0],i],len(V)) for i in range(a.shape[1])],1))/dg[:,None]
W=V.copy()
for _ in range(10): W=av(W)
co=((W-V)*nn).sum(1)[:,None]*1000
wd=co.copy()
for _ in range(30): wd=av(wd)
co=co-wd
for _ in range(3): co=.4*co+.6*av(co)
bm=bmesh.new(); bm.from_mesh(Hm); rg={v.index for v in bm.verts if v.is_boundary}; bm.free(); m=np.zeros(len(V),bool); m[list(rg)]=True
for _ in range(9): w=m.copy(); w[E[:,0]]|=m[E[:,1]]; w[E[:,1]]|=m[E[:,0]]; m=w
co[m]=-1
print('LOG conc',np.percentile(co,[5,50,90,95,98]).round(3)); A=Hm.color_attributes.new('c','FLOAT_COLOR','POINT'); A.data.foreach_set('color',np.c_[co,co,co,co*0+1].astype(np.float32).ravel())
sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.cycles.device='CPU'; b=sc.render.bake; b.margin=0
def mat(ob): m=bpy.data.materials.new('b'); m.use_nodes=True; n=m.node_tree; n.nodes.clear(); e=n.nodes.new('ShaderNodeEmission'); u=n.nodes.new('ShaderNodeOutputMaterial'); n.links.new(e.outputs[0],u.inputs[0]); ob.data.materials.clear(); ob.data.materials.append(m); return n,e
nl,el=mat(T); tc=nl.nodes.new('ShaderNodeTexImage'); nl.nodes.active=tc; nh,eh=mat(hi); vc=nh.nodes.new('ShaderNodeVertexColor'); vc.layer_name='c'; nh.links.new(vc.outputs[0],eh.inputs[0])
def bake(): i=bpy.data.images.new('b',Z,Z,alpha=True,float_buffer=True); i.colorspace_settings.name='Non-Color'; i.generated_color=(0,0,0,0); tc.image=i; bpy.ops.object.bake(type='EMIT'); a=np.empty(Z*Z*4,np.float32); i.pixels.foreach_get(a); return a.reshape(Z,Z,4)
hi.hide_render=False; T.hide_render=False
for q in bpy.context.selected_objects: q.select_set(False)
hi.select_set(True); T.select_set(True); bpy.context.view_layer.objects.active=T; b.use_selected_to_active=True; b.cage_extrusion=.003; b.max_ray_distance=.008; cv=bake()[...,0]
hi.select_set(False); b.use_selected_to_active=False; g=nl.nodes.new('ShaderNodeNewGeometry'); nl.links.new(g.outputs['Position'],el.inputs[0]); pb=bake(); ins=(pb[...,:3]!=0).any(-1); p=pb[...,:3]
base=np.zeros((Z,Z,3),np.float32); base[:]=hx(COL['hair']); shd=np.zeros_like(base); shd[:]=hx(SH['hair']); mix=lambda a,c,k:a*(1-k[...,None])+hx(c).astype(np.float32)*k[...,None]
x,y,z=p[...,0],p[...,1],p[...,2]
# 챙 밑 그늘
br=P[np.unique(F[pid==N.index('BrimUnder')])]; th=np.arctan2(br[:,0],-br[:,1]); r=np.hypot(br[:,0],br[:,1]); D=np.stack([br[:,0],br[:,1],br[:,0]**2,br[:,1]**2,br[:,0]*br[:,1],np.ones(len(br))],1); m=r<.125; k=np.linalg.lstsq(D[m],br[m,2],rcond=None)[0]; zb=k[0]*x+k[1]*y+k[2]*x*x+k[3]*y*y+k[4]*x*y+k[5]; gap=zb-z
lim=.0125+.0028*np.sin(np.arctan2(x,-y)*9+.7)+.0018*np.sin(np.arctan2(x,-y)*23); s=np.clip((lim-gap)/.0006,0,1)*ins; base=mix(base,'E3BC78',s)
# 하이라이트: 앞에서 본 자리에 끝이 뾰족한 획
hl=np.zeros((Z,Z),np.float32)
for x0,z0,x1,z1,w in ((-.0500,.8330,-.0440,.8480,.0016),(-.0455,.8345,-.0405,.8465,.0009),(-.0360,.8400,-.0325,.8490,.0008),(.0430,.8330,.0400,.8470,.0013),(.0480,.8300,.0450,.8420,.0008),(-.0740,.7990,-.0730,.8180,.0013),(.0745,.7960,.0745,.8130,.0011)):
    v=np.array([x1-x0,z1-z0]); L=np.hypot(*v); u=((x-x0)*v[0]+(z-z0)*v[1])/L/L; e=abs((x-x0)*v[1]-(z-z0)*v[0])/L; ww=w*np.sqrt(np.clip(4*u*(1-u),0,1)); hl=np.maximum(hl,np.clip((ww-e)/.00025,0,1)*(u>0)*(u<1)*(y<-.03))
base=mix(base,'FFF4D2',hl*ins*(1-s))
# 펜 선: 깊은 골
lo_,hi_=np.percentile(co,[92,94.5]); ln=np.clip((cv-lo_)/(hi_-lo_),0,1)*ins; base=mix(base,'E3BB76',ln); shd=mix(shd,'CB9C58',ln); a_,b_=np.percentile(co,[97.2,97.9]); ln=np.clip((cv-a_)/(b_-a_),0,1)*ins*(np.hypot(x+.087,z-.823)>.013); base=mix(base,'7A5226',ln*.95); shd=mix(shd,'6A441E',ln*.95)
def dil(a,k=12):
    dn=ins.copy(); a=a.copy()
    for _ in range(k):
        for ax,q in ((0,1),(0,-1),(1,1),(1,-1)): w=np.roll(dn,q,ax)&~dn; a[w]=np.roll(a,q,ax)[w]; dn|=w
    return a
base=dil(base); shd=dil(shd)
# 색 칸: 오른쪽 위 가장자리
n=len(CN); pos={}
for i,c in enumerate(CN): a0=int(Z*.962); b0=int(Z*(.02+.09*i)); base[b0:b0+int(Z*.08),a0:]=hx(COL[c]); shd[b0:b0+int(Z*.08),a0:]=hx(SH.get(c,COL[c])); pos[i]=(.981,.02+.09*i+.04)
for nm,a in (('Color',base),('Shade',shd)):
    a=a.reshape(Z//2,2,Z//2,2,3).mean((1,3)); im=bpy.data.images.new('T_Witch_'+nm,Z//2,Z//2,alpha=False); q=np.ones((Z//2,Z//2,4),np.float32); q[...,:3]=a; im.pixels.foreach_set(q.ravel()); im.filepath_raw=f'{S}/q/T_{nm}.png'; im.file_format='PNG'; im.save()
# UV 옮기기: 0번 = 색 그림, 얼굴은 얼굴 그림
u=np.empty(len(me.loops)*2,np.float32); me.uv_layers['UV'].data.foreach_get('uv',u); u=u.reshape(-1,2); k=pid.repeat(3); c=col.repeat(3); u0=np.array([pos[i] for i in range(n)])[c]; f=k==N.index('Face'); hh=k==N.index('Hair'); u=np.where(f[:,None],u,u0); u[hh]=uv; me.uv_layers['UV'].data.foreach_set('uv',u.astype(np.float32).ravel()); me.polygons.foreach_set('material_index',(pid==N.index('Face')).astype(np.int32))
for q in (T,hi): bpy.data.objects.remove(q)
bpy.ops.wm.save_as_mainfile(filepath=S+'/q/done.blend')
