# 손질에 쓰는 그릇(접시·볼) 셋, 소스 병 셋, 재료 덩어리 셋의 모양 후보. 부품과 칠하기는 마을·진열대와 같다. 사용자가 그릇 B, 병 B, 덩어리 C를 골랐고(2026-12-31) props_export.py가 게임용으로 뽑는다
# 자리와 크기는 지금 게임의 임시 모형(prep.py의 Dish·Bowl·Jar·JarCap·Chunk)과 같다. 그래서 PrepWorkView의 자리 값을 바꾸지 않아도 된다
#   접시: 바닥 가운데가 원점, 지름 0.44, 담는 바닥 0.018 / 볼: 지름 0.3, 높이 0.1, 안쪽 소스 반지름 0.11~0.135
#   병: 가운데가 원점, 몸통 반지름 0.085, 입은 z 0.19~0.2 (소스 줄기가 여기서 나온다)
#   덩어리: 칼이 닿는 면이 x=0이고 +x(화면 위쪽)로 뻗는다. 길이 0.42 안, 두께는 고기 0.2, 야채 0.16. 게임은 길이만 줄인다
import sys, os, math, random
ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(ME, '../마을')]
from mathutils import Matrix, Vector
from village import V, TAU, BOARD, FRAME, DARK, ROPE
from goods import ic, INK, HAM as HAM_, HAMCUT, FAT, LEAF, LEAF2, TOM, CHED, RIND, SAL, SALCUT, CUC
T = Matrix.Translation; R = lambda a, x: Matrix.Rotation(math.radians(a), 4, x)
CREAM_, BLUE_, TIN, TIN2, RED_, GREEN_, PAPER, CORK, GLASS = map(ic, ('F1E6CC', '7298AC', '9FB2B8', 'C9D5D6', 'C24A38', '5E8C4A', 'FFF0D0', 'C08A52', 'BFDAD6'))
ZONE = {'고기': RED_, '야채': GREEN_}

# ---------- 그릇: A 나무, B 띠 두른 도자기, C 양철 ----------
def hoop(b, prof, c, k=1., n=28):      # 가운데가 뚫린 고리. turn은 위아래를 막아서 그릇 속을 덮는다
    m = len(prof); b.add([(q*math.cos(TAU*i/n), q*math.sin(TAU*i/n), z) for q, z in prof for i in range(n)], [(j*n+i, j*n+(i+1) % n, (j+1) % m*n+(i+1) % n, (j+1) % m*n+i) for j in range(m) for i in range(n)], c, k)
def ring(b, r0, z0, r1, z1, c, k=1., n=28): hoop(b, [(r0, z0-.006), (r0, z0), (r1, z1), (r1, z1-.006)], c, k, n)      # 비탈에 얹는 얇은 띠
def plate(b, c, rim, line, k=1.):
    b.turn(0, 0, [(.13, 0), (.155, 0), (.212, .03), (.22, .04), (.214, .05), (.198, .046), (.15, .018)], c, k, 28); ring(b, .2, .0475, .216, .051, rim, 1); ring(b, .147, .0186, .153, .0215, line)
def dish_A(b, r, kind): plate(b, FRAME, BOARD, DARK, 1.25)
def dish_B(b, r, kind): plate(b, CREAM_, CREAM_, INK); ring(b, .172, .0335, .192, .0455, ZONE[kind])
def dish_C(b, r, kind):
    plate(b, TIN, TIN2, INK)
    for s in (-1, 1): b.rod((s*.2, -.05, .044), (s*.25, -.035, .05), .009, TIN, .8, 6); b.rod((s*.25, -.035, .05), (s*.25, .035, .05), .009, TIN, .8, 6); b.rod((s*.25, .035, .05), (s*.2, .05, .044), .009, TIN, .8, 6)
def bowl(b, c, rim, k=1.): b.turn(0, 0, [(.07, 0), (.09, 0), (.132, .035), (.15, .092), (.147, .101), (.136, .101), (.115, .04), (.06, .028)], c, k, 24); ring(b, .137, .1, .148, .1025, rim, 1, 24)
def band(b, r0, z0, r1, z1, c, k=1.): hoop(b, [(r0, z0), (r1, z1), (r1-.008, z1), (r0-.008, z0)], c, k, 24)      # 옆면에 두른 띠
def bowl_A(b, r, kind): bowl(b, FRAME, BOARD, 1.25); band(b, .1395, .05, .1445, .066, DARK)
def bowl_B(b, r, kind): bowl(b, CREAM_, CREAM_); band(b, .1395, .05, .148, .078, ZONE[kind]); hoop(b, [(.124, .076), (.1325, .0985), (.136, .0985), (.128, .076)], ZONE[kind], 1, 24)      # 안쪽 띠가 있어야 흰 소스가 그릇과 나뉜다
def bowl_C(b, r, kind):
    bowl(b, TIN, TIN2); band(b, .151, .083, .1525, .093, TIN, .75)
    for s in (-1, 1): b.rod((s*.145, -.035, .08), (s*.185, -.03, .085), .008, TIN, .8, 6); b.rod((s*.185, -.03, .085), (s*.185, .03, .085), .008, TIN, .8, 6); b.rod((s*.185, .03, .085), (s*.145, .035, .08), .008, TIN, .8, 6)
DISH, BOWL = {'A': dish_A, 'B': dish_B, 'C': dish_C}, {'A': bowl_A, 'B': bowl_B, 'C': bowl_C}

# ---------- 소스 병: 소스 색을 입히는 부분(s)과 제 색이 있는 부분(b). 게임의 Jar와 JarCap에 그대로 들어간다 ----------
def label(b, q, z0, z1, w, c=PAPER):      # 앞(+y)에 붙인 종이 딱지와 테두리
    for g, d, col in ((.007, .0015, INK), (0, .004, c)): b.turn(0, 0, [(q, z0-g), (q+d, z0-g), (q+d, z1+g), (q, z1+g)], col, 1, 8, math.pi/2-w-g/q, math.pi/2+w+g/q)
def hole(b, q): b.turn(0, 0, [(q, .195), (q, .2015)], INK, 1, 14)      # 열린 입
def jar_A(b, s, r):      # 목이 있는 유리병, 종이 딱지. 따를 때 코르크는 빠져 있다
    s.turn(0, 0, [(.062, -.11), (.08, -.1), (.085, -.08), (.085, .045), (.066, .09), (.034, .118)], *s.sauce, 20)
    b.turn(0, 0, [(.034, .115), (.031, .17)], GLASS, 1, 16); b.turn(0, 0, [(.043, .168), (.045, .176), (.045, .192), (.04, .2)], GLASS, 1.15, 16); hole(b, .03); label(b, .085, -.068, .028, .62); label(b, .0885, -.04, 0, .26, s.sauce[0])
def jar_B(b, s, r):      # 푸른 도자기 단지(소스 셋 가운데 어느 색과도 겹치지 않는다). 소스가 어깨에서 흘러내린 모양이 곧 색 표시다
    b.turn(0, 0, [(.056, -.11), (.076, -.1), (.088, -.05), (.088, .02), (.07, .075)], BLUE_, 1, 22); b.turn(0, 0, [(.034, .12), (.03, .16), (.04, .182), (.043, .2)], BLUE_, 1, 16); hole(b, .031)
    n = 40; top = [(.036, .122), (.056, .105), (.0745, .076)]; low = lambda t: .012+.03*math.cos(5*t+.6)+.012*math.cos(3*t)
    v = [(q*math.cos(TAU*i/n), q*math.sin(TAU*i/n), z) for q, z in top for i in range(n)]+[(.0925*math.cos(TAU*i/n), .0925*math.sin(TAU*i/n), .036) for i in range(n)]+[(.0925*math.cos(TAU*i/n), .0925*math.sin(TAU*i/n), min(.03, low(TAU*i/n))-.012) for i in range(n)]
    s.add(v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(4) for i in range(n)]+[tuple(range(n))[::-1], tuple(4*n+i for i in range(n))], *s.sauce)
def jar_C(b, s, r):      # 손잡이와 주둥이가 달린 나무 주전자. 소스 색 띠를 두른다
    b.turn(0, 0, [(.078, -.11), (.086, -.1), (.08, .06), (.066, .12), (.062, .165)], FRAME, 1.25, 18); s.turn(0, 0, [(.0885, -.052), (.0862, .022)], *s.sauce, 18)
    for z, q in ((-.064, .0895), (.026, .0865)): b.turn(0, 0, [(q, z), (q-.0005, z+.011)], INK, 1, 18)
    b.turn(0, 0, [(.064, .16), (.068, .168), (.068, .18), (.06, .184)], BOARD, 1, 18); s.turn(0, 0, [(.052, .178), (.052, .1855)], *s.sauce, 16)
    b.rod((0, -.045, .15), (0, -.095, .2), .02, BOARD, 1, 8)
    for p, q in (((0, .06, .12), (0, .125, .1)), ((0, .125, .1), (0, .13, -.03)), ((0, .13, -.03), (0, .08, -.06))): b.rod(p, q, .012, DARK, 1.2, 8)
JAR = {'A': jar_A, 'B': jar_B, 'C': jar_C}

# ---------- 재료 덩어리 ----------
xt = lambda b, prof, c, k=1., n=16: b.turn(0, 0, prof, c, k, n, axis='x')
def on(b, x, y, z, f, *a, rz=0, ry=0, s=1.): o = b.m.copy(); b.m = o @ T((x, y, z)) @ R(rz, 'Z') @ R(ry, 'Y') @ Matrix.Scale(s, 4); f(b, *a); b.m = o
def cut(b, q, skin, meat, k=1.):      # 둥근 단면: 껍질, 펜 선, 속살
    xt(b, [(q, -.003), (q, .004)], skin, 1); xt(b, [(q*.88, -.005), (q*.88, .002)], INK); xt(b, [(q*.8, -.0075), (q*.8, 0)], meat, k)
def dots(b, q, c, n=6, d=.014):
    for i in range(n): t = i*2.4+.4; w = q*.66*math.sqrt((i+.35)/n); o = b.m.copy(); b.m = o @ T((0, w*math.cos(t), w*math.sin(t))); xt(b, [(d, -.0105), (d, -.004)], c, 1, 7); b.m = o
def ropes(b, X, q, c=ROPE): [xt(b, [(q(x)+.003, x-.006), (q(x)+.003, x+.006)], c) for x in X]
def loaf(b, c, meat, L=.42, q=.1, k=1.): xt(b, [(q, 0), (q, L*.72), (q*.86, L*.9), (q*.5, L)], c, k); cut(b, q, c, meat)
# A: 모양 하나. 재료의 색만 입힌다
def one(b, c, q): loaf(b, c, LIGHT(c), .42, q)
def LIGHT(h, t=.45): return ''.join('%02X' % round(int(h[i:i+2], 16)*(1-t)+255*t) for i in (0, 2, 4))
# B: 무리마다 모양 하나(여섯). 재료의 색만 입힌다
def f_meat(b, c, r): xt(b, [(.1, 0), (.1, .14), (.088, .24), (.055, .33), (.022, .36)], c); xt(b, [(.02, .35), (.02, .4)], FAT, 1, 10); xt(b, [(.032, .395), (.032, .42)], FAT, 1, 10); cut(b, .1, c, LIGHT(c)); on(b, 0, .015, .01, lambda b: xt(b, [(.02, -.011), (.02, -.004)], FAT, 1, 10))
def f_stick(b, c, r):
    for y, z in ((-.052, -.045), (.052, -.045), (0, .045)): on(b, 0, y, z, lambda b: (xt(b, [(.052, 0), (.052, .36), (.03, .41), (.012, .42)], c, 1, 12), cut(b, .052, c, LIGHT(c))))
def f_block(b, c, r): b.box(.21, 0, -.09, .42, .19, .18, c, 1, .012); b.box(-.001, 0, -.078, .006, .166, .156, INK, 1, 0); b.box(-.003, 0, -.07, .006, .15, .14, LIGHT(c), 1, 0)
def f_long(b, c, r): xt(b, [(.066, 0), (.074, .1), (.072, .26), (.05, .37), (.018, .42)], c); cut(b, .066, c, LIGHT(c))
def f_round(b, c, r):
    ballx(b, .25, .078, c); half(b, .078, .11, c); cut(b, .078, c, LIGHT(c))
def f_leaf(b, c, r): cabbage(b, c, LIGHT(c, .5), LIGHT(c, .75))
def ballx(b, x, q, c, k=1., L=None, n=16): L = L or q; xt(b, [(q*math.sin(t), x-L*math.cos(t)) for t in (.3, .8, 1.3, 1.84, 2.34, 2.84)], c, k, n)
def half(b, q, L, c, k=1., n=16): xt(b, [(q*math.cos(t), L*math.sin(t)) for t in (0, .35, .75, 1.1, 1.4)], c, k, n)      # 단면이 있는 반쪽
def cabbage(b, c1, c2, c3):      # 둥근 양상추 둘. 앞의 것은 잘려 겹겹의 속이 보인다
    n = 27
    def frill(X, c, k=1., p=0, w=.09): v = [(x, q*(1+w*math.cos(9*TAU*i/n+p))*math.cos(TAU*i/n), q*(1+w*math.cos(9*TAU*i/n+p))*math.sin(TAU*i/n)) for x, q in X for i in range(n)]; h = len(X); b.add(v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(h-1) for i in range(n)]+[tuple(range(n))[::-1], tuple((h-1)*n+i for i in range(n))], c, k)
    frill([(0, .084), (.06, .08), (.105, .055), (.12, .02)], c1); frill([(-.004, .074), (.002, .074)], INK); frill([(-.007, .068), (0, .068)], c3); frill([(-.0095, .046), (0, .046)], c2, 1, 1, .14); frill([(-.012, .026), (0, .026)], c3, 1, 2, .14)
    frill([(.15, .03), (.17, .066), (.23, .086), (.285, .078), (.3, .06)], c1); frill([(.2, .03), (.215, .074), (.262, .082), (.31, .062), (.335, .02)], c2, 1, 1.4, .12)
def calyx(b, x, q, c=LEAF, n=5):      # 위(+z)에 얹은 꼭지
    for i in range(n): t = TAU*i/n; b.rod((x, 0, q), (x+q*.62*math.cos(t), q*.62*math.sin(t), q*.86), .011, c, .8, 5)
    b.rod((x, 0, q*.95), (x, 0, q*1.3), .009, c, .7, 5)
FAMILY = {'통고기': f_meat, '소시지': f_stick, '네모': f_block, '긴 야채': f_long, '둥근 야채': f_round, '잎': f_leaf}

# C: 재료마다 제 모양과 제 색
TURK, TURKC, CHIC, CHICC, GRILL, BEEF, BEEFC, PEP, PEPC, CASE, CHEW, MOZ, FISH, BELLY, TUNC, EGG, YOLK, ONI, ONIC, CUCC, PIC, PICC, BELL, JAL, OLI, AVO, AVOC, PIT, AMER, SMOKE = map(ic, ('D59A52', 'F7E3C4', 'E8B469', 'FBEBD0', '7A4524', '8A4030', 'DB7468', 'D2492E', 'E8694A', 'E3CDBB', 'B5342A', 'FBF6EA', '6D8291', 'D9DEDC', 'D58E78', 'FFF9EC', 'FFB52E', 'B583B4', 'F5EAF4', 'D6EBA4', '7F8F2E', 'C3C86A', '3F9A3A', '4C9A2F', '7C8A2C', '4E7A32', 'DDE58C', '8A5A34', 'FFBE3D', '9A4A36'))
def ham(b, r): f_meat(b, HAM_, r); xt(b, [(.103, .012), (.103, .03)], FAT); xt(b, [(.08, -.0085), (.08, 0)], HAMCUT); on(b, 0, .015, .01, lambda b: xt(b, [(.02, -.012), (.02, -.004)], FAT, 1, 10))
def turkey(b, r):      # 노릇한 가슴살. 끈으로 묶었다
    q = lambda x: .098 if x < .25 else .09; xt(b, [(.1, 0), (.1, .2), (.092, .3), (.062, .38), (.03, .41)], TURK); cut(b, .1, TURK, TURKC); ropes(b, (.09, .18, .27), lambda x: .1 if x < .25 else .096, FAT)
def chicken(b, r):      # 그릴 자국이 있는 납작한 가슴살 둘
    for y, x0 in ((-.05, 0), (.052, .03)):
        on(b, x0, y, -.035, lambda b: (xt(b, [(.052, 0), (.06, .12), (.055, .24), (.034, .33), (.012, .37)], CHIC, 1, 14), cut(b, .052, CHIC, CHICC), [b.box(.06+.075*i, 0, .046-.004*i, .02, .075-.006*i, .018, GRILL, 1, .003) for i in range(4)]))
def beef(b, r): xt(b, [(.1, 0), (.102, .3), (.08, .39), (.05, .42)], BEEF); cut(b, .1, BEEF, BEEFC); ropes(b, (.075, .16, .245, .33), lambda x: .1, FAT)
def bacon(b, r):
    for i, (z, h, c) in enumerate(((-.095, .055, SMOKE), (-.04, .03, FAT), (-.01, .045, SMOKE), (.035, .03, FAT), (.065, .03, SMOKE))): b.box(.21-.004*(i % 2), 0, z, .42, .2-.008*(i % 2), h, c, 1, .005)
def pepperoni(b, r):
    for y, z in ((-.05, -.05), (.05, -.05), (0, .035)): on(b, 0, y, z, lambda b: (xt(b, [(.05, 0), (.05, .34), (.03, .39), (.01, .42)], PEP, 1, 12), cut(b, .05, PEP, PEPC), dots(b, .05, FAT, 4, .009)))
def salami(b, r): xt(b, [(.088, 0), (.09, .3), (.065, .37), (.02, .39)], CASE); cut(b, .088, CASE, CHEW); dots(b, .088, FAT, 8, .011); ropes(b, (.08, .17, .26), lambda x: .089, CHEW); xt(b, [(.012, .38), (.02, .42)], CHEW, 1, 8)
def american(b, r):      # 겹겹이 쌓은 얇은 장
    b.box(.21, 0, -.085, .4, .178, .16, INK, 1, 0); [b.box(.21+.004*(-1)**i, .003*(-1)**i, -.09+.036*i, .41, .188, .03, AMER, (1, 1.04, .97)[i % 3], .004) for i in range(5)]
def cheddar(b, r):      # 겉이 붉은 세모 조각
    P = ((0, -.095, -.095), (0, .095, -.095), (0, .095, .06), (0, -.095, .06)); L = .42
    for g, x0, x1, c in ((0, 0, L, RIND), (-.014, -.004, .05, CHED)): h = .165+g; b.box((x0+x1)/2, 0, -.095-g*.5, x1-x0, .19+g, h, c, 1, .008)
    b.box(.2, 0, .066, .38, .16, .01, CHED, 1, .003)      # 윗면. 구멍은 스위스 치즈의 것이라 넣지 않는다
def mozza(b, r): [ballx(b, x, q, MOZ, 1) for x, q in ((.32, .088),)]; half(b, .095, .2, MOZ); cut(b, .095, MOZ, ic('FFFDF2')); xt(b, [(.05, .225), (.05, .238)], ROPE)
def tuna(b, r):      # 옆으로 누운 생선 토막. 위에서 등과 배, 꼬리지느러미가 보인다
    o = b.m.copy(); b.m = o @ T((0, 0, -.015)) @ Matrix.Diagonal((1, 1, .8, 1)); xt(b, [(.1, 0), (.098, .1), (.075, .22), (.036, .32), (.026, .35)], FISH); cut(b, .1, FISH, TUNC); xt(b, [(.024, -.0095), (.024, -.002)], FAT, 1, 8)
    b.add([(x, y, z) for z in (.02, .084) for x, y in ((.01, .035), (.12, .03), (.28, .008), (.2, .07), (.1, .092), (.01, .094))], [(0, 1, 2, 3, 4, 5)[::-1], tuple(range(6, 12))]+[(i, (i+1) % 6, 6+(i+1) % 6, 6+i) for i in range(6)], BELLY); b.m = o
    for P, z in ((((.31, 0), (.42, .1), (.385, 0), (.42, -.1)), 0), (((.1, -.085), (.22, -.13), (.2, -.06)), 0)): n = len(P); b.add([(x, y, z+h) for h in (-.022, .006) for x, y in P], [tuple(range(n))[::-1], tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], FISH, .8)
def eggs(b, r):      # 삶은 달걀. 앞의 것은 잘려 노른자가 보인다
    for y, x0 in ((-.05, 0), (.05, 0)): on(b, x0, y, -.04, lambda b: (half(b, .052, .1, EGG, 1, 14), xt(b, [(.053, -.003), (.053, .003)], INK, 1, 14), xt(b, [(.048, -.006), (.048, 0)], EGG, 1, 14), xt(b, [(.028, -.011), (.028, -.004)], YOLK, 1, 12)))
    [on(b, x, y, z, lambda b: ballx(b, 0, .05, EGG, k, .066, 14)) for x, y, z, k in ((.19, -.05, -.045, .97), (.2, .05, -.045, 1), (.11, 0, .04, 1), (.32, 0, -.045, .97))]
def lettuce(b, r): cabbage(b, LEAF, LEAF2, 'F0F5C8')
def tomato(b, r): half(b, .08, .12, TOM); cut(b, .08, TOM, ic('F47A5E')); [on(b, 0, .036*math.cos(t), .036*math.sin(t), lambda b: xt(b, [(.014, -.0105), (.014, -.004)], ic('F9C25C'), 1, 7)) for t in (.5, 2.6, 4.7)]; ballx(b, .25, .08, TOM, .97); calyx(b, .25, .078)
def onion(b, r): half(b, .08, .12, ONI); cut(b, .08, ONI, ONIC); xt(b, [(.042, -.0095), (.042, -.002)], ONI, 1, 14); xt(b, [(.034, -.0115), (.034, -.003)], ONIC, 1, 14); xt(b, [(.03, .162), (.075, .2), (.08, .25), (.06, .31), (.02, .35), (.012, .42)], ONI, 1.04)
def cucumber(b, r): xt(b, [(.066, 0), (.07, .12), (.066, .32), (.045, .39), (.015, .42)], CUC); cut(b, .066, CUC, CUCC); [on(b, 0, .03*math.cos(TAU*i/6), .03*math.sin(TAU*i/6), lambda b: xt(b, [(.0075, -.0105), (.0075, -.004)], LEAF, 1, 7)) for i in range(6)]; [b.rod((.03, .068*math.cos(t), .068*math.sin(t)), (.33, .066*math.cos(t), .066*math.sin(t)), .006, CUCC, .85, 5) for t in (.7, 1.57, 2.44)]
def pickle(b, r):      # 짧고 오돌토돌한 오이 셋
    for y, z, L in ((-.045, -.04, .36), (.045, -.04, .33), (0, .035, .3)): on(b, 0, y, z, lambda b: (xt(b, [(.04, 0), (.047, .1), (.044, L*.7), (.028, L*.92), (.01, L)], PIC, 1, 10), cut(b, .04, PIC, PICC), [b.turn(.05+.06*i, .02*(-1)**i, [(.008, .037), (.0085, .044), (.004, .0515)], PIC, 1.15, 6) for i in range(4)]))
def lobes(b, X, c, k=1., n=24, m=4): v = [(x, q*(1+.12*math.cos(m*TAU*i/n))*math.cos(TAU*i/n), q*(1+.12*math.cos(m*TAU*i/n))*math.sin(TAU*i/n)) for x, q in X for i in range(n)]; h = len(X); b.add(v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(h-1) for i in range(n)]+[tuple(range(n))[::-1], tuple((h-1)*n+i for i in range(n))], c, k)
def pepper(b, r): lobes(b, [(0, .076), (.12, .08), (.24, .076), (.31, .05), (.3, .02)], BELL); lobes(b, [(-.004, .064), (.003, .064)], INK); lobes(b, [(-.007, .058), (0, .058)], CUCC); lobes(b, [(-.0095, .046), (0, .046)], BELL, .62); b.rod((.29, 0, 0), (.4, 0, .03), .014, LEAF, .75, 6)
def jalapeno(b, r):
    for y, z, L in ((-.042, -.03, .35), (.042, -.035, .37), (.0, .035, .33)): on(b, 0, y, z, lambda b: (xt(b, [(.034, 0), (.042, .1), (.044, L*.6), (.036, L*.84), (.012, L*.88)], JAL, 1, 10), cut(b, .034, JAL, CUCC), b.rod((L*.86, 0, 0), (L*.86+.06, 0, .012), .008, BOARD, .85, 5)))
def olives(b, r):
    for i, (x, y, z) in enumerate([(.045+.085*i, (j-.5)*.082, -.043) for i in range(4) for j in (0, 1)]+[(.09+.09*i, 0, .025) for i in range(3)]): on(b, x, y, z, lambda b: (ballx(b, 0, .042, OLI, r.choice([.93, 1, 1.07]), .047, 8), xt(b, [(.014, -.05), (.014, -.043)], TOM, 1, 6)))
def avocado(b, r): xt(b, [(.078, 0), (.08, .06), (.07, .14), (.045, .2), (.02, .22)], AVO); cut(b, .078, AVO, AVOC); half(b, .034, -.02, PIT, 1, 12); on(b, .33, 0, -.004, lambda b: xt(b, [(.03, -.1), (.07, -.055), (.076, 0), (.058, .055), (.03, .085), (.01, .09)], AVO, 1.06))
# 이름: (C의 모양, 무리, 지금 게임의 덩어리 색, 자리)
FOODS = {'Ham': (ham, '햄', '통고기', 'E88D92'), 'Turkey': (turkey, '칠면조', '통고기', 'E9CFA8'), 'Chicken': (chicken, '닭고기', '통고기', 'E8C08A'), 'RoastBeef': (beef, '로스트비프', '통고기', '9A4A3A'),
         'Bacon': (bacon, '베이컨', '네모', 'B5453A'), 'Pepperoni': (pepperoni, '페퍼로니', '소시지', 'C43C2C'), 'Salami': (salami, '살라미', '소시지', 'A83A3A'), 'Tuna': (tuna, '참치', '통고기', 'C98A72'),
         'American': (american, '아메리칸', '네모', 'F7B733'), 'Cheddar': (cheddar, '체다', '네모', 'F39A2B'), 'Mozzarella': (mozza, '모차렐라', '네모', 'F6EFDC'), 'EggMayo': (eggs, '에그마요', '둥근 야채', 'F5E08A'),
         'Lettuce': (lettuce, '양상추', '잎', '8FD04A'), 'Tomato': (tomato, '토마토', '둥근 야채', 'D8362A'), 'Onion': (onion, '양파', '둥근 야채', 'E9D6E6'), 'Cucumber': (cucumber, '오이', '긴 야채', '6FAE45'),
         'Pickle': (pickle, '피클', '긴 야채', '8A9A35'), 'GreenPepper': (pepper, '피망', '둥근 야채', '3F9A3A'), 'Jalapeno': (jalapeno, '할라피뇨', '긴 야채', '4F9A30'), 'Olive': (olives, '올리브', '둥근 야채', '6A7A2C'), 'Avocado': (avocado, '아보카도', '둥근 야채', '9CC05A')}
MEATS = list(FOODS)[:12]; SAUCE = {'Mayo': ('마요네즈', 'F8F0D2'), 'SweetChilli': ('스위트칠리', 'D8421F'), 'HoneyMustard': ('허니머스터드', 'E6A91F')}
def chunk(k, name, b=None, r=None):
    b = b or V(); r = r or random.Random(3); f, _, fam, c = FOODS[name]; meat = name in MEATS
    if k == 'A': one(b, ic(c), .1 if meat else .08)
    elif k == 'B':
        s = 1 if fam in ('통고기', '소시지', '네모') or not meat else 1.25; o = b.m.copy(); b.m = o @ Matrix.Diagonal((1, s, s, 1)); FAMILY[fam](b, ic(c), r); b.m = o
    else: f(b, r)
    return b
def jar(k, sauce, b=None, s=None): b, s = b or V(), s or V(); s.sauce = (ic(SAUCE[sauce][1]), 1); JAR[k](b, s, random.Random(3)); return b, s
def ware(table, k, kind): b = V(); table[k](b, random.Random(3), kind); return b
