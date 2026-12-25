# 부위를 합치고 뼈대·앉은 자세·망토를 넣는다 → q/rigged.blend
import sys,os,glob; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
from mathutils import Matrix
ROOT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"; n5=open(ROOT+r'\만들기\마녀2\n5_rig.py',encoding='utf8').read()
bpy.ops.wm.open_mainfile(filepath=S+'/q/head.blend'); o=bpy.data.objects['Face']; bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free()
parts=[('Face',np.array([v.co[:] for v in o.data.vertices]),np.array([p.vertices[:] for p in o.data.polygons]),'skin')]; bpy.data.objects.remove(o)
for f in sorted(glob.glob('q/parts/*.npz')):
    n=os.path.basename(f)[:-4]
    if n!='HairHigh': d=np.load(f); parts.append((n,d['V'],d['F'],str(d['col'])))
NAMES=[p[0] for p in parts]+['Cape','CapeIn']; CN=list(COL); V=[];F=[];pid=[];col=[];b=0
for i,(n,v,f,c) in enumerate(parts): V.append(v); F.append(f+b); b+=len(v); pid+=[i]*len(f); col+=[CN.index(c)]*len(f)
V=np.concatenate(V); TRI=F=np.concatenate(F); pid=np.array(pid); vp=np.zeros(len(V),int); vp[F]=pid[:,None]; me=bpy.data.meshes.new('Char_Witch'); me.from_pydata(V.tolist(),[],F.tolist()); lo=bpy.data.objects.new('Char_Witch',me); bpy.context.scene.collection.objects.link(lo)
me.polygons.foreach_set('use_smooth',[True]*len(F)); me.attributes.new('part','INT','FACE').data.foreach_set('value',pid.astype(np.int32)); me.attributes.new('col','INT','FACE').data.foreach_set('value',np.array(col,np.int32))
BIG=1.08; CAPE=.62; PIV=Vector((0,0,.722)); before=set(bpy.data.objects)
seg=lambda a,b_:n5[n5.index(a):n5.index(b_)]
exec(seg("bpy.ops.import_scene.gltf","# 영향값 다듬기").replace("ss = lambda","ss1 = lambda").replace("ss((c.z","ss1((c.z"))
names=[g.name for g in lo.vertex_groups]; ix={n:i for i,n in enumerate(names)}; W=np.zeros((len(V),len(names)),np.float32)
for v in me.vertices:
    for g in v.groups: W[v.index,g.group]=g.weight
W/=np.maximum(W.sum(1),1e-6)[:,None]; isp=lambda *a:np.isin(vp,[NAMES.index(q) for q in a]); J=lambda n:ix['mixamorig:'+n]
ed=np.array([e.vertices[:] for e in me.edges]); z=V[:,2]
def setw(m,**k): W[m]=0; [W.__setitem__((m,J(n)),v) for n,v in k.items()]
for _ in range(10):
    a=np.zeros_like(W); c=np.zeros(len(W)); np.add.at(a,ed[:,0],W[ed[:,1]]); np.add.at(a,ed[:,1],W[ed[:,0]]); np.add.at(c,ed.ravel(),1); m=isp('SleeveL','SleeveR','Torso'); W[m]=(.5*W+.5*a/np.maximum(c,1)[:,None])[m]
setw(isp('Face','EarL','EarR','Hair','HairLine','Lock','HairIn','BrimTop','BrimUnder','Band','Crown','Buckle'),Head=1)
m=isp('Neck'); t=np.clip((z[m]-.700)/.045,0,1); W[m]=0; W[m,J('Head')]=np.clip(t*2-1,0,1); W[m,J('Neck')]=1-abs(t*2-1); W[m,J('Spine2')]=np.clip(1-t*2,0,1)
setw(isp('CollarL','CollarR'),Spine2=.7,Neck=.3); setw(isp('Button'),Spine2=1)
m=isp('Torso')&(abs(V[:,0])<.05)&(z>.66); setw(m,Spine2=1)
for s_,k in (('Left','L'),('Right','R')): setw(isp('Cuff'+k),**{s_+'ForeArm':.55,s_+'Hand':.45})
top=np.argsort(-W,1)[:,4:]; np.put_along_axis(W,top,0,1); W/=np.maximum(W.sum(1),1e-6)[:,None]; lo.vertex_groups.clear()
for i,n in enumerate(names):
    g=lo.vertex_groups.new(name=n)
    for v in np.nonzero(W[:,i]>.002)[0]: g.add([int(v)],float(W[v,i]),'REPLACE')
lo.parent=arm; a=lo.modifiers.new('뼈대','ARMATURE'); a.object=arm; arm.data.pose_position='POSE'
for q_ in new:
    if q_ is not arm: bpy.data.objects.remove(q_)
exec(seg("B = lambda n","# 원본의 망토는 끝단이").replace("aim('Neck', (0, -.16, 1)); aim('Head', (0, -.22, 1))","aim('Neck', (0, -.16, 1)); aim('Head', (0, -.15, 1))"))
bpy.context.view_layer.update(); ev=lo.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; q=np.array([v.co[:] for v in ev.vertices])
bvh=BVHTree.FromPolygons([Vector(v) for v in q],[tuple(map(int,f)) for f,p in zip(TRI,pid) if NAMES[p] in ('Torso','SleeveL','SleeveR')])
ss_=ss; ss=lambda t:float(ss_(t))
exec(seg("NT, NZ = 180","def flat_uv(h)").replace("NC, NR = 50, 11","NC, NR = 72, 13"))
# 망토를 T자세 자리로 되돌려 붙인다
MM={n:arm.pose.bones[n].matrix@arm.data.bones[n].matrix_local.inverted() for n in ('mixamorig:LeftArm','mixamorig:RightArm','mixamorig:Spine2')}
bm=bmesh.new(); bm.from_mesh(me); dl=bm.verts.layers.deform.active; pl=bm.faces.layers.int['part']; cl=bm.faces.layers.int['col']
exec(seg("def cv(p):","vo = [["))
vo=[[cv(outer[i,j]) for j in range(NC)] for i in range(NR)]; vi=[[cv(inner[i,j]) for j in range(NC)] for i in range(NR)]; fs=[]
def quad(*v): f_=bm.faces.new(v[:4]); f_.smooth=True; f_[pl]=NAMES.index('Cape' if v[4]=='black' else 'CapeIn'); f_[cl]=CN.index(v[4]); fs.append(f_)
for i in range(NR-1):
    for j in range(NC-1): quad(vo[i][j],vo[i][j+1],vo[i+1][j+1],vo[i+1][j],'black'); quad(vi[i][j],vi[i+1][j],vi[i+1][j+1],vi[i][j+1],'liner')
    quad(vo[i][0],vo[i+1][0],vi[i+1][0],vi[i][0],'black'); quad(vo[i][-1],vi[i][-1],vi[i+1][-1],vo[i+1][-1],'black')
for j in range(NC-1): quad(vo[-1][j],vo[-1][j+1],vi[-1][j+1],vi[-1][j],'black'); quad(vo[0][j],vi[0][j],vi[0][j+1],vo[0][j+1],'black')
c0=fs[NC]; c0.normal_update()
if c0.normal.dot(c0.calc_center_median()-Vector((0,0,.60)))<0: bmesh.ops.reverse_faces(bm,faces=fs)
bmesh.ops.triangulate(bm,faces=fs); bm.to_mesh(me); bm.free(); me.update(); lo['parts']=NAMES; lo['cols']=CN; print('LOG tris',len(me.polygons),'bones',len(arm.data.bones))
bpy.ops.wm.save_as_mainfile(filepath=S+'/q/rigged.blend')
