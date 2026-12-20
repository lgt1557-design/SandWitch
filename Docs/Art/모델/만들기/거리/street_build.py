# 컷신 거리 1차 (2026-12-20). 사용자 결정: 배치 B 광장 + 우물, 이어진 거리 하나(카메라만 옮겨 컷, 밤은 조명만 바꿈),
# 불탄 집 = 주인공과 아버지가 몰락한 뒤 살던 작은 집(광장 북쪽, 이웃집 사이). 가게는 매장.blend의 건물을 그대로 불러옴
# 좌표: 1 = 1m. 가게 앞벽 y 6(앞면 +y), 거리 y 6.5..13.5. 성문은 x -62(성 밖이 -x)
# 컷신 배경이라 집은 앞면만 꾸밈(창·문은 구멍 없이 붙인 판). 밤에 쓰는 조명(NightLight)·불 켜진 창(WinLit)은 street_render.py가 켜고 끔
import bpy, math, random
from mathutils import Vector
HERE=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델\만들기"
M=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"+"\\"
p_src=open(HERE+r"\가게\packing.py",encoding='utf-8').read()
exec(p_src[:p_src.index('# --- 탁자')])          # 빈 파일 + tex·mat·wbox·lathe·meshobj, 나무 W1·W2
sc=bpy.context.scene
ST=bpy.data.collections.new('Street'); sc.collection.children.link(ST); col=ST
random.seed(11)
def grp(n,loc=(0,0,0),p=None,rz=0):
    e=bpy.data.objects.new(n,None); col.objects.link(e); e.location=loc; e.rotation_euler=(0,0,rz)
    if p: e.parent=p
    return e
def blob2(n,s,loc,m,p,sub=1):   # 둥근 덩어리(타원체). packing의 blob은 bpy.ops라 MCP에서 안 됨
    k=6 if sub<2 else 9; prof=[(math.sin(math.pi*i/k)*s[0],-math.cos(math.pi*i/k)*s[2]) for i in range(k+1)]
    return lathe(n,prof,loc,m,p,12 if sub<2 else 18,1,s[1]/s[0],flat=True)
def hb(n,x0,x1,y0,y1,z0,z1,m,p,bev=.012,rot=None):
    return wbox(n,(x1-x0,y1-y0,z1-z0),((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),m,bev,rot,p)

# ================= 재질 =================
# 매장과 같은 회벽·나무·기와(매장.blend를 나중에 불러오면 이름이 같아 .001이 붙지만 모양은 같음)
TIMB=tex('Timber',(.24,.13,.06),(.15,.08,.035),(.34,.19,.09),.85,.14,.02,.35,0,15)
PLS=[tex('Plaster',(.90,.84,.72),(.80,.73,.60),(.95,.91,.82),.95,.10,.004,.35,0,5),
     tex('PlasterOchre',(.88,.74,.50),(.77,.62,.40),(.94,.84,.64),.95,.10,.004,.35,0,5),
     tex('PlasterRose',(.88,.72,.66),(.77,.60,.55),(.94,.83,.78),.95,.10,.004,.35,0,5),
     tex('PlasterBlue',(.74,.80,.82),(.62,.68,.71),(.86,.90,.91),.95,.10,.004,.35,0,5),
     tex('PlasterWhite',(.93,.91,.86),(.83,.80,.75),(.97,.96,.93),.95,.10,.004,.35,0,5)]
ROOFS=[tex('RoofTile',(.45,.20,.12),(.33,.13,.08),(.55,.27,.16),.85,.12,.01,.4,0,9),
       tex('RoofTile2',(.52,.27,.15),(.40,.19,.10),(.62,.34,.20),.85,.12,.01,.4,0,9),
       tex('RoofSlate',(.30,.30,.34),(.22,.22,.26),(.40,.40,.44),.8,.12,.01,.4,0,9)]
SHUTS=[tex('Shutter',(.20,.33,.28),(.14,.24,.20),(.28,.42,.36),.85,.12,.02,.3,0,14),
       tex('ShutterBlue',(.18,.28,.40),(.12,.20,.30),(.27,.37,.50),.85,.12,.02,.3,0,14),
       tex('ShutterRed',(.45,.16,.10),(.33,.10,.07),(.56,.24,.15),.85,.12,.02,.3,0,14)]
STONE=tex('StreetStone',(.52,.49,.45),(.42,.39,.36),(.62,.59,.54),.9,.14,.006,.55,0,7)
IRON=mat('StreetIron',(.08,.08,.09),.45,0,None,.8)
WINDARK=mat('WinDark',(.10,.13,.16),.2)
WINLIT=mat('WinLit',(.10,.13,.16),.2,0.001,(1,.62,.25))     # 밤에 street_render가 빛을 켬
LAMPGL=mat('LampGlass',(.9,.8,.55),.3,0.001,(1,.7,.3))
CHAR=tex('Charred',(.05,.04,.035),(.02,.018,.016),(.12,.08,.06),.95,.18,.01,.6,0,12)       # 탄 나무
SCORCH=tex('ScorchedPlaster',(.30,.25,.20),(.05,.04,.035),(.45,.40,.33),.95,.15,.004,.4,0,4)  # 그을린 회벽
ASH=tex('Ash',(.16,.15,.14),(.08,.075,.07),(.30,.28,.26),.98,.2,.001,.6,0,5)
SOOTST=tex('SootStone',(.11,.10,.09),(.04,.035,.03),(.17,.15,.13),.9,.15,.006,.55,0,7)
LEAF=food('Leaf',(.25,.45,.18),(.16,.32,.11),.8); FLOWR=food('Flower',(.85,.30,.35),(.70,.20,.25),.6); FLOWY=food('FlowerY',(.95,.80,.30),(.80,.62,.18),.6)
HAY=food('Hay',(.80,.66,.32),(.66,.52,.22),.9); WATER=mat('WellWater',(.05,.10,.12),.05)

def world_pattern(n,kind,c1,c2,c3,scale):   # 큰 면에 이어지는 무늬: 'cobble'(보로노이 돌길) | 'masonry'(돌 쌓기, 벽 방향 따라)
    x=bpy.data.materials.new(n); x.use_nodes=True; nt=x.node_tree; N=nt.nodes; L=nt.links; b=N['Principled BSDF']; b.inputs['Roughness'].default_value=.92
    def nd(t,**k):
        o=N.new(t)
        for a,v in k.items(): setattr(o,a,v)
        return o
    g=nd('ShaderNodeNewGeometry'); sp=nd('ShaderNodeSeparateXYZ'); L.new(g.outputs['Position'],sp.inputs[0])
    nz=nd('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=.35; nz.inputs['Detail'].default_value=3; L.new(g.outputs['Position'],nz.inputs['Vector'])
    if kind=='cobble':
        v=nd('ShaderNodeTexVoronoi',feature='DISTANCE_TO_EDGE'); v.inputs['Scale'].default_value=scale; v.inputs['Randomness'].default_value=.85
        v2=nd('ShaderNodeTexVoronoi'); v2.inputs['Scale'].default_value=scale; v2.inputs['Randomness'].default_value=.85
        for vv in(v,v2): L.new(g.outputs['Position'],vv.inputs['Vector'])
        r=nd('ShaderNodeValToRGB'); L.new(v2.outputs['Color'],r.inputs[0]); e=r.color_ramp.elements; e[0].color=(*c1,1); e[1].color=(*c2,1)
        bw=nd('ShaderNodeRGBToBW'); L.new(v2.outputs['Color'],bw.inputs[0]); L.new(bw.outputs[0],r.inputs[0])
        gap=nd('ShaderNodeMapRange'); L.new(v.outputs['Distance'],gap.inputs[0]); gap.inputs[1].default_value=.004; gap.inputs[2].default_value=.022; gap.interpolation_type='SMOOTHSTEP'
        fac=gap.outputs[0]; bumpv=gap.outputs[0]
    else:
        nn=nd('ShaderNodeVectorMath',operation='ABSOLUTE'); L.new(g.outputs['Normal'],nn.inputs[0]); ns=nd('ShaderNodeSeparateXYZ'); L.new(nn.outputs[0],ns.inputs[0])
        def brick(u):
            cb=nd('ShaderNodeCombineXYZ'); L.new(u,cb.inputs[0]); L.new(sp.outputs[2],cb.inputs[1])
            k=nd('ShaderNodeTexBrick'); k.inputs['Scale'].default_value=scale; k.inputs['Mortar Size'].default_value=.025; k.inputs['Brick Width'].default_value=.9; k.inputs['Row Height'].default_value=.42
            k.inputs['Color1'].default_value=(*c1,1); k.inputs['Color2'].default_value=(*c2,1); k.inputs['Mortar'].default_value=(0,0,0,1); k.offset=.5; k.inputs['Bias'].default_value=0
            L.new(cb.outputs[0],k.inputs['Vector']); return k
        kx,ky=brick(sp.outputs[1]),brick(sp.outputs[0])   # x를 보는 면은 y,z로, y를 보는 면은 x,z로
        mc=nd('ShaderNodeMix',data_type='RGBA'); L.new(ns.outputs[0],mc.inputs[0]); L.new(ky.outputs['Color'],mc.inputs[6]); L.new(kx.outputs['Color'],mc.inputs[7])
        mf=nd('ShaderNodeMix',data_type='FLOAT'); L.new(ns.outputs[0],mf.inputs[0]); L.new(ky.outputs['Fac'],mf.inputs[2]); L.new(kx.outputs['Fac'],mf.inputs[3])
        inv=nd('ShaderNodeMath',operation='SUBTRACT'); inv.inputs[0].default_value=1; L.new(mf.outputs[0],inv.inputs[1])
        r=mc; fac=inv.outputs[0]; bumpv=inv.outputs[0]
    col_out=r.outputs[0] if kind=='cobble' else mc.outputs[2]
    mm=nd('ShaderNodeMix',data_type='RGBA'); L.new(fac,mm.inputs[0]); mm.inputs[6].default_value=(*c3,1); L.new(col_out,mm.inputs[7])
    hs=nd('ShaderNodeHueSaturation'); L.new(mm.outputs[2],hs.inputs['Color'])
    vm=nd('ShaderNodeMapRange'); L.new(nz.outputs[0],vm.inputs[0]); vm.inputs[3].default_value=.82; vm.inputs[4].default_value=1.12; L.new(vm.outputs[0],hs.inputs['Value'])
    L.new(hs.outputs[0],b.inputs['Base Color'])
    bp=nd('ShaderNodeBump'); bp.inputs['Strength'].default_value=.3; bp.inputs['Distance'].default_value=.02; L.new(bumpv,bp.inputs['Height']); L.new(bp.outputs[0],b.inputs['Normal'])
    return x
COBBLE=world_pattern('Cobble','cobble',(.19,.17,.15),(.27,.245,.21),(.07,.06,.05),2.6)
WALLST=world_pattern('CityWallStone','masonry',(.36,.33,.28),(.30,.27,.23),(.13,.12,.11),1.1)
HOUSEST=world_pattern('PlinthStone','masonry',(.30,.28,.25),(.25,.23,.20),(.11,.10,.09),1.8)
SOOTST=world_pattern('SootStone','masonry',(.10,.09,.08),(.075,.07,.06),(.03,.028,.026),1.8)   # 불탄 집 돌: 그을린 돌 쌓기
SCORCH=tex('ScorchedPlaster',(.22,.19,.15),(.10,.085,.07),(.30,.27,.22),.95,.08,.004,.3,0,3)   # 그을린 회벽: 얼룩을 약하게
GRASS=tex('Grass',(.36,.48,.22),(.27,.38,.15),(.46,.58,.30),.95,.12,.001,.3,0,3)
DIRT=tex('Dirt',(.48,.38,.26),(.38,.29,.19),(.58,.47,.33),.95,.12,.001,.3,0,4)

# ================= 땅 =================
def plane(n,x0,x1,y0,y1,z,m):
    return meshobj(n,[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[(0,1,2,3)],m,None,False,0,(999,999,999))
plane('Yards',-62,40,-20,50,-.01,GRASS)                  # 성 안 집 뒤: 풀밭
for (a,b,c,d) in((-62,-34,6,14),(-34,-12,-2,22),(-12,40,6,14)): plane('Cobbles',a,b,c,d,0,COBBLE)   # 돌길: 성문 길, 광장, 가게 길
plane('GrassOut',-160,-62,-80,100,-.02,GRASS)            # 성 밖 풀밭
plane('RoadOut',-160,-62,7.2,12.8,-.005,DIRT)            # 성 밖 흙길
plane('GrassIn',-62,80,-80,-20,-.02,GRASS); plane('GrassIn2',-62,80,50,100,-.02,GRASS); plane('GrassE',40,140,-20,50,-.02,GRASS)

# ================= 집: 앞면만 꾸민 회벽 + 나무 뼈대, 2층은 앞으로 내민 집(중세 거리 느낌) =================
FH=2.8   # 층 높이
def window(p,cx,yf,z0,z1,w,shut,lit):
    g=grp('Win',(cx,yf,0),p)
    hb('WinGlass',-w/2,w/2,-.05,0,z0,z1,WINLIT if lit else WINDARK,g,0)
    for s in(-1,1): hb('WinFrame',s*w/2-.06,s*w/2+.06,-.11,0,z0-.06,z1+.06,TIMB,g,.01)
    for z in(z0,z1): hb('WinFrameH',-w/2-.06,w/2+.06,-.11,0,z-.06,z+.06,TIMB,g,.01)
    hb('WinMullV',-.03,.03,-.09,-.04,z0,z1,TIMB,g,0); hb('WinMullH',-w/2,w/2,-.09,-.04,(z0+z1)/2-.03,(z0+z1)/2+.03,TIMB,g,0)
    hb('WinSill',-w/2-.12,w/2+.12,-.2,0,z0-.12,z0-.05,TIMB,g,.01)
    if shut:
        for s in(-1,1):
            x0=s*(w/2+.08); x1=s*(w/2+.08+w/2)
            for j in range(3):
                a=x0+(x1-x0)*j/3; c=x0+(x1-x0)*(j+1)/3
                hb('ShutPlank',min(a,c)+.005,max(a,c)-.005,-.07,-.03,z0,z1,shut,g,.006)
    return g
def flowerbox(p,cx,yf,z,w):
    g=grp('FlowerBox',(cx,yf,z),p); hb('FBox',-w/2,w/2,-.32,-.12,-.18,0,W2,g,.01)
    for i in range(int(w/.16)):
        x=-w/2+.1+i*.16; blob2('FLeaf',(.09,.08,.08),(x,-.22,.04),LEAF,g,1)
        if i%2==0: blob2('FBloom',(.045,.045,.04),(x+.03,-.25,.11),random.choice((FLOWR,FLOWY)),g,1)
    return g
def frame_face(p,w,yf,zb,zt,opens,rnd):
    # 앞면 나무 뼈대: 밑·윗깔도리, 구멍 양옆 기둥 + 1.3m 안 간격 기둥, 구멍 없는 칸은 빗장
    D=(yf-.10,yf+.02)
    hb('Sill',0,w,*D,zb,zb+.18,TIMB,p); hb('TopPlate',0,w,*D,zt-.18,zt,TIMB,p)
    posts={.08,w-.08}
    for a,c,_,_ in opens: posts.add(a-.08); posts.add(c+.08)
    ps=sorted(posts); ex=[]
    for a,c in zip(ps,ps[1:]):
        if any(o0-.1<=(a+c)/2<=o1+.1 for o0,o1,_,_ in opens): continue
        k=int((c-a)/1.3)
        ex+=[a+(c-a)*i/(k+1) for i in range(1,k+1)]
    ps=sorted(ps+ex)
    for x in ps: hb('Post',x-.08,x+.08,*D,zb+.18,zt-.18,TIMB,p)
    for i,(a,c) in enumerate(zip(ps,ps[1:])):
        mid=(a+c)/2; ww=c-a-.16
        if ww<.2: continue
        hit=[o for o in opens if o[0]-.1<=mid<=o[1]+.1]
        if hit:
            o0,o1,z0,z1=hit[0]
            hb('Lintel',a+.08,c-.08,*D,z1+.06,z1+.2,TIMB,p)
            if z0>zb+.3: hb('SillRail',a+.08,c-.08,*D,z0-.2,z0-.06,TIMB,p)
        else:
            zm=zb+(zt-zb)*.45; hb('MidRail',a+.08,c-.08,*D,zm-.07,zm+.07,TIMB,p)
            if rnd.random()<.7 and ww>.5:
                dz=zt-.18-(zm+.07); ang=math.atan2(dz,ww); ln=math.hypot(ww,dz)
                hb('Brace',mid-ln/2,mid+ln/2,yf-.09,yf+.01,zm+.07+dz/2-.07,zm+.07+dz/2+.07,TIMB,p,.01,(0,ang if (i%2) else -ang,0))
def door_leaf(p,cx,yf,w,shut):
    g=grp('Door',(cx,yf,0),p)
    for s in(-1,1): hb('DoorPost',s*w/2-.08,s*w/2+.08,-.12,0,0,2.25,TIMB,g,.01)
    hb('DoorHead',-w/2-.12,w/2+.12,-.12,0,2.2,2.36,TIMB,g,.01)
    dm=random.choice((W1,W2,shut))
    for k in range(4): hb('DoorPlank',-w/2+k*w/4+.004,-w/2+(k+1)*w/4-.004,-.08,-.02,0,2.2,dm,g,.008)
    for z in(.4,1.75): hb('DoorStrap',-w/2+.05,w/2-.08,-.095,-.075,z,z+.06,IRON,g,.004)
    return g
def roof_x(p,w,y0,y1,top,roof,OV=.45,pitch=.85):   # 용마루가 길과 나란함: 길에서는 지붕 경사면이 보임
    half=(y1-y0)/2; rise=half*pitch; ym=(y0+y1)/2; a=math.atan2(rise,half); ze=top-OV*pitch
    xa,xb=-OV,w+OV
    for (ya,sgn) in((y0-OV,1),(y1+OV,-1)):
        vs=[(xa,ya,ze),(xb,ya,ze),(xb,ym,top+rise),(xa,ym,top+rise)]; vs+=[(v[0],v[1],v[2]+.14) for v in vs]
        meshobj('RoofSlab',vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],roof,p,False,0,(99,99,99))
        nrow=max(3,int((half+OV)/.38))
        for r in range(1,nrow):
            t=r/nrow; yy=ya+(ym-ya)*t; zz=ze+(top+rise-ze)*t+.15
            hb('TileRow',xa,xb,yy-.03,yy+.03,zz-.02,zz+.02,roof,p,0,(sgn*a,0,0))
    hb('Ridge',xa-.05,xb+.05,ym-.12,ym+.12,top+rise+.05,top+rise+.25,TIMB,p)
    for x in(0,w):   # 박공 삼각 벽(옆면)
        vs=[(x-.12,y0,top),(x-.12,y1,top),(x-.12,ym,top+rise),(x+.12,y0,top),(x+.12,y1,top),(x+.12,ym,top+rise)]
        meshobj('Gable',vs,[(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)],p_pl[0],p,False,0,(99,99,99))
    return top+rise
def roof_y(p,w,y0,y1,top,roof,front_frame,OV=.45,pitch=1.0):   # 박공이 길을 봄: 앞에 삼각 벽 + 나무 뼈대
    half=w/2; rise=half*pitch; xm=w/2; a=math.atan2(rise,half); ze=top-OV*pitch
    ya,yb=y0-OV,y1+OV
    for (xa,sgn) in((-OV,1),(w+OV,-1)):
        vs=[(xa,ya,ze),(xa,yb,ze),(xm,yb,top+rise),(xm,ya,top+rise)]; vs+=[(v[0],v[1],v[2]+.14) for v in vs]
        meshobj('RoofSlab',vs,[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],roof,p,False,0,(99,99,99))
        nrow=max(3,int((half+OV)/.38))
        for r in range(1,nrow):
            t=r/nrow; xx=xa+(xm-xa)*t; zz=ze+(top+rise-ze)*t+.15
            hb('TileRow',xx-.03,xx+.03,ya,yb,zz-.02,zz+.02,roof,p,0,(0,-sgn*a,0))
    hb('Ridge',xm-.12,xm+.12,ya-.05,yb+.05,top+rise+.05,top+rise+.25,TIMB,p)
    for y in(y0,y1):
        vs=[(0,y-.12,top),(w,y-.12,top),(xm,y-.12,top+rise),(0,y+.12,top),(w,y+.12,top),(xm,y+.12,top+rise)]
        meshobj('Gable',vs,[(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)],p_pl[0],p,False,0,(99,99,99))
    if front_frame:   # 앞 박공: 가운데 기둥, 가로대, 경사 따라 서까래
        D=(y0-.16,y0-.04)
        hb('GPost',xm-.08,xm+.08,*D,top,top+rise-.1,TIMB,p); hb('GCollar',xm-half*.55,xm+half*.55,*D,top+rise*.42-.07,top+rise*.42+.07,TIMB,p)
        ln=math.hypot(half,rise)
        for s in(-1,1): hb('GRafter',xm+s*half/2-ln/2,xm+s*half/2+ln/2,y0-.18,y0-.02,top+rise/2-.08,top+rise/2+.08,TIMB,p,.01,(0,-s*a,0))
    return top+rise
p_pl=[None]
def house(name,x0,x1,fy,depth,face,seed,stories=None,gable_front=None,lit=None):
    rnd=random.Random(seed); w=x1-x0
    g=grp(name,(x0,fy,0)) if face<0 else grp(name,(x1,fy,0),None,math.pi)   # 지역: x 0..w, 앞면 y=0이 -y를 봄, 몸은 +y
    st=stories or rnd.choice((1,2,2)); jet=.4 if st==2 else 0
    pl=rnd.choice(PLS); p_pl[0]=pl; roof=rnd.choice(ROOFS); shut=rnd.choice(SHUTS)
    hb('Plinth',-.04,w+.04,-.06,depth,0,.45,HOUSEST,g,.01)
    hb('Body',0,w,0,depth,.45,FH,pl,g,0)
    # 1층 앞: 문 하나 + 창
    dw=1.05; dx=rnd.choice((.35,.65))*w if w>5 else w*.3
    opens=[(dx-dw/2,dx+dw/2,0,2.25)]
    free=[(.6,dx-dw/2-.4),(dx+dw/2+.4,w-.6)]
    wins=[]
    for a,c in free:
        n=int((c-a)/2.0)
        for i in range(n): cx=a+(c-a)*(i+.5)/n; wins.append(cx); opens.append((cx-.45,cx+.45,1.15,2.15))
    frame_face(g,w,0,.45,FH,opens,rnd)
    door_leaf(g,dx,-.02,dw,shut)
    for cx in wins:
        window(g,cx,-.02,1.15,2.15,.9,shut if rnd.random()<.6 else None,(lit if lit is not None else rnd.random()<.45))
        if rnd.random()<.35: flowerbox(g,cx,-.02,1.03,1.0)
    top=FH
    if st==2:
        hb('Body2',0,w,-jet,depth,FH,2*FH,pl,g,0)
        nj=int(w/.6)
        for i in range(nj+1): xj=min(max(i*w/nj,.08),w-.08); hb('Joist',xj-.07,xj+.07,-jet-.04,.1,FH-.14,FH,TIMB,g,.008)
        n=max(2,int(w/1.9)); opens2=[]; cxs=[]
        for i in range(n): cx=w*(i+.5)/n; cxs.append(cx); opens2.append((cx-.42,cx+.42,FH+.75,FH+1.85))
        frame_face(g,w,-jet,FH,2*FH,opens2,rnd)
        for cx in cxs:
            window(g,cx,-jet-.02,FH+.75,FH+1.85,.84,shut if rnd.random()<.5 else None,(lit if lit is not None else rnd.random()<.45))
            if rnd.random()<.3: flowerbox(g,cx,-jet-.02,FH+.63,.95)
        top=2*FH
    gf=gable_front if gable_front is not None else (rnd.random()<.3 and w<8)
    ridge=roof_y(g,w,-jet,depth,top,roof,True) if gf else roof_x(g,w,-jet,depth,top,roof)
    if rnd.random()<.55:   # 굴뚝(지붕 뒤쪽)
        cx=rnd.uniform(.8,w-.8); cy=depth*.7
        hb('Chimney',cx-.4,cx+.4,cy-.4,cy+.4,top,ridge+.9,HOUSEST,g,.01); hb('ChimCap',cx-.5,cx+.5,cy-.5,cy+.5,ridge+.9,ridge+1.05,HOUSEST,g,.01)
    return g

# ================= 집 배치(배치 B). (x0, x1, 앞면 y, 깊이, 보는 쪽 +1=+y/-1=-y, 층) =================
HOUSES=[(-58,-50,6,9,1),(-48,-37,6,9,1),(-58,-49,14,8,-1),(-47,-37,14,8,-1),      # 성문 길
        (-33,-25,-2,10,1),(-22,-13,-2,10,1),                                       # 광장 남쪽
        (-34,-27,22,8,-1),(-19,-12,22,8,-1),                                       # 광장 북쪽(불탄 집 양옆)
        (11,19,6,9,1),(21,29,6,9,1),(-10,-1,14,8,-1),(1,10,14,8,-1),(12,20,14,8,-1),(22,29,14,8,-1)]   # 가게 길
for i,(a,b,fy,d,f) in enumerate(HOUSES): house('House%02d'%i,a,b,fy,d,f,100+i)
# 광장 동·서쪽 골목 입구를 막는 집(광장이 둘러싸여 보이게)
house('HouseSqW',-41,-35.5,22,7,-1,201,1); house('HouseSqE',-11.5,-6,22,7,-1,202,2)

# ================= 불탄 집: 주인공과 아버지가 살던 작은 집(1층 + 다락). 지역 좌표는 집과 같음 =================
def burned(x0,x1,fy,depth):
    w=x1-x0; g=grp('BurnedHouse',(x0,fy,0)); rnd=random.Random(7)
    hb('Plinth',-.04,w+.04,-.06,depth,0,.45,SOOTST,g,.01)
    hb('AshFloor',.1,w-.1,.1,depth-.1,.40,.48,ASH,g,0)
    # 그을린 회벽 조각(왼쪽 벽은 허리까지, 뒷벽 반, 앞벽은 문 왼쪽만)
    hb('Scorch',0,.22,.2,depth-.3,.45,2.1,SCORCH,g,0); hb('Scorch',.3,w*.55,depth-.22,depth,.45,1.6,SCORCH,g,0)
    hb('Scorch',.2,1.35,0,.2,.45,1.45,SCORCH,g,0); hb('Scorch',w-.22,w,depth*.5,depth-.2,.45,1.0,SCORCH,g,0)
    # 탄 기둥: 모서리와 앞면, 높이 들쭉날쭉, 둘은 기울어짐
    for (x,y,h,tilt) in((.08,.08,2.7,0),(w-.08,.08,2.2,.12),(1.55,.08,2.0,0),(2.75,.08,1.3,-.25),(w-.08,depth-.08,2.5,0),(.08,depth-.08,1.6,0),(w*.55,depth-.08,2.9,.08)):
        hb('BurntPost',x-.1,x+.1,y-.1,y+.1,.45,.45+h,CHAR,g,.015,(tilt,0,0) if tilt else None)
    hb('BurntBeam',0,w*.7,-.06,.14,2.6,2.78,CHAR,g,.015,(0,math.radians(9),0))     # 앞 윗깔도리 반쯤 남아 처짐
    hb('BurntBeam',-.05,.15,0,depth,2.45,2.62,CHAR,g,.015,(math.radians(-4),0,0))
    # 무너진 들보·서까래: 바닥에서 굴뚝에 기댐
    for (cx,cy,ln,rx,ry,rz) in((2.2,3.4,4.2,.0,.55,.6),(3.5,2.2,3.6,0,-.45,-.3),(1.8,1.6,3.0,0,.2,1.4),(4.2,4.6,3.8,.1,.35,-.9)):
        hb('FallenBeam',cx-ln/2,cx+ln/2,cy-.09,cy+.09,.62,.80,CHAR,g,.015,(rx,ry,rz))
    # 돌 굴뚝: 유일하게 온전(뒤 왼쪽), 아래 화덕 구멍
    cx,cy=1.0,depth-.55
    hb('Chimney',cx-.6,cx+.6,cy-.45,cy+.45,.45,6.4,SOOTST,g,.01); hb('ChimCap',cx-.7,cx+.7,cy-.55,cy+.55,6.4,6.55,SOOTST,g,.01)
    hb('Hearth',cx-.42,cx+.42,cy-.47,cy-.3,.5,1.3,ASH,g,0)
    # 문: 문틀만 서 있고 문짝은 앞에 쓰러짐
    dx=2.15
    for s in(-1,1): hb('BurntDoorPost',dx+s*.55-.08,dx+s*.55+.08,-.12,.04,0,2.25 if s<0 else 1.7,CHAR,g,.01)
    lf=grp('FallenDoor',(dx+.2,-.9,.06),g,math.radians(14))
    for k in range(4): hb('DoorPlank',-.5+k*.25+.004,-.5+(k+1)*.25-.004,-1.05,1.05,-.03,.03,CHAR,lf,.008)
    # 부서진 조각들: 탄 판자, 깨진 기와, 재 무더기
    for i in range(28):
        x=rnd.uniform(.4,w-.4); y=rnd.uniform(.4,depth-.4); l=rnd.uniform(.3,1.1)
        hb('Debris',x-l/2,x+l/2,y-.05,y+.05,.48,.56,CHAR,g,.006,(0,rnd.uniform(-.2,.2),rnd.uniform(0,3.14)))
    for i in range(22):
        x=rnd.uniform(.3,w-.3); y=rnd.uniform(.3,depth-.3)
        hb('TileShard',x-.14,x+.14,y-.09,y+.09,.48,.51,ROOFS[0],g,.004,(rnd.uniform(-.3,.3),rnd.uniform(-.3,.3),rnd.uniform(0,3.14)))
    for (x,y,s) in((3.6,3.0,1.0),(1.6,4.6,.7),(4.6,1.6,.6)): blob2('AshPile',(s,s*.8,s*.25),(x,y,.48),ASH,g,1)
    # 길가로 흘러나온 잔해 몇 개
    for i in range(6):
        x=rnd.uniform(.5,w-.5); y=rnd.uniform(-1.4,-.3); l=rnd.uniform(.3,.8)
        hb('Debris',x-l/2,x+l/2,y-.05,y+.05,0,.08,CHAR,g,.006,(0,0,rnd.uniform(0,3.14)))
    return g
burned(-26,-20,22,7)

# ================= 우물: 돌 둘레 + 나무 지붕 + 도르래와 두레박 =================
def well(x,y):
    g=grp('Well',(x,y,0))
    lathe('WellRing',[(1.0,0),(1.05,.05),(1.05,.85),(.98,.92),(.78,.92),(.72,.85),(.72,0)],(0,0,0),HOUSEST,g,28)
    lathe('WellWater',[(0,0),(.74,0)],(0,0,.3),WATER,g,24,flat=True)
    for s in(-1,1): hb('WellPost',s*.95-.09,s*.95+.09,-.09,.09,.0,2.55,W2,g,.012)
    hb('WellBar',-1.05,1.05,-.05,.05,1.75,1.85,W1,g,.01)   # 감는 막대
    lathe('Rope',[(.07,-.2),(.07,.2)],(0,0,1.80),HAY,g,12,rot=(0,math.pi/2,0))
    hb('Crank',1.1,1.16,-.03,.03,1.55,1.85,IRON,g,.004); hb('CrankH',1.16,1.3,-.03,.03,1.52,1.58,IRON,g,.004)
    hb('RopeDown',-.02,.02,-.02,.02,1.05,1.75,HAY,g,0)
    lathe('Bucket',[(.13,0),(.16,.28),(.15,.28),(.12,.02)],(0,0,.78),W1,g,14)
    for s in(-1,1):   # 작은 지붕
        a=math.radians(38); ln=.95
        hb('WellRoof',-1.3,1.3,-ln/2,ln/2,-.04,.04,ROOFS[1],g,.01,(-s*a,0,0)).location=(0,s*.36,2.8)
    hb('WellRidge',-1.35,1.35,-.07,.07,3.03,3.15,W2,g,.01)
    # 둘레의 나무 의자 하나, 물통
    hb('BenchTop',1.6,3.0,-.25,.25,.42,.5,W1,g,.01); hb('BenchLeg',1.7,1.8,-.2,.2,0,.42,W2,g,.01); hb('BenchLeg',2.8,2.9,-.2,.2,0,.42,W2,g,.01)
    lathe('Tub',[(.30,0),(.34,.34),(.32,.34),(.28,.04)],(-1.4,-.9,0),W2,g,16)
    return g
well(-23,10)

# ================= 성벽과 성문(x -62, 성 밖이 -x) =================
GX=-62; GYC=10; GW=2.4; GH=3.6   # 문 가운데 y, 통로 반폭, 아치 시작 높이
def merlons(p,pts,z):
    for (x,y,rz) in pts: hb('Merlon',-.45,.45,-.35,.35,z,z+1.0,WALLST,grp('M',(x,y,0),p,rz),.01)
cw=grp('CityWall')
for (y0,y1) in((-20,GYC-GW),(GYC+GW,50)):
    hb('Wall',GX-1.6,GX+1.6,y0,y1,0,8,WALLST,cw,.02)
    merlons(cw,[(GX-1.25,y,math.pi/2) for y in [y0+.8+i*1.7 for i in range(int((y1-y0-1)/1.7))]],8)
vs=[]; k=16
arch=[(GYC-GW,GH)]+[(GYC-GW*math.cos(math.pi*i/k),GH+GW*math.sin(math.pi*i/k)) for i in range(1,k)]+[(GYC+GW,GH),(GYC+GW,8),(GYC-GW,8)]
prism('GateTop',arch,GX,3.2,WALLST,cw)
for s in(-1,1):   # 문 둘레 큰 아치 돌(바깥·안 양면)
    for i in range(k+1):
        a=math.pi*i/k; y=GYC-(GW+.3)*math.cos(a); z=GH+(GW+.3)*math.sin(a)
        hb('Voussoir',-.12,.12,-.28,.28,-.35,.35,STONE,grp('V',(GX+s*1.62,y,z),cw,0),.02,(math.pi/2-a,0,0))
# 탑 둘: 둥근 몸 + 원뿔 지붕
for s in(-1,1):
    ty=GYC+s*(GW+2.9)
    t=grp('Tower',(GX-.6,ty,0),cw)
    lathe('TowerBody',[(3.0,0),(3.0,11),(3.25,11),(3.25,11.25)],(0,0,0),WALLST,t,32)
    for i in range(14):
        a=2*math.pi*i/14; hb('Merlon',-.4,.4,-.3,.3,11.25,12.2,WALLST,grp('M',(3.05*math.cos(a),3.05*math.sin(a),0),t,a+math.pi/2),.01)
    lathe('TowerRoof',[(3.5,0),(.05,5.2),(0,5.2)],(0,0,11.9),ROOFS[2],t,32)
    for z in(4.0,7.5):   # 활 쏘는 좁은 창
        for a in(math.pi*.75,math.pi*1.25,math.pi):
            hb('Slit',-.05,.05,-.12,.12,-.6,.6,WINDARK,grp('S',(3.02*math.cos(a),3.02*math.sin(a),z),t,a),0)
# 성문 문짝: 안쪽(+x)으로 활짝 열려 통로 벽에 붙음
for s in(-1,1):
    lf=grp('GateLeaf',(GX+1.3,GYC+s*(GW-.05),0),cw,s*math.radians(88))
    for j in range(6): hb('GatePlank',.03,.13,-s*(j*.4)-.2,-s*(j*.4)+.2,0,GH+GW*.8,random.choice((W1,W2)),lf,.01)
    for z in(.6,2.0,3.6): hb('GateStrap',.13,.16,-s*2.35,s*.02,z,z+.12,IRON,lf,.005)
# 내려진 적 없는 쇠창살(통로 위에 걸림)
for i in range(7): hb('Portcullis',GX-.06,GX+.06,GYC-GW+.3+i*.7-.04,GYC-GW+.3+i*.7+.04,GH+GW-.9,GH+GW+.2,IRON,cw,.005)

# ================= 가게: 매장.blend의 건물과 안 물건 그대로 =================
with bpy.data.libraries.load(M+"매장.blend") as (s,d): d.collections=['Building','Shop']
for c in d.collections:
    if c:
        sc.collection.children.link(c); c.name='Shop_'+c.name.split('.')[0]
        def walk(cc):
            yield from cc.objects
            for ch in cc.children: yield from walk(ch)
        for o in walk(c):   # 매장 렌더에서 숨겨 둔 지붕을 다시 보이게(창 납 줄 자르는 상자는 그대로 숨김). all_objects는 막 불러온 직후엔 비어 있을 수 있음
            if not o.name.startswith('WinClip'): o.hide_render=False

# ================= 소품: 통·궤짝·수레·벽 랜턴(밤에 켬) =================
def barrel(x,y,h=.85,r=.32):
    g=grp('Barrel',(x,y,0)); lathe('Barrel',[(r*.86,0),(r,h*.3),(r*1.04,h*.5),(r,h*.7),(r*.86,h)],(0,0,0),W1,g,18)
    for z in(.12,.5,.88): lathe('Hoop',[(r*(.9 if z!=.5 else 1.05),0),(r*(.9 if z!=.5 else 1.05)+.012,.05)],(0,0,h*z-.025),IRON,g,18,flat=True)
    return g
def crate(x,y,s=.6,rz=0):
    g=grp('Crate',(x,y,0),None,rz); hb('Crate',-s/2,s/2,-s/2,s/2,0,s,W2,g,.01)
    for z in(.05,s-.05): hb('CrateBand',-s/2-.01,s/2+.01,-s/2-.01,s/2+.01,z-.04,z+.04,W1,g,.006)
    return g
def lantern(x,y,face_y):   # 벽 까치발 + 유리 상자 + 점광원(NightLight, 낮에는 꺼짐)
    g=grp('WallLantern',(x,y,2.35))
    d=face_y
    hb('LBracket',-.03,.03,0,d*.38,.20,.25,IRON,g,.004) if d>0 else hb('LBracket',-.03,.03,d*.38,0,.20,.25,IRON,g,.004)
    yc=d*.38
    hb('LGlass',-.11,.11,yc-.11,yc+.11,-.16,.12,LAMPGL,g,.01); hb('LTop',-.14,.14,yc-.14,yc+.14,.12,.17,IRON,g,.006); hb('LBot',-.13,.13,yc-.13,yc+.13,-.2,-.16,IRON,g,.006)
    ld=bpy.data.lights.new('NightLight','POINT'); ld.energy=0; ld.color=(1,.62,.28); ld.shadow_soft_size=.15
    lo=bpy.data.objects.new('NightLight',ld); lo.location=(x,y+yc,2.35); col.objects.link(lo)
    return g
for (x,y) in((-36.2,6.9),(-35.6,7.5),(-50.5,13.3),(-13.5,-1.4),(-12.9,-.8),(-7.4,6.9)): barrel(x,y)
for (x,y,rz) in((-36.4,13.1,.2),(-35.7,12.9,.6),(-24.6,-1.3,.3),(19.5,6.6,.1),(-48.7,6.8,.4)): crate(x,y,.6,rz)
# 손수레(성문 안쪽): 바퀴 둘 + 짐칸 + 건초
cart=grp('Cart',(-56.5,12.3,0),None,math.radians(-12))
hb('CartBed',-1.0,1.0,-.6,.6,.55,.65,W1,cart,.01)
for s in(-1,1): hb('CartSide',-1.0,1.0,s*.6-.04,s*.6+.04,.65,1.0,W2,cart,.01)
for s in(-1,1): lathe('Wheel',[(.48,-.05),(.48,.05)],(0,s*.68,.48),W2,cart,20,rot=(0,0,0)).rotation_euler=(math.pi/2,0,0)
for s in(-1,1): hb('Shaft',1.0,2.6,s*.45-.04,s*.45+.04,.55,.63,W2,cart,.01)
blob2('HayLoad',(.85,.5,.35),(0,0,.85),HAY,cart,2)
# 밤 랜턴: 성문 안, 광장 둘레, 불탄 집 맞은편, 가게 길
for (x,y,fy) in((-59.2,6.05,1),(-59.2,13.95,-1),(-37.5,6.05,1),(-33.5,-1.95,1),(-14,-1.95,1),(-33,21.95,-1),(-13,21.95,-1),(-2,13.95,-1),(16,13.95,-1),(23,6.05,1)): lantern(x,y,fy)
result={'objects':len(bpy.data.objects)}

# ================= 다듬기(2026-12-20): 배경 나무·언덕, 면 수 줄이기 =================
FOL=[tex('Foliage',(.20,.38,.14),(.12,.26,.08),(.32,.50,.20),.9,.14,.001,.5,0,4),
     tex('Foliage2',(.26,.42,.16),(.16,.30,.09),(.38,.55,.22),.9,.14,.001,.5,0,4)]
BARK=tex('Bark',(.22,.14,.08),(.14,.09,.05),(.30,.20,.12),.9,.14,.01,.5,0,12)
HILL=tex('Hill',(.30,.42,.20),(.22,.33,.14),(.40,.52,.28),.95,.1,.001,.3,0,2)
def tree(x,y,s=1.0,seed=0):
    r=random.Random(seed); g=grp('Tree',(x,y,0),None,r.uniform(0,6.28))
    lathe('Trunk',[(.22*s,0),(.16*s,2.2*s),(0,2.3*s)],(0,0,0),BARK,g,8)
    m=r.choice(FOL)
    for (dx,dy,dz,k) in((0,0,3.0,1.0),(.8,.3,2.6,.75),(-.7,-.4,2.7,.7),(.1,-.6,3.6,.7)):
        blob2('Canopy',(1.25*k*s,1.15*k*s,1.05*k*s),(dx*s,dy*s,dz*s),m,g,2)
    return g
rt=random.Random(3)
# 집 줄 뒤(지붕 사이로 보임), 성 밖, 광장 남쪽 집 뒤
spots=[(x,y) for x in range(-58,34,6) for y in(-9,-14,27,32)]+[(-36+rt.uniform(-2,2),y) for y in(32,37)]+[(x,y) for x in(-70,-80,-92) for y in(-6,-18,26,38,50)]
for i,(x,y) in enumerate(spots):
    if (-34<x<-12 and -12<y<0) or (-42<x<-5 and 20<y<31): continue   # 광장 남쪽 집·광장 북쪽 집과 겹치는 자리
    if rt.random()<.75: tree(x+rt.uniform(-1.5,1.5),y+rt.uniform(-1.5,1.5),rt.uniform(.9,1.4),i)
for (x,y,sx,sy,h) in((-20,95,70,25,14),(40,90,60,22,11),(-90,90,50,20,12),(-150,20,25,70,10),(95,20,22,60,9)):   # 먼 언덕
    blob2('Hill',(sx,sy,h),(x,y,-1),HILL,None,2)
# 면 수: 둥근 모서리(Bevel)를 1단으로(멀리서 보는 배경이라 차이 없음), 기와 줄·잔해·뼈대 작은 조각은 모서리 없앰
for o in ST.all_objects:
    if o.type!='MESH': continue
    b=o.modifiers.get('Bevel')
    if not b: continue
    if o.name.split('.')[0] in('TileRow','Debris','TileShard','Joist','Merlon','ShutPlank','FLeaf','FBloom','Slit','Voussoir'): o.modifiers.remove(b)
    else: b.segments=1
result={'objects':len(bpy.data.objects)}
