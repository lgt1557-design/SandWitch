# 마을 이웃 네 명의 모습 후보. 기본 손님(../손님/model.py)의 몸, 뼈대, 색칠 방법을 그대로 가져다 쓴다
# 확정(2026-12-30 사용자): 브루노 A, 릴리 B, 피프 C, 마르타 A. 이름을 Bruno, Lily, Pip, Marta로 주면 확정한 것을 만들고, 소품(망치, 우편 가방, 등짐)은 Prop_이름으로 따로 둔다
# blender -b --factory-startup -P model.py -- Bruno|Lily|Pip|Marta|Bruno_A..C|Lily_A..C|Pip_A..C|Marta_A..C 결과.blend 표정시트.png 질감폴더
import os,sys
G=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','손님'); base=os.path.join(G,'model.py'); text=open(base,encoding='utf-8').read(); animal=open(os.path.join(G,'동물','model.py'),encoding='utf-8').read(); __file__=os.path.abspath(base)
HEAD,REST=text.split('sleeve,hem=dict(',1); ENDING='bpy.data.objects.remove(src)'+REST.split('bpy.data.objects.remove(src)',1)[1]
exec(compile(HEAD,'기본손님_앞','exec')); kind,ver=(who+'_').split('_')[:2]; final=not ver; ver=ver or dict(Bruno='A',Lily='B',Pip='C',Marta='A')[kind]; PROPS=[]
def prop(f):     # 이 함수가 만든 것은 소품으로 따로 모은다
    def g(*a,**k): n=len(parts); f(*a,**k); PROPS.extend(parts[n:])
    return g
exec(compile('def curve('+animal.split('def curve(',1)[1].split('def rim(',1)[0],'동물손님_도구','exec'))     # curve, tube, ring
# 색 8칸: 0 살, 1 머리, 2 윗옷, 3 아래옷, 4 가죽(신발과 가방), 5~7은 사람마다
PAL[who]=[dict(
 Bruno_A=('DE9F78','8E4526','E6D6B4','5B5148','4A3020','8A5A36','6E7478','C98F3C'),   # 5 앞치마, 6 쇠, 7 놋쇠
 Bruno_B=('DE9F78','2E2622','7E8C94','4A4A52','3E2A1E','6B4730','6E7478','A63D30'),   # 7 두건
 Bruno_C=('DE9F78','A9A39A','3F5F7A','4F463E','4A3020','9A6A3E','6E7478','D9A23C'),   # 7 고글 테
 Lily_A=('F9D3B6','D9713A','6E9E5C','6E9E5C','6A4428','FBF1DC','E8697C','F2C445'),   # 5 앞치마와 흰 꽃, 6 분홍 꽃, 7 노란 꽃
 Lily_B=('F9D3B6','B5533A','F0C252','F0C252','6A4428','FBF1DC','E8697C','6E9E5C'),   # 7 잎
 Lily_C=('F9D3B6','D9713A','A58CC4','A58CC4','6A4428','FBF1DC','6E9E5C','F2C445'),   # 6 모자
 Pip_A=('F6C9A4','A8672F','C4473A','4A4F63','6A4326','C4473A','F0C04A','FBF3E0'),    # 5 모자, 6 금장식, 7 편지
 Pip_B=('F6C9A4','8A4F28','4F8A68','6B5644','6A4326','4F8A68','F0C04A','FBF3E0'),    # 6 목도리
 Pip_C=('F6C9A4','D08A3C','3E5C94','D9C49A','7A4A28','3E5C94','F0C04A','FBF3E0'),
 Marta_A=('C98A5E','2F2320','D79A3E','5E4A6E','5A3A26','7A4E92','E9BE4C','3F8E8A'),  # 5 두건, 6 금, 7 말아 둔 천
 Marta_B=('C98A5E','4A2C20','EAD9B6','6E4A36','5A3A26','2F7F7C','8A5E38','E9BE4C'),  # 5 망토, 6 모자, 7 금
 Marta_C=('C98A5E','CFC8BE','8E3F52','5A4458','5A3A26','8E3F52','E9BE4C','EAD9B6'))[f'{kind}_{ver}']]
S0,HR,TP,BT,LE,X5,X6,X7=range(8)
def block(c,size,cell,bone,rot=(0,0,0),bev=.006):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bm.transform(Matrix.Diagonal((*size,1))); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=min(bev,min(size)*.45),segments=2,affect='EDGES')
    for a,x in zip(rot,'XYZ'): bm.transform(Matrix.Rotation(math.radians(a),4,x))
    bm.transform(Matrix.Translation(c)); return finish(bm,cell,bone)
def ball(c,r,cell,bone,rot=(0,0,0),seg=12,ring=8): return ell(c,r if isinstance(r,tuple) else (r,)*3,cell,bone,False,rot,seg,ring)
def flower(c,n,r,petal,mid,bone='Head'):
    c,n=Vector(c),Vector(n).normalized(); x=n.orthogonal().normalized(); y=n.cross(x)
    for i in range(5): a=2*math.pi*i/5; ball(c+(x*math.cos(a)+y*math.sin(a))*r*.62,r*.46,petal,bone,seg=10,ring=6)
    ball(c+n*r*.30,r*.40,mid,bone,seg=10,ring=6)
def skirt(cell,wide=1):
    def w(v): t=.5*max(0,min(1,(.250-v.z)/.13)); l=max(0,min(1,.5+v.x/.20)); return {'Hips':1-t,'LeftUpLeg':t*l,'RightUpLeg':t*(1-l)}
    return grid([[Vector((r*math.cos(2*math.pi*i/36),-.045+r*.86*math.sin(2*math.pi*i/36),z)) for i in range(36)] for r,z in((.150,.262),(.166*wide,.235),(.180*wide,.20),(.192*wide,.16),(.203*wide,.12),(.210*wide,.085),(.196*wide,.080),(.15,.10),(.02,.12))],cell,weights=w)
def firm(o,bone='Hips'):     # 허리띠는 허리뼈에만 붙인다(다리를 따라 비스듬히 당겨지지 않게)
    k=range(len(o.data.vertices)); [g.remove(k) for g in o.vertex_groups]; o.vertex_groups[bone].add(k,1,'REPLACE'); return o
def belt(T,cell,lift=.02,z=.258): firm(patch(T,rect(-179,179,z-.014,z+.014,41,3),cell,lift))
def bow(T,c):
    b=T[0].ray_cast(Vector((0,.6,.262)),Vector((0,-1,0)))[0].y; ball((0,b+.018,.262),(.036,.022,.03),c,'Hips'); [ball((d*.040,b+.020,.235),(.030,.016,.052),c,'Hips',(0,d*-24,0)) for d in(1,-1)]
@prop
def strap(T,cell,s=1,lift=.012):     # 한쪽 어깨에서 반대쪽 허리로 가는 끈 (앞과 뒤)
    for back in(0,180): patch(T,[[((back+(s if back else -s)*(-34+68*t)),.452-.19*t+w) for w in(-.016,.016)] for t in[i/12 for i in range(13)]],cell,lift,.008)
def lock(p,c=HR,n=12): tube([(*hp(q[:3]),q[3]*H[3]) for q in p],c,'Head',N=n,M=14)
def ears():
    for d in(1,-1): ell((d*1.0,.02,-.10),(.13,.17,.20),S0,rot=(0,0,d*-14),seg=12,ring=8)
def collar(T,c,lift=.018):
    for s in(1,-1): patch(T,[[(s*(3+18*t),.474-.048*t-.012*(1-t)),(s*(38+24*t),.478-.030*t)] for t in(0,.5,1)],c,lift,.012)
def tilted(tilt,at,roll=0):     # 모자 자리의 점: 머리 좌표 (x, y, z)
    M=Matrix.Rotation(math.radians(roll),3,'Y')@Matrix.Rotation(math.radians(-tilt),3,'X'); c=hp(at); return M,lambda x,y,z:c+M@Vector((x*H[3],y*H[3],z*H[5]))
def hat(prof,cell,at,tilt,roll=0,N=40):
    M,P=tilted(tilt,at,roll); return grid([[P(max(r,1e-5)*math.cos(2*math.pi*i/N),max(r,1e-5)*math.sin(2*math.pi*i/N),z) for i in range(N)] for r,z in prof],cell)
def letter(c,rot,cell,seal,bone='Head',k=1):
    block(c,(.118*k,.010,.080*k),cell,bone,rot,.003); R=Matrix.Identity(3)
    for a,x in zip(rot,'XYZ'): R=Matrix.Rotation(math.radians(a),3,x)@R
    for s in(1,-1): ball(Vector(c)+R@Vector((0,s*.006,.006*k)),(.013*k,.005,.013*k),seal,bone,rot,10,6)
@prop
def hammer(cell,wood,bone='RightHand',s=1):     # 본체와 따로 뽑을 소품: 손에 쥐면 앞으로 뻗는다
    c=Vector((-.300,-.060,.420)); tube([(c.x,c.y+.060,c.z+.010,.014*s),(c.x,c.y-.165*s,c.z+.085,.014*s)],wood,bone,N=10,M=4); block(c+Vector((0,-.170*s,.087)),(.135*s,.066*s,.066*s),cell,bone,(-18,0,0),.010)     # 앞치마에 파묻히지 않게 바깥으로 벌린다
@prop
def basket(cell,petals,leaf,mid):     # 본체와 따로 뽑을 소품: 왼손에 걸면 팔을 따라 아래로 매달린다
    c=Vector((.385,-.075,.480)); B='LeftHand'; R=lambda x,r,a:c+Vector((x,r*math.cos(a),r*math.sin(a)))
    grid([[R(x,r,2*math.pi*i/20) for i in range(20)] for r,x in((.074,.0),(.082,-.004),(.084,.010),(.076,.045),(.062,.080),(.001,.082))],cell,B); grid([[R(x,r,2*math.pi*i/20) for i in range(20)] for r,x in((.074,.0),(.06,.012),(.001,.012))][::-1],leaf,B)
    tube([(*(c+Vector((-.09*math.sin(math.pi*k/8),.078*math.cos(math.pi*k/8),0))),.007) for k in range(9)],cell,B,N=8,M=20)
    for i,(y,z) in enumerate(((.035,.03),(-.035,.035),(0,-.04),(-.048,-.02),(.045,-.02),(0,.005))): flower(c+Vector((-.016-.012*(i%3),y,z)),(-1,y*6,z*6),.036,petals[i%len(petals)],mid,B)
@prop
def pack(cell,roll,trim,big=1):     # 본체와 따로 뽑을 소품: 등짐
    block((0,.160,.335),(.250*big,.130,.230*big),cell,'Spine1',bev=.026); block((0,.167,.415*big**.3),(.256*big,.136,.070),trim,'Spine1',bev=.02)
    tube([(-.255*big,.175,.465,.048),(.255*big,.175,.465,.048)],roll,'Spine1',N=16,M=4)
    for x in(-.215,-.10,.10,.215): ring((x*big,.175,.465),.049,.006,trim,90,False,'Spine1',20,6)
def straps(T,c):
    for s in(1,-1): patch(T,[[(s*(38+k-6*t),.455-.13*t) for k in(-6,0,6)] for t in[i/6 for i in range(7)]],c,.016,.008)
def neck(c): grid([[Vector((r*math.cos(2*math.pi*i/20),-.058+r*math.sin(2*math.pi*i/20),z)) for i in range(20)] for r,z in((.085,.44),(.085,.50))],c,'Neck')
neck(S0)
if kind=='Bruno':     # 어깨와 배가 넓은 몸
    for v in src.data.vertices:
        if v.co.z<.33 and abs(v.co.x)>.15: v.co.x=math.copysign(.15+(abs(v.co.x)-.15)*.35,v.co.x)     # 소매를 자르는 선에 셔츠 옆이 함께 잘리지 않게
        k=min(1,abs(v.co.x)/.10); v.co.x+=math.copysign(.022*k,v.co.x) if abs(v.co.x)>1e-4 else 0; v.co.y=-.05+(v.co.y+.05)*(1+.16*max(0,1-abs(v.co.z-.28)/.18)*(abs(v.co.x)<.17))
    arm=dict(A=.215,B=.165,C=.235)[ver]; skin=from_body(S0,0,x0=arm-.012); drop(skin,lambda a,z:z<.10); from_body(LE,.015,z1=.080,soft=6)
    top=from_body(TP,.013,z0=.19,z1=.468,x1=arm,soft=2); low=from_body(BT,.010,z0=.055,z1=.250,soft=3); T=tree([top,low])
    if ver!='B': from_body(TP,.021,z0=.30,x0=arm-.024,x1=arm+.008,soft=1)     # 걷은 소매
    patch(T,rect(-36,36,.255,.405,9,8),X5,.013); patch(T,rect(-50,50,.150,.265,21,10),X5,.018); [firm(patch(T,rect(m-42,m+42,.244,.272,17,3),LE,.026)) for m in(0,180)]     # 허리띠는 앞뒤만(옆에 두르면 늘어뜨린 손을 덮는다)
   
    for s in(1,-1): patch(T,[[(s*(27+8*k+q),.395+.068*k) for q in(-5,0,5)] for k in[i/6 for i in range(7)]],X5,.013,.008)
    ears()
    def beard(top_,fat,long,c=HR):
        rows=[]
        for j in range(13):
            r=[]
            for i in range(44):
                a=2*math.pi*i/44; f=front(math.degrees(a)); e=math.asin(max(-.97,top_(f))); p=e+(-math.pi/2-e)*j/12; k=1.06+fat*f*math.sin(math.pi*min(1,j/7)/2); r.append(hp((k*math.cos(p)*math.cos(a),k*math.cos(p)*math.sin(a),1.05*math.sin(p)*(1+long*f))))
            rows.append(r)
        grid(rows,c)
    def moust(c,w,h,z=-.34):
        for d in(1,-1): ell((d*w*.62,-1.03,z),(w,.17,h),c,rot=(0,d*17,d*10),seg=16,ring=10); ell((d*w*1.55,-.93,z-.09),(w*.55,.12,h*.66),c,rot=(0,d*-10,d*18),seg=12,ring=8)
    ell((0,-1.03,-.16),(.125,.13,.10),S0,seg=14,ring=8)
    if ver=='A':     # 대머리에 큰 적갈색 수염
        beard(lambda f:-.97+(.97-.44)*min(1,f*1.9)+.30*(1-f)*min(1,f*4),.20,.34); moust(HR,.27,.135,-.36); hammer(X6,X7,s=1.1)
        for d in(1,-1): ell((d*.98,-.18,-.18),(.10,.20,.34),HR,seg=12,ring=8)
    if ver=='B':     # 붉은 두건과 굵은 검은 콧수염
        cap(lambda a:-.30+(.40+.30)*front(a),HR,1.06); cap(lambda a:.02+(.46-.02)*front(a),X7,1.13); ell((0,1.10,.02),(.17,.15,.14),X7,seg=14,ring=8); [ell((d*.17,1.16,-.26),(.12,.07,.28),X7,rot=(10,d*-22,0),seg=12,ring=8) for d in(1,-1)]
        moust(HR,.31,.155,-.37); hammer(X6,X7)
    if ver=='C':     # 희끗한 짧은 머리와 수염, 이마의 고글, 두꺼운 장갑
        cap(lambda a:-.45+(.70+.45)*front(a),HR,1.09); beard(lambda f:-.97+(.97-.52)*min(1,f*1.9)+.30*(1-f)*min(1,f*4),.07,.10); moust(HR,.23,.10,-.36); [ell((d*.98,-.18,-.18),(.09,.20,.34),HR,seg=12,ring=8) for d in(1,-1)]
        grid([[hp((k*math.cos(a)*1.0,k*math.sin(a),z+.10*max(0,-math.sin(a)))) for a in[2*math.pi*i/40 for i in range(40)]] for k,z in((1.00,.44),(1.06,.44),(1.02,.60),(.90,.60))],LE)
        for d in(1,-1): ring((d*.33,-.98,.58),.050,.013,X7,d*16); ell((d*.33,-.97,.58),(.23,.06,.24),X6,rot=(0,0,d*16),seg=16,ring=8)
        from_body(X5,.017,x0=.245,soft=2); hammer(X6,X7)
if kind=='Lily':
    arm=dict(A=.170,B=.150,C=.222)[ver]; skin=from_body(S0,0,x0=arm-.012); drop(skin,lambda a,z:z<.10); from_body(LE,.013,z1=.070,soft=6); from_body(X5,.004,z0=.05,z1=.22)
    top=from_body(TP,.013,z0=.225,z1=.468,x1=arm,soft=2); low=skirt(BT,1.04); T=tree([top,low]); collar(T,X5)
    if ver=='B': [ball((d*.150,-.050,.425),(.052,.058,.060),TP,n) for d,n in((1,'LeftArm'),(-1,'RightArm'))]     # 부푼 소매
    else: from_body(X5,.019,z0=.30,x0=arm-.018,x1=arm+.014,soft=1)
    F=lambda a:max(0,min(1,(-math.sin(math.radians(a))-.30)/.35))
    if ver=='A':     # 양 갈래로 땋은 머리와 꽃 화관
        patch(T,rect(-30,30,.255,.385,9,8),X5,.012); patch(T,rect(-54,54,.105,.262,23,12),X5,.018); belt(T,X5,.024); bow(T,X5)
        cap(lambda a:-.50+(.52+.50)*F(a)+.14*max(0,1-abs(((a+270)%360)-180)/14),HR,1.10,N=72)
        for d in(1,-1):
            lock([(d*.06,-.86,.74,.08),(d*.40,-.98,.56,.13),(d*.74,-.82,.34,.11),(d*.94,-.60,.10,.004)])
            for k,(x,z,r) in enumerate(((1.02,-.42,.17),(1.10,-.66,.19),(1.13,-.92,.18),(1.12,-1.16,.155))): ell((d*x,-.30,z),(r,r*1.1,r*.92),HR,seg=14,ring=8)
            ell((d*1.11,-.30,-1.32),(.10,.11,.07),X6,seg=12,ring=6); lock([(d*1.11,-.30,-1.34,.06),(d*1.13,-.30,-1.48,.10),(d*1.15,-.30,-1.64,.004)])
        for i in range(9):
            a=math.radians(-90+(i-4)*34); flower(hp((1.10*.86*math.cos(a),1.10*.86*math.sin(a),.62+.04*(i%2))),(math.cos(a),math.sin(a),.75),.050 if i%2==0 else .038,(X6,X5,X7)[i%3],X7 if i%3!=2 else X5)
        basket(LE,(X6,X5,X7),TP,X7)
    if ver=='B':     # 올림머리에 큰 꽃 하나
        patch(T,rect(-56,56,.105,.262,23,12),X5,.018); belt(T,X7,.024); bow(T,X7)
        cap(lambda a:-.46+(.50+.46)*F(a),HR,1.10,N=72); ell((0,.42,1.12),(.44,.46,.40),HR); ell((0,.36,.86),(.30,.34,.12),X7)
        lock([(-.52,-.74,.76,.10),(-.10,-.98,.60,.16),(.42,-.94,.42,.14),(.86,-.66,.14,.004)]); lock([(-.50,-.76,.72,.09),(-.80,-.72,.40,.10),(-.96,-.56,.06,.004)])
        for d in(1,-1): lock([(d*.98,-.42,.10,.07),(d*1.06,-.46,-.30,.08),(d*1.02,-.50,-.62,.05),(d*1.12,-.54,-.74,.004)])
        flower(hp((.80,-.50,.66)),(.75,-.6,.55),.088,X6,X5); [ell((x,y,z),(.20,.07,.10),X7,rot=(0,q,35),seg=12,ring=6) for x,y,z,q in((1.12,-.30,.50,40),(.66,-.36,1.04,-50))]
        for i,(x,z) in enumerate(((-.030,.300),(.006,.318),(.038,.298))): flower((x-.055,T[0].ray_cast(Vector((x-.055,-.8,z-.02)),Vector((0,1,0)))[0].y-.022,z-.02),(0,-1,.5),.030,(X6,X5,X6)[i],TP if i!=1 else X6,'Hips')
        patch(T,rect(6,34,.180,.245,6,5),TP,.032,.010)
    if ver=='C':     # 꽃을 두른 넓은 초록 모자와 긴 곱슬머리
        patch(T,rect(-54,54,.105,.262,23,12),X5,.018); belt(T,X6,.024); bow(T,X6)
        cap(lambda a:-.50+(.50+.50)*F(a),HR,1.09,N=72)
        for d in(1,-1):
            lock([(d*.30,-.95,.58,.15),(d*.70,-.82,.36,.13),(d*.94,-.60,.08,.004)])
            lock([(d*.92,-.32,.20,.14),(d*1.10,-.34,-.25,.20),(d*1.00,-.34,-.65,.20),(d*1.16,-.34,-1.02,.15),(d*1.04,-.36,-1.26,.004)])
            lock([(d*.80,.45,.10,.20),(d*.95,.50,-.45,.28),(d*.86,.52,-.95,.24),(d*1.00,.60,-1.36,.004)])
        lock([(0,.75,.10,.20),(0,.98,-.40,.34),(0,.95,-.95,.26),(.08,1.10,-1.40,.004)])
        t,at_=20,(0,.12,.04); hat([(.98,.52),(1.30,.44),(1.62,.30),(1.66,.34),(1.60,.38),(1.30,.52),(1.02,.62)],X6,at_,t); hat([(1.02,.56),(1.02,.72),(.94,.96),(.70,1.12),(.30,1.18),(0,1.19)],X6,at_,t); hat([(1.03,.56),(1.06,.58),(1.05,.72),(1.0,.73)],X5,at_,t)
        M,P=tilted(t,at_)
        for i in range(5): a=math.radians(-90+(i-1)*27); flower(P(1.12*math.cos(a),1.12*math.sin(a),.68),M@Vector((math.cos(a),math.sin(a),.35)),.050 if i%2 else .040,(TP,X7,X5)[i%3],X7 if i%3!=1 else X5)
        basket(LE,(TP,X7,X5),X6,X7)
if kind=='Pip':
    arm=.215; skin=from_body(S0,0,x0=arm-.012); shorts=ver!='B'; drop(skin,lambda a,z:z<.06); from_body(S0,0,z0=.06,z1=.16); from_body(LE,.014,z1=.088 if ver!='B' else .075,soft=6)
    top=from_body(TP,.013,z0=.190,z1=.468,x1=arm,soft=2,flare=.10); low=from_body(BT,.011,z0=.112 if shorts else .06,z1=.250,soft=3); T=tree([top,low]); ears()
    if shorts: from_body(X7,.006,z0=.075,z1=.105,soft=2)     # 흰 양말
    @prop
    def bag(s=1,open_=False):     # 본체와 따로 뽑을 소품: 우편 가방
        x=s*.205; block((x,-.045,.215),(.070,.170,.125),LE,'Hips',(0,s*-8,0),.016); block((x+s*.020,-.045,.245),(.050,.178,.075),LE,'Hips',(0,s*-8,0),.014); ball((x+s*.047,-.045,.222),(.010,.018,.018),X6,'Hips')
        for i,y in enumerate((-.09,-.045,.0)[:3 if open_ else 1]): letter((x-s*.012,y,.300+.012*(i%2)),(0,8-10*i,90),X7,X6 if ver!='B' else X5,'Hips',.85)
    def mess(k=1):     # 헝클어진 앞머리
        for x,z,e,q in((-.62,.60,-.92,.20),(-.22,.62,-.46,.22),(.20,.62,.02,.25),(.60,.60,.50,.22),(.88,.50,.98,.10)): lock([(x,-.80,z,.10),(x*.8+e*.2,-1.02,z-.12,.14),(e,-.98 if abs(e)<.8 else -.60,q,.004)])
    cap(lambda a:-.45+(.52+.45)*front(a),HR,1.08); mess()
    if ver=='A':     # 단정한 빨간 제복과 챙 모자
        strap(T,LE,1); bag(1); collar(T,X7); [dot(T,q,z,.013,X6) for z in(.385,.33,.275,.22) for q in(-7,)]; t,at_,rl=12,(0,.08,.02),0
    if ver=='B':     # 초록 제복, 비스듬한 통모자, 긴 노란 목도리
        strap(T,LE,1); bag(1,True); [dot(T,q,z,.011,X6) for z in(.36,.30,.24) for q in(-13,13)]
        R=.112; ring_=[[Vector(((R+.034*math.cos(b))*math.cos(a),-.058+(R+.034*math.cos(b))*math.sin(a),.470+.030*math.sin(b))) for a in[2*math.pi*i/28 for i in range(28)]] for b in[2*math.pi*j/10 for j in range(11)]]; grid(ring_,X6,'Spine1')
        tube([(-.05,.06,.462,.030),(-.09,.13,.440,.036),(-.13,.21,.425,.040),(-.17,.28,.455,.042),(-.20,.34,.440,.030)],X6,'Spine1',N=14,M=14,flat=.45)
        t,at_,rl=8,(.10,.10,.05),14; hat([(.62,.70),(.80,.72),(.82,.80),(.80,1.14),(.72,1.20),(0,1.22)],X5,at_,t,rl); hat([(.80,.72),(.85,.74),(.85,.84),(.80,.86)],X6,at_,t,rl); M,P=tilted(t,at_,rl); ball(P(0,-.84,.98),.020,X6,'Head'); letter(P(-.62,-.52,1.16),(-8,-24,-30),X7,LE)
    if ver=='C':     # 눈썹까지 내려온 큰 남색 모자, 넘치는 편지
        strap(T,LE,1); bag(1,True); collar(T,X6); [dot(T,q,z,.013,X6) for z in(.36,.29,.22) for q in(-7,)]; t,at_,rl=15,(0,.10,-.02),-9
    if ver!='B':
        k=1.0 if ver=='A' else 1.17; hat([(1.0*k,.40),(1.09*k,.40),(1.11*k,.46),(1.09*k,.64),(1.04*k,.66)],X6 if ver=='A' else X5,at_,t,rl); hat([(1.06*k,.60),(1.12*k,.64),(1.36*k,.84),(1.38*k,.92),(1.26*k,1.02),(.8*k,1.14),(0,1.18)],X5,at_,t,rl)
        M,P=tilted(t,at_,rl); bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=24,v_segments=12,radius=1); bm.transform(Matrix.Translation(P(0,-.98*k,.42))@M.to_4x4()@Matrix.Rotation(math.radians(14),4,'X')@Matrix.Diagonal((.66*k*H[3],.44*k*H[3],.07*H[5],1))); finish(bm,LE,'Head')
        ball(P(0,-1.16*k,.66),(.030,.012,.030),X6 if ver=='C' else X7,'Head'); letter(P(.72*k,-1.27*k,.90),(-14,24,31),X7,LE,k=1.05)
        if ver=='C': letter(P(-.98,-1.36,.94),(-14,-28,-40),X7,X6)
if kind=='Marta':
    arm=.150 if ver=='A' else .225     # A는 두 팔을 판초 안에 넣고 있다(걸을 때 손이 천을 뚫고 나오지 않게)
    if ver!='A': skin=from_body(S0,0,x0=arm-.012); drop(skin,lambda a,z:z<.10)
    from_body(LE,.014,z1=.085,soft=6); from_body(BT,.005,z0=.05,z1=.22); top=from_body(X7 if ver=='C' else BT if ver=='A' else TP,.013,z0=.225,z1=.468,x1=arm,soft=2); low=skirt(BT,1.03); T=tree([top,low]); F=lambda a:max(0,min(1,(-math.sin(math.radians(a))-.25)/.40))
    def cloak(L,gap,c,edge,bone='Spine1'):     # 어깨 망토. gap은 앞이 벌어진 각도의 절반(0이면 판초)
        def rows(d): return [[Vector((math.sin(a)*(r-d),-.052-math.cos(a)*(r-d)*.88,z)) for j in range(49) for a in[math.radians(180+(j/24-1)*(180-gap*(.4+.6*i/(len(L)-1))))]] for i,(r,z) in enumerate(L)]
        grid(rows(0),c,bone,loop=False); grid(rows(.010)[::-1],c,bone,loop=False); a,b=rows(-.002)[-1],rows(.012)[-1]; grid([[p+Vector((0,0,.022)) for p in a],[p-Vector((0,0,.008)) for p in a],[p-Vector((0,0,.008)) for p in b]],edge,bone,loop=False)
    def earring(c):
        for d in(1,-1): ring((d*1.04,-.22,-.46),.028,.007,c,90)
    if ver=='A':     # 보라 머릿수건, 황토색 판초, 가장 큰 등짐
        cloak([(.095,.480),(.150,.464),(.200,.430),(.230,.385),(.246,.330),(.254,.290)],0,TP,X7); earring(X6)
        cap(lambda a:-.40+(.46+.40)*F(a),HR,1.07); cap(lambda a:-.10+(.54+.10)*F(a),X5,1.15); 
        for d in(1,-1): lock([(d*.05,-.92,.60,.10),(d*.50,-1.00,.62,.15),(d*.98,-.45,.42,.17),(d*1.02,.25,.15,.15),(d*.55,.98,.0,.12),(d*.05,1.12,-.05,.06)],X5)
        ell((0,-1.12,.66),(.13,.07,.15),X6,seg=14,ring=8); lock([(.55,-.90,.45,.08),(.90,-.62,.10,.13),(.98,-.52,-.45,.13),(.90,-.62,-.90,.10),(1.00,-.70,-1.10,.004)]); pack(LE,X7,X6,1.12)
    if ver=='B':     # 챙 넓은 여행 모자, 청록 망토, 옆으로 땋은 머리
        cloak([(.095,.480),(.150,.464),(.202,.428),(.232,.37),(.248,.30),(.256,.25)],38,X5,X7); belt(T,LE,.022); dot(T,0,.445,.020,X7)
        cap(lambda a:-.50+(.50+.50)*F(a),HR,1.08); lock([(-.50,-.86,.66,.10),(.0,-1.02,.52,.15),(.56,-.90,.36,.13),(.94,-.58,.06,.004)])
        for x,y,z,r in((-.92,-.42,-.40,.18),(-.88,-.62,-.66,.19),(-.78,-.76,-.92,.18),(-.68,-.84,-1.16,.155)): ell((x,y,z),(r,r,r*.95),HR,seg=14,ring=8)
        ell((-.62,-.88,-1.32),(.10,.11,.07),X7,seg=12,ring=6); lock([(-.62,-.88,-1.34,.06),(-.58,-.90,-1.48,.10),(-.56,-.90,-1.64,.004)])
        t,at_=14,(0,.10,.02); hat([(.98,.50),(1.40,.44),(1.80,.46),(1.84,.51),(1.78,.54),(1.40,.52),(1.02,.60)],X6,at_,t); hat([(1.02,.55),(1.02,.74),(.97,.94),(.90,1.08),(.70,1.16),(0,1.15)],X6,at_,t); hat([(1.02,.56),(1.05,.58),(1.05,.70),(1.0,.71)],X5,at_,t); pack(LE,TP,X6,.95)
        # 등짐에 매단 등불
        ring((.165,.17,.355),.020,.004,X7,0,False,'Spine1',16,6); ball((.165,.17,.300),(.030,.030,.038),X7,'Spine1'); [ball((.165,.17,z),(.034,.034,.009),LE,'Spine1') for z in(.338,.262)]
    if ver=='C':     # 자주색 두건 망토와 은빛 머리, 허리의 모래시계
        cloak([(.100,.482),(.152,.464),(.204,.428),(.234,.37),(.250,.30),(.262,.22),(.270,.15)],50,X5,X6); belt(T,LE,.022); dot(T,0,.445,.022,X6); earring(X6)
        cap(lambda a:-.46+(.50+.46)*F(a),HR,1.07); cap(lambda a:-.80+(.74+.80)*F(a),X5,1.20,N=64); lock([(0,.50,1.06,.30),(0,.90,.92,.24),(0,1.20,.62,.12),(0,1.30,.42,.004)],X5,16)
        for d in(1,-1): lock([(d*.02,-.90,.68,.08),(d*.42,-1.0,.48,.14),(d*.80,-.78,.12,.13),(d*.88,-.66,-.40,.13),(d*.80,-.74,-.86,.10),(d*.90,-.80,-1.04,.004)])
        c=Vector((-.085,-.250,.205))     # 모래시계
        for z in(-.045,.045): ball(c+Vector((0,0,z)),(.032,.032,.008),LE,'Hips')
        for z in(-.021,.021): ball(c+Vector((0,0,z)),(.023,.023,.023),X6 if z<0 else X7,'Hips')
        pack(LE,X7,X6,.86)
if final: parts[:]=[o for o in parts if o not in PROPS]
exec(compile(ENDING.replace("r=['Farmer','Lady','OldMan'].index(who)","r=['Bruno','Lily','Pip','Marta'].index(kind)"),'기본손님_뒤','exec'))
if final and PROPS:     # 소품도 같은 뼈대, 같은 색 그림을 쓴다. 게임에서 따로 켜고 끌 수 있다
    bpy.ops.object.select_all(action='DESELECT')
    for q in PROPS: q.select_set(True)
    bpy.context.view_layer.objects.active=PROPS[0]; bpy.ops.object.join(); q=PROPS[0]; q.name=q.data.name=f'Prop_{who}'; m2=q.data; m2.materials.clear(); m2.materials.append(me.materials[0]); cell=np.empty(len(m2.polygons),'i'); m2.attributes['cell'].data.foreach_get('value',cell)
    [m2.uv_layers.remove(l) for l in list(m2.uv_layers)]; uv=m2.uv_layers.new(name='UV').data
    for p in m2.polygons:
        p.material_index=0
        for l in p.loop_indices: uv[l].uv=((cell[p.index]+.5)/8,.5)
    m2.attributes.remove(m2.attributes['cell']); m2.transform(Matrix.Diagonal((SCALE,)*3+(1,))); q.parent=rig; q.modifiers.new('Armature','ARMATURE').object=rig
    bpy.ops.object.vertex_group_normalize_all(lock_active=False); bpy.ops.object.vertex_group_limit_total(limit=4); m2.calc_loop_triangles(); print('RESULT 소품',who,'삼각형',len(m2.loop_triangles)); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out))
