import bpy,bmesh,numpy as np,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
PI=math.pi
nz=lambda a:a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-12)
ss=lambda t:(lambda t:t*t*(3-2*t))(np.clip(t,0,1))
COL=dict(black='2C2B2D',hair='F8DA9E',skin='FDE0CF',red='CB3E3C',cream='FCECD8',gold='E8B53C',ear='F9CFB6',ink='1C130E',liner='A32B2F',hairin='DDB26E')
hx=lambda s:np.array([int(s[i:i+2],16)/255 for i in (0,2,4)])
def add(nm,V,F,col,smooth=True):
    me=bpy.data.meshes.new(nm); me.from_pydata([tuple(map(float,v)) for v in V],[],[tuple(map(int,f)) for f in F]); me.update(); o=bpy.data.objects.new(nm,me); bpy.context.scene.collection.objects.link(o)
    me.polygons.foreach_set('use_smooth',[smooth]*len(me.polygons)); m=bpy.data.materials.get('P_'+col) or bpy.data.materials.new('P_'+col); m.diffuse_color=(*(hx(COL[col])**2.2),1); me.materials.append(m); return o
def grid(nr,nc,wrap=False,flip=False,base=0):
    F=[]
    for i in range(nr-1):
        for j in range(nc if wrap else nc-1):
            k=(j+1)%nc; f=(base+i*nc+j,base+i*nc+k,base+(i+1)*nc+k,base+(i+1)*nc+j); F.append(f[::-1] if flip else f)
    return F
def outward(o,c=None):
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def shots(pre,views,vis=None,res=900):
    sc=bpy.context.scene; sc.render.engine='BLENDER_WORKBENCH'; s=sc.display.shading; s.light='STUDIO'; s.color_type='MATERIAL'; s.show_cavity=True; s.show_backface_culling=False; sc.view_settings.view_transform='Standard'
    s.show_object_outline=False; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; sc.render.resolution_x=sc.render.resolution_y=res
    import subprocess
    if not sc.world: sc.world=bpy.data.worlds.new('w')
    fs=[]
    for i,(c,sz,d) in enumerate(views):
        d=Vector(d).normalized(); cam.data.ortho_scale=sz; cam.location=Vector(c)+d*3; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); f=f'{pre}_{i}.png'; sc.render.filepath=f; bpy.ops.render.render(write_still=True); fs+=['-i',f]
    n=len(views); subprocess.run(['ffmpeg','-v','error','-y',*fs,'-filter_complex',(''.join(f'[{i}]' for i in range(n))+f'xstack=inputs={n}:layout='+'|'.join(('0' if i%2==0 else 'w0')+'_'+('0' if i<2 else 'h0' if i<4 else 'h0+h0') for i in range(n))),'-frames:v','1',pre+'.png'])
    bpy.data.objects.remove(cam)
# 턱선: 확정 그림에서 잰 얼굴 윤곽에 맞춘다. 얼굴 가운데에서 방향(각도)마다 고르게 줄이거나 늘려 면이 울지 않게 한다
JZ=np.array([.7345,.7353,.7385,.7455,.7525,.7595,.7680,.7780,.7890,.8000]); JX=np.array([0,.0050,.0112,.0205,.0297,.0382,.0445,.0497,.0540,.0560]); JC=.800
def jaw_cur(P):                                  # 원래 얼굴의 각도마다 가장 먼 거리 (각도: 0=옆, 90도=턱)
    a=np.degrees(np.arctan2(JC-P[...,2],abs(P[...,0]))).ravel(); r=np.hypot(P[...,0],P[...,2]-JC).ravel(); g=np.arange(0,91,1.5); w=np.array([r[abs(a-q)<1.6].max() for q in g]); w[1:-1]=.5*w[1:-1]+.25*(w[:-2]+w[2:]); return g,w
def jaw(P,cur):
    P=np.array(P,float); dz=JC-P[...,2]; a=np.degrees(np.arctan2(dz,abs(P[...,0]))); t=np.linspace(0,1,400); u=np.linspace(0,1,len(JZ)); tx,tz=np.interp(t,u,JX),np.interp(t,u,JZ); ta=np.degrees(np.arctan2(JC-tz,tx)); tr=np.hypot(tx,JC-tz); i=np.argsort(ta); g=np.arange(0,91,1.); w=np.interp(g,ta[i],tr[i]); k_=np.exp(-.5*(np.arange(-6,7)/2.2)**2); w=np.convolve(np.pad(w,6,mode='reflect'),k_/k_.sum(),'valid')
    k=np.where(dz>0,1+.8*(np.interp(a,g,w)/np.interp(a,*cur)-1)*ss((a-4)/22),1); P[...,0]*=k; P[...,2]=JC-dz*k; return P
