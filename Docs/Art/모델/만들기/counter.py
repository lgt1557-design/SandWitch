import os
HERE=os.path.dirname(os.path.abspath(__file__)); src=open(HERE+'/oven.py',encoding='utf-8').read(); src=src[:src.index('def arch_half')]; src=src[:src.rindex('# --- sizes')] if '# --- sizes' in src else src
# wood: same painted look, but the pattern is stretched along each piece ('gs' = squeeze per axis)
src=src.replace("    def noise(sc,det):\n        o=nd('ShaderNodeTexNoise'); o.inputs['Scale']","    P=add.outputs[0]\n    if n.startswith('Wood'):\n        ga=nd('ShaderNodeAttribute',attribute_type='OBJECT',attribute_name='gs'); gm=nd('ShaderNodeVectorMath',operation='MULTIPLY'); L.new(P,gm.inputs[0]); L.new(ga.outputs['Vector'],gm.inputs[1]); P=gm.outputs[0]\n    def noise(sc,det):\n        o=nd('ShaderNodeTexNoise'); o.inputs['Distortion'].default_value=.6 if n.startswith('Wood') else 0; o.inputs['Scale']",1).replace("L.new(add.outputs[0],o.inputs['Vector']); return o.outputs[0]","L.new(P,o.inputs['Vector']); return o.outputs[0]",1)
exec(src)
W1=tex('Wood1',(.36,.125,.036),(.225,.068,.018),(.56,.25,.09),.7,.14,.03,.30,0,17)
W2=tex('Wood2',(.32,.108,.031),(.20,.060,.016),(.51,.22,.08),.7,.14,.03,.30,0,17)
WT=tex('WoodTray',(.43,.170,.054),(.30,.105,.031),(.62,.30,.115),.7,.12,.018,.25,0,22)
WL=tex('WoodLid',(.39,.145,.044),(.27,.088,.025),(.58,.27,.10),.7,.12,.022,.28,0,20)
WB=tex('WoodBoard',(.66,.40,.175),(.53,.29,.11),(.80,.56,.30),.65,.10,.03,.2,0,15)
def food(n,c,d=None,r=.5,cl=30,g=.05): return tex(n,c,d or tuple(v*.8 for v in c),c,r,g,.001,.12,0,cl)
def par(o,p):
    if p: o.parent=p
    return o
def wbox(n,size,loc,m,bev=.014,rot=None,p=None):
    o=box(n,size,loc,m,bev,rot); k=max(range(3),key=lambda i:size[i]); o['gs']=[.07 if i==k else 1. for i in range(3)]; return par(o,p)
def meshobj(n,vs,fs,m,p=None,smooth=True,bev=0,sz=None,gs=(1.,1.,1.)):
    me=bpy.data.meshes.new(n); me.from_pydata(vs,[],fs); me.update(); ms=m if isinstance(m,(list,tuple)) else [m]
    for q in ms: me.materials.append(q)
    for q in me.polygons: q.use_smooth=smooth
    o=bpy.data.objects.new(n,me); col.objects.link(o); o['sz']=list(sz or (0.,0.,0.)); o['gs']=list(gs)
    if bev:
        b=o.modifiers.new('Bevel','BEVEL'); b.width=bev; b.segments=2; b.limit_method='ANGLE'; b.angle_limit=math.radians(40); o.modifiers.new('WN','WEIGHTED_NORMAL')
    return par(o,p)
def prism(n,poly,x,t,m,p):
    M=len(poly); vs=[(x-t/2,a,b) for a,b in poly]+[(x+t/2,a,b) for a,b in poly]
    ys=[a for a,_ in poly]; cz=sum(b for _,b in poly)/M
    return meshobj(n,vs,[tuple(range(M))[::-1],tuple(range(M,2*M))]+[(j,(j+1)%M,(j+1)%M+M,j+M) for j in range(M)],m,p,True,.012,(9,9,9),(1.,1.,.07))
def lathe(n,prof,loc,m,p,seg=18,sx=1,sy=1,rot=None,wave=0,wn=0,flat=False):
    vs=[];fs=[]
    for r,z in prof:
        for k in range(seg):
            a=2*math.pi*k/seg; w=1+(wave*math.sin(wn*a) if wn else 0); vs.append((math.cos(a)*r*w*sx,math.sin(a)*r*w*sy,z))
    for i in range(len(prof)-1):
        for k in range(seg): fs.append((i*seg+k,i*seg+(k+1)%seg,(i+1)*seg+(k+1)%seg,(i+1)*seg+k))
    if not flat: fs+= [tuple(range(seg))[::-1],tuple(range((len(prof)-1)*seg,len(prof)*seg))]
    o=meshobj(n,vs,fs,m,p); o.location=loc
    if rot: o.rotation_mode='ZYX'; o.rotation_euler=rot   # spin first, then tilt
    return o
def slice_(n,r,h,loc,m,p,tilt=0,rim=None):
    e=min(h*.35,.005); pr=[(r-e,0),(r,e),(r,h-e),(r-e,h)]; o=lathe(n,pr,loc,m,p,20,rot=(tilt,0,random.uniform(0,6)))
    if rim: q=lathe(n+'Rim',[(r+.003,.001),(r+.005,h*.3),(r+.005,h*.7),(r+.003,h-.0015)],(0,0,0),rim,o,20)
    return o
def blob(n,s,loc,m,p,sub=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=1); o=bpy.context.object; o.name=n; o.data.materials.append(m); o.location=loc; o.scale=s; o.rotation_euler=[random.uniform(0,3) for _ in range(3)]; o['sz']=[0.,0.,0.]
    for q in o.data.polygons: q.use_smooth=True
    return par(o,p)
def tube(n,pts,r,m,p,flat=1,closed=False):
    c=bpy.data.curves.new(n,'CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=2; c.resolution_u=3; c.use_fill_caps=True
    s=c.splines.new('BEZIER'); s.bezier_points.add(len(pts)-1); s.use_cyclic_u=closed
    for b,q in zip(s.bezier_points,pts): b.co=q; b.handle_left_type=b.handle_right_type='AUTO'
    t=bpy.data.objects.new('tmp',c); col.objects.link(t); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t)
    me.materials.clear(); me.materials.append(m)
    for q in me.polygons: q.use_smooth=True
    o=bpy.data.objects.new(n,me); col.objects.link(o); o['sz']=[0.,0.,0.]; return par(o,p)
def swirl(n,m,p):
    lathe(n,[(.02,0),(.085,0),(.090,.012),(.086,.022),(.06,.026)],(0,0,F),m,p,20,1,1.02)
    pr=[(.080*(1-t)+.0015,.018+.050*t**1.15+.0085*abs(math.sin(math.pi*3*t))) for t in (i/24 for i in range(25))]; lathe(n,pr,(0,0,F),m,p,22)
# --- ingredients, in bin space: x across, y up the slope, z out of the bin. F = bin floor
DEPTH=.125; FILL=float(os.environ.get('FILL','0')); F=-DEPTH+FILL   # bin depth, and how high the food is piled from the floor
def stack(n,r,h,k,m,p,rim=None,dx=0,y0=.045,dy=.030):
    for i in range(k): slice_(n,r,h,(dx+random.uniform(-.004,.004),y0-i*dy,F+.012+i*h*.8),m,p,.16,rim)
def ham(p):
    stack('Ham',.070,.012,4,food('HamPink',(.86,.36,.36),(.78,.28,.29)),p,food('HamEdge',(.70,.20,.20)),y0=.028,dy=.016)
def turkey(p): stack('Turkey',.070,.012,4,food('TurkeyMeat',(.86,.62,.42),(.78,.52,.33)),p,food('TurkeyEdge',(.62,.34,.16)),y0=.028,dy=.016)
def salami(p):
    a=tex('SalamiMeat',(.62,.10,.07),(.85,.50,.42),(.62,.10,.07),.5,.05,.001,.1,0,75); r=food('SalamiEdge',(.42,.07,.05))
    for sx in(-1,1): stack('Salami',.043,.010,5,a,p,r,sx*.042,.048,.024)
def pepperoni(p):
    a=tex('PepperoniMeat',(.50,.050,.022),(.72,.21,.10),(.50,.05,.022),.45,.10,.001,.1,0,95); rim=food('PepperoniEdge',(.30,.025,.013)); pc=food('Peppercorn',(.10,.03,.015))
    for i,(x,y) in enumerate([(-.056,.056),(0,.06),(.056,.056),(-.052,.005),(.004,.008),(.056,.0),(-.054,-.05),(.0,-.046),(.054,-.052),(-.027,.03),(.03,-.02),(-.026,-.024)]): (lambda o:[blob('Peppercorn',(.0032,.0026,.0012),(math.cos(t)*r,math.sin(t)*r,.0085),pc,o,1) for t,r in((.4,.018),(2.1,.012),(3.6,.021),(5.2,.015))])(slice_('Pepperoni',.030,.0085,(x,y,F+.016+.008*(i//3)+.002*(i%3)),a,p,.20,rim))
def bacon(p):
    a=food('BaconMeat',(.50,.075,.04),(.38,.05,.028)); b=food('BaconFat',(.90,.58,.38))
    for s in range(3):
        x0=-.057+s*.057; wd=(.013,.007,.012,.006,.012); x=x0-.025
        for j,w in enumerate(wd):
            vs=[];fs=[];K=22
            for k in range(K+1):
                v=-.088+.176*k/K; z=F+.034+.012*math.sin(k*.95+s*1.4); bx=.004*math.sin(k*.7+s)
                vs+=[(x+bx,v,z),(x+w+bx,v,z),(x+w+bx,v,z-.011),(x+bx,v,z-.011)]
            for k in range(K):
                for q in range(4): fs.append((k*4+q,k*4+(q+1)%4,k*4+4+(q+1)%4,k*4+4+q))
            fs+=[(0,3,2,1),(K*4,K*4+1,K*4+2,K*4+3)]
            meshobj('Bacon',vs,fs,b if j%2 else a,p); x+=w
def cheese(n,c,k,h,p):
    m=food(n+'Mat',c,tuple(v*.93 for v in c),.4)
    for i in range(k): o=box(n,(.150,.140,h),(random.uniform(-.005,.005),.018-.014*i,F+.012+i*h*1.1),m,.005,(.10,0,random.uniform(-.07,.07))); o.parent=p
def american(p): cheese('American',(1,.66,.13),4,.011,p)
def cheddar(p): cheese('Cheddar',(.96,.38,.035),3,.016,p)
def mound(n,m,p): lathe(n,[(.02,0),(.084,0),(.088,.018),(.075,.034),(.045,.046),(.01,.050)],(0,0,F),m,p,18)
def scatter(n,ms,k,s,p,cube=False):
    for i in range(k):
        a=random.uniform(0,6.28); r=.078*math.sqrt((i+.5)/k); z=F+.050-.026*(r/.078)**2; sz=s*random.uniform(.75,1.25); m=ms[i%len(ms)]
        if cube: o=box(n,(sz*1.6,sz*1.5,sz*1.3),(math.cos(i*2.4)*r,math.sin(i*2.4)*r,z),m,.004,[random.uniform(0,3) for _ in range(3)]); o.parent=p
        else: blob(n,(sz*1.4,sz,sz*.8),(math.cos(i*2.4)*r,math.sin(i*2.4)*r,z),m,p,1)
def tuna(p):
    a=food('TunaMeat',(.80,.53,.38),(.68,.40,.27),.6); mound('Tuna',a,p); scatter('TunaFlake',[a,food('TunaMeat2',(.88,.66,.50))],26,.013,p)
def eggmayo(p):
    mound('EggMayo',food('EggMayoMix',(.98,.80,.36),None,.4),p); scatter('EggBit',[food('EggWhite',(.97,.93,.83)),food('EggYolk',(1,.60,.08))],18,.011,p,True)
def lettuce(p):
    ms=[food('Lettuce1',(.26,.56,.06),(.16,.42,.03),.5,22),food('Lettuce2',(.40,.68,.12),(.26,.54,.06),.5,22)]
    for i in range(6):
        n=48; rs=(.006,.026,.046,.060); vs=[];fs=[]
        for j,r in enumerate(rs):
            for k in range(n): a=2*math.pi*k/n; q=(j/3)**2; vs.append((math.cos(a)*r*(1+.10*q*math.sin(5*a+i)),math.sin(a)*r*(1+.1*q*math.sin(7*a+i)),q*(.015*math.sin(9*a+i*2)+.006)))
        for j in range(3):
            for k in range(n): fs.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
        fs.append(tuple(range(n))[::-1]); o=meshobj('Lettuce',vs,fs,ms[i%2],p); o.modifiers.new('So','SOLIDIFY').thickness=.004
        o.location=[(-.022,.034,F+.022),(.024,.030,F+.028),(-.018,-.030,F+.034),(.024,-.032,F+.040),(0,.008,F+.047),(.004,-.016,F+.055)][i]; o.rotation_euler=(random.uniform(-.1,.1),random.uniform(-.1,.1),i)
def tomato(p):
    a=food('TomatoFlesh',(.84,.075,.035),(.74,.05,.025),.35); r=food('TomatoSkin',(.66,.03,.015),None,.3); s=food('TomatoSeed',(.96,.42,.13),None,.35)
    for i,(x,y) in enumerate([(-.034,.040),(.036,.036),(-.036,-.018),(.034,-.020),(0,-.034)]):
        o=slice_('Tomato',.049,.013,(x,y,F+.014+i*.009),a,p,.12,r)
        for k in range(5): an=k*2*math.pi/5; b=blob('TomatoSeed',(.012,.0075,.002),(math.cos(an)*.029,math.sin(an)*.029,.0128),s,o,1); b.rotation_euler=(0,0,an)
def green(n,c,c2,rim,p,rr=.037):
    a=food(n+'In',c,c2,.4,45); r=food(n+'Skin',rim,None,.4); s=food(n+'Seed',tuple(min(1,v*1.25) for v in c))
    for i,(x,y) in enumerate([(-.048,.054),(.002,.056),(.050,.050),(-.046,.004),(.006,.006),(.050,-.002),(-.044,-.046),(.008,-.046),(.050,-.052)]):
        o=slice_(n,rr,.011,(x,y,F+.016+.007*(i//3)+.004*(i%3)),a,p,.22,r)
        for k in range(6): an=k*math.pi/3; b=blob(n+'Seed',(.0065,.003,.0014),(math.cos(an)*.016,math.sin(an)*.016,.0110),s,o,1); b.rotation_euler=(0,0,an)
def cucumber(p): green('Cucumber',(.66,.82,.40),(.54,.74,.30),(.07,.27,.035),p)
def pickle(p): green('Pickle',(.48,.50,.085),(.38,.41,.05),(.20,.23,.02),p,.034)
def onion(p):
    a=food('OnionWhite',(.90,.76,.86),(.82,.62,.78),.35); b=food('OnionSkin',(.45,.09,.36),None,.35)
    for i,(x,y,R) in enumerate([(-.034,.036,.048),(.038,.034,.044),(-.032,-.034,.045),(.036,-.032,.048),(0,.0,.050),(-.030,.036,.027),(.038,-.030,.028),(0,0,.029)]):
        o=lathe('Onion',[(R-.011,0),(R-.002,0),(R-.002,.012),(R-.011,.012),(R-.011,0)],(x,y,F+.014+.006*i),a,p,22,rot=(random.uniform(-.2,.2),random.uniform(-.2,.2),0)); o.data.polygons[-1].select=True
        import bmesh; bm=bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[f for f in bm.faces if len(f.verts)>4],context='FACES'); bm.to_mesh(o.data); bm.free()
        lathe('OnionSkin',[(R-.002,.0005),(R+.001,.003),(R+.001,.009),(R-.002,.0115)],(0,0,0),b,o,22); q=o.children[0]
        bm=bmesh.new(); bm.from_mesh(q.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if len(f.verts)>4],context='FACES'); bm.to_mesh(q.data); bm.free()
def pepper(p):
    ms=[food('PepperGreen',(.10,.42,.035),(.06,.32,.02),.3),food('PepperGreen2',(.17,.52,.06),(.10,.42,.035),.3)]
    for i in range(22):
        a0=random.uniform(0,6.28); R=random.uniform(.024,.034); q=i/21; x=(-.042,.0,.042)[i%3]+random.uniform(-.01,.01); y=-.050+.10*((i*5)%22)/21
        pts=[(max(-.078,min(.078,x+math.cos(a0+t)*R-math.cos(a0+1.5)*R*.6)),max(-.076,min(.076,y+math.sin(a0+t)*R*.9-math.sin(a0+1.5)*R*.6)),F+.016+.034*q+.004*math.sin(3*t)) for t in (0,.8,1.6,2.4,3.1)]; tube('Pepper',pts,.0072,ms[i%2],p)
def mayo(p): swirl('Mayo',food('MayoMat',(.96,.89,.70),(.92,.83,.62),.3),p)
def bbq(p): swirl('BBQ',food('BBQMat',(.20,.042,.018),(.15,.03,.013),.25),p)
def chilli(p):
    swirl('SweetChilli',food('ChilliMat',(.86,.13,.025),(.76,.08,.018),.22),p); s=food('ChilliSeed',(1,.72,.30))
    for i in range(9): an=i*2.4; r=.03+.045*(i/9); blob('ChilliSeed',(.004,.0026,.002),(math.cos(an)*r,math.sin(an)*r,F+.066-.5*r),s,p,1)
ZONES={'meat':dict(Q=ham,W=turkey,E=bacon,A=american,S=cheddar,D=tuna,Z=eggmayo,X=pepperoni,C=salami),
       'veg':dict(Q=lettuce,W=tomato,E=cucumber,A=pickle,S=onion,D=pepper,Z=mayo,X=bbq,C=chilli)}
KEYS=[['Q','W','E','R','T','Y','U','I','O','P','LeftBracket','RightBracket'],['A','S','D','F','G','H','J','K','L','Semicolon','Quote'],['Z','X','C','V','B','N','M','Comma','Period','Slash']]; OFF=(0,.25,.75)
PX,PV=.2225,.232
def counter(zone,ox):
    root=bpy.data.objects.new('Counter_'+zone,None); col.objects.link(root); B=lambda n,s,l,m,b=.014,r=None: wbox(n,s,l,m,b,r,root)
    X=1.45; BT=1.125
    # cutting board: three glued strips between two end caps
    for i in range(3): B('Board',(2*X-.06,.188,.085),(0,.125+.19*i,BT-.0425),WB,.012)
    for sx in(-1,1): B('BoardEnd',(.085,.575,.092),(sx*(X+.012),.315,BT-.0445),WB,.016)
    # sides and back
    for sx in(-1,1):
        prism('Side',[(-.50,.10),(.56,.10),(.56,1.035),(.075,1.035),(-.50,.46)],sx*(X-.075),.05,W2,root)
        B('SlopeRail',(.075,.80,.075),(sx*(X-.055),-.235,.775),W1,.014,(math.pi/4,0,0))
        for y in(-.515,.535): B('Post',(.13,.13,.50 if y<0 else 1.03),(sx*(X-.05),y,.25 if y<0 else .515),W1,.016); B('Foot',(.175,.175,.12),(sx*(X-.05),y,.06),W1,.02)
        B('SideRail',(.06,.95,.09),(sx*(X-.035),.01,.145),W1); B('SideRail',(.06,.95,.08),(sx*(X-.035),.01,.45),W1)
    n=12; pw=(2*X-.26)/n
    for k in range(n):
        x=-X+.13+pw*(k+.5); B('Plank',(pw-.006,.04,.34),(x,-.50,.30),random.choice((W1,W2)),.008); B('BackPlank',(pw-.006,.04,.90),(x,.545,.58),random.choice((W1,W2)),.008)
    for y in(-.47,.515): o=box('Liner',(2*X-.2,.015,.36 if y<0 else .9),(0,y,.28 if y<0 else .56),INSIDE,0); o.parent=root
    B('BaseRail',(2*X-.2,.075,.095),(0,-.525,.15),W1); B('BackRail',(2*X-.2,.06,.095),(0,.56,.15),W1)
    B('FrontLip',(2*X+.07,.135,.105),(0,-.545,.495),W1,.02)
    # slope: local y runs up the slope, local z points out to the player
    sl=bpy.data.objects.new('Slope',None); col.objects.link(sl); sl.parent=root; sl.location=(0,-.235,.790); sl.rotation_euler=(math.pi/4,0,0)
    o=box('SlopeBase',(2*X-.16,.80,.02),(0,0,-DEPTH-.065),INSIDE,0); o.parent=sl
    S=lambda n,s,l,m,b=.008: wbox(n,s,l,m,b,None,sl)
    for i in range(4): S('RowBar',(2*X-.18,.022,.07),(0,(1.5-i)*PV,-.030),W1,.006)
    for sgn in(1,-1): S('RowBar',(2*X-.18,.05,.07),(0,sgn*(1.5*PV+.036),-.032),W2,.006)
    x0=-6*PX; bins={}
    for r,row in enumerate(KEYS):
        y=(1-r)*PV; a=x0+OFF[r]*PX; b=a+len(row)*PX; E=X-.092
        for lo,hi in((-E,a),(b,E)):
            if hi-lo>.02: S('RowFill',(hi-lo-.004,PV-.024,.06),((lo+hi)/2,y,-.036),W2,.006)
        for k,key in enumerate(row):
            e=bpy.data.objects.new(f'Bin_{zone}_{key}',None); col.objects.link(e); e.parent=sl; e.location=(a+(k+.5)*PX,y,.016); e.empty_display_size=.03; bins[key]=e
            w,h,d,t=(PX-.010)/2,(PV-.030)/2,DEPTH+.022,.013; i1,i2=w-t,h-t; fl=-DEPTH
            q=lambda X_,Y_,z:[(-X_,-Y_,z),(X_,-Y_,z),(X_,Y_,z),(-X_,Y_,z)]
            vs=q(w,h,-d)+q(w,h,0)+q(i1,i2,0)+q(i1*.95,i2*.95,fl); fs=[(3,2,1,0),(12,13,14,15)]
            for c in(0,4,8): fs+=[(c+j,c+(j+1)%4,c+4+(j+1)%4,c+4+j) for j in range(4)]
            meshobj('Tray',vs,fs,WT,e,True,.005,(2*w,2*h,2*d),(.12,1.,1.))
            if key in ZONES[zone]: ZONES[zone][key](e)
            else:   # not unlocked yet: a lid that can be lifted off in the game
                ld=bpy.data.objects.new(f'Lid_{zone}_{key}',None); col.objects.link(ld); ld.parent=e; ld.empty_display_size=.03
                wbox('Lid',(2*w-.003,2*h-.003,.024),(0,0,.007),WL,.009,None,ld)
                lathe('LidKnob',[(.011,.015),(.010,.024),(.019,.031),(.021,.038),(.017,.045),(.006,.048)],(0,0,0),W1,ld,14)
    root.location.x=ox; return bins
INSIDE=mat('Inside',(.06,.025,.012),.95)
def lunch(x,y):
    e=bpy.data.objects.new('SandwichProp',None); col.objects.link(e); pr=lambda r:[(r*.9,0),(r,.02),(r*1.02,.045),(r*.96,.07),(r*.8,.085)]
    for o in(box('BreadSlice',(.40,.40,.075),(0,0,.038),BREAD,.035),box('HamSlice',(.43,.41,.024),(0,0,.088),HAM,.011,(0,0,.06)),box('CheeseSlice',(.36,.36,.024),(0,0,.111),CHE,.011,(0,0,-.1))): o.parent=e
    e.location=(x,y,1.125); return e
def light(t,loc,e,c,size=3,target=(0,0,.5)):
    l=bpy.data.lights.new(t,t); l.energy=e; l.color=c; o=bpy.data.objects.new(t,l); col.objects.link(o); o.location=loc
    if t=='AREA': l.size=size
    o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); return o
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes['Background']; bg.inputs[0].default_value=(1,.88,.74,1); bg.inputs[1].default_value=.5
box('Ground',(40,40,.02),(0,0,-.01),BG,0)
cam=bpy.data.cameras.new('Cam'); co=bpy.data.objects.new('Cam',cam); col.objects.link(co); sc.camera=co
def look(loc,t,l): co.location=loc; cam.lens=l; co.rotation_euler=(Vector(t)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.resolution_x,sc.render.resolution_y=1200,900; sc.render.fps=25
P_=lambda n: os.path.join(out,n)
def shot(n,f=1): sc.frame_set(f); sc.render.image_settings.media_type='IMAGE'; sc.render.image_settings.file_format='PNG'; sc.render.filepath=P_(n); bpy.ops.render.render(write_still=True)
def press(bins,keys,start=8,gap=9):
    for i,k in enumerate(keys):
        o=bins[k]; f=start+i*gap; up=.016
        for df,z in((0,up),(2,up-.030),(4,up-.030),(8,up+.003),(10,up)): o.location.z=z; o.keyframe_insert('location',index=2,frame=f+df)
    return start+len(keys)*gap+14
if mode in ZONES:
    bins=counter(mode,0); lunch(.1,.315)
    light('AREA',(-2.5,-3,4.5),175,(1,.90,.78)); light('AREA',(3.5,-1,3),60,(1,.82,.66))
    sc.frame_end=press(bins,['Q','W','E','A','S','D','Z','X','C'])
    look((1.1,-3.9,3.1),(0,-.02,.60),46); bpy.ops.wm.save_as_mainfile(filepath=blend)
    shot(mode+'_all.png'); look((-.55,-1.7,2.05),(-.78,-.2,.80),46); shot(mode+'_close.png')
    if mode=='meat':
        look((-.50,-2.0,2.1),(-.72,-.2,.80),44); sc.render.resolution_x,sc.render.resolution_y=960,720
        sc.render.image_settings.media_type='VIDEO'; sc.render.image_settings.file_format='FFMPEG'; sc.render.ffmpeg.format='MPEG4'; sc.render.ffmpeg.codec='H264'; sc.render.ffmpeg.constant_rate_factor='HIGH'; sc.render.filepath=P_('press.mp4'); bpy.ops.render.render(animation=True)
        sc.render.resolution_x=1200; sc.render.resolution_y=900; shot('press_w.png',8+9+3)
    print('TRIS',sum((lambda m:(m.calc_loop_triangles(),len(m.loop_triangles))[1])(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()) for o in sc.objects if o.type=='MESH'))
elif mode=='line':
    counter('meat',3.06); counter('veg',-3.06)   # seen by the player: meat right, vegetables left
    with bpy.data.libraries.load(os.path.join(HERE,'..','화덕_질감.blend')) as (a,b): b.objects=[n for n in a.objects if not n.startswith(('Ground','Cam','AREA'))]
    for o in b.objects: col.objects.link(o)
    light('AREA',(-5,-4,5.5),330,(1,.90,.78),5); light('AREA',(3,-4,5.5),260,(1,.90,.78),5); light('AREA',(7.5,-1,3.5),80,(1,.82,.66))
    sc.frame_end=90; sc.render.resolution_x,sc.render.resolution_y=1600,700
    look((0,-8.6,5.2),(0,0,.42),31); bpy.ops.wm.save_as_mainfile(filepath=blend); shot('line.png',38)
