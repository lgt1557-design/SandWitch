# 새 재료 다섯(새우, 게살, 훈제연어, 버섯, 루꼴라)의 썰기 전 덩어리 후보. 재료마다 A와 B. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/UI/만들기/새재료덩어리.py -- 결과폴더 할일
# 할일: 후보 | 줄기 | 나란히 | 주방:Shrimp_A:Mushroom_A (고기 쪽:야채 쪽) | 크기 (삼각형 수와 크기만 적는다) | 시안 (찍은 그림을 모아 Docs/UI/새재료덩어리_시안.html을 쓴다)
# 주방은 KITCHEN의 여섯 쌍을 결과폴더/주방1 ~ 주방6에 하나씩 찍는다. 할일 하나는 1분 안에 끝나고, 셋까지 함께 돌려도 된다. 시안은 맨 나중에.
# 부품, 색, 먹선, 카메라는 이미 게임에 있는 덩어리 21개(Docs/Art/모델/만들기/손질/props.py와 props_view.py)의 것을 그대로 쓴다.
# 칼이 닿는 면이 x=0이고 +x로 뻗는다. 길이 0.42 안, 두께는 고기 0.2, 야채 0.16. 게임은 길이만 줄인다.
import sys, os, math, random
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')); PREP = os.path.join(ROOT, 'Docs/Art/모델/만들기/손질')
sys.path[:0] = [PREP, os.path.join(PREP, '../마을')]; sys.dont_write_bytecode = True
import props as pr
from props import xt, on, cut, half, ropes, ic, INK, FAT, ROPE, LEAF, LEAF2, TAU
from mathutils import Matrix, Vector
SHR, SHR2, TAIL, CRAB, CRAB2, CRABW, SAL, SAL2, SKIN, BELLY, CAP, CAP2, STEM, GILL, ARU, ARU2, VEIN = map(ic, ('FFC3A0', 'F0713F', 'E2371F', 'E8412B', 'B52A1C', 'FFF1DE', 'FF8A4F', 'FFD9B0', '5F6F78', 'D9DEDC', 'D9AE7C', 'C79A68', 'FFF3DC', 'B98E63', '4F8F2E', '74B13C', 'CFE3A0'))

def tube(b, P, q, c, k=1., n=8, up=(0, 0, 1)):      # 휜 길 P를 따라가는 둥근 몸. q는 점마다의 반지름
    P = [Vector(p) for p in P]; up = Vector(up); v = []; h = len(P)
    for i, p in enumerate(P):
        d = (P[min(i+1, h-1)]-P[max(i-1, 0)]).normalized(); s = d.cross(up).normalized(); u = s.cross(d)
        v += [p+(s*math.cos(TAU*j/n)+u*math.sin(TAU*j/n))*q[i] for j in range(n)]
    b.add(v, [(i*n+j, i*n+(j+1) % n, (i+1)*n+(j+1) % n, (i+1)*n+j) for i in range(h-1) for j in range(n)]+[tuple(range(n))[::-1], tuple((h-1)*n+j for j in range(n))], c, k)
def slab(b, P, z0, z1, c, k=1.):      # 위에서 본 테두리 P를 세운 판. z1은 숫자거나 점마다의 높이
    n = len(P); top = z1 if isinstance(z1, (list, tuple)) else [z1]*n
    b.add([(x, y, z0) for x, y in P]+[(x, y, z) for (x, y), z in zip(P, top)], [tuple(range(n))[::-1], tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], c, k)

# ---------- 새우 ----------
def prawn(b, s=1., flip=1):      # 껍질을 벗기고 꼬리만 남긴 새우 하나. 조리대의 새우와 같은 모양
    R_, T_ = .044*s, [math.radians(a) for a in (-20, 20, 60, 100, 140, 180, 215)]; P = [(R_*math.cos(t), flip*R_*math.sin(t), 0) for t in T_]; Q = [.018, .027, .029, .028, .025, .021, .016]; Q = [q*s for q in Q]
    tube(b, P, Q, SHR)
    for i in (2, 3, 4, 5): a, p = Vector(P[i]), Vector(P[i-1]); m = a.lerp(p, .5); d = (a-p)*.17; q = (Q[i]+Q[i-1])/2+.002; tube(b, [m-d, m+d], [q, q], SHR2)
    e, d = Vector(P[-1]), (Vector(P[-1])-Vector(P[-2])).normalized(); w = Vector((-d.y, d.x, 0))
    F = [e-w*.011*s, e+d*.022*s-w*.026*s, e+d*.044*s-w*.017*s, e+d*.036*s, e+d*.044*s+w*.017*s, e+d*.022*s+w*.026*s, e+w*.011*s]; slab(b, [(p.x, p.y) for p in F], -.009*s, .011*s, TAIL)
def shrimp_A(b, r):      # 새우 무더기. 줄면 겹겹이 모인다
    for x, y, z, a, s, f in ((.06, -.05, -.068, 20, 1.12, 1), (.07, .056, -.068, 150, 1.12, -1), (.185, -.056, -.068, 200, 1.12, 1), (.2, .05, -.068, -30, 1.12, 1), (.32, -.012, -.068, 80, 1.12, 1), (.125, .004, -.018, 95, 1.12, 1), (.245, .0, -.018, -70, 1.12, -1)): on(b, x, y, z, prawn, s, f, rz=a)
def shrimp_B(b, r):      # 큰 새우 하나. 앞은 잘린 속살, 뒤는 부채 꼬리
    q = lambda x: .092-.05*(x/.32)**1.6
    X = [0, .065, .125, .18, .23, .275, .31]
    for i, (x0, x1) in enumerate(zip(X, X[1:])): xt(b, [(q(x0)*.9 if i else q(0), x0), (q(x0)*1.03, x0+(x1-x0)*.55), (q(x1)*.98, x1+.004)], SHR, 1, 14)      # 마디
    for x in X[1:-1]: xt(b, [(q(x)*1.07, x-.011), (q(x)*1.04, x+.007)], SHR2, 1, 14)
    cut(b, .092, SHR, ic('FFF3E6')); xt(b, [(.016, -.011), (.016, -.004)], SHR2, 1, 8)
    for a, L, k in ((-34, .11, .92), (34, .11, .92), (0, .125, 1)): c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); slab(b, [(.295+u*c-v*s, u*s+v*c) for u, v in ((0, -.016), (L*.6, -.031), (L, -.018), (L, .018), (L*.6, .031), (0, .016))], -.014, .014 if a else .022, TAIL, k)

# ---------- 게살 ----------
def stick(b, L, q=.034):      # 게맛살 한 줄. 위는 붉고 옆과 단면은 희다. 조리대의 게살과 같은 색
    P = lambda s, d=0.: [((q*s)*math.cos(TAU*i/10), (q*s)*math.sin(TAU*i/10)) for i in range(10)]
    b.add([(x, y*1.15, z) for x in (0, L) for y, z in P(1)], [(i, (i+1) % 10, 10+(i+1) % 10, 10+i) for i in range(10)]+[tuple(range(10))[::-1], tuple(range(10, 20))], CRABW)
    A = [math.radians(a) for a in (48, 68, 90, 112, 132)]; n = 5; x0, x1 = .012, L-.012; v = [(x, 1.15*q*g*math.cos(t), q*g*math.sin(t)) for g in (.9, 1.07) for x in (x0, x1) for t in A]
    b.add(v, [(i, i+1, n+i+1, n+i) for i in range(n-1)]+[(2*n+i, 2*n+i+1, 3*n+i+1, 3*n+i) for i in range(n-1)]+[(i, i+1, 2*n+i+1, 2*n+i) for i in range(n-1)]+[(n+i, n+i+1, 3*n+i+1, 3*n+i) for i in range(n-1)]+[(0, n, 3*n, 2*n), (n-1, 2*n-1, 4*n-1, 3*n-1)], CRAB)
def crab_A(b, r):      # 게맛살을 두 층으로 쌓은 것. 흰 옆이 보여야 한 줄씩 나뉘어 보인다 (끈으로 묶으면 폭약처럼 보인다)
    for x, y, z, L in ((0, -.076, -.063, .37), (.012, 0, -.063, .4), (0, .076, -.063, .385), (.02, -.039, .0, .36), (.008, .039, .0, .4)): on(b, x, y, z, stick, L)
def crab_B(b, r):      # 커다란 집게발. 앞은 잘린 흰 속살, 뒤로 집게가 벌어진다
    o = b.m.copy(); b.m = o @ Matrix.Translation((0, 0, -.02)) @ Matrix.Diagonal((1, 1, .8, 1))
    xt(b, [(.058, 0), (.066, .03), (.06, .055)], CRAB, 1, 14); cut(b, .058, CRAB, CRABW); xt(b, [(.045, .05), (.045, .075)], CRAB2, 1, 12)
    xt(b, [(.05, .068), (.088, .11), (.1, .17), (.088, .225), (.06, .25)], CRAB, 1, 16)
    tube(b, [(.2, -.045, 0), (.27, -.075, 0), (.34, -.07, 0), (.39, -.035, 0), (.415, .0, 0)], [.05, .044, .034, .02, .006], CRAB); tube(b, [(.2, .055, 0), (.26, .088, 0), (.32, .085, 0), (.365, .05, 0)], [.036, .032, .022, .006], CRAB)
    for x, y in ((.3, -.036), (.335, -.03)): b.ball(x, y, 0, .012, CRABW)
    b.ball(.292, .054, 0, .012, CRABW); b.m = o
    for x, y in ((.13, -.03), (.165, .02), (.13, .045), (.2, -.02)): b.ball(x, y, .052, .011, CRABW, 1, .8)

# ---------- 훈제연어 ----------
def salmon_A(b, r):      # 연어 옆살 한 쪽. 껍질을 깔고 누운 도톰한 살에 흰 결
    W = [(0, .1), (.1, .102), (.2, .092), (.3, .074), (.37, .056), (.415, .036)]; H = lambda x: .048-.075*(x/.42)**2
    edge = lambda g: [(x, -w*g) for x, w in W]+[(x, w*g) for x, w in W[::-1]]
    slab(b, edge(1.03), -.1, -.082, SKIN)
    Y = (-1, -.72, -.25, .25, .72, 1); D = (.45, .9, 1, 1, .9, .45); n = 6; v = []      # 살: 옆으로 볼록하다
    for x, w in W: v += [(x, w*y, -.084+(H(x)+.084)*d) for y, d in zip(Y, D)]+[(x, w, -.084), (x, -w, -.084)]
    m = 8; h = len(W); b.add(v, [(i*m+j, i*m+(j+1) % m, (i+1)*m+(j+1) % m, (i+1)*m+j) for i in range(h-1) for j in range(m)]+[tuple(range(m))[::-1], tuple((h-1)*m+j for j in range(m))], SAL)
    def wid(x): i = max(k for k in range(h-1) if W[k][0] <= x); (a, p), (c, q) = W[i], W[i+1]; return p+(q-p)*(x-a)/(c-a)
    top = lambda px, y: -.084+(H(px)+.084)*(1 if abs(y) < .25 else 1-.1*(abs(y)-.25)/.47 if abs(y) < .72 else .9-.45*(abs(y)-.72)/.28)
    for x in (.07, .145, .22, .29):      # 흰 결: 가운데가 앞으로 나온 V자
        P = [(x+.055, -.92), (x+.035, -.72), (x, 0), (x+.035, .72), (x+.055, .92)]; k = 5; v = [(px+d, y*wid(px), top(px+d, y)+e) for e in (-.02, .003) for d in (0, .016) for px, y in P]
        b.add(v, [(2*k+i, 2*k+i+1, 3*k+i+1, 3*k+i) for i in range(k-1)]+[(i, i+1, k+i+1, k+i) for i in range(k-1)]+[(i, i+1, 2*k+i+1, 2*k+i) for i in range(k-1)]+[(k+i, k+i+1, 3*k+i+1, 3*k+i) for i in range(k-1)]+[(0, k, 3*k, 2*k), (k-1, 2*k-1, 4*k-1, 3*k-1)], SAL2)
    for g, x0, x1, c in ((.94, -.003, .002, INK), (.87, -.006, .0, ic('FFB184'))):      # 단면
        P = [(-.1, -.08), (-.1, -.03), (-.072, .036), (-.025, .048), (.025, .048), (.072, .036), (.1, -.03), (.1, -.08)]; n = 8; b.add([(x, y*g, -.018+(z+.018)*g) for x in (x0, x1) for y, z in P], [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)]+[tuple(range(n))[::-1], tuple(range(n, 2*n))], c)
    for y, h in ((-.05, .07), (0, .092), (.05, .07)): b.box(-.0065, y, -.068, .006, .009, h, SAL2, 1, 0)      # 단면의 결
def salmon_B(b, r):      # 통연어 토막. 참치와 같은 짜임, 단면이 주황색
    o = b.m.copy(); b.m = o @ Matrix.Translation((0, 0, -.015)) @ Matrix.Diagonal((1, 1, .8, 1)); xt(b, [(.1, 0), (.1, .1), (.082, .22), (.045, .32), (.034, .36)], ic('8FA3A0')); cut(b, .1, BELLY, SAL)
    xt(b, [(.056, -.0095), (.056, -.002)], SAL2, 1, 14); xt(b, [(.044, -.0115), (.044, -.003)], SAL, 1, 14); xt(b, [(.014, -.0135), (.014, -.004)], SAL2, 1, 8)
    q = lambda x: .1 if x < .1 else .1-.018*(x-.1)/.12 if x < .22 else .082-.037*(x-.22)/.1
    for x, a in ((.05, -10), (.075, 28), (.115, -32), (.14, 8), (.185, 36), (.195, -14), (.245, 14)): t = math.radians(a); b.ball(x, (q(x)-.002)*math.sin(t), (q(x)-.002)*math.cos(t), .0085, ic('4B5A60'), 1, .7)      # 등의 점
    b.m = o; P = ((.33, 0), (.42, .095), (.4, 0), (.42, -.095)); slab(b, P, -.035, -.005, ic('8FA3A0'), .82)

# ---------- 버섯 ----------
def shroom(b, s=1., c=CAP):      # 바로 선 양송이. 위에서 둥근 갓이 보인다
    b.turn(0, 0, [(.02*s, -.045*s), (.017*s, -.01*s)], STEM, 1, 8); b.turn(0, 0, [(.03*s, -.014*s), (.046*s, -.008*s), (.047*s, .006*s), (.038*s, .025*s), (.018*s, .036*s)], c, 1, 12)
def halved(b, s=1.):      # 반으로 가른 버섯. 잘린 면이 칼 쪽을 본다. 조리대의 썬 버섯과 같은 옆모습
    P = [(-.017, -.055), (.017, -.055), (.015, -.012), (.05, -.014), (.052, .004), (.038, .028), (.014, .04), (-.014, .04), (-.038, .028), (-.052, .004), (-.05, -.014), (-.015, -.012)]
    n = len(P)
    for g, x0, x1, c in ((1.06, .002, .034, CAP), (.92, -.005, .012, STEM)): b.add([(x, y*s*g, (z+.008)*s*g-.008*s) for x in (x0, x1) for y, z in P], [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)]+[tuple(range(n))[::-1], tuple(range(n, 2*n))], c)
    b.add([(x, y*s, z*s) for x in (-.008, .0) for y, z in ((-.036, -.004), (.036, -.004), (.03, .003), (-.03, .003))], [(3, 2, 1, 0), (4, 5, 6, 7)]+[(i, (i+1) % 4, 4+(i+1) % 4, 4+i) for i in range(4)], GILL)
def mushroom_A(b, r):      # 양송이 무더기. 앞의 둘은 잘려 속이 보인다
    for y in (-.054, .054): on(b, .03, y, -.012, halved, 1.05, ry=38)      # 비스듬히 누워야 위에서 속이 보인다
    for x, y, z, s, a, t in ((.125, -.05, -.03, 1.1, 0, 0), (.13, .053, -.03, 1.1, 0, 0), (.225, -.047, -.03, 1.05, 0, 0), (.235, .052, -.03, 1.1, 0, 0), (.325, .0, -.032, 1.1, 0, 0), (.185, .0, .022, 1.1, 30, -48)): on(b, x, y, z, shroom, s, rz=a, ry=t)      # 맨 위의 하나는 기울어 대가 보인다
def mushroom_B(b, r):      # 누운 큰 버섯 하나. 잘린 대가 앞, 넓은 갓이 뒤
    o = b.m.copy(); b.m = o @ Matrix.Diagonal((1, 1, .85, 1)); xt(b, [(.052, 0), (.046, .08), (.044, .2), (.05, .26)], STEM, 1, 14); xt(b, [(.053, .002), (.053, .008)], INK, 1, 14); xt(b, [(.046, -.004), (.046, 0)], ic('FFFBF0'), 1, 14)
    xt(b, [(.05, .235), (.076, .232)], GILL, 1, 16); xt(b, [(.085, .23), (.094, .25), (.092, .3), (.074, .35), (.042, .385), (.015, .395)], CAP, 1, 16); b.m = o

# ---------- 루꼴라 ----------
LOBE = [(0, .006), (.03, .008), (.052, .034), (.066, .038), (.076, .013), (.1, .036), (.118, .042), (.131, .015), (.155, .044), (.185, .046), (.21, .032), (.228, .008)]
def leaf(b, s, c, lift=.03, k=1.):      # 톱니처럼 깊게 파인 잎 하나. +x가 잎끝, 가운데가 솟고 잎끝이 처진다
    z = lambda x: lift*math.sin(math.pi*min(1, x/.228)*.85); E = LOBE; n = len(E); v = []
    for d in (0, -.013):
        v += [(x*s, w*s, (z(x)-w*.25)*s+d) for x, w in E]+[(x*s, 0, z(x)*s+d) for x, w in E]+[(x*s, -w*s, (z(x)-w*.25)*s+d) for x, w in E]
    m = 3*n; f = []
    for i in range(n-1):
        for q in (0, n): f += [(q+i, q+i+1, q+n+i+1, q+n+i), (m+q+n+i, m+q+n+i+1, m+q+i+1, m+q+i)]
        f += [(i, m+i, m+i+1, i+1), (2*n+i, 2*n+i+1, m+2*n+i+1, m+2*n+i)]
    f += [(0, n, m+n, m), (n, 2*n, m+2*n, m+n), (n-1, m+n-1, m+2*n-1, 2*n-1), (2*n-1, m+2*n-1, m+3*n-1, 3*n-1)]; b.add(v, f, c, k)
    b.add([(x*s, y*s, z(x)*s+e) for e in (-.003, .003) for x, y in ((0, -.005), (.09, -.0045), (.19, -.001), (.19, .001), (.09, .0045), (0, .005))], [(5, 4, 3, 2, 1, 0), tuple(range(6, 12))]+[(i, (i+1) % 6, 6+(i+1) % 6, 6+i) for i in range(6)], VEIN)
def arugula_A(b, r):      # 끈으로 묶은 다발. 줄기가 앞이라 칼이 줄기부터 들어간다
    for i in range(7): t = TAU*i/6; y, z = (.024*math.cos(t), .02*math.sin(t)) if i < 6 else (0, 0); b.rod((0, y*1.35, z*1.2-.03), (.14, y, z-.03), .0125, VEIN, 1, 7)
    xt_ = [(.043, .1), (.046, .108), (.046, .122), (.043, .13)]; on(b, 0, 0, -.03, lambda b: xt(b, xt_, ROPE, 1, 12))
    for a, z, s, c, l in ((-34, -.052, 1.05, ARU, .02), (34, -.052, 1.05, ARU, .02), (-14, -.04, 1.2, ARU, .03), (16, -.036, 1.2, ARU, .03), (-24, -.016, 1.0, ARU2, .045), (25, -.012, 1.0, ARU2, .045), (0, .004, 1.12, ARU2, .06)): on(b, .125, 0, z, leaf, s, c, l, rz=a)
def arugula_B(b, r):      # 수북이 쌓은 잎. 잎끝이 앞뒤로 엇갈린다
    for x, y, z, a, s, c in ((.24, -.05, -.054, 176, 1., ARU), (.24, .05, -.054, 186, 1., ARU), (.18, -.04, -.052, -12, 1., ARU), (.18, .045, -.052, 14, 1., ARU), (.2, .02, -.046, 62, .62, ARU), (.2, -.02, -.046, -62, .62, ARU), (.27, .0, -.02, 181, 1.05, ARU2), (.15, .03, -.004, 10, 1.05, ARU2), (.16, -.03, .008, -22, .95, ARU2)): on(b, x, y, z, leaf, s, c, .03, rz=a)

NEW = {'Shrimp': ('새우', 'F29973', (shrimp_A, shrimp_B)), 'Crab': ('게살', 'DB523B', (crab_A, crab_B)), 'SmokedSalmon': ('훈제연어', 'F08054', (salmon_A, salmon_B)), 'Mushroom': ('버섯', 'CCB291', (mushroom_A, mushroom_B)), 'Arugula': ('루꼴라', '5C9438', (arugula_A, arugula_B))}
for en, (ko, col, F) in NEW.items():
    for k, f in zip('AB', F):
        pr.FOODS[f'{en}_{k}'] = (f, ko, '통고기', col)
        if en in ('Shrimp', 'Crab', 'SmokedSalmon'): pr.MEATS.append(f'{en}_{k}')

ARGS = sys.argv[sys.argv.index('--')+1:]; JOB_ = ARGS[1]
if JOB_ == '크기':
    for f in pr.FOODS:
        if f[-2:] not in ('_A', '_B'): continue
        o = pr.chunk('C', f).mesh(f); o.data.calc_loop_triangles(); P = [v.co for v in o.data.vertices]; print('RESULT', f, '삼각형', len(o.data.loop_triangles), [[round(g(p[a] for p in P), 3) for a in range(3)] for g in (min, max)])
    sys.exit()
KITCHEN = (('Shrimp_A', 'Mushroom_A'), ('Crab_A', 'Arugula_A'), ('SmokedSalmon_A', 'Mushroom_B'), ('Shrimp_B', 'Arugula_B'), ('Crab_B', 'Mushroom_B'), ('SmokedSalmon_B', 'Arugula_A'))
WHY = {'Shrimp_A': ('껍질 깐 새우 무더기', '써는 조각, 통 속 그림과 같은 새우라 한눈에 이어진다. 줄어도 "새우가 줄었다"로 보인다.'), 'Shrimp_B': ('큰 새우 한 마리', '줄무늬와 부채 꼬리가 또렷하다. 다만 바닷가재처럼 크고, 접시에 쌓이는 작은 새우와 이어지지 않는다.'),
       'Crab_A': ('게맛살 더미', '썬 조각이 게맛살이라 그대로 이어진다. 길이만 줄여도 모양이 상하지 않는다.'), 'Crab_B': ('집게발', '게라는 것은 가장 빨리 보인다. 다만 집게발을 썰어 게맛살이 나오는 것이 어색하고, 많이 줄면 집게가 눌린다.'),
       'SmokedSalmon_A': ('연어 옆살 한 쪽', '주황 살과 흰 결이 다 보여 접시의 훈제연어와 같은 색이다. 참치와도 헷갈리지 않는다.'), 'SmokedSalmon_B': ('통연어 토막', '생선인 것이 또렷하다. 다만 실제 크기에서는 회색 몸이 참치와 비슷해 헷갈린다.'),
       'Mushroom_A': ('양송이 무더기', '앞의 둘이 잘려 속이 보인다. 다만 실제 크기에서는 갓이 뭉쳐 감자나 달걀처럼 보인다.'), 'Mushroom_B': ('누운 큰 버섯 하나', '흰 대와 둥근 갓의 윤곽이 실제 크기에서도 버섯으로 읽힌다. 칼이 대부터 들어가 줄어도 버섯이다.'),
       'Arugula_A': ('끈으로 묶은 다발', '줄기와 잎이 나뉘어 양상추와 바로 구별된다. 칼이 줄기부터 들어간다.'), 'Arugula_B': ('흩어 놓은 잎 더미', '잎 모양은 보이지만 윤곽이 흩어져, 줄면 풀 뭉치처럼 납작해진다.')}
BEST = ('Shrimp_A', 'Crab_A', 'SmokedSalmon_A', 'Mushroom_B', 'Arugula_A')
if JOB_ == '시안':
    import bpy, base64, numpy as np
    D = os.path.abspath(ARGS[0]); uri = lambda p: 'data:image/jpeg;base64,'+base64.b64encode(open(p, 'rb').read()).decode()
    def crop_(src, x0, y0, x1, y1, name):      # 왼쪽 위가 (0, 0)
        i = bpy.data.images.load(src); w, h = i.size; a = np.empty(w*h*4, np.float32); i.pixels.foreach_get(a); a = a.reshape(h, w, 4)[h-y1:h-y0, x0:x1]
        q = bpy.data.images.new(name, x1-x0, y1-y0); q.pixels.foreach_set(a.ravel()); q.update(); q.file_format = 'JPEG'; q.filepath_raw = f'{D}/{name}.jpg'; q.save(quality=88); return uri(q.filepath_raw)
    H = ''
    for en, (ko, _, _) in NEW.items():
        H += f'<h3>{ko}</h3><div class="g">'
        for k in 'AB':
            f = f'{en}_{k}'; n, z = next((i, p.index(f)) for i, p in enumerate(KITCHEN, 1) if f in p); near_, real = f'{D}/주방{n}/주방_추천_가까이.jpg', f'{D}/주방{n}/주방_추천_실제크기.jpg'
            a, b = ((560, 500, 800, 900), (180, 130, 380, 340)) if z == 0 else ((560, 60, 800, 345), (180, 10, 380, 175)); name, why = WHY[f]; best = f in BEST
            H += f'<figure{" class=on" if best else ""}><figcaption><b>{k}. {name}</b>{" <i>추천</i>" if best else ""}<br>{why}</figcaption><div class="p"><img src="{crop_(near_, *a, "가까이_"+f)}" alt="{ko} {k} 가까이"><img src="{crop_(real, *b, "실제_"+f)}" alt="{ko} {k} 실제 크기"></div></figure>'
        H += '</div>'
    page = f'''<!DOCTYPE html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>새 재료의 썰기 전 덩어리 고르기</title>
<style>body{{margin:0;background:#f3ede1;color:#2b211a;font:17px/1.6 "Malgun Gothic",sans-serif}}main{{max-width:1280px;margin:auto;padding:24px}}h1{{margin:0 0 4px;font-size:27px}}h2{{margin:44px 0 8px;font-size:22px}}h3{{margin:26px 0 8px;font-size:19px}}p{{margin:8px 0}}img{{display:block;max-width:100%;border-radius:8px}}.w{{width:100%}}.g{{display:grid;grid-template-columns:1fr 1fr;gap:16px}}figure{{margin:0;padding:14px;background:#fff;border:2px solid #d9ccb6;border-radius:10px}}.on{{border-color:#5e8c4a}}figcaption{{min-height:92px}}i{{font-style:normal;font-weight:700;font-size:14px;color:#fff;background:#4c7a3a;border-radius:6px;padding:2px 8px}}.p{{display:flex;gap:14px;align-items:flex-start;flex-wrap:wrap}}@media(max-width:800px){{.g{{grid-template-columns:1fr}}figcaption{{min-height:0}}}}</style>
<main><h1>새 재료의 썰기 전 덩어리 고르기</h1>
<p>재료마다 A와 B 가운데 하나를 고릅니다. 추천은 <b>{", ".join(NEW[f[:-2]][0]+" "+f[-1] for f in BEST)}</b>입니다.</p>
<p>이미 게임에 있는 덩어리 21개와 같은 크기, 색칠, 먹선으로 만들었습니다. 모두 Blender로 그린 그림이라 Unity 화면과는 조금 다를 수 있습니다.</p>
<h2>지금 있는 것과 나란히</h2><p>게임 카메라 각도입니다. 바 위의 햄, 참치, 토마토, 양상추는 이미 게임에 있는 것입니다.</p><img class="w" src="{uri(D+"/나란히.jpg")}" alt="지금 있는 덩어리 넷과 후보 열">
<h2>가까이</h2><img class="w" src="{uri(D+"/후보.jpg")}" alt="재료마다 지금, A, B">
<h2>재료마다 고르기</h2><p>왼쪽은 손질대를 가까이 본 것, 오른쪽은 1920×1080 화면에서 보이는 실제 크기입니다. 4분의 1쯤(야채는 40%) 썬 모습입니다. 버섯과 루꼴라의 접시는 비워 두었습니다.</p>{H}
<h2>써는 동안</h2><p>게임은 덩어리의 길이만 줄입니다. 그 계산 그대로 그렸습니다.</p><img class="w" src="{uri(D+"/줄기.jpg")}" alt="처음, 40%, 70% 썬 뒤">
<h2>BBQ</h2><p>덩어리가 필요 없습니다. 소스라서 썰지 않고 병으로 따라 담으며, 이때 게임은 덩어리를 그리지 않고 병과 그릇에 BBQ의 색만 입힙니다.</p></main></html>'''
    open(os.path.join(ROOT, 'Docs/UI/새재료덩어리_시안.html'), 'w', encoding='utf-8', newline='\n').write(page); print('RESULT 끝 시안', len(page)//1024, 'KB'); sys.exit()
VIEW = os.path.join(PREP, 'props_view.py'); T = open(VIEW, encoding='utf-8').read(); CUT = T.index("if JOB[0] == '그릇'"); TAILS = T.index('for f in os.listdir(OUTD)')
sys.argv = ['x', '--', ARGS[0], JOB_ if not JOB_.startswith('주방') else '주방:B:B:C:'+JOB_[3:]]; G = {'__file__': VIEW, '__name__': 'view'}; exec(compile(T[:CUT], '손질 보기', 'exec'), G)      # 이름이 겹치지 않게 따로 돌린다
JOB, OUTD, NOW, AT, TURN, U, ground, crop, text, chunk, near, shot, game, person, dish = [G[n] for n in 'JOB OUTD NOW AT TURN U ground crop text chunk near shot game person dish'.split()]; slices_ = G['slices']
def slices(food, M, n=5, far=.05, up=.03):      # 바다 재료의 썬 조각은 Food_Sea.fbx에 있다. 버섯과 루꼴라는 접시를 비워 둔다
    if food[-2:] not in ('_A', '_B'): return slices_(food, M, n, far, up)
    if food[:-2] not in ('Shrimp', 'Crab', 'SmokedSalmon'): return
    S, tex = G['SLICE'], G['tex']; old = dict(S); S.clear()
    for o in G['bring_in']('Food/Food_Sea/Food_Sea.fbx'):
        if o.type == 'MESH': o.data.transform(o.matrix_world); o.matrix_world = Matrix(); S[o.name.split('.')[0]+food[-2:]] = o; o.hide_render = True
    G['tex'] = lambda p: tex(p.replace('Food_Basic', 'Food_Sea')); slices_(food, M, n, far, up); G['tex'] = tex; S.clear(); S.update(old)
G['slices'] = slices
if JOB[0] == '후보':      # 칸: 재료, 줄: 지금(둥근 덩어리), A, B. 왼쪽 셋은 이미 게임에 있는 덩어리
    ground(); OLD = ('Ham', 'Tuna', 'Tomato'); X = 1.42; crop(1920, 1180)
    for i, f in enumerate(OLD): text(pr.FOODS[f][1], X-.31*i, -.62, .068); chunk('C', f, AT(X-.31*i, .02, .1) @ TURN(-82))
    text('지금 게임에 있는 것', X-.31, .42, .062)
    for i, (en, (ko, _, _)) in enumerate(NEW.items()):
        x = .16-.36*i; text(ko, x, -1.0, .068)
        for j, (k, f) in enumerate(((NOW, en+'_A'), ('C', en+'_A'), ('C', en+'_B'))): chunk(k, f, AT(x, -.36+.6*j, .1) @ TURN(-82))
    for j, n in enumerate((NOW, 'A', 'B')): text(n, .46, -.54+.6*j, .1)
    near(.04, .06, 0, 1.95); shot(f'{OUTD}/후보.png')
elif JOB[0] == '줄기':      # 써는 동안: 코드와 똑같이 길이만 줄인다
    ground(); L = [f'{en}_{k}' for en in NEW for k in 'AB']; crop(1920, 900)
    for i, f in enumerate(L): text(pr.FOODS[f][1]+' '+f[-1], 1.32-.31*i, -.98, .058); [chunk('C', f, AT(1.32-.31*i, -.46+.52*j-.1*(j > 1), .1) @ TURN(-82), q) for j, q in enumerate((1, .6, .3))]
    for j, n in enumerate(('처음', '40% 썬 뒤', '70% 썬 뒤')): text(n, 1.62, -.62+.52*j-.1*(j > 1), .055)
    near(.08, -.2, 0, 1.68); shot(f'{OUTD}/줄기.png')
elif JOB[0] == '나란히':      # 바 위에는 지금 있는 넷과 후보 열, 뒤의 손질대에는 지금 있는 것
    ground('B48A5A'); game('Prop_Bar', 0, -1.35); game('Prop_MeatPrep', .2, .75); game('Prop_VegPrep', 2.4, .75); person('Witch', -2.4, .5); H, Z = 1.135, 1.62
    L = ['Ham', 'Tuna']+[f'{en}_{k}' for en in ('Shrimp', 'Crab', 'SmokedSalmon') for k in 'AB']+['Tomato', 'Lettuce']+[f'{en}_{k}' for en in ('Mushroom', 'Arugula') for k in 'AB']
    for i, f in enumerate(L): x = 3.25-.5*i; chunk('C', f, AT(x, Z+.1, H+(.1 if f in pr.MEATS else .08)) @ TURN(-90)); text(pr.FOODS[f][1]+(' '+f[-1] if f[-2:] in ('_A', '_B') else ''), x, Z+.68, .115, .05)
    for x, zone, f in ((.2, '고기', 'Tuna'), (2.4, '야채', 'Lettuce')): q = (.2, .16)[zone == '야채']; D = Matrix.Translation(U(x+.56, .885, .75-.14)); dish('B', zone, D); slices(f, D, *((3, .05, .03) if zone == '고기' else (10, .085, 0))); chunk('C', f, Matrix.Translation(U(x+.03, {'고기': .985, '야채': .935}[zone]+q/2, .75-.14)))
    crop(1920, 1080); near(0, .55, .8, 4.3); shot(f'{OUTD}/나란히.png')
else: exec(compile(T[T.index("    game('Env_Shop'"):TAILS].replace('\n    ', '\n').strip(), '주방', 'exec'), G)
exec(compile(T[TAILS:], '저장', 'exec'), G)
