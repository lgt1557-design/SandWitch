# 머리: 얼굴 면을 매끈하게 맞추고, 그보다 바깥에 있는 것만 머리카락으로 가른다
import sys,os; S=os.getcwd().replace('\\','/'); sys.path.insert(0,S+'/q')
from lib import *
bpy.ops.wm.read_factory_settings(use_empty=True)
d=np.load('q/hi.npz'); Q,T,R,N,E=d['Q'],d['T'],d['R'],d['N'],d['E']; x,y,z=Q.T
C=np.array([0,-.030,.795]); NA,NB=192,128      # 방위각(0=앞, x>0쪽 +), 위도(0=아래, NB=위)
AZ=(np.arange(NA)+.5)/NA*2*PI-PI; EL=(np.arange(NB)+.5)/NB*PI-PI/2
def sph(p): v=p-C; r=np.linalg.norm(v,axis=-1); return np.arctan2(v[...,0],-v[...,1]),np.arcsin(np.clip(v[...,2]/r,-1,1)),r
def base(a,e):  # 바탕 달걀
    D=np.stack([np.cos(e)*np.sin(a),-np.cos(e)*np.cos(a),np.sin(e)],-1); return D,1/np.linalg.norm(D/np.array([.056,.062,.072]),axis=-1)
A2,E2=np.meshgrid(AZ,EL); D2,B2=base(A2,E2)
sel=(R==2)&(z>.735)&(z<.875)&(abs(x)<.0575)&(y<np.interp(z,[.735,.765,.785,.80,.87],[-.02,-.01,-.042,-.052,-.055]))
sel&=((z<.812)|(y>-.1008+5.*x**2))&((z>.772)|(y<-.035)); a,e,r=sph(Q); W=np.zeros((NB,NA))
for it in range(5):
    m=sel.copy()
    if it: m&=abs(r-samp(a,e))<[0,.02,.012,.006,.004][it]
    ia=((a[m]+PI)/(2*PI)*NA).astype(int)%NA; ie=np.clip(((e[m]+PI/2)/PI*NB).astype(int),0,NB-1); w=np.zeros((NB,NA)); v=np.zeros((NB,NA)); q=r[m]-base(a[m],e[m])[1]
    if it<2:                                     # 안쪽(뒤)에 있는 것이 얼굴이다
        v[:]=9; np.minimum.at(v,(ie,ia),q); w=(v<9)*1.; v=np.where(v<9,v,0)
    else: np.add.at(w,(ie,ia),1); np.add.at(v,(ie,ia),q)
    w=w+w[:,::-1]; v=v+v[:,::-1]; k=w>0; g=np.where(k,v/np.maximum(w,1),0); G=g.copy(); lam=.35
    for _ in range(4000):
        p=np.pad(G,((1,1),(0,0)),mode='edge'); u=(p[:-2]+p[2:]+np.roll(G,1,1)+np.roll(G,-1,1))/4; G=np.where(k,lam*g+(1-lam)*u,u*.9995)
    for _ in range(6): p=np.pad(G,((1,1),(0,0)),mode='edge'); G=.5*G+.125*(p[:-2]+p[2:]+np.roll(G,1,1)+np.roll(G,-1,1))
    def samp(a,e,G=G):
        fa=(a+PI)/(2*PI)*NA-.5; fe=np.clip((e+PI/2)/PI*NB-.5,0,NB-1.001); i=np.floor(fa).astype(int); j=fe.astype(int); s=fa-i; t=fe-j; g_=lambda j,i:G[j,i%NA]
        return (g_(j,i)*(1-s)+g_(j,i+1)*s)*(1-t)+(g_(j+1,i)*(1-s)+g_(j+1,i+1)*s)*t+base(a,e)[1]
    print('LOG fit',it,int(m.sum()),np.percentile(abs(r-samp(a,e))[m],[50,90,99]).round(5))
np.save('q/face_G.npy',G)

S_=G.copy()
for _ in range(400): p=np.pad(S_,((1,1),(0,0)),mode='edge'); S_=.25*(p[:-2]+p[2:]+np.roll(S_,1,1)+np.roll(S_,-1,1))
wt=ss((np.abs(A2)-1.15)/.5)*1.; wt=np.maximum(wt,ss((-.62-E2)/.25)*ss((np.abs(A2)-.7)/.5)); G=G*(1-wt)+S_*wt; samp.__defaults__=(G,)
# 얼굴 메쉬: 앞쪽은 촘촘, 뒤는 성글게
u=np.linspace(-1,1,57); az=PI*(.62*u+.38*u**3); el=np.r_[np.linspace(-PI/2+.05,-.9,7)[:-1],np.linspace(-.9,.75,30),np.linspace(.75,PI/2-.05,8)[1:]]
AA,EE=np.meshgrid(az[:-1],el); FV=C+base(AA,EE)[0]*samp(AA,EE)[...,None]; n=FV.shape[1]; lz=.7338+.10*np.clip(FV[...,1]+.045,0,1)+.12*np.clip(-.074-FV[...,1],0,1)*0; FV[...,2]=np.where(FV[...,1]>-.074,np.logaddexp(FV[...,2]*900,lz*900)/900,FV[...,2]); V=FV.reshape(-1,3); F=grid(len(el),n,True); V=np.r_[V,[FV[0].mean(0)],[FV[-1].mean(0)]]; L=len(V)
F+=[(i,L-2,(i+1)%n) for i in range(n)]+[((len(el)-1)*n+i,(len(el)-1)*n+(i+1)%n,L-1) for i in range(n)]
face=outward(add('Face',V,F,'skin'))
# 머리카락 = 얼굴 면보다 바깥
dist=r-samp(a,e); np.save('q/dist.npy',dist)
print('LOG widths',[(h,round(float(abs(FV[...,0][abs(FV[...,2]-h)<.004]).max()),4)) for h in (.74,.75,.76,.77,.78,.80,.82)])
bpy.ops.wm.save_as_mainfile(filepath=S+'/q/head.blend')
hi=add('Hi',Q[(abs(Q[:,2]-.79)<.1)] if 0 else Q,T,'hair'); hi.data.polygons.foreach_set('use_smooth',[True]*len(T))
hi.hide_render=True; vs=[((0,0,.80),.2,(0,-1,.1)),((0,0,.80),.2,(1,-.6,.1))]
shots(S+'/q/f',vs+[((0,0,.80),.2,(0,-1,-.6)),((0,0,.80),.2,(1,0,0))])
