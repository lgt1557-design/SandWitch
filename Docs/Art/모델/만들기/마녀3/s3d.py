exec(open('q/head.py',encoding='utf8').read())
def decim(o,n): bpy.context.view_layer.objects.active=o; m=o.modifiers.new('d','DECIMATE'); m.ratio=min(1,n/len(o.data.polygons)); bpy.ops.object.modifier_apply(modifier='d')
def clean(o,minn=300):
    bm=bmesh.new(); bm.from_mesh(o.data); left=set(bm.verts); bad=[]
    while left:
        st=[left.pop()]; q=[]
        while st:
            v=st.pop(); q.append(v)
            for e in v.link_edges:
                w=e.other_vert(v)
                if w in left: left.discard(w); st.append(w)
        if len(q)<minn: bad+=q
    bmesh.ops.delete(bm,geom=bad,context='VERTS'); bm.to_mesh(o.data); bm.free()
# 몸통 (원본 단면에서 잰 값): 높이, 반폭, 앞, 뒤, 모난 정도
K=np.array([[.560,.054,-.0610,.0100,2.4],[.578,.0495,-.0595,.0075,2.4],[.592,.0505,-.0600,.0062,2.5],[.606,.0545,-.0630,.0065,2.5],[.624,.0615,-.0695,.0080,2.4],[.643,.0670,-.0728,.0105,2.3],[.660,.0700,-.0665,.0145,2.2],[.676,.0720,-.0575,.0162,2.2],[.690,.0690,-.0505,.0160,2.1],[.702,.0560,-.0445,.0140,2.0],[.712,.0400,-.0410,.0100,2.0],[.718,.0290,-.0400,.0070,2.0]])
zz=np.linspace(.560,.718,30); f=lambda k:np.convolve(np.pad(np.interp(np.linspace(.560,.718,30),K[:,0],K[:,k]),2,mode='edge'),[.06,.24,.4,.24,.06],'valid'); a_,yf,yb,ex=f(1),f(2),f(3),f(4); NT=56; t=np.arange(NT)/NT*2*PI; V=[]
for i,h in enumerate(zz):
    c=np.sign(np.sin(t))*abs(np.sin(t))**(2/ex[i]); s=np.sign(np.cos(t))*abs(np.cos(t))**(2/ex[i]); ym=(yf[i]*.45+yb[i]*.55); V.append(np.stack([a_[i]*c,np.where(s>0,ym+(yf[i]-ym)*s,ym-(yb[i]-ym)*s),np.full(NT,h)],-1))
save(outward(add('Torso',np.concatenate(V),grid(len(zz),NT,True),'black')))
V=[]
for h,g in ((.569,-.002),(.5695,.0022),(.573,.0032),(.590,.0030),(.5935,.0020),(.594,-.002)):
    i=np.interp(h,zz,np.arange(len(zz))); g_=lambda q:np.interp(i,np.arange(len(zz)),q); e=g_(ex); c=np.sign(np.sin(t))*abs(np.sin(t))**(2/e); s=np.sign(np.cos(t))*abs(np.cos(t))**(2/e); F0,B0=g_(yf)-g,g_(yb)+g; ym=F0*.45+B0*.55; V.append(np.stack([(g_(a_)+g)*c,np.where(s>0,ym+(F0-ym)*s,ym-(B0-ym)*s),np.full(NT,h)],-1))
save(outward(add('Waist',np.concatenate(V),grid(6,NT,True),'black')))
# 소매: 팔을 따라 도는 고리. 아래팔에서 부풀고 소맷단에서 주름지며 모인다
xs=np.r_[np.linspace(.050,.17,9),np.linspace(.18,.235,8),np.linspace(.245,.300,7),[.306,.312,.317,.321,.324]]; NS=36; q=np.arange(NS)/NS*2*PI
def axis(xa): return np.interp(xa,(.05,.12,.20,.315,.34),(-.0140,-.0133,-.0137,-.0180,-.0187)),np.interp(xa,(.05,.09,.12,.20,.315,.34),(.688,.6885,.6873,.6836,.6818,.6817))
rad=np.interp(xs,(.05,.09,.13,.18,.215,.25,.28,.300,.312,.319,.324),(.0275,.0255,.0238,.0255,.0285,.0315,.0335,.0325,.0265,.0195,.0165)); V=[]
for xa,r in zip(xs,rad):
    yc,zc=axis(xa); g=ss((xa-.283)/.03)*ss((.3275-xa)/.006); r_=r*(1+g*.050*np.sin(10*q+.6)); V.append(np.stack([np.full(NS,xa),yc+r_*np.cos(q),zc+r_*np.sin(q)],-1))
SV=np.concatenate(V)
cx=[(.3165,.0145),(.3168,.0186),(.3185,.0203),(.325,.0208),(.334,.0212),(.3405,.0215),(.3425,.0208),(.3420,.0188),(.334,.0172)]; CV=[]
for xa,r in cx: yc,zc=axis(xa); CV.append(np.stack([np.full(NS,xa),yc+r*np.cos(q),zc+r*np.sin(q)],-1))
CV=np.concatenate(CV)
for s,k in ((1,'L'),(-1,'R')):
    m=np.array([s,1,1]); save(outward(add('Sleeve'+k,SV*m,grid(len(xs),NS,True),'black'))); save(outward(add('Cuff'+k,CV*m,grid(len(cx),NS,True),'cream')))
    f=(x*s>.330)[T].all(1); o=add('Hand'+k,Q,T[f],'skin'); clean(o); bm=bmesh.new(); bm.from_mesh(o.data)
    for _ in range(3): bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if not v.is_boundary and abs(v.co.x)<.385],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.to_mesh(o.data); bm.free(); decim(o,2400); save(o)
# 치마와 다리(조리대에 가려진다): 원본
c=Q[T].mean(1); lz=z<.582
for nm,cl,n in (('Skirt',(0,3,4,5,1),1900),('Legs',(2,6),700)):
    f=lz[T].all(1)&np.isin(R[T],cl).sum(1).__ge__(2); o=add(nm,Q,T[f],'black' if nm=='Skirt' else 'skin'); clean(o,200); decim(o,n); save(o)
