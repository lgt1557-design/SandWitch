# 화면 가운데에 두는 낮은 조리대(시안 D): 확정한 A 작은 바에서 상판의 널빤지를 3줄 → 2줄로 줄이고, 화면 밖인 밑동을 짧게 했다.
# 통의 자리, 간격, 기울기는 counter12.py의 A와 같다. 원점과 방향도 같다(치는 사람이 -y).
# 넓히려면 COLS(한 줄의 칸 수)만 바꾼다. 여백만 넓히려면 EXTRA(m). 왼쪽 끝 Q의 자리는 그대로이고 오른쪽으로 늘어난다.
import random
import counter12 as ct
from counter12 import P, BW, STAG, BOARD, FRAME, DARK
COLS = 4
EXTRA = 0.0
KEYS = ('QWERTYUIOP', 'ASDFGHJKL;', 'ZXCVBNM,./')
QX = -1.224                                # 게임 조리대 안에서 Q의 자리(x). 여기에 맞춰 옮긴다
ROWS, TILT = [(-.082, .965), (-.246, .801), (-.41, .637)], 45      # 줄마다 통의 가운데 (y, z)와 기울기
TOPZ, H = 1.045, .08                       # 상판의 바닥 높이와 두께. 윗면 1.125
KINDS = {'가': dict(plank=.46/3, rim=False), '나': dict(plank=.185, rim=False), '다': dict(plank=.46/3, rim=True)}
NAMES = {'가': '널빤지 너비 그대로 2줄', '나': '조금 넓은 널빤지 2줄', '다': '그대로 2줄 + 뒤쪽 턱'}
BAKE = {'가': '조리대낮은가', '나': '조리대낮은나2', '다': '조리대낮은다'}      # 나뭇결은 이 이름에서 나온다. 바꾸면 결이 달라진다

width = lambda cols=None, extra=None: 1.12 + P*((cols or COLS) - 4) + (EXTRA if extra is None else extra)
shift = lambda cols=None: QX - STAG[0] + P*((cols or COLS) - 1)/2       # 만든 모형을 게임 조리대의 자리로 옮기는 만큼
depth = lambda kind: KINDS[kind]['plank']*2
board = lambda kind: (0, depth(kind)/2, 1.145)                         # 빵을 놓는 자리: 상판의 앞뒤 한가운데

def planks(b, r, w, d):                    # 길이 약 0.75m마다 이음새. 12칸이면 줄마다 하나로 지금 조리대와 같다
    for i, cut in enumerate((.15, -.2)):
        n = int(w/.75) + 1; X = [-w/2] + [x for x in (cut + .75*k for k in range(-n, n+1)) if abs(x) < w/2 - .2] + [w/2]
        for a, c in zip(X, X[1:]): b.box((a+c)/2, d*(i+.5), TOPZ, c-a-.008, d-.008, H, BOARD, r.choice([.95, 1, 1.04]))
    b.box(0, d, TOPZ+.004, w-.04, d*2-.03, H-.014, DARK, 1.15, 0)

def make(b, r, kind, cols=None, extra=None):
    cols = cols or COLS; w = width(cols, extra); half = P*(cols-1)/2; k = KINDS[kind]
    b.at(0, -.246, .801, TILT); b.box(0, 0, -.24, w-.04, .74, .02, DARK, .6, 0)
    for j, y in enumerate((.232, 0, -.232)):           # 통이 어긋나서 남는 양 끝을 막는 판
        for s in (-1, 1):
            e = STAG[j] + s*(half + BW/2 + .004); f = s*(w/2-.03); b.box((e+f)/2, y, -.1, abs(f-e), .226, .092, FRAME, (.93, 1, .96)[j], .008)
    for y in (.116, -.116): b.box(0, y, -.1, w-.06, .024, .088, DARK, 1.1, .004)
    for s in (-1, 1): b.box(s*(w/2-.015), -.01, -.2, .04, .78, .225, FRAME, .85)
    b.box(0, .372, -.12, w-.06, .05, .13, FRAME, .92); b.box(0, -.385, -.16, w+.02, .07, .19, FRAME, 1.04, .02)
    b.at(); planks(b, r, w+.02, k['plank'])
    if k['rim']: b.box(0, k['plank']*2 + .016, TOPZ-.01, w+.03, .036, H+.035, FRAME, .95, .01)      # 윗면보다 2.5cm 높은 턱
    b.box(0, -.45, .3, w-.06, .03, .2, DARK, .8, 0)   # 밑동: 앞판의 아래만 막는 짧은 판. 화면에 나오지 않는다
    return {key: (STAG[j] + P*i - half, y, z, TILT) for j, (y, z) in enumerate(ROWS) for i, key in enumerate(KEYS[j][:cols])}, board(kind), w
