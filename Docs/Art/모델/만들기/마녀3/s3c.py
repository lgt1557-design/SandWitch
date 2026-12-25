exec(open('q/head.py',encoding='utf8').read())
# 목
NT=40; TH=np.arange(NT)/NT*2*PI; nk=(R==2)&(abs(x)<.036)&(y<.012)&(y>-.05)&(z<.742)&(z>.71); print('LOG neck',nk.sum(),[(h,np.percentile(x[nk&(abs(z-h)<.004)],[2,98]).round(4),np.percentile(y[nk&(abs(z-h)<.004)],[2,98]).round(4)) for h in (.715,.725,.735)])
V=[]
for zz,rx,ry,yc in ((.655,.030,.026,-.016),(.690,.0225,.0200,-.014),(.7075,.0208,.0185,-.0140),(.7090,.0207,.0185,-.0140),(.720,.0205,.0185,-.0140),(.735,.0205,.0185,-.0140),(.755,.0210,.0190,-.015),(.770,.0220,.0200,-.016)):
    V+=[(rx*math.sin(t),yc-ry*math.cos(t),zz) for t in TH]
save(add('Neck',V,grid(8,NT,True,False),'skin'))
# 귀: 납작한 타원 접시 + 테두리 말림. 앞에서 옆으로 살짝 벌어진다
for s,nm in ((1,'EarL'),(-1,'EarR')):
    nr,na=7,28; V=[]; F=[]
    c=np.array([.0560,-.047,.7940]); up=nz(np.array([.20,.10,1.])); out=nz(np.array([.93,.36,0.])); out=nz(out-up*(out@up)); nrm=np.cross(up,out); nrm=nz(nrm if nrm[1]<0 else -nrm)
    for side in (0,1):
        for i in range(nr):
            t=i/(nr-1)
            for j in range(na):
                a=j/na*2*PI; ca,sa=math.cos(a),math.sin(a); w=.0150*(1-.22*ss(-sa)); h=.0265 if sa>0 else .0145; p=c+out*(w*ca*t+.0075)+up*(h*sa*t+.0*ca)
                rimh=.0042*math.exp(-((t-.86)/.13)**2)*(1 if ca>-.55 else .25); dish=-.0030*math.exp(-((t-.35)/.33)**2); hgt=(rimh+dish+.0018*(1-t**4)) if side==0 else -(.0035*(1-t**2)); V.append(p+nrm*hgt)
        F+=grid(nr,na,True,side==1,base=side*nr*na)
    b=(nr-1)*na; F+=[(b+j,b+(j+1)%na,b+nr*na+(j+1)%na,b+nr*na+j) for j in range(na)]; V=np.array(V); V[:,0]*=s; o=add(nm,V,F,'ear'); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.to_mesh(o.data); bm.free(); save(outward(o))
# 옷깃
bl=np.isin(R,(0,2,4))&(z>.66)&(z<.745)&(y<.05)&(abs(x)<.075); bvh=BVHTree.FromPolygons([tuple(v) for v in Q],[tuple(map(int,t)) for t in T[bl[T].all(1)]]); ZF=lambda rz:.497+(.225+(rz-.225)*(1+.08*float(ss((rz-.195)/.05))))
fr=[((-.0068),.2124),((-.0272),.1947),((-.0437),.2245)]; print('LOG tips',[ZF(b) for _,b in fr])
AX=-.0195
def hit(t,zz): h=bvh.ray_cast(Vector((.3*math.sin(t),AX-.3*math.cos(t),zz)),(-math.sin(t),math.cos(t),0),.295); return .3-h[3] if h[0] else np.nan
for t in (0,20,40,60,90,130,180): print('LOG hit',t,[None if np.isnan(hit(math.radians(t),q)) else round(hit(math.radians(t),q),4) for q in (.69,.70,.71,.72,.73,.735,.74)])
for s,nm in ((1,'CollarL'),(-1,'CollarR')):
    # 바깥 테두리: (각도, 높이, 목 축에서 거리)
    K=np.array([[10,.7135,.0315],[37,.6945,.0415],[74,.7135,.0475],[110,.7185,.0455],[180,.7215,.0415]],float); N1=(9,12,8,12); O_=[]
    for i,n in enumerate(N1):
        q=np.linspace(0,1,n,endpoint=i==len(N1)-1)[:,None]; g=K[i]*(1-q)+K[i+1]*q
        if i==1: g[:,1]-=.0010*np.sin(q[:,0]*PI); g[:,2]+=.0015*np.sin(q[:,0]*PI)
        O_.append(g)
    O_=np.concatenate(O_); nc=len(O_); tt=np.linspace(0,1,nc); top_a=np.interp(np.arange(nc),[0,9,21,29,nc-1],[24,46,78,112,180]); tz=np.interp(top_a,[24,50,90,180],[.7275,.7365,.7405,.7425]); tr=np.interp(top_a,[24,60,180],[.0262,.0272,.0270]); V=[]; rows=7
    P0=np.stack([tr*np.sin(np.radians(top_a)),AX-tr*np.cos(np.radians(top_a)),tz],-1); P1=np.stack([O_[:,2]*np.sin(np.radians(O_[:,0])),AX-O_[:,2]*np.cos(np.radians(O_[:,0])),O_[:,1]],-1); od=nz(np.stack([P1[:,0],P1[:,1]-AX,np.zeros(nc)],-1))
    # 안쪽(목에 붙은 벽) → 접힌 꼭대기 → 바깥 자락
    inn=[P0+[0,0,-.016]+od*-.0002,P0+[0,0,-.006]]; body=[]
    for q in np.linspace(0,1,rows): m=P0*(1-q)+P1*q+od*(.0042*math.sin(PI*q)**.8)+np.array([0,0,.0022*math.sin(PI*min(q*1.4,1))]); body.append(m)
    edge=[body[-1]-od*.0022+np.array([0,0,.0004])]; back=[body[-3]-od*.0026]; L=inn+body+edge+back; V=np.concatenate(L); V[:,0]*=s; F=grid(len(L),nc); o=add(nm,V,F,'cream'); save(outward(o))
# 단추
n1,n2=9,32; V=[]; c=np.array([.0005,-.0745,.6873]); h=bvh.ray_cast(Vector((.0005,-.3,.6873)),(0,1,0),.4); print('LOG button',h[0]); c=np.array([.0005,-.0500,.6925])
V=[]
for i in range(n1):
    t=i/(n1-1)
    for j in range(n2): a=j/n2*2*PI; r=.0088; q=t*PI/2; V.append(c+[r*math.sin(q)*math.cos(a)*1.0,-(.0055*math.cos(q)+.0014*math.exp(-((t-.72)/.10)**2)),r*math.sin(q)*math.sin(a)])
V+=[c+[.0088*math.cos(j/n2*2*PI),.006,.0088*math.sin(j/n2*2*PI)] for j in range(n2)]; o=add('Button',V,grid(n1+1,n2,True),'gold'); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-6); bm.to_mesh(o.data); bm.free(); save(outward(o))
