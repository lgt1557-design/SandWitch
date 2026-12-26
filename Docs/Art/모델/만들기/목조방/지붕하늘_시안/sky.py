import sys; K=sys.argv[sys.argv.index('--')+1]; sys.argv[-1]='sky'
exec(open('base.py',encoding='utf8').read())
import os,random; O=os.getcwd().replace('\\','/')+'/'; S=(960,540); rnd=random.Random(31); R=rnd.uniform
hx=lambda h: np.array([int(h[i:i+2],16)/255 for i in (0,2,4)])
X0,X1,Z0,Z1,D=-28,24,0.0,12.0,26.0; PX=80; w,h=int((X1-X0)*PX),int((Z1-Z0)*PX)
xx,zz=np.meshgrid(X0+(np.arange(w)+.5)/PX,Z0+(np.arange(h)+.5)/PX)
INKC=hx('1C130E')
def cloud(a,cx,cz,s,body,shade,ink):
    """구름: 동그란 덩어리 여럿 + 평평한 아래 + 굵기가 변하는 펜 선 + 그늘 한 단"""
    n=rnd.randint(4,6); B=[(cx+s*(i-(n-1)/2)*.62+R(-.1,.1)*s, cz+s*R(.0,.16), s*(.42+.4*math.sin(math.pi*(i+.7)/(n+.4)))*R(.9,1.1)) for i in range(n)]
    f=np.full(a.shape[:2],1e9)
    for x,z,r in B: f=np.minimum(f,np.hypot(xx-x,(zz-z)/.86)-r)
    f=np.maximum(f,(cz-.1*s)-zz+.05*s*np.sin(xx/s*2.3+cx)); inside=f<0
    lw=.035+.05*(.5+.5*np.sin(xx*1.7/s+cx*3+zz))            # 선 굵기 (m의 절반)
    a[f<lw*.55]=ink; a[inside]=body
    g=np.full(a.shape[:2],1e9)
    for x,z,r in B: g=np.minimum(g,np.hypot(xx-x+.12*s,(zz-z-.24*s)/.86)-r)
    a[inside&(g>0)]=shade
    for x,z,r in B[1:-1]:                                     # 안쪽의 짧은 펜 선
        t=np.arctan2(zz-z,xx-x); d=np.abs(np.hypot(xx-x,(zz-z)/.86)-r*.72); m=(t>1.9)&(t<2.9); a[inside&m&(d<.035*np.sin(np.pi*np.clip((t-1.9),0,1))**.7)]=ink
a=np.tile(hx('0D2926')*1.0,(h,w,1)); a[:]=(.05,.16,.15); sky=zz>2.75
if K=='B':
    a[sky]=hx('9CD3E6'); a[sky&(zz>6.9+.25*np.sin(xx*.5))]=hx('86C5DF')
    for c in [(-16,5.3,1.5),(-9.8,6.35,1.0),(-4.6,5.5,1.0),(3.4,5.9,1.15),(7.2,5.0,1.2),(12.5,6.3,1.3)]: cloud(a,*c,hx('F7F3E6'),hx('CFE0E2'),INKC)
if K=='C':
    q=np.hypot(xx-9,(zz-10)*1.15)
    for r,c in ((99,'D9B774'),(17,'E6C680'),(12.5,'F0D592'),(8,'F8E5AC')): a[sky&(q<r+.18*np.sin(np.arctan2(zz-10,xx-9)*23))]=hx(c)
    for c in [(-15,5.4,1.3),(-9.3,6.2,1.0),(4.2,5.7,1.2)]: cloud(a,*c,hx('FBEFC8'),hx('E3C687'),hx('7A4A2C'))
img=bpy.data.images.new('sky',w,h); p=np.ones((h,w,4),np.float32); p[...,:3]=a; img.pixels.foreach_set(p.ravel()); img.filepath_raw=O+f'sky_{K}.png'; img.file_format='PNG'; img.save()
m=toon('sky',O+f'sky_{K}.png',edge=-2,shadow=0)
for n in m.node_tree.nodes:
    if n.type=='TEX_IMAGE': n.extension='EXTEND'
P0=[(X0,D,Z0),(X1,D,Z0),(X1,D,Z1),(X0,D,Z1)]; T=[0,1,2,0,2,3]; UV=[(0,0),(1,0),(1,1),(0,1)]
soup('SkyBoard',[P0[i] for i in T],[(0,-1,0)]*6,[UV[i] for i in T],m,False)
G={}
def leaf(part,row,x,y,z,s,sz=None):
    v,n,uv,_=src[part]; t=R(0,6.28); c,q=math.cos(t),math.sin(t); M=np.array([[c,-q,0],[q,c,0],[0,0,1]]); k=np.array([s,s,sz or s])
    nn=(n/k)@M.T; nn/=np.linalg.norm(nn,axis=1)[:,None]; G.setdefault(row,[]).append(((v*k)@M.T+np.array([x,y,z]),nn,uv))
# 모든 안에 공통: 잘린 줄기 꼭대기를 덮는 잎 (게임 화면에서는 화면 위쪽 밖이라 안 보인다)
def crowns(row,y,z0,z1,gap,s0,s1,part):
    x=-y*.75-3
    while x<y*.65+2:
        leaf(part,row,x,y+R(-.5,.5),R(z0,z1),R(s0,s1)); x+=gap*R(.7,1.3)
if K=='A':      # 잎 지붕: 뒤로 갈수록 어두운 잎이 겹겹이. 하늘 구멍 몇 개만
    crowns(0,12.2,3.4,3.9,1.5,1.1,1.6,'Env_Leaves_A'); crowns(1,14.2,3.3,4.1,.8,1.3,1.8,'Env_Leaves_B')
    for z in (3.6,4.6): crowns(2,16.4,z,z+.6,.8,1.5,2.1,'Env_Leaves_Far')
    for z in (3.4,4.6,5.8): crowns(3,19,z,z+.7,1.0,1.6,2.3,'Env_Leaves_Far')
    for z in (3.4,4.8,6.2,7.4): crowns(4,22.5,z,z+.8,1.1,1.8,2.6,'Env_Leaves_Far')
for row,x,y,top in TRUNKS:   # 줄기마다 꼭대기에 잎 뭉치를 씌운다
    small=K!='A'; sz={0:1.05,1:.9}.get(row,.95 if small else 1.4)*R(.92,1.12)
    leaf('Env_Leaves_A' if row==0 else 'Env_Leaves_B' if row==1 else 'Env_Leaves_Far',row,x,y,top-(.12 if row<2 else .05),sz,sz*(1.0 if row<2 else 1.0))
for row,L in G.items():
    soup(f'Crown{row}',*(np.concatenate([x[j] for x in L]) for j in range(3)),bpy.data.materials[f'M_Forest_Leaf{row}'],False,{0:1.3,1:.9}.get(row,0),(.09,.24,.12))
for n,v in(('close',CLOSE),('mid',between(.5)),('game',GAME)): shoot(O+f'sky_{K}_{n}.png',v,room=False,size=S)
