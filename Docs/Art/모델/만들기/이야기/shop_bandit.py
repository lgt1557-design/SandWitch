# 강도단을 손님의 몸(2등신)으로 만든다: 고른 차림(대장은 챙모자와 안대, 부하는 두건과 조끼)은 시안 그대로. 도구는 손님/model.py와 이웃/model.py의 것
# 저장소 맨 위에서: blender -b --factory-startup -P shop_bandit.py -- Boss|Thug0..Thug7 결과.blend 표정시트.png 질감폴더      표정시트는 shop_bandit_faces.html을 2048x4608로 찍은 그림
import os
ME_=os.path.dirname(os.path.abspath(__file__)).replace('\\','/'); __file__=ME_+'/../이웃/model.py'; T_=open(__file__,encoding='utf-8').read()
T_=T_[:T_.index("neck(S0)\nif kind=='Bruno'")].replace("[kind]; PROPS","['Bruno']; PROPS").replace("[f'{kind}_{ver}']","['Bruno_A']"); exec(compile(T_,'이웃_앞','exec'))
boss=who=='Boss'; n_=0 if boss else int(who[-1]); SK,HR,SHIRT,PANTS,LE,VEST,CAP,GOLD=range(8)      # 대장: 1 머리와 모자와 장화, 2 긴 옷, 5 털깃, 6 빨강
PAL[who]=[('DDA67F','332C34','6A343C','3E3A44','7A5334','B79A74','B33A3E','E0AE3E')] if boss else [[(a,b,'D9C7A0','5A4A3C','4A3226',v,c,'E0AE3E') for a,b,c,v in(('E9B48E','4A3326','8C3B3B','6E5A3E'),('D9A077','2F2A2B','5E7A4A','7A5334'),('F0C7A6','9A5A2E','C08A3A','4F5B6B'),('F2C9A8','B9502E','4A6A86','5A4A3C'),('C98F66','3A2E2A','7A5A86','6B4A30'),('F0C7A6','C9A25A','3E7A78','7A3E36'),('DDA67F','8A8580','B8692F','4F6148'),('E9B48E','6B4630','A8A08C','7E3B40'))][n_]]
look_=-1 if boss else (0,1,2,0,2,1,0,2)[n_]; neck(SK); fat=.026 if boss else .008
for v in src.data.vertices:
    k=min(1,abs(v.co.x)/.10); v.co.x+=math.copysign(fat*k,v.co.x) if abs(v.co.x)>1e-4 else 0; v.co.y=-.05+(v.co.y+.05)*(1+(.15 if boss else .05)*max(0,1-abs(v.co.z-.28)/.18)*(abs(v.co.x)<.17))
arm=(.214 if boss else .196)+fat*.6; skin=from_body(SK,0,x0=arm-.012); drop(skin,lambda a,z:z<.10); from_body(HR if boss else LE,.015,z1=.098,soft=6)
low=from_body(PANTS,.009,z0=.080,z1=.250,soft=3); top=from_body(SHIRT,.015,z0=.135 if boss else .175,z1=.468,x1=arm,soft=2,flare=.14 if boss else .10); T=tree([top,low])
if boss: from_body(LE,.023,z0=.366,x0=arm-.026,x1=arm+.010,soft=1)     # 가죽 소맷부리
else:
    for s in(1,-1): patch(T,[[(s*(a0+(52-a0)*j/8),z) for j in range(9)] for z,a0 in((.438,30),(.40,26),(.35,23),(.30,24),(.262,27),(.225,32))],VEST,.008,.010)      # 앞이 벌어진 조끼. 옆과 뒤
    v_=from_body(VEST,.0235,z0=.225,z1=.440,x1=.150,soft=2); drop(v_,lambda a,z:abs(a)<44)
firm(patch(T,rect(-179,179,.236,.264,41,3),LE,.019)); block(Vector((0,T[0].ray_cast(Vector((0,-.8,.250)),Vector((0,1,0)))[0].y-.026,.250)),(.050,.012,.038),GOLD,'Hips')
def ruff(R,r,z,cell,n=0,amp=0):      # 목에 두른 것
    grid([[Vector(((R+r*math.cos(b)+amp*abs(math.sin(n*a/2))*(math.sin(b)<.2))*math.cos(a),-.058+(R+r*math.cos(b)+amp*abs(math.sin(n*a/2))*(math.sin(b)<.2))*math.sin(a),z+r*.78*math.sin(b)-(.5*amp*abs(math.sin(n*a/2)) if math.sin(b)<.2 else 0))) for a in[2*math.pi*i/96 for i in range(96)]] for b in[2*math.pi*j/10 for j in range(11)]],cell,'Spine1')
if boss:
    patch(T,[[(-34+70*t,.420-.140*t+w) for w in(-.016,.016)] for t in[i/12 for i in range(13)]],LE,.009,.008); ruff(.122,.046,.452,VEST,16,.020); ball((0,-.222,.448),(.024,.014,.024),GOLD,'Spine1')
else:
    ruff(.104,.032,.466,CAP); tube([(.060,-.178,.462,.020),(.078,-.205,.425,.034),(.070,-.212,.385,.026),(.062,-.214,.350,.002)],CAP,'Spine1',N=12,M=14,flat=.35)
# ---- 머리 ----
ears(); ell((0,-1.04,-.13),(.115 if boss else .105,.13,.10),SK,seg=14,ring=8); cap(lambda a:-.46+(.50+.46)*front(a),HR,1.07)
def beard(top_,fat_,long):
    rows=[]
    for j in range(13):
        r=[]
        for i in range(44): a=2*math.pi*i/44; f=front(math.degrees(a)); e=math.asin(max(-.97,top_(f))); p=e+(-math.pi/2-e)*j/12; k=1.06+fat_*f*math.sin(math.pi*min(1,j/7)/2); r.append(hp((k*math.cos(p)*math.cos(a),k*math.cos(p)*math.sin(a),1.03*math.sin(p)*(1+long*f))))
        rows.append(r)
    grid(rows,HR)
def moust(w,up,z=-.32):
    for d in(1,-1): lock([(d*.01,-1.05,z,w*.7),(d*.20,-1.10,z-.03,w),(d*.42,-1.03,z-.04,w*.7),(d*.56,-.94,z+up*.5,w*.42),(d*.58,-.91,z+up,.004)])
if boss or look_==1: beard(lambda f:-.97+(.97-.66)*min(1,f*1.9)+.42*(1-f)*min(1,f*4),.05,.06); moust(.085 if boss else .070,.14)
if look_==0: moust(.100,-.10)
if look_==2: moust(.050,.12); tube([(*hp((0,-.80,-.62)),.022),(*hp((0,-.80,-.80)),.028),(*hp((.02,-.82,-.98)),.018),(*hp((.05,-.86,-1.14)),.002)],HR,'Head',N=12,M=12)
for d in(1,-1): lock([(d*.92,-.44,.40,.09),(d*1.00,-.38,.05,.11),(d*.98,-.38,-.24,.004 if look_ not in(-1,1) else .08)])
if boss:      # 챙 넓은 검은 모자: 옆이 들린 챙, 붉은 띠와 깃
    HT=(17,(0,.12,.05),5); M,P=tilted(*HT); N=56
    def brim(prof,c): grid([[P(r*math.cos(a),r*math.sin(a)*(.98-.20*max(0,-math.sin(a))*min(1,max(0,(r-1)/.4))),z+.10*max(0,-math.sin(a))*max(0,r-1)+up*abs(math.cos(a))**2.5) for a in(2*math.pi*i/N for i in range(N))] for r,z,up in prof],c)
    brim([(.98,.50,0),(1.40,.46,.10),(1.72,.47,.34),(1.74,.53,.34),(1.40,.53,.11),(1.0,.60,0)],HR); hat([(1.04,.53),(1.07,.56),(1.06,.72),(1.0,.74)],CAP,HT[1],HT[0],HT[2]); hat([(1.0,.60),(1.02,.76),(.99,1.02),(.84,1.18),(.50,1.24),(0,1.22)],HR,HT[1],HT[0],HT[2])
    tube([(*P(-.98,-.20,.66),.014),(*P(-1.20,.05,1.06),.036),(*P(-1.34,.40,1.44),.048),(*P(-1.60,.72,1.56),.036),(*P(-1.88,.92,1.36),.002)],CAP,'Head',N=14,M=22,flat=.45)
else:      # 두건과 옆의 매듭
    t_=(-7,6,-4)[look_]; cap(lambda a:.30+(.52-.30)*front(a)+.12*math.sin(math.radians(t_))*math.cos(math.radians(a))*3,CAP,1.15)
    K_=hp((1.10,.20,.34)); ball(K_,(.030,.028,.030),CAP,'Head'); tube([(*K_,.016),(*(K_+Vector((.050,.010,.028))),.030),(*(K_+Vector((.088,.014,.018))),.002)],CAP,'Head',N=10,M=10,flat=.45); tube([(*K_,.014),(*(K_+Vector((.040,.016,-.045))),.028),(*(K_+Vector((.050,.024,-.098))),.002)],CAP,'Head',N=10,M=10,flat=.45)
final=False; exec(compile(ENDING.replace("r=['Farmer','Lady','OldMan'].index(who)","r=0 if boss else n_+1"),'기본손님_뒤','exec'))
