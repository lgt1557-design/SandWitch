# 화덕 둘레: 장작 보관(후보 A 벽돌 칸, B 나무 선반, C 바구니+더미 중 B로 확정, 사용자 2026-12-19), 화덕 도구(빵 삽, 부지깽이, 재 양동이), 장작 패는 그루터기와 도끼.
# Blender MCP에서 exec로 실행한다. 화덕(화덕_질감.blend)을 불러와 옆에 놓고 같은 조명·질감 함수(oven.py의 tex)를 쓴다.
import bpy, math, random, os
from mathutils import Vector, Matrix
ROOT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"
random.seed(11)
bpy.ops.wm.read_homefile(use_empty=True)
sc=bpy.context.scene; col=sc.collection
# oven.py의 재질 함수 그대로 가져옴(그림체 맞추기)
src=open(os.path.join(ROOT,"만들기","oven.py"),encoding="utf8").read()
exec(src[src.index("def mat("):src.index("BR=[")],globals())
BR=[tex('Brick1',(.47,.135,.042),(.35,.085,.026),(.66,.25,.10)),tex('Brick2',(.40,.105,.034),(.30,.07,.022),(.58,.20,.08)),
    tex('Brick3',(.52,.17,.055),(.40,.11,.034),(.70,.30,.13))]
MORT=mat('Mortar2',(.16,.06,.03))
BARK=tex('Bark',(.20,.085,.030),(.10,.038,.014),(.24,.11,.045),.9,.25,.001,1.0,0,14)
PLANK=tex('Plank',(.42,.24,.11),(.30,.16,.07),(.56,.36,.19),.8,.18,.02,.5,0,4)
IRONT=tex('IronT',(.07,.065,.066),(.04,.037,.038),(.17,.15,.14),.55,.15,.02,.4,.4,9)
WICK=tex('Wicker',(.55,.38,.17),(.42,.27,.11),(.68,.50,.27),.85,.2,.01,.6,0,8)
ASH=mat('Ash',(.30,.29,.28),.95)
def woodend(n,light,ring):
    # 나이테: 통나무 축(로컬 z)에서의 거리로 띠를 만든다. 쪼갠 면에서는 결이 된다
    x=bpy.data.materials.new(n); x.use_nodes=True; nt=x.node_tree; N=nt.nodes; L=nt.links; b=N['Principled BSDF']; b.inputs['Roughness'].default_value=.85
    tc=N.new('ShaderNodeTexCoord'); sp=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['Object'],sp.inputs[0])
    cb=N.new('ShaderNodeCombineXYZ'); L.new(sp.outputs[0],cb.inputs[0]); L.new(sp.outputs[1],cb.inputs[1])
    w=N.new('ShaderNodeTexWave'); w.wave_type='RINGS'; w.inputs['Scale'].default_value=2.2; w.inputs['Distortion'].default_value=2.5; w.inputs['Detail'].default_value=1
    L.new(cb.outputs[0],w.inputs['Vector'])
    r=N.new('ShaderNodeValToRGB'); L.new(w.outputs['Fac'],r.inputs[0]); e=r.color_ramp.elements
    e[0].position=.15; e[0].color=(*ring,1); e[1].position=.55; e[1].color=(*light,1)
    L.new(r.outputs[0],b.inputs['Base Color'])
    bp=N.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.25; L.new(w.outputs['Fac'],bp.inputs['Height']); L.new(bp.outputs[0],b.inputs['Normal'])
    return x
WOOD=woodend('WoodEnd',(.52,.30,.13),(.32,.16,.06))
def link(o): col.objects.link(o); return o
def logpiece(r,length,kind,name='Firewood',seg=14):
    """kind 0 통나무, 1 반쪽, 2 사분의 일. 로컬 z가 길이 방향, 원점이 나무 중심(나이테 중심)."""
    span={0:2*math.pi,1:math.pi,2:math.pi/2}[kind]; a0=random.uniform(0,2*math.pi); K=seg if kind==0 else max(4,int(seg*span/(2*math.pi))+2)
    arc=[]
    for k in range(K if kind==0 else K+1):
        a=a0+span*k/(K if kind==0 else K); rr=r*random.uniform(.93,1.03)
        arc.append((math.cos(a)*rr,math.sin(a)*rr))
    ring=arc if kind==0 else [(0,0)]+arc
    M=len(ring); h=length/2*random.uniform(.9,1.08)
    vs=[(x,y,-h) for x,y in ring]+[(x,y,h) for x,y in ring]
    fs=[tuple(range(M-1,-1,-1)),tuple(range(M,2*M))]; mi=[1,1]
    for j in range(M):
        j2=(j+1)%M; fs.append((j,j2,j2+M,j+M))
        bark = kind==0 or (j>=1 and j2>=1 and j2!=0)   # 원호 쪽 면 = 껍질, 중심을 지나는 면 = 쪼갠 속살
        mi.append(0 if bark else 1)
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs); me.materials.append(BARK); me.materials.append(WOOD)
    for p,m in zip(me.polygons,mi): p.material_index=m; p.use_smooth=(m==0)
    o=link(bpy.data.objects.new(name,me))
    b=o.modifiers.new('B','BEVEL'); b.width=.006; b.segments=2; b.limit_method='ANGLE'
    # 끝이 살짝 비스듬히 잘림
    for v in me.vertices:
        if abs(v.co.z)>0.001: v.co.z+=v.co.x*random.uniform(-.25,.25)
    return o
def place(o,loc,axis,spin=None):
    """axis: 'x' 또는 'y' = 통나무 길이 방향"""
    s=random.uniform(0,2*math.pi) if spin is None else spin
    R=Matrix.Rotation(s,4,'Z')
    R=(Matrix.Rotation(math.pi/2,4,'X') if axis=='y' else Matrix.Rotation(math.pi/2,4,'Y'))@R
    R=Matrix.Rotation(random.uniform(-.04,.04),4,'Z')@R
    o.matrix_world=Matrix.Translation(loc)@R
def stack(x0,x1,z0,z1,y,length,axis='y',r=(.045,.062)):
    """x0~x1 너비, z0~z1 높이 안에 통나무를 끝이 보이게 쌓는다"""
    z=z0; row=0
    while True:
        rr=r[1]; z+=rr*.95
        if z+rr*.6>z1: break
        x=x0+rr+(rr*.9 if row%2 else 0)
        while x+rr<=x1+.005:
            k=random.choice((0,0,1,1,2)); ri=random.uniform(*r)*(1.0 if k==0 else 1.35)
            o=logpiece(ri,length,k); place(o,Vector((x+random.uniform(-.01,.01),y+random.uniform(-.03,.03),z+random.uniform(-.01,.01))),axis)
            x+=rr*1.9
        z+=rr*.85; row+=1
def box(n,size,loc,m,bev=.02,rot=None,jit=False):
    s=[v/2 for v in size]; vs=[(x*s[0],y*s[1],z*s[2]) for x in(-1,1) for y in(-1,1) for z in(-1,1)]
    if jit: vs=[tuple(c-math.copysign(random.uniform(0,.005),c) for c in v) for v in vs]
    fs=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    me=bpy.data.meshes.new(n); me.from_pydata(vs,[],fs); me.materials.append(m)
    o=link(bpy.data.objects.new(n,me)); o.location=loc; o['sz']=[float(v) for v in size]
    if rot: o.rotation_euler=rot
    if bev:
        b=o.modifiers.new('Bevel','BEVEL'); b.width=min(bev,min(size)*.45); b.segments=3
        for p in me.polygons: p.use_smooth=True
        o.modifiers.new('WN','WEIGHTED_NORMAL')
    return o
import bmesh
def cyl(nm,r,h,loc,rot,m,r2=None,v=20,smooth=True):
    bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=v,radius1=r,radius2=r if r2 is None else r2,depth=h)
    me=bpy.data.meshes.new(nm); bm.to_mesh(me); bm.free(); o=link(bpy.data.objects.new(nm,me)); o.location=loc; o.rotation_euler=rot; o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth=smooth and len(p.vertices)==4
    return o
def torus(nm,R,r,loc,rot,m,zmin=None):
    bm=bmesh.new(); A,B=40,8
    V=[[bm.verts.new(((R+r*math.cos(b))*math.cos(a),(R+r*math.cos(b))*math.sin(a),r*math.sin(b))) for b in (2*math.pi*j/B for j in range(B))] for a in (2*math.pi*i/A for i in range(A))]
    for i in range(A):
        for j in range(B): bm.faces.new((V[i][j],V[(i+1)%A][j],V[(i+1)%A][(j+1)%B],V[i][(j+1)%B]))
    me=bpy.data.meshes.new(nm); bm.to_mesh(me); bm.free(); o=link(bpy.data.objects.new(nm,me)); o.location=loc; o.rotation_euler=rot; me.materials.append(m)
    for p in me.polygons: p.use_smooth=True
    return o
def group(name,objs,at):
    bpy.context.view_layer.update()   # 위치를 속성으로 준 물체의 matrix_world를 먼저 계산
    e=link(bpy.data.objects.new(name,None))
    for o in objs:
        mw=o.matrix_world.copy(); o.parent=e; o.matrix_world=mw
    e.location=at; return e
def newobjs(f):
    before=set(bpy.data.objects); f(); return [o for o in bpy.data.objects if o not in before and o.parent is None]

# --- A: 화덕과 같은 벽돌로 쌓은 장작 칸 (앞이 트임). 너비 0.95, 깊이 0.62, 높이 0.85
def candA():
    W,D,H,T=.95,.62,.85,.12; RH=H/6
    for r in range(6):
        z=(r+.5)*RH
        for sx in(-1,1):   # 옆벽
            n=2 if r%2 else 1
            for k in range(n): box('BinBrick',(T,D/n-.007,RH-.007),(sx*(W/2-T/2),-D/2+(k+.5)*D/n,z),random.choice(BR),.022,jit=True)
        x=-W/2+T; first=True   # 뒷벽
        while x<W/2-T-.01:
            w=.22 if first and r%2 else random.uniform(.3,.4); first=False; e=min(W/2-T,x+w)
            if W/2-T-e<.1: e=W/2-T
            box('BinBrick',(e-x-.007,T,RH-.007),((x+e)/2,D/2-T/2,z),random.choice(BR),.022,jit=True); x=e
    box('BinFloor',(W-2*T+.01,D-T,.06),(0,-T/2,.03),random.choice(BR),.015)
    # 벽돌 틈으로 보이는 줄눈(뒤·옆 벽 안쪽에만)
    box('BinMortar',(W-.05,T-.05,H-.02),(0,D/2-T/2,H/2),MORT,0)
    for sx in(-1,1): box('BinMortar',(T-.05,D-.05,H-.02),(sx*(W/2-T/2),0,H/2),MORT,0)
    stack(-W/2+T+.005,W/2-T-.005,.06,H+.06,-.05,.50)
    box('BinTop',(W+.03,D+.03,.07),(0,0,H+.035),random.choice(BR),.022)
# --- B: 나무 선반 2단. 너비 1.0, 깊이 0.42, 높이 1.15
def candB():
    W,D,H,P=1.0,.42,1.15,.055
    for sx in(-1,1):
        for sy in(-1,1): box('RackPost',(P,P,H),(sx*(W/2-P/2),sy*(D/2-P/2),H/2),PLANK,.008)
    for z in(.10,.58):
        for k in range(3): box('RackSlat',(W-.01,D/3-.012,.035),(0,-D/2+(k+.5)*D/3,z),PLANK,.006)
    for sx in(-1,1): box('RackSide',(P*.8,D,.05),(sx*(W/2-P/2),0,H-.03),PLANK,.008)
    box('RackBrace',(W,.03,.05),(0,D/2-.02,H-.03),PLANK,.006)
    stack(-W/2+P,W/2-P,.12,.57,0,.40)
    stack(-W/2+P,W/2-P,.60,1.00,0,.40)
# --- C: 엮은 바구니에 꽂힌 장작 + 바닥에 쌓은 더미
def candC():
    R,Hb=.26,.40; n=22
    for i in range(n):   # 세로 살
        a=2*math.pi*i/n; o=box('BasketRib',(.035,.018,Hb),(math.cos(a)*R,math.sin(a)*R,Hb/2),WICK,.007); o.rotation_euler=(0,0,a+math.pi/2)
    for z in(.05,.14,.23,.32,.39):
        torus('BasketBand',R+.004,.016 if z<.39 else .024,(0,0,z),(0,0,0),WICK)
    box('BasketBottom',(2*R*.95,2*R*.95,.03),(0,0,.015),WICK,.01)
    for i in range(9):   # 비스듬히 꽂힌 장작
        a=2*math.pi*i/9+random.uniform(-.2,.2); d=random.uniform(.05,.15)
        o=logpiece(random.uniform(.045,.06),.62,random.choice((0,1,2)))
        o.matrix_world=Matrix.Translation((math.cos(a)*d,math.sin(a)*d,.33))@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(random.uniform(.10,.25),4,'Y')@Matrix.Rotation(random.uniform(0,6),4,'Z')
    # 옆에 낮게 쌓은 더미 (3단 피라미드)
    for row,(nx,z) in enumerate(((5,.055),(4,.15),(3,.245))):
        for k in range(nx):
            o=logpiece(random.uniform(.05,.06),.55,random.choice((0,0,1,2)))
            place(o,Vector((.58,(k-(nx-1)/2)*.115,z)),'x')   # 벽을 따라 눕힘
# --- 화덕 도구: 빵 삽, 부지깽이, 재 양동이
def tools():
    # 화덕 왼쪽 옆벽(+x 쪽이 벽)을 따라: 빵 삽, 부지깽이는 벽에 기대고, 재 양동이는 바닥에
    import bmesh
    parts=[cyl('PeelHandle',.016,1.0,(0,0,.08+.5),(0,0,0),PLANK,v=10)]
    prof=[(-.035,0),(-.045,.04),(-.11,.10),(-.12,.24),(-.10,.29),(-.05,.31),(0,.315)]
    pts=[(x,z) for x,z in prof]+[(-x,z) for x,z in reversed(prof[:-1])]
    bm=bmesh.new(); top=[bm.verts.new((x,.007,z)) for x,z in pts]; bot=[bm.verts.new((x,-.007,z)) for x,z in pts]
    n=len(pts); bm.faces.new(top); bm.faces.new(bot[::-1])
    for i in range(n): j=(i+1)%n; bm.faces.new((top[i],top[j],bot[j],bot[i]))
    me=bpy.data.meshes.new('PeelBlade'); bm.to_mesh(me); bm.free(); me.materials.append(PLANK)
    b=link(bpy.data.objects.new('PeelBlade',me)); b.location=(0,0,1.02); b['sz']=[.24,.014,.32]; b.rotation_euler=(0,0,math.pi/2)
    m=b.modifiers.new('B','BEVEL'); m.width=.005; m.segments=2; parts.append(b)
    pk=[cyl('PokerRod',.009,1.0,(0,-.22,.52),(0,0,0),IRONT,v=8),torus('PokerRing',.04,.009,(0,-.22,1.06),(0,0,math.pi/2),IRONT),cyl('PokerHook',.008,.08,(.025,-.22,.04),(0,math.radians(60),0),IRONT,v=8)]
    cyl('Bucket',.13,.24,(-.20,-.50,.12),(0,0,0),IRONT,r2=.16,v=24)
    cyl('BucketAsh',.148,.01,(-.20,-.50,.215),(0,0,0),ASH,v=24)
    t=torus('BucketHandle',.16,.006,(-.20,-.50,.24),(math.pi/2,0,0),IRONT)
    bm=bmesh.new(); bm.from_mesh(t.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.y<0],context='VERTS'); bm.to_mesh(t.data); bm.free()
    bpy.context.view_layer.update()
    for o in parts+pk: o.matrix_world=Matrix.Rotation(math.radians(7),4,'Y')@o.matrix_world   # 위가 벽 쪽으로 기움
    # 사용자가 Blender에서 고친 값(2026-12-19): 고리를 세우고, 갈고리를 막대 끝에 붙임
    pk[1].location=(.1292,-.22,1.0521); pk[1].rotation_euler=(-1.4603,0,1.5708)
    pk[2].location=(.0338,-.22,.0367); pk[2].rotation_euler=(0,1.1694,0)
# --- 장작 패는 곳: 그루터기 + 박힌 도끼 + 쪼갠 장작과 나무 부스러기 (사용자 요청 2026-12-19)
def chop():
    st=logpiece(.21,.40,0,'ChopStump',seg=28); st.location=(0,0,.20); st.rotation_euler=(0,0,random.uniform(0,6))
    for v in st.data.vertices:            # 윗면은 평평하게(도끼질 받는 면)
        if v.co.z>0: v.co.z=.20
    # 도끼: 로컬 z = 자루, +x = 날. 자루 끝 근처에 머리
    hz=.56; parts=[cyl('AxeHandle',.016,.60,(0,0,.30),(0,0,0),PLANK,r2=.019,v=10)]
    vs=[]; fs=[]
    prof=[(-.035,.028,.045),(.0,.024,.040),(.07,.014,.055),(.14,.003,.075)]   # (x, 반두께, 반높이): 뒤통수 → 날
    for x,th,hh in prof:
        for sy,sz in((-1,-1),(1,-1),(1,1),(-1,1)): vs.append((x,sy*th,hz+sz*hh))
    for i in range(len(prof)-1):
        for k in range(4): a,b=i*4+k,i*4+(k+1)%4; fs.append((a,b,b+4,a+4))
    fs.append((3,2,1,0)); n=len(prof)-1; fs.append((n*4,n*4+1,n*4+2,n*4+3))
    me=bpy.data.meshes.new('AxeHead'); me.from_pydata(vs,[],fs); me.materials.append(IRONT)
    hd=link(bpy.data.objects.new('AxeHead',me)); b=hd.modifiers.new('B','BEVEL'); b.width=.004; b.segments=2
    hd['sz']=[.18,.06,.15]; parts.append(hd)
    R=Matrix.Rotation(math.radians(200),4,'Z')@Matrix.Rotation(math.radians(118),4,'Y')   # 날은 아래로 박히고 자루는 위로 들림
    edge=Vector((.14,0,hz)); T=Vector((.02,.02,.40-.035))-(R@edge)   # 날이 윗면에 3.5cm 박힘
    for o in parts: o.matrix_world=Matrix.Translation(T)@R@Matrix.Translation(o.location)
    # 둘레에 쪼갠 장작 두 개와 부스러기
    for (x,y,a,k) in((.36,.08,.4,0),(.30,-.24,-.9,1)):
        o=logpiece(.055,.30,k,seg=18); o.matrix_world=Matrix.Translation((x,y,.055 if k==0 else .0))@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(math.pi/2,4,'Y')@Matrix.Rotation(math.pi/2,4,'Z')   # 반쪽은 쪼갠 면이 바닥
    for i in range(14):
        a=random.uniform(0,2*math.pi); d=random.uniform(.24,.45)
        box('Chip',(random.uniform(.03,.06),random.uniform(.012,.025),.006),(math.cos(a)*d,math.sin(a)*d,.003),WOOD,.002,rot=(0,0,random.uniform(0,6)))
for f,name,at in((candB,"Firewood_Rack",(0,0,0)),(tools,"Oven_Tools",(0,0,0)),(chop,"Chop_Block",(0,0,0))):   # A 벽돌 칸·C 바구니는 고르지 않음(함수는 기록으로 남김)
    g=group(name,newobjs(f),at)
result={'ok':[o.name for o in bpy.data.objects if o.type=='EMPTY']}
