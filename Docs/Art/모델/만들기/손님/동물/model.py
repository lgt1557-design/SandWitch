# 동물 손님(다람쥐 화가, 두더지 채집가)의 3D 모양 후보. 기본 손님(../model.py)의 몸, 뼈대, 색칠 방법을 그대로 가져다 쓴다
# 확정(2026-12-29): 모양은 둘 다 A, 붓은 귀 뒤, 잠자리채는 등에. 이름을 Squirrel, Mole로 주면 확정한 것을 만든다
# blender -b --factory-startup -P model.py -- Squirrel|Mole|Squirrel_A..C|Mole_A..C 결과.blend 표정시트.png 질감폴더
import os,sys
base=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','model.py'); text=open(base,encoding='utf-8').read(); __file__=os.path.abspath(base)
HEAD,REST=text.split('sleeve,hem=dict(',1); ENDING='bpy.data.objects.remove(src)'+REST.split('bpy.data.objects.remove(src)',1)[1]
exec(compile(HEAD,'기본손님_앞','exec')); kind,ver=(who+'_').split('_')[:2]; final=not ver; ver=ver or 'A'
# 색 8칸. 다람쥐: 털, 크림, 작업복, 붓 자루, 빨강, 베레모, 하늘색 물감, 노랑   두더지: 털, 분홍, 조끼, 안경, 나무, 모자, 띠, 그물
PAL[who]=[('DC7F2E','F6CFA0','F3E7CC','5A3A25','CC4A35','2A5FAE','3F97D6','EDC23A') if kind=='Squirrel' else ('8A8096','EFAFA6','E6BB3F','241B18','805A3C','E9DCC4','D0A235','F1EEE8')]
C0,C1,C2,C3,C4,C5,C6,C7=range(8)
def curve(pts,t):
    '''점들을 매끈하게 잇는 곡선의 t(0~1) 자리. 점은 (x,y,z,굵기)'''
    n=len(pts)-1; s=min(max(t,0),1)*n; i=min(int(s),n-1); u=s-i; p=[pts[max(0,min(n,i+k))] for k in(-1,0,1,2)]
    return [.5*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3) for a,b,c,d in zip(*p)]
def tube(pts,cell,bone,start=lambda a:0,end=1,fat=1,N=24,M=30,flat=1):
    Q=[Vector(curve(pts,k/80)[:3]) for k in range(81)]; F=[]; x=None      # 굽은 곳에서 뒤틀리지 않게 방향을 이어 간다
    for k in range(81):
        d=(Q[min(80,k+1)]-Q[max(0,k-1)]).normalized(); x=d.orthogonal() if x is None else x; x=(x-d*x.dot(d)).normalized(); F.append((x,d.cross(x)))
    rows=[]
    for j in range(M+1):
        r=[]
        for i in range(N):
            a=2*math.pi*i/N; s=start(a); t=s+(end-s)*j/M; p=curve(pts,t); x,y=F[round(min(1,max(0,t))*80)]
            r.append(Vector(p[:3])+(x*math.cos(a)+y*math.sin(a)*flat)*max(p[3],.0005)*fat)
        rows.append(r)
    return grid(rows,cell,bone,cap0=True,cap1=True)
def ring(c,r,w,cell,yaw=0,head=True,bone='Head',N=28,K=8):
    M=Matrix.Rotation(math.radians(yaw),3,'Z'); c=hp(c) if head else Vector(c)
    return grid([[c+M@Vector(((r+w*math.cos(2*math.pi*k/K))*math.cos(2*math.pi*i/N),w*math.sin(2*math.pi*k/K),(r+w*math.cos(2*math.pi*k/K))*math.sin(2*math.pi*i/N))) for i in range(N)] for k in range(K+1)],cell,bone)
def rim(o,by=.016):
    '''잘라 낸 옷의 가장자리를 몸 쪽으로 접어 두께를 만든다'''
    bm=bmesh.new(); bm.from_mesh(o.data); L=bm.verts.layers.deform.verify(); e=bmesh.ops.extrude_edge_only(bm,edges=[x for x in bm.edges if x.is_boundary])
    for v in [g for g in e['geom'] if isinstance(g,bmesh.types.BMVert)]: c=Vector((v.co.x*.3,-.05,v.co.z)); v.co+=(c-v.co).normalized()*by
    bm.to_mesh(o.data); bm.free()
def open_front(o,low=.040,high=.085):
    '''조끼의 앞을 곧은 선으로 튼다. 목 쪽으로 갈수록 넓다'''
    bm=bmesh.new(); bm.from_mesh(o.data); k=(high-low)/.277
    for s in(1,-1): bmesh.ops.bisect_plane(bm,geom=[g for g in bm.verts[:]+bm.edges[:]+bm.faces[:]],plane_co=(s*low,0,.185),plane_no=Vector((s,0,-k)).normalized())
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if (lambda c:c.y<-.05 and abs(c.x)<low+k*(c.z-.185))(f.calc_center_median())],context='FACES'); bm.to_mesh(o.data); bm.free()
neck=grid([[Vector((r*math.cos(2*math.pi*i/20),-.058+r*math.sin(2*math.pi*i/20),z)) for i in range(20)] for r,z in((.085,.44),(.085,.50))],C0,'Neck')
if kind=='Squirrel':
    for v in src.data.vertices:     # 엉덩이 옆을 조금 줄인다(소매를 자르는 선에 작업복 옆이 함께 잘려 구멍이 나지 않게)
        if v.co.z<.33 and abs(v.co.x)>.15: v.co.x=math.copysign(.15+(abs(v.co.x)-.15)*.45,v.co.x)
    skin=from_body(C0,0,x0=.183); drop(skin,lambda a,z:z<.30); legs=from_body(C0,0,z1=.225)
    top=from_body(C2,.013,z0=.182,z1=.468,x1=.195,soft=2,flare=.09); T=tree([top])
    for s in(1,-1): patch(T,[[(s*(3+16*t),.470-.042*t-.012*(1-t)),(s*(34+20*t),.474-.030*t)] for t in(0,.5,1)],C2,.010,.010)     # 둥근 옷깃
    for a,z,c in((20,.385,C5),(25,.335,C4),(20,.285,C7)): dot(T,a,z,.018,c)
    ell((0,-.975,-.36),(.065,.07,.05),C4,seg=12,ring=8)
    # 귀: (밑동 x, 밑동 z, 높이, 폭, 벌어진 각도)
    ex,ez,eh,ew,er=dict(A=(.62,1.06,.62,.225,9),B=(.62,.92,.42,.25,13),C=(.60,.95,.40,.215,12))[ver]
    for d in(1,-1):
        ell((d*ex,-.16,ez),(ew,.17,eh),C0,rot=(-6,d*er,0)); ell((d*ex*1.0,-.27,ez+.02),(ew*.62,.12,eh*.74),C1,rot=(-6,d*er,0))
        if ver=='B': c=hp((d*(ex+.13),-.14,ez+eh*.90)); c.x-=d*.012; tube([(c.x-d*.014,c.y,c.z-.045,.026),(c.x-d*.004,c.y,c.z,.021),(c.x+d*.010,c.y,c.z+.065,.001)],C0,'Head',N=12,M=8)     # 귀 끝의 털 뭉치
    by=dict(A=12,B=12,C=14)[ver]; lathe([(.50,.70),(.80,.70),(.90,.76),(.92,.85),(.82,.98),(.52,1.09),(.2,1.13),(0,1.14)],C5,(0,.26,.0),by,N=48,squash=1.0); c=hp((0,.40,1.09)); tube([(c.x,c.y,c.z-.02,.011),(c.x,c.y+.005,c.z+.015,.010),(c.x+.012,c.y+.008,c.z+.042,.011)],C5,'Head',N=10,M=8)
    # 꼬리: 손님의 오른쪽 뒤로 올라간다. 엉덩이 뼈에 붙어 앉을 때 함께 움직인다
    path=dict(A=[(-.02,.0,.215,.036),(-.09,.085,.235,.052),(-.165,.135,.36,.070),(-.205,.145,.53,.098),(-.215,.14,.70,.108),(-.195,.135,.85,.092),(-.165,.13,.97,.048),(-.155,.13,1.02,.002)],
     B=[(-.01,.0,.21,.045),(-.03,.12,.225,.085),(-.055,.200,.36,.112),(-.075,.195,.52,.122),(-.11,.165,.68,.130),(-.17,.150,.83,.124),(-.255,.150,.925,.098),(-.345,.160,.900,.070),(-.375,.165,.820,.036),(-.360,.165,.770,.002)],
     C=[(-.02,.0,.215,.038),(-.10,.07,.225,.062),(-.19,.10,.31,.085),(-.235,.10,.43,.100),(-.24,.095,.55,.088),(-.215,.09,.64,.045),(-.205,.09,.68,.002)])[ver]
    cut=dict(A=.76,B=.68,C=.66)[ver]; tube(path,C0,'Hips',end=cut+.05); tube(path,C6,'Hips',start=lambda a:cut+.020*math.sin(a*4+.6),fat=1.05,N=48,M=24)
    if ver=='B' or final:   # 붓을 귀 뒤에 꽂는다
        a,b=hp((1.02,.42,.20)),hp((1.08,-.62,.44)); L=lambda t:a.lerp(b,t); tube([(*L(-.1),.009),(*L(.75),.011)],C3,'Head',N=10,M=4); tube([(*L(.75),.013),(*L(.95),.013)],C1,'Head',N=10,M=3); tube([(*L(.95),.012),(*L(1.10),.021),(*L(1.25),.014),(*L(1.36),.001)],C6,'Head',N=12,M=10)
if kind=='Mole':
    fur=from_body(C0,0,z0=.062,x1=.232); from_body(C1,0,z1=.062); from_body(C1,0,x0=.232)
    top=from_body(C2,.014,z0=.200,z1=.462,x1=.150,soft=2); open_front(top); rim(top); bm=bmesh.new(); bm.from_mesh(fur.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if (lambda c:abs(c.x)<.125 and .225<c.z<.44 and (c.y>-.05 or abs(c.x)>.105))(f.calc_center_median())],context='FACES'); bm.to_mesh(fur.data); bm.free()     # 조끼에 덮인 털은 지운다(앉을 때 뚫고 나오지 않게)
    T=tree([top])
    for s in(1,-1): patch(T,rect(s*30,s*62,.215,.280,8,6),C2,.010,.010); patch(T,rect(s*28,s*64,.268,.296,8,4),C2,.016,.012)     # 주머니와 덮개
    tilt=dict(A=17,B=16,C=30)[ver]; at=dict(A=(0,.06,.02),B=(0,.10,.05),C=(0,.22,-.02))[ver]; k=dict(A=1.0,B=.90,C=.94)[ver]
    lathe([(r*k,z) for r,z in((.98,.40),(1.33,.22),(1.38,.24),(1.36,.29),(1.08,.50))],C5,at,tilt); lathe([(r*k,z) for r,z in((1.08,.44),(1.105,.50),(1.075,.64),(1.0,.66))],C6,at,tilt); lathe([(r*k,z) for r,z in((1.03,.58),(1.04,.66),(.95,.88),(.70,1.07),(.35,1.16),(.14,1.18),(.14,1.215),(.08,1.235),(0,1.24))],C5,at,tilt)
    if ver=='B':   # 앞으로 나온 주둥이와 큰 앞발
        c=H; tube([(0,-.185,.588,.078),(0,-.225,.585,.064),(0,-.262,.587,.046),(0,-.288,.591,.027),(0,-.298,.592,.002)],C0,'Head',N=20,M=16); ell((0,-1.37,-.26),(.15,.15,.14),C1)
        for d,n in((1,'LeftHand'),(-1,'RightHand')):
            ell((d*.282,-.060,.420),(.050,.036,.054),C1,n,False)
            for j in(-1,0,1): ell((d*.326,-.062,.420+j*.030),(.022,.013,.012),C5,n,False,(0,d*-j*16,0),10,8)
    else: ell((0,-1.06,-.32),(.17,.17,.165),C1)
    gr,gy,gz=dict(A=(.064,-1.05,-.08),B=(.060,-1.05,-.05),C=(.064,-1.05,-.08))[ver]
    for d in(1,-1): ring((d*.41,gy+.09,gz),gr,.0045,C3,d*22)
    ell((0,gy-.02,gz+.03),(.09,.03,.018),C3,seg=10,ring=8)
    if ver!='A' or final:   # 잠자리채를 등에 멘다: 자루는 비스듬히, 그물은 어깨 뒤로
        s=1 if ver!='C' else .82; a,b=Vector((.10,.075,.16)),Vector((-.20,.115,.16+.50*s)); L=lambda t:a.lerp(b,t); u=(b-a).normalized(); tube([(*a,.010),(*b,.010)],C4,'Spine1',N=10,M=6)
        c=b+u*.085*s; r=.085*s; y=Vector((0,1,0)); x=u.cross(y); q=[[c+(u*math.cos(2*math.pi*i/28)+x*math.sin(2*math.pi*i/28))*(r+.011*math.cos(2*math.pi*k/8))+y*.011*math.sin(2*math.pi*k/8) for i in range(28)] for k in range(9)]; grid(q,C4,'Spine1')
        grid([[c+(u*math.cos(2*math.pi*i/28)+x*math.sin(2*math.pi*i/28))*r*m+y*h+Vector((0,0,-g)) for i in range(28)] for m,h,g in((.98,0,0),(.96,.04,.01),(.86,.09,.03),(.62,.14,.055),(.30,.165,.075),(.02,.17,.08))],C7,'Spine1')
        patch(T,[[(180+(j-4)*8,.41-.022*j+w) for w in(-.013,.013)] for j in range(-1,9)],C4,.007,.008)     # 멜빵
exec(compile(ENDING.replace("r=['Farmer','Lady','OldMan'].index(who)","r=['Squirrel','Mole'].index(kind)"),'기본손님_뒤','exec'))
