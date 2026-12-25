# 빛 받는 방향(법선)을 부위마다 단순하게 바꾸고 얼굴 그림 자리(UV)를 넣는다. 외곽선용 원래 방향은 따로 남긴다 → q/fin.blend
import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
o=bpy.data.objects['Char_Witch']; me=o.data
# 무릎 위 치마의 자잘한 접힘을 편다 (외곽선이 얼룩처럼 뭉치는 것을 막는다)
_n=len(me.vertices); _P=np.array([v.co[:] for v in me.vertices]); _F=np.array([p.vertices[:] for p in me.polygons]); _k=np.empty(len(_F),np.int32); me.attributes['part'].data.foreach_get('value',_k); _T=_F[_k==list(o['parts']).index('Skirt')]
_e=np.sort(np.concatenate([_T[:,[0,1]],_T[:,[1,2]],_T[:,[2,0]]]),1); _e,_c=np.unique(_e,axis=0,return_counts=True); _m=np.zeros(_n,bool); _m[_T]=True; _m[_e[_c==1]]=False; _d=np.maximum(np.bincount(_e.ravel(),minlength=_n),1)[:,None]
for _ in range(40): _s=np.zeros_like(_P); np.add.at(_s,_e[:,0],_P[_e[:,1]]); np.add.at(_s,_e[:,1],_P[_e[:,0]]); _P=np.where(_m[:,None],.5*_P+.5*_s/_d,_P)
me.vertices.foreach_set('co',_P.astype(np.float32).ravel()); me.update()
N=list(o['parts']); n=len(me.vertices); P=np.array([v.co[:] for v in me.vertices]); F=np.array([p.vertices[:] for p in me.polygons]); pid=np.empty(len(F),np.int32); me.attributes['part'].data.foreach_get('value',pid); vp=np.zeros(n,int); vp[F]=pid[:,None]; E=np.array([e.vertices[:] for e in me.edges])
CN=np.array([l.vector[:] for l in me.corner_normals]); V0=np.array([v.normal[:] for v in me.vertices]); isp=lambda *a:np.isin(vp,[N.index(q) for q in a]); LV=F.ravel()
def avg(a,it,m):
    for _ in range(it): b=a.copy(); np.add.at(b,E[:,0],a[E[:,1]]); np.add.at(b,E[:,1],a[E[:,0]]); a=np.where(m[:,None],nz(b),a)
    return a
SM=V0.copy()
for it,q in ((30,('Hair','Lock')),(12,('Torso','SleeveL','SleeveR','Skirt','Cape','CapeIn','Crown')),(5,('HandL','HandR')),(4,('BrimTop',))): SM=avg(SM,it,isp(*q))
m=isp('Hair','Lock'); SM[m]=nz(SM[m]+.55*nz((P[m]-[0,.0,.76])/np.array([.09,.09,.11])**2))      # 머리 전체를 큰 덩어리로 보이게 둥근 방향을 섞는다
m=isp('Face'); SM[m]=nz((P[m]-[0,.005,.803])/np.array([.085,.10,.155])**2)
m=isp('EarL','EarR'); SM[m]=nz(SM[m]*.35+np.array([0,-1,.45])); m=isp('Neck'); SM[m]=np.where((P[m,2]>.7083)[:,None],[0,.2,-1],nz(SM[m]+[0,-.2,.3]))
m=isp('Torso'); SM[m]=nz(SM[m]*.15+np.array([.1,-.6,.8]))   # 검은 옷 겨드랑이의 각진 그늘을 없앤다
keep=~isp('Hair','Lock','Torso','SleeveL','SleeveR','Skirt','Cape','CapeIn','Crown','HandL','HandR','BrimTop','Face','EarL','EarR','Neck')
L=np.where(keep[LV][:,None],CN,nz(SM)[LV]); 
if 'smooth_n' not in me.attributes: me.attributes.new('smooth_n','FLOAT_VECTOR','POINT').data.foreach_set('vector',V0.astype(np.float32).ravel())
me.normals_split_custom_set([tuple(v) for v in L.tolist()])
uv=me.uv_layers.new(name='UV'); U=.000434; a=np.stack([(P[LV,0]/U*7+1071)/2142,1-((-(P[LV,2]-.8023)/U+440-350)*7+210)/2142],-1); a[pid.repeat(3)!=0]=.02; uv.data.foreach_set('uv',np.clip(a,.004,.996).astype(np.float32).ravel()); print('LOG fin',len(F),dict(zip(N,np.bincount(pid).tolist())))
bpy.ops.wm.save_as_mainfile(filepath=S+'/q/fin.blend')
