# 동물 손님의 옷 후보. 몸, 얼굴, 뼈대, 꼬리는 확정한 것(../동물/model.py)을 그대로 쓰고 옷과 소품만 바꾼다. 원본 .blend는 읽지도 덮어쓰지도 않는다
# blender -b --factory-startup -P outfits.py -- 이름 결과.blend 질감폴더(확정한 표정 그림이 있는 곳)  새질감폴더
# 이름: Squirrel_Now, Squirrel_Vest|Apron|Knit, Mole_Now, Mole_Miner|Garden|Coat.  _Now는 지금 모양이고 색이 세 벌(1 지금, 2와 3 새 색)
import os,sys
A=sys.argv[sys.argv.index('--')+1:]; WHO,OUT,FACES,TEX=A[0],A[1],os.path.abspath(A[2]),os.path.abspath(A[3]); KIND,LOOK=WHO.split('_')
HERE_=os.path.dirname(os.path.abspath(__file__)); BASE_=os.path.join(HERE_,'..','동물','model.py'); text=open(BASE_,encoding='utf-8').read()
FRONT_,BODY_=text.split("if kind=='Squirrel':",1); BODY_,END_=BODY_.rsplit('exec(compile(ENDING',1); END_='exec(compile(ENDING'+END_
import bpy,numpy as np
def sheet_from(folder):
    '''확정한 표정 그림 여덟 장을 faces.html을 찍은 것과 같은 한 장으로 되붙인다'''
    S=np.ones((1024,2048,4),'f')
    for r,k in enumerate(('Squirrel','Mole')):
        for c,n in enumerate(('Normal','Happy','Angry','Eat')):
            im=bpy.data.images.load(f'{folder}/T_Guest_{k}_Face_{n}.png'); p=np.empty(512*512*4,'f'); im.pixels.foreach_get(p); S[r*512:r*512+512,c*512:c*512+512]=p.reshape(512,512,4)[::-1]
    im=bpy.data.images.new('표정',2048,1024,alpha=False); im.pixels.foreach_set(S[::-1].ravel()); im.filepath_raw=f'{TEX}/_표정_{WHO}.png'; im.file_format='PNG'; im.save(); return im.filepath_raw
os.makedirs(TEX,exist_ok=True); SHEET=sheet_from(FACES); sys.argv=sys.argv[:sys.argv.index('--')]+['--',WHO,OUT,SHEET,TEX]
__file__=BASE_; exec(compile(FRONT_,'동물_앞','exec'))
NOW=PAL[who][0]
# 색 8칸의 뜻은 옷마다 다르다. 0과 1은 언제나 털과 귀 안쪽(두더지는 분홍), 다람쥐의 4는 코와 함께 쓰므로 언제나 빨강
PAL[who]=dict(
 Squirrel_Now=[NOW,('DC7F2E','F6CFA0','C9DDE6','5A3A25','CC4A35','B23A3A','D9534A','F3E7CC'),('DC7F2E','F6CFA0','EBCB7A','5A3A25','CC4A35','4E7D4E','7DB04F','F3E7CC')],
 Mole_Now=[NOW,('8A8096','EFAFA6','B5503F','241B18','805A3C','7F8B5A','4E5A38','F1EEE8'),('8A8096','EFAFA6','3F6F8E','241B18','805A3C','C98F5A','7A4A2C','F1EEE8')],
 # 셔츠, 붓 자루, 목도리, 조끼, 물감, 단추
 Squirrel_Vest=[('DC7F2E','F6CFA0','F3E7CC','5A3A25','C2453A','4E7D5A','3F97D6','EDC23A')],
 # 셔츠, 붓 자루, 빨간 얼룩, 앞치마와 두건, 물감, 두건의 점
 Squirrel_Apron=[('DC7F2E','F6CFA0','F3E7CC','5A3A25','CC4A35','3E8C8A','3F97D6','F6EBD3')],
 # 스웨터, 붓 자루, 목도리, 털모자, 물감, 방울과 접은 단과 줄무늬
 Squirrel_Knit=[('DC7F2E','F6CFA0','46598F','5A3A25','C9473A','46598F','3F97D6','F3E7CC')],
 # 멜빵바지, 안경, 단추, 안전모, 등의 테, 등불
 Mole_Miner=[('8A8096','EFAFA6','3F6289','241B18','D9B46A','E8A92E','6B5B4C','FFF3B8')],
 # 셔츠, 안경, 나무, 앞치마, 새싹, 그물
 Mole_Garden=[('8A8096','EFAFA6','F3E7CC','241B18','805A3C','5E8F4A','8CC152','F1EEE8')],
 # 코트, 안경, 단추, 모자, 모자 띠, 깃과 나비넥타이
 Mole_Coat=[('8A8096','EFAFA6','8E6238','241B18','E8D8B5','A9784A','5E3B26','B5452F')])[who]
def scarf(c,hang=18,low=.300):
    '''목에 두른 목도리와 앞으로 늘어진 한 가닥'''
    N,K=30,10; grid([[Vector(((.112+.036*math.cos(2*math.pi*k/K))*math.cos(2*math.pi*i/N),-.058+(.108+.036*math.cos(2*math.pi*k/K))*math.sin(2*math.pi*i/N),.462+.034*math.sin(2*math.pi*k/K)-.012*max(0,-math.sin(2*math.pi*i/N)))) for i in range(N)] for k in range(K+1)],c,'Neck')
    patch(T,rect(hang-9,hang+9,low,.445,5,7),c,.022,.018)
def cut_cover(o,x,z0,z1,arm=.105):
    '''옷에 덮인 털을 지운다(앉을 때 뚫고 나오지 않게)'''
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if (lambda c:abs(c.x)<x and z0<c.z<z1)(f.calc_center_median())],context='FACES'); bm.to_mesh(o.data); bm.free()
ver='A'; final=True
if LOOK=='Now': exec(compile("if kind=='Squirrel':"+BODY_.replace('final','True'),'동물_지금','exec'))
elif kind=='Squirrel':
    # 귀, 꼬리, 붓은 확정한 줄을 그대로 실행하고 옷과 모자의 줄만 뺀다
    L_=BODY_.split("if kind=='Mole':")[0].split('\n'); keep=[l for l in L_ if not any(k in l for k in('skin=from_body','top=from_body','patch(T','dot(T','by=dict'))]
    ver='A'; final=True; exec(compile("if kind=='Squirrel':"+'\n'.join(keep),'동물_몸','exec')); long=LOOK=='Knit'
    skin=from_body(C0,0,x0=.222 if long else .183); drop(skin,lambda a,z:z<.30); legs=from_body(C0,0,z1=.225)
    top=from_body(C2,.013,z0=.182,z1=.468,x1=.236 if long else .195,soft=2,flare=.09); T=tree([top])
    if LOOK=='Vest':
        vest=from_body(C5,.027,z0=.196,z1=.452,x1=.148,soft=2,flare=.09); open_front(vest,.030,.075); rim(vest)
        for z in(.345,.295,.245): dot(T,0,z,.012,C7)
        T=tree([top,vest]); scarf(C4)
    if LOOK=='Apron':
        patch(T,rect(-32,32,.262,.400,7,6),C5,.010); patch(T,rect(-58,58,.190,.272,21,6),C5,.014); patch(T,rect(-179,179,.258,.280,41,3),C5,.012)
        T=tree([top]); 
        for a,z,r,c in((-14,.345,.017,C4),(4,.365,.012,C7),(16,.325,.015,C6),(30,.225,.018,C4),(-32,.232,.015,C6)): dot(T,a,z,r,c)
        lim=lambda a:-.18+(.60+.18)*front(a); cap(lim,C5,1.10)
        for a,e in((-90,56),(-55,52),(-125,52),(-20,40),(-160,40),(20,30),(160,30),(60,40),(120,40),(90,14),(90,64),(-90,82)):
            p,q=math.radians(e),math.radians(a); n=1.10; ell((n*math.cos(p)*math.cos(q),n*math.cos(p)*math.sin(q),n*math.sin(p)),(.085,.095,.09),C7,seg=10,ring=8)
        ell((0,1.06,-.12),(.17,.15,.15),C5); [ell((d*.24,1.12,-.32),(.15,.09,.24),C5,rot=(10,d*-32,0),seg=14,ring=10) for d in(1,-1)]
    if LOOK=='Knit':
        for z in(.215,.262): patch(T,rect(-179,179,z,z+.022,41,3),C7,.004,.008)
        lathe([(.93,.44),(1.05,.42),(1.09,.50),(1.07,.62),(.98,.66)],C7,(0,.10,0),14,N=44); lathe([(.99,.60),(.97,.78),(.84,1.00),(.55,1.17),(.2,1.25),(0,1.26)],C5,(0,.10,0),14,N=44); ell((0,.40,1.27),(.24,.27,.25),C7); scarf(C4,20,.330)
else:
    glasses=lambda:[ring((d*.41,-.96,-.08),.064,.0045,C3,d*22) for d in(1,-1)]+[ell((0,-1.07,-.05),(.09,.03,.018),C3,seg=10,ring=8)]
    ell((0,-1.06,-.32),(.17,.17,.165),C1); glasses()
    fur=from_body(C0,0,z0=.062,x1=.232); from_body(C1,0,z1=.062); from_body(C1,0,x0=.232)
    def button(x,z): dot(T,x,z,.013,C4)
    if LOOK=='Miner':
        low=from_body(C2,.012,z0=.082,z1=.262,soft=3); cut_cover(fur,.2,.10,.245); T=tree([fur,low])
        patch(T,rect(-36,36,.245,.375,9,7),C2,.012,.012)
        for s in(1,-1): patch(T,[[(s*(27-7*t+k),.445-.085*t) for k in(-5,0,5)] for t in[i/5 for i in range(6)]],C2,.010,.012); patch(T,[[(180+s*(22-8*t+k),.445-.20*t) for k in(-5,0,5)] for t in[i/9 for i in range(10)]],C2,.010,.012)
        T=tree([fur]); [dot(T,s*23,.358,.022,C4) for s in(1,-1)]
        lathe([(.98,.44),(1.20,.36),(1.23,.40),(1.20,.45),(1.06,.52)],C5,(0,.06,.02),15,N=44); lathe([(1.07,.46),(1.07,.66),(.97,.90),(.74,1.08),(.38,1.18),(0,1.20)],C5,(0,.06,.02),15,N=44)
        ell((0,.08,1.05),(.13,.90,.24),C5,rot=(-15,0,0)); ell((0,-.90,.86),(.27,.20,.27),C6); ell((0,-1.03,.87),(.20,.14,.20),C7)
    if LOOK=='Garden':
        top=from_body(C2,.013,z0=.190,z1=.468,x1=.195,soft=2,flare=.05); cut_cover(fur,.18,.215,.44); T=tree([top])
        patch(T,rect(-32,32,.262,.405,7,6),C5,.010); patch(T,rect(-60,60,.196,.272,21,6),C5,.014); patch(T,rect(-179,179,.258,.280,41,3),C5,.012); patch(T,rect(-17,17,.300,.350,6,4),C6,.024,.012)
        for s in(1,-1): patch(T,[[(s*(26-6*t+k),.448-.05*t) for k in(-5,0,5)] for t in(0,.5,1)],C5,.010)
        c=hp((0,.12,.97)); tube([(c.x,c.y,c.z-.01,.012),(c.x+.004,c.y,c.z+.035,.010),(c.x,c.y+.004,c.z+.070,.009)],C5,'Head',N=10,M=6)
        for d in(1,-1): ell((d*.30,.13,1.42),(.32,.19,.075),C6,rot=(0,d*-24,d*12),seg=18,ring=10)
        m_=BODY_.split("if ver!='A' or final:",1)[1].split('\n'); ver='A'; exec(compile('if 1:'+'\n'.join([m_[0]]+[l for l in m_[1:] if l.startswith('        ') and 'patch(T' not in l]),'잠자리채','exec'))
    if LOOK=='Coat':
        top=from_body(C2,.015,z0=.130,z1=.468,x1=.222,soft=2,flare=.10); cut_cover(fur,.19,.150,.44); T=tree([top])
        for s in(1,-1): patch(T,[[(s*(4+14*t),.462-.085*(1-t)),(s*(20+24*t),.466-.050*(1-t))] for t in(0,.5,1)],C5,.012,.012)
        for z in(.325,.265,.205): button(0,z)
        f=T[0].ray_cast(Vector((0,-.6,.418)),Vector((0,1,0)))[0]; ell((0,f.y-.012,.418),(.014,.012,.014),C7,'Neck',False,seg=10,ring=8); [ell((d*.030,f.y-.010,.418),(.026,.013,.021),C7,'Neck',False,(0,d*14,0),12,8) for d in(1,-1)]
        lathe([(.98,.44),(1.08,.42),(1.105,.50),(1.09,.58),(1.02,.60)],C6,(0,.05,.02),12,N=44); lathe([(1.06,.55),(1.06,.70),(.95,.94),(.70,1.11),(.35,1.19),(0,1.21)],C5,(0,.05,.02),12,N=44)
        ell((0,-.98,.60),(.60,.42,.07),C5,rot=(10,0,0),seg=26); ell((0,1.08,.24),(.60,.40,.07),C5,rot=(-34,0,0),seg=26); ell((0,.28,1.20),(.12,.13,.10),C6)
exec(compile(END_,'동물_뒤','exec'))
