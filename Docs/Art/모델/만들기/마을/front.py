# 마을에서 보는 우리 가게 앞면과 광장 바닥 후보. 앞벽의 부품과 색은 게임의 가게 앞벽(Env_Shop의 Wall_Front)에 맞췄고, 바닥은 가게 돌바닥과 같은 색과 방법으로 칠한다
import math, random, sys, os
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '가게펜선'))
from village import V, WOOD, DARK, STONE, IRON, TAU
from styles import S as SHOP
TIM, TIM2, PLASTER, GLASS, CURTAIN, DOOR, ROOF = '7E583A', '704D30', 'BDB7A5', '4A4A50', '55796A', '935D33', 'A9583C'      # T_Shop_Wall_Front_Color에서 잰 색
WALL = {**SHOP['A'], 'tone': lambda c, *a: c}
H = 3.0

def wall(b, w, door, wins, plaster=PLASTER, curtain=CURTAIN, depth=4.8, brace=True):
    '''가게 앞벽과 같은 부품: 굵은 모서리 기둥, 아래위 보, 가운데 띠, 비스듬한 버팀대, 커튼 창, 쇠띠 문'''
    b.box(0, -depth/2, 0, w-.06, depth, H-.1, plaster, 1, 0); f = .06
    b.box(0, f/2, 0, w, .16, .24, TIM, 1.03); b.box(0, f/2, H-.24, w, .18, .24, TIM, 1.03)
    for s in (-1, 1): b.box(s*(w/2-.17), f/2, 0, .36, .18, H, TIM, 1.06); b.box(s*(w/2-.03), -depth/2, 0, .12, depth, .24, TIM); b.box(s*(w/2-.03), -depth/2, H-.24, .12, depth, .24, TIM)
    X = sorted([-w/2+.2, w/2-.2] + [door+s*.75 for s in (-1, 1)] + [x+s*.86 for x in wins for s in (-1, 1)])
    for x in X[1:-1]: b.box(x, f/2, .2, .19, .13, H-.4, TIM2)
    holes = [door] + list(wins)
    for l, r in zip(X, X[1:]):
        m = (l+r)/2
        if any(abs(m-h) < .3 for h in holes): continue
        b.box(m, f/2, .98, r-l, .1, .15, TIM2, 1.04)
        if brace and r-l > .55:
            s = 1 if m > door else -1; p, q = Vector((r-.05 if s > 0 else l+.05, f/2, H-.26)), Vector((l+.08 if s > 0 else r-.08, f/2, 1.1)); d = q-p
            o = b.m.copy(); b.m = o @ Matrix.Translation((p+q)/2) @ Matrix.Rotation(-math.atan2(d.z, d.x), 4, 'Y'); b.box(0, 0, -.08, d.length, .09, .16, TIM2); b.m = o
    for x in wins:
        b.box(x, .03, 1.0, 1.55, .04, 1.05, GLASS, 1, 0)
        for s in (-1, 1): b.box(x+s*.62, .06, 1.02, .22, .04, 1.0, curtain, 1, 0); b.box(x+s*.76, .07, 1.0, .08, .1, 1.05, TIM)
        b.box(x, .07, 1.0, .08, .08, 1.05, TIM); b.box(x, .07, 2.05, 1.7, .12, .17, TIM); b.box(x, .13, .92, 1.85, .26, .1, TIM, 1.08)
    b.box(door, .02, .02, 1.3, .06, 2.05, DARK, .7, 0)
    for i in range(5): b.box(door-.52+.26*i, .07, .03, .245, .05, 2.02, DOOR, (1, .96, 1.04, .98, 1.02)[i])
    for z in (.42, 1.62): b.box(door, .11, z, 1.2, .03, .09, IRON)
    b.box(door+.5, .13, 1.02, .06, .06, .16, IRON); b.box(door, .06, 2.08, 1.72, .16, .2, TIM, 1.03); b.box(door, .24, 0, 1.6, .4, .1, STONE)
def slope(b, r, M, w, L, c, cols=None, rows=None):      # 기와 한 쪽. M의 원점이 처마 가운데, x가 처마 방향, -y가 위로 올라가는 방향
    o = b.m.copy(); b.m = M; rows = rows or round(L/.56); q = cols or round(w/.62); e = w/q; b.box(0, -L/2, -.08, w, L, .1, DARK, .95, 0); b.box(0, -L/2, .02, w-.03, L-.03, .02, '2A1A12', 1, 0)      # 기와 틈으로 보이는 어두운 밑판이 곧 펜 선이다 (게임의 외곽선은 얕은 턱에는 나오지 않는다)
    for j in range(rows):
        x = -w/2 - (j % 2)*e/2
        while x < w/2-.02: u, v = max(x, -w/2), min(x+e, w/2); x += e; (v-u > .06) and b.box((u+v)/2, -L/rows*(j+.5), r.uniform(0, .015), v-u-.036, L/rows-.036, .05, c, r.choice([.9, .96, 1, 1.05]), 0)
    b.m = o
T, RX, RZ = Matrix.Translation, (lambda a: Matrix.Rotation(math.radians(a), 4, 'X')), (lambda a: Matrix.Rotation(math.radians(a), 4, 'Z'))
def roof_side(b, c, r, w, col=ROOF, wall_c=PLASTER, a=37, depth=4.8):      # 처마가 앞을 보는 지붕
    h = H + math.tan(math.radians(a))*depth/2 + .13; L = (depth/2+.4)/math.cos(math.radians(a)); W = w+.5; e = H + .18 - math.tan(math.radians(a))*.4      # 위 보가 지붕을 뚫지 않게 조금 띄운다
    b.add([(s*(w/2-.05), y, z) for s in (-1, 1) for y, z in ((0, H-.1), (-depth, H-.1), (-depth/2, h-.12))], [(0, 1, 2), (3, 5, 4), (0, 2, 5, 3), (1, 4, 5, 2), (0, 3, 4, 1)], wall_c)
    slope(c, r, T((0, .4, e)) @ RX(-a), W, L, col); slope(c, r, T((0, -depth-.4, e)) @ RZ(180) @ RX(-a), W, L, col); c.box(0, -depth/2, h+.02, W+.04, .2, .12, col, .85)
def chimney(c, x, y, z0, z1):
    for i in range(round((z1-z0)/.3)): c.box(x + (i % 2)*.02, y, z0+.3*i, .72, .72, .285, STONE, (.92, 1, .96, 1.04)[i % 4])
    c.box(x, y, z1, .9, .9, .14, STONE, 1.1); c.box(x, y, z1+.12, .5, .5, .03, DARK, .5, 0)
W8, WINS = 8.8, (-2.62, 2.62)
def shop_A(b, c, r):      # 처마 위 간판
    wall(b, W8, 0, WINS); roof_side(b, c, r, W8); chimney(c, -2.7, -1.5, 3.4, 5.1)
    for s in (-1, 1): c.box(s*1.35, .34, 2.7, .12, .12, .5, TIM2)
    return dict(sign=(0, .62, 3.62, 26), lamps=((-1.24, 1.95), (1.24, 1.95)))
def shop_B(b, c, r):      # 문 앞에 작은 지붕을 낸 현관
    wall(b, W8, 0, WINS); roof_side(b, c, r, W8); chimney(c, -2.7, -1.5, 3.4, 5.1); y, w, z, a = .95, 3.9, 2.55, 34; k = math.tan(math.radians(a)); L = (w/2+.25)/math.cos(math.radians(a)); D = 2.6
    for s in (-1, 1):
        b.box(s*(w/2-.12), y, 0, .2, .2, z, TIM, 1.03); b.box(s*(w/2-.12), y/2, z-.2, .16, y, .18, TIM2)
        slope(c, r, T((s*(w/2+.25), y+.2-D/2, z+.02-.25*k)) @ RZ(-90*s) @ RX(-a), D, L, ROOF)
    b.box(0, y, z-.12, w, .18, .22, TIM); top = z+k*w/2
    b.add([(x, yy, zz) for yy in (y-.05, y+.03) for x, zz in ((-w/2, z), (w/2, z), (0, top))], [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], PLASTER); c.box(0, y+.2-D/2, top+.06, .18, D+.04, .1, ROOF, .85)
    return dict(sign=(0, y+.44, 2.86, 14), lamps=((-1.24, 1.95), (1.24, 1.95)))
def shop_C(b, c, r):      # 박공이 앞을 보는 지붕
    wall(b, W8, 0, WINS); a, D = 33, 5.4; k = math.tan(math.radians(a)); L = (W8/2+.35)/math.cos(math.radians(a)); top = H+k*W8/2-.1; f = .06
    b.add([(x, y, z) for y in (-4.8, .0) for x, z in ((-W8/2, H-.1), (W8/2, H-.1), (0, top))], [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], PLASTER)
    for s in (-1, 1):
        slope(c, r, T((s*(W8/2+.35), .4-D/2, H-.35*k)) @ RZ(-90*s) @ RX(-a), D, L, ROOF)
        o = b.m.copy(); b.m = T((s*W8/4, f/2, H-.12+k*W8/4-.12)) @ Matrix.Rotation(math.radians(s*a), 4, 'Y'); b.box(0, 0, -.1, W8/2/math.cos(math.radians(a)), .12, .2, TIM); b.m = o
        for x in (1.95, 3.0): b.box(s*x, f/2, H-.05, .17, .1, max(.1, top-H-.1-k*x), TIM2)
    b.box(0, f/2, 4.2, 2.9, .1, .15, TIM2); b.box(0, f/2, 4.3, .17, .1, 1.3, TIM2); c.box(0, .4-D/2, top+.1, .2, D+.04, .12, ROOF, .85); chimney(c, -2.5, -3.2, 4.2, 5.5)
    return dict(sign=(0, .2, 3.58, 8), lamps=((-1.24, 1.95), (1.24, 1.95)))
def house(b, c, r, w, roof, pl, cur, door, wins, a=37, depth=4.8):      # 이웃집. 마을 카메라에서 옆벽이 보이므로 옆에도 나무 뼈대를 댄다
    wall(b, w, door, wins, pl, cur); roof_side(b, c, r, w, roof, pl); chimney(c, w*.25, -1.4, 3.4, 5.0); m, k = -depth/2, math.tan(math.radians(a))
    for s in (-1, 1):
        x = s*(w/2-.02); b.box(x, -depth+.17, 0, .12, .34, H, TIM, 1.06); b.box(x, m, .98, .09, depth, .15, TIM2, 1.04); b.box(x, m, .2, .1, .19, H+1.35, TIM2)
HOUSES = {'HouseL': (5.6, 'SLATE', 'BFB396', '8A4B3A', -.9, (1.35,)), 'HouseR': (6, '8F4A38', 'A9B0AA', 'C09A4A', .9, (-1.35,))}      # 마을 왼쪽(푸른 지붕)과 오른쪽(붉은 지붕)
FRONT = {'A': shop_A, 'B': shop_B, 'C': shop_C}

# ---------------- 바닥 셋. 돌 하나하나를 낮은 판으로 만든다. 옆면이 이음새(갈색)로 칠해진다 ----------------
RX_, RZ_, CY = 12.2, 6.3, .7
inside = lambda x, y, k=1.0: ((x/RX_)**2 + ((y-CY)/RZ_)**2) < k*k
def clip(P, n, d):      # n·p <= d 쪽만 남긴다
    Q = []
    for p, q in zip(P, P[1:]+P[:1]):
        a, c = n[0]*p[0]+n[1]*p[1]-d, n[0]*q[0]+n[1]*q[1]-d
        if a <= 0: Q.append(p)
        if a*c < 0: t = a/(a-c); Q.append((p[0]+(q[0]-p[0])*t, p[1]+(q[1]-p[1])*t))
    return Q
def edge(P):            # 광장 둘레의 타원으로 자른다
    for i in range(72): t = TAU*i/72; n = (math.cos(t)/RX_, math.sin(t)/RZ_); P = P and clip(P, n, 1 + n[1]*CY)
    return P
def area(P): return abs(sum(p[0]*q[1]-q[0]*p[1] for p, q in zip(P, P[1:]+P[:1])))/2
def flag(b, P, k, gap=.03, cut=.2, h=.05):      # 모서리를 깎은 납작한 돌
    C = np.mean(P, 0); R = []
    if area(P) < .16: return
    Q = [p for i, p in enumerate(P) if math.dist(p, P[i-1]) > .06]
    if len(Q) < 3: return
    for i, p in enumerate(Q):
        for q in (Q[i-1], Q[(i+1) % len(Q)]): l = math.dist(p, q); t = min(cut*.5, l*.3)/l; R.append((p[0]+(q[0]-p[0])*t, p[1]+(q[1]-p[1])*t))
    s = max(.5, 1-gap/math.sqrt(area(P)/math.pi)); R = [tuple(C+(np.array(p)-C)*s) for p in R]
    if sum(p[0]*q[1]-q[0]*p[1] for p, q in zip(R, R[1:]+R[:1])) < 0: R = R[::-1]
    n = len(R); b.add([(*p, 0) for p in R]+[(*p, h) for p in R], [tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], 'A9A596', k)
def cells(r, step, keep):      # 크기가 다른 막돌: 흩뿌린 점마다 가장 가까운 땅
    P = [(i*step+r.uniform(-.36, .36)*step+(j % 2)*step/2, j*step*.92+r.uniform(-.36, .36)*step) for i in range(-16, 17) for j in range(-9, 11)]; P = [p for p in P if inside(*p, 1.25)]
    for p in P:
        if not keep(*p): continue
        Q = [(p[0]+x*1.6, p[1]+y*1.6) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for q in P:
            if q != p and math.dist(p, q) < 3.4: n = (q[0]-p[0], q[1]-p[1]); Q = Q and clip(Q, n, (n[0]*(p[0]+q[0])+n[1]*(p[1]+q[1]))/2)
        if Q: yield Q
def floor_A(b, r):      # 가게 돌바닥처럼 줄 맞춘 돌
    y = -6.2
    while y < 7.4:
        h = r.uniform(.6, .92); x = -13 - r.random()
        while x < 13:
            w = r.uniform(.8, 1.6); j = lambda: r.uniform(-.035, .035); P = edge([(x+j(), y+j()), (x+w+j(), y+j()), (x+w+j(), y+h+j()), (x+j(), y+h+j())]); x += w
            if P: flag(b, P, r.choice([.95, 1, 1, 1.04]), .028, .14)
        y += h
def floor_B(b, r):      # 막돌: 모양이 제각각인 납작한 돌
    for P in filter(None, map(edge, cells(r, 1.02, lambda x, y: inside(x, y, 1.05)))): flag(b, P, r.choice([.95, 1, 1, 1.04]), .035, .3)
ROADS = [((-12.5, .9), (12.5, .9)), ((4.2, -4.6), (4.2, .9)), ((-5.2, -3.4), (-5.2, .9))]      # 흙 마당에 깐 돌길: 좌우 길, 가게 문 앞, 진열대 앞 (Blender x는 Unity와 반대)
def floor_C(b, r):      # 다진 흙 마당에 우물 둘레와 길만 돌
    def near(x, y):
        def d(a, c): a, c, p = map(np.array, (a, c, (x, y))); t = np.clip(np.dot(p-a, c-a)/np.dot(c-a, c-a), 0, 1); return np.linalg.norm(a+(c-a)*t-p)
        return inside(x, y, 1.02) and (math.hypot(x+.4, y-.6) < 3.1 or min(d(*q) for q in ROADS) < .85)
    for P in cells(r, .98, near): flag(b, P, r.choice([.95, 1, 1, 1.04]), .06, .34)
FLOOR = {'A': floor_A, 'B': floor_B, 'C': floor_C}
