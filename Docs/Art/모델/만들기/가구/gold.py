# 황금 샌드위치의 모양 후보 셋. 바닥 가운데가 원점, 길이가 x, 앞이 +y (Unity의 -z). 칸막이의 덮개 판(너비 0.36) 위에 놓으므로 받침의 깊이는 0.34를 넘지 않는다
import sys, os, math, random; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(ME, '../마을')]
from mathutils import Matrix
from village import V, FRAME, DARK, BOARD
GOLD, PALE, DEEP, INK = 'E3AE33', 'F6D77A', 'B97F1E', '1C130E'
def at(b, M, f): o = b.m.copy(); b.m = o @ M; f(); b.m = o
T = lambda x, y, z: Matrix.Translation((x, y, z)); R = lambda a, k: Matrix.Rotation(math.radians(a), 4, k)
def base(b, w, d=.32, h=.12): b.box(0, 0, 0, w, d, h*.55, DARK, 1.15, .015); b.box(0, 0, h*.55, w-.09, d-.06, h*.45, FRAME, 1.05, .012); b.box(0, d/2-.012, .012, .24, .022, h*.42, PALE, 1, .004)      # 나무 받침과 이름표
def loaf(b, w, d, z, h, up, c):      # 바게트 반쪽: 양 끝이 둥글고 등이 봉긋하다
    n, m = 14, 8; v = []; P = []
    for i in range(n+1):
        t = -1+2*i/n; k = (1-abs(t)**3.2)**.5 if abs(t) < 1 else .0; k = max(k, .18); P.append((t*w/2, k))
    for x, k in P: v += [(x, -d/2*k*math.cos(math.pi*j/m), z+(h*k*math.sin(math.pi*j/m) if up else -h*k*math.sin(math.pi*j/m))) for j in range(m+1)]
    s = m+1; f = [(i*s+j, i*s+j+1, (i+1)*s+j+1, (i+1)*s+j) for i in range(n) for j in range(m)]+[tuple(range(s)), tuple(n*s+j for j in range(s))[::-1]]+[(i*s, (i+1)*s, (i+1)*s+m, i*s+m) for i in range(n)]; b.add(v, f, c)
def wavy(b, w, d, z, c, n=11, a=.03, h=.035):      # 물결치는 양상추
    N = n*4; P = [(-w/2+w*i/N, d/2+a*math.cos(2*math.pi*i/4)) for i in range(N+1)]; P += [(x, -y) for x, y in P[::-1]]; q = len(P)
    b.add([(x, y, z+k) for k in (0, h) for x, y in P], [tuple(range(q))[::-1], tuple(range(q, 2*q))]+[(i, (i+1) % q, q+(i+1) % q, q+i) for i in range(q)], c)
def slash(b, x, z, L=.15, t=25): at(b, T(x, .0, z) @ R(t, 'Z'), lambda: b.box(0, 0, 0, .035, L, .02, PALE, 1.05, .006))
def body(b, w=.86, d=.3):      # 바게트 샌드위치. 지금 게임의 샌드위치와 같은 차례
    loaf(b, w, d, .10, .10, False, GOLD); wavy(b, w*.93, d*.98, .10, DEEP); b.box(0, 0, .133, w*.86, d*1.0, .03, PALE); b.box(0, 0, .16, w*.88, d*.92, .035, DEEP, .92, .01); loaf(b, w*.98, d*.98, .192, .13, True, GOLD)
    for x in (-.24, -.08, .08, .24): slash(b, x*w/.86, .312)
def gold_A(b):      # 나무 받침 위에 눕힌 바게트 샌드위치
    base(b, .74); [b.box(s*.22, 0, .12, .07, .2, .05, DEEP, 1, .01) for s in (-1, 1)]; at(b, T(0, 0, .155), lambda: body(b, .92, .32))
def tri(b, s, y0, y1, z, c, k=1.):      # 앞에서 보면 삼각형인 판
    P = [(-s/2, 0), (s/2, 0), (0, s*.8)]; b.add([(x, y, z+h) for y in (y0, y1) for x, h in P], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], c, k)
def gold_B(b):      # 세워 놓은 삼각 샌드위치
    base(b, .62, .34); z = .12
    for y0, y1, s, dz, c in ((-.15, -.07, .62, 0, GOLD), (-.07, -.035, .68, -.0, DEEP), (-.035, .02, .62, .01, PALE), (.02, .055, .68, -.0, DEEP), (.055, .15, .62, 0, GOLD)): tri(b, s, y0, y1, z+dz, c)
    tri(b, .42, .15, .158, z+.045, PALE)
def gold_C(b):      # 손잡이 달린 잔 위의 작은 샌드위치
    base(b, .4, .32, .1); b.turn(0, 0, [(.12, .1), (.1, .13), (.035, .17), (.035, .24), (.09, .27), (.17, .36), (.195, .48), (.21, .5), (.17, .5)], GOLD, 1, 18)
    for s in (-1, 1):
        L = [(s*.19, .46), (s*.29, .45), (s*.31, .37), (s*.24, .3), (s*.14, .31)]
        for (x0, z0), (x1, z1) in zip(L, L[1:]): b.rod((x0, 0, z0), (x1, 0, z1), .02, DEEP)
    at(b, T(0, 0, .49) @ Matrix.Diagonal((.7, .85, .85, 1)), lambda: body(b, .8, .3))
SHAPE = {'A': (gold_A, 'A 받침 위의 바게트'), 'B': (gold_B, 'B 세운 삼각 샌드위치'), 'C': (gold_C, 'C 우승컵')}
def make(k): b = V(); SHAPE[k][0](b); return b
