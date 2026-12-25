exec(open('q/head.py',encoding='utf8').read())
# 모자: 챙과 띠는 새로, 뾰족한 몸통은 원본
hv=np.isin(R,(0,3,5))&(z>.80)&(z<.95); NT=96; TH=np.arange(NT)/NT*2*PI; cy=float((y[hv].max()+y[hv].min())/2); O=np.array([0,cy]); th=np.arctan2(x,-(y-cy))%(2*PI); rad=np.hypot(x,y-cy); print('LOG cy',cy)
bvh=BVHTree.FromPolygons([tuple(v) for v in Q],[tuple(map(int,t)) for t in T[hv[T].all(1)]])
RM=np.zeros(NT); RZ=np.zeros(NT); idx=np.nonzero(hv&(rad>.09))[0]
for i,t in enumerate(TH):
    k=idx[abs((th[idx]-t+PI)%(2*PI)-PI)<.03]; j=k[np.argsort(-rad[k])[:6]]; RM[i]=rad[j].mean(); RZ[i]=z[j].mean()
RM=ring(RM,1.5); RZ=ring(RZ,1.5); u=np.stack([np.sin(TH),-np.cos(TH)],-1); band=(R==3)&(rad>.05)&(rad<.115)&(z>.85); nr=N[:,0]*np.sin(th)-N[:,1]*np.cos(th); band&=nr>.35; hi_=np.zeros(NT); lo_=np.zeros(NT); br=np.zeros(NT); ib=np.nonzero(band)[0]
for i,t in enumerate(TH): k=ib[abs((th[ib]-t+PI)%(2*PI)-PI)<.06]; hi_[i],lo_[i]=np.percentile(z[k],[97,3]); br[i]=np.median(rad[k])
hi_=ring(hi_,6); lo_=ring(lo_,6); br=ring(br,3); print('LOG band',lo_[[0,24,48,72]].round(4),hi_[[0,24,48,72]].round(4),br[[0,24,48,72]].round(4),'rim',RM[[0,24,48,72]].round(3),RZ[[0,24,48,72]].round(3))
S_=np.linspace(0,1,6); NR=len(S_); top=np.zeros((NR,NT)); bot=np.zeros((NR,NT)); rr=np.zeros((NR,NT)); rb=np.zeros((NR,NT))
for i,s in enumerate(S_):
    for j in range(NT):
        a=br[j]-.016; b=RM[j]-.0045; r1=a+(b-a)*s; rr[i,j]=r1; p=Vector((u[j,0]*r1,cy+u[j,1]*r1,0)); zc=RZ[j]+ (lo_[j]-RZ[j])*(1-s)**1.0
        h=bvh.ray_cast(p+Vector((0,0,zc+.02)),(0,0,-1),.05); top[i,j]=h[0].z if h[0] else np.nan; a2=.050; r2=a2+(b-a2)*s; rb[i,j]=r2; p=Vector((u[j,0]*r2,cy+u[j,1]*r2,0)); zb=lo_[j]+(RZ[j]-lo_[j])*(r2-br[j])/(RM[j]-br[j]); h=bvh.ray_cast(p+Vector((0,0,zb-.03)),(0,0,1),.05); bot[i,j]=h[0].z if h[0] and h[1].z<0 else np.nan
print('LOG nan',np.isnan(top).sum(1),np.isnan(bot).sum(1))
top[0]=np.nan; top[:, (TH<.30)|(TH>2*PI-.30)]=np.where(np.arange(NR)[:,None]<8,np.nan,top[:, (TH<.30)|(TH>2*PI-.30)])
def fill(A,down):
    for i in (range(NR) if not down else range(NR-1,-1,-1)):
        n_=np.isnan(A[i]); 
        if n_.any() and not n_.all(): A[i,n_]=np.interp(TH[n_],TH[~n_],A[i,~n_],period=2*PI)
    return A
top=fill(top,1); bot=fill(bot,1); top[0]=np.minimum(top[1]+(top[1]-top[2])*.6,lo_+.004)
for i in range(NR-1,-1,-1):
    if np.isnan(bot[i]).all(): bot[i]=2*bot[i+1]-bot[i+2]
top=ring(top.T,1.5).T; bot=ring(bot.T,1.5).T; bot=np.minimum(bot,np.array([np.interp(rb[:,j],rr[:,j],top[:,j]) for j in range(NT)]).T-.0035)
XY=lambda r:np.stack([u[None,:,0]*r,cy+u[None,:,1]*r],-1)
rim=[(RM-.0015,(top[-1]+RZ)/2+.0004),(RM,RZ),(RM-.0015,(bot[-1]+RZ)/2-.0004),(RM-.0045,bot[-1])]
Rr=np.r_[rr,[a for a,_ in rim]]; Zz=np.r_[top,[b for _,b in rim]]; V=np.c_[XY(Rr).reshape(-1,2),Zz.reshape(-1,1)]; o=add('BrimTop',V,grid(len(Rr),NT,True,True),'black'); save(o)
RB=rb[::-1]; ZB=bot[::-1]; V=np.c_[XY(RB).reshape(-1,2),ZB.reshape(-1,1)]; save(add('BrimUnder',V,grid(NR,NT,True,True),'liner'))
# 띠
prof=[(0,-.004),(.0,.0),(.0026,.0004),(.0032,.0022)]; H=hi_-lo_; rows=[]
rat=lambda zz:np.array([ (lambda h:(.3-h[3]) if h[0] else br[j])(bvh.ray_cast(Vector((u[j,0]*.3,cy+u[j,1]*.3,zz[j])),(-u[j,0],-u[j,1],0),.29)) for j in range(NT)])
r0=ring(np.minimum(rat(lo_+H*.25),br+.012),3); r1=ring(np.minimum(rat(hi_-H*.12),br+.004),3)
for t,ex in ((-.02,0),(.005,.0026),(.06,.0034),(.35,.0034),(.65,.0034),(.94,.0034),(1.0,.0026),(1.03,-.004),(.9,-.012)): rows.append((r0+(r1-r0)*(t-.25)/.63+ex,lo_+H*t))
Rr=np.array([a for a,_ in rows]); Zz=np.array([b for _,b in rows]); V=np.c_[XY(Rr).reshape(-1,2),Zz.reshape(-1,1)]; save(add('Band',V,grid(len(rows),NT,True),'red'))
# 몸통
mid=np.interp(th,np.r_[TH,2*PI],np.r_[lo_+H*.5,(lo_+H*.5)[0]]); ok=(z>mid+H.max()*.5-.004+0*mid)&(R!=5)&(rad<.125)&(z>.86); c=Q[T].mean(1); f=ok[T].all(1); o=add('Crown',Q,T[f],'black'); bm=bmesh.new(); bm.from_mesh(o.data); left=set(bm.verts); cs=[]
while left:
    st=[left.pop()]; q=[]
    while st:
        v=st.pop(); q.append(v)
        for e in v.link_edges:
            w=e.other_vert(v)
            if w in left: left.discard(w); st.append(w)
    cs.append(q)
cs.sort(key=len); bmesh.ops.delete(bm,geom=[v for q in cs[:-1] for v in q],context='VERTS'); print('LOG crown',len(cs),len(bm.verts))
for v in bm.verts:                               # 띠 안쪽은 조금 들여서 띠를 뚫지 않게
    t=math.atan2(v.co.x,-(v.co.y-cy))%(2*PI); h=float(np.interp(t,np.r_[TH,2*PI],np.r_[hi_,hi_[0]]))
for _ in range(4): bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if not v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)

r=bmesh.ops.extrude_edge_only(bm,edges=[e for e in bm.edges if e.is_boundary])
for v in [g for g in r['geom'] if isinstance(g,bmesh.types.BMVert)]: v.co.z-=.010
bm.to_mesh(o.data); bm.free(); bpy.context.view_layer.objects.active=o; m=o.modifiers.new('d','DECIMATE'); m.ratio=4200/len(o.data.polygons); bpy.ops.object.modifier_apply(modifier='d'); save(o)
# 버클: 띠 앞에 붙인다
zc=float(lo_[0]+H[0]*.62); yc=float(cy-(r0[0]+(r1[0]-r0[0])*.43)-.0062); n1,n2=48,14; a=np.arange(n1)/n1*2*PI; b=np.arange(n2)/n2*2*PI; tilt=math.atan2(float(r0[0]-r1[0]),float(H[0]*.63)); V=[]
for i in a:
    for k in b: r_=.0163+.0030*math.cos(k); p=(r_*math.cos(i),r_*math.sin(i)); V.append((-.0015+p[0],yc-.0030*math.sin(k)+p[1]*math.sin(tilt),zc+p[1]*math.cos(tilt)))
F=[(i*n2+j,((i+1)%n1)*n2+j,((i+1)%n1)*n2+(j+1)%n2,i*n2+(j+1)%n2) for i in range(n1) for j in range(n2)]; save(outward(add('Buckle',V,F,'gold')))
