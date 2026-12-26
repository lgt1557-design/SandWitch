# 마녀 동작 여섯 가지: 시간(초) → 자세와 표정. 각도는 도
from act import *
FPS=24; TAU=2*math.pi; sin=lambda x:math.sin(TAU*x)
mir=lambda h:((-h[0][0]+.004,)+tuple(h[0][1:]),(-h[1][0],)+tuple(h[1][1:]),(-h[2][0],)+tuple(h[2][1:]),(-h[3][0],)+tuple(h[3][1:]),h[4])
def at(h,t,off=(0,0,0)): return (tuple(a+b for a,b in zip(h[0],off)),*h[1:4],t)
def both(h,t=1,off=(0,0,0)): return {'L':at(h,t,off),'R':mir(at(h,t,off))}
def env(t,L,a=.35,b=.35): return sm(t/a)*sm((L-t)/b)
breath=lambda t,T=3.0:.0034*(.5-.5*math.cos(TAU*t/T))
# 1 기다리기 (되풀이 6초): 숨쉬기, 깜빡임, 한 번 갸웃
IDLE=6.0
def idle(t):
    r,y=key(t,(0,0,0),(2.1,0,0),(2.6,9,5),(3.9,9,5),(4.5,0,0),(IDLE,0,0)); b=breath(t); bl=any(c<=t<c+.12 for c in (1.1,2.35,4.45,4.65))
    return dict(lift=b,body=(-b*230,0,0),head=(b*230,r,y)),'blink' if bl else 'normal'
# 2 먹기: 앙 → 오물오물 → 꿀꺽. HIT에 샌드위치가 입에 닿는다
HIT,EAT=.40,2.1
def eat(t):
    bp,hp=key(t,(0,0,0),(.24,4,-9),(HIT,6,-7),(HIT+.12,-1.5,5),(HIT+.30,0,1),(1.42,0,1),(1.56,-2,-7),(1.72,1.5,6),(EAT,0,0))
    c=1 if HIT+.15<t<1.42 else 0; w=sin((t-HIT)*3.0)
    f='normal' if t<.10 else 'bite' if t<HIT+.05 else ('chew1' if w>0 else 'chew2') if t<1.44 else 'blink' if t<1.80 else 'normal'
    return dict(body=(bp,0,0),head=(hp+c*2.2*abs(sin((t-HIT)*3.0)),c*3*w,0),lift=c*.0015*abs(w)),f
def SAND(t):
    if t>=HIT: return None
    u=min(t/HIT,1); return (.17-.165*u,-.20+.03*u,.60+.165*u+.05*4*u*(1-u),1-.45*sm((u-.6)/.4),-.5*(1-u))
# 3 재촉하기 (1.6초 되풀이): 몸을 내밀고 손끝으로 톡톡톡
TAP=((.082,-.190,.588),(-.45,-1,.05),(0,.05,-1),(1,.2,-.2),1); URGE=1.6
def urge_loop(t,e=1):
    t%=URGE; k=0
    for c in (.10,.32,.54): k=max(k,1-abs(t-c)/.11)
    k=max(k,0); h=(TAP[0],(-.45,-1,.05+.75*k),(0,.05+.75*k,-1),TAP[3],e); s=sin(t/URGE)
    return dict(body=((7+1.0*s)*e,1.5*e,0),head=((-5+2*k)*e,(-5+2.5*s)*e,-4*e),hands={'L':h})
def urge(t): return urge_loop(t-.3,env(t,4.0)),'hungry'
# 4 만족하기 (2.4초 되풀이): 두 볼을 감싸고 살랑살랑
CHEEK=((.056,-.118,.706),(.16,.24,1),(-1,.35,.1),(1,-.6,-1),1); SWAY=2.4
def sway_loop(t,e=1):
    s=sin(t/SWAY); c=.5-.5*math.cos(2*TAU*t/SWAY); dx=s*math.sin(math.radians(5))*.12
    return dict(body=(0,-5*s*e,0),head=(-2*e,-6*s*e,0),lift=.002*c*e,hands=both(CHEEK,e),plant=e<.01,follow=True)
def content(t): e=env(t,4.8,.4,.4); return sway_loop(t-.4,e),'happy'
# 6 질색하기: 흠칫 → 고개를 홱 돌리고 손으로 밀어내기 → 도리도리
PUSH=((.060,-.215,.622),(-.12,-.25,1),(0,-1,-.2),(1,0,-1),1); YUCK=1.9
def yuck(t):
    y,p,r,bp=key(t,(0,0,0,0,0),(.12,-6,-6,0,-3),(.32,30,4,-6,-4),(1.35,28,5,-6,-3),(YUCK,0,0,0,0)); e=sm((t-.12)/.2)*sm((1.6-t)/.25); q=sin((t-.4)*2.6)*sm((t-.4)/.1)*sm((1.25-t)/.2)
    return dict(body=(bp,-2*e,0),head=(p,r,y+5*q),hands={'L':at(PUSH,e,(0,-.022*abs(q),0))}),'yuck' if t<1.6 else 'normal'
# 7 클리어: 두 주먹을 불끈 쥐고 들썩들썩
FIST=((.108,-.135,.742),(.10,-.12,1),(-.9,-.35,0),(1,.1,-1),1); CLEAR=.7
def clear_loop(t,e=1):
    s=abs(math.sin(math.pi*t/CLEAR*1.0)); r=math.sin(TAU*t/(CLEAR*2))
    return dict(move=(0,0,.013*s*e),body=(-3*e,3*r*e,0),head=(-6*e,5*r*e,0),hands=both(FIST,e,(0,0,.030*s)),curl={'L':95*e,'R':95*e},plant=e<.01)
def clear(t): return clear_loop(max(t-.3,0),env(t,3.4,.3,.35)),'joy'
CLIPS={'idle':(IDLE,idle),'eat':(EAT+.3,lambda t:eat(min(t,EAT))),'urge':(4.0,urge),'content':(4.8,content),'yuck':(YUCK+.2,lambda t:yuck(min(t,YUCK))),'clear':(3.4,clear)}
# 8 눈높이 맞추기 (3.2초 되풀이): 조리대 위의 토끼와 거북이 쪽으로 몸을 숙이고, 둘을 번갈아 본다. 둘은 마녀의 왼쪽(+x)에 있다
GAZE=3.2
def gaze_loop(t):
    t%=GAZE; w=key(t,(0,0),(1.3,0),(1.7,1),(2.8,1),(GAZE,0))[0]; b=breath(t,GAZE)
    return dict(lift=b,body=(17,-5,13),head=(9+2*w,-5+8*w,14+15*w))
# 9 속삭이기 (1.6초 되풀이): 더 숙이고, 이쪽(화면)에 가까운 오른손을 입가에 세우고 소곤소곤
HUSH=((-.046,-.138,.694),(.15,.05,1),(.9,.25,-.2),(-1,-.5,-1),1); WHISPER=1.6
def whisper_loop(t):
    s=abs(math.sin(math.pi*t/WHISPER*3)); r=sin(t/WHISPER)
    return dict(body=(23,-7,17),head=(8+2.2*s,-7+1.5*r,20+2*r),hands={'R':HUSH},follow=True)
# 게임에 넣는 동작. 되풀이하는 동작은 처음과 끝이 같다. 먹는 동작과 질색하기는 meal.py의 MEAL
GAME={'Idle':(IDLE,lambda t:idle(min(t,IDLE-1e-6))[0]),
      'Urge':(URGE,lambda t:urge_loop(t)), 'Content':(SWAY,lambda t:sway_loop(t)), 'Clear':(CLEAR*2,lambda t:clear_loop(t)),
      'Gaze':(GAZE,gaze_loop), 'Whisper':(WHISPER,whisper_loop)}
