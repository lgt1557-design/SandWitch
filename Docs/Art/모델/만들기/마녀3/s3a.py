exec(open('q/head.py',encoding='utf8').read())
# 머리카락
ear=(abs(x)>.044)&(abs(x)<.082)&(z>.762)&(z<.832)&(y<.02)&np.isin(R,(2,6)); hat=np.isin(R,(0,3,5))&(z>.80)
low=z<.742; ok=(z>.64)&(z<.90)&~hat&~ear&(abs(x)<.20)
ok&=np.where(low,(R==1)|(R==2)&(y>.022),True); ok&=~((z<.775)&(y<.012)&(abs(x)<.034)); ok&=~((z<.752)&(abs(x)<.05)&(R!=1)&(y<.022)); ok&=~np.isin(R,(0,3,4,5))|(z>.80)&(R==4)
f=ok[T].all(1)&(dist[T].min(1)>.0009); nose=(abs(x)<.006)&(z<.80)&(y<-.08); f&=~nose[T].any(1)
o=add('Hair',Q,T[f],'hair'); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
def comps():
    left=set(bm.verts); out=[]
    while left:
        st=[left.pop()]; c=[]
        while st:
            v=st.pop(); c.append(v)
            for e in v.link_edges:
                w=e.other_vert(v)
                if w in left: left.discard(w); st.append(w)
        out.append(c)
    return sorted(out,key=len,reverse=True)
cs=comps(); print('LOG comps',[len(c) for c in cs[:8]],len(cs)); bmesh.ops.delete(bm,geom=[v for c in cs if len(c)<900 for v in c],context='VERTS')
# 끝에 매달린 삼각형을 떼고 가장자리를 다듬는다
for _ in range(3): bmesh.ops.delete(bm,geom=[g for g in bm.faces if sum(e.is_boundary for e in g.edges)>=2],context='FACES'); bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=40)
bd=[v for v in bm.verts if v.is_boundary]
for _ in range(25):
    new={}
    for v in bd:
        q=[e.other_vert(v).co for e in v.link_edges if e.is_boundary]
        if q: new[v]=v.co*.5+sum(q,Vector())/len(q)*.5
    for v,c in new.items(): v.co=c
# 잔 울퉁불퉁함 다듬기(부피가 줄지 않게 앞뒤로)
bm.verts.index_update(); V=np.array([v.co[:] for v in bm.verts]); ed=np.array([[v.index for v in e.verts] for e in bm.edges]); bn=np.array([v.is_boundary for v in bm.verts]); dg=np.bincount(ed.ravel(),minlength=len(V))[:,None]
for it in range(16):
    A=np.zeros_like(V); np.add.at(A,ed[:,0],V[ed[:,1]]); np.add.at(A,ed[:,1],V[ed[:,0]]); V=V+np.where(bn[:,None],0,(.5 if it%2==0 else -.52)*(A/dg-V))
w=ss(1.6-np.linalg.norm((V-[-.0445,-.098,.8255])*[1,.4,1.25],axis=1)/.0125)[:,None]*(V[:,1]<-.07)[:,None]*~bn[:,None]
for it in range(220): A=np.zeros_like(V); np.add.at(A,ed[:,0],V[ed[:,1]]); np.add.at(A,ed[:,1],V[ed[:,0]]); V=V+w*(A/dg-V)
for v,c in zip(bm.verts,V): v.co=c

# 가장자리를 안으로(얼굴 쪽은 얼굴 속, 위는 모자 속) 밀어 넣는다
r=bmesh.ops.extrude_edge_only(bm,edges=[e for e in bm.edges if e.is_boundary])
for v in [g for g in r['geom'] if isinstance(g,bmesh.types.BMVert)]:
    p=np.array(v.co); a,e,rr=sph(p)
    if p[2]>.862 or (rr-samp(a,e))>.012 and p[2]>.835: v.co.z+=.004
    elif p[2]>.74: v.co=Vector(C+(p-C)/rr*min(rr-.002,samp(a,e)-.006))
bm.normal_update(); bm.to_mesh(o.data); bm.free(); n0=len(o.data.polygons); bpy.context.view_layer.objects.active=o; o.select_set(True)
hi=o.copy(); hi.data=o.data.copy(); hi.name='HairHigh'

m=o.modifiers.new('d','DECIMATE'); m.ratio=15000/n0; m.use_symmetry=False; bpy.ops.object.modifier_apply(modifier='d'); save(o); save(hi)

# 머리카락이 얼굴과 만나는 선: 두 면이 실제로 만나는 곳을 따라 가는 관을 놓는다
me=o.data; V=np.array([v.co[:] for v in me.vertices]); F=np.array([p.vertices[:] for p in me.polygons]); aa,ee,rr=sph(V); dd=rr-samp(aa,ee)-.0002; pt={}; nb={}
for f in F:
    q=[]
    for i,j in ((f[0],f[1]),(f[1],f[2]),(f[2],f[0])):
        if (dd[i]<0)!=(dd[j]<0): k=(min(i,j),max(i,j)); t=dd[i]/(dd[i]-dd[j]); pt[k]=V[i]*(1-t)+V[j]*t; q.append(k)
    if len(q)==2: nb.setdefault(q[0],[]).append(q[1]); nb.setdefault(q[1],[]).append(q[0])
cur=np.load('q/jaw_cur.npy'); todo=set(nb); LV=[]; LF=[]; ok_=lambda p:p[1]<-.022 and p[2]>.780 and abs(p[0])<.062
while todo:
    s0=next((k for k in todo if len(nb[k])==1),None) or next(iter(todo)); ch=[s0]; todo.discard(s0)
    while True:
        n=[k for k in nb[ch[-1]] if k in todo]
        if not n: break
        ch.append(n[0]); todo.discard(n[0])
    runs=[[]]
    for k in ch:
        if ok_(pt[k]): runs[-1].append(pt[k])
        else: runs.append([])
    for r in runs:
        if len(r)<6: continue
        r=np.array(r); L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(r,axis=0),axis=1))]
        if L[-1]<.010: continue
        r=jaw(r,cur)
        n=max(8,int(L[-1]/.002)); r=np.stack([np.interp(np.linspace(0,L[-1],n),L,r[:,i]) for i in range(3)],-1)
        for _ in range(5): r[1:-1]=.5*r[1:-1]+.25*(r[:-2]+r[2:])
        tg=nz(np.gradient(r,axis=0)); o1=nz(r-C); o2=nz(np.cross(tg,o1)); w=.00060*np.minimum(1,np.minimum(np.arange(n),np.arange(n)[::-1])/5+.12); b=len(LV)*6
        for k in range(n): LV.append(np.array([r[k]+w[k]*(math.cos(q)*o1[k]*.8+math.sin(q)*o2[k]) for q in np.arange(6)/6*2*PI]))
        LF+=[tuple(b+i for i in f) for f in grid(n,6,True)]
print('LOG lines',len(LV)); 
HL=(np.concatenate(LV),LF)
# 턱선을 줄인 만큼, 얼굴에 붙어 있던 머리카락 가장자리도 따라 옮긴다
for ob in (o,hi):
    P_=np.array([v.co[:] for v in ob.data.vertices]); aa,ee,rr=sph(P_); w=((1-ss((rr-samp(aa,ee)-.002)/.010))*(1-ss((P_[:,1]+.030)/.02)))[:,None]; P_=P_*(1-w)+jaw(P_,cur)*w; ob.data.vertices.foreach_set('co',P_.astype(np.float32).ravel()); ob.data.update(); save(ob)
V=np.array([v.co[:] for v in o.data.vertices])
# 앞머리 끝에 얹는 작은 가닥 (원본의 잔조각을 덮는다)
bv=BVHTree.FromPolygons([tuple(v) for v in V],[tuple(map(int,f)) for f in F]); n=15; t=np.linspace(0,1,n); A_,B_,C_=np.array([-.0190,.8490]),np.array([-.0270,.8360]),np.array([-.0440,.8175]); pa=((1-t)**2)[:,None]*A_+(2*t*(1-t))[:,None]*B_+(t**2)[:,None]*C_; tg=nz(np.gradient(pa,axis=0)); sd=np.stack([-tg[:,1],tg[:,0]],1); y0=[]
for q in pa:
    e_=[h[0].y for u in (-.007,-.0035,0,.0035,.007) for v in (-.004,0,.004) for h in [bv.ray_cast(Vector((q[0]+u,-.3,q[1]+v)),(0,1,0),.4)] if h[0] and h[0].y<-.085]; y0.append(min(e_) if e_ else np.nan)
y0=np.array(y0); g=~np.isnan(y0); print('LOG lock y',y0.round(4)); k=np.polyfit(t[g],y0[g],2) if g.sum()>4 else [0,0,-.11]; y0=np.polyval(k,t); wd=.0078*np.minimum(1,.55+t*1.6)*np.clip(1-t,0,1)**.62; LV=[]
for i in range(n):
    for a in np.arange(10)/10*2*PI: c=pa[i]+sd[i]*wd[i]*math.cos(a); LV.append((c[0],y0[i]+.0050*(1-ss(t[i]/.45))-.0008*ss(t[i]/.45)-.0030*math.sin(a)*(wd[i]/.0078)**.6,c[1]))
LV2=[]; e=np.load('q/parts/EarR.npz'); be=BVHTree.FromPolygons([tuple(v) for v in e['V']],[tuple(map(int,f)) for f in e['F']]); n2=22; t=np.linspace(0,1,n2)
# 왼쪽(화면 기준) 귀 앞으로 내려오는 가닥
K=np.array([[-.0590,.8210],[-.0640,.8040],[-.0690,.7880],[-.0640,.7660]]); pa=((1-t)**3)[:,None]*K[0]+(3*t*(1-t)**2)[:,None]*K[1]+(3*t*t*(1-t))[:,None]*K[2]+(t**3)[:,None]*K[3]; tg=nz(np.gradient(pa,axis=0)); sd=np.stack([-tg[:,1],tg[:,0]],1); y0=[]
for q in pa: e_=[h[0].y for u in (-.006,0,.006) for w_ in (bv,be) for h in [w_.ray_cast(Vector((q[0]+u,-.3,q[1])),(0,1,0),.4)] if h[0] and h[0].y<.0]; y0.append(min(e_) if e_ else np.nan)
y_=y0; y0=np.array(y0); g=~np.isnan(y0); print('LOG ear y',y0.round(4)); g&=(y0>-.08); y0=np.polyval(np.polyfit(t[g],y0[g],1),t); y0+=min(0,np.nanmin(np.where(g,np.array(y_)-y0,0)))-.0015-.0025*t; wd=.0085*np.minimum(1,.5+t*1.8)*np.clip(1-t,0,1)**.55
for i in range(n2):
    for a in np.arange(10)/10*2*PI: c=pa[i]+sd[i]*wd[i]*math.cos(a); LV2.append((c[0],y0[i]+.0060*(1-ss(t[i]/.35))-.0020*ss(t[i]/.35)-.0034*math.sin(a)*(wd[i]/.0085)**.6,c[1]))
b=len(LV); save(outward(add('Lock',np.array(LV+LV2),grid(n,10,True)+[tuple(b+i for i in f) for f in grid(n2,10,True)],'hair')))
# 귀와 머리카락이 만나는 선
lk=BVHTree.FromPolygons([tuple(v) for v in LV+LV2],[tuple(i+q for i in f) for m_,q in ((n,0),(n2,b)) for f in grid(m_,10,True)]); hv_,hf=[HL[0]],list(HL[1]); off=len(HL[0])
for nm in ('EarL',):   # 왼쪽(화면 기준)은 가닥이 덮으므로 선이 필요 없다
    e=np.load(f'q/parts/{nm}.npz'); be=BVHTree.FromPolygons([tuple(v) for v in e['V']],[tuple(map(int,f)) for f in e['F']]); sg=1 if nm=='EarL' else -1; pts=[]
    for X in np.arange(.050,.080,.0012):
        for Z_ in np.arange(.822,.764,-.0004):
            h=be.ray_cast(Vector((sg*X,-.3,Z_)),(0,1,0),.5); q=[k[0].y for k in (bv.ray_cast(Vector((sg*X,-.3,Z_)),(0,1,0),.5),lk.ray_cast(Vector((sg*X,-.3,Z_)),(0,1,0),.5)) if k[0]]
            if h[0] and (not q or h[0].y<min(q)):
                if q or pts and Z_<.8195: pts.append((sg*X,h[0].y-.0002,Z_))
                break
    P_=np.array(pts); print('LOG earline',nm,len(P_),P_[::3].round(4).tolist() if len(P_) else 0)
    if len(P_)<5: continue
    cut=np.r_[0,np.nonzero(abs(np.diff(P_[:,2]))>.006)[0]+1,len(P_)]; i=np.argmax(np.diff(cut)); r_=P_[cut[i]:cut[i+1]]
    for _ in range(4): r_[1:-1]=.5*r_[1:-1]+.25*(r_[:-2]+r_[2:])
    m_=len(r_); tg=nz(np.gradient(r_,axis=0)); o1=np.array([0,-1.,0]); o2=nz(np.cross(tg,o1)); w=.00060*np.minimum(1,np.minimum(np.arange(m_),np.arange(m_)[::-1])/3+.3)
    hv_.append(np.concatenate([[r_[k]+w[k]*(math.cos(q)*o1*.8+math.sin(q)*o2[k]) for q in np.arange(6)/6*2*PI] for k in range(m_)])); hf+=[tuple(off+i for i in f) for f in grid(m_,6,True)]; off+=m_*6
save(outward(add('HairLine',np.concatenate(hv_),hf,'ink')))
# 귀 뒤의 빈 곳을 막는 안쪽 머리카락
a=np.arange(40)/40*2*PI; V=[(.074*math.cos(e)*math.sin(t),.014-.046*math.cos(e)*math.cos(t),.797+.050*math.sin(e)+.12*(-(.014-.046*math.cos(e)*math.cos(t)))*max(0,math.sin(e))) for e in np.linspace(-.95,1.0,14) for t in a]
save(outward(add('HairIn',V,grid(14,40,True),'hairin')))
