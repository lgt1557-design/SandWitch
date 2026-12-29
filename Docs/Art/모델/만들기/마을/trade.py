# 이웃의 일터 소품 후보: 브루노의 모루(가운데 원점, 높이 0.85쯤), 릴리의 꽃수레(너비 2.4 안). 앞면이 +y
import math, random
from mathutils import Matrix, Vector
from village import V, WOOD, FRAME, BOARD, DARK, STONE, GREEN, CREAM, WATER, TAU, awning, bucket
from goods import FOOD, INK, LEAF, ic, xt
STEEL, SHINY, BARK, CUT, COAL, EMBER, FLAME = map(ic, ('7B8894', 'B4C0C6', '8A5A34', 'E0B77E', '3A3230', 'F0752C', 'FFC64D'))
PINK, WHITE, YELLOW, STEM, TIN = map(ic, ('EE6E7E', 'FFF6E8', 'FFCF4A', '5FA83A', '8FA6AE'))
T = Matrix.Translation; R = lambda a, x: Matrix.Rotation(math.radians(a), 4, x)

# ---------------- 모루 ----------------
def stump(b, r, h=.5):      # 껍질이 울퉁불퉁한 통나무. 윗면은 밝은 나무
    b.at(); b.turn(0, 0, [(.31, .01), (.28, h-.02)], INK, 1, 18); a = 0
    while a < TAU-.2: w = min(r.uniform(.45, .85), TAU-a); w = TAU-a if TAU-a-w < .3 else w; b.stone(.35+r.uniform(-.012, .012), .24, 0, h-.03+r.uniform(-.015, .015), a+.02, a+w-.02, BARK, r.choice([.9, 1, 1.08]), .02, 3); a += w
    b.turn(0, 0, [(.285, h-.1), (.285, h)], CUT, 1, 18)
def anvil(b, z, s=1.15):      # 뿔은 화면 왼쪽(+x)을 본다
    o = T((0, 0, z)) @ Matrix.Scale(s, 4); b.m = o
    b.box(0, 0, 0, .42, .3, .06, STEEL, .9, .015); b.box(0, 0, .005, .435, .315, .02, INK, 1, .004); b.box(0, 0, .05, .25, .19, .13, STEEL, .8, .02)
    b.box(-.04, 0, .16, .5, .25, .11, STEEL, 1, .015); b.box(-.04, 0, .262, .514, .264, .014, INK, 1, .003); b.box(-.04, 0, .272, .5, .25, .035, SHINY, 1, .008)
    b.m = o @ T((0, 0, .222)); xt(b, [(.095, .19), (.09, .26), (.066, .36), (.034, .45), (.012, .5)], STEEL, 1.1, 12); b.at()
def hammer(b, M): b.m = M; b.rod((0, 0, 0), (0, 0, .5), .02, CUT, .9); b.box(0, 0, .46, .2, .1, .1, STEEL, 1, .015); b.at()
def pail(b, x, y, s=1.35): bucket(b, x, y, 0, s); b.m = T((x, y, 0)); b.turn(0, 0, [(.14*s, .26*s), (.14*s, .285*s)], WATER, 1.1, 14); b.at()
def anvil_A(b, r): stump(b, r); anvil(b, .5); hammer(b, T((-.5, .16, 0)) @ R(17, 'Y') @ R(20, 'Z'))
def anvil_B(b, r): stump(b, r); anvil(b, .5); pail(b, .6, .14); hammer(b, T((-.5, .16, 0)) @ R(17, 'Y') @ R(20, 'Z')); [b.rod((.3+.07*i, .43, 0), (.2+.02*i, .31, .56), .013, STEEL, 1, 6) for i in (0, 1)]
def anvil_C(b, r):      # 돌 화덕까지
    stump(b, r); anvil(b, .5); hammer(b, T((-.5, .16, 0)) @ R(17, 'Y') @ R(20, 'Z')); x, y, w, d = 1.13, -.1, 1.0, .84
    b.box(x, y, 0, w-.08, d-.08, .5, INK, 1, 0)
    for j in range(2):
        for i in range(3-j): e = w/(3-j); [b.box(x-w/2+e*(i+.5), y+q*(d/2-.08), .27*j, e-.018, .16, .255, STONE, r.choice([.9, 1, 1.06]), .03) for q in (1, -1)]
        for i in range(2): [b.box(x+q*(w/2-.08), y-d/2+.16+(d-.32)*(i+.5)/2, .27*j, .16, (d-.32)/2-.018, .255, STONE, r.choice([.9, 1, 1.06]), .03) for q in (1, -1)]
    b.box(x, y, .4, w-.3, d-.3, .06, COAL, 1, 0)
    for i in range(11): t = i*2.4; q = .27*math.sqrt((i+.4)/11); b.box(x+q*1.15*math.cos(t), y+q*.85*math.sin(t), .43, .15, .13, .08+.05*(1-q/.27), (EMBER, FLAME, COAL, EMBER)[i % 4], 1, .03)

# ---------------- 꽃수레 ----------------
def flower(b, M, c, k=1., q=.13, eye=YELLOW):      # 꽃잎 다섯의 납작한 꽃. 뒤에 어두운 테두리
    b.m = M; n = 20; lobe = lambda s, g: [((s*(.8+.2*math.cos(5*TAU*i/n))+g)*math.cos(TAU*i/n), (s*(.8+.2*math.cos(5*TAU*i/n))+g)*math.sin(TAU*i/n)) for i in range(n)]
    for s, g, z0, z1, col, kk in ((q, .009, -.022, -.004, INK, 1), (q, 0, -.02, .012, c, k)): P = lobe(s, g); b.add([(x, y, z) for z in (z0, z1) for x, y in P], [tuple(range(n))[::-1], tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], col, kk)
    b.turn(0, 0, [(q*.36, 0), (q*.3, .03)], eye, 1, 9); b.m = Matrix()
FACE = lambda x, y, z, r: T((x, y, z)) @ R(-26+r.uniform(-12, 12), 'X') @ R(r.uniform(-14, 14), 'Y') @ R(r.uniform(0, 72), 'Z')
EYE = {PINK: WHITE, WHITE: YELLOW, YELLOW: ic('D9822B')}
def bush(b, x, y, z, w, r): b.at(); b.ball(x, y, z, w, STEM, r.choice([.9, 1, 1.08]), .7)
def cart(b, r, x0=-.72, x1=1.2, D=.92):      # 손수레 진열대를 줄인 것: 바퀴 한 쌍, 손잡이는 화면 오른쪽(-x)
    b.at(); w = x1-x0; m = (x0+x1)/2; b.box(m, 0, .46, w-.04, D-.04, .06, DARK, 1, 0)
    for j in range(2): [b.box(m, s*D/2, .46+.165*j, w, .05, .15, FRAME, r.choice([.94, 1.04])) for s in (-1, 1)]; [b.box(q, 0, .46+.165*j, .05, D-.05, .15, FRAME, .92) for q in (x0, x1)]
    for s in (-1, 1):
        o = T((m+.12, s*(D/2+.09), .44)); b.m = o @ R(90, 'X'); b.stone(.44, .335, -.04, .04, 0, TAU-1e-4, FRAME, .85, .01, 20); b.turn(0, 0, [(.1, -.07), (.1, .07)], DARK, 1.1, 10); b.m = o
        for i in range(3): t = math.pi*i/3+.3; q = Vector((math.cos(t), 0, math.sin(t)))*.37; b.rod(-q, q, .03, FRAME, 1.08, 6)
        b.at(); b.rod((x0+.02, s*.34, .52), (x0-.6, s*.34, .72), .04, FRAME, 1.05); b.box(x0+.12, s*.36, 0, .08, .08, .46, FRAME, .82)
    b.rod((x0-.56, -.4, .71), (x0-.56, .4, .71), .036, FRAME, 1.05); return x0, x1, D
def bed(b, r, back=1):      # 수레 가득한 꽃밭: 왼쪽부터 분홍, 하양, 노랑
    x0, x1, D = cart(b, r); n = 3; w = (x1-x0-.1)/n; b.box((x0+x1)/2, 0, .6, x1-x0-.06, D-.06, .13, STEM, .7, 0)
    for i, c in enumerate((YELLOW, WHITE, PINK)):
        for j in range(4): bush(b, x0+.05+w*(i+.28+.44*(j % 2)), -.22+.44*(j//2), .72, .21, r)
        for j in range(8): x, y = ((-.21, .3), (.0, .33), (.2, .29), (-.12, .08), (.12, .1), (-.2, -.17), (.02, -.14), (.21, -.18))[j]; flower(b, FACE(x0+.05+w*(i+.5)+x, y, .87+r.uniform(0, .05)+(.05 if y < .2 else 0), r), c, r.choice([.95, 1, 1.04]), .128, EYE[c])
def tub(b, r, x, y, z, c, s=1.):      # 양동이 하나에 한 가지 꽃
    b.m = T((x, y, z)); b.turn(0, 0, [(.13*s, 0), (.175*s, .26*s), (.155*s, .26*s)], TIN, 1, 14); b.turn(0, 0, [(.166*s, .185*s), (.172*s, .2*s)], INK, 1, 14); b.at(); b.ball(x, y, z+.3*s, .185*s, STEM, r.choice([.9, 1]), .65)
    for i in range(6): t = TAU*i/5+.3; q = .145*s*(i < 5); flower(b, FACE(x+q*math.cos(t), y+q*math.sin(t), z+(.4 if i < 5 else .48)*s, r), c, r.choice([.95, 1, 1.04]), .112*s, EYE[c])
def cart_A(b, c, r): bed(b, r)
def cart_B(b, c, r):      # 짧은 초록 줄무늬 천막. 뒤쪽 절반만 덮어 꽃이 보인다
    bed(b, r); m = .24
    for s in (-1, 1): b.box(m+s*.9, -.4, .5, .08, .08, 1.72, FRAME, .85); b.rod((m+s*.9, -.4, 1.5), (m+s*.9, .1, 1.86), .035, FRAME, .8)
    b.box(m, -.4, 2.05, 1.9, .07, .07, FRAME, .85); awning(b, c, 2.14, .14, 1.9, -.62, 2.22, 7, CREAM, GREEN)
def cart_C(b, c, r):      # 양동이를 두 단으로
    x0, x1, D = cart(b, r); m = (x0+x1)/2; b.box(m, 0, .74, x1-x0-.02, D-.02, .045, BOARD, 1); b.box(m, -.24, .77, x1-x0-.08, .42, .2, FRAME, .9); b.box(m, -.24, .965, x1-x0-.04, .46, .045, BOARD, 1)
    for i, k in enumerate((YELLOW, PINK, WHITE, YELLOW)): tub(b, r, x0+.24+.48*i, .25, .785, k, .98)
    for i, k in enumerate((WHITE, YELLOW, PINK, WHITE)): tub(b, r, x0+.24+.48*i, -.23, 1.01, k, .98)
ANVIL = {'A': anvil_A, 'B': anvil_B, 'C': anvil_C}; CART = {'A': cart_A, 'B': cart_B, 'C': cart_C}
