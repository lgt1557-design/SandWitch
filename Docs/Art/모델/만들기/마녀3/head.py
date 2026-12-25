import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
d=np.load('q/hi.npz'); Q,T,R,N,E=d['Q'],d['T'],d['R'],d['N'],d['E']; x,y,z=Q.T; dist=np.load('q/dist.npy'); G=np.load('q/face_G.npy'); NB,NA=G.shape; C=np.array([0,-.030,.795])
def base(a,e): D=np.stack([np.cos(e)*np.sin(a),-np.cos(e)*np.cos(a),np.sin(e)],-1); return D,1/np.linalg.norm(D/np.array([.056,.062,.072]),axis=-1)
def samp(a,e):
    fa=(a+PI)/(2*PI)*NA-.5; fe=np.clip((e+PI/2)/PI*NB-.5,0,NB-1.001); i=np.floor(fa).astype(int); j=fe.astype(int); s=fa-i; t=fe-j; g_=lambda j,i:G[j,i%NA]
    return (g_(j,i)*(1-s)+g_(j,i+1)*s)*(1-t)+(g_(j+1,i)*(1-s)+g_(j+1,i+1)*s)*t+base(a,e)[1]
def sph(p): v=p-C; r=np.linalg.norm(v,axis=-1); return np.arctan2(v[...,0],-v[...,1]),np.arcsin(np.clip(v[...,2]/r,-1,1)),r
def save(o): 
    me=o.data; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); np.savez(f'q/parts/{o.name}.npz',V=np.array([v.co[:] for v in me.vertices]),F=np.array([p.vertices[:] for p in me.polygons]),col=me.materials[0].name[2:]); print('LOG part',o.name,len(me.polygons))
def ring(a,s):                                   # 둥글게 도는 값 다듬기
    n=len(a); k=np.exp(-.5*(np.minimum(np.arange(n),n-np.arange(n))/s)**2); return np.real(np.fft.ifft(np.fft.fft(a,axis=0)*np.fft.fft(k/k.sum()).reshape(-1,*[1]*(a.ndim-1)),axis=0))
bpy.ops.wm.read_factory_settings(use_empty=True)
