# 마을(1번 우물 광장)의 우물·진열대 후보와 자리만 잡는 소품. 가운데가 원점, 앞면이 +y (Unity의 -z, 카메라 쪽). 칠하기는 가게펜선/ink_atlas
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '바테이블'))
from bar import Bar, ink, BOARD, FRAME, DARK, STONE, IRON
RED, CREAM, ROPE, WATER, WATER2, SLATE, GREEN = 'C24A38', 'EFE4CC', 'C9A469', '3E8C93', '6DB7B4', '6E8090', '5E8C4A'
TAU = 2*math.pi

class V(Bar):
    def __init__(s): super().__init__(); s.m = Matrix()
    def add(s, v, f, c, k=1.0): super().add([s.m @ Vector(p) for p in v], f, c, k)
    def at(s, x=0, y=0, z=0, rx=0, ry=0, rz=0):      # 다음 모양들을 놓을 자리와 기울기(도)
        s.m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(ry), 4, 'Y') @ Matrix.Rotation(math.radians(rx), 4, 'X'); return s
    def stone(s, ro, ri, z0, z1, a0, a1, c, k, e=.03, n=2):      # 둥근 테두리의 돌 하나
        sec = [(ro, z0), (ro, z1-e), (ro-e, z1), (ri+e, z1), (ri, z1-e), (ri, z0)]; m = len(sec); v = []
        for i in range(n+1): t = a0 + (a1-a0)*i/n; v += [(r*math.cos(t), r*math.sin(t), z) for r, z in sec]
        s.add(v, [(i*m+j, i*m+(j+1) % m, (i+1)*m+(j+1) % m, (i+1)*m+j) for i in range(n) for j in range(m)] + [tuple(range(m)), tuple(n*m+j for j in range(m))[::-1]], c, k)
    def disc(s, r, z, c, k=1.0, n=28, h=.02): s.turn(0, 0, [(r, z-h), (r, z)], c, k, n)
    def rod(s, a, b, r, c, k=1.0, n=8):              # a에서 b까지 둥근 막대
        a, b = Vector(a), Vector(b); d = b-a; o = s.m.copy(); s.m = o @ Matrix.Translation(a) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); s.turn(0, 0, [(r, 0), (r, d.length)], c, k, n); s.m = o
    def ball(s, x, y, z, r, c, k=1.0, sq=1.0):
        s.turn(x, y, [(r*math.sin(t), z - r*sq*math.cos(t)) for t in (.35, .9, 1.57, 2.25, 2.8)], c, k, 12)

# ---------------- 우물 셋 (둘레 반지름 1.15, 턱 높이 0.85) ----------------
def ring(b, r, R=1.15, rows=2, n=11, h=.72, cap=True):
    b.turn(0, 0, [(R-.05, 0), (R-.05, h), (R-.3, h), (R-.3, 0)], STONE, .45, 28)
    for j in range(rows):
        for i in range(n):
            t = TAU*(i + j*.5 + r.uniform(-.03, .03))/n; b.stone(R + r.uniform(-.015, .015), R-.33, j*h/rows, (j+1)*h/rows - .015, t+.012, t + TAU*.985/n - .012, STONE, r.choice([.88, .95, 1, 1.05]))
    if cap:
        for i in range(9): t = TAU*i/9; b.stone(R+.06, R-.36, h, h+.13, t+.012, t+TAU/9-.012, STONE, r.choice([1.08, 1.13, 1.18]), .035)
    water(b, R-.3)
def water(b, r):
    b.disc(r, .5, WATER, 1, 28); b.at(-.12, .1); b.disc(r*.62, .515, WATER2, 1, 20); b.at()
def bucket(b, x, y, z, s=1.0):
    b.at(x, y, z); b.turn(0, 0, [(.13*s, 0), (.17*s, .3*s), (.145*s, .3*s), (.12*s, .06*s)], FRAME, 1, 12)
    for h in (.06, .22): b.turn(0, 0, [((.135+h*.13)*s+.008, h*s), ((.143+h*.13)*s+.008, (h+.045)*s)], IRON, 1, 12)
    b.rod((-.16*s, 0, .29*s), (0, 0, .5*s), .012, IRON); b.rod((.16*s, 0, .29*s), (0, 0, .5*s), .012, IRON); b.at()
def shingles(b, r, w, run, pitch, ridge, rows, cols, c):      # 앞뒤로 내려오는 널지붕. ridge = 마루 높이
    for s in (1, -1):
        L = run/math.cos(math.radians(pitch)); d = L/rows
        b.at(0, 0, ridge, 0, 0, 0 if s > 0 else 180); b.m = b.m @ Matrix.Rotation(math.radians(-pitch), 4, 'X'); b.box(0, L/2, -.05, w-.04, L-.04, .04, DARK, .8, 0)
        for j in range(rows):
            x = -w/2 - (j % 2)*w/cols/2
            while x < w/2 - .02:
                a, z = max(x, -w/2), min(x + w/cols, w/2); x += w/cols
                if z - a > .05: b.box((a+z)/2, d*(j+.55), -.008 + r.uniform(0, .008), z-a-.014, d*1.08, .035, c, r.choice([.88, .95, 1, 1.06]), 0)
    b.at(); b.box(0, 0, ridge-.03, w+.08, .16, .09, DARK, 1.05)
def well_A(b, r):      # 지붕 우물
    ring(b, r)
    for s in (-1, 1): b.box(s*.98, 0, .8, .17, .17, 1.62, FRAME, .85); b.box(s*.98, 0, 2.28, .13, 1.0, .12, FRAME, .8)
    b.rod((-1.0, 0, 1.75), (1.0, 0, 1.75), .075, FRAME, 1.05); b.rod((-.22, 0, 1.75), (.22, 0, 1.75), .12, ROPE); b.rod((1.0, 0, 1.75), (1.22, 0, 1.75), .03, IRON); b.rod((1.22, 0, 1.75), (1.22, .16, 1.5), .03, IRON)
    b.rod((0, .1, 1.35), (0, .1, 1.75), .018, ROPE); bucket(b, 0, .1, .86)
    shingles(b, r, 2.75, .78, 40, 2.98, 3, 7, 'A5563C')
def well_B(b, r):      # 들보 우물: 지붕 없이 물이 다 보인다
    ring(b, r)
    for s in (-1, 1):
        b.box(s*1.0, 0, .8, .2, .2, 1.55, FRAME, .85); b.rod((s*.98, 0, 1.85), (s*.55, 0, 2.3), .055, FRAME, .8)
    b.box(0, 0, 2.28, 2.75, .22, .2, FRAME, .95, .025)
    b.rod((0, 0, 2.28), (0, 0, 2.12), .025, IRON); b.rod((0, -.05, 2.02), (0, .05, 2.02), .15, DARK, 1.1, 14); b.rod((0, -.06, 2.02), (0, .06, 2.02), .05, IRON)
    b.rod((-.14, 0, 1.2), (-.14, 0, 2.02), .018, ROPE); bucket(b, -.14, 0, .72); b.rod((.14, 0, 2.02), (.98, .12, 1.15), .018, ROPE); b.rod((.98, .13, 1.0), (.98, .13, 1.25), .06, ROPE)
def well_C(b, r):      # 지렛대 우물: 여덟모 돌 우물 옆에서 긴 장대로 물을 긷는다
    n = 8; R = 1.18; h = .7; b.turn(0, 0, [(R-.06, 0), (R-.06, h), (R-.3, h), (R-.3, 0)], STONE, .45, n, TAU/16, TAU/16+TAU-1e-3)
    for i in range(n):
        for j in range(2): t = TAU*(i+.5)/n; b.stone(R, R-.33, j*h/2, (j+1)*h/2-.015, t+.012, t+TAU/n-.012, STONE, r.choice([.88, .95, 1, 1.05]), .03, 1)
        t = TAU*(i+.5)/n; b.stone(R+.1, R-.36, h, h+.16, t+.008, t+TAU/n-.008, STONE, r.choice([1.08, 1.13, 1.18]), .04, 1)
    water(b, R-.36)
    x, z = 1.75, 2.05; b.rod((x, -.2, 0), (x, -.2, z), .1, FRAME, .85, 8)
    for s in (-1, 1): b.rod((x, -.2, z-.05), (x, -.2+s*.17, z+.28), .06, FRAME, .85, 6)
    d = Vector((-1, 0, .42)).normalized(); o = Vector((x, -.2, z+.1)); tip, end = o + d*2.0, o - d*1.05
    b.rod(tip, end, .062, FRAME, 1.08); b.rod(o - d*.72, o - d*1.02, .19, STONE, .95, 9); b.rod((tip.x, -.2, 1.35), tip, .018, ROPE); bucket(b, tip.x, -.2, .9)

# ---------------- 진열대 셋 (너비 5.2, 판 높이 0.9, 물건 자리 x -1.6·0·1.6은 같다) ----------------
def goods(b, r):       # 임시 물건: 팁 항아리와 채소 상자 둘
    b.at(1.6, .14, .92); b.turn(0, 0, [(.2, 0), (.25, .06), (.25, .36), (.17, .46)], 'BFD9D6', 1, 14); b.turn(0, 0, [(.255, .04), (.255, .22)], 'E3B23C', 1, 14); b.turn(0, 0, [(.2, .46), (.2, .54)], FRAME, 1, 14)
    for x, c in ((0, 'C9473A'), (-1.6, '7FA84A')):
        b.at(x, .12, .92); b.box(0, 0, 0, .95, .62, .06, DARK)
        for s in (-1, 1): b.box(0, s*.31, 0, 1.0, .04, .22, FRAME, 1.05); b.box(s*.48, 0, 0, .04, .6, .22, FRAME, .95)
        for i in range(4):
            for j in range(3): b.ball(-.33+i*.22, -.19+j*.19, .2 + r.uniform(0, .03), .115, c, r.choice([.92, 1, 1.07]))
    b.at()
def top(b, w, y0, y1, z, n=3):
    d = (y1-y0)/n; b.box(0, (y0+y1)/2, z-.075, w-.06, y1-y0-.03, .055, DARK, 1, 0)
    for i in range(n):
        c = r0.uniform(-w*.2, w*.2)
        for a, e in ((-w/2, c), (c, w/2)): b.box((a+e)/2, y0+d*(i+.5), z-.07, e-a-.014, d-.014, .08, BOARD, r0.choice([.95, 1, 1.04]))
r0 = random.Random(9)
def counter(b, r, w=5.2):
    top(b, w, -.52, .55, .9); b.box(0, .42, .08, w-.3, .02, .76, DARK, .6, 0); n = 22; p = (w-.3)/n
    for i in range(n): b.box(-w/2+.15+p*(i+.5), .44, .1, p-.016, .04, .72, FRAME, r.choice([.9, 1, 1.06]))
    for x in (-w/2+.12, -w/6, w/6, w/2-.12): b.box(x, .46, 0, .13, .1, .84, FRAME, .82)
    for x in (-w/2+.12, w/2-.12): b.box(x, -.42, 0, .13, .13, .84, FRAME, .82); b.box(x, 0, .3, .05, .8, .5, FRAME, .95)
def awning(b, c, w, y0, z0, y1, z1, n, c1, c2):      # 천막: 카메라 쪽 끝 y0에서 뒤로 올라가는 줄무늬와 물결 끝단
    p = w/n; L = math.hypot(y1-y0, z1-z0); a = math.degrees(math.atan2(z1-z0, y0-y1))
    for i in range(n):
        x = -w/2 + p*(i+.5); k = c1 if i % 2 else c2; c.at(x, (y0+y1)/2, (z0+z1)/2, -a); c.box(0, 0, -.02, p-.004, L, .045, k, 1, 0); c.at()
        v = [(x-p/2+.002, z0+.02), (x+p/2-.002, z0+.02)] + [(x + math.cos(t)*(p/2-.002), z0 - .1 - math.sin(t)*.13) for t in np.linspace(0, math.pi, 7)]; m = len(v)
        c.add([(q[0], y0+.03*s, q[1]) for s in (0, 1) for q in v], [tuple(range(m)), tuple(range(m, 2*m))[::-1]] + [(j, (j+1) % m, m+(j+1) % m, m+j) for j in range(m)], k, .96)
def stall_A(b, c, r, items=True):      # 줄무늬 천막: 기둥 넷 안에 진열대가 들어간다. 천막이 판을 다 덮되, 앞 끝을 높여 위에서 물건이 보인다
    counter(b, r); items and goods(b, r); f, k = .5, -1.3
    for s in (-1, 1): b.box(s*2.69, k, 0, .13, .13, 3.21, FRAME, .85); b.box(s*2.69, f, 0, .13, .13, 2.68, FRAME, .85); b.rod((s*2.69, f, 2.62), (s*2.69, k, 3.17), .05, FRAME, .8)
    b.box(0, k, 3.1, 5.4, .1, .1, FRAME, .85); b.box(0, f, 2.57, 5.4, .1, .1, FRAME, .85)
    awning(b, c, 5.8, .6, 2.7, -1.5, 3.34, 11, CREAM, RED)
def stall_B(b, c, r):      # 손수레: 큰 바퀴와 손잡이, 짧은 천막
    goods(b, r); top(b, 4.9, -.52, .52, .9)
    for s in (-1, 1):
        for j in range(2): b.box(0, s*.5, .5+.18*j, 4.7, .05, .165, FRAME, r.choice([.92, 1.02]))
        b.box(s*2.33, 0, .5, .05, .95, .35, FRAME, .9)
        for x in (-1.55, 1.55):
            b.at(x, s*.66, .5, 90); b.stone(.5, .39, -.045, .045, 0, TAU-1e-4, FRAME, .85, .01, 20); b.turn(0, 0, [(.11, -.08), (.11, .08)], DARK, 1.1, 10); b.at()
            for i in range(4): t = math.pi*i/4 + .3; q = Vector((math.cos(t), 0, math.sin(t)))*.42; o = Vector((x, s*.66, .5)); b.rod(o-q, o+q, .032, FRAME, 1.05, 6)
        b.rod((2.3, s*.36, .62), (3.35, s*.36, .78), .05, FRAME, .95)
        b.box(s*2.2, -.46, .5, .1, .1, 1.94, FRAME, .85); b.box(s*2.2, -1.15, 1.95, .1, .1, .82, FRAME, .85); b.rod((s*2.2, -.46, 1.55), (s*2.2, -1.15, 2.0), .045, FRAME, .8)
    b.rod((3.3, -.45, .775), (3.3, .45, .775), .045, FRAME, .95)
    awning(b, c, 4.9, -.36, 2.45, -1.45, 2.98, 9, CREAM, GREEN)
def stall_C(b, c, r):      # 나무 오두막: 널지붕과 뒷벽 선반
    counter(b, r); goods(b, r); w = 5.2; n = 20; p = (w-.2)/n
    for i in range(n): b.box(-w/2+.1+p*(i+.5), -1.7, .1, p-.016, .05, 2.45, FRAME, r.choice([.8, .87, .92]))
    b.box(0, -1.74, .1, w-.2, .02, 2.4, DARK, .6, 0)
    for s in (-1, 1): b.box(s*2.5, -1.68, 0, .16, .16, 2.75, FRAME, .8); b.box(s*2.5, -.62, 0, .14, .14, 2.3, FRAME, .8); b.rod((s*2.5, -.62, 2.25), (s*2.5, -1.68, 2.75), .05, FRAME, .8)
    b.box(0, -1.45, 1.45, w-.3, .42, .06, BOARD, .92)
    for i, x in enumerate(np.linspace(-2.1, 2.1, 8)): b.at(x, -1.45, 1.51); b.turn(0, 0, [(.13, 0), (.16, .08), (.14, .26), (.08, .32)], ('B7694A', '7C8E97', 'D0B07A')[i % 3], 1, 10)
    b.at(0, -1.2, 2.64, -23); L = 1.6
    b.box(0, 0, -.05, w+.3, L, .05, DARK, .8, 0)
    for j in range(4):
        q = 13; x = -(w+.4)/2 - (j % 2)*.215
        while x < (w+.4)/2-.02: a, z = max(x, -(w+.4)/2), min(x+.431, (w+.4)/2); x += .431; (z-a > .05) and b.box((a+z)/2, -L/2+.41*(j+.5), r.uniform(0, .01), z-a-.014, .44, .04, '8A5A3C', r.choice([.88, .95, 1, 1.06]), 0)
    b.at()

# ---------------- 자리만 잡는 단순한 소품과 집 ----------------
def bench(b, r):
    for i in range(3): b.box(0, -.18+.18*i, .42, 2.2, .165, .07, FRAME, r.choice([.95, 1.05]))
    for s in (-1, 1): b.box(s*.85, 0, 0, .12, .46, .42, FRAME, .82)
def lamp(b, r):
    b.box(0, 0, 0, .34, .34, .16, STONE); b.box(0, 0, .1, .13, .13, 2.5, FRAME, .82); b.box(0, 0, 2.6, .34, .34, .05, IRON); b.box(0, 0, 2.65, .25, .25, .34, 'DDB066')
    for x in (-.13, .13):
        for y in (-.13, .13): b.box(x, y, 2.63, .035, .035, .37, IRON)
    b.turn(0, 0, [(.27, 2.99), (.05, 3.2)], IRON, 1, 4, TAU/8, TAU/8+TAU-1e-3)
def fence(b, r, w=5.6):
    n = round(w/1.4)
    for h in (.35, .68): b.box(0, 0, h, w, .06, .13, FRAME, r.choice([.95, 1.05]))
    for i in range(n+1): b.box(-w/2+w*i/n, 0, 0, .15, .15, .98, FRAME, .85)
def barrel(b, r):      # 판자는 두께가 있는 닫힌 모양이어야 한다. 얇은 면으로 두면 게임에서 안팎이 뒤집혀 까맣게 나온다
    R = lambda q: .33+.08*math.sin(math.pi*q); T = (0, .25, .5, .75, 1)
    for i in range(12):
        a0, a1 = TAU*i/12+.02, TAU*(i+1)/12-.02; v = [(q*math.cos(a), q*math.sin(a), .95*h) for h in T for q, a in ((R(h), a0), (R(h), a1), (R(h)-.05, a1), (R(h)-.05, a0))]
        b.add(v, [(4*k+m, 4*k+(m+1) % 4, 4*k+4+(m+1) % 4, 4*k+4+m) for k in range(4) for m in range(4)] + [(3, 2, 1, 0), (16, 17, 18, 19)], FRAME, r.choice([.92, 1, 1.07]))
    b.turn(0, 0, [(.27, .02), (.37, .47), (.3, .88)], DARK, .9, 16)
    for h in (.16, .8): b.turn(0, 0, [(R(h)-.03, .95*h-.03), (R(h)+.014, .95*h-.03), (R(h)+.014, .95*h+.03), (R(h)-.03, .95*h+.03)], IRON, 1.1, 18)
def crate(b, r, s=.8):
    b.box(0, 0, .03, s-.06, s-.06, s-.06, DARK, .9, 0)
    for z in range(4): [b.box(0, y*(s/2-.02), .02+z*s/4, s, .04, s/4-.02, FRAME, r.choice([.95, 1.05])) or b.box(y*(s/2-.02), 0, .02+z*s/4, .04, s-.08, s/4-.02, FRAME, .95) for y in (-1, 1)]
    for i in range(4): b.box(-s/2+s/4*(i+.5), 0, s-.01, s/4-.02, s, .04, BOARD, .9)
def house(b, r, w=6, h=3.1, roof=RED, wall='D8CDB6', door=.5, wins=(.22, .78), sign=False):      # 자리만 보는 임시 앞면
    b.box(0, -2.4, 0, w, 4.8, h, wall, 1, 0); b.box(0, 0, 0, w+.08, .12, .35, STONE); n = max(3, round(w/1.6))
    for i in range(n+1): b.box(-w/2+w*i/n, .04, .35, .18, .1, h-.35, FRAME, .75)
    b.box(0, .05, 1.35, w, .1, .15, FRAME, .75); b.box(0, .05, h-.2, w, .12, .2, FRAME, .75)
    for t in wins: x = w*(t-.5); b.box(x, .08, .95, 1.3, .1, 1.25, FRAME, .7); b.box(x, .12, 1.05, 1.04, .06, 1.05, '51707E', 1, 0); b.box(x, .16, 1.05, .07, .04, 1.05, FRAME, .7); b.box(x, .16, 1.54, 1.04, .04, .07, FRAME, .7)
    x = w*(door-.5); b.box(x, .08, 0, 1.45, .12, 2.35, FRAME, .7); [b.box(x-.45+.3*i, .15, .02, .285, .06, 2.15, FRAME, 1.1) for i in range(4)]
    # 박공(옆의 세모 벽)과 뒤쪽 지붕
    b.add([(s*w/2, y, z) for s in (-1, 1) for y, z in ((0, h), (-4.8, h), (-2.4, h+1.75))], [(0, 1, 2), (3, 5, 4), (0, 2, 5, 3), (1, 4, 5, 2), (0, 3, 4, 1)], wall, 1)
    a, L = 37, 3.45; b.at(0, -5.12, h-.2, a); b.box(0, L/2, -.06, w+.5, L, .11, roof, .95, 0)
    b.at(0, .32, h-.2, -a); q = round(w/.62)
    b.box(0, -L/2, -.06, w+.5, L, .06, DARK, .8, 0)
    for j in range(6):
        e = (w+.56)/q; x = -(w+.56)/2 - (j % 2)*e/2
        while x < (w+.56)/2-.02: u, v = max(x, -(w+.56)/2), min(x+e, (w+.56)/2); x += e; (v-u > .06) and b.box((u+v)/2, -L/6*(j+.5), r.uniform(0, .015), v-u-.02, L/6*1.07, .05, roof, r.choice([.88, .95, 1, 1.05]), 0)
    b.at()
    if sign: b.box(0, .45, h-.1, 4.6, .12, 1.05, DARK, 1.1); b.box(0, .5, h, 4.4, .1, .85, RED)
def cobbles(b, r, rx=12.2, rz=6.3, cy=.7):      # 광장 돌바닥. 크기가 고르지 않은 돌
    k = .82; j = -9
    while j*k < 9:
        x = -14 - r.random()
        while x < 14:
            w = r.uniform(.75, 1.5); X, Y = x+w/2, j*k
            if (X/rx)**2 + (Y/rz)**2 < 1 + r.uniform(-.05, .05): b.box(X, Y+cy, -.05, w-.045, k-.045, .07, 'B3AA96', r.choice([.93, .98, 1, 1.05]), .02)
            x += w
        j += 1

WOOD = dict(long=.2, short=.32, crack=.16, thick=.013, seam=lambda b: b*np.array([.62, .57, .54]), tone=lambda c, *a: c)
CLOTH = {**WOOD, 'long': .035, 'short': .05, 'crack': 0}; FAR = {**WOOD, 'long': .1, 'short': .12, 'crack': .05, 'thick': .018}
def bake(b, name, size=2048, style=WOOD, kind='prop'):
    o = b.mesh(name); me = o.data; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(50), island_margin=.0012); bpy.ops.object.mode_set(mode='OBJECT')
    me.calc_loop_triangles(); col = np.array([b.c[t.polygon_index] for t in me.loop_triangles]); co = np.array([v.co for v in me.vertices]); tri = ink.raster(me, co, 1024)[0]
    flat = np.zeros((1024, 1024, 4), np.float32); flat[..., 3] = 1; flat[tri >= 0, :3] = col[tri[tri >= 0]]; i = bpy.data.images.new(name+'_flat', 1024, 1024); i.pixels.foreach_set(flat.ravel()); i.update()
    im = ink.repaint(o, i, style, kind, size, seed=sum(map(ord, name))); print('RESULT', name, '삼각형', len(me.loop_triangles), flush=True); return o, im
WELL = {'A': well_A, 'B': well_B, 'C': well_C}; STALL = {'A': stall_A, 'B': stall_B, 'C': stall_C}
