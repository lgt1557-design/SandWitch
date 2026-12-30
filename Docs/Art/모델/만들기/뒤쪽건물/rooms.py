# 뒤쪽 구역의 칸막이(A·B·C)와 마녀의 방 가구 묶음(A·B·C) 후보. 부품과 칠하기는 마을·침대와 같다
# 가구는 바닥 가운데가 원점이고 앞면이 +y(카메라 쪽), x는 화면의 왼쪽이 +. 칸막이만 Unity 월드 좌표(x, z)를 받아 놓는다
import sys, os, math, random
ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME+'/../마을', ME+'/../잠자리']
from mathutils import Matrix, Vector
from village import V, TAU, BOARD, FRAME, DARK, STONE, IRON, CREAM, ROPE, SLATE
from bed import NAVY, PURPLE, GOLD, WAX, FIRE, RED, YEL, GREEN, BLUE, star, candle, books
PLASTER, GLASS, POTION, LEAF = 'D8CDB6', '9CC7CF', '7FC45A', '5E8C4A'
INK = '2A1A12'

# ---------- 칸막이 ----------
SPLIT, DIV, BACKW, L_, R_ = -14., -12., -4.15, -21.85, -6.15      # 앞뒤 선(z), 두 구역 선(x), 뒷벽, 좌우 벽의 안쪽
GAPS = ((-16.95, -14.35), (-10.35, -7.85)); DOOR = -11.4            # 앞에서 뒤로 가는 두 길(x), 두 구역 사이의 길은 z -14 ~ DOOR
LAMP = (-17.2, -7.6)                                                # 옛 가운데 벽에 걸려 있던 등불 둘의 x. 여기에는 기둥이 있어야 한다
def ub(b, x0, x1, z0, z1, y, h, c, k=1., e=.02): b.box(-(x0+x1)/2, -(z0+z1)/2, y, x1-x0, z1-z0, h, c, k, e)
def runs():      # 벽이 있는 구간: (가로인가, 시작, 끝)
    e = .05; return [(1, L_, GAPS[0][0]-e), (1, GAPS[0][1]+e, GAPS[1][0]-e), (1, GAPS[1][1]+e, R_), (0, DOOR+e, BACKW)]      # 끝은 기둥 속에 묻는다
def seg(b, across, a, c, t, y, h, col, k=1., e=.02):
    if across: ub(b, a, c, SPLIT-t/2, SPLIT+t/2, y, h, col, k, e)
    else: ub(b, DIV-t/2, DIV+t/2, a, c, y, h, col, k, e)
def post(b, x, z, h, w=.24, k=.82): ub(b, x-w/2, x+w/2, z-w/2, z+w/2, 0, h, FRAME, k); ub(b, x-w/2-.03, x+w/2+.03, z-w/2-.03, z+w/2+.03, h-.02, .07, FRAME, .95)
ENDS = [(GAPS[0][0]-.12, SPLIT), (GAPS[0][1]+.12, SPLIT), (GAPS[1][0]-.12, SPLIT), (GAPS[1][1]+.12, SPLIT), (DIV, DOOR+.12)]
def ends(b, h): [post(b, x, z, 2.2 if min(abs(x-q) for q in LAMP) < .3 and z == SPLIT else h) for x, z in ENDS]
def split_A(b, r):      # 가게 앞쪽 테두리와 같은 낮은 턱
    for s, a, c in runs(): seg(b, s, a, c, .26, 0, .35, FRAME, .92)
    ends(b, .75)
def split_B(b, r):      # 기둥과 들보. 바닥에는 아무것도 없다
    H = 2.45; X = [L_+.12]+[e[0] for e in ENDS[:4]]+[DIV, R_-.12]
    for x in X: post(b, x, SPLIT, H, .22)
    for z in (DOOR+.12, -7.8, BACKW-.12): post(b, DIV, z, H, .22)
    seg(b, 1, L_, R_, .2, H, .2, FRAME, .9); seg(b, 0, SPLIT, BACKW, .2, H, .2, FRAME, .9)
    for x in X[1:-1]:
        for s in (-1, 1): b.rod((-x-s*.05, -SPLIT, H-.5), (-x-s*.5, -SPLIT, H+.04), .055, FRAME, .85, 6)
    for z in (DOOR+.12, -7.8):
        for s in (-1, 1): b.rod((-DIV, -z-s*.05, H-.5), (-DIV, -z-s*.5, H+.04), .055, FRAME, .85, 6)
def split_C(b, r):      # 허리 높이의 회벽. 윗면은 물건을 올릴 수 있는 판
    for s, a, c in runs():
        seg(b, s, a, c, .2, 0, .9, PLASTER, 1, 0); seg(b, s, a, c, .26, 0, .16, FRAME, .85); seg(b, s, a, c, .36, .9, .08, BOARD, .92)
        n = max(1, round((c-a)/1.35))
        for i in range(1, n): q = a+(c-a)*i/n; seg(b, s, q-.07, q+.07, .25, .16, .74, FRAME, .88)
    ends(b, 1.12)
SPLITS = {'A': split_A, 'B': split_B, 'C': split_C}

# ---------- 가구 ----------
def cauldron(b, r):      # 돌 위의 가마솥. 초록 물약
    for i in range(7): t = TAU*i/7+.2; b.at(.47*math.cos(t), .47*math.sin(t), 0, 0, 0, math.degrees(t)); b.box(0, 0, 0, .24, .3, .15, STONE, r.choice([.9, 1, 1.08]), .04)
    b.at()
    for i in range(4): t = TAU*i/4+.5; b.rod((.32*math.cos(t), .32*math.sin(t), .06), (.05*math.cos(t+.5), .05*math.sin(t+.5), .13), .05, FRAME, .8)
    b.turn(0, 0, [(.12, .12), (.12, .2), (.03, .3)], 'E8873A', 1.1, 8)
    b.turn(0, 0, [(.2, .2), (.42, .32), (.52, .52), (.5, .72), (.43, .82), (.5, .87), (.5, .92), (.42, .92), (.4, .8)], IRON, 1.1, 22); b.disc(.42, .86, POTION, 1, 22, .03); b.turn(0, 0, [(.525, .5), (.535, .55)], IRON, .8, 22)
    for x, y, q in ((.13, .1, .08), (-.12, .16, .055), (-.05, -.13, .07)): b.ball(x, y, .87, q, POTION, 1.18, .7)
    b.rod((-.12, -.1, .82), (-.42, -.2, 1.4), .028, BOARD, .95)
    for s in (-1, 1): b.turn(s*.53, 0, [(.05, .7), (.05, .76)], IRON, 1.3, 8)
def bottle(b, x, y, z, c, s=1.): b.turn(x, y, [(.05*s, z), (.075*s, z+.03*s), (.07*s, z+.1*s), (.025*s, z+.15*s), (.025*s, z+.2*s)], c, 1, 10); b.turn(x, y, [(.03*s, z+.2*s), (.03*s, z+.235*s)], BOARD, .9, 8)
def shelf(b, r, w=1.5, h=1.75):      # 책장: 책, 물약, 위에 달 장식
    d = .42; b.box(0, -d/2+.02, 0, w, .04, h, DARK, .85, 0)
    for s in (-1, 1): b.box(s*(w/2-.04), 0, 0, .08, d, h, DARK, 1.1)
    rows = (.08, .62, 1.16); b.box(0, 0, h-.03, w+.1, d+.06, .08, DARK, 1.2)
    for z in rows: b.box(0, 0, z-.05, w-.12, d-.02, .05, DARK, 1.15, .006)
    C = [NAVY, PURPLE, RED, GREEN, BLUE, GOLD, CREAM]
    for j, z in enumerate(rows):
        x = -w/2+.13
        while x < w/2-.16:
            if r.random() < .2 and x < w/2-.36: bottle(b, x+.1, .08, z, r.choice([POTION, GLASS, 'D98BB0']), 1.25); x += .24; continue
            t, g = r.uniform(.07, .11), r.uniform(.3, .42); b.box(x+t/2, .06, z, t-.008, .24, g, r.choice(C), r.choice([.95, 1.1]), .008); b.box(x+t/2, .183, z+g*.68, t-.006, .008, .03, GOLD, 1, 0); x += t
    bottle(b, .5, .02, h+.05, POTION, 1.5); books(b, -.4, .02, h+.05, [(PURPLE, 8), (NAVY, -10), (RED, 4)])
def moon(b, R, z, h, c, k=1.):      # 바닥에 눕힌 초승달
    n = 16; a = [math.radians(50+260*i/n) for i in range(n+1)]; O = [(R*math.cos(t), R*math.sin(t)) for t in a]; cx = .5*R; q0, q1 = Vector(O[0]), Vector(O[-1]); rr = (q0-Vector((cx, 0))).length; b0, b1 = math.atan2(q0.y, q0.x-cx), math.atan2(q1.y, q1.x-cx)+TAU
    I = [(cx+rr*math.cos(b0+(b1-b0)*i/n), rr*math.sin(b0+(b1-b0)*i/n)) for i in range(n+1)]
    for i in range(n):
        p = [O[i], O[i+1], I[i+1], I[i]]
        if (Vector(p[0])-Vector(p[3])).length < 1e-4: p = p[:3]
        elif (Vector(p[1])-Vector(p[2])).length < 1e-4: p = [p[0], p[1], p[3]]
        m = len(p); b.add([(x, y, u) for u in (z, z+h) for x, y in p], [tuple(range(m))[::-1], tuple(range(m, 2*m))]+[(j, (j+1) % m, m+(j+1) % m, m+j) for j in range(m)], c, k)
def rug_moon(b, r, R=1.45):      # 둥근 깔개. 높이 0.03m보다 낮아 걸리지 않는다
    b.disc(R, .012, GOLD, .9, 44, .012); b.disc(R-.07, .016, NAVY, 1.15, 44, .01); b.disc(R-.24, .019, GOLD, .9, 44, .01); b.disc(R-.28, .022, NAVY, 1.3, 44, .01); moon(b, .62, .022, .006, GOLD, 1.05)
    for i in range(5): t = math.radians(-50+25*i); star(b, .92*math.cos(t)*R/1.45, .92*math.sin(t)*R/1.45, .012, .11 if i % 2 else .15, GOLD, t)
def rug_soft(b, r):      # 보라 네모 깔개와 술
    w, d = 2.6, 1.8; b.box(0, 0, 0, w, d, .014, PURPLE, 1.1, 0); b.box(0, 0, .002, w-.2, d-.2, .016, CREAM, 1, 0); b.box(0, 0, .004, w-.28, d-.28, .018, PURPLE, 1.35, 0)
    for s in (-1, 1):
        for i in range(15): b.box(s*(w/2+.06), -d/2+.06+(d-.12)*i/14, 0, .13, .05, .01, CREAM, .95, 0)
    for x, y in ((-.8, -.4), (.8, .4), (0, 0), (.75, -.45), (-.75, .45)): star(b, x, y, .008, .2 if x == 0 else .13, YEL, .3)
def desk(b, r):      # 책상과 둥근 의자. 펼친 책, 초, 깃펜
    w, d, h = 1.5, .75, .78
    for sx in (-1, 1): [b.box(sx*(w/2-.08), sy*(d/2-.08), 0, .1, .1, h-.07, DARK, 1.05) for sy in (-1, 1)]
    b.box(0, 0, h-.07, w, d, .07, DARK, 1.35, .015); b.box(0, 0, h-.22, w-.16, d-.14, .15, DARK, 1.1); [b.box(s*.36, d/2-.07, h-.2, .55, .03, .11, DARK, 1.3) or b.ball(s*.36, d/2-.04, h-.145, .025, GOLD) for s in (-1, 1)]
    for s in (-1, 1): b.at(s*.13+.05, .05, h, 0, s*-5); b.box(0, 0, .004, .26, .34, .035, CREAM, 1, .004); [b.box(0, -.1+.06*i, .04, .18, .012, .004, IRON, 1.2, 0) for i in range(4)]
    b.at(); candle(b, .58, -.12, h, .16); bottle(b, -.5, -.1, h, NAVY, .8); b.rod((-.5, -.1, h+.1), (-.62, -.2, h+.42), .012, CREAM); books(b, -.45, .18, h, [(RED, 10), (GREEN, -6)])
    b.at(.1, .78); b.disc(.21, .44, PURPLE, 1.25, 16, .07); b.disc(.2, .37, DARK, 1.1, 16, .05); [b.rod((.15*math.cos(t), .15*math.sin(t), .34), (.2*math.cos(t), .2*math.sin(t), 0), .028, DARK, 1.1) for t in (.5, 2.1, 3.7, 5.2)]; b.at()
def stand(b, r):      # 옷걸이: 마녀 모자와 망토
    b.disc(.26, .06, DARK, 1.1, 14, .06); b.turn(0, 0, [(.04, .05), (.035, 1.75)], DARK, 1.2, 8); b.ball(0, 0, 1.78, .06, GOLD)
    for i in range(4): t = TAU*i/4+.6; b.rod((0, 0, 1.5), (.24*math.cos(t), .24*math.sin(t), 1.63), .02, DARK, 1.2)
    b.at(.24, .16, 1.5, -14, 12); b.turn(0, 0, [(.05, 0), (.33, .01), (.33, .035), (.17, .05), (.15, .16), (.08, .34), (.02, .48)], IRON, .75, 18); b.turn(0, 0, [(.176, .05), (.166, .12)], RED, 1, 18); b.at()
    b.turn(-.14, .1, [(.05, 1.52), (.12, 1.4), (.17, 1.0), (.23, .55), (.2, .54)], NAVY, 1.2, 9); b.turn(-.14, .1, [(.125, 1.38), (.135, 1.32)], GOLD, 1, 9)
def chest(b, r):      # 별 장식 궤짝
    w, d = 1.05, .6; b.box(0, 0, 0, w, d, .42, DARK, 1.2, .015)
    b.turn(0, .4, [(d/2, -w/2), (d/2, w/2)], DARK, 1.4, 16, axis='x')
    for x in (-.36, .36): b.box(x, 0, 0, .09, d+.03, .43, GOLD, .85, .006); b.turn(0, .4, [(d/2+.015, x-.045), (d/2+.015, x+.045)], GOLD, .85, 16, axis='x')
    b.box(0, d/2+.01, .3, .16, .05, .18, GOLD, 1.05)
def telescope(b, r):
    for i in range(3): t = TAU*i/3+.5; b.rod((0, 0, .95), (.42*math.cos(t), .42*math.sin(t), 0), .032, DARK, 1.25)
    b.ball(0, 0, .98, .07, GOLD); b.at(0, 0, 1.05, 0, 35, 40)
    for a, c, q, col in ((-.55, -.1, .075, GOLD), (-.12, .4, .1, NAVY), (.38, .78, .13, NAVY)): b.turn(0, 0, [(q, a), (q, c)], col, 1.15, 14, axis='x')
    for x, q in ((-.12, .112), (.38, .142), (.76, .145)): b.turn(0, 0, [(q, x-.025), (q, x+.025)], GOLD, 1, 14, axis='x')
    b.at()
def globe(b, r):      # 별자리 지구의
    b.disc(.2, .05, DARK, 1.1, 14, .05); b.turn(0, 0, [(.035, .05), (.03, .5)], DARK, 1.2, 8); b.ball(0, 0, .85, .32, NAVY, 1.3)
    b.at(0, 0, .85, 0, 24); b.turn(0, 0, [(.35, -.025), (.38, -.02), (.38, .02), (.35, .025)], GOLD, 1, 24); b.at()
    for t, p in ((1.2, .5), (1.9, .75), (1.55, .15), (.7, .8), (2.4, .3)): q = Vector((math.cos(t)*math.cos(p), math.sin(t)*math.cos(p), math.sin(p))); b.m = Matrix.Translation(Vector((0, 0, .85))+q*.315) @ q.to_track_quat('Z', 'Y').to_matrix().to_4x4(); star(b, 0, 0, 0, .06, YEL)
    b.at()
def cushions(b, r):      # 바닥 방석 둘과 쌓은 책
    for x, y, c in ((-.42, 0, PURPLE), (.42, .1, BLUE)): b.turn(x, y, [(.27, 0), (.36, .06), (.36, .11), (.25, .17), (.03, .15)], c, 1.2, 16); b.ball(x, y, .16, .035, GOLD)
    books(b, 0, -.42, 0, [(NAVY, 5), (RED, -12), (GOLD, 14), (GREEN, -3)])
def plant(b, r):
    b.turn(0, 0, [(.15, 0), (.21, .28), (.23, .28), (.23, .34), (.18, .34)], 'B7694A', 1, 14); b.disc(.18, .31, DARK, .8, 14)
    for i in range(9): t = i*2.4; q = .14+.03*(i % 4); b.rod((0, 0, .3), (q*math.cos(t), q*math.sin(t), .55+.05*(i % 5)), .012, LEAF, .8, 5); b.ball(q*1.25*math.cos(t), q*1.25*math.sin(t), .6+.055*(i % 5), .115, LEAF, r.choice([.95, 1.1, 1.25]), .6)
# 묶음: (만드는 법, 이름, x, z, 돌기). 자리는 보기이고, 실제 배치는 따로 정한다
SETS = {'A': ((shelf, '책장', -10.9, -4.5, 0), (cauldron, '가마솥', -10.6, -7.4, 0), (rug_moon, '달 깔개', -8.6, -8.9, 0), (desk, '책상', -6.65, -7.6, 90)),
        'B': ((desk, '책상', -10.6, -4.75, 0), (rug_soft, '별 깔개', -8.9, -8.4, 0), (stand, '옷걸이', -6.7, -6.5, 0), (chest, '궤짝', -11.35, -7.6, -90), (plant, '화분', -11.4, -9.9, 0)),
        'C': ((shelf, '책장', -10.9, -4.5, 0), (telescope, '망원경', -10.8, -6.9, 0), (globe, '별 지구의', -6.75, -7.5, 0), (rug_moon, '달 깔개', -8.8, -8.9, 0), (cushions, '방석', -8.9, -9.3, 0))}
BED = (-7.8, -5.35)
# 조리 구역에 더하자고 제안하는 둘
def sink(b, r):      # 돌 개수대와 물 펌프. 손질대와 폭과 깊이가 같은 결
    w, d, h = 1.1, .78, .88
    for s in (-1, 1): b.box(0, s*(d/2-.06), 0, w, .12, h, STONE, (.95, 1.05)[s > 0], .02); b.box(s*(w/2-.06), 0, 0, .12, d-.24, h, STONE, 1, .02)
    b.box(0, 0, .5, w-.2, d-.2, .04, STONE, .7, 0); b.box(0, 0, h-.17, w-.2, d-.2, .02, '3E8C93', 1, 0); b.box(.05, .03, h-.152, w*.5, d*.4, .012, '6DB7B4', 1, 0)
    b.rod((.2, -d/2+.06, h), (.2, -d/2+.06, h+.55), .05, IRON, 1.3); b.rod((.2, -d/2+.06, h+.42), (.2, .02, h+.42), .038, IRON, 1.3); b.rod((.2, .02, h+.44), (.2, .02, h+.3), .04, IRON, 1.3); b.rod((.2, -d/2+.06, h+.55), (-.2, -d/2+.06, h+.7), .028, IRON, 1.3)
def sacks(b, r):      # 재료를 쌓아 두는 상자와 자루
    for x, z, a in ((-.28, 0, 0), (-.24, .36, 6)):
        b.at(x, 0, z, 0, 0, a); b.box(0, 0, 0, .66, .56, .33, DARK, 1, 0)
        for s in (-1, 1):
            for j in range(2): b.box(0, s*.285, .01+.17*j, .7, .04, .155, BOARD, r.choice([.85, .95])); b.box(s*.335, 0, .01+.17*j, .04, .54, .155, BOARD, .85)
    b.at(); b.turn(.42, .05, [(.2, 0), (.29, .12), (.28, .34), (.12, .5), (.1, .54), (.16, .62)], 'D8C49A', 1, 12); b.turn(.42, .05, [(.125, .49), (.125, .53)], ROPE, .8, 12)
def make(f, seed=5): b = V(); f(b, random.Random(seed)); b.m = Matrix(); return b
