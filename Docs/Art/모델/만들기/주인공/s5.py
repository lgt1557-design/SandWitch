import sys;sys.path.insert(0,'C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad')
from lib import *
bpy.ops.wm.open_mainfile(filepath=S+'s4.blend');o=bpy.data.objects['Hero'];L=Lap(o)
P=co(o);R=getattr_(o,'rest');C=getattr_(o,'col');part=getattr_(o,'part');f=getattr_(o,'neck');brow=getattr_(o,'brow');ear=getattr_(o,'ear')
def normals():
    o.data.update();n=np.empty(len(P)*3,np.float32);o.data.vertex_normals.foreach_get('vector',n);return n.reshape(-1,3).astype(float)
N=normals();x,y,z=P.T;ax=abs(x)
# ---- 손톱
nail=np.full(len(P),9.)
for sx in(1,-1):
    X=x*sx
    for yc in(-.024,.0185,.060,.100):
        s=(abs(y-yc)<.008)&(X>.74);tip=X[s].max()
        u=(X-(tip-.0118))/.0098;v=(y-yc)/.0112
        d=(abs(u)**2.6+abs(v)**2.6)**(1/2.6);s=(N[:,2]>.15)&(X>.74);nail[s]=np.minimum(nail[s],d[s])
    s=(X>.69)&(y<-.047);tip=X[s].max();zc=np.median(z[s&(X>tip-.02)]);print('@@thumb',sx,round(tip,3),round(zc,3),s.sum())
    u=(X-(tip-.0150))/.0105;v=(z-zc)/.0108
    d=(abs(u)**2.6+abs(v)**2.6)**(1/2.6);s=(N[:,1]<-.25)&(X>.69)&(y<-.035);nail[s]=np.minimum(nail[s],d[s])
dn=.0007*(1-ss(.75,1.0,nail))-.0011*np.exp(-((nail-1.08)/.13)**2)
P+=N*dn[:,None];setco(o,P);N=normals()
ear0=ear.copy();ear=ear*(z<1.566)*(ax>.098)
# 앞에서 보이는 점(원래 머리 기준)
with bpy.data.libraries.load(S+'s2.blend') as (a_,b_): b_.objects=['Head']
H=bpy.data.objects['Head'];T=bvh(H)
s=(part>.5)&(R[:,1]<-.07)&(R[:,2]>1.42)&(R[:,2]<1.62)&(abs(R[:,0])<.115);vis=np.zeros(len(P))
for i in np.where(s)[0]:
    q=T.ray_cast(Vector((R[i,0]+.0012,-1,R[i,2])),Vector((0,1,0)))[0]
    if q and abs(q.y-R[i,1])<.0016: vis[i]=1
bpy.data.objects.remove(H)
POLY=[(190,360),(215,345),(300,318),(500,248),(800,150),(865,132),(905,145),(955,215),(978,290),(975,335),(930,335),(800,352),(600,415),(400,480),(270,518),(235,515),(200,455)]
POLY=[(a*1e-4-.0012,1.595-b*1e-4) for a,b in POLY]
def inside(px,pz,poly):
    r=np.zeros(len(px),bool);j=len(poly)-1
    for i in range(len(poly)):
        (xi,zi),(xj,zj)=poly[i],poly[j];c_=((zi>pz)!=(zj>pz))&(px<(xj-xi)*(pz-zi)/(zj-zi+1e-12)+xi);r^=c_;j=i
    return r
from mathutils.kdtree import KDTree
HI=np.where(part>.5)[0];kd=KDTree(len(HI))
for j,i in enumerate(HI): kd.insert(P[i],j)
kd.balance();MIR=np.arange(len(P))
for i in HI: MIR[i]=HI[kd.find((-.0024-P[i,0],P[i,1],P[i,2]))[1]]
print('@@거울 오차',np.percentile(np.linalg.norm(P[MIR[HI]]*[-1,1,1]-[.0024,0,0]-P[HI],axis=1),[50,99]))
TC=bvh(o);cand=np.where(inside(abs(R[:,0]),R[:,2],POLY)&(R[:,1]<-.07)&(part>.5))[0];front=np.zeros(len(P))
for i in cand:
    q=TC.ray_cast(Vector((P[i,0],-1,P[i,2])),Vector((0,1,0)))[0]
    if q and q.y>P[i,1]-.0012: front[i]=1
brow=front
brow=np.maximum(brow,brow[MIR])
for _ in range(3): brow=np.maximum(brow,(L.avg(brow)>0)*1.)
for _ in range(2): brow=np.minimum(brow,(L.avg(brow)>.999)*1.)
I=np.where(brow>0)[0];M=np.full(len(P),-1);M[I]=np.arange(len(I));e=(M[L.a]>=0)&(M[L.b]>=0);a1,b1=M[L.a[e]],M[L.b[e]];lab=np.arange(len(I))
while True:
    n2=lab.copy();np.minimum.at(n2,a1,lab[b1]);n2=n2[n2]
    if (n2==lab).all(): break
    lab=n2
cn=np.bincount(lab,minlength=len(I));brow[I[cn[lab]<cn.max()*.3]]=0;print('@@brow',sorted(cn[cn>0])[::-1][:6])
brow=L.smooth(brow,8)
setattr_(o,'vis',L.smooth(vis,2))
# ---- 구역
mx=C.max(1);mn=C.min(1);sat=(mx-mn)/np.maximum(mx,1e-3);lum=C@[.3,.59,.11]
zb=(part<.5)&(ax<.36)
shirt=((sat<.28)&(lum>.45)&zb&(z>.85)).astype(float);pants=((lum<.33)&(sat<.45)&zb&(z>.45)&(z<1.0)).astype(float)
act=zb*1.
shirt=L.smooth(shirt,70,w=act);shirt=L.smooth((shirt>.5)*1.,45,w=act)
pants=L.smooth(pants,70,w=act);pants=L.smooth((pants>.5)*1.,45,w=act)
col_=zb&(z>1.18)&(ax<.15);shirt=L.smooth(shirt,400,w=col_*1.);shirt=L.smooth((shirt>.5)*1.,45,w=act)
gap=zb&(z>.80)&(z<.95);mid=np.median(z[gap&(shirt>.45)&(shirt<.55)]);print('@@허리',mid)
hd=part>.5
hair=np.maximum(1-ss(.26,.50,lum),(1-ss(.52,.66,sat))*(y>-.075))*hd*(1-ear0)*((z>1.600)|((y>-.10)&(z>1.45)));hair[(y<-.06)&(z<1.595)&(ax<.095)]=0
hair=L.smooth(hair,40,w=hd*1.);hair=.5*(hair+hair[MIR]);hair=L.smooth(hair,10,w=hd*1.);hair=ss(.36,.62,hair)
I=np.where(hair>.15)[0];M=np.full(len(P),-1);M[I]=np.arange(len(I));e=(M[L.a]>=0)&(M[L.b]>=0);a1,b1=M[L.a[e]],M[L.b[e]];lab=np.arange(len(I))
while True:
    n2=lab.copy();np.minimum.at(n2,a1,lab[b1]);n2=n2[n2]
    if (n2==lab).all(): break
    lab=n2
cn=np.bincount(lab,minlength=len(I));print('@@머리털 조각',sorted(cn[cn>0])[::-1][:6]);hair[I[cn[lab]<cn.max()*.05]]=0
# ---- 피부: 빛 걷어 내기
hx=C[:,0]>C[:,1]; ok=(sat>.38)&(lum>.30)&hx&(C[:,1]>C[:,2])
bad=(~ok)|(shirt>.02)|(pants>.02)|(hair>.06)|(brow>.02)
bad|=hd&(y<-.05)&(((ax-.053)/.036)**2+((R[:,2]-1.540)/.020)**2<1)
bad|=hd&(y<-.08)&(abs(R[:,0]-.063)<.009)&(R[:,2]>1.545)&(R[:,2]<1.615)
bad|=hd&(y<-.08)&(ax<.05)&(abs(R[:,2]-1.445)<.012)
bad|=hd&(y<-.1)&(ax<.045)&(abs(R[:,2]-1.480)<.008)
B=bad.astype(float)
for _ in range(4): B=np.maximum(B,(L.avg(B)>0)*1.)
bad=B>0
lg=np.log(np.clip(C,.02,1));res=np.zeros_like(lg)
nx,ny,nz=N.T;A=np.stack([np.ones(len(P)),nx,ny,nz,nx*nx,ny*ny,nx*ny,nx*nz,ny*nz],1)
for g in(hd,~hd):
    s=g&~bad;k=np.linalg.lstsq(A[s],lg[s],rcond=None)[0];res[g]=lg[g]-A[g]@k
res[bad]=0
v=(~bad).astype(float)
num=res*v[:,None];den=v.copy()
for nit in(90,):
    num=L.smooth(num,nit);den=L.smooth(den,nit)
r=num/np.maximum(den,.02)[:,None];r*=ss(.0,.25,den)[:,None]
lm=r.mean(1,keepdims=True);r=(r-lm)*.75+lm*.22;r=np.clip(r,-.22,.22)
amp=np.where(hd,.85*ss(.02,.075,f),.35*ss(.0,.06,-f));r*=amp[:,None]
base=np.array([.895,.635,.435])
setattr_(o,'rest',L.smooth(R,4))
skin=np.clip(base*np.exp(r),0,1)
setattr_(o,'skin',skin);setattr_(o,'m1',np.stack([hair,brow,np.minimum(nail,3)/3],1));setattr_(o,'m2',np.stack([shirt,pants,hd*1.],1))
print('@@skin',skin[hd].mean(0),skin[~hd].mean(0))
bpy.ops.wm.save_as_mainfile(filepath=S+'s5.blend')
# 빠른 확인용 색
c=skin*(1-hair[:,None]*.9)+np.array([.13,.12,.12])*hair[:,None]*.9
for m_,k in((brow,(.1,.09,.09)),(shirt,(.88,.85,.80)),(pants,(.27,.28,.31))):
    q=ss(.4,.6,m_)[:,None];c=c*(1-q)+np.array(k)*q
q=(1-ss(.95,1.02,nail))[:,None];c=c*(1-q)+np.array((.96,.78,.64))*q
a=o.data.color_attributes.new('v','BYTE_COLOR','POINT');a.data.foreach_set('color_srgb',np.c_[c,np.ones(len(c))].astype(np.float32).ravel());o.data.color_attributes.active_color=a
shot=studio();sh=bpy.context.scene.display.shading;sh.color_type='VERTEX';bpy.context.scene.view_settings.view_transform='Standard'
shot('g0.png',(0,0,1.5),(0,-1,0),.45);shot('g1.png',(0,0,1.5),(.7,-1,.1),.45);shot('g2.png',(0,0,1.5),(1,0,0),.5);shot('g3.png',(0,0,1.45),(-.6,1,.2),.6)
shot('g4.png',(0,0,.875),(0,-1,0),1.8);shot('g5.png',(.77,.02,1.26),(0,-.6,1),.22)
