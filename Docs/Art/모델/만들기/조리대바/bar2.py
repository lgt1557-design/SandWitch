# 위에서 봐도 조리대인 것이 보이는 바 후보 A·B·C. 빵 보관대를 합쳤다. 원점과 길이는 Prop_Bar와 같다: (-13.7, 0, -16.31), 앞면이 +y(손님 쪽), x는 화면의 왼쪽이 +
# 나무는 build()가, 재료와 빵은 게임에 있는 모델을 foods()의 자리에 놓는다. 화면에서 왼쪽부터 빵, 재료 12칸과 도마, 완성한 샌드위치 자리
import sys, os, math, random
ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME+'/../마을', ME+'/../잠자리']
from village import V, BOARD, FRAME, DARK, CREAM
from bed import candle
W, F, B0, TOP = 9., .725, .005, 1.135      # 길이, 앞, 뒤, 윗면의 높이
IN, C0 = '4A2A16', 1.42                    # 통 안쪽 색, 가운데 조리대의 절반 너비
BREAD = ((3.78, 0), (2.92, 1), (2.06, 2))  # 빵 칸 셋의 가운데와 종류
FOOD = ['meat_Q', 'meat_W', 'meat_E', 'meat_A', 'meat_S', 'meat_D', 'veg_Q', 'veg_W', 'veg_E', 'veg_A', 'veg_S', 'veg_D']
BW, BD = .42, .33                          # 재료 칸의 너비와 깊이
def planks(b, r, x0, x1, y0, y1, z, rows=3, t=.09):      # 엇갈린 판자. z는 윗면
    d = (y1-y0)/rows; b.box((x0+x1)/2, (y0+y1)/2, z-t+.004, x1-x0-.01, y1-y0-.01, t-.014, DARK, 1.15, 0)
    for i in range(rows):
        cut = [x0, x1] if x1-x0 < 1.8 else [x0, x0+(x1-x0)*r.uniform(.35, .65), x1]
        for a, c in zip(cut, cut[1:]): b.box((a+c)/2, y0+d*(i+.5), z-t, c-a-.012, d-.012, t, BOARD, r.choice([.95, 1, 1.04]))
def facade(b, r, x0, x1, h):      # 손님 쪽 판자벽
    n = max(1, round((x1-x0)/.217)); w = (x1-x0)/n
    for i in range(n): b.box(x0+w*(i+.5), .628, .1, w-.016, .03, h-.2, FRAME, r.choice([.9, 1, 1.06]))
    b.box((x0+x1)/2, .614, .1, x1-x0, .016, h-.2, DARK, .6, 0); b.box((x0+x1)/2, .64, 0, x1-x0, .07, .1, DARK); b.box((x0+x1)/2, .645, h-.1, x1-x0, .07, .1, FRAME, .9)
def wing(b, r, s):      # 양옆의 바. s=1이 빵 쪽
    z = TOP-.09; x0, x1 = C0, W/2; a, c = (x0, x1) if s > 0 else (-x1, -x0); facade(b, r, a+.05*(s < 0), c-.05*(s > 0), z)
    for x in (x0+.06, x1-.12): b.box(s*x, .65, 0, .13, .08, z, FRAME, .82); b.box(s*x, .06, 0, .1, .1, z, FRAME, .85)
    for j in range(3): b.box(s*(x1-.1), .07+.17*(j+.5), .1, .035, .162, z-.1, FRAME, r.choice([.92, 1]))
    b.box((a+c)/2, .33, .3, c-a-.2, .5, .035, FRAME, .95)
def well(b, x0, x1, y0, y1, z, deep, nx, ny):      # 윗면 z에 판 칸들
    b.box((x0+x1)/2, (y0+y1)/2, z-deep-.02, x1-x0, y1-y0, .02, IN, 1, 0); t = .028
    for i in range(nx+1): b.box(x0+(x1-x0)*i/nx, (y0+y1)/2, z-deep, t, y1-y0+t, deep+.008, FRAME, 1.05, .005)
    for j in range(ny+1): b.box((x0+x1)/2, y0+(y1-y0)*j/ny, z-deep, x1-x0+t, t, deep+.008, FRAME, 1.05, .005)
def frame(b, r, x0, x1, y0, y1, hx0, hx1, hy0, hy1, z):      # 구멍을 둘러싼 윗판
    planks(b, r, x0, x1, hy1, y1, z, 1); planks(b, r, x0, x1, y0, hy0, z, 1)
    for a, c in ((x0, hx0), (hx1, x1)):
        if c-a > .02: planks(b, r, a, c, hy0, hy1, z, 2)
def table(b, r, z, y0=-.61):      # 가운데 조리대의 몸통과 부엌 쪽 도마
    facade(b, r, -C0, C0, z-.09)
    for s in (-1, 1): b.box(s*(C0-.02), (y0+F)/2-.03, .06, .05, F-y0-.14, z-.15, FRAME, .92); b.box(s*(C0-.06), y0+.08, 0, .12, .12, z-.09, FRAME, .82)
    b.box(0, y0+.06, .3, 2*C0-.2, .03, z-.4, FRAME, .95)
def cutting(b, x, y, z, w=1.5, d=.4): b.box(x, y, z, w, d, .045, 'E8CD97', 1, .014)      # 바의 판보다 밝은 도마
def breadwell(b, r):      # 바에 파 넣은 빵 칸 셋
    x0, x1, y0, y1 = BREAD[2][0]-.41, BREAD[0][0]+.41, .07, .655; frame(b, r, C0, W/2, B0, F, x0, x1, y0, y1, TOP); well(b, x0, x1, y0, y1, TOP, .15, 3, 1)
def build(kind):
    b, r = V(), random.Random(4); wing(b, r, 1); wing(b, r, -1); planks(b, r, -W/2, -C0, B0, F, TOP)
    for s in (-1, 1): b.box(s*(W/2-.04), (B0+F)/2, TOP-.1, .1, F-B0+.03, .112, BOARD, .88, .015)
    n = 6; x0, x1 = -n*BW/2, n*BW/2
    if kind == 'A':      # 윗면은 고르고, 재료 칸과 빵 칸을 파 넣는다
        breadwell(b, r); table(b, r, TOP); y1 = F-.075; y0 = y1-2*BD; frame(b, r, -C0, C0, -.61, F, x0, x1, y0, y1, TOP); well(b, x0, x1, y0, y1, TOP, .13, n, 2); cutting(b, 0, -.33, TOP)
        spots = [(x0+BW*(i+.5), y0+BD*(j+.5), TOP-.125, 0) for j in (1, 0) for i in range(n)]
    if kind == 'B':      # 가운데를 0.3m 깎아 낮춘 조리대. 양옆이 한 단 높다
        z = TOP-.3; breadwell(b, r); table(b, r, z); y1 = F-.075; y0 = y1-2*BD; frame(b, r, -C0, C0, -.61, F, x0, x1, y0, y1, z); well(b, x0, x1, y0, y1, z, .13, n, 2); cutting(b, 0, -.33, z)
        for s in (-1, 1): b.box(s*(C0+.02), (B0+F)/2, z-.1, .07, F-B0, .4, FRAME, 1, .01)
        spots = [(x0+BW*(i+.5), y0+BD*(j+.5), z-.125, 0) for j in (1, 0) for i in range(n)]
    if kind == 'C':      # 진열대처럼 재료 칸을 손님 쪽으로 기울인다. 빵 칸도 한 줄로 이어서 기울인다
        a = 24; z = TOP-.2; table(b, r, z); planks(b, r, -C0, C0, -.61, F, z, 4); cutting(b, 0, -.4, z, 1.5, .34); planks(b, r, C0, W/2, B0, F, TOP-.2, 3); b.box((C0+W/2)/2, .69, TOP-.3, W/2-C0, .07, .1, FRAME, .9)
        spots = []; ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); fy, fz = F-.02, z+.13      # 기울인 면의 앞 끝
        for X0, X1, nx, ny in ((x0, x1, n, 2), (C0+.03, W/2-.1, 3, 1)):
            L = 2*BD; b.at(0, fy, fz, -a); b.box((X0+X1)/2, -L/2, -.16, X1-X0+.06, L+.06, .03, FRAME, .8); well(b, X0, X1, -L, 0, 0, .13, nx, ny)
            for s in (X0-.03, X1+.03): b.box(s, -L/2, -.16, .035, L+.06, .19, FRAME, .95)
            b.at(); b.box((X0+X1)/2, fy, z, X1-X0+.06, .04, .14, FRAME, .95); b.box((X0+X1)/2, fy-L*ca, z, X1-X0+.06, .04, .13+L*sa, FRAME, .9)
            if ny == 2: spots = [(X0+BW*(i+.5), fy-(BD*(j+.5))*ca-.125*sa, fz+(BD*(j+.5))*sa-.125*ca, -a) for j in (0, 1) for i in range(n)]
            else: slope = (X0, X1, fy, fz, a, L)
    if kind == 'C': X0, X1, fy, fz, a, L = slope; w = (X1-X0)/3; loaves = [(X1-w*(i+.5), fy-L/2*ca-.13*sa, fz+L/2*sa-.13*ca, -a, k, w) for i, k in enumerate((0, 1, 2))]
    else: loaves = [(x, .3625, TOP-.15, 0, k, .82) for x, k in BREAD]
    return b, list(zip(FOOD, spots)), loaves
# ---------- 사용자의 옆모습 그림(2026-12-30): 좁고 평평한 윗면 뒤로 재료와 빵 칸이 완만하게(약 21도) 내려간다 ----------
# D = 평평한 곳이 손님 쪽, 부엌 쪽으로 내려간다.  E = 뒤집은 것(평평한 곳이 부엌 쪽, 손님 쪽으로 내려간다)
FLAT, DROP, Y0 = .39, .37, -.61            # 평평한 곳의 깊이, 내려가는 높이, 부엌 쪽 끝
LOAF = {'D': 1.25, 'E': 1.25}
def prism(b, x0, x1, prof, c, k=1.):       # 옆모습 prof(y, z)를 x로 민 판
    n = len(prof); b.add([(x, y, z) for x in (x0, x1) for y, z in prof], [tuple(range(n))[::-1], tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], c, k)
def sketch(kind):
    b, r = V(), random.Random(4); wing(b, r, -1); planks(b, r, -W/2, -C0, B0, F, TOP); b.box(-(W/2-.04), (B0+F)/2, TOP-.1, .1, F-B0+.03, .112, BOARD, .88, .015)
    D = kind == 'D'; low = TOP-DROP; run = F-Y0-FLAT; a = math.degrees(math.atan2(DROP, run)); L = math.hypot(DROP, run); s = 1 if D else -1      # s: 내려가는 쪽
    hinge = F-FLAT if D else Y0+FLAT; ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
    P = lambda l, n: (hinge-s*(l*ca+n*sa), TOP-l*sa+n*ca)      # 비탈을 따라 l만큼 내려가고 면에서 n만큼 뜬 점 (y, z)
    prof = [(Y0, 0), (F, 0), (F, TOP if D else low), (hinge, TOP), (Y0, low if D else TOP)]; prof = [(y*.985, z+(.012 if z else 0)) for y, z in prof]
    for x in (-C0+.03, C0, W/2-.03): prism(b, x-.03, x+.03, prof, FRAME, .92)
    facade(b, r, -C0+.05, C0-.03, (TOP if D else low)-.09); facade(b, r, C0+.03, W/2-.06, (TOP if D else low)-.09)
    for x0, x1, nx, ny in ((-C0+.06, C0-.03, 6, 2), (C0+.03, W/2-.06, 3, 1)):
        y0, y1 = (hinge, F) if D else (Y0, hinge); planks(b, r, x0, x1, y0, y1, TOP, 2)
        b.box((x0+x1)/2, Y0+.05, .1, x1-x0, .03, (low if D else TOP)-.2, FRAME, .95)
        m = .045; b.at(0, hinge, TOP, 0, 0, 0 if D else 180); b.m = b.m @ __import__('mathutils').Matrix.Rotation(math.radians(a), 4, 'X'); X0, X1 = (x0, x1) if D else (-x1, -x0)
        b.box((X0+X1)/2, -L/2, -.14, X1-X0, L, .02, IN, 1, 0); well(b, X0+m, X1-m, -L+m, -m, 0, .1, nx, ny)
        for y in (-m/2, -L+m/2): b.box((X0+X1)/2, y, -.09, X1-X0, m, .1, BOARD, .97, .006)
        for x in (X0+m/2, X1-m/2): b.box(x, -L/2, -.09, m, L, .1, BOARD, .97, .006)
        b.at(); w = (x1-x0-2*m)/nx; d = (L-2*m)/ny; t = a if D else -a
        if ny == 2: spots = [(x0+m+w*(i+.5), *P(m+d*(j+.5), -.075), t) for j in ((1, 0) if D else (0, 1)) for i in range(nx)]
        else: loaves = [(x1-m-w*(i+.5), *P(m+d*.5, -.085), t, i, .82) for i in range(3)]
    cutting(b, 0, (hinge+F)/2 if D else (Y0+hinge)/2, TOP, 1.5, .3); return b, list(zip(FOOD, spots)), loaves
