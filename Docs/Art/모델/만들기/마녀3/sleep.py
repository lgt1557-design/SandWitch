# 졸고 자는 동작의 자세. 미리보기(sleep_view.py)와 게임용 내보내기가 같이 쓴다. 각도는 도, 시간은 초
import math
from mathutils import Matrix,Vector,Euler
IN,LOOP,WAKE=1.4,3.2,1.1            # 잠들기, 자기(되풀이), 깨기
POP=.10                             # 깨기 시작하고 방울이 터지는 때
sm=lambda t:(lambda t:t*t*(3-2*t))(min(max(t,0),1))
def key(t,*ks):                     # (시간, 값...) 사이를 부드럽게
    if t<=ks[0][0]: return ks[0][1:]
    for a,b in zip(ks,ks[1:]):
        if t<=b[0]: s=sm((t-a[0])/(b[0]-a[0])); return tuple(x+(y-x)*s for x,y in zip(a[1:],b[1:]))
    return ks[-1][1:]
# 값: 고개 숙이기, 고개 기울이기(화면 왼쪽), 몸 숙이기, 몸 기울이기, 방울 크기
S0=(3.5,13,1.5,-2.0,.55); S1=(8.5,16.5,3.0,-2.6,1.0)
def pose_in(t): return key(t,(0,0,0,0,0,0),(.40,7,3,1.5,0,0),(.62,1,1,0,0,0),(1.10,8,14,2.5,-2.2,0),(IN,*S0))    # 꾸벅, 흠칫, 푹
def pose_loop(t): return key(t%LOOP,(0,*S0),(1.9,*S1),(2.2,*S1),(LOOP,*S0))
def pose_wake(t,a=S1): b=a[4]; return key(t,(0,*a),(POP,a[0]+1.5,a[1]+1,a[2],a[3],b*1.18),(POP+.001,a[0]+1.5,a[1]+1,a[2],a[3],0),(.30,-6,-3,-2,.6,0),(.48,1.5,1,.5,0,0),(.75,0,0,0,0,0),(WAKE,0,0,0,0,0))
P='mixamorig:'
class Rig:
    def __init__(s,arm):
        s.arm=arm; s.b0={}; s.pre={}
        for b in arm.pose.bones:
            b.rotation_mode='QUATERNION'; s.b0[b.name]=b.matrix_basis.copy()
            if b.parent: s.pre[b.name]=b.parent.matrix@b.parent.bone.matrix_local.inverted()@b.bone.matrix_local
        s.h={b.name:b.head.copy() for b in arm.pose.bones}
    def turn(s,n,pitch,roll):       # 앞으로 숙이기(+), 화면 왼쪽으로 기울이기(+)
        n=P+n; h=s.h[n]; R=Matrix.Translation(h)@Matrix.Rotation(math.radians(-roll),4,'Y')@Matrix.Rotation(math.radians(pitch),4,'X')@Matrix.Translation(-h); s.arm.pose.bones[n].matrix_basis=s.pre[n].inverted()@R@s.pre[n]@s.b0[n]
    def set(s,v):
        p,r,bp,br,_=v; s.turn('Spine1',bp,br); s.turn('Neck',p*.35,r*.4); s.turn('Head',p*.65,r*.6)
        for a in ('LeftArm','RightArm'): s.turn(a,-bp,-br)     # 손은 조리대에 그대로
