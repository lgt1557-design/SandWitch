# 얼굴 면(s2에서 맞춘 것)에 턱선을 넣어 얼굴 메쉬를 만든다
exec(open('q/head.py',encoding='utf8').read())
A2,E2=np.meshgrid((np.arange(NA)+.5)/NA*2*PI-PI,(np.arange(NB)+.5)/NB*PI-PI/2)
S_=G.copy()
for _ in range(400): p=np.pad(S_,((1,1),(0,0)),mode='edge'); S_=.25*(p[:-2]+p[2:]+np.roll(S_,1,1)+np.roll(S_,-1,1))
wt=ss((np.abs(A2)-1.15)/.5)*1.; wt=np.maximum(wt,ss((-.62-E2)/.25)*ss((np.abs(A2)-.7)/.5)); G=G*(1-wt)+S_*wt; globals().update(G=G)
# 얼굴 메쉬: 앞쪽은 촘촘, 뒤는 성글게
u=np.linspace(-1,1,97); az=PI*(.62*u+.38*u**3); el=np.r_[np.linspace(-PI/2+.05,-.9,20)[:-1],np.linspace(-.9,.75,64),np.linspace(.75,PI/2-.05,8)[1:]]
AA,EE=np.meshgrid(az[:-1],el); FV=C+base(AA,EE)[0]*samp(AA,EE)[...,None]; n=FV.shape[1]; 

# 앞에서 본 윤곽(턱선)이 면의 줄 하나가 되도록 다시 짠다: 각도 φ × 앞(θ=0)에서 윤곽(90도)을 지나 뒤(180도)까지
W0=FV.reshape(-1,3); bv=BVHTree.FromPolygons([tuple(v) for v in W0],[tuple(f) for f in grid(len(el),n,True)]); np.save('q/jaw_cur.npy',np.array(jaw_cur(FV)))
NP,NT=88,41; ph=(np.arange(NP)+.0)/NP*2*PI; TH=np.linspace(.12,PI-.12,NT)      # φ: 0=오른쪽 옆, 90도=턱
gs=lambda a,k:np.real(np.fft.ifft(np.fft.fft(a,axis=0)*np.exp(-.5*(np.fft.fftfreq(len(a))*2*PI*k)**2).reshape(-1,*[1]*(a.ndim-1)),axis=0))
aw=np.arctan2(JC-W0[:,2],W0[:,0]); rw=np.hypot(W0[:,0],W0[:,2]-JC); da=lambda a,b:abs((a-b+PI)%(2*PI)-PI); R0=gs(np.array([rw[da(aw,p)<.05].max() for p in ph]),1.5)
a=np.degrees(np.arctan2(np.sin(ph),abs(np.cos(ph)))); t=np.linspace(0,1,600); u_=np.linspace(0,1,len(JZ)); tx,tz=np.interp(t,u_,JX),np.interp(t,u_,JZ); ta=np.degrees(np.arctan2(JC-tz,tx)); i_=np.argsort(ta); g=np.arange(-20,201,.5); w=np.interp(np.where(g>90,180-g,np.maximum(g,0)),ta[i_],np.hypot(tx,JC-tz)[i_]); kn=np.exp(-.5*(np.arange(-12,13)/5.)**2); w=np.convolve(np.pad(w,12,mode='edge'),kn/kn.sum(),'valid')
RT=np.where(a>0,R0*(1-ss((a-2)/20))+np.interp(a,g,w)*ss((a-2)/20),R0); RT=gs(RT,.6)
Y=np.full((NP,NT),np.nan)
for i in range(NP):
    for j in range(NT):
        th=TH[j]; r=min(math.sin(th),.97)*R0[i]; b=th>PI/2; h=bv.ray_cast(Vector((r*math.cos(ph[i]),.4 if b else -.4,JC-r*math.sin(ph[i]))),(0,-1 if b else 1,0),.8)
        if h[0] and abs(th-PI/2)>.24: Y[i,j]=h[0].y
for i in range(NP): k=~np.isnan(Y[i]); Y[i]=np.interp(TH,TH[k],Y[i][k])
Y=gs(Y,.9)
low=ss((a-8)/22)[:,None]
# 턱선(윤곽)이 놓이는 깊이: 턱 끝이 가장 앞, 귀 쪽으로 갈수록 뒤. 목보다 앞에 있어야 테두리 선이 보인다
yr=np.interp(a,[0,10,25,45,65,90],[-.038,-.042,-.049,-.059,-.069,-.076])[:,None]; q=TH[None]; fr=np.minimum(Y,yr); kf=ss((q-.95)/.62); YL=np.where(q<=PI/2,fr*(1-kf)+yr*kf,yr+(.030-yr)*np.clip((q-PI/2)/(PI/2),0,1)); Y=Y*(1-low)+YL*low
for _ in range(2): Y[:,1:-1]=.5*Y[:,1:-1]+.25*(Y[:,:-2]+Y[:,2:])
Y=Y*(1-low)+gs(Y,2.2)*low
rr_=np.sin(TH)[None]*RT[:,None]; FV=np.stack([rr_*np.cos(ph)[:,None],Y,JC-rr_*np.sin(ph)[:,None]],-1); 
# 얼굴 한가운데는 바늘처럼 모이는 면 대신 고른 격자로 채운다 (작은 면은 외곽선에 뒤집혀 점으로 보인다)
from mathutils.geometry import delaunay_2d_cdt
J0=8; V=FV.reshape(-1,3); ring_=FV[::2,J0]; sf=BVHTree.FromPolygons([tuple(v) for v in V],[(i*NT+j,i*NT+j+1,(i+1)%NP*NT+j+1,(i+1)%NP*NT+j) for i in range(NP) for j in range(NT-1)]+[tuple(i*NT for i in range(NP))])
pr=[(float(v[0]),float(v[2])) for v in ring_]; rad=np.hypot(ring_[:,0],ring_[:,2]-JC); angr=np.arctan2(JC-ring_[:,2],ring_[:,0])%(2*PI); od=np.argsort(angr); st=.0052; gp=[]
for gz in np.arange(-8,9):
    for gx in np.arange(-8,9)+(.5 if gz%2 else 0):
        X,Z_=gx*st,gz*st*.87; r=np.interp(math.atan2(-Z_,X)%(2*PI),angr[od],rad[od],period=2*PI)
        if math.hypot(X,Z_)<r-st*.6: gp.append((X,JC+Z_))
nr=len(pr); pts2=[Vector(q) for q in pr+gp]; co,_,fc,*_=delaunay_2d_cdt(pts2,[(k,(k+1)%nr) for k in range(nr)],[],1,1e-7); assert len(co)==len(pts2)
V=np.r_[V,[(q[0],sf.ray_cast(Vector((q[0],-.4,q[1])),(0,1,0),.8)[0].y,q[1]) for q in gp],[FV[:,-1].mean(0)]]; L=len(V); ix=lambda k:(k*2)*NT+J0 if k<nr else NP*NT+k-nr
F=[(i*NT+j,i*NT+j+1,(i+1)%NP*NT+j+1,(i+1)%NP*NT+j) for i in range(NP) for j in range(J0+1,NT-1)]+[(i*NT+NT-1,L-1,(i+1)%NP*NT+NT-1) for i in range(NP)]
for i in range(0,NP,2): a_,b_,c_=i*NT,(i+1)%NP*NT,(i+2)%NP*NT; F+=[(a_+J0,a_+J0+1,b_+J0+1),(a_+J0,b_+J0+1,c_+J0),(c_+J0,b_+J0+1,c_+J0+1)]
d0=F[0]; n0=np.cross(V[d0[1]]-V[d0[0]],V[d0[2]]-V[d0[0]])
F+=[tuple(ix(k) for k in f) for f in fc]
print('LOG rim',[(int(a[i]),round(float(RT[i]),4),round(float(Y[i,NT//2]),4)) for i in range(0,45,4)])
face=add('Face',V,F,'skin'); bm=bmesh.new(); bm.from_mesh(face.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS'); print('LOG 열린 모서리',sum(e.is_boundary for e in bm.edges)); bm.to_mesh(face.data); bm.free(); outward(face); print('LOG face',sum(len(p.vertices)-2 for p in face.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=S+'/q/head.blend')
