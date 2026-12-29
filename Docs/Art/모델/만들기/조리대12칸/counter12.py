# 가게 판에 맞춘 12칸 조리대 틀 후보. 통·음식·뚜껑은 게임의 것을 그대로 꽂는다. 가운데가 원점, 치는 사람이 -y (Unity +z)
import os, sys, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '마을'))
from village import V, bake, WOOD, BOARD, FRAME, DARK, IRON, ROPE
P, BW, BD = .2225, .2125, .202             # 게임 조리대의 칸 간격, 통의 폭과 앞뒤
KEYS = ('QWER', 'ASDF', 'ZXCV')
STAG = (-.0835, -.0275, .0835)             # 키보드처럼 줄마다 어긋난 만큼 (게임 조리대와 같음)

def slots(rows, tilt, stag):               # 줄 가운데 (y, z) → 통의 자리와 기울기
    return {k: (stag[j] + P*(i - 1.5), y, z, tilt) for j, (y, z) in enumerate(rows) for i, k in enumerate(KEYS[j])}
def planks(b, r, w, y0, y1, z, n, cut=(.15, -.2, .05), h=.08):      # 바와 같은 도마 윗판
    d = (y1 - y0)/n
    for i in range(n):
        X = (-w/2, cut[i % 3], w/2)
        for a, c in zip(X, X[1:]): b.box((a+c)/2, y0 + d*(i+.5), z, c-a-.008, d-.008, h, BOARD, r.choice([.95, 1, 1.04]))
    b.box(0, (y0+y1)/2, z+.004, w-.04, y1-y0-.03, h-.014, DARK, 1.15, 0)
def apron(b, r, w, y, z, n):               # 세로 판자 앞면
    b.box(0, y+.03, 0, w-.02, .02, z, DARK, .7, 0)
    for i in range(n): b.box(-w/2 + w/n*(i+.5), y, 0, w/n-.008, .035, z, FRAME, r.choice([.9, 1, 1.06]))

def A(b, r):      # 작은 바: 바 테이블을 12칸 폭으로 줄인 모양
    R = [(-.082, .965), (-.246, .801), (-.41, .637)]; w = 1.12; T = lambda: b.at(0, -.246, .801, 45)
    T(); b.box(0, 0, -.24, w-.04, .74, .02, DARK, .6, 0)
    for j, y in enumerate((.232, 0, -.232)):
        for s in (-1, 1):
            e = STAG[j] + s*(P*1.5 + BW/2 + .004); f = s*(w/2-.03); b.box((e+f)/2, y, -.1, abs(f-e), .226, .092, FRAME, (.93, 1, .96)[j], .008)
    for y in (.116, -.116): b.box(0, y, -.1, w-.06, .024, .088, DARK, 1.1, .004)
    for s in (-1, 1): b.box(s*(w/2-.015), -.01, -.2, .04, .78, .225, FRAME, .85)
    b.box(0, .372, -.12, w-.06, .05, .13, FRAME, .92); b.box(0, -.385, -.16, w+.02, .07, .19, FRAME, 1.04, .02)
    b.at(); planks(b, r, w+.02, .0, .46, 1.045, 3); apron(b, r, w-.04, -.47, .5, 8)
    return slots(R, 45, STAG), (0, .2, 1.145), w

def B(b, r):      # 상자 세 단: 재료 상자를 계단처럼 쌓은 장터 모양
    R = [(-.08, .93), (-.31, .77), (-.54, .61)]; w = P*4 + .045
    for j, (y, z) in enumerate(R):
        x = STAG[j]; b.at(x, y, z, 28); k = (.95, 1.03, .98)[j]
        b.box(0, 0, -.2, w-.03, .22, .02, DARK, .6, 0)
        b.box(0, -.122, -.17, w, .026, .175, FRAME, k); b.box(0, .118, -.17, w, .026, .185, FRAME, k*.9)
        for s in (-1, 1): b.box(s*(w/2-.011), 0, -.17, .024, .25, .18, FRAME, k*.94); b.box(s*(w/2-.09), -.137, -.17, .05, .012, .175, FRAME, .78, .004)
    b.at()
    for j, (y, z) in enumerate(R): b.box(0, y+.02, 0, 1.06, .25, z-.14, FRAME, .72, .006)      # 상자를 받치는 계단
    planks(b, r, 1.12, .03, .47, .985, 3); b.box(0, .1, .6, 1.06, .1, .385, FRAME, .72, 0); apron(b, r, 1.06, -.68, .44, 8)
    return slots(R, 28, STAG), (0, .25, 1.085), 1.13

def C(b, r):      # 나무 쟁반: 칸을 반듯하게 맞춰 통이 가장 크다
    R = [(-.082, .965), (-.246, .801), (-.41, .637)]; w = P*4 + .085
    b.at(0, -.246, .801, 45); b.box(0, 0, -.24, w-.03, .74, .02, DARK, .6, 0)
    for y in (.116, -.116): b.box(0, y, -.1, w-.05, .024, .088, DARK, 1.1, .004)
    for s in (-1, 1): b.box(s*(w/2-.018), 0, -.2, .038, .8, .225, FRAME, .95, .015)
    b.box(0, .362, -.18, w+.01, .045, .21, FRAME, .98, .015); b.box(0, -.367, -.18, w+.01, .045, .21, FRAME, 1.05, .015)
    for s in (-1, 1):
        for y in (.362, -.367): b.box(s*(w/2-.03), y, -.17, .075, .054, .206, IRON, 1.15, .006)
    b.at(); w2 = w+.02; planks(b, r, w2, .02, .48, 1.0, 3, h=.07); b.box(-.03, .26, 1.07, .74, .3, .04, BOARD, .8, .03); b.box(.405, .26, 1.075, .15, .09, .03, BOARD, .8, .02)      # 손잡이 달린 빵 도마
    apron(b, r, w-.06, -.44, .5, 7); b.box(0, -.47, .33, w-.02, .04, .05, IRON, 1.05, .006)
    return slots(R, 45, (0, 0, 0)), (-.03, .26, 1.13), w2
KINDS = {'A': A, 'B': B, 'C': C}
