# 화덕 위 벽돌 아치 덮개 (사용자 요청 2026-12-19): 아치형 벽돌로 쌓고, 앞은 트여 벨트가 보이고,
# 양옆은 트여 샌드위치가 지나간다. 뒤는 화덕 뒷벽을 그대로 올린 벽에서 아치가 앞으로 휘어 나온다.
# 화덕_둘레.blend 안에서 exec로 실행한다(화덕 오브젝트가 이미 불러와져 있음). 후보 2개를 만든다.
import bpy, math, random, os
from mathutils import Vector, Matrix
ROOT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"
src=open(os.path.join(ROOT,"만들기","oven.py"),encoding="utf8").read()
exec(src[src.index("def mat("):src.index("BR=[")],globals())
def getmat(n,*a):
    return bpy.data.materials.get(n) or tex(n,*a)
BR=[getmat('Brick1',(.47,.135,.042),(.35,.085,.026),(.66,.25,.10)),getmat('Brick2',(.40,.105,.034),(.30,.07,.022),(.58,.20,.08)),
    getmat('Brick3',(.52,.17,.055),(.40,.11,.034),(.70,.30,.13))]
SAND=getmat('Sand',(.58,.37,.155),(.45,.265,.10),(.74,.53,.28))
MORT=bpy.data.materials.get('Mortar') or mat('Mortar',(.16,.06,.03))
col=bpy.context.scene.collection
# 화덕 치수(oven.py와 같음)
HX,HY,ZT,T=1.5229,.62,1.15,.17; RH=ZT/6
def brickmat(): return SAND if random.random()<.12 else random.choice(BR)
def link(o): col.objects.link(o); return o
def wedge(name,x0,x1,a0,a1,ri,ro,cy,cz,m,bev=.02,seg=2):
    """x0~x1 길이, 각 a0~a1, 반지름 ri~ro인 굽은 벽돌. 각 0 = 뒤(+y), 각이 커지면 위를 지나 앞(-y)으로."""
    vs=[]; K=seg
    for x in(x0,x1):
        for r in(ri,ro):
            for k in range(K+1):
                a=a0+(a1-a0)*k/K; vs.append((x,cy+r*math.cos(a),cz+r*math.sin(a)))
    n=K+1
    def v(ix,ir,k): return ix*2*n+ir*n+k
    fs=[]
    for k in range(K):
        fs.append((v(0,0,k),v(0,0,k+1),v(1,0,k+1),v(1,0,k)))       # 안쪽
        fs.append((v(0,1,k),v(1,1,k),v(1,1,k+1),v(0,1,k+1)))       # 바깥
        fs.append((v(0,0,k),v(0,1,k),v(0,1,k+1),v(0,0,k+1)))       # 왼 끝
        fs.append((v(1,0,k),v(1,0,k+1),v(1,1,k+1),v(1,1,k)))       # 오른 끝
    fs.append((v(0,0,0),v(1,0,0),v(1,1,0),v(0,1,0)))
    fs.append((v(0,0,K),v(0,1,K),v(1,1,K),v(1,0,K)))
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs); me.materials.append(m)
    # 면 방향을 바깥으로 맞춤
    import bmesh
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
    o=link(bpy.data.objects.new(name,me)); o['sz']=[x1-x0,ro-ri,(a1-a0)*(ri+ro)/2]
    if bev:
        b=o.modifiers.new('Bevel','BEVEL'); b.width=bev; b.segments=3; b.limit_method='ANGLE'
        for p in me.polygons: p.use_smooth=True
        o.modifiers.new('WN','WEIGHTED_NORMAL')
    return o
def box(n,size,loc,m,bev=.028):
    s=[v/2 for v in size]; vs=[(x*s[0],y*s[1],z*s[2]) for x in(-1,1) for y in(-1,1) for z in(-1,1)]
    vs=[tuple(c-math.copysign(random.uniform(0,.005),c) for c in v) for v in vs]
    fs=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    me=bpy.data.meshes.new(n); me.from_pydata(vs,[],fs); me.materials.append(m)
    o=link(bpy.data.objects.new(n,me)); o.location=loc; o['sz']=[float(v) for v in size]
    b=o.modifiers.new('Bevel','BEVEL'); b.width=min(bev,min(size)*.45); b.segments=3
    for p in me.polygons: p.use_smooth=True
    o.modifiers.new('WN','WEIGHTED_NORMAL'); return o
def backwall(z0,z1,y0,y1):
    """화덕 뒷벽을 z0~z1까지 이어 쌓음(반 장씩 엇갈림)"""
    rows=max(1,round((z1-z0)/RH)); h=(z1-z0)/rows
    for r in range(rows):
        z=z0+(r+.5)*h; x=-HX; first=True
        while x<HX-.01:
            w=random.uniform(.34,.5)
            if first and r%2: w=.22
            first=False; e=min(HX,x+w)
            if HX-e<.14: e=HX
            box('ArchWall',(e-x-.007,y1-y0,h-.007),((x+e)/2,(y0+y1)/2,z),brickmat()); x=e
    box('ArchWallMortar',(2*HX-.06,y1-y0-.05,z1-z0),(0,(y0+y1)/2,(z0+z1)/2),MORT,0)
def vault(name,cy,cz,ri,thick,a_end,a_start=0.0,lip=True):
    """뒤(각 a_start)에서 앞(a_end)까지 휘는 벽돌 덮개. 줄마다 벽돌 길이를 엇갈리게"""
    ro=ri+thick; n=max(3,round((a_end-a_start)*(ri+ro)/2/.10)); da=(a_end-a_start)/n
    for i in range(n):
        a0=a_start+i*da+.0035/ri*2; a1=a_start+(i+1)*da-.0035/ri*2; x=-HX; first=True
        while x<HX-.01:
            w=random.uniform(.30,.42)
            if first and i%2: w=.17
            first=False; e=min(HX,x+w)
            if HX-e<.12: e=HX
            wedge(name,x+.0035,e-.0035,a0,a1,ri,ro,cy,cz,brickmat(),.016); x=e
    # 틈 뒤의 줄눈 판
    wedge(name+'Mortar',-HX+.02,HX-.02,a_start,a_end,ri+.025,ro-.025,cy,cz,MORT,0,seg=16)
    # 앞 끝을 마감하는 밝은 쐐기돌 줄(화덕 아궁이 아치와 같은 색)
    ARCH=bpy.data.materials.get('Arch')
    if ARCH and lip:
        x=-HX
        while x<HX-.01:
            e=min(HX,x+random.uniform(.26,.34))
            if HX-e<.10: e=HX
            wedge(name+'Lip',x+.0035,e-.0035,a_end-.004,a_end+.10/ri,ri-.01,ro+.015,cy,cz,ARCH,.02); x=e
def group(name,f):
    before=set(bpy.data.objects); f(); bpy.context.view_layer.update()
    e=link(bpy.data.objects.new(name,None))
    for o in bpy.data.objects:
        if o not in before and o is not e and o.parent is None:
            mw=o.matrix_world.copy(); o.parent=e; o.matrix_world=mw
    return e
YB=HY-T   # 뒷벽 안쪽 면
# A: 높고 깊은 덮개. 뒷벽을 두 줄 올리고, 반지름 0.55로 머리 위를 지나 앞으로 약 40도 넘어옴
def A():
    random.seed(21); zs=ZT+2*RH
    backwall(ZT,zs,YB,HY); vault('ArchA',YB-.55,zs,.55,.15,math.radians(140))
# B: 낮고 얕은 덮개. 뒷벽 한 줄, 반지름 0.45, 머리 위까지만(앞이 더 넓게 트임) + 굴뚝
def B():
    random.seed(22); zs=ZT+RH
    backwall(ZT,zs,YB,HY); vault('ArchB',YB-.45,zs,.45,.14,math.radians(112))
    # 굴뚝: 덮개 꼭대기 뒤쪽에 작은 벽돌 굴뚝
    yc=YB-.20; cz=zs+math.sqrt(.59**2-(yc-(YB-.45))**2)   # 덮개 바깥 면 높이에 얹음
    for r in range(4):
        z=cz-.07+(r+.5)*.17
        for sx in(-1,1): box('Chimney',(.09,.30,.163),(sx*.105,yc,z),brickmat(),.02)
        for sy in(-1,1): box('Chimney',(.12,.09,.163),(0,yc+sy*.105,z),brickmat(),.02)
# C (사용자 2026-12-19, A·B를 고침): 닫힌 벽돌 터널. 앞·뒤 벽 위에 반원 아치 지붕.
#  앞면은 아궁이처럼 가운데만 네모나게 뚫려 벨트가 보이고, 양 끝 벽은 샌드위치가 드나드는 구멍만 뚫림.
WIN=(.65,ZT,ZT+3*RH)      # 앞 창: x 반폭, 아래·위 높이(벽돌 세 줄 = 0.57m. 사용자: 크게 → 세로를 반만큼 더)
SIDE=(.30,ZT,ZT+RH)       # 옆 구멍: y 반폭, 아래·위 높이
def course(name,ax,lo,hi,z,h,hole,fixed,thick,mat=None):
    """ax 방향('x' 앞뒤 벽, 'y' 옆벽)으로 lo~hi 한 줄 쌓음. hole=(반폭) 이 줄에서 뚫을 가운데 폭"""
    segs=[(lo,-hole),(hole,hi)] if hole else [(lo,hi)]
    for a,b in segs:
        x=a; first=True
        while x<b-.01:
            w=random.uniform(.30,.45)
            if first and round(z/h)%2: w=w*.55
            first=False; e=min(b,x+w)
            if b-e<.12: e=b
            if e-x>.04:
                c=(x+e)/2; L=e-x-.007
                if ax=='x': box(name,(L,thick,h-.007),(c,fixed,z),mat or brickmat())
                else: box(name,(thick,L,h-.007),(fixed,c,z),mat or brickmat())
            x=e
def C():
    random.seed(23); ARCH=bpy.data.materials.get('Arch') or SAND
    rows=4; zs=ZT+rows*RH; ri=HY-T   # 창 위 인방돌 자리까지 벽을 네 줄로
    for r in range(rows):
        z=ZT+(r+.5)*RH
        course('TunnelFront','x',-HX,HX,z,RH,WIN[0] if WIN[1]<=z<=WIN[2] else 0,-HY+T/2,T)
        course('TunnelBack','x',-HX,HX,z,RH,0,HY-T/2,T)
        for sx in(-1,1): course('TunnelEnd','y',-ri,ri,z,RH,SIDE[0] if SIDE[1]<=z<=SIDE[2] else 0,sx*(HX-T/2),T)
    # 아치 지붕(뒤에서 앞까지 반원), 끝면에 쐐기 벽돌이 둥글게 보임
    vault('TunnelVault',0,zs,ri,T,math.pi,0,lip=False)
    # 옆벽의 반원 윗부분: 줄마다 아치 안쪽 폭에 맞춰 자름 + 뒤에 줄눈 판
    z0=zs
    while z0<zs+ri-.06:
        z1=min(z0+RH,zs+ri); zc=(z0+z1)/2; half=math.sqrt(max(ri*ri-(z1-zs)**2,0))
        for sx in(-1,1):
            if half>.06: course('TunnelEnd','y',-half,half,zc,z1-z0,0,sx*(HX-T/2),T)
        z0=z1
    import bmesh
    for sx in(-1,1):
        bm=bmesh.new(); K=24
        vs=[bm.verts.new((sx*(HX-T/2),ri*math.cos(math.pi*k/K)*.999,zs+ri*math.sin(math.pi*k/K)*.999)) for k in range(K+1)]
        bm.faces.new(vs); me=bpy.data.meshes.new('TunnelEndMortar'); bm.to_mesh(me); bm.free(); me.materials.append(MORT)
        o=link(bpy.data.objects.new('TunnelEndMortar',me)); s=o.modifiers.new('S','SOLIDIFY'); s.thickness=T-.05; s.offset=0
    # 벽 뒤 줄눈 판: 창·구멍 자리는 비움
    def mortar(ax,lo,hi,hole,fixed,top):
        for a,b in((lo,-hole-.02),(hole+.02,hi)):
            c,L=(a+b)/2,b-a
            box('TunnelMortar',(L,T-.05,zs-ZT) if ax=='x' else (T-.05,L,zs-ZT),(c,fixed,(ZT+zs)/2) if ax=='x' else (fixed,c,(ZT+zs)/2),MORT,0)
        h=zs-top; box('TunnelMortar',(2*hole+.06,T-.05,h) if ax=='x' else (T-.05,2*hole+.06,h),(0,fixed,top+h/2) if ax=='x' else (fixed,0,top+h/2),MORT,0)
    mortar('x',-HX+.03,HX-.03,WIN[0],-HY+T/2,WIN[2]); mortar('x',-HX+.03,HX-.03,0,HY-T/2,ZT)
    for sx in(-1,1): mortar('y',-ri,ri,SIDE[0],sx*(HX-T/2),SIDE[2])
    # 구멍 테두리: 아궁이 아치와 같은 밝은 돌. 위에 인방돌, 양옆에 기둥돌
    def frame(ax,half,fixed,z0,z1):
        L=2*half+.16; d=T+.04
        if ax=='x':
            box('TunnelLintel',(L,d,.09),(0,fixed,z1+.035),ARCH,.025)
            for s in(-1,1): box('TunnelJamb',(.08,d,z1-z0),(s*(half+.04),fixed,(z0+z1)/2),ARCH,.025)
        else:
            box('TunnelLintel',(d,L,.09),(fixed,0,z1+.035),ARCH,.025)
            for s in(-1,1): box('TunnelJamb',(d,.08,z1-z0),(fixed,s*(half+.04),(z0+z1)/2),ARCH,.025)
    frame('x',WIN[0],-HY+T/2-.01,WIN[1],WIN[2])
    for sx in(-1,1): frame('y',SIDE[0],sx*(HX-T/2+.01),SIDE[1],SIDE[2])
for n in('Oven_Arch_A','Oven_Arch_B','Oven_Arch_C'):
    e=bpy.data.objects.get(n)
    if e:
        for o in list(e.children_recursive): bpy.data.objects.remove(o)
        bpy.data.objects.remove(e)
GC=group('Oven_Arch_C',C)   # A·B 시안은 함수만 남김
result={'ok':1}
