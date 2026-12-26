# 마녀가 샌드위치를 잡고 한 입씩 베어 먹기: 시간(초) → 자세, 표정, 샌드위치 자리. 각도는 도
from acts import *
from mathutils import Matrix,Vector
SIZE=.85/2.75                 # 게임에서 날아올 때 크기 (마녀 1배 기준)
LEN=.62*SIZE                  # 샌드위치 길이
MOUTH=Vector((.010,-.200,.758))
TILT=(48,44)                                   # 아래 끝을 앞으로 내미는 각도: 통째일 때, 다 먹어 갈 때. 클수록 눕고 빵 윗면이 위를 본다
VIEW=Vector((.149,-.977,.151)).normalized()    # 카메라 쪽
REACH,CATCH,LIFT,BITE,GULP=.0,.45,.30,.45,.35   # 내밀기 시작, 닿음, 입으로 올리기, 한 입, 삼키기
GRAB=Vector((.055,-.235,.655))                 # 받는 자리 (가운데)
def turn(axis,up=Vector((0,-.35,1))):          # 샌드위치의 길이·앞·위 방향
    x=axis.normalized(); y=(-(up.cross(x))).normalized(); y=y if y.y>0 else -y; z=x.cross(y).normalized(); z,y=(z,y) if z.z>0 else (-z,-y); return Matrix((x,y,z)).transposed()
def upright(cut):                               # 세로로 든 방향: 한쪽 끝이 입, 빵 윗면이 위(화면 쪽)
    a=math.radians(TILT[0]+(TILT[1]-TILT[0])*min(cut/2,1)); x=Vector((.151*math.sin(a),-.989*math.sin(a),-math.cos(a))); c=(VIEW-x*VIEW.dot(x)).normalized(); return Matrix((x,c.cross(x),c)).transposed()
def hold(mid,ax,rest):                          # 두 손목: 양옆에서 감싸 쥔다. 아래쪽 절반을 잡는다
    g=mid+ax*rest*.12
    return (tuple(g+Vector((.050,.022,-.030))),(-.42,-.55,.72),(-.85,-.25,-.30),(1,.1,-.7),1),(tuple(g+Vector((-.050,.022,-.022))),(.42,-.55,.72),(.85,-.25,-.30),(-1,.1,-.7),1)
def blend(a,b,k): return tuple(tuple(x+(y-x)*k for x,y in zip(p,q)) if isinstance(p,tuple) else p for p,q in zip(a,b))
def grips(mid,ax,rest):                         # 두 손목: 바깥 끝 가까이와 안쪽을 아래에서 받친다
    d=max(rest*.30,.022); o=mid+ax*d; i=mid-ax*d*.9
    L=(tuple(o+Vector((.030,.020,-.052))),(-.45,-.25,.85),(-.62,-.10,-.15),(1,-.1,-.8),1)
    Rr=(tuple(i+Vector((-.030,.012,-.056))),(.45,-.25,.85),(.62,-.10,-.15),(-1,-.1,-.8),1)
    return L,Rr
def meal(t,stars,end):                          # end: 'empty' 빈손, 'toss' 던지기, 'drop' 질색하며 떨어뜨리기, 'quiet' 조용히 떨어뜨리기
    up=CATCH+LIFT+(.25 if stars==0 else 0); done=up+stars*BITE; cut=0; bp=hp=ro=0; f='normal'; s=None; pull=.022
    if .12<t<CATCH: f='bite'
    n=(t-up)/BITE; i=int(n) if n>=0 else -1; u=(n-i)*BITE if n>=0 else 0
    if stars and 0<=n<stars:
        cut=i+(1 if u>=.15 else 0); f='bite' if u<.15 else ('chew1' if sin(u*4.4)>0 else 'chew2')
        hp,bp,pull=key(u,(0,0,0,.022),(.08,-6,-2,.026),(.15,7,3,-.026),(.25,-2,-1,.028),(BITE,0,0,.022))
    elif n>=0: cut=stars
    rest=LEN*(1-cut/4); k=sm((t-CATCH)/LIFT)
    flat=turn(Vector((1,-.12,-.05))); cs=sm((u-.15)/.2)+i if stars and 0<=n<stars else cut; Up=upright(cs); AXIS=Up.col[0]; mid0=GRAB; mid1=MOUTH+AXIS*(rest/2+.012+pull); mid=mid0.lerp(mid1,k); ax=flat.to_quaternion().slerp(Up.to_quaternion(),k).to_matrix()
    if stars==0 and t>=CATCH: mid1=mid1+Vector((0,-.02,-.005)); mid=mid0.lerp(mid1,k); hp=key(t,(CATCH,0),(up-.1,6),(up+.1,-4))[0]; f='yuck' if end=='drop' and t>=up-.12 else 'normal'
    e=sm((t-REACH)/.28); g0,g1=grips(mid,flat.col[0],rest),hold(mid,AXIS,rest); L,Rr=(blend(a,b,k) for a,b in zip(g0,g1)); q=t-done
    rel=0
    if stars==4 and q>0: f='chew1' if q<.05 else 'blink' if q<GULP else 'normal'; e*=1-sm(q/.4); hp=key(q,(0,0),(.12,-6),(.26,5),(GULP+.1,0))[0]
    fly=None
    if stars<4 and q>0:
        if end=='toss':
            hp,bp,out,rel=key(q,(0,0,0,0,0),(.16,2,-3,-.02,0),(.30,1,6,.10,0),(.50,0,0,.02,1),(.7,0,0,0,1)); v=Vector((.55,-.65,.10))*out
            L=at(L,1,v); Rr=at(Rr,1,v); mid=mid+v; f='chew1' if q<.12 else 'normal'
            if q>.30: fly=q-.30; e*=1-sm((q-.32)/.3)
        else:
            y,p2,hp0,rel=key(q,(0,0,0,0,0),(.14,-5,-4,2,0),(.34,28,4,-5,1),(1.15,26,5,-5,1),(1.6,0,0,0,1)); z=end=='drop'; hp=hp0*z; ro=(y+4*sin((q-.4)*2.6)*sm((q-.4)/.1)*sm((1.1-q)/.2))*z
            v=Vector((.07,-.04,-.01))*sm(q/.3); L=at(L,1,v); Rr=at(Rr,1,v); mid=mid+v; f='yuck' if q<1.4 and z else 'normal'
            if q>.22: fly=q-.22; e*=1-sm((q-.45)/.35)
    if t<CATCH:
        w=t/CATCH; p=Vector((.42,-.30,.62)).lerp(GRAB,w)+Vector((0,0,.14*4*w*(1-w))); s=(p,flat,0)
    elif not (stars==4 and q>-.30+.0 and cut==4): s=(mid,ax,cut)
    if fly is not None:
        if end=='toss': s=[(mid+Vector((sg*.22+.95,-.35,.62+sg*.10))*fly+Vector((0,0,-1.6))*fly*fly,(Matrix.Rotation(sg*fly*5,3,'Y')@ax),cut,sg) for sg in (-1,1)]
        else: s=(mid+Vector((.10,-.42,.10))*fly+Vector((0,0,-1.5))*fly*fly,Matrix.Rotation(fly*3.5,3,'Y')@ax,cut)
        if fly>.75: s=None
    c=dict(L=14+30*(1-rel),R=14+30*(1-rel)); c={a:b*e for a,b in c.items()}
    return dict(body=(bp+2*e,0,0),head=(hp,3*e if stars else 0,ro-4*e*k),hands={'L':at(L,e),'R':at(Rr,e)},curl=c),f,s
SHOW={'four':(CATCH+LIFT+4*BITE+1.0,lambda t:meal(t,4,'empty')),'two':(CATCH+LIFT+2*BITE+1.3,lambda t:meal(t,2,'toss')),'zero':(CATCH+LIFT+.25+1.9,lambda t:meal(t,0,'drop'))}
# 게임에 넣는 동작: 내밀기(Reach)는 날아오는 동안, 나머지는 손에 닿은 때부터 끝까지 한 번에. 숫자는 베어 무는 횟수(별 개수). 시간은 WitchMeal.cs의 값과 맞춘다
def foot(t,stars,end):                          # 샌드위치 바닥 가운데의 자리와 방향 (게임의 모형은 바닥 가운데가 기준이다). 놓은 뒤에는 놓은 자리. 한 입마다 입 쪽으로 당기는 몫(길이의 1/4)은 게임(WitchMeal)이 베는 순간에 뺀다
    up=CATCH+LIFT+(.25 if stars==0 else 0); done=up+stars*BITE; last=done+({'toss':.29,'drop':.21,'quiet':.21,'empty':-.31}[end])
    p,R,cut=meal(min(max(t,CATCH),last),stars,end)[2][:3]; return Matrix.Translation(p+R.col[0]*(LEN/2*cut/4)-R.col[2]*.085*SIZE)@R.to_4x4()
TAIL=dict(empty=.80,toss=.90,drop=1.65,quiet=.90)
MEAL={'Reach':(CATCH,lambda t:meal(min(t,CATCH-1e-4),2,'toss')[0],lambda t:foot(CATCH,2,'toss'))}
for _n,_e,_ks in (('Meal','empty',(4,)),('Toss','toss',range(4)),('Drop','drop',range(4)),('Quiet','quiet',range(4))):
    for _k in _ks: MEAL[f'{_n}{_k}']=(LIFT+(.25 if _k==0 else 0)+_k*BITE+TAIL[_e],lambda t,k=_k,e=_e:meal(CATCH+t,k,e)[0],lambda t,k=_k,e=_e:foot(CATCH+t,k,e))
