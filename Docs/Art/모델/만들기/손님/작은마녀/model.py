# 작은 마녀(숲 스테이지의 3D 마녀를 손님 비율로 줄인 것)의 모양 후보. 기본 손님(../model.py)의 몸, 뼈대, 색칠 방법을 그대로 가져다 쓴다
# 모양은 A로 확정(2026-12-30). Witch_1~3은 A에 가게 주인공의 옷을 입힌 후보: 1 앞치마, 2 블라우스와 빨간 앞치마, 3 하얀 요리사
# blender -b --factory-startup -P model.py -- Witch_A|Witch_B|Witch_C|Witch_1|Witch_2|Witch_3 결과.blend 표정시트.png 질감폴더
import os,sys
D=os.path.dirname(os.path.abspath(__file__)); base=os.path.join(D,'..','model.py'); text=open(base,encoding='utf-8').read(); animal=open(os.path.join(D,'..','동물','model.py'),encoding='utf-8').read(); __file__=os.path.abspath(base)
HEAD,REST=text.split('sleeve,hem=dict(',1); ENDING='bpy.data.objects.remove(src)'+REST.split('bpy.data.objects.remove(src)',1)[1]
exec(compile(HEAD,'기본손님_앞','exec')); wear='1' if who=='Witch' else who[-1] if who[-1].isdigit() else ''; ver='A' if wear else who[-1]     # Witch: 주인공으로 확정한 것(A 모양에 1번 앞치마 옷, 2026-12-30)
exec(compile('def curve('+animal.split('def curve(',1)[1].split('def rim(',1)[0],'동물손님_도구','exec'))     # curve, tube, ring
# 색 8칸: 살, 금발, 검정, 치마, 신발, 금색, 빨강, 크림 (숲 스테이지 마녀의 색)
PAL[who]=[('FDE0CF','F8DA9E','2C2B2D','38363B','4A2A22','E8B53C','CB3E3C','FCECD8')]
SK,HR,BK,DR,SH,GO,RD,CR=range(8); HT=CR if wear=='3' else BK      # HT: 모자 색
if wear=='2': PAL[who]=[('FDE0CF','F8DA9E','2C2B2D','6E4630','4A2A22','E8B53C','CB3E3C','FCECD8')]
TOP_=CR if wear in('2','3') else BK; arm=.170 if wear in('1','2') else .222
skin=from_body(SK,0,x0=arm); shoes=from_body(SH,.013,z1=.070,soft=6); legs=from_body(DR,.004,z0=.05,z1=.22)
top=from_body(TOP_,.013,z0=.225,z1=.468,x1=arm,soft=2); from_body(RD if wear=='3' else CR,.019,z0=.30,x0=arm-.018,x1=arm+.014,soft=1)
def w(v): t=.5*max(0,min(1,(.250-v.z)/.13)); l=max(0,min(1,.5+v.x/.20)); return {'Hips':1-t,'LeftUpLeg':t*l,'RightUpLeg':t*(1-l)}
low=grid([[Vector((r*math.cos(2*math.pi*i/36),-.045+r*.86*math.sin(2*math.pi*i/36),z)) for i in range(36)] for r,z in((.150,.262),(.166,.235),(.180,.20),(.192,.16),(.203,.12),(.210,.085),(.196,.080),(.15,.10),(.02,.12))],DR,weights=w)
grid([[Vector((r*math.cos(2*math.pi*i/20),-.058+r*math.sin(2*math.pi*i/20),z)) for i in range(20)] for r,z in((.085,.44),(.085,.50))],SK,'Neck'); T=tree([top,low])
# ---- 망토: 겉은 검정, 안은 빨강. 앞을 열어 두 손이 나오게 한다 ----
def cape(L,gap):
    def rows(d): return [[Vector((math.sin(a)*(r-d),-.052-math.cos(a)*(r-d)*.86,z+(.05*(1-abs(k))**2 if r>.2 else 0))) for j in range(41) for k in[1-2*abs(j/40-.5) if 0 else (j/20-1)] for a in[math.radians(180+k*(180-gap*(.35+.65*i/(len(L)-1))))]] for i,(r,z) in enumerate(L)]
    grid(rows(0),BK,'Spine1',loop=False); grid(rows(.010)[::-1],RD,'Spine1',loop=False)
    a,b=rows(0)[-1],rows(.010)[-1]; grid([[p+Vector((0,0,.004)) for p in a],[p-Vector((0,0,.010)) for p in a],[p-Vector((0,0,.010)) for p in b]],RD,'Spine1',loop=False)
if not wear: cape(dict(A=[(.095,.478),(.150,.462),(.200,.425),(.232,.37),(.252,.31),(.262,.255)],B=[(.095,.478),(.150,.462),(.198,.425),(.222,.38),(.235,.335)],C=[(.095,.478),(.150,.462),(.202,.425),(.232,.36),(.252,.28),(.268,.19),(.278,.115)])[ver],dict(A=46,B=40,C=50)[ver])
for s in(1,-1) if wear!='2' else(): patch(T,[[(s*(3+20*t),.476-.050*t-.012*(1-t)),(s*(40+24*t),.480-.030*t)] for t in(0,.5,1)],CR,.026,.012)     # 옷깃
if wear!='2': dot(T,0,.432,.020,GO)
def bow(c):
    back=T[0].ray_cast(Vector((0,.6,.262)),Vector((0,-1,0)))[0].y; ell((0,back+.018,.262),(.036,.022,.03),c,'Hips',False); [ell((d*.040,back+.020,.235),(.030,.016,.052),c,'Hips',False,(0,d*-24,0),12,8) for d in(1,-1)]
def firm(o):     # 허리띠는 허리뼈에만 붙인다(다리를 따라 비스듬히 당겨지지 않게)
    k=range(len(o.data.vertices)); [g.remove(k) for g in o.vertex_groups]; o.vertex_groups['Hips'].add(k,1,'REPLACE')
if wear=='1':     # 검은 원피스에 크림색 앞치마
    patch(T,rect(-32,32,.255,.392,9,8),CR,.012); patch(T,rect(-56,56,.100,.262,23,12),CR,.018); firm(patch(T,rect(-179,179,.246,.274,41,3),RD,.024)); bow(RD)
    for s in(1,-1): patch(T,[[(s*(24+6*k+k2),.385+.075*k) for k2 in(-6,0,6)] for k in[i/6 for i in range(7)]],CR,.013,.008)
if wear=='2':     # 크림색 블라우스, 검은 조끼, 빨간 앞치마와 목수건
    patch(T,[[(-58+7.25*j,z) for j in range(17)] for z in(.255,.285,.315,.345,.375)][::-1],BK,.012); patch(T,rect(-50,50,.105,.262,21,12),RD,.018); patch(T,rect(-179,179,.244,.276,41,3),BK,.022); bow(BK)
    patch(T,rect(-179,179,.440,.468,41,3),RD,.016,.014); patch(T,[[(w*k/4,z) for k in range(-4,5)] for w,z in((58,.462),(44,.440),(28,.415),(13,.392),(2,.375))],RD,.026,.014)     # 삼각 목수건
if wear=='3':     # 하얀 요리사 웃옷, 금단추 두 줄, 빨간 허리띠
    for z in(.385,.335,.285): [dot(T,a,z,.013,GO) for a in(-15,15)]
    patch(T,rect(-179,179,.240,.274,41,3),RD,.018); patch(T,rect(-54,54,.115,.250,21,10),CR,.018); bow(RD)
# ---- 금발 ----
F=lambda a:max(0,min(1,(-math.sin(math.radians(a))-.40)/.30))      # 얼굴 앞만 1
part=lambda a:.16*max(0,1-abs(((a+90+180)%360)-180-8)/16)          # 가르마
cap(lambda a:-.50+(.56+.50)*F(a)+part(a),HR,1.10,N=72)
def lock(p,c=HR,n=12): tube([(*hp(q[:3]),q[3]*H[3]) for q in p],c,'Head',N=n,M=14)
low_=dict(A=-1.02,B=-.92,C=-1.05)[ver]
for d in(1,-1):
    lock([(d*.90,-.42,.35,.10),(d*1.04,-.46,-.10,.20),(d*1.06,-.42,-.55,.21),(d*1.10,-.40,low_+.10,.15),(d*1.30,-.44,low_+.05,.07),(d*1.40,-.44,low_+.20,.004)])     # 얼굴 옆 머리, 끝이 밖으로 말림
    if ver!='B': lock([(d*.86,.20,.20,.16),(d*.98,.25,-.35,.28),(d*.98,.28,-.80,.24),(d*1.10,.30,low_-.06,.13),(d*1.32,.32,low_+.06,.004)])
    lock([(d*.10+.08,-.90,.74,.09),(d*.38+.05,-.98,.60,.13),(d*.72,-.82,.40,.12),(d*.96,-.62,.16,.004)])      # 앞머리
if ver!='B':
    for x in(-.55,0,.55): lock([(x*.8,.75,.10,.20),(x,.98,-.40,.33),(x,.95,-.85,.25),(x*1.1,1.10,low_-.04,.10),(x*1.15,1.28,low_+.08,.004)])
else:   # 양 갈래로 묶은 머리
    for d in(1,-1):
        ell((d*1.06,.10,-.42),(.13,.15,.10),RD,seg=14,ring=8); lock([(d*1.02,.10,-.40,.10),(d*1.20,.10,-.62,.24),(d*1.26,.08,-.98,.25),(d*1.20,.04,-1.32,.15),(d*1.34,.02,-1.46,.004)],n=16)
# ---- 모자: (뒤로 젖힌 각도, 자리, 챙 반지름, 통 높이, 통 굵기) ----
tilt,at,br,ht,kr=dict(A=(31,(0,.26,.04),1.62,1.25,.92),B=(38,(0,.44,.10),1.22,1.00,.74),C=(18,(0,.10,.0),2.05,1.50,1.0))[ver]
bz=.52; lathe([(kr*1.02,bz),(br*.75,bz-.13),(br*.985,bz-.10)],RD,at,tilt,N=48); lathe([(br*.985,bz-.10),(br,bz-.06),(br*.97,bz-.03),(br*.75,bz-.04),(kr*1.04,bz+.12)],HT,at,tilt,N=48)
lathe([(kr*1.05,bz+.07),(kr*1.07,bz+.13),(kr*1.0,bz+.36),(kr*.94,bz+.38)],RD,at,tilt,N=40)
M=Matrix.Rotation(math.radians(-tilt),3,'X'); c0=hp(at); P=lambda x,y,z:c0+M@Vector((x*H[3],y*H[3],z*H[5]))
tube([(*P(x,y,bz+.25+z*ht),r*kr*H[3]) for x,y,z,r in((0,0,0,1.0),(0,0,.22,.86),(.01,.02,.45,.62),(.05,.05,.68,.40),(.17,.08,.86,.25),(.38,.10,.90,.16),(.56,.10,.76,.005))],HT,'Head',N=32,M=26)
def buckle():
    c=P(0,-kr*1.08,bz+.235); r,k=.050,.012; n=24; grid([[c+M@Vector(((r+k*math.cos(b))*math.cos(2*math.pi*i/n),k*math.sin(b),(r+k*math.cos(b))*math.sin(2*math.pi*i/n))) for i in range(n)] for b in[2*math.pi*j/8 for j in range(9)]],GO)
buckle()
exec(compile(ENDING.replace("r=['Farmer','Lady','OldMan'].index(who)","r=0"),'기본손님_뒤','exec'))
