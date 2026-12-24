# 마녀 시안 2: 게임 카메라에서 본 그림 위에 단색 + 펜 선 + 그늘 한 단을 칠한다. 좌표는 1704x2184 기준.
import sys; sys.path.insert(0,sys.argv[1]); from lib import *
s=np.fromfile(D+'scr.raw',np.float32).reshape(2645,2064,4)[::-1]; a=np.load(D+'albedo.npy'); H,W=a.shape[:2]; K=2064/1704
hx=lambda c: np.array([int(c[i:i+2],16) for i in(0,2,4)],np.float32)/255
INK=hx('1C130E'); NAVY,NAVY2=hx('333F6E'),hx('252D50'); HAIR,HAIR2=hx('E9E3DD'),hx('CFC4BF'); WHITE,WHITE2=hx('F4EFE0'),hx('D3CBC0'); SKIN,SKIN2=hx('F0CDB4'),hx('DBA588')
yy,xx=np.mgrid[0:H,0:W].astype(np.float32); X=xx/K; Y=yy/K
def poly(p):
    m=np.zeros((H,W),bool); q=p[-1]
    for c in p:
        if c[1]!=q[1]: m^=((c[1]>Y)!=(q[1]>Y))&(X<(q[0]-c[0])*(Y-c[1])/(q[1]-c[1])+c[0])
        q=c
    return m
S=lambda pts:[((x+300)/K,(y+800)/K) for x,y in pts]
slot=s[...,2]; body=slot==0; front=slot==1; lum=a.mean(-1); warm=a[...,0]-a[...,2]
navy=body&(lum<.5); 
hairface=front&(poly(S([(320,70),(495,85),(465,165),(440,230),(420,290),(388,332),(320,320)]))|poly(S([(780,70),(830,165),(860,215),(900,260),(975,300),(1058,314),(1058,70)]))|poly(S([(455,615),(505,625),(565,702),(640,748),(455,748)]))|poly(S([(1165,555),(1110,565),(1035,640),(985,700),(960,745),(1165,745)])))
hairface|=front&(Y<738)&(warm<.15)
ear=body&(poly([(505,1010),(520,985),(560,985),(600,1040),(612,1100),(660,1165),(650,1185),(600,1150),(545,1100),(512,1050)])|poly([(1165,1010),(1200,960),(1240,975),(1248,1040),(1215,1110),(1170,1150),(1120,1185),(1120,1120)]))
strip=body&(X>585)&(X<1010)&(Y<960)&(warm>.1)|body&(X>560)&(X<1190)&(Y>960)&(Y<1240)&(warm>.1)
head=(Y<1262)|(Y<1330)&((X<700)|(X>1190))&(lum>.5)
white=body&~navy&(warm<.105); skin=body&~navy&~white
hair=(body&~navy&head&~ear&~strip&~((X>800)&(X<1090)&(Y>1225)))|hairface
collar=body&~navy&~hair&~head&(X>700)&(X<1180)&(Y<1530)&(warm<.105)|body&(X>1000)&(X<1130)&(Y>1235)&(Y<1290)&(warm<.105)&~navy
skin=body&~navy&~hair&~collar
# 헝클어진 가장자리를 고르게: 흐린 뒤 가장 센 것
cl=[navy,hair,collar,skin]; bl=np.stack([blur(c.astype(np.float32),9) for c in cl],-1); C=np.argmax(bl,-1)
# 큰 깊이 차이가 있는 곳(다른 물체)은 원래 분류를 쓴다
z=s[...,3]; near=np.zeros((H,W),bool)
dz=np.zeros((H,W),bool); dz[1:]|=abs(z[1:]-z[:-1])>.015; dz[:,1:]|=abs(z[:,1:]-z[:,:-1])>.015
def islands(m,small): # 작은 외딴 조각 찾기 (4칸씩 묶어 빠르게)
    q=4; h,w=(H+q-1)//q,(W+q-1)//q; pad=np.zeros((h*q,w*q),bool); pad[:H,:W]=m; g=pad.reshape(h,q,w,q).sum((1,3)); left=g>0; bad=np.zeros((h,w),bool)
    for y0,x0 in zip(*np.nonzero(left)):
        if not left[y0,x0]: continue
        left[y0,x0]=False; st=[(y0,x0)]; k=0
        while k<len(st):
            y1,x1=st[k]; k+=1
            for y2 in range(max(0,y1-1),min(h,y1+2)):
                for x2 in range(max(0,x1-1),min(w,x1+2)):
                    if left[y2,x2]: left[y2,x2]=False; st.append((y2,x2))
        if sum(int(g[c]) for c in st)<small:
            for c in st: bad[c]=True
    return np.repeat(np.repeat(bad,q,0),q,1)[:H,:W]&m
near=blur(dz.astype(np.float32),7)>.02; orig=np.select(cl,[0,1,2,3],0); C=np.where(near,orig,C)
paint_on=body|hairface
bad=np.zeros((H,W),bool)
for k in range(4): bad|=islands(paint_on&(C==k),1500)
half=lambda m: m[:H//4*4,:W//4*4].reshape(H//4,4,W//4,4).mean((1,3))   # 외딴 얼룩은 둘레의 색으로 (1/4 크기로 계산)
share=np.stack([blur(half((paint_on&(C==j)&~bad).astype(np.float32)),3.5) for j in range(4)],-1); iy,ix=np.nonzero(bad)
C[iy,ix]=np.argmax(share,-1)[np.minimum(iy//4,H//4-1),np.minimum(ix//4,W//4-1)]
# 얼굴 그림의 가장자리에 남은 회색 조각: 귀 옆은 피부, 이마 옆은 머리
box=lambda x0,x1,y0,y1:(X>x0)&(X<x1)&(Y>y0)&(Y<y1)
grey=front&~hairface&((warm<.15)|(lum<.62))
fskin=grey&(box(585,665,1062,1200)|box(1098,1175,1010,1300)); fhair=grey&(box(1085,1145,900,975)|(box(870,985,725,870)&(warm<.1)&(lum>.5))|box(610,668,780,872))|front&(box(560,592,915,975)|box(1088,1145,905,960))&(warm<.19)
paint_on=paint_on|fskin|fhair; C[fskin]=3; C[fhair]=1
o=a.copy()
def fill(k,col): m=paint_on&(C==k); o[m]=col
fill(0,NAVY); fill(1,HAIR); fill(2,WHITE); fill(3,SKIN)
# 손·목·귀: 원래의 어두운 곳을 그늘 한 단으로
sm=paint_on&(C==3); w=blur(sm.astype(np.float32),5); d=blur(a*sm[...,None],5).mean(-1)/np.maximum(w,.02)
FACE,FACE2=hx('E8C2AC'),hx('D3A08A'); up=sm&(Y<1450); o[up]=FACE; o[fskin]=FACE; o[up&ear&(d<.62)]=FACE2; o[up&(Y>1290)&(Y<1352+.12*abs(X-930))]=FACE2
o[sm&(Y>=1450)&(d<.765)]=SKIN2
def spline(p,n=60):
    p=np.array(p,float)
    if len(p)==2: p=np.array([p[0],p.mean(0),p[1]])
    q=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]); out=[]
    for i in range(1,len(q)-2):
        t=np.linspace(0,1,n,endpoint=False)[:,None]; A,B,E,F=q[i-1:i+3]
        out.append(.5*(2*B+(E-A)*t+(2*A-5*B+4*E-F)*t*t+(3*B-A-3*E+F)*t**3))
    return np.vstack(out+[p[-1:]])
def stroke(p,hw,col,on,taper=True,shift=0.,wide=1.):
    c=spline(p)*K; L=np.r_[0,np.cumsum(np.hypot(*np.diff(c,axis=0).T))]; t=L/L[-1]
    if shift: g=np.gradient(c,axis=0); g/=np.hypot(*g.T)[:,None]+1e-6; c=c+np.c_[-g[:,1],g[:,0]]*shift*(np.sin(np.pi*t)**.7)[:,None]
    r=hw*wide*(np.clip(np.sin(np.pi*t),0,1)**.7 if taper else np.ones_like(t))
    for (x,y),q in zip(c,r):
        if q<.4: continue
        i0,i1,j0,j1=int(max(0,y-q-1)),int(min(H,y+q+2)),int(max(0,x-q-1)),int(min(W,x+q+2))
        if i0>=i1 or j0>=j1: continue
        m=(yy[i0:i1,j0:j1]-y)**2+(xx[i0:i1,j0:j1]-x)**2<q*q; m&=on[i0:i1,j0:j1]; o[i0:i1,j0:j1][m]=col
Lg,Sh=5.6,4.0
cloth=[ # (점, 굵기, 그늘 방향)
 ([(985,130),(1030,215),(1075,300),(1112,405)],Lg,1),([(1088,140),(1113,215),(1127,290)],Sh,1),([(1140,300),(1160,268),(1190,240)],Sh,-1),
 ([(505,572),(600,540),(760,521),(900,527),(1020,548),(1120,600),(1228,675)],Lg,1),([(660,497),(760,484),(880,488)],Sh,1),([(1010,495),(1085,530),(1155,590)],Sh,1),
 ([(640,430),(690,398),(765,366)],Sh,1),([(720,600),(850,592),(960,604)],Sh,1),([(812,215),(775,280),(752,340)],Sh,-1),([(1170,290),(1240,310),(1310,300)],Sh,1),
 ([(712,1365),(678,1425),(668,1480),(688,1560),(697,1660),(715,1760),(737,1840)],Lg,-1),([(560,1400),(618,1452),(676,1508)],Lg,1),([(690,1540),(615,1534),(545,1550)],Sh,-1),([(692,1575),(615,1614),(520,1636)],Lg,-1),
 ([(702,1700),(620,1780),(490,1845)],Lg,-1),([(722,1790),(690,1840),(655,1870)],Sh,-1),
 ([(1192,1305),(1222,1390),(1235,1490),(1235,1580),(1255,1680),(1266,1780)],Lg,1),([(1338,1343),(1285,1400),(1240,1485)],Lg,-1),([(1242,1492),(1320,1468),(1425,1472)],Sh,1),([(1240,1516),(1330,1522),(1435,1550)],Lg,1),
 ([(1252,1640),(1350,1712),(1500,1765)],Lg,1),([(1268,1725),(1290,1765),(1322,1800)],Sh,1),
 ([(914,1452),(915,1600),(925,1750),(955,1850),(985,1912)],Sh,-1),([(986,1462),(990,1600),(1001,1750),(1012,1852)],Sh,1),([(866,1498),(870,1530),(880,1566)],Sh,-1),([(1038,1492),(1038,1525),(1027,1552)],Sh,1),
 ([(795,1830),(825,1875),(850,1914)],Sh,-1),([(890,1850),(905,1885),(912,1918)],Sh,-1),([(1068,1835),(1045,1880),(1035,1914)],Sh,1),([(1165,1822),(1115,1872),(1088,1912)],Sh,1),
 ([(772,1916),(880,1931),(980,1933),(1090,1926),(1172,1902)],Lg,1),
 ([(826,1935),(806,2050),(804,2200)],Lg,1),([(890,1940),(880,2060),(886,2200)],Sh,1),([(945,1940),(938,2030),(944,2130)],Sh,1),([(1010,1940),(1022,2060),(1020,2200)],Lg,-1),([(1075,1935),(1088,2010),(1090,2090)],Sh,-1),([(1140,1920),(1150,1965),(1152,2020)],Sh,-1),
 ([(478,2085),(492,2020),(540,1972),(610,1952),(670,1975),(706,2022),(712,2085)],Lg,-1),([(604,1948),(600,1915),(615,1880)],Sh,1),([(664,1962),(690,1930),(728,1912)],Sh,1),([(708,2012),(742,1994),(782,1992)],Sh,1),([(496,2006),(468,1985),(440,1985)],Sh,-1),([(712,2060),(745,2058),(778,2072)],Sh,1),
 ([(1186,2020),(1204,1960),(1250,1911),(1310,1890),(1370,1905),(1406,1950),(1413,2012),(1395,2085)],Lg,-1),([(1214,1930),(1190,1896),(1184,1860)],Sh,-1),([(1266,1896),(1262,1856),(1288,1822)],Sh,1),([(1406,1955),(1450,1942),(1510,1952)],Sh,1),([(1413,2030),(1455,2046),(1500,2078)],Sh,1),([(1345,1890),(1365,1850),(1410,1826)],Sh,1)]
on0=paint_on&(C==0)
for p,h,sd in cloth: stroke(p,h,NAVY2,on0,True,sd*h*1.5,2.5)
for p,h,sd in cloth: stroke(p,h,INK,on0)
for cx,cy in((945,1477),(952,1627),(965,1782)):
    r=((X-cx)**2+((Y-cy)*.95)**2)**.5; o[on0&(r<21)]=INK; o[on0&(r<17.2)]=NAVY; o[on0&(r<17.2)&(X-cx+Y-cy>9)]=NAVY2
hr=[([(485,745),(425,850),(385,980),(368,1110)],Lg,-1),([(565,770),(505,850),(478,940)],Sh,-1),([(352,1060),(332,1130),(334,1195)],Sh,-1),([(402,1090),(408,1160),(428,1215)],Sh,-1),([(505,1110),(520,1170),(560,1215)],Sh,1),
 ([(632,735),(575,815),(548,905)],Lg,-1),([(935,745),(1000,830),(1095,890)],Lg,1),([(1025,745),(1085,825),(1160,890)],Sh,1),([(1160,780),(1230,890),(1272,1010),(1285,1130)],Lg,1),([(1235,800),(1310,910),(1350,1030)],Sh,1),([(1330,1080),(1345,1130),(1338,1180)],Sh,1),([(1385,985),(1412,1045),(1424,1100)],Sh,1),([(1160,1180),(1200,1195),(1250,1185)],Sh,1),([(600,1195),(640,1215),(690,1222)],Sh,1)]
on1=paint_on&(C==1)
for p,h,sd in hr: stroke(p,h,HAIR2,on1,True,sd*h*1.7,3.)
for p,h,sd in hr: stroke(p,h*.72,INK,on1)
for p in([(800,1360),(815,1430),(828,1480)],[(1090,1345),(1085,1410),(1068,1460)]): stroke(p,Sh,WHITE2,paint_on&(C==2),True,0,2.2)
# 옷깃, 소매 끝, 귀, 목: 색이 만나는 자리에 선 (모자와 머리의 경계는 셰이더의 외곽선이 그린다)
B=np.zeros((H,W),bool)
for i,j in((0,2),(0,3),(2,3),(1,3)):
    P,Q=paint_on&(C==i),paint_on&(C==j)
    if (i,j)==(1,3): P=P&(Y>950)&((X<620)|(X>1150)); 
    e=np.zeros((H,W),bool)
    for ax in(0,1):
        for A1,B1 in((P,Q),(Q,P)):
            t=A1&np.roll(B1,1,ax)&(abs(z-np.roll(z,1,ax))<.03); e|=t
    B|=e
B&=~islands(B,260); rad=4; f=np.zeros((H,W),bool)
for dy in range(-rad,rad+1):
    for dx in range(-rad,rad+1):
        if dy*dy+dx*dx<=rad*rad+1: f|=np.roll(np.roll(B,dy,0),dx,1)
o[f&paint_on]=INK
np.save(D+'painted.npy',o); np.save(D+'mask.npy',paint_on); np.save(D+'cls.npy',C); writepng(D+'painted.png',o)
