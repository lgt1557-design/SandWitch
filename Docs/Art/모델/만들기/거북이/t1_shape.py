# 거북이 하이폴리 다듬기: 배판 턱받이를 펴고, 몸을 통통하게, 머리와 등딱지는 매끈하게 새로 얹는다
# blender -b --factory-startup -P t1_shape.py -- 하이폴리.glb 결과.blend
import bpy, sys, os, math, numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from warp import warp, step; from common import *
src,out=sys.argv[sys.argv.index('--')+1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src)
o=[x for x in bpy.data.objects if x.type=='MESH'][0]; bpy.context.view_layer.objects.active=o; o.select_set(True)
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(); o.data.materials.clear(); o.name='Turtle'
P=co(o.data); P[:,2]-=P[:,2].min(); put(o.data,P); remesh(o,.0028)
# 1. 배판의 칸과 턱받이를 편다 (칸은 색칠할 때 선으로 그린다)
P=co(o.data); x,y,z=P.T
relax(o.data,(y<-.055)&(z>.215)&(z<.655)&(abs(x)<.165),1500)
# 2. 비율
P=co(o.data); hd=step(.655,.70,P[:,2]); c=np.array([0,HEAD['y'],HEAD['z']-.05]); P=warp(P); P+=(c+(P-c)*.5-P)*hd[:,None]; put(o.data,P)   # 옛 머리는 새 머리 안으로 숨긴다
P=co(o.data); x,y,z=P.T; old=(z<.78)&(((z>.27)&(z<.525)&(y>-.035))|((y>.012)&(z>.20)&(abs(x)>.10))|((y>.018)&(z>.13)))     # 옛 등딱지는 몸 안으로 눌러 넣는다
P[old,0]=np.clip(x[old],-.145,.145); P[old,1]=np.minimum(y[old],.07); P[old,2]=np.clip(z[old],.2,.60); put(o.data,P)
# 3. 등딱지를 새로 덮는다: 볼록한 돔과 둥근 테두리
c=SHELL
bpy.ops.mesh.primitive_uv_sphere_add(segments=160,ring_count=80,radius=1); d=bpy.context.object; q=co(d.data); b=q[:,1]
q=np.stack([q[:,0]*c['rx'],c['y']+np.where(b>0,c['depth']*np.maximum(b,0)**.9,.035*b),c['z']+q[:,2]*c['rz']],1); put(d.data,q)
bpy.ops.mesh.primitive_torus_add(major_segments=200,minor_segments=24,major_radius=1,minor_radius=.1); r=bpy.context.object; q=co(r.data); t=np.arctan2(q[:,1],q[:,0]); u=np.hypot(q[:,0],q[:,1])-1
put(r.data,np.stack([np.cos(t)*(c['rx']+u*10*c['rim']),c['y']+q[:,2]*10*c['rim']*.8,c['z']+np.sin(t)*(c['rz']+u*10*c['rim'])],1))
bpy.ops.mesh.primitive_uv_sphere_add(segments=160,ring_count=80,radius=1); e=bpy.context.object; q=co(e.data); h=HEAD
q/=(np.abs(q)**2.25).sum(1)[:,None]**(1/2.25)      # 공보다 살짝 네모난 달걀
low=np.exp(-((q[:,2]+.42)/.38)**2); q[:,1]-=.09*low*step(.2,.9,-q[:,1])*np.exp(-(q[:,0]/.6)**2); q[:,0]*=1+.03*low-.05*step(.3,1,q[:,2])   # 볼과 주둥이
put(e.data,q*[h['rx'],h['ry'],h['rz']]+[0,h['y'],h['z']])
bpy.ops.mesh.primitive_uv_sphere_add(segments=160,ring_count=80,radius=1); f=bpy.context.object; q=co(f.data); q/=(np.abs(q)**2.3).sum(1)[:,None]**(1/2.3)
q*=[.178,.118,.225]; q[:,0]*=1-.16*step(.02,.2,q[:,2]); put(f.data,q+[0,-.047,.39])      # 둥근 몸통
bpy.ops.mesh.primitive_uv_sphere_add(segments=96,ring_count=48,radius=1); n=bpy.context.object; put(n.data,co(n.data)*[.135,.075,.062]+[0,-.005,.607])      # 목 뒤와 등딱지 사이 틈
for s in(o,d,r,e,f,n): s.select_set(True)
bpy.context.view_layer.objects.active=o; bpy.ops.object.join(); remesh(o,.0026)
# 4. 이은 자리와 접힌 자리를 부드럽게
P=co(o.data); x,y,z=P.T; a=abs(x)
relax(o.data,(y<.02)&(z>.10)&(z<.66)&(a<.20),140)
relax(o.data,(y<.02)&(z>.49)&(z<.68)&(a>.12)&(a<.25),120)
relax(o.data,(z>.035)&(z<.27)&(y<.03),90); relax(o.data,(z>.57)&(z<.68)&(a<.16)&(y>.0),40); relax(o.data,(z>.60)&(z<.70)&(a<.17)&(y<.03),60); relax(o.data,(a>.12)&(a<.32)&(z>.50)&(z<.68)&(y<.02),60)
relax(o.data,np.ones(len(P),bool),3)
P=co(o.data); P[:,2]-=P[:,2].min(); put(o.data,P); print('verts',len(P),'size',np.ptp(P,axis=0))
o.data.shade_smooth(); bpy.ops.wm.save_as_mainfile(filepath=out)
