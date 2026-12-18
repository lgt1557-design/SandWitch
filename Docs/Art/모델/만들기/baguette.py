# 바게트 샌드위치: blender -b -P baguette.py -- <출력 폴더> <저장할 .blend> <stages|counter|oven>
# 펼친 바게트: 위 빵(TopHalf)에 고기→치즈, 아래 빵(BottomHalf)에 양상추→토마토→오이→피클→피망→양파→올리브→할라피뇨→소스, 마지막에 위 빵이 덮인다
import os,sys
HERE=os.path.dirname(os.path.abspath(__file__)); exec(compile(open(os.path.join(HERE,'counter.py'),encoding='utf-8').read(),'counter.py','exec'))
random.seed(5)
L,HW,TH,BH=.62,.090,.080,.054      # loaf length, half width, height of the top and bottom halves
CRUST=tex('Crust',(.80,.40,.095),(.64,.27,.050),(.80,.40,.095),.72,.16,.001,.30,0,16); CRUMB=tex('Crumb',(.93,.76,.47),(.86,.66,.36),(.93,.76,.47),.9,.10,.001,.45,0,40)
def paint_cuts():   # scoring cuts show the paler inside: blended by a 'cut' value stored on the loaf
    nt=CRUST.node_tree; b=nt.nodes['Principled BSDF']; src=b.inputs['Base Color'].links[0].from_socket
    at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name='cut'; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'
    nt.links.new(at.outputs['Fac'],mx.inputs[0]); nt.links.new(src,mx.inputs[6]); mx.inputs[7].default_value=(.95,.70,.34,1); nt.links.new(mx.outputs[2],b.inputs['Base Color'])
paint_cuts()
# 맛있어 보이게(2026-12-18, 시안 5·6번): 채도를 올리고, 촉촉한 재료는 거칠기를 낮춰 윤기를 준다
HAMM,HAME=food('HamPink',(.95,.36,.40),(.86,.27,.32),.32),food('HamEdge',(.72,.16,.19),None,.35); AMER=food('AmericanMat',(1,.63,.06),(.96,.55,.04),.28)
LET=food('Lettuce1',(.30,.66,.05),(.14,.46,.02),.55,22); MAYO=food('MayoMat',(.98,.92,.74),(.94,.86,.64),.12)
def bevel(o,w=.0022):   # 가장자리를 둥글게
    b=o.modifiers.new('Round','BEVEL'); b.width=w; b.segments=2; b.limit_method='ANGLE'; return o
taper=lambda u:max(0,1-abs(u)**3.0)**.52
def half(n,top,p,mats=None):
    K,J=(150,20) if top else (60,10); vs=[];cut=[];H=TH if top else BH
    for i in range(K+1):
        u=-1+2*i/K; u=math.copysign(abs(u)**.86,u); r=max(.02,taper(u)); x=u*L/2
        for j in range(J+1):
            a=math.pi*j/J; y=-math.cos(a)*HW*r; s=math.sin(a); z=H*(s**(.80 if top else .55))*(r**(.75 if top else .45)); c=0
            if top:
                for k in range(4):   # four slanted cuts, thin at both ends
                    d=x-(-.195+.13*k)-.62*y; w=.0165*max(0,1-(abs(y+.008)/.068)**2.2)
                    if w>0: c=max(c,min(1,max(0,(w-abs(d))/.009)))
                    z+=.0035*math.exp(-((abs(d)-.027)/.013)**2)*s*r
                c*=min(1,s*4); z-=.0055*c
            vs.append((x,y,z if top else -z)); cut.append(c)
    M=J+1; fs=[]
    for i in range(K):
        for j in range(J): f=(i*M+j,(i+1)*M+j,(i+1)*M+j+1,i*M+j+1); fs.append(f if top else f[::-1])
        f=(i*M,i*M+J,(i+1)*M+J,(i+1)*M); fs.append(f if top else f[::-1])      # the sliced face
    for i in(0,K): f=tuple(i*M+j for j in range(M)); fs.append(f if (i==0)==top else f[::-1])
    o=meshobj(n,vs,fs,mats or [CRUST,CRUMB],p,True,0,(9.,9.,9.)); me=o.data
    at=me.attributes.new('cut','FLOAT','POINT'); at.data.foreach_set('value',cut)
    ed=me.attributes.new('edge','FLOAT','POINT'); ed.data.foreach_set('value',[min(1,max(0,1-abs(v[2])/.040)*.75+max(0,abs(v[0])/(L/2)-.72)*2.2) for v in vs])
    import bmesh; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    for f in bm.faces:
        if len(f.verts)==4 and abs(f.normal.z)>.999 and all(abs(v.co.z)<1e-6 for v in f.verts): f.material_index=1; f.smooth=False
    bm.to_mesh(me); bm.free(); me.set_sharp_from_angle(angle=math.radians(50)); return o
def roast(m,n,c,lo,hi,scale,amt,rough=None,edge=False):   # toasted copy of a material: browned patches, stronger where 'edge' is high
    q=m.copy(); q.name=n; nt=q.node_tree; b=nt.nodes['Principled BSDF']; s=b.inputs['Base Color']; src=s.links[0].from_socket if s.links else None
    N=nt.nodes.new; tc=N('ShaderNodeTexCoord'); no=N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=scale; no.inputs['Detail'].default_value=3; nt.links.new(tc.outputs['Object'],no.inputs['Vector'])
    mr=N('ShaderNodeMapRange'); mr.interpolation_type='SMOOTHSTEP'; mr.inputs[1].default_value=lo; mr.inputs[2].default_value=hi; mr.inputs[4].default_value=amt; f=no.outputs[0]
    if edge:
        at=N('ShaderNodeAttribute'); at.attribute_name='edge'; mu=N('ShaderNodeMath'); mu.operation='MULTIPLY_ADD'; mu.inputs[1].default_value=.30; nt.links.new(at.outputs['Fac'],mu.inputs[0]); nt.links.new(f,mu.inputs[2]); f=mu.outputs[0]
    nt.links.new(f,mr.inputs[0]); mx=N('ShaderNodeMix'); mx.data_type='RGBA'; nt.links.new(mr.outputs[0],mx.inputs[0])
    if src: nt.links.new(src,mx.inputs[6])
    else: mx.inputs[6].default_value=s.default_value
    mx.inputs[7].default_value=(*c,1); nt.links.new(mx.outputs[2],s)
    if rough is not None:
        for l in list(b.inputs['Roughness'].links): nt.links.remove(l)
        b.inputs['Roughness'].default_value=rough
    return q
def toast(m,n,stops,scale,edge_w):   # 빵 굽기: 작은 자국(잡음 크기 scale)이 노릇 → 황갈 → 갈색으로 단계적으로. 가장 진한 곳도 검정이 아닌 갈색. 'edge'(위쪽·양 끝)일수록 더 구워진다
    q=m.copy(); q.name=n; nt=q.node_tree; b=nt.nodes['Principled BSDF']; s=b.inputs['Base Color']; src=s.links[0].from_socket if s.links else None
    N=nt.nodes.new; tc=N('ShaderNodeTexCoord'); no=N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=scale; no.inputs['Detail'].default_value=4; no.inputs['Roughness'].default_value=.55
    nt.links.new(tc.outputs['Object'],no.inputs['Vector'])
    at=N('ShaderNodeAttribute'); at.attribute_name='edge'
    mu=N('ShaderNodeMath'); mu.operation='MULTIPLY_ADD'; mu.inputs[1].default_value=edge_w; nt.links.new(at.outputs['Fac'],mu.inputs[0]); nt.links.new(no.outputs['Fac'],mu.inputs[2])
    rp=N('ShaderNodeValToRGB'); r=rp.color_ramp; r.interpolation='B_SPLINE'
    while len(r.elements)>1: r.elements.remove(r.elements[-1])
    r.elements[0].position,r.elements[0].color=stops[0]
    for p,c in stops[1:]: e=r.elements.new(p); e.color=c
    nt.links.new(mu.outputs[0],rp.inputs[0])
    mx=N('ShaderNodeMix'); mx.data_type='RGBA'; nt.links.new(rp.outputs['Alpha'],mx.inputs[0])
    if src: nt.links.new(src,mx.inputs[6])
    else: mx.inputs[6].default_value=s.default_value
    nt.links.new(rp.outputs['Color'],mx.inputs[7]); nt.links.new(mx.outputs[2],s); return q
CS=[(.30,(.86,.50,.16,0)),(.48,(.84,.48,.14,.55)),(.62,(.70,.34,.08,.85)),(.78,(.52,.22,.05,.95)),(.92,(.38,.15,.04,1))]; BS=[(.40,(.94,.72,.38,0)),(.58,(.90,.62,.28,.55)),(.76,(.78,.46,.17,.85)),(.92,(.62,.32,.10,1))]
CRUST_T=toast(CRUST,'CrustToasted',CS,30,.45); CRUMB_T=toast(CRUMB,'CrumbToasted',BS,26,.40)
# 통밀 바게트 (2026-12-18 사용자 선택, 시안 9번 C): 진한 갈색 + 작은 겨 점 + 위 빵 윗면에 귀리 조각
def cuts(m,c):   # 칼집 속은 밝은 색 (paint_cuts와 같은 방식)
    nt=m.node_tree; b=nt.nodes['Principled BSDF']; src=b.inputs['Base Color'].links[0].from_socket
    at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name='cut'; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'
    nt.links.new(at.outputs['Fac'],mx.inputs[0]); nt.links.new(src,mx.inputs[6]); mx.inputs[7].default_value=(*c,1); nt.links.new(mx.outputs[2],b.inputs['Base Color'])
def specks(m,c,scale,th):   # 작은 겨 점: 잡음의 높은 곳만 진한 갈색
    nt=m.node_tree; b=nt.nodes['Principled BSDF']; src=b.inputs['Base Color'].links[0].from_socket; N=nt.nodes.new
    tc=N('ShaderNodeTexCoord'); no=N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=scale; no.inputs['Detail'].default_value=1; nt.links.new(tc.outputs['Object'],no.inputs['Vector'])
    mr=N('ShaderNodeMapRange'); mr.inputs[1].default_value=th; mr.inputs[2].default_value=th+.03; nt.links.new(no.outputs['Fac'],mr.inputs[0])
    mx=N('ShaderNodeMix'); mx.data_type='RGBA'; nt.links.new(mr.outputs[0],mx.inputs[0]); nt.links.new(src,mx.inputs[6]); mx.inputs[7].default_value=(*c,1); nt.links.new(mx.outputs[2],b.inputs['Base Color'])
darker=lambda st,k:[(p,(c[0]*k,c[1]*k*.95,c[2]*k*.9,c[3])) for p,c in st]
WCRUST=tex('WheatCrust',(.56,.29,.11),(.43,.20,.07),(.56,.29,.11),.74,.18,.001,.32,0,16); cuts(WCRUST,(.80,.58,.32)); WCRUMB=tex('WheatCrumb',(.80,.63,.42),(.70,.53,.33),(.80,.63,.42),.9,.12,.001,.45,0,40)
specks(WCRUMB,(.42,.25,.11),150,.70); specks(WCRUST,(.32,.16,.06),120,.74)
BREADS={'white':(CRUST,CRUMB,CRUST_T,CRUMB_T),'wheat':(WCRUST,WCRUMB,toast(WCRUST,'WheatCrustToasted',darker(CS,.74),30,.45),toast(WCRUMB,'WheatCrumbToasted',darker(BS,.80),26,.40))}
BREAD='white'; OAT=food('Oat',(.92,.82,.62),(.84,.72,.50),.6)
def use_bread(kind):   # 빵 종류 바꾸기: 뒤에 만드는 빵·이음 껍질이 이 재질을 쓴다
    global BREAD,CRUST,CRUMB,CRUST_T,CRUMB_T; BREAD=kind; CRUST,CRUMB,CRUST_T,CRUMB_T=BREADS[kind]
def oats(bt):   # 위 빵 껍질 위에 납작한 귀리 조각 (빵의 자기 좌표: 자른 면 z=0, 껍질이 +z)
    rs=random.getstate(); random.seed(4)
    for k in range(70):
        u=random.uniform(-.82,.82); a=random.uniform(.35,2.8); r=taper(u); x=math.copysign(abs(u)**.86,u)*L/2
        o=blob('OatFlake',(.0065,.0042,.0011),(x,-math.cos(a)*HW*r,TH*(math.sin(a)**.80)*(r**.75)+.0008),OAT,bt,1); o.rotation_euler=(-(a-math.pi/2)*.9,0,random.uniform(0,3.14))
    random.setstate(rs)
HAM_T=roast(HAMM,'HamGrilled',(.80,.30,.16),.50,.70,14,.55,.26); HAME_T=roast(HAME,'HamGrilledEdge',(.50,.12,.05),.35,.60,30,.80,.28)   # 구우면 분홍 위에 노릇한 반점만 (회갈색이 되지 않게)
MELT=food('AmericanMelted',(1,.55,.04),(.98,.46,.03),.10); MELT=roast(MELT,'AmericanMeltedSpots',(.78,.27,.02),.60,.74,34,.60,.10)
def patch(n,out,zf,t,m,p,rim=None,rings=6,c=None):   # thin sheet: outline (x,y) seen from above, height zf(x,y)
    M=len(out); cx,cy=c or (sum(a for a,_ in out)/M,sum(b for _,b in out)/M); vs=[]
    for dz in(t,0):
        vs.append((cx,cy,zf(cx,cy)+dz))
        for i in range(1,rings+1):
            for x,y in out: X=cx+(x-cx)*i/rings; Y=cy+(y-cy)*i/rings; vs.append((X,Y,zf(X,Y)+dz))
    S=1+rings*M; fs=[];ix=lambda s,i,k: s*S+1+(i-1)*M+k%M
    for s in(0,1):
        q=[(s*S,ix(s,1,k),ix(s,1,k+1)) for k in range(M)]+[(ix(s,i,k),ix(s,i+1,k),ix(s,i+1,k+1),ix(s,i,k+1)) for i in range(1,rings) for k in range(M)]; fs+=q if s==0 else [f[::-1] for f in q]
    nb=len(fs); fs+=[(ix(0,rings,k),ix(1,rings,k),ix(1,rings,k+1),ix(0,rings,k+1)) for k in range(M)]
    o=meshobj(n,vs,fs,[m,rim or m],p)
    for f in o.data.polygons[nb:]: f.material_index=1
    o.data.set_sharp_from_angle(angle=math.radians(55)); return o
def rounded(pts,r,seg=5,sub=3):   # polygon with rounded corners and extra points along the sides
    out=[];M=len(pts)
    for i in range(M):
        a,b,c=Vector(pts[i-1]),Vector(pts[i]),Vector(pts[(i+1)%M]); u=(a-b).normalized(); v=(c-b).normalized(); p0,p1=b+u*r,b+v*r
        for k in range(seg+1): q=k/seg; out.append(tuple(p0*(1-q)**2+b*2*q*(1-q)+p1*q*q))
        n2=c+(b-c).normalized()*r
        for k in range(1,sub+1): out.append(tuple(p1.lerp(n2,k/(sub+1))))
    return out
def layer(root,n,z=0):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.parent=root; e.location=(0,0,z); e.empty_display_size=.03; return e
def edge_drop(y,z,amt): q=max(0,abs(y)-HW*.86); return z-amt*min(1,q/.022)**1.5
def inside(out,m=.008,x0=0):   # keep a slice within the bread outline plus a small overhang
    lim=lambda x: HW*max(.12,taper(min(1,abs(x+x0)/(L/2))))+m
    return [(max(-L/2+.004-x0,min(L/2-.004-x0,x)),max(-lim(x),min(lim(x),y))) for x,y in out]
def top_half(root,cooked,meat=True,cheese=True):   # local frame: cut face up at z=0, crust below; +y is the side that ends up in front
    h=layer(root,'TopHalf_Toasted' if cooked else 'TopHalf_Raw'); b=half('BreadTop',True,h,[CRUST_T,CRUMB_T] if cooked else None); b.rotation_euler=(math.pi,0,0)
    if BREAD=='wheat': oats(b)
    if meat:   # Ham x4: each slice folded in half, round edge past the front of the bread (두께 9.5mm, 빵 밖으로 3cm까지)
        e=layer(h,'Layer_Meat',.002)
        for i in range(4):
            s=layer(e,f'Ham_{i+1}'); s.location=(-.198+.132*i,0,.006*(i%2)); s.rotation_euler=(0,0,(-.10,.07,-.05,.11)[i])
            for k in(0,1):   # the two leaves of the fold
                rx,ry=.100-.005*k,.186-.016*k; sh=.97 if cooked else 1
                out=[(rx*sh*math.cos(a)*(1+.03*math.sin(5*a+i)),-.080+ry*sh*max(0,math.sin(a))**.9+(.004*math.cos(a*2))) for a in(math.pi*j/22 for j in range(23))]; out=inside(out,.030,s.location.x)
                wv=.0034; o=patch('HamLeaf',out,lambda x,y,k=k,i=i: edge_drop(y,.0015+.0120*k+wv*math.sin(x*62+i*2+k)*min(1,(y+.085)/.06),.014),.0095,HAM_T if cooked else HAMM,e,HAME_T if cooked else HAME); o.parent=s; bevel(o,.003)
    if cheese:   # American x2: each slice cut into two triangles, overlapping as in the reference photo; 구우면 녹아 가장자리로 흘러내린다
        e=layer(h,'Layer_Cheese',.029)
        for i in range(2):
            s=layer(e,f'American_{i+1}')
            for k in(0,1):
                j=i*2+k; x0=-.180+.120*j; up=1 if j%2==0 else -1; w,hh=.118,.082; y0=.010
                P=[(x0-w,y0-hh*up*.80),(x0+w,y0-hh*up*.80),(x0+.012*up,y0+hh*up*1.12)]
                if up<0: P=P[::-1]
                if cooked:
                    cx,cy=sum(q[0] for q in P)/3,sum(q[1] for q in P)/3; P=[(cx+(x-cx)*1.10,cy+(y-cy)*1.18) for x,y in P]; out=rounded(P,.045,6,4); out=[(x+.005*math.sin(y*70+j),y+.008*math.sin(x*75+j*2)) for x,y in out]; out=inside(out,.030)
                    o=patch('AmericanTri',out,lambda x,y,j=j: edge_drop(y,.0020+.0022*(j%2)+.0022*math.sin(x*62+1)+.0010*math.sin(y*50),.030),.0080,MELT,s,None,8)
                else: o=patch('AmericanTri',inside(rounded(P,.010,3,5),.026),lambda x,y,j=j: edge_drop(y,.0020+.0055*(j%2)+.0016*math.sin(x*30+j),.016),.0085,AMER,s,None,6)
                bevel(o,.0025)
    return h
VEG=['Lettuce','Tomato','Cucumber','Pickle','GreenPepper','Onion','Sauce']; VZ=[.001,.018,.031,.040,.047,.053,.062]; VTOP=.069; VSQ=(1,1.05,.61); CLOSED=BH+.059; WEDGE=math.radians(173)   # back edge low, front a little open, like a real sub; vegetables end up pressed to 61%. 올리브·할라피뇨는 1장 메뉴에 없어 뺐다
def rounds(e,n,k,x0,dx,ys,r,h,a,rim,tilt=-.05):
    return [slice_(f'{n}_{i+1}',r,h,(x0+dx*i,ys[i%len(ys)],.001+.0015*(i%2)),a,e,tilt,rim) for i in range(k)]
def veg(h,upto=9,pressed=False):   # 두껍게(토마토 15mm, 오이·피클 11mm), 양상추는 빵 밖으로 넓게, 윤기
    h = layer(h, 'Veg', BH); h.scale = VSQ if pressed else (1, 1, 1)
    for n, z in list(zip(VEG, VZ))[:upto]:
        e = layer(h, 'Layer_'+n, z)
        if n == 'Lettuce':   # ② 더 넓게 삐져나오고 주름이 큼
            KX, KY = 90, 12; vs = []
            for i in range(KX+1):
                u = -1+2*i/KX
                for j in range(KY+1):
                    v = -1+2*j/KY; q = max(0, abs(v)-.5)/.5; w = (HW+.030)*(1-.40*abs(u)**5)+.006*math.sin(u*23+(v > 0)); ph = u*41+(1.3 if v > 0 else 0)
                    w = w if v < 0 else w*(HW-.010)/(HW+.030)
                    vs.append((u*(L/2-.018)+.006*q*math.cos(ph), v*w, edge_drop(min(0, v*w), .0085+q*q*.011*math.sin(ph)+.0022*math.sin(u*17+v*5), .016)))
            M = KY+1; o = meshobj('Lettuce_1', vs, [(i*M+j, (i+1)*M+j, (i+1)*M+j+1, i*M+j+1) for i in range(KX) for j in range(KY)], LET, e); o.modifiers.new('So', 'SOLIDIFY').thickness = .005
        elif n == 'Tomato':
            fl = food('TomatoFlesh2', (.92, .08, .03), (.80, .05, .02), .16); sk = food('TomatoSkin2', (.72, .03, .012), None, .14); sd = food('TomatoSeed2', (.98, .50, .12), None, .2)
            for o in rounds(e, n, 3, -.175, .175, [-.036, -.042], .064, .015, fl, sk):   # ① 10 → 15mm
                bevel(o, .003)
                for k in range(5): an = k*2*math.pi/5; q = blob('TomatoSeed', (.015, .009, .002), (math.cos(an)*.037, math.sin(an)*.037, .0148), sd, o, 1); q.rotation_euler = (0, 0, an)
        elif n in ('Cucumber', 'Pickle'):
            cu = n == 'Cucumber'; a = food(n+'In2', (.70, .88, .38) if cu else (.56, .58, .08), (.56, .78, .28) if cu else (.44, .47, .04), .22, 45); rm = food(n+'Skin2', (.06, .32, .03) if cu else (.24, .28, .015), None, .2); sd = food(n+'Seed2', (.86, 1, .5) if cu else (.66, .68, .12))
            for o in rounds(e, n, 3, -.085 if cu else -.215, .160 if cu else .150, [-.054, .046] if cu else [-.062, -.058], .047 if cu else .039, .011, a, rm):
                bevel(o, .0025)
                for k in range(6): an = k*math.pi/3; b = blob(n+'Seed', (.008, .0035, .0014), (math.cos(an)*.020, math.sin(an)*.020, .0108), sd, o, 1); b.rotation_euler = (0, 0, an)
        elif n == 'GreenPepper':
            gp = food('PepperGreen2', (.10, .50, .03), (.05, .38, .02), .15)
            for i in range(3): tube(f'GreenPepper_{i+1}', [(.048*(1+.16*math.cos(3*a))*math.cos(a)+(-.165+.165*i), .048*(1+.16*math.cos(3*a))*math.sin(a)*1.15-.026*(1 if i % 2 == 0 else -.6), .005) for a in (k*2*math.pi/18 for k in range(18))], .0072, gp, e, closed=True)
        elif n == 'Onion':
            ow = food('OnionWhite2', (.94, .80, .90), (.86, .66, .82), .25); os_ = food('OnionSkin2', (.52, .09, .42), None, .25)
            for i in range(3):
                q = layer(e, f'Onion_{i+1}'); q.location = (-.10+.135*i, (-.034, .024, -.036)[i], .005); ring = [(math.cos(a)*.052, math.sin(a)*.052, 0) for a in (k*math.pi/6 for k in range(12))]
                tube('OnionRing', ring, .0068, ow, q, closed=True); tube('OnionRingSkin', [(x*1.08, y*1.08, .0005) for x, y, _ in ring], .0042, os_, q, closed=True)
        else: tube('Mayo_1', [(-.235+.47*k/64, .048*math.sin(k*math.pi/4)*(1-.35*abs(k/32-1)**4), .004) for k in range(65)], .0075, MAYO, e)   # 굵고 윤기
def pose(th,z): return ((0,HW+HW*math.cos(th),z+HW*math.sin(th)),(th,0,0))   # the top half turns around its back edge, which sits at height z
OPEN,SHUT=pose(0,TH),pose(WEDGE,CLOSED)
def hinge(p,cooked,poses):   # strip of crust joining both halves at the back; one shape key per pose
    KX,KS=32,8; xs=[-.425*L+.85*L*i/KX for i in range(KX+1)]
    def pts(th,z):
        out=[]; oa=-math.pi/2+th/2; o=(math.cos(oa)*.011,math.sin(oa)*.011); c,(a,_,_)=pose(th,z)
        for x in xs:
            w=HW*taper(x/(L/2))-.003; p0=(w,BH-.002); p3=(c[1]-w*math.cos(a)+.002*math.sin(a),c[2]-w*math.sin(a)-.002*math.cos(a)); p1=(p0[0]+o[0],p0[1]+o[1]); p2=(p3[0]+o[0],p3[1]+o[1])
            for j in range(KS+1):
                q=j/KS; k=((1-q)**3,3*q*(1-q)**2,3*q*q*(1-q),q**3); out.append((x,sum(m*v[0] for m,v in zip(k,(p0,p1,p2,p3))),sum(m*v[1] for m,v in zip(k,(p0,p1,p2,p3)))))
        return out
    M=KS+1; o=meshobj('BreadHinge',pts(*poses[0]),[(i*M+j,(i+1)*M+j,(i+1)*M+j+1,i*M+j+1) for i in range(KX) for j in range(KS)],CRUST_T if cooked else CRUST,p)
    s=o.modifiers.new('So','SOLIDIFY'); s.thickness=.007; s.offset=0
    if len(poses)>1:
        o.shape_key_add(name='Basis')
        for i,q in enumerate(poses[1:]):
            k=o.shape_key_add(name=f'Fold_{i+1}'); k.data.foreach_set('co',[v for c in pts(*q) for v in c])
    return o
def bottom_half(root,cooked): h=layer(root,'BottomHalf_Toasted' if cooked else 'BottomHalf_Raw'); o=half('BreadBottom',False,h,[CRUST_T,CRUMB_T] if cooked else None); o.location=(0,0,BH); return h
def sandwich(name,cooked=False,meat=True,cheese=True,nveg=0,closed=False,bread='white'):   # bread: 'white' 흰 바게트, 'wheat' 통밀 바게트
    use_bread(bread); root=bpy.data.objects.new(name,None); col.objects.link(root); root.empty_display_size=.05
    b=bottom_half(root,cooked); veg(b,nveg,closed); hinge(b,cooked,[(WEDGE,CLOSED) if closed else (0,TH)]); t=top_half(root,cooked,meat,cheese); t.location,t.rotation_euler=SHUT if closed else OPEN; use_bread('white'); return root
def key(o,f,interp='BEZIER',**kw):
    for p,v in kw.items(): setattr(o,p,v); o.keyframe_insert(p,frame=f)
def fcurves(o):
    a=o.animation_data.action
    return [c for l in a.layers for s in l.strips for b in s.channelbags for c in b.fcurves]
def animate(root,raw,cook,bot_r,bot_c):   # press Space in Blender: meat, cheese, toasting, vegetables in order, close
    sc.frame_start,sc.frame_end=1,150; T0=55
    def show(o,f0,f1):
        for f,s in([(1,0)] if f0>1 else [])+[(max(1,f0),1)]+([(f1,0)] if f1 else []): key(o,f,scale=(s,s,s) if s else (1e-4,)*3)
        for c in fcurves(o):
            for k in c.keyframe_points: k.interpolation='CONSTANT'
    show(raw,1,T0); show(bot_r,1,T0); show(cook,T0,0); show(bot_c,T0,0)
    def drop(o,f):
        z=o.location.z; s=o.scale.copy()
        key(o,1,location=(0,0,z+.45),scale=(1e-4,)*3); key(o,f-1,scale=(1e-4,)*3); key(o,f,location=(0,0,z+.22),scale=(1,1,1)); key(o,f+7,location=(0,0,z-.003)); key(o,f+10,location=(0,0,z))
        for c in fcurves(o):
            for k in c.keyframe_points: k.interpolation='CONSTANT' if c.data_path=='scale' else ('SINE' if k.co[0]>f+2 else 'QUAD')
    find=lambda p,n:[o for o in p.children if o.name.startswith('Layer_'+n)][0]
    drop(find(raw,'Meat'),15); drop(find(raw,'Cheese'),17)   # one Enter: everything lands almost together
    vg=[o for o in bot_c.children if o.name.startswith('Veg')][0]
    for i,n in enumerate(VEG): drop(find(vg,n),85+i)
    # closing, about 0.4 s: rises slowly, falls fast, presses the filling, springs back a little
    F0=100; HIT=BH+.056; D=math.radians; ps=[(D(168)*(i/10)**1.6,TH+(HIT-TH)*(i/10)**2) for i in range(11)]+[(D(a),CLOSED+z) for a,z in((176,.001),(178.5,-.006),(176,-.001),(170.5,.007),(167.5,.010),(169,.007),(172,.002),(174.5,-.002),(173.8,-.001),(173,0))]   # 10 frames = 0.4 s to settle
    for i,q in enumerate(ps): l,a=pose(*q); key(cook,F0+i,location=l,rotation_euler=a)
    hg=hinge(bot_c,True,ps); ks=hg.data.shape_keys.key_blocks
    for i in range(1,len(ps)):
        for f,v in((F0+i-1,0),(F0+i,1),(F0+i+1,0)):
            if f<F0+len(ps): ks[i].value=v; ks[i].keyframe_insert('value',frame=f)
    for c in [c for l in hg.data.shape_keys.animation_data.action.layers for st in l.strips for b in st.channelbags for c in b.fcurves]+fcurves(cook):
        for k in c.keyframe_points:
            if k.co[0]>=F0: k.interpolation='LINEAR'
    for i,(y,z) in {0:(1,1),10:(1,1),12:(1.20,.32),15:(.98,.80),18:(1.08,.54),20:VSQ[1:]}.items(): key(vg,F0+i,scale=(1,y,z))
    tp=[o for o in cook.children if o.name.startswith('BreadTop')][0]
    for i,z in((0,1),(10,1),(12,.82),(15,1.06),(18,.98),(20,1)): key(tp,F0+i,scale=(1,1+(1-z)*.4,z))
    for n in('Meat','Cheese'):
        for i,y in((0,1),(10,1),(12,1.16),(15,.99),(18,1.07),(20,1.04)): key(find(cook,n),F0+i,scale=(1,y,1))
def tris(objs): dg=bpy.context.evaluated_depsgraph_get(); return sum((lambda m:(m.calc_loop_triangles(),len(m.loop_triangles))[1])(o.evaluated_get(dg).to_mesh()) for o in objs if o.type=='MESH')
def label(s,x,y):
    c=bpy.data.curves.new('Label','FONT'); c.body=s; c.size=.055; c.align_x='CENTER'; c.font=bpy.data.fonts.load(r'C:\Windows\Fonts\malgunbd.ttf',check_existing=True); o=bpy.data.objects.new('Label_'+s,c); o.location=(x,y,.002); o.data.materials.append(mat('LabelInk',(.10,.045,.02))); col.objects.link(o)
if mode=='stages':
    ST=[('1 고기',dict(cheese=False)),('2 치즈',{}),('3 화덕 통과',dict(cooked=True)),('4 야채',dict(cooked=True,nveg=9)),('5 덮기',dict(cooked=True,nveg=9,closed=True))]; rs=[]
    for i,(s,kw) in enumerate(ST): r=sandwich('Stage_'+s.split()[0],**kw); r.location=(-1.5+.75*i,0,0); rs.append(r); label(s,-1.5+.75*i,-.24)
    light('AREA',(-2.2,-2.4,2.8),75,(1,.90,.78),2,(0,0,.1)); light('AREA',(2.6,-.8,2.2),32,(1,.82,.66),2,(0,0,.1)); bpy.context.view_layer.update(); print('TRIS closed',tris(rs[4].children_recursive))
    sc.render.resolution_x,sc.render.resolution_y=1800,700; look((0,-3.3,2.7),(0,.02,.03),34); shot('2_순서.png')
    sc.render.resolution_x,sc.render.resolution_y=1300,900
    look((-.75+.15,-.75,.95),(-.75,.10,.05),50); shot('2_굽기전.png'); look((.15,-.75,.95),(0,.10,.05),50); shot('2_구운뒤.png'); look((.75+.1,-.85,1.0),(.75,.10,.05),50); shot('2_야채.png'); look((1.5+.22,-1.1,.50),(1.5,0,.13),56); shot('2_완성.png'); look((1.5,-1.2,.16),(1.5,0,.135),60); shot('2_완성_정면.png')
    root=bpy.data.objects.new('Anim_Sandwich',None); col.objects.link(root); root.location=(0,-.85,0)
    br=bottom_half(root,False); hinge(br,False,[(0,TH)]); bc=bottom_half(root,True); veg(bc); ra=top_half(root,False); co_=top_half(root,True); ra.location=co_.location=OPEN[0]; animate(root,ra,co_,br,bc); label('Space 키: 쌓는 순서 재생',0,-1.12)
    look((0,-2.3,1.75),(0,-.35,.05),30); sc.render.resolution_x,sc.render.resolution_y=1600,900
    for f in(20,50,91): shot(f'anim_{f}.png',f)
    look((.95,-1.75,.42),(0,-.80,.09),46); sc.render.resolution_x,sc.render.resolution_y=800,560
    for f in(88,91,96,104,108,110,112,115,150): shot(f'fold_{f}.png',f)
    look((.7,.15,.45),(0,-.80,.08),46); shot('fold_back.png',150); look((.75,-2.05,.75),(0,-.78,.08),44); sc.render.resolution_x,sc.render.resolution_y=1600,900
    sc.frame_set(80); bpy.ops.wm.save_as_mainfile(filepath=blend)
elif mode=='counter':
    counter('meat',0); r=sandwich('S1'); r.location=(-.72,.225,1.125); s=sandwich('S2',cooked=True,nveg=9,closed=True); s.location=(.55,.315,1.125)
    light('AREA',(-2.5,-3,4.5),175,(1,.90,.78)); light('AREA',(3.5,-1,3),60,(1,.82,.66)); sc.render.resolution_x,sc.render.resolution_y=1400,900
    look((.5,-3.6,2.9),(0,.02,.72),47); shot('2_조리대.png')
elif mode=='oven':
    with bpy.data.libraries.load(os.path.join(HERE,'..','화덕_질감.blend')) as (a,b): b.objects=[n for n in a.objects if not n.startswith(('Ground','Cam','AREA','Sandwich','BreadSlice','HamSlice','CheeseSlice'))]
    for o in b.objects: col.objects.link(o)
    light('AREA',(-2.5,-3,4.5),175,(1,.90,.78)); light('AREA',(3.5,-1,3),60,(1,.82,.66)); sc.render.resolution_x,sc.render.resolution_y=1200,900; look((1.1,-3.75,3.5),(0,-.05,.62),47)
    for i in range(5):   # the belt runs right to left: the left ones are toasted
        s=sandwich(f'S{i}',cooked=i<3); s.rotation_euler=(0,0,math.pi/2); s.location=(-.76+.38*i+HW,0,1.142)
    shot('2_화덕_세로.png',1)
