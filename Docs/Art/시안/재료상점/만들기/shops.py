# 고기상점과 야채상점(A·B·C), 고기 손질대와 야채 손질대(A·B·C)의 모양 후보. 확정한 진열대와 재료의 부품(만들기/마을)을 다시 쓴다
# 가운데가 원점, 앞면이 +y(카메라 쪽). x는 화면의 왼쪽이 + 다. b=나무, c=천, f=음식
import sys, os, math, random
import numpy as np
from mathutils import Matrix, Vector
import village as vg, goods as gd
from village import V, FRAME, BOARD, DARK, STONE, IRON, ROPE, CREAM, RED, GREEN, TAU
from goods import ic, INK, at, on, heap
ONION, ONION2, SKIN, SMEAT, PINK, HERB = map(ic, ('E8A83E', 'B9702A', '9C4A33', 'C2573F', 'F2A7A0', '5E9C3A'))
PLASTER, BRICK, MOSS, STEEL, WHITE = 'D8CDB6', 'A5563C', '6F9A4C', 'A9B4B8', 'EFE7D6'
COL = {'고기': RED, '야채': GREEN}
NO = Matrix()

# ---------- 재료 ----------
def onion(b, r, q=.105):
    b.turn(0, 0, [(q*.35, 0), (q*.9, q*.4), (q, q*.85), (q*.8, q*1.4), (q*.3, q*1.8), (q*.12, q*2.25)], ONION, r.choice([.94, 1, 1.05]), 14)
    b.turn(0, 0, [(q*.3, q*1.75), (q*.34, q*1.8), (q*.14, q*2.3)], ONION2, 1, 8)
def bacon(b, r):      # 통베이컨: 붉은 살과 하얀 기름이 층층이
    for i, (h, c) in enumerate(((.05, SMEAT), (.03, gd.FAT), (.045, SMEAT), (.03, gd.FAT), (.02, SKIN))): z = (0, .05, .08, .125, .155)[i]; b.box(0, 0, z, .52-.01*(i % 2), .27-.01*(i % 2), h, c, 1, .006)
def links(b, r, n=4, l=.2):      # 줄줄이 소시지. 위에서 아래로 매단다
    o = b.m.copy(); z = 0
    for i in range(n): b.m = o @ Matrix.Translation((.035*(-1)**i, 0, z-l*.5)); b.turn(0, 0, [(.018, -l*.5), (.05, -l*.34), (.055, 0), (.05, l*.34), (.018, l*.5)], SMEAT, r.choice([.95, 1.05]), 10); z -= l*.98
    b.m = o
def ham_up(b, r): o = b.m.copy(); b.m = o @ Matrix.Translation((0, .0, 0)) @ Matrix.Rotation(math.radians(-90), 4, 'Y') @ Matrix.Translation((-.44, 0, -.215)); gd.ham(b, r); b.m = o      # 뼈를 위로 매단 햄
def bunch(b, r, c=HERB):      # 매달아 말리는 풀 다발
    b.turn(0, 0, [(.05, 0), (.03, -.08), (.12, -.28), (.17, -.4), (.14, -.43)], c, 1, 7); b.turn(0, 0, [(.035, -.05), (.035, -.09)], ROPE, 1, 9)
def onions_up(b, r):
    b.rod((0, 0, 0), (0, 0, -.55), .012, ROPE)
    o = b.m.copy()
    for i in range(6): t = i*2.3; b.m = o @ Matrix.Translation((.07*math.cos(t), .07*math.sin(t), -.62+.085*i)); onion(b, r, .075)
    b.m = o
def knife(b, l=.34): b.box(l*.35, 0, 0, l*.7, .06, .014, STEEL, 1, .003); b.box(-l*.2, 0, -.004, l*.42, .035, .028, DARK, 1, .006)
def cleaver(b): b.box(.13, .03, 0, .26, .15, .016, STEEL, 1, .003); b.box(-.12, .075, -.004, .26, .04, .03, DARK, 1, .006)

def crate_of(b, f, r, kind, x, y=.1, w=1.02, d=.78, z=.95, tilt=-7):
    M = at(x, y, z, tilt); on(b, M, gd.crate, w, d, .22, r); nx = max(2, round(w/.34))
    if kind == 'lettuce': heap(f, M, gd.lettuce, [((i-(nx-1)/2)*w*.29, (j-.5)*.31, .05+.03*((i+j) % 2), 0) for i in range(nx) for j in range(2)], r, s=.8)
    else:
        g, s = (gd.tomato, .21) if kind == 'tomato' else (onion, .2); n = int((w-.16)/s)
        heap(f, M, g, [((i-(n-1)/2)*s, -.2+.2*j, .06, 40*i) for i in range(n) for j in range(3)]+[((i-(n-2)/2)*s, -.1+.2*j, .06+s*.62, 70*i) for i in range(n-1) for j in range(2)], r)
def board_of(b, f, r, x, w, items, y=.1, z=.9):
    on(b, at(x, y, z), gd.plank, w, .8)
    for g, dx, dy, s, rz in items: on(f, at(x+dx, y+dy, z+.045, 0, s, rz), g, r)
def goods(b, f, r, kind, w, jar=False):      # 판 위의 재료. jar면 오른쪽(화면) 끝을 물건 자리로 비운다
    if kind == '야채':
        a, e = w/2-.2, -w/2+(1.5 if jar else .2); n = 3 if a-e > 2.4 else 2; p = (a-e)/n
        for i, k in enumerate(('lettuce', 'tomato', 'onion')[:n]): crate_of(b, f, r, k, a-p*(i+.5), w=p-.1)
    else:
        a = w-.5
        if w > 3: board_of(b, f, r, a*.27, a*.44, ((gd.ham, .32, -.02, 1.1, -58), (gd.ham, -.3, -.02, 1., -62))); board_of(b, f, r, -a*.25, a*.46, ((gd.cheese, .5, -.02, 1.02, 0), (bacon, -.1, .02, 1.05, 78), (gd.salami, -.42, -.0, 1.05, -72), (gd.salami, -.62, -.0, 1.05, -78)))
        else: board_of(b, f, r, 0, a, ((gd.ham, a*.3, -.02, 1.05, -58), (gd.cheese, -a*.02, -.02, .95, 0), (bacon, -a*.33, .02, 1., 78)))

# ---------- 간판: 카메라 쪽으로 눕힌 둥근 나무판에 큰 재료 하나 ----------
def emblem(b, f, r, kind, x, y, z, s=1.):
    M = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(-35), 4, 'X') @ Matrix.Scale(s, 4); b.m = M
    b.turn(0, 0, [(.6, -.05), (.68, -.02), (.68, .06), (.6, .08)], DARK, 1.1, 26); b.disc(.57, .1, CREAM, 1, 26, .05); b.m = NO
    if kind == '고기': f.m = M @ Matrix.Translation((.04, .23, .1)) @ Matrix.Rotation(math.radians(28), 4, 'Z') @ Matrix.Scale(1.28, 4) @ Matrix.Rotation(math.radians(90), 4, 'X'); gd.ham(f, r)
    else: f.m = M @ Matrix.Translation((0, 0, .09)) @ Matrix.Scale(1.75, 4); gd.lettuce(f, r)
    f.m = NO

# ---------- 상점 ----------
def awn(b, c, w, col):
    f, k = .5, -1.3; h = w/2+.09
    for s in (-1, 1): b.box(s*h, k, 0, .13, .13, 3.21, FRAME, .85); b.box(s*h, f, 0, .13, .13, 2.68, FRAME, .85); b.rod((s*h, f, 2.62), (s*h, k, 3.17), .05, FRAME, .8)
    b.box(0, k, 3.1, w+.2, .1, .1, FRAME, .85); b.box(0, f, 2.57, w+.2, .1, .1, FRAME, .85); n = round((w+.5)/.53) | 1
    vg.awning(b, c, w+.5, .6, 2.7, -1.5, 3.34, n, CREAM, col)
def shop_A(b, c, f, r, kind, w, jar=False):      # 지금 진열대 그대로, 천막 색과 둥근 간판으로 나눈다
    vg.counter(b, r, w); goods(b, f, r, kind, w, jar); awn(b, c, w, COL[kind]); emblem(b, f, r, kind, 0, -.42, 3.24)
    b.rod((-.3, -.7, 2.95), (-.3, -.6, 3.3), .04, FRAME, .8); b.rod((.3, -.7, 2.95), (.3, -.6, 3.3), .04, FRAME, .8)
def slope(b, r, w, y0, z0, y1, z1, col, rows=5, e=.44):      # 앞(y0)에서 뒤(y1)로 올라가는 널지붕
    L = math.hypot(y1-y0, z1-z0); a = math.degrees(math.atan2(z1-z0, y0-y1)); b.at(0, (y0+y1)/2, (z0+z1)/2, -a); b.box(0, 0, -.06, w-.06, L-.03, .06, DARK, .8, 0)
    for j in range(rows):
        q = round(w/e); s = w/q; x = -w/2-(j % 2)*s/2
        while x < w/2-.02:
            u, v = max(x, -w/2), min(x+s, w/2); x += s
            if v-u > .05: b.box((u+v)/2, L/2-L/rows*(j+.5), r.uniform(0, .012), v-u-.016, L/rows*1.07, .045, col, r.choice([.88, .95, 1, 1.06]), 0)
    b.at()
def shop_B(b, c, f, r, kind, w, jar=False):      # 실루엣으로 나눈다: 고기는 널지붕 푸줏간, 야채는 바퀴 달린 수레
    if kind == '고기':
        vg.counter(b, r, w); goods(b, f, r, kind, w)
        n = round(w/.27); p = (w-.2)/n
        for i in range(n): b.box(-w/2+.1+p*(i+.5), -1.72, .1, p-.016, .05, 2.7, FRAME, r.choice([.8, .87, .92]))
        for s in (-1, 1): b.box(s*w/2, -1.68, 0, .17, .17, 3.2, FRAME, .8); b.box(s*w/2, -.5, 0, .15, .15, 2.6, FRAME, .8)
        b.box(0, -.5, 2.5, w+.1, .12, .13, FRAME, .85); slope(b, r, w+.45, -.3, 2.62, -1.95, 3.5, BRICK, 4)
        b.rod((-w/2, -.28, 2.42), (w/2, -.28, 2.42), .03, IRON)
        m = 5 if w > 3 else 3
        for i in range(m):
            x = (i-(m-1)/2)*(w-.5)/m; f.m = Matrix.Translation((x, -.24, 2.4)) @ (Matrix.Rotation(math.radians(90), 4, 'Z') if i % 2 == 0 else NO); (ham_up if i % 2 == 0 else links)(f, r)
        f.m = NO; emblem(b, f, r, kind, 0, -1.1, 3.36, .95)
    else:
        vg.top(b, w, -.52, .52, .9); goods(b, f, r, kind, w, jar)
        for s in (-1, 1):
            for j in range(2): b.box(0, s*.5, .5+.18*j, w-.2, .05, .165, FRAME, r.choice([.92, 1.02]))
            b.box(s*(w/2-.12), 0, .5, .05, .95, .35, FRAME, .9)
            for x in (-w*.3, w*.3):
                b.at(x, s*.66, .5, 90); b.stone(.5, .39, -.045, .045, 0, TAU-1e-4, FRAME, .85, .01, 20); b.turn(0, 0, [(.11, -.08), (.11, .08)], DARK, 1.1, 10); b.at()
                for i in range(4): t = math.pi*i/4+.3; q = Vector((math.cos(t), 0, math.sin(t)))*.42; o = Vector((x, s*.66, .5)); b.rod(o-q, o+q, .032, FRAME, 1.05, 6)
            b.box(s*(w/2-.2), -.46, .5, .1, .1, 1.94, FRAME, .85); b.box(s*(w/2-.2), -1.3, 1.95, .1, .1, .95, FRAME, .85); b.rod((s*(w/2-.2), -.46, 1.5), (s*(w/2-.2), -1.3, 2.05), .045, FRAME, .8)
        vg.awning(b, c, w+.1, -.36, 2.45, -1.6, 3.05, round(w/.5) | 1, CREAM, GREEN); emblem(b, f, r, kind, 0, -1.0, 3.0, .95)
        for s in (-.3, .3): b.rod((s, -1.1, 2.72), (s, -1.1, 3.05), .04, FRAME, .8)
def shop_C(b, c, f, r, kind, w, jar=False):      # 우리 가게와 같은 나무 뼈대 집. 앞을 튼 창에 판을 놓는다
    vg.counter(b, r, w-.3); goods(b, f, r, kind, w-.3, jar); y = -.75; h = 2.75
    b.box(0, -2.6, 0, w, 1.6, h, PLASTER, 1, 0); b.box(0, -1.76, 0, w-.3, .06, 2.5, FRAME, .7, 0)
    for s in (-1, 1):
        b.box(s*(w/2-.09), (y-1.85)/2, 0, .12, 1.15, h, PLASTER, .97, 0); b.box(s*(w/2-.08), y, 0, .2, .2, h, FRAME, .8); b.box(s*(w/2-.02), -1.85, 0, .1, .18, h, FRAME, .8)
    b.box(0, y, h-.22, w, .2, .24, FRAME, .8); b.box(0, -1.6, 1.62, w-.5, .3, .06, BOARD, .92)
    for i, x in enumerate(np.linspace(-w/2+.6, w/2-.6, 6)): b.at(x, -1.6, 1.68); b.turn(0, 0, [(.12, 0), (.15, .08), (.13, .24), (.08, .3)], ('B7694A', '7C8E97', 'D0B07A')[i % 3], 1, 10)
    b.at(); slope(b, r, w+.5, -.42, 2.68, -2.75, 4.3, BRICK if kind == '고기' else MOSS, 6, .5)
    for x in np.linspace(-w/2+.35, w/2-.35, round(w/.6)):      # 처마에 두른 천
        c.box(x, -.4, 2.36, .56, .04, .3, COL[kind] if round((x+w)/.6) % 2 else CREAM, 1, 0)
    emblem(b, f, r, kind, 0, -.95, 3.42)
    b.rod((-.3, -1.2, 3.0), (-.3, -1.1, 3.4), .04, FRAME, .8); b.rod((.3, -1.2, 3.0), (.3, -1.1, 3.4), .04, FRAME, .8)
SHOP = {'A': shop_A, 'B': shop_B, 'C': shop_C}

# ---------- 손질대. 너비 1.7, 깊이 0.75, 판 높이 0.88. 뒷벽에 붙인다(-y가 벽) ----------
TW, TD, TH = 1.7, .75, .88
def legs(b, r, w=TW, d=TD, h=TH, shelf=True):
    for sx in (-1, 1):
        for sy in (-1, 1): b.box(sx*(w/2-.09), sy*(d/2-.09), 0, .12, .12, h-.08, FRAME, .82)
    for sy in (-1, 1): b.box(0, sy*(d/2-.09), h-.22, w-.2, .06, .14, FRAME, .95)
    for sx in (-1, 1): b.box(sx*(w/2-.09), 0, h-.22, .06, d-.2, .14, FRAME, .92)
    if shelf: [b.box(0, -d/2+.17+(d-.34)/2*i, .2, w-.16, (d-.34)/2-.012, .045, FRAME, r.choice([.95, 1.05])) for i in range(3)]
def slats(b, r, w, d, h, n=3): [b.box(0, -d/2+d/n*(i+.5), h-.08, w, d/n-.01, .08, BOARD, r.choice([.94, 1, 1.05])) for i in range(n)]
def towel(b, c, x, col, h=TH): c.box(x, TD/2+.012, h-.42, .3, .03, .4, col, 1, .004); c.box(x, TD/2+.03, h-.36, .3, .01, .035, CREAM, 1, 0); c.box(x, TD/2+.03, h-.29, .3, .01, .02, CREAM, 1, 0)
def grain(b, r, x, w, d, z, h, n=5, m=4):      # 나무토막을 세워 이어 붙인 두꺼운 도마
    for i in range(n):
        for j in range(m): b.box(x-w/2+w/n*(i+.5), -d/2+d/m*(j+.5), z, w/n-.006, d/m-.006, h, BOARD, r.choice([.84, .92, 1, 1.06]), .004)
    b.box(x, 0, z+.03, w+.03, d+.03, .035, IRON, 1, .004)
def prep_A(b, c, f, r, kind):      # 같은 탁자에 도마와 도구만 다르게
    legs(b, r); slats(b, r, TW, TD, TH); towel(b, c, -.55, COL[kind])
    if kind == '고기':
        grain(b, r, .3, .82, .56, TH, .13); on(f, at(.36, .02, TH+.13, 0, .95, -40), gd.ham, r); on(b, at(-.02, .16, TH+.145, 0, 1, 200), cleaver); on(f, at(-.55, -.05, TH, 0, .85, 80), bacon, r)
        on(b, at(.0, 0, .245), gd.crate, .7, .45, .22, r); on(f, at(.14, 0, .28, 0, .8, 10), gd.salami, r); on(f, at(-.1, .02, .28, 0, .8, 4), gd.cheese, r)
    else:
        on(b, at(.33, .03, TH), gd.plank, .8, .52); on(f, at(.5, -.02, TH+.045, 0, .85), gd.lettuce, r); on(b, at(.14, .1, TH+.055, 0, 1, 68), knife); [on(f, at(.28+.02*i, .14-.1*i, TH+.045, 0, .8), gd.tomato, r) for i in range(2)]
        b.at(-.5, -.03, TH); b.turn(0, 0, [(.2, 0), (.27, .16), (.29, .165), (.29, .2), (.25, .2), (.19, .05)], FRAME, 1.05, 18); b.disc(.25, .15, vg.WATER2, 1, 18); b.at(); [on(f, at(-.5+.09*math.cos(t), -.03+.09*math.sin(t), TH+.11, 0, .85), gd.tomato, r) for t in (0, 2.1, 4.2)]
        on(b, at(.38, 0, .245), gd.crate, .6, .45, .2, r); heap(f, at(.38, 0, .29), gd.lettuce, [(-.14, 0, 0, 0), (.14, 0, 0, 0)], r, s=.75); on(b, at(-.38, 0, .245), gd.crate, .6, .45, .2, r); heap(f, at(-.38, 0, .29), onion, [((i-1)*.17, (j-.5)*.17, 0, 0) for i in range(3) for j in range(2)], r)
def prep_B(b, c, f, r, kind):      # 덩어리째 다르게: 고기는 통나무 도마, 야채는 돌 개수대
    if kind == '고기':
        for x, q, h in ((.42, .43, TH), (-.45, .36, .7)):
            n = 14; b.at(x, 0, 0); b.turn(0, 0, [(q*1.07, 0), (q, .12), (q*.97, h-.05), (q*.94, h)], '8A6440', 1, n); b.disc(q*.93, h+.012, BOARD, 1, n, .03); b.turn(0, 0, [(q*1.01, h-.24), (q*1.01, h-.18)], IRON, 1, n); b.at()
        on(f, at(.47, -.03, TH+.012, 0, 1, -48), gd.ham, r); o = at(.18, .2, TH+.13, 0, 1, 25) @ Matrix.Rotation(math.radians(62), 4, 'X'); on(b, o, cleaver)
        on(f, at(-.45, -.03, .712, 0, .95, 12), bacon, r); c.box(-.45, .37, .28, .28, .03, .4, RED, 1, .004)
    else:
        legs(b, r, .86, TD); b.m = Matrix.Translation((.42, 0, 0)); v0 = len(b.v); b.m = NO
        b.v[:] = [(x+.42, y, z) for x, y, z in b.v]
        for i in range(3): b.box(.42, -TD/2+TD/3*(i+.5), TH-.08, .88, TD/3-.01, .08, BOARD, r.choice([.94, 1, 1.05]))
        w, x = .8, -.44      # 돌 개수대
        for s in (-1, 1): b.box(x, s*(TD/2-.06), .0, w, .12, TH, STONE, (.95, 1.05)[s > 0], .02); b.box(x+s*(w/2-.06), 0, .0, .12, TD-.24, TH, STONE, 1, .02)
        b.box(x, 0, .5, w-.2, TD-.2, .04, STONE, .7, 0); b.box(x, 0, TH-.17, w-.2, TD-.2, .02, vg.WATER, 1, 0); b.box(x-.05, .03, TH-.152, w*.45, TD*.4, .012, vg.WATER2, 1, 0)
        on(f, at(x+.14, -.05, TH-.2, 0, .8), gd.lettuce, r); [on(f, at(x-.16, -.1+.2*i, TH-.19), gd.tomato, r) for i in range(2)]
        b.rod((x, -TD/2-.02, .6), (x, -TD/2-.02, TH+.42), .035, IRON, 1.2); b.rod((x, -TD/2-.02, TH+.4), (x, -.1, TH+.4), .03, IRON, 1.2); b.rod((x, -.1, TH+.42), (x, -.1, TH+.28), .032, IRON, 1.2); b.box(x+.1, -TD/2, TH+.38, .2, .035, .035, IRON, 1.2)
        on(b, at(.42, .04, TH), gd.plank, .66, .46); on(f, at(.55, -.02, TH+.045, 0, .8), onion, r); on(f, at(.42, .1, TH+.045), onion, r); on(b, at(.24, .06, TH+.055, 0, 1, 70), knife); c.box(.62, TD/2+.012, TH-.42, .28, .03, .4, GREEN, 1, .004)
def prep_C(b, c, f, r, kind):      # 뒤에 걸이대를 세워 재료를 매단다
    legs(b, r); slats(b, r, TW, TD, TH); y = -TD/2+.07
    for s in (-1, 1): b.box(s*(TW/2-.07), y, TH-.1, .1, .1, 1.12, FRAME, .82)
    b.box(0, y, TH+.95, TW+.04, .12, .11, FRAME, .85); b.rod((-TW/2+.1, y+.12, TH+.9), (TW/2-.1, y+.12, TH+.9), .02, IRON)
    towel(b, c, -.55, COL[kind])
    if kind == '고기':
        for i, x in enumerate((.52, .22, -.14, -.48)): f.m = Matrix.Translation((x, y+.14, TH+.9)) @ (Matrix.Rotation(math.radians(90), 4, 'Z') @ Matrix.Scale(.85, 4) if i % 2 == 0 else Matrix.Scale(.85, 4)); (ham_up if i % 2 == 0 else links)(f, r)
        f.m = NO; grain(b, r, .22, .8, .42, TH, .1, 5, 3); b.m = Matrix.Translation((0, .1, 0)); b.m = NO; on(f, at(.3, .08, TH+.1, 0, .9, 10), bacon, r); on(b, at(-.05, .06, TH+.115, 0, 1, 190), cleaver); on(f, at(-.52, .1, TH, 0, .72), gd.cheese, r)
    else:
        for i, x in enumerate((.55, .28, 0, -.28, -.55)): f.m = Matrix.Translation((x, y+.14, TH+.9)); (onions_up if i % 2 else bunch)(f, r)
        f.m = NO; on(b, at(.3, .08, TH), gd.plank, .8, .48); on(f, at(.48, .06, TH+.045, 0, .8), gd.lettuce, r); on(f, at(.24, .12, TH+.045), gd.tomato, r); on(b, at(.08, .08, TH+.055, 0, 1, 70), knife)
        on(b, at(-.48, .07, TH), gd.crate, .56, .44, .15, r); heap(f, at(-.48, .07, TH+.05), gd.tomato, [((i-.5)*.21, (j-.5)*.19, 0, 0) for i in range(2) for j in range(2)], r)
PREP = {'A': prep_A, 'B': prep_B, 'C': prep_C}
def make(fn, *a, seed=6, **k):
    b, c, f = V(), V(), V(); fn(b, c, f, random.Random(seed), *a, **k)
    for q in (b, c, f): q.m = Matrix()
    return b, c, f
