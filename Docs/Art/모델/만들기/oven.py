import bpy, math, random, sys
from mathutils import Vector, Matrix
out, blend, mode = sys.argv[sys.argv.index('--')+1:][:3]
random.seed(4)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene; col=sc.collection
def mat(n,c,r=.75,e=0,ec=None,m=0):
    x=bpy.data.materials.new(n); x.use_nodes=True; b=x.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m
    if e: b.inputs['Emission Color'].default_value=(*(ec or c),1); b.inputs['Emission Strength'].default_value=e
    return x
# painted look: soft colour clouds, fine grain, lighter worn edges. Works in EEVEE and can be baked for Unity.
def tex(n,base,dark,light,rough=.8,grain=.12,edge=.045,bump=.35,metal=0,cloud=6):
    x=bpy.data.materials.new(n); x.use_nodes=True; nt=x.node_tree; N=nt.nodes; L=nt.links; b=N['Principled BSDF']
    b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    def nd(t,**k):
        o=N.new(t)
        for a,v in k.items(): setattr(o,a,v)
        return o
    tc=nd('ShaderNodeTexCoord'); oi=nd('ShaderNodeObjectInfo')
    mul=nd('ShaderNodeMath',operation='MULTIPLY'); L.new(oi.outputs['Random'],mul.inputs[0]); mul.inputs[1].default_value=37
    add=nd('ShaderNodeVectorMath',operation='ADD'); L.new(tc.outputs['Object'],add.inputs[0]); L.new(mul.outputs[0],add.inputs[1])
    def noise(sc,det):
        o=nd('ShaderNodeTexNoise'); o.inputs['Scale'].default_value=sc; o.inputs['Detail'].default_value=det; L.new(add.outputs[0],o.inputs['Vector']); return o.outputs[0]
    big,fine=noise(cloud,3),noise(70,2)
    r=nd('ShaderNodeValToRGB'); L.new(big,r.inputs[0]); e=r.color_ramp.elements
    e[0].position=.32; e[0].color=(*dark,1); e[1].position=.62; e[1].color=(*base,1)
    # distance to the nearest box edge = middle value of the three distances to the box sides
    at=nd('ShaderNodeAttribute',attribute_type='OBJECT',attribute_name='sz')
    ab=nd('ShaderNodeVectorMath',operation='ABSOLUTE'); L.new(tc.outputs['Object'],ab.inputs[0])
    hf=nd('ShaderNodeVectorMath',operation='SCALE'); L.new(at.outputs['Vector'],hf.inputs[0]); hf.inputs['Scale'].default_value=.5
    su=nd('ShaderNodeVectorMath',operation='SUBTRACT'); L.new(hf.outputs[0],su.inputs[0]); L.new(ab.outputs[0],su.inputs[1])
    sp=nd('ShaderNodeSeparateXYZ'); L.new(su.outputs[0],sp.inputs[0]); X,Y,Z=sp.outputs
    def m(op,a,c):
        o=nd('ShaderNodeMath',operation=op)
        for i,v in enumerate((a,c)):
            if hasattr(v,'node'): L.new(v,o.inputs[i])
            else: o.inputs[i].default_value=v
        return o.outputs[0]
    mid=m('SUBTRACT',m('SUBTRACT',m('ADD',m('ADD',X,Y),Z),m('MINIMUM',m('MINIMUM',X,Y),Z)),m('MAXIMUM',m('MAXIMUM',X,Y),Z))
    rg=nd('ShaderNodeMapRange'); L.new(m('ADD',mid,m('MULTIPLY',m('SUBTRACT',big,.5),.05)),rg.inputs[0]); rg.inputs[1].default_value=0; rg.inputs[2].default_value=edge; rg.inputs[3].default_value=.75; rg.inputs[4].default_value=0; rg.interpolation_type='SMOOTHSTEP'
    mx=nd('ShaderNodeMix',data_type='RGBA'); L.new(rg.outputs[0],mx.inputs[0]); L.new(r.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(*light,1)
    hs=nd('ShaderNodeHueSaturation'); L.new(mx.outputs[2],hs.inputs['Color'])
    L.new(m('ADD',m('ADD',.90,m('MULTIPLY',oi.outputs['Random'],.2)),m('MULTIPLY',m('SUBTRACT',fine,.5),grain*2)),hs.inputs['Value'])
    if n.startswith(('Brick','Sand','Arch')):   # soot round the fire mouth, by place in the scene: wide above, thin at the bottom
        gp=nd('ShaderNodeNewGeometry'); ps=nd('ShaderNodeSeparateXYZ'); L.new(gp.outputs['Position'],ps.inputs[0]); wx,wy,wz=ps.outputs
        def wn(sc,det):
            o=nd('ShaderNodeTexNoise'); o.inputs['Scale'].default_value=sc; o.inputs['Detail'].default_value=det; L.new(gp.outputs['Position'],o.inputs['Vector']); return m('SUBTRACT',o.outputs[0],.5)
        def ramp(v,a,c,p,q):
            o=nd('ShaderNodeMapRange'); o.interpolation_type='SMOOTHSTEP'; L.new(v,o.inputs[0])
            for i,k in enumerate((a,c,p,q)): o.inputs[i+1].default_value=k
            return o.outputs[0]
        up=m('MULTIPLY',m('MAXIMUM',m('SUBTRACT',wz,.33),0.0),.58)
        dist=m('SUBTRACT',m('SQRT',m('ADD',m('MULTIPLY',wx,wx),m('MULTIPLY',up,up)),0.0),.34)
        dist=m('ADD',dist,m('ADD',m('MULTIPLY',wn(5,3),.34),m('MULTIPLY',wn(22,2),.07)))
        so=m('MULTIPLY',m('MULTIPLY',ramp(dist,-.05,.40,.88,0),ramp(wz,.0,.62,.28,1)),ramp(wy,-.42,-.36,1,0))
        sm=nd('ShaderNodeMix',data_type='RGBA'); L.new(so,sm.inputs[0]); L.new(hs.outputs[0],sm.inputs[6]); sm.inputs[7].default_value=(.022,.014,.011,1); L.new(sm.outputs[2],b.inputs['Base Color'])
    else: L.new(hs.outputs[0],b.inputs['Base Color'])
    bp=nd('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.02
    L.new(m('ADD',m('MULTIPLY',big,.8),m('MULTIPLY',fine,.12)),bp.inputs['Height']); L.new(bp.outputs[0],b.inputs['Normal'])
    return x
BR=[tex('Brick1',(.47,.135,.042),(.35,.085,.026),(.66,.25,.10)),tex('Brick2',(.40,.105,.034),(.30,.07,.022),(.58,.20,.08)),
    tex('Brick3',(.52,.17,.055),(.40,.11,.034),(.70,.30,.13)),tex('Sand',(.58,.37,.155),(.45,.265,.10),(.74,.53,.28))]
ARCH=tex('Arch',(.62,.41,.185),(.48,.295,.12),(.77,.57,.32)); IRON=tex('Iron',(.060,.055,.056),(.036,.033,.035),(.15,.135,.125),.55,.15,.03,.4,.35,9)
MORT=mat('Mortar',(.16,.06,.03))
GLOW=mat('Ember',(1,.2,.02),e=5,ec=(1,.16,.01)); DARK=mat('Soot',(.03,.015,.01))
LOG=tex('Log',(.20,.085,.030),(.10,.038,.014),(.20,.085,.03),.9,.25,.001,1.0,0,14); LOGEND=mat('LogEnd',(.55,.30,.12),.85); LOGRING=mat('LogRing',(.33,.15,.055),.9); COAL=tex('Coal',(.075,.035,.022),(.035,.017,.012),(.12,.06,.04),.95,.2,.001,.8)
def flame(n,bot,top,e):
    x=bpy.data.materials.new(n); x.use_nodes=True; nt=x.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexCoord'); s=nt.nodes.new('ShaderNodeSeparateXYZ'); r=nt.nodes.new('ShaderNodeValToRGB')
    nt.links.new(t.outputs['Generated'],s.inputs[0]); nt.links.new(s.outputs[2],r.inputs[0]); nt.links.new(r.outputs[0],b.inputs['Emission Color'])
    r.color_ramp.elements[0].color=(*bot,1); r.color_ramp.elements[0].position=.1; r.color_ramp.elements[1].color=(*top,1); r.color_ramp.elements[1].position=.85
    b.inputs['Base Color'].default_value=(0,0,0,1); b.inputs['Roughness'].default_value=1; b.inputs['Emission Strength'].default_value=e; return x
F1=flame('Fire1',(1,.42,.03),(.95,.09,.006),1.5); F2=flame('Fire2',(1,.80,.22),(1,.42,.03),1.7)
BREAD=mat('Bread',(.55,.27,.08)); HAM=mat('Ham',(.8,.27,.25)); CHE=mat('Cheese',(1,.5,.06),.4); BG=mat('Floor',(.80,.60,.40),.95)
def box(n,size,loc,m,bev=.03,rot=None):
    s=[v/2 for v in size]; vs=[(x*s[0],y*s[1],z*s[2]) for x in(-1,1) for y in(-1,1) for z in(-1,1)]
    fs=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    if n.startswith('Brick'): vs=[tuple(c-math.copysign(random.uniform(0,.005),c) for c in v) for v in vs]   # hand-made bricks, only ever smaller
    me=bpy.data.meshes.new(n); me.from_pydata(vs,[],fs); me.materials.append(m)
    o=bpy.data.objects.new(n,me); col.objects.link(o); o.location=loc; o['sz']=[float(v) for v in size]
    if rot: o.rotation_euler=rot
    if bev:
        b=o.modifiers.new('Bevel','BEVEL'); b.width=min(bev,min(size)*.45); b.segments=3
        for p in me.polygons: p.use_smooth=True
        o.modifiers.new('WN','WEIGHTED_NORMAL')
    return o
# --- sizes (m)
HY=.62; T=.17; ZT=1.15; R=.31; A=1.0; W=2*(HY-T)-.016
CORNER=math.hypot(R+.025,(4*A+2*math.pi*R)/64-.011)   # farthest point of a turning slat from the drum axis
HX=A+CORNER+.008+T
ROWS=6; RH=ZT/ROWS
AC=(0,.33); AR=.36     # arch centre z, radius
def arch_half(z):
    if z<=AC[1]: return AR+.06
    d=(AR+.06)**2-(z-AC[1])**2
    return math.sqrt(d) if d>0 else 0
def wall_x(y,arch,ztop_rows,name):
    for r in range(ztop_rows):
        z=(r+.5)*RH; x=-HX; first=True
        while x<HX-.01:
            w=random.uniform(.34,.5); 
            if first and r%2: w=.22
            first=False
            e=min(HX,x+w)
            if HX-e<.14: e=HX
            segs=[(x,e)]
            if arch:
                h=arch_half(z-RH*.3)
                if h>0:
                    segs=[(x,min(e,-h)),(max(x,h),e)]
            for a,b in segs:
                if b-a>.05: box(name,(b-a-.007,T,RH-.007),((a+b)/2,y,z),random.choice(BR),.028)
            x=e
wall_x(-HY+T/2,True,ROWS,'BrickFront'); wall_x(HY-T/2,False,ROWS,'BrickBack')
# end walls: lower than the belt so the rolling ends are seen
for sx in(-1,1):
    for r in range(ROWS):
        n=2 if r%2 else 3; L=2*(HY-T)
        for k in range(n): box('BrickEnd',(T,L/n-.007,RH-.007),(sx*(HX-T/2),-L/2+(k+.5)*L/n,(r+.5)*RH),random.choice(BR),.028)
# mortar behind the bricks
for y in(-HY+T/2+.0,HY-T/2):
    if y>0: box('Mortar',(2*HX-.06,T-.05,ZT-.05),(0,y,ZT/2),MORT,0)
for sx in(-1,1):
    box('Mortar',(T-.05,2*HY-.2,ZT-.05),(sx*(HX-T/2),0,ZT/2),MORT,0)
    box('Mortar',(HX-AR-.12,T-.05,ZT-.05),(sx*(HX+AR+.06)/2,-HY+T/2,ZT/2),MORT,0)
box('Mortar',(2*AR+.3,T-.05,.2),(0,-HY+T/2,ZT-.12),MORT,0)
# arch stones
n=7; RI,RO=AR-.02,AR+.16
for i in range(n):   # real wedge stones: the two sides point at the arch centre
    h=math.pi/n/2; K=4; pts=[]
    for rad,g in((RI,.003),(RO,.003)):
        for k in range(K+1):
            t=-h+2*h*k/K; t=max(-h+g/rad,min(h-g/rad,t)); pts.append((rad*math.cos(t)-(RI+RO)/2,rad*math.sin(t)))
    ring=pts[:K+1]+pts[K+1:][::-1]; D=(T+.07)/2; M=len(ring)
    vs=[(p[0],-D,p[1]) for p in ring]+[(p[0],D,p[1]) for p in ring]
    fs=[tuple(range(M)),tuple(range(2*M-1,M-1,-1))]+[(j,j+M,(j+1)%M+M,(j+1)%M) for j in range(M)]
    me=bpy.data.meshes.new('ArchStone'); me.from_pydata(vs,[],fs); me.materials.append(ARCH)
    o=bpy.data.objects.new('ArchStone',me); col.objects.link(o); a=math.pi*(i+.5)/n
    o.location=(math.cos(a)*(RI+RO)/2,-HY+T/2-.03,AC[1]+math.sin(a)*(RI+RO)/2); o.rotation_euler=(0,-a,0); o['sz']=[RO-RI,2*D,2*h*(RI+RO)/2]
    b=o.modifiers.new('Bevel','BEVEL'); b.width=.022; b.segments=3; b.limit_method='ANGLE'; b.angle_limit=math.radians(40)
    for p in me.polygons: p.use_smooth=True
    o.modifiers.new('WN','WEIGHTED_NORMAL')
for sx in(-1,1):
    for k in range(2): box('ArchStone',(RO-RI,T+.07,AC[1]/2-.01),(sx*(RI+RO)/2,-HY+T/2-.03,AC[1]*(k+.5)/2),ARCH,.03)
box('Hearth',(2*RI+.02,.10,.07),(0,-HY+.04,.035),BR[1],.02)
# inside
box('FirePit',(2*HX-2*T,2*HY-2*T,.04),(0,0,.02),DARK,0)
box('FirePit',(2*AR+.1,.22,.04),(0,-.50,.02),DARK,0)
box('FireBack',(1.0,.04,.46),(0,.1,.23),DARK,0)
for sx in(-1,1): box('EmberBed',(.36,W,.02),(sx*(HX-T-.19),0,.22),GLOW,0)
box('EmberGlow',(2*A,W-.06,.02),(0,0,ZT-.17),GLOW,0)
def cyl(nm,r,h,loc,rot,m,r2=None,v=20):
    bpy.ops.mesh.primitive_cone_add(vertices=v,radius1=r,radius2=r if r2 is None else r2,depth=h,location=loc,rotation=rot)
    o=bpy.context.object; o.name=nm; o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth=len(p.vertices)==4 or r2 is not None
    return o
for i in range(26):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=random.uniform(.022,.042),location=(random.uniform(-.3,.3),random.uniform(-.47,-.2),.05)); o=bpy.context.object; o.name='Coal'; o.data.materials.append(COAL); o.scale.z=.7
for i,(x,an,z,tl) in enumerate([(-.235,.70,.11,78),(-.105,.28,.135,74),(.105,-.28,.135,74),(.235,-.70,.11,78)]):
    o=cyl('Log',.058,.36,(x,-.36,z-.03),(math.radians(tl),0,an),LOG,v=14)
    o.modifiers.new('B','BEVEL').width=.008
    q=o.matrix_basis if False else Matrix.LocRotScale(o.location,o.rotation_euler,None)
    for rr,mm,k in((.050,LOGEND,.001),(.036,LOGRING,.002),(.030,LOGEND,.003),(.016,LOGRING,.004),(.010,LOGEND,.005)):
        for sg in(1,-1):
            d=cyl('LogFace',rr,.002,q@Vector((0,0,sg*(.18+k))),o.rotation_euler,mm,v=14)
flames=[]
for i,(x,h,m) in enumerate([(-.22,.26,F1),(-.12,.36,F1),(0,.43,F1),(.12,.37,F1),(.22,.27,F1),(-.15,.22,F2),(-.04,.30,F2),(.07,.28,F2),(.17,.20,F2)]):
    W0=.085 if m is F1 else .055; pr=[(0,.0),(.10,.62),(.26,1.0),(.45,.86),(.64,.52),(.82,.22),(1,0)]; SG=10
    vs=[]; fs=[]; bend=random.uniform(-.05,.05)
    for zz,rr in pr:
        for k in range(SG): a=2*math.pi*k/SG; vs.append((math.cos(a)*W0*rr+bend*zz*zz,math.sin(a)*W0*.6*rr,zz*h))
    for r_ in range(len(pr)-1):
        for k in range(SG): fs.append((r_*SG+k,r_*SG+(k+1)%SG,(r_+1)*SG+(k+1)%SG,(r_+1)*SG+k))
    me=bpy.data.meshes.new('Flame'); me.from_pydata(vs,[],fs); me.materials.append(m)
    for p in me.polygons: p.use_smooth=True
    o=bpy.data.objects.new('Flame',me); col.objects.link(o); o.location=(x,-.33 if m is F1 else -.42,.11); o.modifiers.new('S','SUBSURF').levels=1; flames.append((o,i))
# --- belt: slats on a stadium loop, all parallel to the drum axis
P=4*A+2*math.pi*R; N=32; pitch=P/N; CZ=ZT-.035-R
def at(s):
    s%=P
    if s<2*A: return(-A+s,CZ+R,0.0)
    s-=2*A
    if s<math.pi*R: t=s/R; return(A+math.sin(t)*R,CZ+math.cos(t)*R,t)
    s-=math.pi*R
    if s<2*A: return(A-s,CZ-R,math.pi)
    s-=2*A; t=s/R; return(-A-math.sin(t)*R,CZ-math.cos(t)*R,math.pi+t)
slats=[box('Slat',(pitch-.022,W,.05),(0,0,0),IRON,.014) for _ in range(N)]
for sx in(-1,1): cyl('Drum',R-.03,W-.02,(sx*A,0,CZ),(math.pi/2,0,0),DARK,v=40)
def sandwich():
    e=bpy.data.objects.new('Sandwich',None); col.objects.link(e)
    for o in(box('BreadSlice',(.40,.50,.085),(0,0,.045),BREAD,.04),box('HamSlice',(.42,.50,.03),(0,0,.10),HAM,.014,(0,0,.06)),box('CheeseSlice',(.36,.44,.035),(0,0,.13),CHE,.016,(0,0,-.1))): o.parent=e
    return e
step=6*pitch; sw=[sandwich() for _ in range(3)]
FR=90
def pose(f):
    t=1-(f-1)/FR   # the belt runs right to left: meat -> vegetables
    for i,o in enumerate(slats):
        x,z,a=at(i*pitch+t*step); o.location=(x,0,z); o.rotation_euler=(0,a,0)
    for i,o in enumerate(sw):
        x=-1.5*step+(i+t)*step; o.location=(x,0,CZ+R+.025)
        k=max(0,min(1,(.86-abs(x))/.16)); o.scale=(k,)*3 if k>0.01 else (.001,)*3
    for o,i in flames: o.scale=(1,1,1+.16*math.sin(2*math.pi*(3*t+i*.37)))
for f in range(1,FR+1):
    pose(f)
    for o in slats: o.keyframe_insert('location',frame=f); o.keyframe_insert('rotation_euler',frame=f)
    for o in sw: o.keyframe_insert('location',frame=f); o.keyframe_insert('scale',frame=f)
    for o,_ in flames: o.keyframe_insert('scale',frame=f)
sc.frame_end=FR; sc.render.fps=25
# --- stage
box('Ground',(30,30,.02),(0,0,-.01),BG,0)
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,.88,.74,1); w.node_tree.nodes['Background'].inputs[1].default_value=.5
def light(t,loc,e,c,size=3,target=(0,0,.5)):
    l=bpy.data.lights.new(t,t); l.energy=e; l.color=c; o=bpy.data.objects.new(t,l); col.objects.link(o); o.location=loc
    if t=='AREA': l.size=size
    o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); return o
light('AREA',(-2.5,-3,4.5),175,(1,.90,.78)); light('AREA',(3.5,-1,3),60,(1,.82,.66))
light('POINT',(0,-.46,.30),9,(1,.4,.1)); 
for sx in(-1,1): light('POINT',(sx*1.15,0,.36),9,(1,.35,.08))
cam=bpy.data.cameras.new('Cam'); co=bpy.data.objects.new('Cam',cam); col.objects.link(co); co.location=(1.4,-3.75,3.5); cam.lens=47
co.rotation_euler=(Vector((0,-.05,.58))-co.location).to_track_quat('-Z','Y').to_euler(); sc.camera=co
sc.render.engine='BLENDER_EEVEE' ; sc.view_settings.view_transform='Standard'
sc.render.resolution_x,sc.render.resolution_y=960,720
sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=blend)
if mode=='still':
    sc.frame_set(38); sc.render.filepath=out; bpy.ops.render.render(write_still=True)
else:
    sc.render.image_settings.media_type='VIDEO'; sc.render.image_settings.file_format='FFMPEG'
    sc.render.ffmpeg.format='MPEG4'; sc.render.ffmpeg.codec='H264'; sc.render.ffmpeg.constant_rate_factor='HIGH'
    sc.render.filepath=out; bpy.ops.render.render(animation=True)
