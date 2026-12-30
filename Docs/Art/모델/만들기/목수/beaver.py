# 비버 목수(확정한 방향 A 꼼꼼한 장인, 2026-12-30 사용자). 이웃 넷(../이웃/model.py)의 몸, 뼈대, 옷 만드는 도구를 그대로 가져다 쓴다
# blender -b --factory-startup -P beaver.py -- Beaver 결과.blend 표정시트.png 질감폴더    (표정시트는 beaver_faces.html을 2048x512로 찍은 그림)
import os, sys; ME_ = os.path.dirname(os.path.abspath(__file__)); NB_ = os.path.join(ME_, '..', '이웃', 'model.py'); T_ = open(NB_, encoding='utf-8').read(); __file__ = NB_
# 색 8칸: 0 털, 1 진한 털(꼬리, 발, 코), 2 셔츠, 3 멜빵바지, 4 나무(자, 연필 끝), 5 밝은 털, 6 연필, 7 연필 지우개
COLORS = "Beaver_A=('9A663F','5E3E2A','EFE4CC','B9493A','E6C98F','D9AE7F','FFCB45','E88A7A'),\n Bruno_A="
HEAD_ = T_[:T_.index("neck(S0)\nif kind=='Bruno'")].replace('Bruno_A=', COLORS, 1).replace("Marta='A')[kind]", "Marta='A',Beaver='A')[kind]"); TAIL_ = T_[T_.index('if final: parts[:]='):].replace("['Bruno','Lily','Pip','Marta'].index(kind)", '0')
exec(compile(HEAD_, '이웃_앞', 'exec'))
FUR, DK, SH, DG, WD, LT, PC, ER = range(8); neck(FUR)
for v in src.data.vertices:      # 배가 나온 통통한 몸
    if v.co.z < .33 and abs(v.co.x) > .15: v.co.x = math.copysign(.15+(abs(v.co.x)-.15)*.35, v.co.x)
    k = min(1, abs(v.co.x)/.10); v.co.x += math.copysign(.018*k, v.co.x) if abs(v.co.x) > 1e-4 else 0; v.co.y = -.05+(v.co.y+.05)*(1+.14*max(0, 1-abs(v.co.z-.26)/.18)*(abs(v.co.x) < .17))
arm = .215; skin = from_body(FUR, 0, x0=arm-.012); drop(skin, lambda a, z: z < .10); from_body(DK, .015, z1=.070, soft=6); from_body(FUR, .004, z0=.05, z1=.12)
top = from_body(SH, .013, z0=.252, z1=.468, x1=arm, soft=2); low = from_body(DG, .021, z0=.080, z1=.272, soft=3); T = tree([top, low]); collar(T, SH)
from_body(SH, .021, z0=.30, x0=arm-.026, x1=arm+.008, soft=1)      # 걷은 소매
from_body(DG, .028, z0=.076, z1=.104, soft=2)      # 접은 바짓단
patch(T, rect(-40, 40, .245, .392, 11, 9), DG, .014); patch(T, rect(-19, 19, .288, .352, 6, 5), DG, .026, .010)      # 가슴판과 주머니
for s in (1, -1):
    patch(T, [[(s*(28+9*k+q), .385+.076*k) for q in (-6, 0, 6)] for k in [i/6 for i in range(7)]], DG, .016, .009); patch(T, [[(180+s*(40-26*k+q), .455-.20*k) for q in (-6, 0, 6)] for k in [i/8 for i in range(9)]], DG, .012, .009)
    dot(T, s*29, .378, .019, PC)
# 머리: 볼이 통통하고 귀는 작고 둥글다
for d in (1, -1):
    ell((d*.58, -.12, -.44), (.47, .56, .44), FUR); ell((d*.80, .02, .64), (.21, .13, .21), FUR, seg=16, ring=10); ell((d*.81, -.08, .65), (.12, .07, .12), LT, seg=14, ring=8)
ell((0, -1.05, -.25), (.20, .13, .13), DK, seg=16, ring=10)
for x, e, h in ((-.10, -.26, 1.20), (.04, .06, 1.30), (.16, .34, 1.18)): lock([(x, -.12, .90, .10), (x+(e-x)*.4, -.16, 1.06, .08), (e, -.10, h, .004)], FUR, 10)      # 정수리의 털 뭉치
# 귀 뒤의 큰 연필(손님의 왼쪽): 지우개, 쇠테, 몸, 깎은 나무, 심
a, b = hp((1.06, .62, .30)), hp((1.10, -1.02, .44)); L = lambda t: tuple(a.lerp(b, t)); R = .025
for t0, t1, r0, r1, c in ((-.06, .06, R, R, ER), (.05, .10, R*1.08, R*1.08, WD), (.10, .84, R, R, PC), (.84, .97, R, R*.42, WD), (.965, 1.03, R*.44, .001, DK)): tube([(*L(t0), r0), (*L(t1), r1)], c, 'Head', N=6 if c == PC else 10, M=3)
# 납작한 꼬리: 손님의 오른쪽 뒤로 비스듬히 올라가 앞과 위에서 다 보인다. 줄은 엇갈린 넷만
def tail():
    o = Vector((-.05, .06, .185)); d = Vector((-.74, .36, .50)).normalized(); n = Vector((.10, -.62, .78)); n = (n-d*n.dot(d)).normalized(); u = d.cross(n); ln = .44; W = [(0, .034), (.14, .040), (.30, .068), (.48, .100), (.66, .114), (.80, .108), (.90, .082), (.965, .046), (1, .004)]
    C = lambda t: o+d*ln*t+n*.05*t*t; wide = lambda t: next(w0+(w1-w0)*(t-t0)/(t1-t0) for (t0, w0), (t1, w1) in zip(W, W[1:]) if t <= t1+1e-6)
    grid([[C(t)+u*w*math.cos(2*math.pi*i/24)+n*min(w*.8, .020)*math.sin(2*math.pi*i/24) for i in range(24)] for t, w in W], DK, 'Hips', cap0=True, cap1=True)
    for p, q in (((.36, -.45), (.74, .80)), ((.56, -.80), (.90, .35)), ((.36, .45), (.74, -.80)), ((.56, .80), (.90, -.35))):
        for s in (1, -1): tube([(*(C(t)+u*wide(t)*v+n*s*(.020*math.sqrt(max(0, 1-v*v))+.0005)), .0045) for t, v in [(p[0]+(q[0]-p[0])*k/6, p[1]+(q[1]-p[1])*k/6) for k in range(7)]], FUR, 'Hips', N=6, M=10)
tail()
@prop
def ruler():      # 오른손의 접는 나무 자. 손에 쥐면 앞으로 뻗는다
    c = Vector((-.300, -.060, .420)); P = [c+Vector((0, y, z)) for y, z in ((.045, .010), (-.115, .050), (-.075, .185), (-.215, .225))]
    for i, (p, q) in enumerate(zip(P, P[1:])): m = (p+q)/2; e = q-p; block(m+Vector((.007*(i % 2), 0, 0)), (.014, e.length+.024, .034), WD, 'RightHand', (math.degrees(math.atan2(-e.z, -e.y)), 0, 0), .004)
    for p in P[1:3]: ball(p, (.015, .013, .013), DK, 'RightHand', seg=10, ring=6)
ruler(); exec(compile(TAIL_, '이웃_뒤', 'exec'))
