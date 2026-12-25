# 원본(구역 포함)을 최종 비율(얼굴 폭 좁힘, 머리 1.08배, +.497)로 옮겨 q/hi.npz 로
import bpy,numpy as np
d=np.load('hi/n1.npz'); P=d['P'].astype(float); w=np.load('hi/warp.npz'); x,y,z=P.T; s3=lambda t:(lambda t:t*t*(3-2*t))(np.clip(t,0,1))
q=P.copy(); q[:,0]=x*(1-(1-np.interp(z,w['g'],w['rg']))*(1-s3((y-.035)/.075))*(1-s3((abs(x)-.080)/.10))); t=s3((z-.195)/.05); t[(abs(x)>.2)&(z<.24)]=0; PV=np.array([0,0,.225]); q=q+(PV+(q-PV)*1.08-q)*t[:,None]; q[:,2]+=.497
me=bpy.data.objects['Char_Witch_High'].data; me.vertices.foreach_set('co',q.astype(np.float32).ravel()); me.update(); T=np.empty(len(me.polygons)*3,np.int32)
me.loops.foreach_get('vertex_index',T) if len(me.loops)==len(T) else print('LOG not tri'); T=T.reshape(-1,3); n=np.empty(len(q)*3,np.float32); me.vertices.foreach_get('normal',n); n=n.reshape(-1,3); R=np.load('hi/cls.npy').argmax(1)
np.savez('q/hi.npz',Q=q,N=n,T=T,R=R,E=d['E'],c=d['c'])
# 덩어리 수
lab=np.arange(len(q)); E=d['E']
while True:
    o=lab.copy(); np.minimum.at(lab,E[:,0],lab[E[:,1]]); np.minimum.at(lab,E[:,1],lab[E[:,0]]); lab=lab[lab]
    if (o==lab).all(): break
u,k=np.unique(lab,return_counts=True); print('LOG parts',len(u),np.sort(k)[::-1][:12])
for a in np.argsort(-k)[:8]: m=lab==u[a]; print('LOG ',k[a],q[m].min(0).round(3),q[m].max(0).round(3))
