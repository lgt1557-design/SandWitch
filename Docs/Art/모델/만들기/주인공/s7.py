import sys;sys.path.insert(0,'C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad')
from lib import *
bpy.ops.wm.open_mainfile(filepath=S+'s6.blend')
OUT=S+'tex/';import os;os.makedirs(OUT,exist_ok=True)
def polyd(px,pz,poly,closed=True):
    d=np.full(len(px),9.);n=len(poly)
    for i in range(n if closed else n-1):
        (x0,z0),(x1,z1)=poly[i],poly[(i+1)%n];dx,dz=x1-x0,z1-z0
        t=np.clip(((px-x0)*dx+(pz-z0)*dz)/(dx*dx+dz*dz+1e-12),0,1);d=np.minimum(d,np.hypot(px-x0-t*dx,pz-z0-t*dz))
    return d
def inside(px,pz,poly):
    r=np.zeros(len(px),bool);j=len(poly)-1
    for i in range(len(poly)):
        (xi,zi),(xj,zj)=poly[i],poly[j];c_=((zi>pz)!=(zj>pz))&(px<(xj-xi)*(pz-zi)/(zj-zi+1e-12)+xi);r^=c_;j=i
    return r
def smooth_poly(p,n=3):
    for _ in range(n):
        q=[]
        for i in range(len(p)-1):
            a,b=np.array(p[i]),np.array(p[i+1]);q+=[tuple(a*.75+b*.25),tuple(a*.25+b*.75)]
        p=[p[0]]+q+[p[-1]]
    return p
e1=lambda L_:[(a*1e-4-.0012,1.595-b*1e-4) for a,b in L_]
UP=smooth_poly(e1([(296,540),(330,514),(400,480),(500,452),(600,446),(680,457),(740,478),(792,514)]))
LOW=smooth_poly(e1([(792,514),(778,552),(740,585),(680,610),(600,621),(500,616),(430,603),(370,583),(320,557),(296,540)]))
EYE=UP+LOW[1:-1]
MOUTH=smooth_poly([((a-500)*.12e-3-.0012,1.43-(b-500)*.12e-3) for a,b in [(125,468),(200,425),(270,395),(370,376),(440,384),(500,412),(560,384),(630,376),(720,390),(800,418),(878,464)]],2)
def save(name,arr,srgb):
    H,W=arr.shape[:2];im=bpy.data.images.new(name,W,H,is_data=not srgb);a=np.ones((H,W,4),np.float32);a[:,:,:3]=np.clip(arr,0,1)
    im.pixels.foreach_set(a.ravel());im.filepath_raw=OUT+name+'.png';im.file_format='PNG';im.save();im.pack();return im
rng=np.random.default_rng(3)
def mix(c,k,w): return c+(np.asarray(k,np.float32)-c)*w[:,None]
for nm in('Char_Hero_Head','Char_Hero_Body'):
    ld=lambda k:np.load(S+f'bk_{nm}_{k}.npy').reshape(-1,3)
    c=ld('skin').astype(np.float32);m1=ld('m1');m2=ld('m2');R=ld('rest');ao=.55+.45*np.clip(ld('AO')[:,0],0,1);valid=c.sum(1)>.05
    rough=np.full(len(c),.52,np.float32)
    miss=(np.linalg.norm(R-ld('restV'),axis=1)>.002)&valid;print('@@어긋난 칸',nm,int(miss.sum()))
    c[miss]=ld('skinV')[miss];m1[miss]=ld('m1V')[miss];m2[miss]=ld('m2V')[miss];R[miss]=ld('restV')[miss]
    NN=ld('N');NN[miss]=(.5,.5,1.)
    if 'Head' in nm:
        BP=[(a*1e-4-.0012,1.595-b*1e-4) for a,b in [(190,360),(215,345),(300,318),(500,248),(800,150),(865,132),(905,145),(955,215),(978,290),(975,335),(930,335),(800,352),(600,415),(400,480),(270,518),(235,515),(200,455)]]
        RV=ld('restV');t_=np.where(miss&(abs(RV[:,0])>.02)&(abs(RV[:,0])<.11)&(RV[:,2]>1.54)&(RV[:,2]<1.60)&(RV[:,1]<-.06))[0]
        bx,bz=abs(RV[t_,0]),RV[t_,2];bi=inside(bx,bz,BP);bd=polyd(bx,bz,BP)
        m1[t_,1]=np.where(bi,1,0)*ss(0,.0008,bd)+np.where(bi,0,0);m1[t_,1]=np.where(bi,.5+.5*ss(0,.0008,bd),.5-.5*ss(0,.0008,bd));print('@@눈썹 보정',len(t_))
    if 'Head' in nm:
        vis=ld('vis3')[:,0];hair,brow=m1[:,0],m1[:,1];x,y,z=R.T;ax=abs(x)
        # 입술
        s=np.where((ax<.052)&(abs(z-1.437)<.022)&(y<-.08))[0]
        mx=np.array([p[0] for p in MOUTH]);mz=np.array([p[1] for p in MOUTH]);line=np.interp(x[s],mx,mz);dz=z[s]-line
        tap=1-ss(.026,.043,ax[s])
        lw=ss(-.0135,-.0075,dz)*(dz<=0)*tap;upw=(dz>0)*(1-ss(.0035,.0075,dz))*(1-ss(.018,.036,ax[s]))
        c[s]*=1-(np.maximum(lw*.9,upw*.75)[:,None]*np.array([.06,.24,.22],np.float32))
        rough[s]-=.10*lw
        dl=polyd(x[s],z[s],MOUTH,False);c[s]*=1-((1-ss(.0004,.0016,dl))*.5*(1-ss(.041,.046,ax[s])))[:,None]
        # 눈 주변 그늘
        s=np.where((ax>.02)&(ax<.095)&(abs(z-1.541)<.03)&(y<-.07))[0];X,Z=ax[s],z[s];ins=inside(X,Z,EYE);d=polyd(X,Z,EYE);du=polyd(X,Z,UP,False);dlw=polyd(X,Z,LOW,False)
        c[s]*=1-((1-ss(0,.010,d))*(~ins)*.18)[:,None]*np.array([.6,1,1],np.float32)
        v=ss(.25,.6,vis[s])
        # 눈알
        cx,cz=.0503,1.5450;r=np.hypot(X-cx,Z-cz);th=np.arctan2(Z-cz,X-cx);sgn=np.sign(x[s])
        e=np.tile(np.array([.93,.915,.89],np.float32),(len(s),1))
        e*=1-(.35*(1-ss(.0,.0065,du)))[:,None];e*=1-(.16*(1-ss(0,.003,dlw)))[:,None]
        r0=.0121
        fib=.5+.5*np.sin(th*23+3*np.sin(th*7))*np.sin(th*41+1.3)
        ir=np.array([.20,.095,.035])*(1-ss(.2,1,(cz-Z)/r0*.5+.5))[:,None]+np.array([.60,.33,.13])*ss(.2,1,(cz-Z)/r0*.5+.5)[:,None]
        ir=ir*(.82+.30*fib*ss(.45,.8,r/r0))[:,None]
        ir=ir*(1-.75*ss(.80,.99,r/r0))[:,None]
        ir*=(1-.55*(1-ss(.0,.0055,du)))[:,None]
        ia=1-ss(r0-.0003,r0+.0003,r);e=e+(ir-e)*ia[:,None]
        pa=1-ss(.0053,.0058,r);e=e+(np.array([.02,.015,.015])-e)*pa[:,None]
        hx=x[s]-sgn*cx;h1=np.hypot((hx+.0036)/.0025,(Z-cz-.0036)/.0021);h2=np.hypot((hx-.0040)/.0011,(Z-cz+.0046)/.0010)
        e=e+(1-e)*(1-ss(.8,1.1,h1))[:,None];e=e+(np.array([.95,.85,.75])-e)*(.55*(1-ss(.7,1.2,h2)))[:,None]
        ea=np.where(ins,ss(0,.0003,d),0)*v;c[s]+=(e.astype(np.float32)-c[s])*ea[:,None];rough[s]=np.where(ea>.5,.12,rough[s])
        # 속눈썹 선
        th_=.0011+.0012*ss(.045,.078,X);la=(1-ss(th_*.75,th_*1.15,du))*(~(ins&(du>.0006)))*v
        c[s]=mix(c[s],[.10,.055,.04],la*.95);c[s]=mix(c[s],[.45,.25,.16],(1-ss(.0003,.0009,dlw))*.6*v*(1-la))
        ao[s]=np.where(ea>.5,1-(1-ao[s])*.35,ao[s])
        # 머리털 자리
        c=mix(c,[.145,.130,.130],hair*.93);rough=rough+(.72-rough)*hair
        # 흉터
        SC=[(.0551,1.607),(.0588,1.595),(.0620,1.580),(.0655,1.562),(.0668,1.5535)];HW=[.0001,.0020,.0026,.0024,.0007]
        sz=np.array([p[1] for p in SC])[::-1];s=np.where((x>.045)&(x<.078)&(z>1.5590)&(z<1.607)&(y<-.07))[0]
        dx=abs(x[s]-np.interp(z[s],sz,[p[0] for p in SC][::-1]));hw=np.interp(z[s],sz,HW[::-1]);sa=1-ss(hw-.0004,hw+.0004,dx);sa*=np.maximum(ss(.2,.5,vis[s]),ss(.4,.6,brow[s]))
        # 눈썹
        b=np.where(brow>.2)[0];ba=ss(.42,.58,brow[b]);xb,zb=ax[b],z[b]
        u=(xb*.35+zb*1.0);st=np.sin(u*2*np.pi/.0021+2.2*np.sin(xb*260)+1.5*np.sin(zb*410))
        bc=np.array([.085,.072,.070])[None]*(1+.28*st)[:,None];c[b]+=(bc.astype(np.float32)-c[b])*ba[:,None];rough[b]=rough[b]+(.88-rough[b])*ba
        c[s]=mix(c[s],[.80,.42,.33],sa*.92);c[s]=mix(c[s],[.90,.56,.45],(1-ss(0,.0009,dx))*sa*.6)
    else:
        nail=m1[:,2]*3;na=1-ss(.97,1.03,nail);c=mix(c,[.965,.765,.640],na*.9)
        c=mix(c,[.98,.88,.80],na*ss(.80,.88,nail)*0);c*=1-(np.exp(-((nail-1.08)/.10)**2)*.16)[:,None];rough-=na*.2
        sh,pt=m2[:,0],m2[:,1];x,y,z=R.T
        wv=np.sin(x*2*np.pi/.0026)*np.sin(z*2*np.pi/.0026)*.5+np.sin((y+x)*2*np.pi/.0031)*.25
        for mk,k,amp in((sh,[.885,.860,.810],.030),(pt,[.215,.220,.240],.07)):
            a=ss(.47,.53,mk);cc=np.asarray(k)[None]*(1+amp*wv)[:,None];cc=cc*(1-.16*np.exp(-((mk-.86)/.018)**2))[:,None]*(1-.10*np.exp(-((mk-.5)/.05)**2))[:,None]
            c+=(cc.astype(np.float32)-c)*a[:,None];rough+=(.88-rough)*a
    c*=1-(1-ao)[:,None]*np.array([.42,.56,.60],np.float32)
    c[~valid]=.5
    N=NN;H=4096
    pre=nm.replace('Char_Hero_','T_Hero_')
    A=save(pre+'_Color',c.reshape(H,H,3),True);B=save(pre+'_Normal',N.reshape(H,H,3),False);Q=save(pre+'_Rough',np.repeat(rough[:,None],3,1).reshape(H,H,3),False)
    mt=bpy.data.materials.new('M_'+nm[5:]);mt.use_nodes=True;nt=mt.node_tree;p=nt.nodes['Principled BSDF']
    def tx(im,y_):
        t=nt.nodes.new('ShaderNodeTexImage');t.image=im;t.location=(-600,y_);return t
    nt.links.new(tx(A,300).outputs[0],p.inputs['Base Color']);nt.links.new(tx(Q,0).outputs[0],p.inputs['Roughness'])
    nn=nt.nodes.new('ShaderNodeNormalMap');nn.location=(-250,-300);nt.links.new(tx(B,-300).outputs[0],nn.inputs['Color']);nt.links.new(nn.outputs[0],p.inputs['Normal'])
    p.inputs['Specular IOR Level'].default_value=.35
    o=bpy.data.objects[nm];o.data.materials.clear();o.data.materials.append(mt);print('@@',nm,'ok')
bpy.ops.wm.save_as_mainfile(filepath=S+'s7.blend')
