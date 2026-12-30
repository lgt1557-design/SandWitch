# 목수의 목공대 셋, 직원 알림판 셋. 가운데가 원점, 앞면(카메라 쪽)이 +y, 화면 왼쪽이 +x. 도구는 마을/village
import sys, os, math; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '마을'))
from mathutils import Matrix, Vector
from village import V, TAU, BOARD, FRAME, DARK, STONE, IRON, CREAM, ROPE, RED, GREEN, shingles
STEEL, SHINY, INK, PALE, CURL, PAPER, YELLOW, ROSE, BLUE, HARE, SHELL = '8E9AA3', 'C3CDD2', '1C130E', 'E6C98F', 'F3DDA6', 'F8F0DC', 'F4D67E', 'EFB7A2', '4F7FA8', 'D9B48A', '6E9A4C'
T = Matrix.Translation; R = lambda a, x: Matrix.Rotation(math.radians(a), 4, x)
UP = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))      # 납작한 모양을 세운다: 두께가 앞(+y)으로

def poly(b, P, z0, z1, c, k=1.0): n = len(P); b.add([(x, y, z) for z in (z0, z1) for x, y in P], [tuple(range(n))[::-1], tuple(range(n, 2*n))] + [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], c, k)
def oval(x, y, rx, ry, n=16, a=0): a = math.radians(a); return [(x + rx*math.cos(t)*math.cos(a) - ry*math.sin(t)*math.sin(a), y + rx*math.cos(t)*math.sin(a) + ry*math.sin(t)*math.cos(a)) for t in (TAU*i/n for i in range(n))]
def leg(b, p, q, w=.09, k=.85): b.rod(p, q, w*.62, FRAME, k, 6)

# ---------------- 연장 (멀리서 보이게 실제보다 크게) ----------------
def saw(b, M, L=.86, n=9, back=True):      # 손톱: 손잡이는 +x 끝, 날은 -y 쪽
    b.m = M; w0, w1 = .25, .12; low = lambda t: -w0 + (w0-w1)*t
    teeth = [q for i in range(n) for q in ((-L*i/n, low(i/n)), (-L*(i+.5)/n, low((i+.5)/n)-.045))]
    back and poly(b, [(.02, .015), (-L-.015, .015), (-L-.015, -w1-.035), (.02, -w0-.05)], -.012, 0, INK); poly(b, [(0, 0), (0, -w0)] + teeth[1:] + [(-L, -w1), (-L, 0)], .001, .026, STEEL, 1.06)
    poly(b, [(-.03, -.012), (-L+.02, -.012), (-L+.02, -.035), (-.03, -.045)], .02, .031, SHINY, 1.1)
    for P in ([(-.05, .02), (.03, .05), (.24, .03), (.24, -.05), (.03, -.045)], [(-.05, -.2), (.03, -.19), (.24, -.24), (.24, -.31), (-.05, -.28)], [(.15, .03), (.24, .03), (.24, -.31), (.15, -.29)], [(-.07, .02), (.02, .04), (.02, -.28), (-.07, -.28)]): poly(b, P, -.02, .06, 'B5532F', 1)
    b.at()
def plane(b, M):      # 대패: 앞 손잡이는 둥글고 뒤는 뿔처럼 선다
    b.m = M; b.box(0, 0, 0, .52, .18, .13, 'B5532F', .95, .02); b.box(0, 0, -.004, .54, .2, .02, INK, 1, .004); b.box(.02, 0, .125, .2, .13, .012, INK, 1, 0); b.ball(.18, 0, .18, .055, DARK, 1.15)
    b.m = M @ T((-.02, 0, .11)) @ R(35, 'Y'); b.box(0, 0, 0, .035, .11, .2, SHINY, 1, .006); b.m = M @ T((-.18, 0, .1)) @ R(-18, 'Y'); b.box(0, 0, 0, .07, .06, .17, DARK, 1.15, .02); b.at()
def curl(b, r, x, y, z, s=1.0):      # 돌돌 말린 대팻밥
    b.m = T((x, y, z+.055*s)) @ R(r.uniform(0, 360), 'Z') @ R(90, 'X'); a = r.uniform(0, 6); b.stone(.06*s, .038*s, -.045*s, .045*s, a, a+5.1, CURL, r.choice([.94, 1, 1.05]), .004, 9); b.at()
def mallet(b, M): b.m = M; b.rod((0, 0, 0), (0, 0, .4), .024, PALE, .95); b.box(0, 0, .34, .3, .15, .16, FRAME, .9, .02); b.at()
def boards(b, r, x, y, L, n, w=.2, z=0, turn=90):      # 쌓아 둔 널빤지. 어긋나게
    for j in range(n):
        for i in range(2): b.m = T((x, y, z)) @ R(turn + r.uniform(-2.5, 2.5), 'Z'); b.box(r.uniform(-.05, .05), (i-.5)*(w+.02), .02+j*.082, L*r.uniform(.94, 1.03), w, .07, (BOARD, PALE)[(i+j) % 2], r.choice([.95, 1, 1.04])); b.m = T((x, y, z)) @ R(turn, 'Z')
        b.box(0, 0, .0+j*.082, L*.86, 2*w-.03, .024, DARK, .8, 0)
    b.at()
def chair(b, r, M, done=True, cushion=None):      # 앉는 높이 0.5. 앞이 +y. 덜 만든 것은 앞다리 하나와 등받이 살이 비어 있다
    c = FRAME if done else PALE
    for x in (-.23, .23):
        for y in (-.2, .2):
            b.m = M; (done or not (x < 0 and y > 0)) and b.box(x, y, 0, .085, .085, .46, c, .88)
        b.box(x, -.215, .5, .08, .075, .6, c, .92); b.box(x, 0, .2, .05, .36, .05, c, .85)
    for i in range(3): b.box(-.19+.19*i, 0, .45, .18, .54, .065, c, r.choice([.97, 1.04, 1]))
    b.box(0, 0, .445, .54, .5, .03, DARK, .9, 0)
    for z in ((.68, .9) if done else (.9,)): b.box(0, -.215, z, .54, .06, .13, c, 1.03, .015)
    if cushion: b.box(0, .02, .51, .46, .42, .09, cushion, 1, .035)
    b.at()
def bench(b, r, x, w, d=.82, h=.8, planks=True):      # 두꺼운 판의 목공대. 앞 왼쪽에 바이스
    for i in range(3): b.box(x, (i-1)*d/3, h-.11, w-.01, d/3-.014, .11, BOARD, (.96, 1.03, 1)[i])
    b.box(x, 0, h-.1, w-.05, d-.05, .06, DARK, 1, 0)
    for s in (-1, 1):
        for t in (-1, 1): b.box(x+s*(w/2-.13), t*(d/2-.12), 0, .14, .14, h-.1, FRAME, .85)
        b.box(x+s*(w/2-.13), 0, .18, .08, d-.3, .1, FRAME, .8)
    b.box(x, 0, .22, w-.3, d-.26, .05, FRAME, .95); b.box(x, d/2-.1, h-.24, w-.36, .05, .13, FRAME, .95)
    if planks: [b.box(x+r.uniform(-.04, .04), -.2+.2*i, .27, w-.42, .17, .08, PALE, r.choice([.95, 1.03])) for i in range(3)]
    v = x+w/2-.36; b.box(v, d/2+.1, h-.27, .36, .08, .25, FRAME, 1.05, .02); b.rod((v, d/2-.05, h-.16), (v, d/2+.24, h-.16), .03, STEEL); b.rod((v-.15, d/2+.22, h-.16), (v+.15, d/2+.22, h-.16), .02, PALE)

# ---------------- 목공대 셋 (막는 너비 2.4 안팎) ----------------
def bench_A(b, r):      # 목공대: 톱, 대패와 대팻밥, 옆에 만들던 의자
    bench(b, r, -.3, 1.66); h = .8
    b.m = T((-.05, .2, h)) @ R(6, 'Z'); b.box(0, 0, .004, 1.0, .2, .055, PALE, 1.08); b.box(0, 0, 0, 1.02, .22, .012, INK, 1, 0); b.at(); plane(b, T((-.12, .2, h+.06)) @ R(6, 'Z'))
    saw(b, T((-.08, -.1, h+.022)) @ R(3, 'Z') @ T((.12, 0, 0)), .82); [curl(b, r, *p) for p in ((.32, .26, h+.05), (.46, .1, h), (.44, .33, h, .85), (.3, .66, 0, 1.2), (-.05, .72, 0, 1.05), (.52, .62, 0, 1.1))]
    chair(b, r, T((1.0, .02, 0)) @ R(-14, 'Z'), False); b.m = T((.93, .5, 0)) @ R(24, 'Z'); b.box(0, 0, 0, .56, .1, .06, PALE, 1.02); b.at()
def bench_B(b, r):      # 톱질대: X자 받침에 통나무를 얹고 톱질하는 중. 한쪽 끝은 비버가 갉은 자국. 톱의 옆면이 보이게 비스듬히 놓는다
    c = V(); z = .66; RL = .22
    for x in (-.5, .62):
        for s in (-1, 1): leg(c, (x, s*.4, 0), (x, -s*.3, z+.16), .12, (.85, .95)[s > 0])
    c.box(.06, 0, .3, 1.1, .09, .09, FRAME, .85)
    c.m = T((0, 0, z+.06)) @ R(90, 'Y'); c.turn(0, 0, [(RL-.01, -.7), (RL-.01, .9)], INK, 1, 16)      # 통나무의 축은 x
    for x0, x1 in ((-.72, .09), (.135, .9)):
        a = .3
        for i in range(9): e = TAU/9; c.stone(RL+.02+r.uniform(-.008, .008), RL-.08, x0, x1, a+.018, a+e-.018, '8A5A34', r.choice([.92, 1, 1.08]), .015, 3); a += e
    c.turn(0, 0, [(RL-.02, .88), (RL-.02, .91)], PALE, 1, 16); c.turn(0, 0, [(RL*.5, .91), (RL*.5, .916)], BOARD, .9, 14); c.turn(0, 0, [(.03, -1.06), (.07, -.98), (.13, -.86), (.17, -.72), (RL-.02, -.68)], PALE, 1.03, 9); c.at()
    saw(c, T((.112, .34, z+.42)) @ R(90, 'Z') @ R(90, 'X') @ R(16, 'Z') @ T((0, 0, -.013)), .98, 10, False)
    c.turn(.11, .12, [(.3, 0), (.2, .05), (.06, .11)], CURL, 1, 12); k = len(b.v); M = T((-.22, -.02, 0)) @ R(-36, 'Z'); b.v += [tuple(M @ Vector(p)) for p in c.v]; b.f += [tuple(i+k for i in q) for q in c.f]; b.c += c.c
    [curl(b, r, *p) for p in ((.42, .62, 0, 1.1), (-.2, .8, 0, 1.2), (.1, .74, 0, 1))]
    for x, y, h in ((.86, .46, .24), (1.02, -.02, .4)): b.turn(x, y, [(.21, 0), (.21, h-.02)], '8A5A34', .95, 14); b.turn(x, y, [(.19, h-.03), (.19, h)], PALE, 1, 14); b.turn(x, y, [(.1, h), (.1, h+.006)], BOARD, .9, 12)
    mallet(b, T((1.02, -.02, .48)) @ R(-24, 'Z') @ R(90, 'Y') @ T((0, 0, -.26)))
def bench_C(b, r):      # 가구 파는 목공대: 톱 모양 간판, 방석 놓인 새 의자, 작은 목공대와 세워 둔 널빤지
    bench(b, r, -.46, 1.3, planks=False); h = .8; boards(b, r, -.46, 0, .98, 2, .2, .26, 0)
    saw(b, T((-.36, -.1, h+.022)) @ R(5, 'Z') @ T((.08, 0, 0)), .62, 7); plane(b, T((-.5, .2, h)) @ R(8, 'Z')); [curl(b, r, *p) for p in ((-.1, .27, h), (-.02, .14, h, .85), (.1, .66, 0, 1.1))]
    chair(b, r, T((.86, .22, 0)) @ R(-12, 'Z'), True, RED)
    sign(b, 1.3, -.45)
def sign(b, x, y, z=1.5):      # 둥근 톱 간판. 두 재료 상점의 간판과 같은 모양
    b.box(x, y, 0, .3, .3, .1, STONE, 1, .03); b.box(x, y, 0, .13, .13, z, FRAME, .85); M = T((x, y+.14, z)) @ R(34, 'X') @ UP @ Matrix.Scale(.88, 4)
    b.m = M; b.turn(0, 0, [(.5, -.05), (.5, .035), (.42, .035), (.42, -.05)], FRAME, .9, 24); b.turn(0, 0, [(.43, -.04), (.43, .02)], PAPER, 1, 24)
    saw(b, M @ T((.155, .13, .035)) @ R(12, 'Z'), .5, 6)
def bench_D(b, r):      # 확정(2026-12-30 사용자): B 톱질하는 통나무 + C의 톱 간판. 통나무는 목수에게서 0.1m 앞으로 당긴다
    c = V(); bench_B(c, r); k = len(b.v); b.v += [(x, y+.1, z) for x, y, z in c.v]; b.f += [tuple(i+k for i in q) for q in c.f]; b.c += c.c; sign(b, 1.3, -.45)
# ---------------- 알림판 셋 ----------------
def paper(b, M, u, v, w, h, a=0, c=PAPER, pic=None, pin=RED, n=3):      # 글자 대신 그림과 줄만 있는 종이
    m = M @ T((u, 0, v)) @ R(a, 'Y'); b.m = m; b.box(0, .004, -h/2-.014, w+.028, .012, h+.028, INK, 1, 0); b.box(0, .013, -h/2, w, .014, h, c, 1, 0); b.m = m @ T((0, .02, 0)) @ UP; y = -h/2
    if pic == 'hare':
        g = min(w, h)*.36; e = h*.1
        for s in (-1, 1): poly(b, oval(s*g*.42, e+g*1.02, g*.27, g*.66, 12, -s*10), 0, .006, INK); poly(b, oval(s*g*.42, e+g*1.02, g*.2, g*.58, 12, -s*10), 0, .009, HARE)
        poly(b, oval(0, e, g*.86, g*.72), 0, .010, INK); poly(b, oval(0, e, g*.78, g*.64), 0, .014, HARE, 1.08); [poly(b, oval(s*g*.34, e+g*.05, g*.1, g*.14, 8), 0, .018, INK) for s in (-1, 1)]; poly(b, oval(0, e-g*.22, g*.1, g*.07, 8), 0, .018, 'C4574A')
    elif pic == 'tort':
        g = min(w, h)*.36; e = h*.06; poly(b, oval(g*.98, e+g*.18, g*.42, g*.36), 0, .006, INK); poly(b, oval(g*.98, e+g*.18, g*.35, g*.29), 0, .010, 'A9C46A'); poly(b, oval(g*1.08, e+g*.24, g*.08, g*.1, 8), 0, .014, INK)
        D = [(math.cos(t), math.sin(t)) for t in (math.pi*i/12 for i in range(13))]; [poly(b, [(-g*.25+x*g*q, e-g*.2+y*g*q) for x, y in D], 0, z, cc) for q, z, cc in ((1.0, .012, INK), (.9, .016, SHELL))]
        [poly(b, [(-g*.25+s*g*.5-g*.18, e-g*.5), (-g*.25+s*g*.5+g*.18, e-g*.5), (-g*.25+s*g*.5+g*.18, e-g*.2), (-g*.25+s*g*.5-g*.18, e-g*.2)], 0, .012, 'A9C46A', .95) for s in (-1, 1)]; poly(b, oval(-g*.25, e+g*.16, g*.24, g*.2, 6), 0, .020, 'B9CF7A')
    b.m = m; L = w*.74; q = 2 if pic else n
    for i in range(q): f = L*(1 if i < q-1 else .6); z = y + h*(.12+.11*(q-1-i)) if pic else h*.2 - i*h*.21; b.box((L-f)/2, .029, z-.011, f, .008, .026, '8A6B50', 1, 0)
    b.ball(0, .04, h/2-.035, .032, pin); b.at()
def panel(b, r, M, w, h, n=5):      # 테두리를 두른 널빤지 판. M은 판 아래 가운데
    b.m = M; b.box(0, -.05, .02, w-.04, .03, h-.04, DARK, .8, 0)
    for i in range(n): b.box(0, -.022, h*i/n+.006, w-.02, .044, h/n-.012, 'A66E43', r.choice([.9, .96, 1.02]), .006)
    for z in (0, h): b.box(0, 0, z-.05, w+.14, .1, .1, FRAME, .82, .015)
    for s in (-1, 1): b.box(s*(w/2+.02), 0, 0, .1, .09, h, FRAME, .82, .015)
    b.at()
def board_A(b, r):      # 지붕 있는 게시판. 지붕은 위에서 볼 때 종이를 가리지 않게 뒤로 물린다
    M = T((0, .1, .62)) @ R(18, 'X'); panel(b, r, M, 1.7, 1.12); F = M @ T((0, .002, 0))
    for s in (-1, 1): b.box(s*1.0, -.2, 0, .15, .15, 1.98, FRAME, .85); b.box(s*1.0, -.2, 0, .3, .3, .1, STONE, 1, .03); b.box(s*1.0, -.42, 1.88, .12, .74, .1, FRAME, .8)
    b.box(0, -.46, 1.9, 2.0, .1, .1, FRAME, .85); c = V(); shingles(c, r, 2.3, .3, 34, 2.24, 2, 6, 'A5563C'); k = len(b.v); b.v += [(x, y-.52, z) for x, y, z in c.v]; b.f += [tuple(i+k for i in q) for q in c.f]; b.c += c.c
    paper(b, F, .47, .6, .5, .66, 3, PAPER, 'hare'); paper(b, F, -.12, .56, .5, .62, -4, YELLOW, 'tort', BLUE); paper(b, F, -.6, .74, .32, .38, 5, PAPER, None, GREEN); paper(b, F, -.6, .29, .3, .3, -5, ROSE, None, RED, 2)
def board_B(b, r):      # 비스듬히 눕힌 낮은 판
    M = T((0, .36, .5)) @ R(46, 'X'); panel(b, r, M, 1.9, 1.16); F = M @ T((0, .002, 0))
    for s in (-1, 1): b.box(s*.8, .3, 0, .15, .15, .5, FRAME, .85); b.box(s*.8, -.42, 0, .15, .15, 1.2, FRAME, .85); b.box(s*.8, -.06, .24, .09, .66, .1, FRAME, .8); b.box(s*.8, .3, 0, .28, .28, .08, STONE, 1, .03); b.box(s*.8, -.42, 0, .28, .28, .08, STONE, 1, .03)
    paper(b, F, .55, .59, .56, .74, 3, PAPER, 'hare'); paper(b, F, -.1, .57, .56, .7, -3, YELLOW, 'tort', BLUE); paper(b, F, -.66, .82, .38, .4, 5, PAPER, None, GREEN); paper(b, F, -.66, .33, .36, .32, -5, ROSE, None, RED, 2)
def board_C(b, r):      # 두 쪽 알림판: 한쪽은 서빙, 한쪽은 조리
    b.box(0, -.16, 0, .19, .19, 2.0, FRAME, .85); b.box(0, -.16, 0, .4, .4, .12, STONE, 1, .03); b.ball(0, -.16, 2.07, .12, FRAME, 1.1)
    for s, k, cloth, col, u in ((1, 'hare', RED, PAPER, .02), (-1, 'tort', GREEN, YELLOW, -.02)):
        M = T((0, -.02, .62)) @ R(s*11, 'Z') @ T((s*.64, 0, 0)) @ R(20, 'X'); panel(b, r, M, .98, 1.16); F = M @ T((0, .002, 0)); b.m = M; b.box(0, .05, 1.0, 1.06, .05, .2, cloth, 1, .01)
        for i in range(5): poly_at = M @ T((-.424+.212*i, .05, 1.0)) @ UP; b.m = poly_at; poly(b, [(-.1, .01), (.1, .01), (0, -.12)], -.022, .022, cloth, (1, .92)[i % 2])
        b.at(); paper(b, F, .16*s, .45, .52, .66, 3*s, col, k, (RED, BLUE)[s < 0]); paper(b, F, -.3*s, .57, .26, .32, -5*s, PAPER if s < 0 else ROSE, None, GREEN, 2); paper(b, F, -.3*s, .21, .25, .24, 4*s, YELLOW if s > 0 else PAPER, None, RED, 2)
        q = Vector((s*.95, -.3, 0)); b.box(q.x, q.y, 0, .13, .13, 1.1, FRAME, .85); b.box(q.x, q.y, 0, .27, .27, .08, STONE, 1, .03)
PROP = {'목공대': (bench_A, bench_B, bench_C, bench_D), '알림판': (board_A, board_B, board_C)}
