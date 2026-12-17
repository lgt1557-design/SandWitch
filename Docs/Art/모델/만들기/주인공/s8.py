# 머리카락: 두피를 따라 흐르는 뭉치를 하나씩 놓는다
import sys;sys.path.insert(0,'C:/Users/503-18/AppData/Local/Temp/claude/s/897579937567/scratchpad')
from lib import *
bpy.ops.wm.open_mainfile(filepath=S+'s7.blend');hd=bpy.data.objects['Char_Hero_Head'];T=bvh(hd)
C0=Vector((0,-.005,1.60))
def surf(d):
    q,n,_,_=T.ray_cast(C0+Vector(d).normalized()*.5,-Vector(d).normalized());return q,n
def near(p):
    d=(p-C0);return surf(d)
W=near(Vector((.050,.005,1.75)))[0]     # 가마(앞에서 볼 때 오른쪽 위)
def flow(p,n,bias):
    f=(p-W);f.normalize();f=f+Vector(bias);f=f-n*f.dot(n);return f.normalized()
SEG,RAD=16,16
V=[];F=[];UV=[]
def clump(root,L,wd,h1,h2,bias=(0,0,0),twist=0,thick=.62,seed=0):
    p,n=near(Vector(root));P0=p-n*.006;q,m=p,n;pts=[p.copy()]
    for i in range(12):
        f=flow(q,m,bias);q,m=near(q+f*(L/12))
        pts.append(q.copy())
        if i==5: mid=q+m*h1
    tip=q+m*h2
    P1=2*mid-.5*P0-.5*tip
    b0=len(V);side0=None
    for i in range(SEG+1):
        t=i/SEG;c=P0*(1-t)**2+P1*2*t*(1-t)+tip*t*t;d=((P1-P0)*2*(1-t)+(tip-P1)*2*t).normalized()
        up=(near(c)[1]);up=(up-d*up.dot(d)).normalized();sd=d.cross(up).normalized()
        if twist: a=twist*t;up,sd=up*math.cos(a)+sd*math.sin(a),sd*math.cos(a)-up*math.sin(a)
        w=wd*(.60+.40*math.sin(math.pi/2*t/.36)) if t<.36 else wd*max(math.cos(math.pi/2*(t-.36)/.64),0)**.80
        w=max(w,.0006)
        for j in range(RAD):
            a=2*math.pi*j/RAD;ca,sa=math.cos(a),math.sin(a)
            gr=1-.085*math.exp(-((a-math.pi*.36)/.16)**2)-.085*math.exp(-((a-math.pi*.66)/.16)**2)
            V.append(c+sd*(ca*w*gr)+up*(sa*w*(thick*(1.12 if sa>0 else .8))*gr))
    for i in range(SEG):
        for j in range(RAD):
            k=(j+1)%RAD;F.append((b0+i*RAD+j,b0+i*RAD+k,b0+(i+1)*RAD+k,b0+(i+1)*RAD+j))
            u0,u1=j/RAD,(j+1)/RAD;UV.append(((u0,i/SEG),(u1,i/SEG),(u1,(i+1)/SEG),(u0,(i+1)/SEG)))
    F.append(tuple(b0+SEG*RAD+j for j in range(RAD)));UV.append(tuple((j/RAD,1) for j in range(RAD)))
    F.append(tuple(b0+j for j in reversed(range(RAD))));UV.append(tuple((j/RAD,0) for j in range(RAD)))
rg=np.random.default_rng(11)
W3,WN=near(W)
t1=Vector((1,0,0));t1=(t1-WN*t1.dot(WN)).normalized();t2=WN.cross(t1)
def walk(th,r):
    d=t1*math.cos(th)+t2*math.sin(th);p,n=W3,WN
    k=max(1,int(r/.006))
    for _ in range(k):
        d=(d-n*d.dot(n)).normalized();p,n=near(p+d*(r/k))
    return p,n,d
# (거리, 개수, 길이, 폭, 중간높이, 끝높이)
RINGS=[(.152,21,.052,.0210,.010,.012),(.124,19,.060,.0230,.013,.016),(.096,14,.074,.0250,.016,.018),(.066,11,.080,.0250,.019,.024),(.038,8,.078,.0245,.022,.030),(.012,6,.070,.0215,.021,.029)]
cnt=0
for ri,(r,n_,Ln,wd,h1,h2) in enumerate(RINGS):
    for i in range(n_):
        th=2*math.pi*(i+(.5 if ri%2 else 0)+rg.uniform(-.13,.13))/n_
        p,n,d=walk(th,r*rg.uniform(.95,1.05))
        line=1.662 if p.y<-.03 else 1.652-.35*max(p.y,0)     # 머리선: 앞은 높고 뒤는 낮다
        if p.z<line: continue
        left=max(0,-d.x);fr=max(0,-d.y);right=max(0,d.x);k=rg.uniform(.92,1.10)
        low=p.z<line+.022
        L_=Ln*k*(1+.38*left+.12*fr-.24*right)*(.88 if low else 1)
        bias=(-.75*fr,-.30*left,.10)
        clump(p,L_,wd*rg.uniform(.92,1.06)*(1-.10*right),h1+.004*left,h2+.030*left+.002*right+.014*fr,bias=bias,twist=rg.uniform(-.25,.25),thick=.60)
        cnt+=1
print('@@clumps',cnt)
me=bpy.data.meshes.new('Char_Hero_Hair');me.from_pydata(V,[],F);uv=me.uv_layers.new(name='UVMap')
uv.data.foreach_set('uv',np.array([c for f in UV for c in f],np.float32).ravel())
o=bpy.data.objects.new('Char_Hero_Hair',me);bpy.context.scene.collection.objects.link(o)
bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free()
me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
# 결 그림
H=1024;u=np.linspace(0,1,H)[None,:];v=np.linspace(0,1,H)[:,None];rng=np.random.default_rng(5)
st=np.zeros((1,H));
for fr in(9,17,31,53):st=st+np.sin(2*np.pi*(u*fr)+rng.random()*6)*(.5 if fr<30 else .3)
st=st/1.6+.35*np.sin(2*np.pi*u*23+5*v)
base=np.array([.120,.108,.110]);g=(.62+.55*v)*(1+.13*st)
a=np.ones((H,H,4),np.float32);a[:,:,:3]=np.clip(base[None,None]*g[:,:,None],0,1)
im=bpy.data.images.new('T_Hero_Hair_Color',H,H);im.pixels.foreach_set(a.ravel());im.filepath_raw=S+'tex/T_Hero_Hair_Color.png';im.file_format='PNG';im.save();im.pack()
mt=bpy.data.materials.new('M_Hero_Hair');mt.use_nodes=True;nt=mt.node_tree;p=nt.nodes['Principled BSDF'];t=nt.nodes.new('ShaderNodeTexImage');t.image=im;t.location=(-400,300);nt.links.new(t.outputs[0],p.inputs['Base Color']);p.inputs['Roughness'].default_value=.66;p.inputs['Specular IOR Level'].default_value=.35
me.materials.append(mt)
P=[x.co for x in me.vertices];print('@@hair tris',sum(len(f.vertices)-2 for f in me.polygons),'top',max(p.z for p in P))
bpy.ops.wm.save_as_mainfile(filepath=S+'s8.blend')
# 렌더
sc=bpy.context.scene;sc.render.engine='BLENDER_EEVEE';sc.view_settings.view_transform='Standard'
w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;b=w.node_tree.nodes['Background'];b.inputs[0].default_value=(.78,.77,.76,1);b.inputs[1].default_value=.55
for e,r,k in((2.6,(48,0,-35),(1,.95,.88)),(.9,(65,0,50),(.85,.92,1)),(1.2,(60,0,160),(1,1,1))):
    l=bpy.data.lights.new('l','SUN');l.energy=e;l.color=k;l.angle=.2;q=bpy.data.objects.new('l',l);q.rotation_euler=[math.radians(i) for i in r];sc.collection.objects.link(q)
cam=bpy.data.cameras.new('c');k=bpy.data.objects.new('c',cam);sc.collection.objects.link(k);sc.camera=k;cam.type='ORTHO';cam.clip_end=50;sc.render.resolution_x=sc.render.resolution_y=1000
def shot(n,t,d,s):
    d=Vector(d).normalized();k.location=Vector(t)+d*5;k.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=s;sc.render.filepath=S+n;bpy.ops.render.render(write_still=True)
shot('g0.png',(0,0,1.55),(0,-1,0),.5);shot('g1.png',(0,0,1.55),(.7,-1,.12),.5);shot('g2.png',(0,0,1.55),(1,0,0),.55);shot('g3.png',(0,0,1.53),(-.6,1,.25),.6)
shot('g4.png',(0,0,.89),(0,-1,0),1.85);shot('g5.png',(.75,.02,1.26),(0,-.6,1),.3);shot('g6.png',(0,-.1,1.535),(.15,-1,.02),.22);shot('g7.png',(0,0,.89),(-.7,-1,.15),1.85)
