# 물과 빵의 모양 후보 셋. 말풍선의 그림(Icon_WaterBread_Temp: 식빵 한 장과 물이 담긴 컵)의 모양과 색을 따르고, 담는 방법만 다르다. 게임용 파일은 고른 뒤에 뽑는다
# 크기는 게임에 놓이는 그대로(m)이고, 바닥 가운데가 원점이다. 지금 샌드위치(Sandwich_Temp)는 0.84 x 0.30 x 0.16이고 길이가 x다. 바 위의 간격이 0.45라서 z는 0.4를 넘지 않는다
# Blender의 +x는 Unity의 -x, +y는 -z다. 앞(손님이나 들고 가는 쪽, Unity의 +z)은 -y
import sys, os, math; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(ME, '../마을'), os.path.join(ME, '../손질')]
from mathutils import Matrix
import props as pr; from props import V, T, R, ic, hoop, INK, BOARD, FRAME, DARK
CRUST, CRUMB, GLASS, RIM, WATER, SHINE = map(ic, ('C98645', 'F8DFA9', 'D3EAF2', 'F4FCFF', '6FBBE3', 'D9F1FB'))
def toast(w, h):      # 그림과 같은 식빵의 둘레. 가운데가 원점, +y가 봉긋한 쪽
    a, t = w/2, h/2; P = [(-a*.86, -t), (a*.86, -t), (a*.86, t*.18)]; n = 7
    P += [(a*.80+a*.20*math.cos(q), t*.52+t*.36*math.sin(q)) for q in [-.9+2.3*i/n for i in range(n+1)]]; P += [(a*.45, t*.96), (0, t)]
    return P+[(-x, y) for x, y in P[2:-1][::-1]]
def slab(b, P, z0, z1, c, k=1.): n = len(P); b.add([(x, y, z) for z in (z0, z1) for x, y in P], [tuple(range(n))[::-1], tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], c, k)
def bread(b, w=.33, h=.31, d=.06):      # 눕힌 식빵 한 장. 껍질, 펜 선, 속살
    s = lambda k: [(x*k, y*k) for x, y in toast(w, h)]; slab(b, s(1), 0, d, CRUST); slab(b, s(.89), .003, d+.002, INK); slab(b, s(.85), .003, d+.004, CRUMB); slab(b, s(.89), -.002, .003, INK); slab(b, s(.85), -.004, .003, CRUMB)
def cup(b, r=.098, h=.21, k=.78, full=.7):      # 위가 넓은 컵. 물이 보이게 물의 높이까지는 물의 색, 그 위는 유리의 색
    q = lambda z: r*(k+(1-k)*z/h); w = h*full; b.turn(0, 0, [(q(0), 0), (q(.016), .016)], GLASS, 1, 20); b.turn(0, 0, [(q(.016), .016), (q(w), w)], WATER, 1, 20)
    hoop(b, [(q(w), w-.004), (q(w)+.0015, w), (q(w), w+.006), (q(w)-.004, w)], INK, 1, 20); hoop(b, [(q(w), w+.004), (q(h), h), (q(h)-.012, h), (q(w)-.012, w+.004)], GLASS, 1, 20); hoop(b, [(q(h)+.002, h-.006), (q(h)+.002, h+.004), (q(h)-.016, h+.004), (q(h)-.016, h-.006)], RIM, 1, 20)
    b.turn(0, 0, [(q(w)-.013, w), (q(w)-.013, w+.003)], WATER, 1, 20); o = b.m.copy(); b.m = o @ T((-.022, .026, w)) @ Matrix.Diagonal((1, .5, 1, 1)); b.turn(0, 0, [(.03, 0), (.03, .006)], SHINE, 1, 12); b.m = o
def at(b, M, f, *a, **k): o = b.m.copy(); b.m = o @ M; f(b, *a, **k); b.m = o
# 후보마다 (그대로 남는 것, 먹으면 줄어드는 것, 줄어드는 쪽의 끝 x)
def tray(b, w=.64, d=.37):
    b.box(0, 0, 0, w, d, .022, FRAME, 1.2, .01); x, y = w/2-.007, d/2-.007
    for px, py, a, c in ((0, y, w, .024), (0, -y, w, .024), (x, 0, .024, d), (-x, 0, .024, d)): b.box(px, py, 0, a, c, .046, BOARD, 1, .006)
# 쟁반에 얹은 샌드위치: (쟁반의 길이, 너비, 샌드위치의 크기). 지금 샌드위치의 크기는 1.35(길이 0.84)다
SERVE = {'가': (.64, .37, .90), '나': (.78, .37, 1.12), '다': (.94, .37, 1.35)}
def meal_A(rest, food):      # 나무 쟁반에 나란히
    tray(rest)
    at(rest, T((-.19, 0, .022)), cup); at(food, T((.125, 0, .028)) @ R(90, 'Z'), bread, .30, .31)
def meal_B(rest, food):      # 컵에 기대 세운 식빵. 쟁반이 없다
    at(rest, T((-.19, .02, 0)), cup, .112, .24); at(food, T((.135, .03, .026)) @ R(-7, 'Y') @ R(72, 'X') @ T((0, .155, -.03)), bread, .33, .31)
def meal_C(rest, food):      # 큰 컵 위에 비스듬히 얹은 식빵
    at(rest, Matrix(), cup, .15, .23, .8, .8); at(food, T((.085, 0, .232)) @ R(-9, 'Y') @ R(90, 'Z'), bread, .27, .29, .05)
MEAL = {'A': (meal_A, .28), 'B': (meal_B, .277), 'C': (meal_C, .23)}; NAME = {'A': 'A 나무 쟁반', 'B': 'B 기대 세운 식빵', 'C': 'C 컵 위에 얹은 식빵'}
def make(k): rest, food = V(), V(); MEAL[k][0](rest, food); return rest, food
