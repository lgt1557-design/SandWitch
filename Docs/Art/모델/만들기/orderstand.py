# 주문대: blender -b -P orderstand.py -- <출력 폴더> <저장할 .blend> <stand|lineup>
import os,sys
HERE=os.path.dirname(os.path.abspath(__file__)); exec(compile(open(os.path.join(HERE,'counter.py'),encoding='utf-8').read(),'counter.py','exec'))
random.seed(11)
PAPER=tex('Paper',(.86,.67,.40),(.78,.57,.31),(.62,.39,.17),.9,.05,.012,.15,0,9)
INKPOT=tex('InkPot',(.070,.045,.034),(.040,.026,.020),(.16,.10,.07),.38,.06,.001,.15,0,12); INKTOP=mat('InkLiquid',(.012,.010,.018),.12)
FEATHER=tex('Feather',(.84,.74,.58),(.74,.61,.44),(.90,.82,.68),.85,.08,.001,.10,0,16); SHAFT=mat('FeatherShaft',(.62,.45,.26),.6); NIB=mat('FeatherNib',(.10,.07,.05),.5)
# --- sizes (m): x = width, -y = towards the customer, z = up
X,H=.75,2.0              # half width, height
SZ,ST_,SY=1.0,.09,-.56   # writing shelf: top height, thickness, front edge
BY=-.30                  # front of the recessed box
MW,MH,MZ=1.16,.6525,1.43 # menu picture (16:9) and its centre height
def menu_mat():
    x=bpy.data.materials.new('MenuBoard'); x.use_nodes=True; nt=x.node_tree; b=nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.85
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(os.path.join(HERE,'..','주문대_메뉴판.png')); nt.links.new(t.outputs[0],b.inputs['Base Color']); return x
def stand(ox=0,oy=0):
    root=bpy.data.objects.new('OrderStand',None); col.objects.link(root); B=lambda n,s,l,m,b=.014,r=None: wbox(n,s,l,m,b,r,root)
    # back panel: one thick block with a flat top
    for sx in(-1,1): B('BackPost',(.13,.22,H-.20),(sx*(X-.085),.11,(H-.20)/2),W1,.018)
    B('TopBeam',(2*X-.04,.22,.204),(0,.11,H-.102),W1,.022)
    B('MidBeam',(2*X-.30,.20,.14),(0,.11,SZ+.03),W1,.012)
    n=8; pw=(2*X-.30)/n
    for k in range(n): B('BackPlank',(pw-.006,.04,1.72),(-X+.15+pw*(k+.5),.185,.97),random.choice((W1,W2)),.008)
    o=box('Liner',(2*X-.28,.03,1.70),(0,.13,.97),INSIDE,0); o.parent=root
    # menu: its own flat object, so the picture can be swapped
    me=bpy.data.meshes.new('MenuBoard'); a,b=MW/2+.004,MH/2+.004; me.from_pydata([(-a,0,-b),(a,0,-b),(a,0,b),(-a,0,b)],[],[(0,1,2,3)]); uv=me.uv_layers.new()
    for i,c in enumerate(((0,0),(1,0),(1,1),(0,1))): uv.data[i].uv=c
    me.materials.append(menu_mat()); o=bpy.data.objects.new('MenuBoard',me); col.objects.link(o); o.parent=root; o.location=(0,.006,MZ)
    f=.062
    for sz in(-1,1): B('MenuFrame',(MW+2*f+.012,.065,f),(0,-.008,MZ+sz*(MH+f)/2),W2,.016)
    for sx in(-1,1): B('MenuFrame',(f,.060,MH-.004),(sx*(MW+f)/2,-.006,MZ),W2,.016)
    # writing shelf, with its underside slanting back to the box
    B('Shelf',(2*X+.05,-SY-.002,ST_),(0,SY/2,SZ-ST_/2),W1,.024)
    t=SZ-ST_+.004; wedge=[(SY+.07,t),(-.01,t),(-.01,t-.23),(BY,t-.23)]
    prism('ShelfWedge',wedge,0,2*X-.22,W2,root)['gs']=[.07,1.,1.]   # grain runs across
    for sx in(-1,1): prism('ShelfBracket',[(SY+.045,t),(-.01,t),(-.01,t-.26),(BY-.022,t-.26)],sx*(X-.085),.10,W1,root)
    # recessed box
    for sx in(-1,1):
        B('Post',(.11,.11,.70),(sx*(X-.085),BY+.045,.35),W1,.016)
        for k in range(2): B('SidePlank',(.04,.104,.60),(sx*(X-.075),-.158+.106*k,.37),random.choice((W1,W2)),.008)
    n=7; pw=(2*X-.28)/n
    for k in range(n): B('Plank',(pw-.006,.04,.62),(-X+.14+pw*(k+.5),BY+.035,.38),random.choice((W1,W2)),.008)
    o=box('Liner',(2*X-.22,.27,.66),(0,BY+.170,.35),INSIDE,0); o.parent=root
    B('BaseRail',(2*X+.03,.075,.12),(0,BY-.012,.06),W1,.018)
    for sx in(-1,1): B('BaseRail',(.075,.29,.12),(sx*(X-.0225),BY+.171,.06),W1,.018); B('BaseFoot',(.16,.265,.135),(sx*(X-.065),.11,.0675),W1,.02)
    root.location=(ox,oy,0); props(root); return root
# --- props: every piece is its own object standing on z = 0 of its own origin
def sheet(i,p,w=.30,d=.225,h=.0045):
    K=7; pts=[]
    for (x0,y0),(x1,y1) in(((-1,-1),(1,-1)),((1,-1),(1,1)),((1,1),(-1,1)),((-1,1),(-1,-1))):
        for k in range(K): t=k/K; pts.append(((x0+(x1-x0)*t)*w/2+random.uniform(-.0022,.0022),(y0+(y1-y0)*t)*d/2+random.uniform(-.0022,.0022)))
    M=len(pts); lift=random.uniform(.2,.9); z=lambda x,y:.010*lift*max(0,x/w+y/d-.55)
    vs=[(x,y,z(x,y)) for x,y in pts]+[(x,y,h+z(x,y)) for x,y in pts]+[(0,0,0),(0,0,h)]
    fs=[(2*M,(j+1)%M,j) for j in range(M)]+[(2*M+1,M+j,M+(j+1)%M) for j in range(M)]+[(j,(j+1)%M,M+(j+1)%M,M+j) for j in range(M)]
    return meshobj(f'Paper_{i}',vs,fs,PAPER,p,False,0,(w,d,9.))
def props(root):
    ps=bpy.data.objects.new('PaperStack',None); col.objects.link(ps); ps.parent=root; ps.location=(-.36,-.29,SZ); ps.rotation_euler=(0,0,.10)
    for i in range(9):
        o=sheet(i+1,ps); o.location=(random.uniform(-.007,.007),random.uniform(-.007,.007),i*.0056); o.rotation_euler=(0,0,random.uniform(-.045,.045))
    pot=lathe('InkPot',[(.044,0),(.058,.006),(.066,.026),(.064,.050),(.048,.068),(.032,.076),(.029,.086),(.040,.092),(.043,.101),(.039,.108),(.029,.108),(.025,.098),(.024,.084)],(.50,-.27,SZ),INKPOT,root,24)
    lathe('InkLiquid',[(.0245,.0845),(.0245,.0855)],(0,0,0),INKTOP,pot,18)
    q=bpy.data.objects.new('Quill',None); col.objects.link(q); q.parent=root; q.location=(.493,-.27,SZ+.030); q.rotation_mode='XYZ'; q.rotation_euler=(.10,.36,-.15)
    L_=.43; bend=lambda t:.055*t*t
    tube('QuillShaft',[(bend(t)*1.,0,t*L_) for t in(0,.25,.5,.75,.97)],.0046,SHAFT,q)
    tube('QuillNib',[(0,0,-.004),(bend(.1),0,.1*L_)],.0054,NIB,q)
    # vane: two soft leaf halves, each split by a few notches
    for sd in(-1,1):
        K=30; T0=.30; pts=[]
        for k in range(K+1):
            u=k/K; t=T0+(1.0-T0)*u; wd=.052*(math.sin(math.pi*min(1,u*.93+.07))**.62)*(1-.25*u); wd*=1 if sd>0 else .82
            if k in((9,17) if sd>0 else (13,22)): wd*=.60
            pts.append((bend(t),t*L_,wd))
        vs=[];D=.0035
        for s_ in(-1,1):
            for cx,cz,wd in pts: vs+=[(cx,s_*D,cz),(cx+sd*wd*.6,s_*D*.8+.006*wd/.05,cz+wd*.42),(cx+sd*wd,s_*D*.35+.016*wd/.05,cz+wd*.75)]
        J=K+1; I=lambda s_,k,c:(s_*J+k)*3+c; fs=[]
        for k in range(K):
            for c in(0,1): a=(I(0,k,c),I(0,k,c+1),I(0,k+1,c+1),I(0,k+1,c)); b=(I(1,k,c),I(1,k+1,c),I(1,k+1,c+1),I(1,k,c+1)); fs+=[a,b] if sd>0 else [a[::-1],b[::-1]]
            e=(I(0,k,2),I(1,k,2),I(1,k+1,2),I(0,k+1,2)); fs.append(e if sd>0 else e[::-1])
        for k,r in((0,1),(K,0)):
            for c in(0,1): a=(I(0,k,c),I(1,k,c),I(1,k,c+1),I(0,k,c+1)); fs.append(a if r==(sd>0) else a[::-1])
        meshobj('QuillVane',vs,fs,FEATHER,q)
def tris(): dg=bpy.context.evaluated_depsgraph_get(); return sum((lambda m:(m.calc_loop_triangles(),len(m.loop_triangles))[1])(o.evaluated_get(dg).to_mesh()) for o in sc.objects if o.type=='MESH' and o.name!='Ground')
def bounds(root):
    bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); c=[o.matrix_world@Vector(v) for o in root.children_recursive if o.type=='MESH' for v in o.evaluated_get(dg).bound_box]
    return [round(max(v[i] for v in c)-min(v[i] for v in c),3) for i in range(3)]
if mode=='stand':
    r=stand(); light('AREA',(-2.5,-3.4,4.5),185,(1,.90,.78),3,(0,0,1)); light('AREA',(3.5,-1.5,3),60,(1,.82,.66),3,(0,0,1))
    sc.render.resolution_x=sc.render.resolution_y=1024
    look((1.75,-4.3,3.3),(0,-.14,.97),66); bpy.ops.wm.save_as_mainfile(filepath=blend)
    print('SIZE',bounds(r),'TRIS',tris()); shot('6_전체.png')
    look((0,-5.4,2.3),(0,0,1.0),72); shot('6_정면.png'); look((-5.0,-1.2,2.3),(0,-.15,1.0),72); shot('6_옆.png')
    look((.35,-1.75,1.95),(.08,-.22,1.06),48); shot('6_소품.png')
elif mode=='lineup':   # next to the approved counter and oven, all at 1 unit = 1 m
    stand(5.75); counter('meat',3.06)
    with bpy.data.libraries.load(os.path.join(HERE,'..','화덕_질감.blend')) as (a,b): b.objects=[n for n in a.objects if not n.startswith(('Ground','Cam','AREA'))]
    for o in b.objects: col.objects.link(o)
    light('AREA',(-2,-4,5.5),260,(1,.90,.78),5,(1,0,.5)); light('AREA',(5,-4,5.5),260,(1,.90,.78),5,(5,0,.8)); light('AREA',(9,-1,3.5),80,(1,.82,.66),3,(5,0,.8))
    sc.render.resolution_x,sc.render.resolution_y=1600,800; look((2.6,-8.2,4.2),(2.6,0,.75),36); shot('6_라인업.png',38)
