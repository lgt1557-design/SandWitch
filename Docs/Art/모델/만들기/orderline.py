import os,sys
HERE=os.path.dirname(os.path.abspath(__file__)); exec(compile(open(os.path.join(HERE,'counter.py'),encoding='utf-8').read(),'counter.py','exec'))
video=mode=='order'; random.seed(7)
# as long as both counters plus the oven. Half a wheel turn = one pin step, so pins always meet the two wheel slots
ZR,RR,KL,TOTAL=1.9,.018,13,9.13; R=(TOTAL-.04)/(KL*math.pi+2); ST=math.pi*R; L=KL*ST; N=2*KL+2; PER=N*ST; S0=.30; USED=KL
ROPE=tex('Rope',(.60,.385,.17),(.45,.265,.10),(.60,.385,.17),.9,.22,.001,.5,0,60); WIRE=mat('Wire',(.10,.09,.085),.4,m=.5); INK=mat('Ink',(.13,.07,.04),.9)
PIN=tex('WoodPin',(.50,.205,.062),(.36,.130,.036),(.68,.34,.13),.65,.12,.012,.25,0,28)
PAPER=tex('Paper',(.86,.67,.40),(.78,.57,.31),(.62,.39,.17),.9,.05,.012,.15,0,9)
def at(s):   # front strand runs right -> left, back strand returns; yaw keeps each pin facing outwards
    s%=PER
    if s<L: return(L/2-s,-R,0.)
    s-=L
    if s<math.pi*R: t=s/R; return(-L/2-math.sin(t)*R,-math.cos(t)*R,-t)
    s-=math.pi*R
    if s<L: return(-L/2+s,R,-math.pi)
    s-=L; t=s/R; return(L/2+math.sin(t)*R,math.cos(t)*R,-math.pi-t)
# rope: three twisted strands on a straight length, bent onto the loop by a curve so it can really travel
cu=bpy.data.curves.new('RopePath','CURVE'); cu.dimensions='3D'; sp=cu.splines.new('POLY'); K=1200; sp.points.add(K-1); sp.use_cyclic_u=True
for i,q in enumerate(sp.points): x,y,_=at(i*PER/K); q.co=(x,y,0,1)
cp=bpy.data.objects.new('RopePath',cu); col.objects.link(cp); cp.location.z=ZR
TW=170; SM=9; A=TW*SM; G=5; vs=[];fs=[]
for st in range(3):
    b=len(vs)
    for i in range(A+1):
        ph=2*math.pi*(i/SM+st/3); cy,cz=math.cos(ph)*RR*.50,math.sin(ph)*RR*.50
        for g in range(G): a=2*math.pi*g/G+ph; vs.append((i*PER/A,cy+math.cos(a)*RR*.56,cz+math.sin(a)*RR*.56))
    for i in range(A):
        for g in range(G): fs.append((b+i*G+g,b+i*G+(g+1)%G,b+(i+1)*G+(g+1)%G,b+(i+1)*G+g))
rope=meshobj('Rope',vs,fs,ROPE); rope.location.z=ZR; md=rope.modifiers.new('Path','CURVE'); md.object=cp; md.deform_axis='POS_X'
# stands
for sx in(-1,1):
    x=sx*L/2; e=bpy.data.objects.new('Stand',None); col.objects.link(e); e.location=(x,0,0)
    wbox('StandPost',(.085,.085,ZR-.06),(0,0,(ZR-.06)/2),W1,.014,None,e); wbox('StandFoot',(.16,.62,.07),(0,0,.035),W2,.016,None,e); wbox('StandFoot',(.44,.15,.06),(0,0,.032),W1,.016,None,e)
    for sy in(-1,1): wbox('StandBrace',(.05,.05,.34),(0,sy*.135,.18),W2,.01,(sy*.72,0,0),e)
    w=bpy.data.objects.new('Wheel',None); col.objects.link(w); w.parent=e; w.location=(0,0,ZR)
    def disc(r,z0,z1):   # disc with two slots, so the inner leg of a pin can pass
        hw,dp=.036,R-.080; a0=math.asin(hw/r); pl=[]
        for c in(-math.pi/2,math.pi/2):
            pl+=[(math.cos(c+a0+(math.pi-2*a0)*k/18)*r,math.sin(c+a0+(math.pi-2*a0)*k/18)*r) for k in range(19)]; sg=1 if c<0 else -1; pl+=[(hw*sg,dp*sg),(-hw*sg,dp*sg)]
        M=len(pl); o=meshobj('WheelDisc',[(x_,y_,z0) for x_,y_ in pl]+[(x_,y_,z1) for x_,y_ in pl],[tuple(range(M))[::-1],tuple(range(M,2*M))]+[(j,(j+1)%M,(j+1)%M+M,j+M) for j in range(M)],W1,w,True,.004,(9,9,9),(1.,1.,1.))
    disc(R-.004,.019,.034); disc(R-.004,-.034,-.019); disc(R-RR,-.019,.019)
    lathe('WheelHub',[(.06,.03),(.058,.046),(.045,.056),(.015,.060)],(0,0,0),WB,w,18); 
    e['w']=sx; (globals().setdefault('wheels',[])).append(w)
# used slips drop into a small tub at the counter end
XE=at(S0+(USED-1)*ST)[0]
tub=bpy.data.objects.new('SlipTub',None); col.objects.link(tub); tub.location=(XE+.0,-R-.10,0)
lathe('TubWall',[(.175,.0),(.215,.36),(.215,.375),(.197,.375),(.160,.03),(.02,.03)],(0,0,0),W2,tub,20)['gs']=[1.,1.,.07]
for z,r in((.07,.190),(.29,.213)): lathe('TubHoop',[(r,z-.016),(r+.006,z-.012),(r+.008,z+.012),(r+.002,z+.016),(r-.004,z)],(0,0,0),WIRE,tub,20,flat=True)
def paper(p,w=.27,h=.35):
    nx,nz=12,16; vs=[];fs=[]; sd=random.uniform(0,9)
    for j in range(nz+1):
        for i in range(nx+1):
            u,v=i/nx,j/nz; x=(u-.5)*w; z=-v*h
            if i in(0,nx): x+=.0035*math.sin(v*31+sd)+random.uniform(-.0006,.0006)
            if j in(0,nz): z+=.0035*math.sin(u*27+sd)+random.uniform(-.0006,.0006)
            vs.append((x,-.010*v*v+.0015*math.sin(u*3+sd)*v,z+h/2))
    for j in range(nz):
        for i in range(nx): q=j*(nx+1)+i; fs.append((q,q+nx+1,q+nx+2,q+1))
    o=meshobj('Slip',vs,fs,PAPER,p,True,0,(w,.004,h)); o.location=(0,0,-h/2+.018); so=o.modifiers.new('So','SOLIDIFY'); so.thickness=.004
    for k in range(3):
        z=.055-.062*k; wl=(.17,.165,.15)[k]; pts=[(-.085+wl*t/7,-.0042-.010*(.5-z/h)**2,z+.004*math.sin(t*2.1+k*1.7)+.0012*t) for t in range(8)]; ln=tube('SlipLine',pts,.0028,INK,o)
    return o
pins=[]
for i in range(N):
    e=bpy.data.objects.new(f'Pin_{i}',None); col.objects.link(e); sw=bpy.data.objects.new(f'Sway_{i}',None); col.objects.link(sw); sw.parent=e
    legs=[]; PZ=.050
    for sx in(-1,1):   # one leg in front of the paper, one behind; each turns about the spring
        lp=bpy.data.objects.new(f'PinLegPivot_{i}_{"front" if sx<0 else "back"}',None); col.objects.link(lp); lp.parent=sw; lp.location.z=PZ; legs.append(lp)
        poly=[(-.064,.142),(-.026,.146),(-.004,.050),(-.019,.018),(-.021,.0),(-.019,-.018),(-.005,-.034),(-.004,-.080),(-.030,-.080),(-.043,-.02),(-.045,.02)]; poly=[(a if sx<0 else -a,b-PZ) for a,b in poly]
        M=len(poly); D=.024; vs=[(-D,a,b) for a,b in poly]+[(D,a,b) for a,b in poly]; fs=[tuple(range(M)),tuple(range(2*M-1,M-1,-1))]+[(j,j+M,(j+1)%M+M,(j+1)%M) for j in range(M)]
        o=meshobj('PinLeg',vs,fs,PIN,lp,True,.005,(.048,.5,.5),(1.,1.,.07))
        Y=lambda v:v*-sx; tube('PinWire',[(.0275,Y(0),0),(.0275,Y(-.030),-.018),(.026,Y(-.0475),-.034),(.0,Y(-.0485),-.035),(-.026,Y(-.0475),-.034),(-.0275,Y(-.030),-.018),(-.0275,Y(0),0)],.0038,WIRE,lp)
        import bmesh; bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for sx in(-1,1): tube('PinSpring',[(sx*.0285,math.cos(k*math.pi/4)*.013,PZ+math.sin(k*math.pi/4)*.013) for k in range(8)],.0042,WIRE,sw,closed=True)
    ps=[]
    if i<USED:
        for k,(an,dy) in enumerate(((.02,-.009),(.12,.001),(.21,.011))):
            h=bpy.data.objects.new(f'SlipPivot_{i}_{k}',None); col.objects.link(h); h.parent=sw; h.location=(.004-.006*k,dy,-.060); paper(h); ps.append((h,an,random.uniform(.8,1.2)))
    pins.append((e,sw,ps,legs))
MOVE,FR=32,90
def opened(t,a,b): return .26*max(0,min(1,(t-a)/4,(b-t)/6))
def ease(m): return m*m*(3-2*m)
for f in range(1,FR+2):
    t=f-1; m=min(1,t/MOVE); go=ease(m); tau=max(0,t-MOVE)/25
    sway=-.15*math.sin(2*math.pi*m)*(.75+.25*m) if t<MOVE else .20*math.exp(-3.2*tau)*math.sin(9*tau)*min(1,(1.9-tau)/.4)
    rope.location.x=go*ST; rope.keyframe_insert('location',index=0,frame=f)
    for w in wheels: w.rotation_euler.z=-math.pi*(S0/ST+go); w.keyframe_insert('rotation_euler',index=2,frame=f)
    for i,(e,sw,ps,legs) in enumerate(pins):
        if i in(0,USED-1):
            op=opened(t,MOVE+5,MOVE+26) if i==0 else opened(t,MOVE+6,MOVE+30)
            for lp,sg in zip(legs,(-1,1)): lp.rotation_euler.x=sg*op; lp.keyframe_insert('rotation_euler',index=0,frame=f)
        x,y,yaw=at(S0+(i-1+go)*ST); e.location=(x,y,ZR); e.rotation_euler.z=yaw; sw.rotation_euler.y=sway*.45*(1 if y<0 else -1)
        e.keyframe_insert('location',frame=f); e.keyframe_insert('rotation_euler',index=2,frame=f); sw.keyframe_insert('rotation_euler',index=1,frame=f)
        for k,(h,an,amp) in enumerate(ps):
            base=h.get('b') or list(h.location); h['b']=base; loc=list(base); rot=an+sway*amp*.7; sc_=1.; tilt=0
            if i==0:
                q=(t-MOVE-9-k*3)/7; sc_=0.001 if q<=0 else (1. if q>=1 else 1+2.2*(q-1)**3+1.2*(q-1)**2)
            if i==USED-1:
                q=max(0,t-MOVE-10-k*3)/25
                if q>0:
                    d=5.2*q*q; loc=[base[0]+.02*math.sin(9*q),base[1]-min(.10,.35*q),base[2]-min(d,1.55)]; rot=an*(1-min(1,q*2))+.16*math.sin(11*q); tilt=.25*math.sin(8*q); left=1.55-d
                    sc_=1 if left>.25 else max(.001,left/.25)
            h.location=loc; h.rotation_euler=(tilt,rot,0); h.scale=(sc_,)*3
            for c in('location','rotation_euler','scale'): h.keyframe_insert(c,frame=f)
box('Backdrop',(40,.02,20),(0,7,9),BG,0)
light('AREA',(-2.5,-3.5,4.8),190,(1,.90,.78),3,(0,0,1.4)); light('AREA',(3.5,-1.5,3.4),75,(1,.82,.66),3,(0,0,1.4))
sc.frame_end=FR
if mode.startswith('full'):   # with the counters and the oven in front, as the player sees them
    sh=bpy.data.objects.new('MakingLine',None); col.objects.link(sh); sh.location.y=-1.15; old=set(col.objects)
    counter('meat',3.06); counter('veg',-3.06)
    with bpy.data.libraries.load(os.path.join(HERE,'..','화덕_질감.blend')) as (a,b): b.objects=[n for n in a.objects if not n.startswith(('Ground','Cam','AREA'))]
    for o in b.objects: col.objects.link(o)
    for o in set(col.objects)-old:
        if not o.parent: o.parent=sh
    light('AREA',(-5,-5,5.5),190,(1,.90,.78),5); light('AREA',(3,-5,5.5),150,(1,.90,.78),5)
    sc.render.resolution_x,sc.render.resolution_y=1600,800; V=((0,-10.4,4.6),(0,-.3,.95),34)
    look(*V); bpy.ops.wm.save_as_mainfile(filepath=blend); shot('full.png',52)
else:
    light('AREA',(-4.6,-3,4.2),70,(1,.90,.78),3,(-3.6,0,1.4)); V=((-2.3,-3.0,2.35),(-3.15,0,1.22),34)
    look(*V); bpy.ops.wm.save_as_mainfile(filepath=blend); shot('ol_end.png',30); shot('ol_drop.png',47)
    look((-3.55,-1.35,2.02),(XE+.10,-R,1.80),46); shot('ol_open.png',42); shot('ol_close.png',8)
    look((-2.75,-.75,1.98),(XE,-R,1.84),50); shot('ol_open_side.png',42)
    look((-5.3,-1.1,2.7),(-L/2,0,1.88),55); shot('ol_wheel.png',14)
print('TRIS',sum((lambda m:(m.calc_loop_triangles(),len(m.loop_triangles))[1])(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()) for o in sc.objects if o.type=='MESH'))
if not mode.endswith('still'):
    look(*V); sc.render.resolution_x,sc.render.resolution_y=(1280,640) if mode=='full' else (960,720)
    sc.render.image_settings.media_type='VIDEO'; sc.render.image_settings.file_format='FFMPEG'; sc.render.ffmpeg.format='MPEG4'; sc.render.ffmpeg.codec='H264'; sc.render.ffmpeg.constant_rate_factor='HIGH'; sc.render.filepath=P_(mode+'.mp4'); bpy.ops.render.render(animation=True)
