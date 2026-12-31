# 비버 목수가 공사하는 동작과 소품의 시안. 확정한 비버(Docs/Art/모델/목수/Beaver.blend)의 뼈대는 그대로 두고 자세만 잡는다. view.py가 불러 쓴다
# 자세의 칸은 토끼거북이_앉기/poser.py와 같다: 팔은 (앞으로 든 각도, 바깥으로 벌린 각도). 아래가 0, 앞이 90, 위가 180
import sys, os, math; WK = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [WK+'/../목수', WK+'/../마을', WK+'/../토끼거북이_앉기']; sys.dont_write_bytecode = True
from mathutils import Matrix, Vector
import carpenter as cp
from village import V, BOARD, FRAME, DARK, IRON
from carpenter import T, R, PALE, STEEL, SHINY, RED, CURL
wave = lambda t, c=1, p=0: math.sin(2*math.pi*(t*c+p)); mix = lambda a, b, w: tuple(x+(y-x)*w for x, y in zip(a, b))
def hit(t):      # 0 내려침 ~ 1 가장 높이. 천천히 들고 빠르게 친다
    return math.sin(math.pi/2*min(1, t/.62)) if t < .62 else max(0, 1-((t-.62)/.16)**2) if t < .78 else 0
KNEEL = dict(thighL=(88, 14), shinL=(-4, 6), thighR=(8, 16), shinR=(-84, 6), footR=60)
def saw(t):      # 톱질: 오른손으로 밀고 당기고 왼손은 널을 누른다
    s = wave(t); return dict(hips=8, spine=20+8*s, yaw=10*s, head=(0, 0, 0), thighL=(16, 10), thighR=(-10, 10), shinL=(0, 6), shinR=(-14, 6), armR=(30+42*s, 10), foreR=(56+22*s, 0), armL=(58, 16), foreL=(66, -10))
def floor_(t):      # 바닥 못질: 한 무릎을 꿇고 앞의 마루를 친다
    u = hit(t); return dict(KNEEL, hips=10, spine=30-14*u, head=(10-6*u, 0, 0), armR=mix((52, 12), (118, 34), u), foreR=mix((40, -6), (158, 14), u), armL=(50, 18), foreL=(34, -6))
def wall(t):      # 벽 못질: 서서 가슴 높이를 친다
    u = hit(t); return dict(hips=4, spine=6-8*u, head=(-4, 0, 0), thighL=(12, 10), thighR=(-8, 10), armR=mix((84, 6), (120, 40), u), foreR=mix((94, -10), (172, 16), u), armL=(82, 18), foreL=(92, -14))
def bye(t):      # 인사: 오른손에 연장통, 왼손을 흔든다
    s = wave(t, 2); return dict(hips=0, spine=-3, sway=2*wave(t), head=(-6, 0, 8), armR=(4, 22), foreR=(6, 8), armL=(120, 66), foreL=(150, 56+24*s))
def walk(t):      # 연장통을 들고 걷기
    s = wave(t); return dict(hips=3, spine=3, sway=3*s, head=(-3, 0, 0), thighL=(28*s, 5), thighR=(-28*s, 5), shinL=(28*s-14*(1-s), 4), shinR=(-28*s-14*(1+s), 4), armR=(6, 22), foreR=(8, 8), armL=(-26*s, 26), foreL=(-16*s, 14))
ACT = {'톱질': saw, '바닥': floor_, '벽': wall, '인사': bye, '걷기': walk}
FACE = {'톱질': 'Normal', '바닥': 'Normal', '벽': 'Normal', '인사': 'Happy', '걷기': 'Happy'}
def grip(rig, side='Right'):      # 손 안의 자리와 아래팔의 방향 (뼈대의 칸)
    a, b = rig.pose.bones[side+'ForeArm'].head, rig.pose.bones[side+'Hand'].head; d = (b-a).normalized(); return b+d*.075, d
def tool(rig, kind):      # 연장을 쥐는 행렬 (뼈대의 칸)
    p, d = grip(rig); x = Vector((1, 0, 0))
    if kind == '연장통': return T(p+Vector((-.03, 0, -.205)))
    if kind == '톱': return T(p) @ R(90, 'Z') @ R(90, 'X') @ T((-.1, .13, 0))      # 날은 앞(-y)으로 뻗고 이는 아래
    up = x.cross(d).normalized(); up = up if (up.z > 0 or d.z > .5) else -up      # 망치 자루는 아래팔에 직각에 가깝다
    h = (up*.55+d*.83).normalized(); f = (d-h*d.dot(h)).normalized(); s = h.cross(f); M = Matrix((s, f, h)).transposed().to_4x4(); return T(p) @ M      # 자루 h, 때리는 쪽 f
# ---------------- 소품 (비버와 같은 크기 칸. 비버처럼 1.5배로 세운다) ----------------
def hammer(b): b.rod((0, 0, -.07), (0, 0, .25), .019, PALE, 1); b.box(0, .02, .22, .075, .20, .075, STEEL, 1, .012); b.box(0, .125, .212, .09, .035, .09, SHINY, 1, .01)
def handsaw(b): cp.saw(b, Matrix.Scale(.62, 4), .92, 9, False)
def toolbox(b):
    b.box(0, 0, 0, .19, .36, .025, FRAME, .9); [b.box(s*.09, 0, .0, .022, .36, .1, RED, 1) for s in (-1, 1)]; [b.box(0, s*.175, 0, .2, .025, .16, RED, .92) for s in (-1, 1)]; [b.box(0, s*.175, .14, .08, .027, .09, RED, .92) for s in (-1, 1)]; b.rod((0, -.18, .205), (0, .18, .205), .019, PALE)
    b.rod((-.04, -.1, .05), (-.03, -.09, .15), .016, PALE); b.box(-.03, -.09, .13, .05, .12, .05, STEEL)
# ---------------- 소품 (실제 크기, m) ----------------
def horses(b, r):      # 톱질 받침 둘과 자르는 널. 널은 x로 길고, 비버는 뒤(-y)에 선다
    for x in (-.62, .5):
        for s in (-1, 1): [b.rod((x+q*.05, s*.3, 0), (x+q*.02, s*.05, .42), .045, FRAME, .85, 6) for q in (-1, 1)]
        b.box(x, 0, .38, .13, .62, .1, FRAME, 1); b.box(x, 0, .15, .07, .4, .06, FRAME, .8)
    b.box(0, 0, .48, 2.1, .27, .075, PALE, 1.03); b.box(0, 0, .476, 2.12, .285, .02, DARK, .7, 0)
    b.turn(.78, .1, [(.26, 0), (.17, .05), (.05, .1)], CURL, 1, 12); [cp.curl(b, r, *p) for p in ((.1, .3, 0, 1.3), (.62, .34, 0, 1.1), (.75, -.2, 0, 1.2), (.2, -.3, 0, 1))]
def stack(b, r, n=3): cp.boards(b, r, 0, 0, 1.7, n, .24, 0, 0)
def lantern(b):
    b.box(0, 0, 0, .24, .24, .05, IRON, 1); b.box(0, 0, .05, .17, .17, .22, 'FFD87A', 1.15); [b.box(x, y, .04, .03, .03, .25, IRON) for x in (-.1, .1) for y in (-.1, .1)]; b.box(0, 0, .28, .26, .26, .04, IRON); b.box(0, 0, .32, .14, .14, .05, IRON); b.rod((-.07, 0, .36), (0, 0, .46), .012, IRON); b.rod((.07, 0, .36), (0, 0, .46), .012, IRON)
def chips(b, r):
    for i in range(9): cp.curl(b, r, r.uniform(-.7, .7), r.uniform(-.4, .4), 0, r.uniform(.9, 1.3))
def hole(b):      # 뜯은 마루: 어두운 구멍과 밑의 장선
    b.box(0, 0, .004, 2.3, .74, .006, '3A2618', 1, 0); [b.box(x, 0, .008, .1, .74, .006, '6B4427', 1, 0) for x in (-.8, 0, .8)]
def planks(b, r, k):      # 구멍 위에 새로 깐 널 k줄
    for i in range(k): b.box(r.uniform(-.02, .02), -.27+.25*i, .012, 2.3, .235, .035, BOARD, r.choice([1.05, 1.1, 1.14]))
def loose(b): b.box(0, 0, 0, 1.5, .23, .05, PALE, 1.05)
