# 진열대에 올릴 재료 덩어리와 팁 항아리 후보. 색은 게임의 재료 아이콘, 항아리는 UI_TipJarIcon에 맞춘다. 판 높이 0.9, 물건은 0.55보다 낮고 앞쪽에 둔다 (더 높거나 뒤면 천막에 가린다)
import math, random
import numpy as np
from mathutils import Matrix, Vector
from village import V, WOOD, FRAME, BOARD, DARK, IRON, TAU
FOOD = {**WOOD, 'long': .03, 'short': .1, 'crack': 0, 'thick': .009}; Z = .9
def ic(h, lit=(1.4, 1.28, 1.1)):      # 아이콘의 색이 게임 빛(Lit)을 받은 뒤에 나오도록 되돌린 바탕색
    L = [(int(h[i:i+2], 16)/255)**2.2/l for i, l in zip((0, 2, 4), lit)]; return ''.join('%02X' % round(255*min(1, v)**(1/2.2)) for v in L)
HAM, HAMCUT, FAT, LEAF, LEAF2, TOM, CHED, RIND, SAL, SALCUT, CUC, GLASS, GOLD, LID, PAPER = map(ic, ('DB727A', 'FBA9AC', 'FFE3DA', '7CC22A', 'B4E552', 'E03A2C', 'FFAA45', 'E8801F', 'B23A30', 'DE5F50', '3C9A40', 'D0E6E3', 'FFD465', 'A97038', 'FFF0D0'))
INK = '2A1A12'      # 게임의 외곽선은 얕은 턱에 나오지 않아, 조금 큰 어두운 판을 뒤에 대어 펜 선을 낸다
def ball(b, x, y, z, r, c, k=1., sq=1.): b.turn(x, y, [(r*math.sin(t), z-r*sq*math.cos(t)) for t in (.3, .85, 1.57, 2.25, 2.85)], c, k, 14)
xt = lambda b, prof, c, k=1., n=16: b.turn(0, 0, prof, c, k, n, axis='x')
# 물건 하나하나: 바닥이 z=0
def ham(b, r):
    o = b.m.copy(); b.m = o @ Matrix.Translation((0, 0, .215)); xt(b, [(.2, -.3), (.22, -.24), (.225, -.05), (.195, .12), (.11, .25), (.05, .3)], HAM, 1, 18)
    xt(b, [(.193, -.31), (.193, -.28)], FAT, 1, 18); xt(b, [(.162, -.318), (.162, -.28)], HAMCUT, 1, 18); xt(b, [(.036, -.326), (.036, -.28)], FAT, 1, 10); xt(b, [(.034, .25), (.034, .4)], FAT, .95, 10); xt(b, [(.03, .38), (.055, .4), (.055, .43), (.03, .45)], FAT, 1, 10); b.m = o
def cheese(b, r, wedge=True):
    a0, a1 = math.radians(118), math.radians(118+305); b.stone(.29, .262, 0, .2, a0, a1, RIND, 1, .012, 18); b.stone(.268, .008, .002, .203, a0, a1, CHED, 1, .004, 18)
def slab(b, r): b.stone(.27, .008, 0, .2, -.42, .42, CHED, 1, .004, 3); b.stone(.292, .264, 0, .2, -.42, .42, RIND, 1, .01, 3)
def salami(b, r, l=.3):
    o = b.m.copy(); b.m = o @ Matrix.Translation((0, 0, .088)); xt(b, [(.078, -l), (.086, -l+.04), (.086, l-.05), (.05, l)], SAL, 1, 14); xt(b, [(.072, -l-.008), (.072, -l+.02)], SALCUT, 1, 14); xt(b, [(.02, l-.01), (.02, l+.05)], FAT, .95, 8)
    for i in range(7): t, q = i*2.4, .012+.0075*i; b.m = o @ Matrix.Translation((0, q*math.cos(t), .088+q*math.sin(t))); xt(b, [(.0095, -l-.013), (.0095, -l+.01)], FAT, 1, 6)
    b.m = o @ Matrix.Translation((0, 0, .088)); [xt(b, [(.09, x-.008), (.09, x+.008)], FAT, .95, 14) for x in (-l*.45, l*.05, l*.55)]; b.m = o
def lettuce(b, r, s=1.):      # 겉잎이 물결치는 통 양상추
    n = 28; p = r.uniform(0, 6)
    def cup(prof, c, k, w, m):
        v = [((q*(1+w*f*math.cos(m*t+p)))*math.cos(t)*s, (q*(1+w*f*math.cos(m*t+p)))*math.sin(t)*s, (z+.02*f*math.sin(m*t+p+1))*s) for q, z, f in prof for t in np.linspace(0, TAU, n, False)]; h = len(prof)
        b.add(v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(h-1) for i in range(n)]+[tuple(range(n))[::-1], tuple((h-1)*n+i for i in range(n))], c, k)
    cup([(.09, 0, 0), (.19, .06, .3), (.235, .17, .8), (.25, .235, 1), (.205, .235, 1), (.15, .13, .3)], LEAF, r.choice([.94, 1, 1.04]), .1, 7); cup([(.12, .08, 0), (.185, .17, .5), (.18, .26, .8), (.125, .32, .6), (.05, .34, 0)], LEAF2, r.choice([.96, 1]), .09, 5)
    cup([(.262, .214, 1), (.262, .222, 1)], INK, 1, .1, 7); cup([(.199, .2, .6), (.199, .208, .6)], INK, 1, .09, 5)
def tomato(b, r, q=.115):
    ball(b, 0, 0, q*.86, q, TOM, r.choice([.94, 1, 1.05]), .86); o = b.m.copy(); g = o.to_3x3().inverted() @ Vector((0, math.cos(math.radians(55)), math.sin(math.radians(55))))      # 마을 카메라를 보는 둥근 판
    b.m = o @ Matrix.Translation((0, 0, q*.86)) @ g.to_track_quat('Z', 'Y').to_matrix().to_4x4(); b.turn(0, 0, [(q*.965+.008, -.004), (q*.965+.008, .004)], INK, 1, 16); b.m = o; n = 10; P = [((.062 if i % 2 == 0 else .018)*math.cos(TAU*i/n), (.062 if i % 2 == 0 else .018)*math.sin(TAU*i/n)) for i in range(n)]
    b.add([(x, y, z) for z in (q*1.62, q*1.62+.022) for x, y in P], [tuple(range(n))[::-1], tuple(range(n, 2*n))]+[(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], LEAF, .8)
def cucumber(b, r): o = b.m.copy(); b.m = o @ Matrix.Translation((0, 0, .062)); xt(b, [(.025, -.25), (.055, -.2), (.064, -.06), (.062, .1), (.05, .2), (.02, .25)], CUC, r.choice([.9, 1, 1.08]), 12); b.m = o
def jar(b, r):      # UI_TipJarIcon과 같은 항아리: 하늘색 유리, 갈색 뚜껑, 동전 딱지
    b.turn(0, 0, [(.165, 0), (.2, .035), (.2, .225)], GOLD, .82, 20); b.turn(0, 0, [(.2, .226), (.2, .29), (.135, .38)], GLASS, 1, 20); b.turn(0, 0, [(.15, .375), (.162, .385), (.162, .455), (.15, .465)], LID, 1, 20); o = b.m.copy()
    def coin(a, z, x, q, c, k): b.m = o @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((0, 0, z)); xt(b, [(q, x-.03), (q, x)], c, k, 12)
    for j, z in enumerate((.075, .165)): [coin(TAU*(i+j*.5)/9, z, .209-.004*(i % 2), .05, GOLD, r.choice([1, 1.06])) for i in range(9)]
    b.m = o; b.box(0, .2, .07, .17, .05, .14, PAPER, 1, .006); coin(math.pi/2, .14, .234, .04, GOLD, .9); b.m = o
# 담는 것
def crate(b, w, d, h, r):
    b.box(0, 0, 0, w-.05, d-.05, .05, DARK, 1, 0)
    for s in (-1, 1):
        for j in range(2): b.box(0, s*(d/2-.02), .01+h/2*j, w, .04, h/2-.014, FRAME, r.choice([.98, 1.08])); b.box(s*(w/2-.02), 0, .01+h/2*j, .04, d-.085, h/2-.014, FRAME, .95)
def basket(b, q, r):
    b.turn(0, 0, [(q*.78, 0), (q*.97, .15), (q*1.05, .155), (q*1.05, .205), (q*.94, .205), (q*.74, .06)], 'B98A4C', 1, 20)
    for i in range(14): t = TAU*i/14; b.rod((q*.8*math.cos(t), q*.8*math.sin(t), .01), (q*.985*math.cos(t), q*.985*math.sin(t), .155), .016, '9A6E38', 1, 6)
def plank(b, w, d): b.box(0, 0, 0, w, d, .045, FRAME, 1.12, .015); b.box(0, 0, .004, w+.026, d+.026, .02, INK, 1, .004)
def heap(b, base, f, pts, r, **k):
    for x, y, z, rz in pts: b.m = base @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, 'Z'); f(b, r, **k)
def at(x, y, z=Z, rx=0, s=1., rz=0): return Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rx), 4, 'X') @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Scale(s, 4)
def on(b, M, f, *a, **k): b.m = M; f(b, *a, **k); b.m = Matrix()
JAR = (2.12, .16)
TOMS = [(-.32+.21*i+.03*(j % 2), -.2+.2*j, .06, 40*i) for i in range(4) for j in range(3)]+[(-.2+.21*i, -.1+.2*j, .19, 70*i) for i in range(3) for j in range(2)]
def goods_A(w, f, r):      # 상자와 도마: 채소는 상자 둘, 고기와 치즈는 도마 하나
    for x, g, P, k in ((1.13, lettuce, [(-.27, -.13, .05, 0), (.0, .13, .05, 0), (.27, -.13, .05, 0), (-.27, .17, .05, 0), (.28, .17, .05, 0), (.0, -.17, .1, 0)], dict(s=.8)), (-.12, tomato, TOMS, {})): M = at(x, .1, Z+.05, -7); on(w, M, crate, 1.02, .78, .22, r); heap(f, M, g, P, r, **k)
    on(w, at(-1.6, .1), plank, 1.62, .8); on(f, at(-1.22, .06, Z+.045, 0, 1.12, -58), ham, r); on(f, at(-1.98, .02, Z+.045, 0, 1.08), cheese, r)
def goods_B(w, f, r):      # 둥근 바구니와 큰 덩어리
    for x, g, P, k in ((1.28, lettuce, [(-.17, -.08, .08, 0), (.17, -.08, .08, 0), (0, .17, .1, 0)], dict(s=.88)), (.33, tomato, [(.23*math.cos(t), .23*math.sin(t), .08, 0) for t in np.arange(6)*TAU/6]+[(0, 0, .1, 0)]+[(.12*math.cos(t), .12*math.sin(t), .21, 0) for t in np.arange(3)*TAU/3+.5], {}), (-2.05, cucumber, [(-.0, -.2+.13*i, .1, 6*i-8) for i in range(4)]+[(0, -.12+.13*i, .2, 8-7*i) for i in range(3)], {})): M = at(x, .1); on(w, M, basket, .43, r); heap(f, M, g, P, r, **k)
    on(w, at(-.86, .1), plank, 1.3, .8); on(f, at(-.55, .04, Z+.045, 0, 1.12, -58), ham, r); on(f, at(-1.2, .02, Z+.045, 0, 1.), cheese, r)
def goods_C(w, f, r):      # 두 단 상자 여섯: 뒤에 고기와 치즈, 앞에 채소
    w.box(-.42, -.12, Z, 3.9, .4, .08, FRAME, .85)
    X = (.95, -.42, -1.79); back = ((ham, [(-.3, -.03, .05, -68), (.27, -.03, .05, -68)], .82), (cheese, [(-.3, -.02, .06, 0), (.3, -.02, .06, 20)], .82), (salami, [(-.3, 0, .05, -72), (-.1, 0, .05, -76), (.1, 0, .05, -80), (.3, 0, .05, -84)], .85)); front = ((lettuce, [(-.38, 0, .05, 0), (0, 0, .05, 0), (.38, 0, .05, 0)], .82), (tomato, [(-.42+.21*i, -.1+.2*j, .05, 30*i) for i in range(5) for j in range(2)]+[(-.3+.21*i, 0, .16, 50*i) for i in range(4)], .95), (cucumber, [(-.24+.5*i, -.12+.12*j, .05, 3*j-3) for i in range(2) for j in range(3)]+[(0, -.05+.12*j, .15, 5-8*j) for j in range(2)], .9))
    for row, y, z, d in ((back, -.1, Z+.1, .42), (front, .33, Z+.02, .42)):
        for x, (g, P, s) in zip(X, row): M = at(x, y, z, -8); on(w, M, crate, 1.28, d, .17, r); heap(f, M, lambda b, r, g=g, s=s: (setattr(b, 'm', b.m @ Matrix.Scale(s, 4)), g(b, r)), P, r)
def goods_final(w, f, r):      # 확정(A). 진열대의 왼쪽 3분의 1은 팁 항아리와 앞으로 팔 물건의 자리로 비운다
    for x, g, P, k in ((.3, lettuce, [(-.27, -.13, .05, 0), (.0, .13, .05, 0), (.27, -.13, .05, 0), (-.27, .17, .05, 0), (.28, .17, .05, 0), (.0, -.17, .1, 0)], dict(s=.8)), (-.8, tomato, TOMS, {})): M = at(x, .1, Z+.05, -7); on(w, M, crate, 1.02, .78, .22, r); heap(f, M, g, P, r, **k)
    on(w, at(-1.93, .1), plank, 1.16, .8); on(f, at(-1.66, .06, Z+.045, 0, 1.05, -58), ham, r); on(f, at(-2.21, .02, Z+.045, 0, .95), cheese, r)
def final(): w, f = V(), V(); goods_final(w, f, random.Random(4)); w.m = f.m = Matrix(); return w, f
KINDS = {'A': goods_A, 'B': goods_B, 'C': goods_C}
def make(k): w, f = V(), V(); r = random.Random(4); KINDS[k](w, f, r); on(f, at(*JAR, s=1.12), jar, r); w.m = f.m = Matrix(); return w, f
